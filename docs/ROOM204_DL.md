# Nhận diện vật phòng 204

Bản `echo-room204-mnv2-1.1.0` theo hợp đồng ECHO Scanner chốt ngày 10/12. Thứ tự ONNX khớp `ScannerLabels.All` gồm `battery_aa`, `battery_aaa`, `cable`, `key`, `plastic_card`, `flashlight` và `other`.

Adapter cho qua bước nhận diện khi nhãn có điểm cao nhất là AA hoặc AAA, điểm nhãn đạt `batteryAaMinConfidence`, tổng điểm AA và AAA đạt `minPowerMass` và tổng đó vượt điểm nhãn ngoài nhóm cao nhất ít nhất `minPowerMargin`. Điểm `confidence` gửi PC vẫn là điểm softmax của nhãn dự đoán. Manifest cũ có `minPowerMass` bằng 0 hoặc bỏ trống tiếp tục dùng điểm nhãn cho phép so `minPowerMargin`.

## Build APK kiểm thử độc lập

Từ thư mục gốc repo, dùng PowerShell 7 với Unity 6000.5.6f1 và module Android Build Support. Script tạo project thử trong thư mục trống, nhúng model từ nhánh và build APK ARM64 cho Android 8.0 trở lên.

```powershell
$room204TestFolder = Join-Path $env:TEMP 'Room204-Scanner-Test'
& ./ml/room204/android-test/prepare_android_test.ps1 `
  -TestProject (Join-Path $room204TestFolder 'Unity') `
  -Apk (Join-Path $room204TestFolder 'ECHO-Scanner-204-test-1.1.1.apk')
```

Cài `ECHO Scanner 204 Test`, bật camera, chọn nhãn của vật thật rồi bấm **Quét**. Ghi cả nhãn dự đoán và trạng thái qua bước. Thử AA, AAA, một vật sai loại và khung trống trước khi ghép vào scene AR.

## Ghép vào EchoScanner

Thêm tham chiếu assembly TheLastShift.Room204.Android trong assembly app. Gán Room204/Android/Models/room204_scanner.bytes và room204_model_manifest.json vào hai `TextAsset` dùng để tạo `Room204RecognitionAdapter` trên luồng Unity. Tạo thêm Room204ArFrameSource để lấy khung từ `ARCameraManager` đang chạy trong app của Khoa.

1. Khi snapshot PC ở RecognizeAA, gọi `TryOpenLease` với ID nguyên dương tăng dần cho từng lease của adapter.
2. Khi người chơi quét, gọi `Room204ArFrameSource.TrySubmitLatest` với `ARCameraManager` và lease đang hoạt động. Truyền góc xoay đúng chiều hiển thị và thứ tự hàng pixel của provider. Mặc định hàng đầu là hàng trên. Vùng quét là ô vuông ở tâm ảnh. Hàm lấy `XRCpuImage`, đổi sang RGBA32 và giải phóng ảnh gốc trước khi quay lại.
3. Gọi `ProcessPendingFrame` rồi lấy observation bằng `TryTakeResult`. Trước khi tạo `recognition.result`, kiểm tra `phaseToken` và lease còn đúng lượt. Dùng observation.Payload cho payload và observation.ToReadout() cho UI. Gọi Debug.Log(observation.ToBenchmarkLogLine()) trong lượt đo.
4. Trước khi chuyển sang marker, khi hủy hoặc khi app xuống nền, ngừng cấp khung và chờ `RevokeLeaseAsync`. ACK hoàn thành sau khi khung đang thu và kết quả inference đã được dọn. Chỉ bật marker khi snapshot hiện tại cho phép. Giải phóng adapter và frame source trên luồng Unity khi app kết thúc phiên.

Ví dụ xử lý một yêu cầu quét từ code Android.

    if (frameSource.TrySubmitLatest(arCamera, recognition, activeLease, previewClockwise))
    {
        recognition.ProcessPendingFrame();
        if (recognition.TryTakeResult(activeLease, out var observation))
        {
            ShowReadout(observation.ToReadout());
            Debug.Log(observation.ToBenchmarkLogLine());
            // Gửi observation.Payload khi snapshot hiện tại còn đúng pha/token.
        }
    }

Mẫu `ml/room204/models.review.json` dùng cho bước trưởng nhóm duyệt. Nó có tên model, SHA-256 của ONNX và khóa `batteryAaMinConfidence` dùng chung cho AA và AAA. Sau khi duyệt, PC có thể nhận bản đó bằng `-echo-scanner-models` theo [hợp đồng nhóm](INTEGRATION_CONTRACT.md).

## Đo trên Android

- Dùng camera của ARCore và xác nhận ô hướng dẫn trùng vùng vật được model cắt. Thử dọc, ngang, gần, xa và thiếu sáng.
- Thử pin AA, AAA, một vật nhỏ ngoài tập, pin sai kiểu và khung trống. Ghi lớp thật cùng lớp dự đoán và trạng thái qua bước.
- Quét liên tiếp, thu hồi lease khi chuyển marker rồi quay lại một lượt mới. Kiểm tra log còn đúng phiên.
- Sau vài lượt làm nóng, lấy ít nhất 30 dòng log ROOM204_DL. Chạy `collect_phone_benchmark.ps1` để đo p50 và p95. Preprocess đo luôn lấy khung và đổi RGBA. Inference đo cả đọc kết quả CPU.

