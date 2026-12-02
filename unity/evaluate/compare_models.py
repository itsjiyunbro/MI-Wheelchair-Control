"""Compare saved EEG models and confidence thresholds with labeled recordings."""

import argparse
from collections import Counter
import csv
from dataclasses import dataclass
import json
from pathlib import Path

import numpy as np

from predict import MODEL_NAMES, SAMPLE, command_label, load_model, load_windows, predict_scores


TRUE_LABELS = ("Rest", "Left", "Right")
COMMAND_LABELS = ("Hold", "Left", "Right")
DEFAULT_THRESHOLDS = (0.70, 0.80, 0.85, 0.90, 0.95)


@dataclass
class Run:
    eeg_path: Path
    labels_path: Path | None
    windows: np.ndarray
    labels: list[str]


def read_labels(path, window_count):
    """Align ground truth by EEG_Index regardless of CSV row order."""
    labels = {}
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream)
        if not {"EEG_Index", "Label_Name"}.issubset(reader.fieldnames or []):
            raise ValueError(f"{path}: expected EEG_Index and Label_Name columns")
        for row in reader:
            try:
                index = int(row["EEG_Index"])
            except (TypeError, ValueError) as error:
                raise ValueError(f"{path}:{reader.line_num}: invalid EEG_Index") from error
            if index in labels or not 0 <= index < window_count:
                raise ValueError(f"{path}:{reader.line_num}: duplicate or out-of-range EEG_Index {index}")
            label = (row["Label_Name"] or "").strip()
            if label not in TRUE_LABELS:
                raise ValueError(f"{path}:{reader.line_num}: Label_Name must be Rest, Left or Right")
            labels[index] = label
    if len(labels) != window_count:
        raise ValueError(f"{path}: found {len(labels)} labels for {window_count} EEG windows")
    return [labels[index] for index in range(window_count)]


def summarize(counts):
    confusion = {
        truth: {command: counts[truth, command] for command in COMMAND_LABELS}
        for truth in TRUE_LABELS
    }
    totals = {truth: sum(commands.values()) for truth, commands in confusion.items()}

    def metric(count, total):
        return {"count": count, "total": total, "rate": count / total if total else None}

    return {
        "confusion": confusion,
        "metrics": {
            "left_correct": metric(confusion["Left"]["Left"], totals["Left"]),
            "right_correct": metric(confusion["Right"]["Right"], totals["Right"]),
            "rest_false_turn": metric(confusion["Rest"]["Left"] + confusion["Rest"]["Right"], totals["Rest"]),
            "left_to_right": metric(confusion["Left"]["Right"], totals["Left"]),
            "right_to_left": metric(confusion["Right"]["Left"], totals["Right"]),
            "hold": metric(sum(row["Hold"] for row in confusion.values()), sum(totals.values())),
        },
    }


def compare(runs, models, thresholds, checkpoints):
    results = []
    for name in models:
        model = load_model(name, checkpoints.get(name))
        # Score each window once per model. All thresholds use the same scores.
        scores = [list(predict_scores(model, run.windows)) for run in runs]
        for threshold in thresholds:
            pooled = Counter()
            run_results = []
            for number, (run, run_scores) in enumerate(zip(runs, scores, strict=True), 1):
                commands = (command_label(label, score, threshold) for label, score in run_scores)
                counts = Counter(zip(run.labels, commands, strict=True))
                pooled.update(counts)
                run_results.append({"run": number, **summarize(counts)})
            results.append({
                "model": name,
                "checkpoint": checkpoints[name].name if name in checkpoints else f"{name}_best.pt",
                "threshold": threshold,
                "pooled": summarize(pooled),
                "runs": run_results,
            })
    return results


def print_summary(report):
    print(f'Dataset: {report["dataset_kind"]} | Runs: {len(report["runs"])} | Windows: {report["window_count"]}')
    labels = ("Left correct", "Right correct", "Rest false turn", "Left -> Right", "Right -> Left", "Hold")
    print(f'{"Model":<18} {"Threshold":>9}', *(f'{label:>19}' for label in labels))
    for row in report["results"]:
        cells = []
        for item in row["pooled"]["metrics"].values():
            counts = f'{item["count"]}/{item["total"]}'
            cells.append(f'{counts} ({item["rate"]:.1%})' if item["total"] else "n/a")
        print(f'{row["model"]:<18} {row["threshold"]:>9g}', *(f'{cell:>19}' for cell in cells))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument("--demo", action="store_true", help="Use the three selected Unity demo windows")
    source.add_argument("--run", action="append", nargs=2, type=Path, metavar=("EEG_NPY", "LABELS_CSV"),
                        help="A labeled recording. Repeat to compare several recordings together.")
    parser.add_argument("--dataset-kind", choices=("diagnostic", "validation", "test"), default="diagnostic",
                        help="Marks how the data are used; the caller is responsible for the split.")
    parser.add_argument("--model", choices=MODEL_NAMES, action="append", help="Repeat to select models. Default: all four.")
    parser.add_argument("--threshold", type=float, action="append", help="Repeat to set thresholds in [0.5, 1].")
    parser.add_argument("--checkpoint", action="append", nargs=2, metavar=("MODEL", "PT_PATH"),
                        help="Override a checkpoint that uses the same model architecture and normalization.")
    parser.add_argument("--standardized", action="store_true", help="All recordings are already standardized.")
    parser.add_argument("--output", type=Path, help="Save pooled and per-run results to a new JSON file.")
    args = parser.parse_args()

    if args.demo and (args.standardized or args.dataset_kind != "diagnostic"):
        parser.error("--demo uses unstandardized diagnostic samples")
    models = list(dict.fromkeys(args.model or MODEL_NAMES))
    thresholds = sorted(set(args.threshold or DEFAULT_THRESHOLDS))
    if any(not 0.5 <= value <= 1.0 for value in thresholds):
        parser.error("--threshold must be between 0.5 and 1.0")
    checkpoints = {}
    for name, filename in args.checkpoint or []:
        if name not in models or name in checkpoints:
            parser.error("--checkpoint must name a selected model only once")
        checkpoints[name] = Path(filename)

    try:
        if args.demo:
            path = SAMPLE / "X_test_unstd_sample.npy"
            runs = [Run(path, None, load_windows(path), ["Left", "Rest", "Right"])]
        else:
            runs = []
            seen = set()
            for eeg_path, labels_path in args.run:
                resolved_path = eeg_path.resolve()
                if resolved_path in seen:
                    raise ValueError(f"Duplicate EEG input: {eeg_path}")
                seen.add(resolved_path)
                windows = load_windows(eeg_path, args.standardized)
                runs.append(Run(eeg_path, labels_path, windows, read_labels(labels_path, len(windows))))

        report = {
            "dataset_kind": args.dataset_kind,
            "selected_demo_samples": args.demo,
            "window_count": sum(len(run.labels) for run in runs),
            "runs": [
                {
                    "run": number,
                    "eeg": run.eeg_path.name,
                    "labels": run.labels_path.name if run.labels_path else None,
                    "true_counts": {label: run.labels.count(label) for label in TRUE_LABELS},
                }
                for number, run in enumerate(runs, 1)
            ],
            "results": compare(runs, models, thresholds, checkpoints),
        }
        if args.output is not None:
            with args.output.open("x", encoding="utf-8") as stream:
                json.dump(report, stream, ensure_ascii=False, indent=2, allow_nan=False)
                stream.write("\n")
        print_summary(report)
    except (OSError, ValueError, RuntimeError) as error:
        parser.exit(1, f"Comparison failed: {error}\n")


if __name__ == "__main__":
    main()
