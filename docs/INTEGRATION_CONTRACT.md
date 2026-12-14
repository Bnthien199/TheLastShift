# Hợp đồng tích hợp nhiệm vụ ECHO

Bản thiết kế để ba nhánh thống nhất dữ liệu và quyền sở hữu trước khi triển khai. Bộ nhãn và giao thức ECHO Scanner (phương án B: PC chạy game, điện thoại chạy app quét) đã chốt ngày 10/12, xem hai mục cuối. Mọi thay đổi bộ nhãn phải sửa đồng thời `ScannerLabels.cs`, model ONNX và tài liệu này.

## Dữ liệu trao đổi

| Dữ liệu | Ý nghĩa |
|---|---|
| `missionId` | Chuỗi ổn định nhận diện nhiệm vụ, ví dụ `echo-device-ar`. |
| `attemptId` | ID lượt chơi duy nhất để bỏ qua dự đoán hoặc kết quả trả muộn. |
| `missionStatus` | `Requested`, `Starting`, `Running`, `Completed`, `Failed` hoặc `Cancelled`. Ba trạng thái cuối kết thúc lượt. |
| `predictedLabel` | Một nhãn trong bộ nhãn đã chốt (mục "Bộ nhãn model"). Trả `other` khi ảnh không chứa vật thể nào trong danh mục. |
| `confidenceScore` | Số hữu hạn từ 0 đến 1 ứng với nhãn dự đoán. Adapter ghi rõ nếu đây là score chưa hiệu chỉnh. |
| `completionResult` | Gồm `missionId`, `attemptId`, trạng thái cuối và mã lý do khi cần. Gameplay nhận đúng một lần cho lượt đang chờ. |
| `errorCode` | Ví dụ `CameraPermissionDenied`, `ArUnavailable`, `ModelUnavailable` hoặc `SceneLoadFailed`. UI hiển thị thông báo tiếng Việt và cách quay lại. |

Các dự đoán là dữ liệu quan sát. Luật thử thách của AR quyết định kết quả dựa trên tương tác, marker và điều kiện đã thống nhất. Gameplay chỉ ghi tiến trình sau khi xác nhận `Completed` của đúng lượt. Kết quả trùng hoặc của lượt cũ được bỏ qua.

## Camera, hủy và chuyển cảnh

1. Gameplay mở yêu cầu từ thiết bị ECHO, lưu điểm trở về và trạng thái input. Gameplay điều phối chuyển scene và giữ tiến trình trong phiên chơi.
2. AR giữ quyền sở hữu camera trong nhiệm vụ và chỉ bật session sau khi kiểm tra thiết bị cùng quyền Android. Inference nhận ảnh hoặc tensor từ AR. Khi quyền bị từ chối, hiện thông báo và trả kết quả với mã lỗi để gameplay phục hồi.
3. Khi hủy, thoát, lỗi hoặc hoàn thành, AR ngừng nhận dự đoán, giải phóng tài nguyên camera và trả một kết quả cuối. Gameplay đưa người chơi về điểm cũ, khôi phục input và xử lý phần thưởng hợp lệ. Cả hai đầu dự phòng callback bị gửi lặp hoặc tới muộn.
4. Khi ứng dụng xuống nền, AR dừng gửi khung cho inference. Khi trở lại, kiểm tra lại camera và session. Nếu không thể phục hồi, kết thúc lượt bằng mã lỗi. App-level Pause và Retry sẽ được kiểm thử chung trước khi nhập vào HospitalLevel.

Thiện sở hữu tiến trình, đổi scene và quyết định merge. Khoa sở hữu UI thử thách, camera và quyền. Trường sở hữu tiền xử lý, inference, nhãn, điểm tin cậy và các phép đo. Cả ba duyệt các thay đổi làm ảnh hưởng hợp đồng dữ liệu.

## Bộ nhãn model (chốt 10/12)

Thứ tự dưới đây là thứ tự đầu ra (index logit) của model ONNX. Nguồn sự thật trong code là `Assets/_TheLastShift/Scripts/Progression/ScannerLabels.cs`; test `ScannerIntegrationTests.LabelSetMatchesContract` sẽ báo lỗi nếu hai nơi lệch nhau.

| Index | Nhãn | Vật thể | Mở khoang nguồn |
|---|---|---|---|
| 0 | `battery_aa` | Pin AA | Có |
| 1 | `battery_aaa` | Pin AAA | Có |
| 2 | `cable` | Dây điện hoặc cáp USB | Không |
| 3 | `key` | Chìa khóa | Không |
| 4 | `plastic_card` | Thẻ nhựa | Không |
| 5 | `flashlight` | Đèn pin | Không |
| 6 | `other` | Nền, tay, vật ngoài danh mục | Không bao giờ chấp nhận |

- Tách `battery_aa` và `battery_aaa` thay vì gộp: confusion matrix có ý nghĩa hơn cho báo cáo DL, còn game coi cả hai là pin 1,5 V hợp lệ.
- Lớp `other` cộng với ngưỡng tin cậy là hai lớp chặn: model phải trả nhãn pin, `acceptedByModel = true` và `confidence` không dưới ngưỡng của đúng phiên bản model.
- `usb_cable` cũ đã đổi thành `cable`.

## Hiển thị độ tin cậy cho người chơi

Mọi màn hình (trạm 204 trên PC, luồng Android, lớp phủ AR trên Scanner) hiển thị kết quả nhận diện qua `RecognitionReadout` (`Scripts/Progression/RecognitionReadout.cs`) để cùng một con số và cùng một lời giải thích:

