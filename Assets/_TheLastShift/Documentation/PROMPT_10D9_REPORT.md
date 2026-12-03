# THE LAST SHIFT — Báo cáo Prompt 10D.9

Unity 6000.5.6f1 / URP 17.5 · 09/11/2026

| Hạng mục | Kết quả |
|---|---|
| MAIN MENU | PASS trong Editor. Menu mới, Start, Hướng dẫn, Cài đặt, Quit ở chế độ an toàn, focus bằng phím và phản hồi chuột. |
| HUD | PASS. Đọc được nhắc tương tác tại vị trí nhặt đèn pin ở cả hai độ phân giải. |
| INVENTORY | PASS. Chọn vật phẩm, đọc chi tiết và Inspect hoạt động với bố cục mới. |
| KEYPAD | PASS. Bấm trực tiếp các phím 1–4–0–8, xác nhận và mở cửa phòng điều khiển. |
| GAMEOVER | PASS. Subject 017 → Retry → The Watcher → Menu → New Game → Subject 017, đúng thông báo và một lần xử lý mỗi lần bị bắt. |
| SETTINGS | PASS. Mở từ menu và Pause, đổi âm lượng thực của AudioSource, giữ giá trị qua tải lại, không cộng dồn gain. |
| CREDITS | PASS. Bố cục, tên tiếng Việt, ghi công âm thanh và DM-913; Skip/Replay/Menu qua ca hồi quy. |
| REGRESSION | PASS. 14/14 ca hồi quy PlayMode, sau đó 6/6 ca trên bản cuối. |
| VISUAL QUALITY | Bố cục đã đổi rõ ở bốn màn ưu tiên. Chờ người dùng duyệt thẩm mỹ. |

## Bố cục mới

- **Menu chính.** Bố cục hai cột, tiêu đề hai dòng và phụ đề “CA TRỰC CUỐI CÙNG”. Bốn nút cùng trục dọc, ưu tiên nút Bắt đầu, có trạng thái hover, focus và nhấn. Cột phải dùng ảnh hành lang cùng dấu hồ sơ ECHO / 017. Hướng dẫn có tiêu đề và chữ lớn hơn.
- **HUD.** Nhắc tương tác ở giữa đáy, tách khỏi thông báo nhặt đồ và mục tiêu bên trái. Đèn pin ở góc phải, cảnh báo truy đuổi ở giữa phía trên. Tâm ngắm và phím thao tác dùng luồng cũ.
- **Túi đồ và Inspect.** Sáu hàng đánh số, lựa chọn có viền và nền riêng, vùng đọc tên và mô tả tách sang phải. Nút Đóng hiển thị một dòng. Inspect dùng trang hồ sơ rộng, tiêu đề lớn, chữ nội dung 29 và vùng cuộn cũ.
- **Keypad, Pause và Settings.** Keypad có màn số và phím riêng theo kiểu thiết bị an ninh. Pause chia tiêu đề và thao tác thành hai vùng, nền game tối nhẹ khi mở. Settings căn đều ba thanh Master, Ambience, SFX và số phần trăm. Tay nắm nằm gọn trong chiều cao thanh trượt ở cả hai đầu.
- **GameOver và Credits.** GameOver chia thông báo và hai nút Thử lại/Về menu, dùng đúng nguyên nhân tử vong hiện có. Credits có cột nhận diện ECHO bên trái, chữ căn trái và vùng nội dung cao 570 thay cho 440. Giữ nội dung, tên, ghi công, Skip/Replay/Menu và timeline.

## Ảnh trước/sau và kiểm tra bố cục

- [Bảng 1 · Menu, Pause, Settings, GameOver](Validation/Prompt10D9/10D9_01_Menu_Pause_GameOver.jpg)
- [Bảng 2 · HUD, Túi đồ, Inspect, Keypad, Credits](Validation/Prompt10D9/10D9_02_HUD_Dossier_Credits.jpg)
- 48 ảnh gốc từ Unity PlayMode gồm 12 trạng thái, ở 1920×1080 và 1366×768, trước và sau. Hai bảng dùng cặp 1920×1080. [Ảnh gốc và bảng đo](Validation/Prompt10D9/NativeCaptures)
- Trong 278 mẫu chữ nhìn thấy của bản sau, không có khối chữ nào cần cao hơn khung theo phép đo UI. Credits cần 502 đơn vị ở 1920×1080 và 478 ở 1366×768, đều nằm trong khung 570. Bản trước cần 468 và 454,1 trong khung 440. Đã xem chữ tiếng Việt, tên đội và ảnh ở hai tỉ lệ. Các nút chính được đo trong ca chụp đạt ít nhất 40 pixel chiều cao. [Số liệu](Validation/Prompt10D9/LayoutSummary.json)

## Font và nguồn hình

