# Hợp đồng tích hợp nhiệm vụ ECHO

Bản thiết kế để ba nhánh thống nhất dữ liệu và quyền sở hữu trước khi triển khai. Tên trường là dự thảo. Mã nhiệm vụ, lớp nhận diện và ngưỡng sẽ được nhóm chốt cùng thiết kế thử thách.

## Dữ liệu trao đổi

| Dữ liệu | Ý nghĩa |
|---|---|
| `missionId` | Chuỗi ổn định nhận diện nhiệm vụ, ví dụ `echo-device-ar`. |
| `attemptId` | ID lượt chơi duy nhất để bỏ qua dự đoán hoặc kết quả trả muộn. |
| `missionStatus` | `Requested`, `Starting`, `Running`, `Completed`, `Failed` hoặc `Cancelled`. Ba trạng thái cuối kết thúc lượt. |
| `predictedLabel` | Nhãn theo danh mục model, có thể bỏ trống khi ngoài tập hoặc điểm thấp. |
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
