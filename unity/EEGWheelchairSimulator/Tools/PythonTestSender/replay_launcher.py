"""Desktop launcher for saved EEG replay. Uses the selected Python for inference."""

import argparse
from datetime import datetime
import json
import math
import os
from pathlib import Path
import queue
import subprocess
import sys
import threading
import time
import tkinter as tk
from tkinter import filedialog, messagebox, ttk


HERE = Path(__file__).resolve().parent
EVALUATE = HERE.parents[2] / "evaluate"
MODELS = ("eegnet", "shallow_convnet", "eeg_tcnet", "lmda")
STATE = Path(os.environ.get("LOCALAPPDATA", str(Path.home()))) / "EEGWheelchairSimulator"


def read_preset(path):
    """Resolve a portable replay preset's file paths beside the JSON file."""
    path = Path(path).resolve()
    preset = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(preset, dict):
        raise ValueError("재생 설정은 JSON 객체여야 합니다.")
    settings = {}
    for name in ("model", "threshold", "interval", "port", "standardized"):
        if name in preset:
            settings[name] = preset[name]
    for name in ("input", "windows", "onsets", "checkpoint", "unity"):
        if name in preset:
            settings[name] = str((path.parent / preset[name]).resolve()) if preset[name] else ""
    return settings


def replay_arguments(settings, session, stop_file, check_only=False):
    """Build argv as separate arguments so spaces and Korean paths stay intact."""
    python = Path(settings["python"])
    if not python.is_file():
        raise ValueError("Python 실행 파일을 선택하세요.")
    for name in ("input", "windows", "onsets", "checkpoint"):
        if settings.get(name) and not Path(settings[name]).is_file():
            raise ValueError(f"파일을 찾을 수 없습니다: {settings[name]}")
    if settings.get("onsets") and not settings.get("windows"):
        raise ValueError("Trial 시간표를 쓰려면 윈도 CSV도 선택하세요.")
    threshold = float(settings["threshold"])
    interval = float(settings["interval"])
    port = int(settings["port"])
    if not math.isfinite(threshold) or not .5 <= threshold <= 1:
        raise ValueError("기준값은 0.50부터 1.00까지 입력하세요.")
    if not math.isfinite(interval) or not 0 < interval < 2:
        raise ValueError("명령 유지 시간은 0초 초과, 기본 무응답 제한인 2초 미만으로 설정하세요.")
    if not 1 <= port <= 65535 or settings["model"] not in MODELS:
        raise ValueError("포트 또는 모델을 확인하세요.")
    args = [str(python), "-u", str(HERE / "send_eeg_predictions.py"), "--port", str(port),
            "--interval", str(interval), "--session-dir", str(session), "--stop-file", str(stop_file)]
    for field, flag in (("windows", "--windows-csv"), ("onsets", "--trial-onsets-csv")):
        if settings.get(field):
            args.extend([flag, settings[field]])
    if check_only:
        args.append("--check-only")
    args.extend(["--", "--model", settings["model"], "--threshold", str(threshold)])
    for field, flag in (("input", "--input"), ("checkpoint", "--checkpoint")):
        if settings.get(field):
            args.extend([flag, settings[field]])
    if settings.get("standardized"):
        args.append("--standardized")
    return args