- Giữ `LegacyRuntime.ttf` đi kèm Unity. Đã đối chiếu mã tài nguyên trong scene với font gốc trong Editor và xác nhận đủ ký tự cho tiêu đề, tên bệnh viện và ba tên thành viên. Giao diện phân cấp bằng cỡ chữ, độ đậm và khoảng cách. Không nhập thêm font hay giấy phép font bên thứ ba. [Mã nguồn Unity uGUI](https://github.com/Unity-Technologies/uGUI/blob/main/com.unity.ugui/Runtime/UGUI/UI/Core/Text.cs)
- `DossierMenuPlate.jpg` là ảnh tĩnh 1920×1080 chụp từ hành lang tầng 2 của chính HospitalLevel, có điện và đèn pin. Menu hiển thị một ảnh tĩnh khoảng 70 KiB, không tải cảnh bệnh viện để vẽ nền. Các giấy phép và ghi công môi trường, CC0 âm thanh và DM-913 CC BY 4.0 của dự án được giữ nguyên.

## Kiểm thử Unity

- Biên dịch bản sau thành công và mở HospitalLevel trong PlayMode. [Ca chụp gốc](Validation/Prompt10D9/BeforeCapture.xml) · [Hồi quy](Validation/Prompt10D9/NativeRegression.xml) · [Kiểm lại sau chỉnh nhãn Đóng và tay nắm âm lượng](Validation/Prompt10D9/FinalFocused.xml)
- Ca nhập liệu đưa sự kiện phím và chuột vào Unity Input System, kiểm tra focus, Enter, Esc, hover và bấm nút. Ca chụp dùng raycast thật tại đèn pin. Ảnh cảnh báo, GameOver và túi đồ dùng trạng thái được chuẩn bị để khớp hai bản. Hành vi thực được kiểm bằng các ca hồi quy riêng.
- Lượt kiểm lại đầu tiên dừng ở ca chụp vì bộ kiểm thử tìm hai nút cùng tên. Đã giới hạn phép tìm trong khung túi đồ rồi chạy lại cả nhóm ca. [Nhật ký lượt đầu](Validation/Prompt10D9/FocusedFixtureFirst.xml)

| Nhóm ca | Kết quả |
|---|---|
| Ảnh 10D.8 | 1/1 |
| Bản cuối · ảnh, bố cục, bàn phím/chuột, Pause, overlay và Settings | 6/6 |
| Start, Hướng dẫn, Quit an toàn | 3/3 |
| Pause/Resume, ưu tiên overlay, cài đặt và về Menu | 4/4 |
| Định tuyến Esc ở Pause/overlay và Ending | 2/2 |
| Ending, Skip/Replay/Menu và bắt đầu lại | 2/2 |
| Credits và ghi công | 1/1 |
| GameOver hai nguyên nhân qua Retry/Menu/New Game | 1/1 |
| Tuyến thực ba tầng và Ending | 1/1 |

Tuyến 190/190 bước, 178.70 giây trong log của ca chạy. Qua tầng 3 tùy chọn, đèn pin, vật phẩm, điện, keypad, lối ra và Ending. Sau kiểm thử, Console qua MCP trả 0 lỗi/cảnh báo. [Log tuyến](Validation/Prompt10D9/RegressionEvidence/Prompt10D1/LiveCriticalPath.txt)

## Tệp và giới hạn

- View sửa trong `Scripts/UI` gồm `MainMenuView.cs`, `HospitalUIStyle.cs`, `InventorySlotView.cs`, `EchoEndingSequence.cs`. Các view còn lại là `Scripts/Progression/PuzzlePanel.cs`, `Runtime/Preferences/PauseSettingsView.cs` và `Runtime/Preferences/AudioSettingsPanel.cs`.
- Tệp mới gồm `Scripts/UI/EchoDossierLayout.cs`, `Scripts/UI/EchoHospitalDossier.cs`, `Resources/DossierMenuPlate.jpg` và `Tests/PlayMode/DossierUi10D9PlayTests.cs`. [Đối chiếu mã nguồn](Validation/Prompt10D9/SourceAudit.json)
- SHA-256 của HospitalLevel, MainMenu và EndingCredits.json khớp bản 10D.8. Checkpoint `Checkpoints/Prompt10D9_20261109/Before.zip` chứa 413 tệp đã xác minh. SHA-256 `6825f94aa5e87913bf8f30720fc69a39e5e4a2618d82508c759cc6e6f90ebc74`.
- Đã kiểm trong Unity Editor ở hai độ phân giải 16:9. Trải nghiệm bằng thiết bị thật, các tỉ lệ khác và ảnh nền tối theo gu người chơi còn chờ duyệt. Quit chỉ chạy nhánh an toàn của Editor. Ảnh Settings giữ Master 0% từ thiết lập thử nghiệm sẵn có, không đổi giá trị mặc định của game. Credits vẫn hiện `[ĐIỀN TÊN NHÓM]` từ dữ liệu gốc vì chưa có tên nhóm xác nhận.
