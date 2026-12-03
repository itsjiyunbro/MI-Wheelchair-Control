"""Run the team's saved-EEG inference and send its predictions to Unity."""

import argparse
import csv
import json
import math
import socket
import subprocess
import sys
import time
from pathlib import Path


DEFAULT_PREDICT = Path(__file__).resolve().parents[3] / "evaluate" / "predict.py"
COMMANDS = {"Left": "LEFT", "Hold": "STOP", "Right": "RIGHT"}


class ReplayCancelled(Exception):
    pass


class Session:
    """Append and flush events so interrupted replays retain their history."""

    def __init__(self, directory, configuration):
        directory.mkdir(parents=True, exist_ok=False)
        (directory / "configuration.json").write_text(
            json.dumps(configuration, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        self.events = (directory / "events.jsonl").open("w", encoding="utf-8")

    def emit(self, event, **values):
        row = {"event": event, "wall_time": time.time(), **values}
        line = json.dumps(row, ensure_ascii=False, allow_nan=False)
        self.events.write(line + "\n")
        self.events.flush()
        print("REPLAY_EVENT " + line, flush=True)

    def close(self):
        self.events.close()


def infer(predict_script, predict_args, stop_requested=lambda: False):
    process = subprocess.Popen(
        [sys.executable, str(predict_script), *predict_args],
        stdout=subprocess.PIPE,
        encoding="utf-8",
        creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0),
    )
    try:
        while True:
            if stop_requested():
                raise ReplayCancelled()
            try:
                output, _ = process.communicate(timeout=0.1)
                break
            except subprocess.TimeoutExpired:
                continue
        if process.returncode:
            raise subprocess.CalledProcessError(process.returncode, process.args)
    finally:
        if process.poll() is None:
            process.terminate()
            process.wait()
    predictions = []
    for number, line in enumerate(output.splitlines(), 1):
        try:
            prediction = json.loads(line)
            label = prediction["label"]
            confidence = prediction["confidence"]
            command = COMMANDS[label]
            if type(confidence) not in (int, float) or not 0 <= confidence <= 1:
                raise ValueError("confidence must be a number in [0, 1]")
        except (KeyError, TypeError, ValueError) as error:
            raise ValueError(f"Invalid prediction on stdout line {number}: {error}") from error
        predictions.append((label, command, confidence))
    if not predictions:
        raise ValueError("The model produced no predictions.")
    return predictions


def read_trial_onsets(path):
    """Read recording-relative onsets; never reconstruct missing trials."""
    onsets = {}
    previous_trial, previous_onset = -1, -1.0
    with path.open(encoding="utf-8-sig", newline="") as stream:
        for number, row in enumerate(csv.DictReader(stream), 2):
            try:
                trial = int(row["Trial"])
                seconds = float(row["Onset_sec_from_run_start"])
                sample = int(row["Onset_sample_from_run_start"])
                rate = float(row["Sampling_rate_Hz"])
            except (KeyError, TypeError, ValueError) as error:
                raise ValueError(f"Invalid trial onset on CSV row {number}.") from error
            if (trial <= previous_trial or not math.isfinite(seconds)
                    or seconds < 0 or seconds <= previous_onset or sample < 0
                    or rate != 160.0 or abs(seconds * rate - sample) > 0.001):
                raise ValueError(f"Inconsistent onset, order or 160 Hz sample index on CSV row {number}.")
            onsets[trial] = sample / rate
            previous_trial, previous_onset = trial, seconds
    if not onsets:
        raise ValueError("The trial onset CSV is empty.")
    return onsets


def replay_schedule(predictions, windows_csv, interval, trial_gap, trial_onsets_csv=None):
    if trial_onsets_csv is not None and windows_csv is None:
        raise ValueError("--trial-onsets-csv requires --windows-csv.")
    if windows_csv is None:
        return [(prediction, interval) for prediction in predictions]

    with windows_csv.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    if len(rows) != len(predictions):
        raise ValueError(f"CSV rows ({len(rows)}) and predictions ({len(predictions)}) must match.")

    timing = []
    for index, row in enumerate(rows):
        try:
            eeg_index = int(row["EEG_Index"])
            trial = int(row["Trial"])
            end = float(row.get("End_sec_from_event", row.get("End_sec")))
        except (KeyError, TypeError, ValueError) as error:
            raise ValueError(f"Invalid timing metadata on CSV row {index + 2}.") from error
        if eeg_index != index or trial < 0 or not math.isfinite(end) or end < 0:
            raise ValueError(f"Invalid window index, trial or end time on CSV row {index + 2}.")
        timing.append((trial, end))

    for index in range(1, len(timing)):
        trial, end = timing[index]
        previous_trial, previous_end = timing[index - 1]
        if trial < previous_trial or (trial == previous_trial and end <= previous_end):
            raise ValueError(f"Windows are out of recording order at EEG index {index}.")

    if trial_onsets_csv is not None:
        onsets = read_trial_onsets(trial_onsets_csv)
        missing = sorted({trial for trial, _ in timing} - onsets.keys())
        if missing:
            raise ValueError(f"No onset supplied for window trials: {missing}")
        # Inference is available only after collecting the entire EEG window.
        ends = [onsets[trial] + end for trial, end in timing]
        if any(b <= a for a, b in zip(ends, ends[1:])):
            raise ValueError("Absolute window end times must be strictly increasing.")
        schedule = []
        if ends[0] > 0:
            schedule.append((("Recording start", "STOP", 0.0), ends[0]))
        for index, prediction in enumerate(predictions):
            distance = ends[index + 1] - ends[index] if index + 1 < len(ends) else interval
            duration = min(interval, distance)
            schedule.append((prediction, duration))
            if distance - duration > 1e-9:
                schedule.append((("No valid window", "STOP", 0.0), distance - duration))
        # No recording end time was supplied. Stop after the final command expires.
        # Give Unity's main thread a frame to consume STOP before disconnecting.
        schedule.append((("Replay complete", "STOP", 0.0), 0.25))
        return schedule

    schedule = []
    for index, prediction in enumerate(predictions):
        trial, end = timing[index]
        if index + 1 == len(timing):
            schedule.append((prediction, interval))
            break
        next_trial, next_end = timing[index + 1]
        if next_trial == trial:
            schedule.append((prediction, next_end - end))
        else:
            schedule.append((prediction, interval))
            schedule.append((("Trial gap", "STOP", 0.0), trial_gap))
    return schedule


def wait_until(deadline, stop_requested):
    while True:
        if stop_requested():
            raise ReplayCancelled()
        remaining = deadline - time.monotonic()
        if remaining <= 0:
            return
        time.sleep(min(0.1, remaining))


def send(schedule, port, session=None, stop_requested=None):
    with socket.create_connection(("127.0.0.1", port), timeout=3) as connection:
        start = time.monotonic()
        offset = 0.0
        total = sum(duration for _, duration in schedule)
        if session:
            session.emit("connected", total_seconds=total, packets=len(schedule))
        sent_sequence = 0
        try:
            for sequence, ((label, command, confidence), duration) in enumerate(schedule, 1):
                if stop_requested is None:
                    time.sleep(max(0.0, start + offset - time.monotonic()))
                else:
                    wait_until(start + offset, stop_requested)
                packet = {
                    "command": command,
                    "confidence": confidence,
                    "timestamp": time.time(),
                    "sequence": sequence,
                }
                line = json.dumps(packet, allow_nan=False, separators=(",", ":")) + "\n"
                connection.sendall(line.encode("utf-8"))
                sent_sequence = sequence
                print(f"EEG #{sequence} t={offset:.3f}s: {label} -> {command} ({confidence:.6f})", flush=True)
                if session:
                    session.emit("sent", **packet, label=label, scheduled_seconds=offset,
                                 elapsed_seconds=time.monotonic() - start, total_seconds=total,
                                 packet_count=len(schedule))
                offset += duration
            if stop_requested is None:
                time.sleep(max(0.0, start + offset - time.monotonic()))
            else:
                wait_until(start + offset, stop_requested)
        except (ReplayCancelled, KeyboardInterrupt):
            # Best effort STOP before closing this connection. EOF also clears Unity input.
            try:
                packet = {"command": "STOP", "confidence": 0.0, "timestamp": time.time(), "sequence": sent_sequence + 1}
                connection.sendall((json.dumps(packet) + "\n").encode("utf-8"))
                time.sleep(0.1)
                if session:
                    session.emit("cancel_stop", **packet)
            except OSError:
                pass
            raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--predict-script", type=Path, default=DEFAULT_PREDICT)
    parser.add_argument("--port", type=int, default=5055)
    parser.add_argument("--interval", type=float, help="Prediction duration when there is no next window in the same trial (default: 1 s, or 0.25 s with CSV)")
    parser.add_argument("--windows-csv", type=Path, help="Match inference rows to EEG_Index, Trial and End_sec_from_event for replay")
    parser.add_argument("--trial-onsets-csv", type=Path, help="Replay at recording-relative window end times; requires --windows-csv. --interval caps command duration (default 0.25 s); gaps use STOP.")
    parser.add_argument("--trial-gap", type=float, default=0.25, help="STOP duration between trials with CSV timing (default: 0.25 s)")
    parser.add_argument("--session-dir", type=Path, help="New directory for configuration, predictions and flushed event logs")
    parser.add_argument("--stop-file", type=Path, help="Cancel when this file exists, including during inference")
    parser.add_argument("--check-only", action="store_true", help="Validate model/input/timing without connecting to Unity")
    parser.add_argument("predict_args", nargs=argparse.REMAINDER, help="predict.py arguments after --")
    args = parser.parse_args()
    if not 1 <= args.port <= 65535:
        parser.error("--port must be between 1 and 65535")
    interval = args.interval if args.interval is not None else (0.25 if args.windows_csv else 1.0)
    if not math.isfinite(interval) or interval <= 0:
        parser.error("--interval must be a finite positive number")
    if not math.isfinite(args.trial_gap) or args.trial_gap <= 0:
        parser.error("--trial-gap must be a finite positive number")
    if args.trial_onsets_csv and not args.windows_csv:
        parser.error("--trial-onsets-csv requires --windows-csv")
    predict_script = args.predict_script.resolve()
    if not predict_script.is_file():
        parser.error(f"predict.py not found at {predict_script}. Use --predict-script to set its path.")
    predict_args = args.predict_args
    if predict_args and predict_args[0] != "--":
        parser.error("Place predict.py arguments after --.")

    session = None
    try:
        if args.session_dir:
            configuration = {name: str(value) if isinstance(value, Path) else value for name, value in vars(args).items()}
            session = Session(args.session_dir, configuration)
            session.emit("inferring")
        stop_requested = (lambda: args.stop_file.exists()) if args.stop_file else (lambda: False)
        predictions = infer(predict_script, predict_args[1:], stop_requested)
        schedule = replay_schedule(predictions, args.windows_csv, interval, args.trial_gap, args.trial_onsets_csv)
        if stop_requested():
            raise ReplayCancelled()
        if session:
            rows = [{"eeg_index": index, "label": label, "command": command, "confidence": confidence}
                    for index, (label, command, confidence) in enumerate(predictions)]
            if args.windows_csv:
                with args.windows_csv.open(encoding="utf-8-sig", newline="") as stream:
                    for row, metadata in zip(rows, csv.DictReader(stream), strict=True):
                        row["window_metadata"] = metadata
            (args.session_dir / "predictions.json").write_text(json.dumps(rows, indent=2) + "\n", encoding="utf-8")
            session.emit("ready", windows=len(predictions), packets=len(schedule),
                         total_seconds=sum(duration for _, duration in schedule))
        if not args.check_only:
            send(schedule, args.port, session, stop_requested)
        if session:
            session.emit("checked" if args.check_only else "completed")
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        if session:
            session.emit("failed", message=str(error))
        print(f"EEG replay failed: {error}. Check input files, model environment and Unity Python START/port.", file=sys.stderr)
        return 1
    except (ReplayCancelled, KeyboardInterrupt):
        if session:
            session.emit("cancelled")
        return 130
    finally:
        if session:
            session.close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
