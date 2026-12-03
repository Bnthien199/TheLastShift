# THE LAST SHIFT 10D.15 Giao diện menu và túi đồ

Menu chính, menu tạm dừng và túi đồ được chỉnh theo hướng kinh dị hiện đại, nền than tối, chữ sáng và điểm nhấn đỏ trầm. Màn hình MainMenu tiếp tục đóng vai trò sảnh trước khi chơi; nút Bắt đầu đi vào HospitalLevel theo luồng hiện có.

## Thay đổi giao diện

- Menu chính dùng ảnh hành lang có sẵn, chuyển nền tối mềm, tiêu đề lớn và nút Bắt đầu nổi bật. Cài đặt, Hướng dẫn và Thoát có thứ bậc rõ. Bỏ phần lớn nhãn hồ sơ và số thứ tự trang trí.
- Túi đồ giữ danh sách sáu hàng bên trái và chi tiết bên phải. Mục đang xem có nền đỏ và viền sáng; focus bàn phím có phản hồi riêng. Chi tiết hiển thị icon gốc khi có, dùng ký hiệu khi vật phẩm chưa có icon. Trạng thái túi trống có thông tin hướng dẫn.
- Hướng dẫn, cài đặt âm thanh, menu tạm dừng và xác nhận về menu dùng cùng màu và kiểu nút. Hộp xác nhận vẫn thông báo mất tiến trình khi về menu.
- Nút, dữ liệu vật phẩm, mô tả, phím Tab/Esc và các callback hiện có tiếp tục hoạt động. Tùy chọn âm thanh có kiểm tra lưu và khôi phục giá trị người dùng sau ca kiểm thử.

## Kiểm chứng trong Unity Editor

Unity 6000.5.6f1. Lượt cuối đạt **6/6 PlayMode, 0 Failed, 0 Skipped**:

| Ca kiểm | Kết quả |
|---|---|
| Ảnh và bố cục tại hai độ phân giải; mở/đóng túi đồ; chọn mô tả dài; mở và hủy xác nhận về menu | PASS |
| Hướng dẫn mở/đóng và chặn nút bên dưới | PASS |
| Nút Thoát cung cấp phản hồi an toàn trong Editor | PASS |
| Bắt đầu chỉ nạp một HospitalLevel mới, trạng thái ban đầu đúng | PASS |
| Điều hướng túi đồ bằng phím thật được mô phỏng qua Input System; chọn vật phẩm và tương tác keypad | PASS |
| Âm lượng mặc định, tải lại, Retry, về menu và New Game | PASS |

Chụp 14 ảnh bản cuối: bảy trạng thái tại 1366×768 và 1920×1080. Các trạng thái gồm menu chính, hướng dẫn, cài đặt, túi trống, túi đầy, tạm dừng và xác nhận về menu. Phép kiểm bố cục kiểm chữ vừa chiều cao khung, nút trong màn hình, không chồng nhau và cao ít nhất 40 pixel. Có 12 ảnh baseline để đối chiếu sáu trạng thái tương ứng. Xác nhận về menu có ảnh bản cuối riêng.

[Kết quả PlayMode](Validation/Prompt10D15/UI_Regression.xml) · [Số đo bố cục](Validation/Prompt10D15/After/Layout.csv)

## Ảnh bản cuối

- [Menu chính](Validation/Prompt10D15/After/1366_Menu.png)
- [Túi đồ](Validation/Prompt10D15/After/1366_InventoryFull.png)
- [Túi trống](Validation/Prompt10D15/After/1366_InventoryEmpty.png)
- [Tạm dừng](Validation/Prompt10D15/After/1366_Pause.png)
- [Xác nhận về menu](Validation/Prompt10D15/After/1366_ReturnMenuConfirmation.png)
- [Hướng dẫn](Validation/Prompt10D15/After/1366_Guide.png)
- [Cài đặt](Validation/Prompt10D15/After/1366_Settings.png)

## Phạm vi và khôi phục

Sáu tệp UI có sẵn được chỉnh và thêm EchoModernUI.cs. Một ca PlayMode phục vụ kiểm chứng hình ảnh và bố cục được bổ sung. UI được dựng khi chạy; hai tệp MainMenu.unity và HospitalLevel.unity khớp SHA-256 trước/sau. Không chỉnh AI, NavMesh, puzzle, dữ liệu vật phẩm hoặc dressing 10D.14. Không tạo build.

Checkpoint mã nguồn trước sửa: `Checkpoints/Prompt10D15_20261128_UI/`. [Đối chiếu nguồn và scene](Validation/Prompt10D15/SourceAudit.json).

Các kết quả trên xác nhận phạm vi UI trong Editor ở hai tỷ lệ 16:9. Bộ hồi quy gameplay 7/7 của 10D.14 là kết quả trước đó; lượt UI này không thay thế kiểm chứng gameplay toàn tuyến hoặc kiểm tra bản standalone. Mỹ thuật chờ người dùng duyệt.