class Launcher:
    def __init__(self, root, preset=None):
        self.root = root
        self.root.title("저장 EEG 재생")
        self.root.geometry("940x810")
        self.process = None
        self.stop_file = None
        self.events = queue.Queue()
        self.session = None
        self.closing = False
        self.replay_started = None
        self.total_seconds = 0
        python = Path(sys.executable).with_name("python.exe") if Path(sys.executable).name.lower() == "pythonw.exe" else Path(sys.executable)
        defaults = {"python": str(python), "model": "eegnet", "threshold": "0.90",
                    "interval": "1.0", "port": "5055", "input": "", "windows": "",
                    "onsets": "", "checkpoint": "", "unity": "", "standardized": False}
        try:
            saved = json.loads((STATE / "launcher.json").read_text(encoding="utf-8"))
            defaults.update({key: saved[key] for key in defaults if key in saved})
        except (OSError, ValueError, TypeError):
            pass
        if not Path(defaults["python"]).is_file():
            defaults["python"] = str(python)
        if preset is not None:
            defaults.update(preset)
        self.settings = {key: tk.BooleanVar(value=value) if isinstance(value, bool) else tk.StringVar(value=value)
                         for key, value in defaults.items()}
        frame = ttk.Frame(root, padding=18)
        frame.pack(fill="both", expand=True)
        frame.columnconfigure(1, weight=1)
        ttk.Label(frame, text="저장 EEG 모델 예측을 Unity로 재생", font=("맑은 고딕", 17, "bold")).grid(
            row=0, column=0, columnspan=3, sticky="w", pady=(0, 12))
        labels = [("python", "추론용 Python"), ("unity", "Unity 실행 파일"), ("input", "EEG NPY"),
                  ("windows", "윈도 CSV"), ("onsets", "Trial 시작 시간표"), ("checkpoint", "모델 체크포인트")]
        for row, (key, title) in enumerate(labels, 1):
            ttk.Label(frame, text=title).grid(row=row, column=0, sticky="w", pady=5, padx=(0, 10))
            ttk.Entry(frame, textvariable=self.settings[key]).grid(row=row, column=1, sticky="ew")
            ttk.Button(frame, text="선택", command=lambda k=key: self.browse(k)).grid(row=row, column=2, padx=(8, 0))
        ttk.Label(frame, text="EEG를 비워두면 포함된 3개 시연 샘플을 씁니다. 체크포인트를 비우면 기본 모델을 씁니다.").grid(
            row=7, column=0, columnspan=3, sticky="w", pady=(6, 12))
        options = ttk.Frame(frame)
        options.grid(row=8, column=0, columnspan=3, sticky="ew")
        for col, (key, title) in enumerate((("model", "모델"), ("threshold", "기준값"),
                                           ("interval", "명령 유지 초"), ("port", "포트"))):
            ttk.Label(options, text=title).grid(row=0, column=col, sticky="w", padx=(0, 20))
            if key == "model":
                widget = ttk.Combobox(options, textvariable=self.settings[key], values=MODELS, state="readonly", width=20)
            else:
                widget = ttk.Entry(options, textvariable=self.settings[key], width=12)
            widget.grid(row=1, column=col, sticky="w", padx=(0, 20), pady=(3, 8))
        ttk.Checkbutton(frame, text="입력에 학습 통계로 표준화를 이미 적용함", variable=self.settings["standardized"]).grid(
            row=9, column=0, columnspan=3, sticky="w")
        ttk.Label(frame, text="Unity에서 Python 입력을 선택하고 START를 누른 뒤 재생하세요. 시간표 재생의 유지 시간은 0.25초를 권장합니다.",
                  wraplength=850).grid(row=10, column=0, columnspan=3, sticky="w", pady=(8, 10))
        buttons = ttk.Frame(frame)
        buttons.grid(row=11, column=0, columnspan=3, sticky="w")
        self.start_button = ttk.Button(buttons, text="Unity로 재생", command=self.start)
        self.start_button.pack(side="left", padx=(0, 8))
        self.check_button = ttk.Button(buttons, text="모델·파일 점검", command=lambda: self.start(True))
        self.check_button.pack(side="left", padx=8)
        self.stop_button = ttk.Button(buttons, text="재생 중지", command=self.stop, state="disabled")
        self.stop_button.pack(side="left", padx=8)
        ttk.Button(buttons, text="Unity 실행", command=self.open_unity).pack(side="left", padx=8)
        ttk.Button(buttons, text="실행 로그 폴더", command=self.open_logs).pack(side="left", padx=8)
        self.status = tk.StringVar(value="대기 중")
        self.command = tk.StringVar(value="예측 · confidence · 전송 명령")
        ttk.Label(frame, textvariable=self.status, font=("맑은 고딕", 12, "bold")).grid(
            row=12, column=0, columnspan=3, sticky="w", pady=(16, 5))
        ttk.Label(frame, textvariable=self.command).grid(row=13, column=0, columnspan=3, sticky="w")
        self.progress = ttk.Progressbar(frame, maximum=100)
        self.progress.grid(row=14, column=0, columnspan=3, sticky="ew", pady=10)
        self.log = tk.Text(frame, height=9, wrap="word", state="disabled")
        self.log.grid(row=15, column=0, columnspan=3, sticky="nsew")
        frame.rowconfigure(15, weight=1)
        self.root.protocol("WM_DELETE_WINDOW", self.close)
        self.root.after(100, self.poll)

    def values(self):
        return {key: variable.get() for key, variable in self.settings.items()}

    def browse(self, key):
        types = [("모든 파일", "*.*")]
        if key in ("python", "unity"):
            types = [("실행 파일", "*.exe"), ("모든 파일", "*.*")]
        filename = filedialog.askopenfilename(filetypes=types)
        if filename:
            self.settings[key].set(filename)

    def start(self, check_only=False):
        if self.process is not None:
            return
        try:
            settings = self.values()
            session = STATE / "Sessions" / datetime.now().strftime("%Y%m%d-%H%M%S-%f")
            session.parent.mkdir(parents=True, exist_ok=True)
            self.stop_file = session.parent / (session.name + ".stop")
            args = replay_arguments(settings, session, self.stop_file, check_only)
            (STATE / "launcher.json").write_text(json.dumps(settings, ensure_ascii=False, indent=2), encoding="utf-8")
            env = os.environ.copy()
            env["PYTHONIOENCODING"] = "utf-8"
            self.process = subprocess.Popen(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                            text=True, encoding="utf-8", errors="replace", env=env,
                                            creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
            self.session = session
            self.status.set("모델 추론 중")
            self.replay_started = None
            self.progress["value"] = 0
            self.start_button["state"] = self.check_button["state"] = "disabled"
            self.stop_button["state"] = "normal"
            threading.Thread(target=self.read_output, args=(self.process,), daemon=True).start()
        except (OSError, ValueError) as error:
            messagebox.showerror("실행 확인", str(error))

    def read_output(self, process):
        for line in process.stdout:
            self.events.put(("line", line.rstrip()))
        process.stdout.close()
        self.events.put(("exit", process.wait()))

    def poll(self):
        try:
            while True:
                kind, value = self.events.get_nowait()
                if kind == "exit":
                    self.status.set({0: "완료", 130: "중지됨"}.get(value, f"실패 · 종료 코드 {value}"))
                    if value == 0:
                        self.progress["value"] = 100
                    self.process = None
                    self.replay_started = None
                    self.start_button["state"] = self.check_button["state"] = "normal"
                    self.stop_button["state"] = "disabled"
                    if self.stop_file:
                        self.stop_file.unlink(missing_ok=True)
                    if self.closing:
                        self.root.destroy()
                        return
                elif value.startswith("REPLAY_EVENT "):
                    event = json.loads(value.removeprefix("REPLAY_EVENT "))
                    if event["event"] == "ready":
                        self.status.set(f"추론 완료 · {event['windows']}개 윈도 · {event['total_seconds']:.1f}초")
                    elif event["event"] == "failed":
                        self.command.set(event["message"])
                    elif event["event"] == "connected":
                        self.replay_started = time.monotonic()
                        self.total_seconds = event["total_seconds"]
                    if event["event"] == "sent":
                        elapsed, total = event["elapsed_seconds"], event["total_seconds"]
                        self.status.set(f"재생 중 · {elapsed:.1f} / {total:.1f}초 · {event['sequence']}/{event['packet_count']} 패킷")
                        self.progress["value"] = min(100, elapsed / max(total, .001) * 100)
                        self.command.set(f"{event['label']} · {event['confidence']:.1%} → 전송 {event['command']}")
                else:
                    self.log["state"] = "normal"
                    self.log.insert("end", value + "\n")
                    if int(self.log.index("end-1c").split(".")[0]) > 500:
                        self.log.delete("1.0", "100.0")
                    self.log.see("end")
                    self.log["state"] = "disabled"
        except queue.Empty:
            pass
        if self.replay_started is not None and self.total_seconds > 0:
            self.progress["value"] = min(100, (time.monotonic() - self.replay_started) / self.total_seconds * 100)
        self.root.after(100, self.poll)

    def stop(self):
        if self.process is not None and self.stop_file:
            try:
                self.stop_file.touch()
                self.status.set("중지 처리 중")
            except OSError as error:
                messagebox.showerror("중지 확인", str(error))

    def close(self):
        if self.process is not None:
            self.closing = True
            self.stop()
        else:
            self.root.destroy()

    def open_unity(self):
        try:
            exe = Path(self.settings["unity"].get())
            if not exe.is_file() or exe.suffix.lower() != ".exe":
                raise ValueError("빌드된 Unity 실행 파일을 선택하세요.")
            subprocess.Popen([str(exe), "-eegReplay"], cwd=exe.parent)
        except (OSError, ValueError) as error:
            messagebox.showerror("Unity 실행", str(error))

    def open_logs(self):
        try:
            folder = self.session if self.session and self.session.is_dir() else STATE
            folder.mkdir(parents=True, exist_ok=True)
            os.startfile(folder)
        except OSError as error:
            messagebox.showerror("로그 폴더", str(error))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preset", type=Path, help="Replay settings with paths relative to the JSON file")
    args = parser.parse_args()
    try:
        preset = read_preset(args.preset) if args.preset else None
    except (OSError, ValueError, TypeError) as error:
        root = tk.Tk()
        root.withdraw()
        messagebox.showerror("시연 설정 확인", str(error))
        root.destroy()
        raise SystemExit(1)
    Launcher(tk.Tk(), preset).root.mainloop()