```csharp
var r = new RecognitionReadout(classId, confidence, threshold, accepted, modelVersion);
label.text  = r.Line;    // "Nhận diện: Pin AA – 87%"
detail.text = r.Detail;  // "Đạt ngưỡng 80%. Hãy tự kiểm chứng chức năng trước khi dùng."
```

- Phần trăm làm tròn xuống, ngưỡng làm tròn lên: 79,6% bị từ chối với ngưỡng 80% hiện là "79%", không bao giờ "80%".
- `Verdict` cho biết tô màu: `Accepted` xanh, `BelowThreshold` cam, `NotPowerCell` đỏ. Thanh tin cậy có vạch ngưỡng.
- Lớp phủ AR nên cập nhật dòng này với mỗi `recognition.result` gửi đi, kể cả lần bị từ chối, để người chơi thấy AI đang chắc chắn đến đâu.

## Chạy ECHO Scanner trên PC (AR là luồng chính)

- Bản Windows (cả Editor) mặc định vào chế độ ECHO Scanner. Thêm `-echo-bench` để chạy thẳng bàn sửa PC.
- Model đã duyệt đặt tại `Assets/StreamingAssets/EchoScanner/models.json` (bản build: `<Game>_Data/StreamingAssets/EchoScanner/models.json`), hoặc truyền `-echo-scanner-models <đường dẫn>`. Định dạng: `{"models":[{"modelVersion":"...","sha256":"<64 hex>","batteryAaMinConfidence":0.8}]}`.
- PC tự chọn card Wi-Fi/Ethernet có gateway và bỏ qua card ảo (Docker, WSL, Hyper-V, VPN…). Nếu máy có hai mạng thật cùng lúc, chạy với `-echo-scanner-bind <IPv4 LAN>`.
- Chưa có điện thoại hoặc model: trạm 204 có nút "Không có điện thoại: sửa trên bàn PC". Lượt chơi chuyển hẳn sang chế độ bàn PC, các điểm học tập đã ghi được giữ lại.

## Giao thức ECHO Scanner (điện thoại → PC)

Kết nối TCP trong LAN tới địa chỉ trong mã QR ghép cặp. Khung tin: 4 byte độ dài big-endian, 32 byte HMAC-SHA256, rồi JSON UTF-8. Bắt tay và khóa truyền tin xem `ScannerWire` trong `ScannerLan.cs`; client mẫu là hàm `Connect` trong `ScannerIntegrationTests.cs`, có thể chép sang app điện thoại.

Mọi sự kiện gửi lên phải mang `contract`, `version`, `sessionId`, `deviceId`, `runId`, `requestId`, `missionId`, `puzzleId`, `phaseToken` lấy từ snapshot gần nhất, cùng `type`, `eventId` duy nhất (16–64 ký tự) và `payload`. Gửi lại đúng `eventId` cũ sau khi kết nối lại sẽ nhận `duplicate`, không bị tính hai lần.

| Pha PC | Sự kiện điện thoại gửi | Payload |
|---|---|---|
| `RecognizeAA` | `recognition.result` | `modelVersion`, `predictedClassId`, `confidence` (0–1), `acceptedByModel` |
| `VerifyFunction` | (không gửi) | Người chơi chọn chức năng vật thể trên PC |
| `ScanMarker` | `marker.clue_discovered` | `markerId` = `echo_204_bench_v1`, `clueId` = `echo_204_wiring_v1`, `trackingStatus` = `Tracking`, `trackedForMs` ≥ 500, `cluePresented` = true |
| `CircuitReady` | `circuit.completed` (mới) | Xem bên dưới |
| Bất kỳ | `camera.status`, `heartbeat`, `session.cancel` | Như trước |

`circuit.completed` báo kết quả cuối của câu đố bảng mạch AR. Luật mạch được kiểm tra trên điện thoại; chỉ gửi khi mạch đã đúng.

```json
{
  "markerId": "echo_204_bench_v1",
  "componentClassId": "battery_aaa",
  "polarityCorrect": true,
  "supplyLead": true,
  "returnLead": true,
  "switchClosed": true,
  "attempts": 2,
  "durationMs": 41250
}
```

- `componentClassId` phải trùng nhãn pin đã được chấp nhận ở bước nhận diện.
- `attempts` từ 1 đến 999 (số lần bấm kiểm tra mạch), `durationMs` từ 0 đến 600000.
- Khi được chấp nhận, PC chuyển sang `CircuitSolved`, tự ghi kết quả nhiệm vụ, ghi bằng chứng `ar_circuit_verified` (tiêu chí STEM-04) rồi chuyển `Completed`. Mất kết nối sau thời điểm này không làm hết hạn phiên.
- Bàn mạch trên PC vẫn dùng được ở pha `CircuitReady` làm phương án dự phòng, nhưng đường đó không ghi STEM-04.

Mã lý do trong `ack`: `PHASE_STALE` (sai pha hoặc `phaseToken` cũ), `WRONG_OBJECT`, `WRONG_MARKER`, `CIRCUIT_INCOMPLETE` (có cờ mạch bằng false), `CONFIDENCE_LOW`, `MODEL_UNAPPROVED`, `BAD_PAYLOAD`, `ID_MISMATCH`, `VERSION_UNSUPPORTED`, `EVENT_ID_CONFLICT`, `SESSION_EVENT_LIMIT`.

Model manifest truyền cho PC qua `-echo-scanner-models` giữ khóa `batteryAaMinConfidence`; ngưỡng này áp dụng cho cả `battery_aa` và `battery_aaa`.
