# THE LAST SHIFT — Báo cáo 10D.10

Unity 6000.5.6f1 / URP 17.5 · 09/11/2026

| Hạng mục | Kết quả |
|---|---|
| CREDITS | PASS trong Editor. Đủ tên, mã, vai trò và ghi công. Esc, Skip/Replay/Menu đạt. |
| HUD | PASS trong ảnh PlayMode. Chữ phụ dễ đọc hơn ở 1366×768, khu vực cảnh báo tách khỏi nhắc tương tác. |
| INVENTORY | PASS. Focus đi qua hàng có đồ, mô tả gốc ngắn/dài vừa khung. |
| KEYPAD | PASS. Hover/nhấn và phím điều hướng có phản hồi. Mã 1408 mở được cửa theo tuyến chơi. |
| SETTINGS | PASS. Mặc định 100/100/100, tải lại và chuyển scene giữ ba mức thử nghiệm. |
| REGRESSION | PASS. 3/3 ca kiểm UI/âm lượng, 16/16 hồi quy PlayMode, 21/21 EditMode. |
| VISUAL REVIEW | Đã xem ảnh Unity ở hai độ phân giải 16:9. Chờ người dùng duyệt thẩm mỹ. |

## Chỉnh sửa

- **Credits.** Thay dòng tên nhóm bỏ trống bằng đề mục **THÀNH VIÊN NHÓM**. Mở rộng khung chữ và tăng giãn dòng, tách phần thành viên khỏi **TÀI NGUYÊN BÊN NGOÀI**. Giữ nguyên hai dòng vai trò chung, ba mã sinh viên và tên, ghi công âm thanh CC0, mô hình DM-913 và hai URL đầy đủ của CC BY 4.0. Lời cảm ơn hiển thị một lần ở chân màn. Trường tên nhóm vẫn có thể điền khi có tên chính thức.
- **HUD và Inspect.** Tăng chữ phụ ở nhắc tương tác, Tab, đèn pin, thông báo và Chase. Tab và đèn pin có bóng chữ đen nhẹ để rõ trên nền sáng. Nhãn hồ sơ và gợi ý Esc trong Inspect lớn hơn. Vùng hiển thị, font Unity và luồng thao tác vẫn theo 10D.9. Bản gốc đưa thông tin qua nhắc tương tác và thông báo hiện có.
- **Túi đồ.** Giữ hai cột, tăng cỡ chữ thông tin phụ và giãn hàng từ 10 lên 12 đơn vị. Hàng trống được đánh số và có dấu gạch. Chỉ hàng có vật phẩm nhận focus. Focus bàn phím có màu riêng, mục đang xem có viền dày hơn. Đã thử mô tả ngắn nhất và dài nhất từ dữ liệu gốc.
- **Keypad.** Làm rõ khung máy, nhãn màn hình, bốn vị trí chữ số, lưới phím đều và nút Xác nhận. Hover, focus và nhấn có ba màu phân biệt. Các nút tiếp tục đi qua đường xử lý mã 1408 hiện có.
- **Phạm vi tệp.** Chỉnh `EndingCredits.json`, `EchoEndingSequence.cs`, `EchoHospitalDossier.cs`, `HospitalUIStyle.cs`, `InventoryPanel.cs`, `InventorySlotView.cs` và `PuzzlePanel.cs`. Hai ca Credits cũ được cập nhật để kiểm tên và ghi công thật, đồng thời kiểm tiêu đề trung tính khi thiếu tên nhóm. Thêm hai ca PlayMode về focus và tùy chọn âm thanh. Hai scene, AI, ánh sáng, dữ liệu vật phẩm, mã puzzle, mã âm thanh và mốc 70 giây được đối chiếu với checkpoint. Menu, Pause, Settings và GameOver giữ bố cục 10D.9.

## Âm lượng trong Editor

- Mô phỏng lần đầu trong PlayMode bằng cách tạm bỏ đúng ba khóa và gọi hàm Load dùng lúc khởi động. Ba thanh hiển thị 100%, listener 1,0 và AudioSource có gain nền 0,145, generator 0,50, bước chân Watcher 0,55.
- Đặt qua các slider thành Master 63%, Ambience 42%, SFX 31%. Gain đo được qua đối tượng audio lần lượt là listener 0,63, nền 0,0609, generator 0,155 và bước chân 0,1705. Các giá trị giữ đúng sau nạp lại PlayerPrefs, Retry, Về menu và New Game.
- Khôi phục đúng giá trị có sẵn của người dùng, Master 0%, Ambience 100%, SFX 100%, và xác nhận trùng trước/sau. Mã âm lượng và mix 1,45 giữ nguyên. Kiểm tra gain trong Editor, chưa thử một tiến trình Windows mới. [Đối chiếu PlayerPrefs](Validation/Prompt10D10/PrefsAudit.json)

## Ảnh trước/sau và kích thước

- [Credits và keypad](Validation/Prompt10D10/10D10_01_Credits_Keypad.jpg)
- [HUD và túi đồ](Validation/Prompt10D10/10D10_02_HUD_Inventory.jpg)
- Chụp 12 trạng thái trước và sau ở 1366×768 và 1920×1080. Hai bảng dùng ảnh Unity ở 1366×768, cắt sát vùng có thay đổi. [Ảnh gốc và số đo bố cục](Validation/Prompt10D10/NativeCaptures)
- Không có mẫu chữ nào vượt chiều cao khung trong 304 phép đo bản sau. Khung Credits 1060×606, chữ cần 430.2 đơn vị ở 1366×768 và 446.0 ở 1920×1080. URL dài nhất vừa chiều ngang ở cả hai cỡ. [Số liệu](Validation/Prompt10D10/LayoutSummary.json)

## Kiểm thử và khôi phục

- Mốc trước sửa 1/1. Bản mới 3/3 gồm ảnh Unity, focus túi đồ/keypad và cài đặt âm lượng qua khởi tạo, Retry và New Game. [Mốc 10D.9](Validation/Prompt10D10/BeforeCapture.xml) · [Kiểm tra bản mới](Validation/Prompt10D10/Focused.xml)
- 16/16 PlayMode gồm Start/Hướng dẫn/Quit an toàn, phím/chuột, Pause/Esc ưu tiên overlay, Inventory/Inspect, âm thanh, Watcher/Subject 017 GameOver, Retry/Menu, Ending và Credits. Tuyến gốc đạt 190/190 bước trong 178.82 giây và đi qua keypad 1408 cùng lối thoát. [Kết quả](Validation/Prompt10D10/Regression.xml) · [Nhật ký tuyến](Validation/Prompt10D10/RegressionEvidence/Prompt10D1/LiveCriticalPath.txt)
- 21/21 EditMode có mục tiêu. [Kết quả](Validation/Prompt10D10/EditMode.xml)
- Lần biên dịch đầu vướng kiểu SceneHandle trong ca kiểm âm lượng mới. Đã sửa phần kiểm thử và biên dịch lại. Truy vấn Console sau kiểm thử trả 0 lỗi và 0 cảnh báo.

- Checkpoint `Checkpoints/Prompt10D10_20261109/Before.zip` chứa 421 tệp. SHA-256 `e5fbff36604a12bd31440e140af4cab922a610675f5f0b95f3622e13bb6d0809`. [Đối chiếu tệp](Validation/Prompt10D10/SourceAudit.json)
- Giới hạn UX. Các URL Credits hiện dưới dạng văn bản. Mới kiểm hai độ phân giải 16:9 trong Editor bằng nhập liệu tự động. Đánh giá độ đọc trên màn hình của người chơi và cảm nhận âm lượng còn chờ thử trực tiếp.
