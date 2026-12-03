# Unity 연동용 EEG 추론

이 폴더에서 아래 명령을 실행하면 저장된 EEG 샘플을 EEGNet으로 추론합니다. 모델 정의는 저장소 루트의 `models/architectures`에서 불러옵니다.

```powershell
python -m pip install -r requirements.txt
python predict.py
python predict.py --model shallow_convnet
python predict.py --model eeg_tcnet
python predict.py --model lmda
```

표준 출력에는 입력 윈도 순서대로 한 줄에 JSON 객체 하나를 출력합니다.

```json
{"label": "Left", "confidence": 0.95}
{"label": "Hold", "confidence": 0.73}
{"label": "Right", "confidence": 0.97}
```

- `Left`는 좌회전, `Right`는 우회전, `Hold`는 회전 명령 보류입니다.
- `confidence`는 좌·우 소프트맥스 값 중 큰 값입니다. 기본 기준값 0.90 미만이면 `Hold`를 출력합니다. `--threshold`로 기준값을 변경할 수 있습니다.
- `sample/X_test_unstd_sample.npy`에는 표준화 전 실제 EEG 윈도 3개가 들어 있습니다. EEGNet에서 `Left → Hold → Right`를 확인하도록 좌·우 테스트 데이터와 휴식 테스트 데이터에서 각각 골랐습니다. 각 윈도는 연속된 기록에서 잘라낸 시퀀스가 아니며 다른 모델에서는 출력이 달라질 수 있습니다.
- `predict.py`는 `sample/train_channel_mean.npy`와 `sample/train_channel_std.npy`를 불러와 채널별로 `(입력 - 평균) / 표준편차`를 계산한 뒤 모델에 넣습니다. 두 통계 파일은 학습 데이터에서 계산한 값입니다.
- `--input`으로 다른 EEG 파일을 지정할 수 있습니다. 학습 데이터와 같은 필터 및 채널 순서를 적용한 NumPy 배열을 사용합니다. 입력 형태는 `(9, 320)` 또는 `(N, 9, 320)`입니다. 이미 같은 통계로 표준화한 입력에는 `--standardized`를 함께 지정합니다.
- 기본 체크포인트는 저장소 루트의 `models/checkpoints`에서 불러옵니다. `--checkpoint`로 직접 지정할 수 있습니다.
- 이 스크립트는 JSON을 표준 출력에 기록합니다. [Unity 재생 송신기](../EEGWheelchairSimulator/Docs/EEGReplay-RunGuide.md)가 결과를 읽어 `LEFT` / `RIGHT` / `STOP` TCP 명령으로 변환합니다.

## 모델과 기준값 비교

`compare_models.py`는 `predict.py`와 같은 전처리, 체크포인트, 명령 변환을 사용합니다. 모델마다 EEG 윈도의 점수를 한 번 계산하고 각 기준값을 동일한 점수에 적용합니다. 아래 명령은 이 폴더에서 실행합니다.

```powershell
# 3개 시연 윈도로 실행 확인
python compare_models.py --demo

# 라벨이 포함된 여러 기록을 같은 조건으로 비교
python compare_models.py --run run01_eeg.npy run01_windows.csv --run run02_eeg.npy run02_windows.csv --dataset-kind validation --output validation.json

# 모델과 기준값을 확정한 뒤 별도 테스트 기록 평가
python compare_models.py --run test_eeg.npy test_windows.csv --dataset-kind test --model eegnet --threshold 0.90 --output test.json
```

마지막 명령의 EEGNet과 0.90은 사용 예시입니다. 기본 비교 대상은 EEGNet, ShallowConvNet, EEG-TCNet, LMDA이고 기준값은 0.70, 0.80, 0.85, 0.90, 0.95입니다. 개선된 체크포인트를 비교하려면 `--checkpoint eegnet <파일경로>`를 지정합니다. 같은 모델 구조와 정규화 통계를 사용한 체크포인트여야 합니다. 모든 입력에 학습 통계로 이미 표준화를 적용했다면 `--standardized`를 지정합니다.

기록마다 EEG 배열 `(N, 9, 320)`과 `EEG_Index,Label_Name` 열이 있는 CSV가 필요합니다. 인덱스는 0부터 시작하는 배열 순서이며 각 윈도에 `Rest`, `Left`, `Right` 중 하나의 라벨을 부여합니다. S009R08처럼 다른 열이 있어도 두 열만 읽습니다. 비교에는 Trial 시작 시간표가 필요하지 않습니다.

출력에는 좌·우 정방향 명령률, 휴식 중 회전 오명령률, 좌→우 및 우→좌 오류율, 전체 Hold 비율이 포함됩니다. 각 비율은 해당 정답의 윈도 수를 분모로 계산합니다. Hold 비율의 분모는 전체 윈도 수입니다. 해당 정답이 없으면 `n/a`로 표시합니다. JSON에는 전체 집계와 기록별 집계, 정답 대 명령의 **3×3 건수표**가 함께 저장됩니다. `--output`에는 새 파일명을 지정하세요.

검증과 최종 테스트를 나눌 때는 같은 기록의 겹치는 윈도가 두 집합에 들어가지 않도록 기록 단위로 구분하세요. 새 사용자에게 적용하는 성능을 보려면 참가자 단위로 구분합니다. 검증 집합에서 모델과 기준값을 결정하고, 그 설정으로 테스트 집합을 한 번 평가합니다. `--dataset-kind`는 결과에 용도를 기록합니다. 배포용 시연 윈도 3개는 연결과 집계 확인용입니다.
