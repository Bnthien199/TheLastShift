# Phase 00 · Kiểm tra toàn game

**Kết luận: FAIL theo tiêu chí nghiệm thu đầy đủ.** Còn 47 bài EditMode không đạt và chưa đủ mẫu standalone để chứng nhận 60 FPS toàn tuyến hoặc 30 FPS ở Low.

## Trạng thái và sửa lỗi

Dự án Unity 6000.5.6f1. Thư mục dự án không có Git repository nên không xác định được thay đổi chưa commit. Đã sao lưu tệp trước khi sửa ở `Checkpoints/Phase00_20261202`. Các bài tự ghi bằng chứng được chạy trên bản sao riêng. Phiên này sử dụng Unity CLI vì connector Unity MCP không hiện diện.

- Controller vốn nhân mouse delta với hệ số 0,1 được serialize trên prefab. Menu chỉ có âm lượng. Đã nối slider 25–300% vào cả yaw và pitch; mặc định 100% giữ tốc độ cũ. Mouse delta được áp dụng một lần mỗi Update. Menu và Pause dùng cùng bảng cài đặt, khóa con trỏ và ưu tiên Esc đi theo cơ chế sẵn có.
- Trang Chuột / Hình ảnh cho phép đổi giới hạn 30/60/120/tự do, VSync, độ phân giải, chế độ cửa sổ, mức chất lượng, khoảng bóng, render scale, bộ đếm FPS và độ nhạy. Khi chọn giới hạn cố định, VSync tắt. Bật VSync chuyển quyền canh khung hình cho màn hình. Low giảm render scale và khoảng bóng trên bản URP chạy trong bộ nhớ. Mặc định trên mỗi trang phục hồi nhóm tương ứng. Giá trị dùng PlayerPrefs.
- Bộ đếm lấy số khung thực chia tổng thời gian thực. Tham số Windows `-tls-frame-audit` mở ghi số đo theo cửa sổ 600 khung vào player log.
- Probe trước khi tối ưu đo CPU phía Watcher kể cả khi Dormant; một giá trị sin giống nhau được tính cho 4.637 đỉnh ở mỗi lần cập nhật. Đã tính một lần mỗi tư thế. Phép kiểm tra không cô lập riêng chi phí lượng giác; các spikes còn lại cần điều tra tiếp.

## Kiểm kê và hồi quy

Quét Assets ghi nhận 42 tệp scene (gồm bản sao lịch sử), 19 prefab, 213 script ở thời điểm audit. Build Settings bật MainMenu, HospitalLevel và SampleScene. Dữ liệu quét tĩnh và danh sách GUID cần phân loại nằm ở [AssetAudit.json](Validation/Phase00/AssetAudit.json). GUID chưa giải được bằng meta trên đĩa có thể thuộc tài nguyên nội bộ Unity. Việc này chưa chứng minh thiếu component ở runtime.

- EditMode trước **312/359**, sau **313/360**. Số tên bài lỗi mới 0. Bài slider kiểm tra thay đổi giá trị dùng bởi controller, PlayerPrefs và mở lại trang. Các lỗi cũ gồm giả định số renderer/mạch đèn từ các phase trước, tham chiếu checkpoint không có trong bản sao và kiểm tra lối vào gặp collider ghế. Từng thông báo gốc có trong [danh sách lỗi](Validation/Phase00/EditFailures.txt).
- PlayMode cuối **18/19**. Danh sách chính xác bài được chạy và kết quả trong [XML](Validation/Phase00/FinalPlay.xml). Phạm vi là bộ tập trung, gồm tuyến gốc, địch, Ending, Menu/Retry, âm thanh và Pause; chưa chạy toàn bộ kho PlayMode lịch sử.
- File dự án thay đổi (đường dẫn từ Assets/_TheLastShift):

- Runtime/Preferences/AudioSettingsPanel.cs
- Runtime/Preferences/DisplayPreferences.cs
- Runtime/Preferences/DisplayPreferences.cs.meta
- Runtime/Preferences/FrameAudit.cs
- Runtime/Preferences/FrameAudit.cs.meta
- Scripts/TheLastShift.Runtime.asmdef
- Scripts/AI/WatcherContactAnimator.cs
- Scripts/Player/FirstPersonController.cs
- Tests/EditMode/PhaseSettingsTests.cs
- Tests/EditMode/PhaseSettingsTests.cs.meta

## Đo FPS

Máy thử AMD Ryzen 7 7735HS, RTX 4050 Laptop, RAM 31994 MB. Hai lượt Editor dùng probe 08A ở 1920×1080, 15 khung làm nóng và 60 mẫu/kịch bản. Bảng ghi **FPS trung bình / 1% low / khung chậm nhất (ms)**. Với 60 mẫu, 1% low chỉ đại diện cho khung chậm nhất. Các điểm đặt camera và trạng thái do probe điều khiển. Số liệu CPU main/render, RAM, GC, draw calls, thời gian cập nhật tư thế và Canvas có trong hai CSV. Probe tự cấp phát bộ nhớ và ghi số liệu nên GC bao gồm chi phí đo.

