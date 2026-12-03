import argparse
import json
import sys
from importlib import import_module
from pathlib import Path

import numpy as np
import torch

EVALUATE = Path(__file__).resolve().parent
ROOT = EVALUATE.parents[1]
SAMPLE = EVALUATE / "sample"
LOCAL_PROJECT = ROOT / "model_train_compare_folder"
sys.path.insert(0, str(ROOT))
MODEL_NAMES = ("eegnet", "shallow_convnet", "eeg_tcnet", "lmda")
LABELS = ("Left", "Right")
INPUT_SHAPE = (9, 320)


def load_model(name, checkpoint=None):
    if LOCAL_PROJECT.is_dir():
        package = "model_train_compare_folder.models.architectures"
        checkpoints = LOCAL_PROJECT / "colab" / "checkpoints"
    else:
        package = "models.architectures"
        checkpoints = ROOT / "models" / "checkpoints"
    module = import_module(f"{package}.{name}")
    model = getattr(module, f"create_{name}")()
    path = checkpoint if checkpoint is not None else checkpoints / f"{name}_best.pt"
    model.load_state_dict(torch.load(path, map_location="cpu", weights_only=True))
    return model.eval()


@torch.inference_mode()
def predict_scores(model, windows):
    for batch in np.array_split(windows, (len(windows) + 63) // 64):
        inputs = torch.tensor(batch, dtype=torch.float32)
        probabilities = model(inputs.unsqueeze(1)).softmax(dim=1)
        scores, classes = probabilities.max(dim=1)
        if not torch.isfinite(scores).all():
            raise ValueError("The model returned non-finite confidence scores.")
        for score, index in zip(scores.tolist(), classes.tolist()):
            yield LABELS[index], score


def command_label(label, confidence, threshold):
    return label if confidence >= threshold else "Hold"


def predict(model, windows, threshold=0.90):
    for label, score in predict_scores(model, windows):
        yield {"label": command_label(label, score, threshold), "confidence": score}


def load_windows(path, standardized=False):
    windows = np.load(path, allow_pickle=False)
    if windows.shape == INPUT_SHAPE:
        windows = windows[np.newaxis]
    if windows.ndim != 3 or windows.shape[1:] != INPUT_SHAPE or len(windows) == 0:
        raise ValueError(f"{path}: expected (9, 320) or (N, 9, 320) with N > 0")
    if windows.dtype.kind not in "fiu" or not np.isfinite(windows).all():
        raise ValueError(f"{path}: expected finite real EEG values")

    if not standardized:
        mean = np.load(SAMPLE / "train_channel_mean.npy", allow_pickle=False)
        std = np.load(SAMPLE / "train_channel_std.npy", allow_pickle=False)
        windows = (windows - mean) / std
    return windows


def main():
    parser = argparse.ArgumentParser(description="Standardize saved EEG and predict Unity commands.")
    parser.add_argument("--model", choices=MODEL_NAMES, default="eegnet")
    parser.add_argument("--checkpoint", type=Path)
    parser.add_argument("--input", type=Path, default=SAMPLE / "X_test_unstd_sample.npy")
    parser.add_argument("--standardized", action="store_true", help="Skip standardization for an already standardized input file.")
    parser.add_argument("--threshold", type=float, default=0.90)
    args = parser.parse_args()

    if not 0.5 <= args.threshold <= 1.0:
        parser.error("--threshold must be between 0.5 and 1.0")

    try:
        windows = load_windows(args.input, args.standardized)
    except (OSError, ValueError) as error:
        parser.error(str(error))

    model = load_model(args.model, args.checkpoint)
    for result in predict(model, windows, args.threshold):
        print(json.dumps(result), flush=True)


if __name__ == "__main__":
    main()
