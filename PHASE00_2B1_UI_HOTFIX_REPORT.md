# Phase 00.2B.1 · Hotfix Pause / Cài đặt

**PASS cho hotfix UI.** Đã build Windows x64 bằng Unity 6000.5.6f1 trên nhánh local `fix/stability` và xác minh cửa sổ bản bàn giao khởi động, phản hồi. [Bản Windows](Builds/Windows/Phase002B1_UIHotfix/TheLastShift.exe) · [Ảnh Pause → Cài đặt ở 1920×1080](Checkpoints/Phase002B1_20261204_235810/PauseSettings1080.png)

**Nguyên nhân.** PauseSettingsView đặt lại RectTransform của QUAY LẠI sau khi panel chung đã bố trí ba nút. Tại kích thước tham chiếu, mép phải của QUAY LẠI ở −114, mép trái của CHUỘT / HÌNH ẢNH ở −165, tạo vùng chồng 51 đơn vị. Panel dùng uGUI Text và Image làm vùng nhấn. Các nút đặt theo tâm, không dùng HorizontalLayoutGroup, LayoutElement hay TMP để tính vị trí.

**Sửa.** AudioSettingsPanel.cs sở hữu bố cục và kiểu hiển thị của cả hàng. PauseSettingsView.cs gọi lại cùng phương thức khi mở Pause. Ba nút có chiều cao 64, tâm ngang lần lượt −346, 0, 346. Khoảng hở thực ở 1080p là 43,5 và 46 pixel. QUAY LẠI trên trang Chuột / Hình ảnh mở lại trang âm thanh và đưa focus về nút chuyển trang. QUAY LẠI trên trang âm thanh trả về menu đã mở nó. Pause giữ timeScale bằng 0 cho tới khi Tiếp tục.

**Kiểm chứng.** EditMode 1/1, PlayMode hồi quy 8/8, thêm một bài Game View kiểm tra riêng 2560×1440. Phép đo trên Windows Player QA mở Main Menu, Pause, hai trang Cài đặt, Inventory, Inspect và hộp xác nhận. Kiểm tra hình chữ nhật của nút, chiều rộng chữ và raycast tại ba điểm trên mỗi nút cuối hàng. Không thấy vùng nút chồng sau khi panel hiện. Windows chạy đúng 1280×720, 1600×900 và 1920×1080. Yêu cầu 2560×1440 trả về cửa sổ 2560×1251, kể cả khi chạy không viền. Đã kiểm tra bổ sung đúng 2560×1440 trong Game View. Ảnh đính kèm chụp trong bản Windows QA độc lập, dùng hai tệp giao diện giống bản bàn giao.

Lần đo đầu raycast Main Menu trong cùng khung vừa kích hoạt panel trả về sai. Đo lại sau hai khung hiển thị đạt trên cả ba nút. Mỗi vòng kiểm tra Windows xác nhận trở về đúng màn hình, số Canvas ổn định, một EventSystem và chuột Locked sau Resume khi cửa sổ có focus. Bài độ nhạy kiểm tra slider và giá trị được lưu. Mã tính độ nhạy và VSync khớp checkpoint Phase 00.2B. Người dùng đã xác nhận độ mượt, VSync, âm thanh và gameplay khi chơi. Lượt hotfix dùng điều hướng tự động, không đo lại benchmark.

[Checkpoint và log](Checkpoints/Phase002B1_20261204_235810/) · [Kết quả Windows sau khi panel hiện](Checkpoints/Phase002B1_20261204_235810/Retest/Layout.txt) · [Kiểm tra 1440p](Checkpoints/Phase002B1_20261204_235810/Editor1440/Test.xml)