| Kịch bản Editor | Trước | Sau |
|---|---:|---:|
| A_Menu | 189.5 / 138.5 / 7.2 | 249.9 / 163.3 / 6.1 |
| B_Reception | 65.2 / 29.4 / 34.0 | 102.3 / 92.2 / 10.8 |
| C_Corridor_Off | 82.2 / 48.9 / 20.5 | 103.0 / 90.7 / 11.0 |
| C_Corridor_On | 85.0 / 67.2 / 14.9 | 105.4 / 92.6 / 10.8 |
| D_Engineering_Power | 116.3 / 87.8 / 11.4 | 135.6 / 120.0 / 8.3 |
| E_Operating_Active | 97.4 / 76.9 / 13.0 | 129.5 / 113.2 / 8.8 |
| F_Patrol | 102.8 / 79.8 / 12.5 | 124.0 / 102.2 / 9.8 |
| G_Chase | 77.3 / 51.4 / 19.4 | 125.4 / 110.4 / 9.1 |
| H_Inventory | 71.0 / 54.1 / 18.5 | 89.1 / 77.4 / 12.9 |
| H_Inspect | 64.0 / 47.8 / 20.9 | 90.3 / 63.0 / 15.9 |
| I_Cinematic | 96.5 / 75.1 / 13.3 | 114.3 / 86.4 / 11.6 |
| I_Credits | 105.7 / 85.5 / 11.7 | 118.2 / 105.5 / 9.5 |

**Windows.** Build thành công. SHA-256 của EXE e0f2357d8e9db65fc9f144e51124e3b366089de2d8496979070510e2282c8596 [Các cửa sổ đo standalone](Validation/Phase00/StandaloneFrames.txt). Bản thực thi trong thư mục Builds/Windows/Phase00_20261202 của dự án. Chỉ các scene xuất hiện trong log mới có số đo standalone.

## Hạn chế nghiệm thu

Chưa xác định được một nguyên nhân duy nhất cho giật khung. Phòng có nhiều vật thể và góc UI có chi phí dựng hình khác nhau. Chưa tách riêng VRAM, chi phí âm thanh, physics, GPU theo từng pass, chi phí Subject 017 theo từng trạng thái bằng Frame Debugger; số nguồn âm phát không đại diện CPU âm thanh. Chưa có lượt người dùng chơi hết game với chuột thật, thử toàn bộ tổ hợp màn hình/tần số quét và cấu hình Low trên toàn tuyến. Kết quả bài đã qua không thay cho các kiểm tra này.

## Kiểm tra bổ sung trên Windows và trong Editor có giao diện

PlayMode ban đầu 18/19, bộ chuột và Menu 4/5. Trong batchmode, hai bài lỗi ở bước khóa con trỏ. Cả hai đạt khi [chạy lại có giao diện](Validation/Phase00/FocusRetest.xml), gồm đi bộ/chạy cầu thang và áp cùng delta ở độ nhạy 50% và 200% lên cả yaw và pitch. [Bài rà script thiếu và các bài Menu](Validation/Phase00/InputAndMenu.xml) đã chạy. Tuyến chính đạt 190/190 bước. Lệnh Esc tự động trong bản Windows chưa được xác nhận bằng phím vật lý.

Tại Reception 101, camera đứng ở vị trí bắt đầu sau khi bấm Bắt đầu ca trực trong cửa sổ Windows 1920×1080. Bảng lấy trung vị các cửa sổ 600 khung cho mỗi chỉ số. Loại lượt cửa sổ ẩn. Hai lượt đo khác thời điểm, cột Low áp dụng preset qua giao diện rồi vào game. Thiết lập cá nhân đã trả về chất lượng Gốc sau thử nghiệm.

| Mức | Số cửa sổ | FPS | 1% low | Khung chậm nhất toàn lượt, ms |
|---|---:|---:|---:|---:|
| Gốc | 14 | 183.5 | 101.3 | 18.64 |
| Low | 6 | 207.1 | 74.3 | 59.47 |

Player log có hai cảnh báo khởi tạo NavMeshAgent. Chưa quy được cảnh báo cho một agent cụ thể. GPU timing và một số recorder không trả dữ liệu trong bản Player. Chưa đo riêng VRAM và chưa có lượt profiling standalone lúc địch truy đuổi. Trong Editor ở Reception, CPU tính tư thế Watcher trước/sau là 2,06 / 1,54 ms; hai lượt đo chưa tách các tác vụ nền. Sau các lượt đo, đã rút ngắn chữ trên nút Tỉ lệ render để tránh cắt dòng ở 1080p, rồi build lại.
