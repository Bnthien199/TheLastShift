# Nhánh học sâu · Vũ Xuân Trường

Tạo bản thử nhận diện vật dụng ngoài đời từ camera cho nhiệm vụ ECHO, có thể chạy inference trong Unity. Clone và chạy game từ MainMenu, sau đó làm việc trên `feature/deep-learning`.

## Mô hình và dữ liệu

| Phương án | Khi cần thử |
|---|---|
| MobileNetV2 và transfer learning | Mốc đầu cho phân loại một vật thể trong vùng ảnh dẫn hướng. |
| CNN nhỏ | Mốc đơn giản để đánh giá lợi ích của transfer learning và triển khai nhẹ. |
| EfficientNet bản nhẹ | Thử khi cần cải thiện độ chính xác. So sánh độ trễ và kích thước. |
| YOLO | Cân nhắc khi nhiệm vụ cần tìm vị trí hoặc nhận diện nhiều vật thể trong một khung. |

Battery, Flashlight, Key, USB Cable và Other là lớp đề xuất. Chốt đầu ra với trưởng nhóm và Khoa trước khi thu thập quy mô lớn. Dùng ảnh có quyền sử dụng và phân phối phù hợp, ghi nguồn, giấy phép và hướng dẫn tái tạo. Tránh thu dữ liệu nhận dạng cá nhân. Ghi điều kiện sáng, nền, góc, vật thể, phiên chụp và lớp. Chia train, validation và test theo mẫu vật hoặc phiên/nguồn liên quan để tránh rò rỉ. Khóa test set trước khi tinh chỉnh và lưu danh mục chia cùng seed.

## Huấn luyện và xuất bản

1. Dùng môi trường Python riêng, lưu file dependencies với phiên bản đã chạy. Chuẩn hóa input, ghi augmentation chỉ dùng ở tập train. Huấn luyện baseline, fine-tune rồi chọn cấu hình trên validation.
2. Đo Accuracy, Precision, Recall, F1 macro và theo lớp, số mẫu mỗi lớp và confusion matrix trên test. Thử vật thể ngoài lớp, thiếu sáng, nhầm cặp và ngưỡng từ chối. Chọn ngưỡng bằng validation trước khi chốt kết quả test.
3. Export ONNX với 7 lớp đầu ra theo đúng thứ tự trong mục "Bộ nhãn model" của `INTEGRATION_CONTRACT.md` (`battery_aa`, `battery_aaa`, `cable`, `key`, `plastic_card`, `flashlight`, `other`). Gói `com.unity.ai.inference` 2.6.1 (Sentis) hỗ trợ ONNX opset tới 25. Ghi kích thước, tên và kiểu tensor, opset, chiều kênh, chuẩn hóa, danh sách nhãn, ngưỡng và SHA-256 của model. Dùng cùng ảnh để đối chiếu kết quả Python và Unity.
4. Xác minh opset và operator với gói Unity inference phù hợp dự án trước khi chốt dependency. Tạo demo riêng trong `Assets/_TheLastShift/DeepLearning/`, mã huấn luyện trong `ml/`. Đo thời gian tiền xử lý và inference, p50/p95 và bộ nhớ nếu đo được trên thiết bị phù hợp.
5. Chuẩn bị dữ liệu dự đoán cho AR, ghi hạn chế và cách tích hợp. Camera do mô-đun AR sở hữu trong nhiệm vụ. Demo riêng có thể nhận ảnh mẫu để chạy độc lập.

## Nghiệm thu và bàn giao

- [ ] Tái tạo được dữ liệu hoặc quy trình lấy dữ liệu hợp lệ, train và export từ tài liệu.
- [ ] Có mã huấn luyện, trọng số, ONNX, báo cáo đánh giá, confusion matrix và mô tả trường hợp dự đoán sai.
- [ ] Demo Unity chạy được trên thiết bị đã ghi, có benchmark, video ngắn và tài liệu tích hợp.

Phạm vi gồm demo nhận diện, `ml/` và tài liệu nhánh. AI của The Watcher và Subject 017 thuộc gameplay chính. Trao đổi trước khi đề xuất thay đổi scene, code hoặc dependencies dùng chung.

## Prompt khởi động cho Codex

> Xác minh nhánh feature/deep-learning, đọc README và docs/INTEGRATION_CONTRACT.md. Lập bản thử MobileNetV2 với dữ liệu mẫu được phép dùng. So sánh với CNN nhẹ, ghi cách chia nhóm tránh rò rỉ, đánh giá và đề xuất ONNX tương thích Unity 6000.5.6f1. Chỉ sửa ml và demo riêng, giữ thay đổi chưa commit, không tự merge. Báo các tệp đổi, thử nghiệm đã chạy và kết quả còn thiếu.
