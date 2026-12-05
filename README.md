# MI-Wheelchair-Control

A virtual wheelchair control system based on motor imagery EEG.

## Overview

This project classifies motor imagery EEG signals and uses the prediction results to control the direction of a virtual wheelchair in Unity 3D.

The dataset is the [PhysioNet EEG Motor Movement/Imagery Dataset](https://physionet.org/content/eegmmidb/1.0.0/). Left-hand and right-hand motor imagery are used as the main control inputs, while rest data is kept separately for later use in a hold/straight decision.

The Unity demo replays steering predictions from recorded EEG in chronological order. The repository includes EEG preprocessing, model training and evaluation, and the Unity simulator.

## System Flow

```text
Recorded EEG (.edf)
        ↓
EEG preprocessing and windowing
        ↓
Saved EEG windows and recording timestamps
        ↓
Motor imagery inference
        ↓
Left / Right / Hold prediction
        ↓
Timed TCP replay of LEFT / RIGHT / STOP
        ↓
Virtual wheelchair control
```

## Dataset

- Dataset: PhysioNet EEG Motor Movement/Imagery Dataset
- Sampling rate: 160 Hz
- Motor imagery runs: R04, R08, R12
- T1: Left-hand motor imagery
- T2: Right-hand motor imagery
- T0: Rest

The repository includes sample EEG windows, trained checkpoints, and [model evaluation results](models/results/2026-11-03/README.md). Keep the full EDF dataset and generated training arrays locally. By default, the training scripts expect preprocessed arrays under:

```text
data/BCI_EEG_Preprocessed_Data_103Subjects/
```

If the arrays are stored elsewhere, set `MI_WHEELCHAIR_DATA_DIR` or pass `--data-dir` to the model scripts.

## Preprocessing

Selected sensorimotor channels:

```text
FC3  FCz  FC4
C3   Cz   C4
CP3  CPz  CP4
```

Main settings:

- 8–30 Hz causal Butterworth band-pass filter
- 2 s input window (320 samples)
- 0.25 s step (40 samples)
- Subject-wise train / validation / test split
- T1 and T2 for left/right classification
- T0 stored separately for rest-state evaluation
- No cosine tapering
- No baseline correction in the main streaming pipeline

See the [preprocessing code and notes](preprocessing/) for the dataset preparation workflow.

## Models

The repository includes CSP + LDA, SVM, EEGNet, ShallowConvNet, EEG-TCNet, and LMDA-Net. See [model training and evaluation](models/README.md) for instructions.

## Run the Unity Demo

1. Open `unity/EEGWheelchairSimulator` in Unity Hub using Unity **6000.3.24f1**.
2. Open `Assets/Scenes/ConvergenceHallB1Scene.unity`, enter Play mode, and press **START**. The scene includes Convergence Hall B1 through 3F, connected by elevators and staircases.
3. Use **Keyboard** for driving, or select **Python**, press **START**, and follow the [EEG replay guide](unity/EEGWheelchairSimulator/Docs/EEGReplay-RunGuide.md) to send steering commands.

The [Unity setup guide](unity/README.md) explains the controls and bundled three-window sample. The final demonstration uses EEG-TCNet at a 0.89 confidence threshold with the S007R04 recording and its timing files supplied with the demo package. Replay runs inference on saved, preprocessed EEG windows and schedules the resulting commands using their recording-relative times.

## Repository Structure

```text
MI-Wheelchair-Control/
├── data/             # Local-only preprocessed arrays, ignored by Git
├── preprocessing/   # EEG loading, filtering, windowing, dataset preparation
├── models/          # CSP+LDA, EEGNet, ShallowConvNet and model experiments
├── realtime/        # Real-time EEG design notes
├── communication/   # Python–Unity interface design notes
├── unity/           # Unity 3D virtual wheelchair project
└── docs/            # Project notes, preprocessing plans, and references
```

## Project Goal

The goal is to build an end-to-end BCI demonstration in which motor imagery EEG is processed, classified, and translated into directional commands for a virtual wheelchair.

The first implementation focuses on left and right steering. The system will later be evaluated in terms of classification accuracy, F1-score, and end-to-end response time.

## License

This project is released under the MIT License.
