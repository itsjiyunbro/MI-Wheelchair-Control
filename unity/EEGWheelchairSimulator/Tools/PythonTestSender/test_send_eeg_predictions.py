"""Timing regressions; no model files, EEG samples or Unity installation needed."""

import csv
import json
import tempfile
import socket
import subprocess
import sys
import threading
import time
import unittest
from pathlib import Path
from unittest.mock import patch, MagicMock

from send_eeg_predictions import ReplayCancelled, replay_schedule, send
from replay_launcher import replay_arguments


class ReplayTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.windows = Path(self.directory.name) / "windows.csv"
        self.onsets = Path(self.directory.name) / "onsets.csv"
        self.predictions = [("Right", "RIGHT", .95)] * 3
        self.write_windows([(0, 0, 2.5), (1, 0, 2.75), (2, 3, 3.0)])
        self.write_onsets([(0, 0, 0, 160), (3, 12.3, 1968, 160)])

    def write_windows(self, rows):
        with self.windows.open("w", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(["EEG_Index", "Trial", "End_sec_from_event"])
            writer.writerows(rows)

    def write_onsets(self, rows):
        with self.onsets.open("w", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(["Trial", "Onset_sec_from_run_start", "Onset_sample_from_run_start", "Sampling_rate_Hz"])
            writer.writerows(rows)

    def schedule(self):
        return replay_schedule(self.predictions, self.windows, .25, .25, self.onsets)

    def test_absolute_end_times_and_missing_trials_are_preserved(self):
        schedule = self.schedule()
        now = 0
        turns = []
        for prediction, duration in schedule:
            if prediction[1] == "RIGHT":
                turns.append(now)
                self.assertLessEqual(duration, .25)
            now += duration
        for actual, expected in zip(turns, [2.5, 2.75, 15.3]):
            self.assertAlmostEqual(actual, expected)
        self.assertEqual(len(turns), 3)
        self.assertEqual(schedule[3][0][1], "STOP")
        self.assertAlmostEqual(schedule[3][1], 12.3)
        self.assertEqual(schedule[-1], (("Replay complete", "STOP", 0.0), .25))
        self.assertAlmostEqual(now, 15.8)

    def test_removed_window_within_trial_expires_command(self):
        self.write_windows([(0, 0, 2.5), (1, 0, 3.5), (2, 0, 3.75)])
        schedule = self.schedule()
        self.assertEqual(schedule[1][1], .25)
        self.assertEqual(schedule[2], (("No valid window", "STOP", 0.0), .75))

    def test_bad_onsets_rejected_before_connecting(self):
        for rows in [
            [(0, 0, 0, 160)],  # Missing onset for a surviving trial.
            [(0, 0, 0, 160), (0, 4.1, 656, 160)],  # Duplicate trial.
            [(0, 0, 0, 160), (3, 12.3, 1969, 160)],  # Sample/seconds disagreement.
            [(0, 0, 0, 128), (3, 12.3, 1968, 160)],  # Wrong sampling rate.
            [(0, float("nan"), 0, 160), (3, 12.3, 1968, 160)],
        ]:
            with self.subTest(rows=rows):
                self.write_onsets(rows)
                with self.assertRaises(ValueError):
                    self.schedule()

    def test_bad_window_order_or_count_rejected(self):
        for rows in [
            [(1, 0, 2.5), (0, 0, 2.75), (2, 3, 3)],
            [(0, 0, 2.5), (1, 0, 2.5), (2, 3, 3)],
            [(0, 0, 2.5)],
            [(0, 0, 20), (1, 0, 21), (2, 3, 3)],
        ]:
            with self.subTest(rows=rows):
                self.write_windows(rows)
                with self.assertRaises(ValueError):
                    self.schedule()

    def test_onsets_require_windows(self):
        with self.assertRaises(ValueError):
            replay_schedule(self.predictions, None, .25, .25, self.onsets)

    def test_legacy_demo_and_packed_trials_remain_available(self):
        self.assertEqual(replay_schedule(self.predictions, None, 1, .25),
                         [(prediction, 1) for prediction in self.predictions])
        schedule = replay_schedule(self.predictions, self.windows, .25, .25)
        self.assertEqual(len(schedule), 4)
        self.assertEqual(schedule[2], (("Trial gap", "STOP", 0.0), .25))

    def test_sender_uses_deadlines_without_accumulating_send_overhead(self):
        clock = [100.0]
        sent = []

        def transmit(data):
            sent.append((clock[0], json.loads(data)))
            clock[0] += .03  # Socket/logging work must not shift subsequent deadlines.

        def sleep(seconds):
            clock[0] += seconds

        connection = MagicMock()
        connection.__enter__.return_value = connection
        connection.sendall.side_effect = transmit
        with patch("send_eeg_predictions.socket.create_connection", return_value=connection), \
                patch("send_eeg_predictions.time.monotonic", side_effect=lambda: clock[0]), \
                patch("send_eeg_predictions.time.sleep", side_effect=sleep), \
                patch("builtins.print"):
            send([(p, .25) for p in self.predictions], 5055)
        self.assertEqual([round(t - 100, 3) for t, _ in sent], [0, .25, .5])
        self.assertAlmostEqual(clock[0] - 100, .75)
        self.assertEqual([p["sequence"] for _, p in sent], [1, 2, 3])
        self.assertTrue(all(p["command"] == "RIGHT" and p["confidence"] == .95 for _, p in sent))


class SessionTests(unittest.TestCase):
    def test_stop_file_sends_stop_and_leaves_a_cancelled_journal(self):
        with tempfile.TemporaryDirectory() as directory:
            folder = Path(directory)
            predictor = folder / "predict.py"
            predictor.write_text('print(\'{"label":"Right","confidence":0.95}\')', encoding="utf-8")
            stop_file = folder / "cancel.stop"
            session = folder / "session"
            packets = []
            with socket.socket() as listener:
                listener.bind(("127.0.0.1", 0))
                listener.listen()
                listener.settimeout(10)
                port = listener.getsockname()[1]

                def receive():
                    connection, _ = listener.accept()
                    with connection, connection.makefile("r", encoding="utf-8") as stream:
                        for line in stream:
                            packets.append(json.loads(line))
                            if len(packets) == 1:
                                stop_file.touch()

                worker = threading.Thread(target=receive, daemon=True)
                worker.start()
                result = subprocess.run([sys.executable, str(Path(__file__).with_name("send_eeg_predictions.py")),
                                         "--predict-script", str(predictor), "--port", str(port),
                                         "--interval", "8", "--session-dir", str(session), "--stop-file", str(stop_file)],
                                        capture_output=True, text=True, timeout=15)
                worker.join(timeout=2)
            self.assertEqual(result.returncode, 130, result.stderr)
            self.assertFalse(worker.is_alive())
            self.assertEqual([packet["command"] for packet in packets], ["RIGHT", "STOP"])
            events = [json.loads(line) for line in (session / "events.jsonl").read_text().splitlines()]
            self.assertEqual(events[-1]["event"], "cancelled")
            self.assertIn("cancel_stop", [event["event"] for event in events])
            self.assertEqual(json.loads((session / "predictions.json").read_text())[0]["command"], "RIGHT")

    def test_cancel_before_first_packet_uses_sequence_one(self):
        sent = []
        connection = MagicMock()
        connection.__enter__.return_value = connection
        connection.sendall.side_effect = lambda data: sent.append(json.loads(data))
        with patch("send_eeg_predictions.socket.create_connection", return_value=connection), \
                patch("send_eeg_predictions.time.sleep"):
            with self.assertRaises(ReplayCancelled):
                send([(("Right", "RIGHT", 0.95), 1.0)], 5055, stop_requested=lambda: True)
        self.assertEqual(len(sent), 1)
        self.assertEqual((sent[0]["command"], sent[0]["sequence"]), ("STOP", 1))

    def test_cancel_during_inference_terminates_the_child(self):
        with tempfile.TemporaryDirectory() as directory:
            folder = Path(directory)
            script = folder / "slow.py"
            script.write_text("import time\ntime.sleep(30)\n", encoding="utf-8")
            stop = folder / "stop"
            timer = threading.Timer(.5, stop.touch)
            timer.start()
            started = time.monotonic()
            try:
                result = subprocess.run([sys.executable, str(Path(__file__).with_name("send_eeg_predictions.py")),
                                         "--predict-script", str(script), "--stop-file", str(stop)],
                                        capture_output=True, timeout=5)
            finally:
                timer.cancel()
            self.assertEqual(result.returncode, 130)
            self.assertLess(time.monotonic() - started, 4)

    def test_launcher_preserves_paths_and_options_as_individual_arguments(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "EEG 데이터.npy"
            path.touch()
            values = {"python": sys.executable, "model": "eegnet", "threshold": ".90", "interval": ".25",
                      "port": "5055", "input": str(path), "standardized": True}
            args = replay_arguments(values, Path(directory) / "session", Path(directory) / "stop", True)
            self.assertEqual(args[args.index("--input") + 1], str(path))
            self.assertIn("--standardized", args)
            self.assertIn("--check-only", args)
            values["onsets"] = str(path)
            with self.assertRaises(ValueError):
                replay_arguments(values, Path(directory), Path(directory) / "stop")


if __name__ == "__main__":
    unittest.main()
