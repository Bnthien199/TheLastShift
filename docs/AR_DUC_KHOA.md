# Nhánh AR · Cù Đức Khoa

Xây dựng một nhiệm vụ ECHO trên Android. Từ cửa hoặc thiết bị ECHO, bản tích hợp sau này chuyển người chơi sang camera để quét marker in, hiển thị mô hình 3D, thực hiện thử thách STEM hoặc logic, rồi trả kết quả cho gameplay. Giai đoạn đầu chạy trong scene AR độc lập.

## Trình tự

1. Clone và chạy từ MainMenu bằng Unity 6000.5.6f1. Chuyển sang `feature/ar`. Ghi các lỗi baseline vào PR nếu chúng ảnh hưởng phần AR.
2. Nghiên cứu AR Foundation, ARCore XR Plugin, XR Plug-in Management, AR Session, XR Origin, camera background và Image Tracking. Xác minh cặp package tương thích với Editor và thiết bị trước khi đề nghị sửa manifest chung.
3. Đề xuất một thử thách phù hợp ECHO, ví dụ sắp xếp các bộ phận trong mô hình mạch điện theo manh mối. Chốt mission ID, marker, điều kiện hoàn thành và lớp nhận diện với trưởng nhóm và Trường.
4. Tạo scene và prefab riêng dưới `Assets/_TheLastShift/AR/`. Khai báo marker trong thư viện ảnh tham chiếu cùng kích thước vật lý. Kiểm tra tracking khi marker xuất hiện, mất dấu và xuất hiện lại. Hiển thị mô hình theo marker và xử lý tương tác.
5. Xử lý cấp hoặc từ chối quyền camera, thiết bị thiếu hỗ trợ, hủy, thất bại và hoàn thành. Giải phóng camera khi rời scene. Chuẩn bị hợp đồng kết quả theo tài liệu tích hợp.
6. Kiểm tra trên điện thoại Android hỗ trợ ARCore với Google Play Services for AR, camera hoạt động và marker đã in. Cài Android Build Support, SDK, NDK và OpenJDK từ Hub. Lưu thiết bị, phiên bản Android, ánh sáng, khoảng cách và kết quả.

## Nghiệm thu và bàn giao

- [ ] Cài bản thử, mở scene AR, cấp quyền và quét marker trên máy thật.
- [ ] Mô hình hiển thị ổn định, tương tác được, có phản hồi khi mất tracking.
- [ ] Kiểm tra thành công, thất bại, hủy, từ chối camera và quay lại. Mỗi lượt chỉ trả một kết quả cuối.
- [ ] Bàn giao mã nguồn, scene, prefab, marker in đúng kích thước, Android build thử hoặc hướng dẫn build, video ngắn, kết quả test và hướng dẫn tích hợp.

Phạm vi mặc định là thư mục AR riêng. Cần trưởng nhóm duyệt trước khi sửa HospitalLevel, gameplay, AI, package chung hoặc Build Settings.

## Prompt khởi động cho Codex

> Kiểm tra tôi đang ở nhánh feature/ar và đọc README cùng docs/INTEGRATION_CONTRACT.md. Xác minh cặp AR Foundation và ARCore XR Plugin phù hợp Unity 6000.5.6f1 rồi đề xuất thay đổi package. Chuẩn bị scene AR độc lập trong Assets/_TheLastShift/AR, luồng quyền camera, Image Tracking và dữ liệu kết quả mẫu. Giữ mọi thay đổi chưa commit, chỉ sửa phần AR, không tự merge. Liệt kê tệp sửa, bài đã chạy và phần cần thiết bị thật.
