# Cloud (Adafruit IO) và Docker

Game không giữ API key. Service `api` (FastAPI, trong Docker) nhận sự kiện từ game qua `http://127.0.0.1:8080`, giữ key Adafruit IO và đẩy dữ liệu lên feed với tốc độ dưới giới hạn 30 điểm/phút của gói miễn phí.

```
TheLastShift.exe ──POST /v1/events──▶ api (Docker) ──X-AIO-Key──▶ Adafruit IO feeds ──▶ dashboard
```

## Chạy lần đầu

1. Tạo tài khoản io.adafruit.com, lấy username và key ở biểu tượng chìa khóa.
2. Ở thư mục gốc repo: `cp .env.example .env` rồi điền `AIO_USERNAME`, `AIO_KEY` và một chuỗi ngẫu nhiên cho `GAME_TOKEN`.
3. `docker compose build api`
4. `docker compose run --rm api pytest -q` (test trong container)
5. `docker compose run --rm api python -m app.setup_feeds` tạo group `thelastshift`, 6 feed và dashboard `the-last-shift`. Chạy lại không tạo trùng.
6. `docker compose up -d api`, kiểm tra `curl http://127.0.0.1:8080/health`.
7. Chạy game: `TheLastShift.exe -echo-scanner ... -tls-cloud-token <GAME_TOKEN>` (hoặc đặt biến môi trường `TLS_CLOUD_TOKEN`).

Chưa điền key thì api chạy ở chế độ **dry-run**: nhận và kiểm tra sự kiện, ghi log, không gọi Adafruit. Xem dữ liệu gần nhất ở `GET /v1/status` (gửi kèm header `X-Game-Token`).

## Feeds

| Feed (`thelastshift.*`) | Nguồn trong game | Block trên dashboard |
|---|---|---|
| `mission-events` | Qua mỗi màn, giải mạch (điện thoại hoặc bàn PC), kết thúc lượt | Stream |
| `recognition-label` | Mọi dự đoán hợp lệ từ ECHO Scanner, kể cả bị từ chối | Text |
| `recognition-confidence` | Độ tin cậy 0–100% của dự đoán đó | Gauge + line chart |
| `score-stem`, `score-logic`, `score-ai` | Bảng năng lực cuối game (`LearningAssessment`) | 3 gauge |

## Sự kiện game gửi (`POST /v1/events`)

Schema đầy đủ ở `services/api/app/events.py`; phía Unity dựng body trong `CloudEvents.cs`, gửi bằng `CloudReporter.cs`.

| `type` | Trường riêng |
|---|---|
| `mission.stage_completed` | `stage`, `elapsedSeconds` |
| `recognition.result` | `label` (bộ nhãn trong INTEGRATION_CONTRACT), `confidence` 0–1, `accepted`, `modelVersion` |
| `circuit.completed` | `attempts`, `durationMs`, `source` = `phone_ar` hoặc `pc_bench` |
| `competency.report` | `stem`, `logic`, `aiLiteracy` (0–100 hoặc null) |
| `run.finished` | `status` = `Completed`, `GameOver`, `Quit`; `durationSeconds` |

Mọi sự kiện có `runId` và `occurredAtUtc`. Trường lạ hoặc giá trị ngoài miền trả về 422.

## Tùy chọn phía game

- `-tls-cloud-url http://host:8080` đổi địa chỉ api (mặc định 127.0.0.1:8080).
- `-tls-cloud-off` tắt gửi.
- Test tự động chạy batch mode không gọi mạng, trừ khi truyền `-tls-cloud-url`.
- api tắt hoặc lỗi: game chỉ ghi một cảnh báo trong log, gameplay không bị ảnh hưởng.

## Đổi cổng api

Unity MCP cũng nghe ở 8080. Máy nào có cả hai thì đặt `API_PORT=8081` trong `.env`, rồi chạy game với `-tls-cloud-url http://127.0.0.1:8081` (hoặc biến môi trường `TLS_CLOUD_URL`). Trong Unity Editor, đặt `TLS_CLOUD_URL` và `TLS_CLOUD_TOKEN` cho tài khoản Windows rồi mở lại Unity Hub.

## Image `ml`

Service `ml` nằm trong profile `ml`, không khởi động cùng `docker compose up`. Image chứa đúng phiên bản trong `ml/room204/requirements.txt` (TensorFlow, Keras, tf2onnx, ONNX Runtime, Pillow) và ffmpeg, chạy trên CPU.

1. Đặt ảnh và manifest vào `./data`. Kết quả ra `./ml-output`. Cả hai thư mục đã có trong `.gitignore`.
2. `docker compose --profile ml build ml`
3. Huấn luyện theo các lệnh ở [ROOM204_DL.md](ROOM204_DL.md), thay `python ml/room204/` bằng `docker compose run --rm ml`, đường dẫn `data/` thành `/data/` và thư mục output thành `/output/...`.
4. `docker compose run --rm ml evaluation_report.py --evaluation /output/release/evaluation.json --output /output/report` tạo `EVALUATION.md` và ảnh confusion matrix.
