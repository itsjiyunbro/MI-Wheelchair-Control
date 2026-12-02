# 저장 EEG 재생 시연 안내

## 실행

Windows 배포 폴더의 `시작.cmd`를 실행하면 재생 런처가 열립니다. 처음 사용하는 PC는 Python 3.10 이상을 설치한 뒤 `환경준비.cmd`를 실행합니다. Python 설치 시 tkinter를 함께 설치하세요. 환경 준비는 배포 폴더의 `.venv`에 NumPy와 PyTorch를 설치합니다.

1. 런처의 **Unity 실행 파일**에 `Unity/EEGWheelchairSimulator.exe`를 선택하고 **Unity 실행**을 누릅니다. 이 방식으로 열면 Python 입력 모드로 시작합니다.
2. Unity에서 **START**를 누릅니다. `CONTROL` 글자를 클릭하면 Keyboard와 Python을 전환할 수 있습니다. 전환 시 정지하며 다시 START를 누릅니다.
3. 런처에서 **추론용 Python**에 준비한 `.venv/Scripts/python.exe`를 선택합니다. 모델과 기준값을 설정하고 **모델·파일 점검**으로 확인합니다.
4. **Unity로 재생**을 누릅니다. 종료하거나 중간에 멈추려면 **재생 중지**를 누릅니다. Unity의 STOP은 시뮬레이션을 정지하며, 송신 로그는 계속 기록될 수 있습니다. 새 재생을 시작할 때 Unity에서 RESET → START를 누릅니다.

최종 시연 배포본의 `시작.cmd`는 EEG‑TCNet, 기준값 0.89, `eeg_tcnet_best.pt`, `S007R04_eeg.npy` 및 Trial 시간표를 자동으로 선택합니다. 런처를 소스에서 직접 열 때도 `python replay_launcher.py --preset <JSON 파일 경로>`로 이 설정을 불러올 수 있습니다. 프리셋을 지정하지 않고 처음 실행하면 EEGNet과 기준값 0.90을 사용합니다. EEG NPY와 CSV를 비워 두면 포함된 3개 연동 확인용 윈도를 재생합니다.

## 층 이동

B1에서 시작합니다. 우상단 층 버튼 또는 `PgUp` / `PgDn`으로 층을 선택할 수 있습니다. 층 바로가기를 사용하면 휠체어가 정지합니다. 이동한 층에서 EEG 회전을 재개하려면 Unity에서 **START**를 누릅니다.

승강기를 이용할 때는 **CONTROL**에서 Keyboard를 선택합니다. **START**를 누른 뒤 객실까지 운전하고 층 버튼을 누릅니다. 도착하면 문 쪽을 바라본 상태에서 **START**와 `W`로 하차할 수 있습니다. 이후 **CONTROL**에서 Python을 선택하고 **START**를 눌러 EEG 재생으로 돌아갑니다.

## 기록 선택

- EEG NPY는 기존 전처리와 채널 순서를 적용한 `(N, 9, 320)` 배열입니다. 윈도는 160 Hz의 2초 입력입니다.
- 윈도 CSV를 지정하면 `EEG_Index`, `Trial`, `End_sec_from_event`를 읽습니다. 전처리 스크립트의 `End_sec` 열도 지원합니다.
- Trial 시간표까지 지정하면 녹음 시작 기준의 공백을 유지합니다. 이때 명령 유지 시간을 **0.25초**로 설정합니다.
- Trial 시간표가 없으면 윈도 CSV의 Trial 내부 간격과 기본 Trial 사이 정지 간격을 사용합니다. CSV까지 없으면 지정한 유지 시간으로 모든 윈도를 재생합니다.
- 체크포인트를 비우면 모델별 기본 파일을 사용합니다. 개선 모델을 받으면 같은 모델 구조의 `.pt`와 학습 표준화 통계를 확인합니다. 표준화 통계는 `Python/unity/evaluate/sample/train_channel_mean.npy`, `train_channel_std.npy`입니다.
- **입력에 학습 통계로 표준화를 이미 적용함**은 해당 통계로 미리 표준화한 NPY에만 체크합니다.

## 화면과 로그

런처에는 예측 라벨, confidence, 전송 명령, 진행 시간과 패킷 수가 표시됩니다. Unity의 MOVE와 STEERING으로 실제 주행 상태를 확인합니다. 무응답 제한은 기본 2초이며 제한에 걸리면 `CONNECTED / TIMEOUT STOP`으로 표시됩니다. 새 유효 명령을 받으면 갱신됩니다.

Python 실행 로그는 `%LOCALAPPDATA%/EEGWheelchairSimulator/Sessions/<실행시각>`에 기록됩니다. **실행 로그 폴더** 버튼으로 열 수 있습니다.

| 파일 | 내용 |
|---|---|
| configuration.json | Python·파일 경로, 기준값과 실행 옵션 |
| predictions.json | EEG 인덱스별 예측, confidence, 변환 명령과 제공된 윈도 메타데이터 |
| events.jsonl | 추론, 연결, 전송 시각·순번·예정 시각, 완료·중지·오류 |

Unity 로그는 `Application.persistentDataPath/EEGReplayLogs`에 저장됩니다. 기본 회사·제품명에서는 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/EEGWheelchairSimulator/EEGReplayLogs`입니다. 실제 경로는 Unity Player.log 또는 Editor Console의 `EEG replay telemetry`에서 확인합니다.

Unity CSV는 수신 명령과 실제 적용 명령, sequence, 송신 timestamp, RUNNING 상태, timeout, 위치와 회전각을 기록합니다. 움직임은 약 0.1초 간격으로 기록합니다. Python의 `events.jsonl`과 Unity CSV의 **sequence + sender timestamp**를 맞추면 전송과 적용을 대조할 수 있습니다. 입력 전환, RESET, 연결 종료도 기록됩니다.

## 팀원에게 전달할 파일

배포 폴더 전체를 전달합니다. Unity 실행 파일 옆의 `_Data`, `MonoBleedingEdge`, `UnityPlayer.dll`도 필요합니다. 사용자 환경과 실행 로그는 각 PC에서 생성됩니다. 새 PC에서 실행한 결과는 Python과 Unity 로그를 함께 받아 확인합니다.

Windows 통합 빌드의 `ConvergenceHallB1Scene`에는 B1부터 3F까지 네 층이 포함됩니다. 빌드 진입점은 `EEGWheelchairSimulator.Editor.ConvergenceHallUploadValidation.BuildReplayPlayer`이며 `-replayBuildPath <전체 exe 경로>`를 지정합니다.

## 문제 확인

- `No module named torch/numpy`가 나오면 추론용 Python에 환경준비로 만든 실행 파일을 선택합니다.
- 연결 실패가 나오면 Unity 실행, Python 모드, START, 포트 5055를 확인합니다. Python 송신기는 한 번에 하나만 실행합니다.
- 명령 유지 시간을 늘릴 때는 Unity Inspector의 `Command Timeout Seconds`보다 짧게 설정합니다. 기본 런처는 2초 미만 값을 받습니다.
- 중지 버튼은 추론 중에도 취소를 요청하며, 전송 중에는 STOP을 보낸 뒤 연결을 닫습니다.