APK kiểm thử độc lập `com.thelastshift.room204test` có thể dùng để thu số liệu trước khi scene EchoScanner sẵn sàng. Nó lấy ảnh camera Android và giữ cùng `Room204RecognitionAdapter` cùng model Sentis. Dùng `collect_phone_benchmark.ps1 -PackageId com.thelastshift.room204test -Output android-benchmark.json -AttemptsCsv android-attempts.csv` khi APK ở tiền cảnh. Ở APK này, `camera_ms` đo đọc ảnh, `preprocess_ms` đo cắt và xoay, còn `end_to_end_ms` đo từ lúc bấm Quét đến kết quả.

## Huấn luyện lại với ảnh pin và vật dễ nhầm

Chuẩn bị CSV ảnh có nguồn, nhãn và giấy phép. `prepare_battery_refresh.py` nhận manifest cũ, danh mục ảnh ứng viên và JSON duyệt thủ công gồm `whole` và `regions`. Các ảnh cắt từ ảnh nhiều vật chỉ dùng để train. Script giữ nguyên 71 ảnh test gốc và chia ảnh mới theo nhóm tác giả hoặc bộ dữ liệu. Những ảnh validation trùng nhóm tác giả với train hoặc test được đánh dấu `validationEligible=no` và bỏ qua khi huấn luyện hoặc chọn ngưỡng. Ảnh Camo thuộc phiên cũ vẫn nằm trong train.

    python ml/room204/prepare_battery_refresh.py --baseline data/original.csv --candidates data/candidates.csv --review data/reviewed_batteries.json --output data/dataset_manifest.csv
    python ml/room204/train_export.py --manifest data/dataset_manifest.csv --output Precision --battery-framing --candidate-only --model-version echo-room204-mnv2-1.1.0 --power-cost .85 --hard-negative-weight 2.15 --aaa-weight 1.45
    python ml/room204/train_export.py --manifest data/dataset_manifest.csv --output Recall --battery-framing --candidate-only --model-version echo-room204-mnv2-1.1.0 --power-cost .35 --hard-negative-weight 1.5 --aaa-weight 1.16
    python ml/room204/train_export.py --manifest data/dataset_manifest.csv --output Grouped --battery-framing --close-camera --grouped-head --candidate-only --model-version echo-room204-mnv2-1.1.0 --power-cost .45 --hard-negative-weight 1.65 --aaa-weight 1.3
    python ml/room204/select_battery_refresh.py --manifest data/dataset_manifest.csv --baseline baseline --baseline-manifest data/original.csv --reserve-manifest data/reserve_manifest.csv --candidate Grouped --candidate Precision --candidate Recall --false-accept-rate .025 --ensemble-baseline --output release

Lượt train Windows có thể thêm `--directml` khi môi trường dùng ONNX Runtime DirectML. Dùng thống nhất trọng số ImageNet MobileNetV2 nếu truyền `--imagenet-weights`. Các phiên bản Python packages nằm trong `ml/room204/requirements.txt`. Nếu bổ sung video thì dùng `extract_video_frames.py` với CSV dạng `clipId,label,split,path`. Mọi khung từ một video đi cùng split.

Script chọn checkpoint, trọng số phối hợp, vùng cắt và ngưỡng trên validation. Bản 1.1.0 kết hợp hai bộ phân loại của MobileNetV2 với phần đầu của mạng dùng chung. Cặp nhãn AA/AAA vẫn dùng cùng điều kiện qua bước. `evaluation.json` có số liệu cho bộ 71 ảnh gốc, ảnh bổ sung, bộ kiểm tra độc lập và biến thể mô phỏng camera. `test_predictions.csv` có nhãn, điểm và trạng thái qua bước của hai bản trên mỗi lượt. Phép thử camera thật trên Android dùng quy trình ở mục trên.

Báo cáo đánh giá để nộp: `python ml/room204/evaluation_report.py --evaluation release/evaluation.json --output release/report`. Script đọc mọi bộ trong `evaluation.json` có `confusionMatrix`, ghi `EVALUATION.md` gồm accuracy, macro F1, precision, recall và F1 từng lớp, số pin qua bước 204, vật bị nhận nhầm, cùng một ảnh confusion matrix cho mỗi bộ. Không tính lại số liệu nào. Chạy được trong Docker qua service `ml` (xem [CLOUD_DOCKER.md](CLOUD_DOCKER.md)).

Đặt `ROOM204_DL_MODEL_DIR` trỏ tới release và chạy Unity Editor batch với executeMethod TheLastShift.Room204.Android.Editor.Room204ModelVerification.Run. Bước này đối chiếu điểm trên ảnh mẫu, kiểm ảnh xoay và tạo Sentis .bytes cùng manifest dùng trong app.
