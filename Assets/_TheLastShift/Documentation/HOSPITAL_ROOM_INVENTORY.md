# THE LAST SHIFT — Inventory phòng và phụ thuộc
Prompt 02 có đúng 10 phòng gameplay, 5 phòng mỗi tầng. Mọi khóa dưới đây chỉ là yêu cầu tương lai; hiện tất cả cửa đều đi qua được.

| Phòng | Mục đích | Props chính | Marker | Khóa/phụ thuộc tương lai |
|---|---|---|---|---|
| 101 Reception | Intro, nhận đèn pin, xuất phát và quay về thoát | Quầy chữ L hai nhánh/countertop, monitor, ghế chờ, queue posts, biển bệnh viện | FlashlightPickup_101, IntroductoryNote_101, PlayerSpawn_101, FinalExit_101, Checkpoint_Reception_101 | Cửa chính khóa sau intro; chỉ mở cuối bằng EscapeKey từ 205 |
| 102 Security | Cấp keycard và thông báo an ninh | Bàn security, 2 monitor, tủ | SecurityKeycard_102, SecurityNotice_102 | Keycard phục vụ quyền truy cập 104; chưa có khóa |
| 103 Archive | Tìm Fuse01 và maintenance note | 2 dãy kệ/boxes, fuse crate, lối giữa thoáng | Fuse01_103, MaintenanceNote_103 | Fuse01 + Fuse02 cho khôi phục điện tại 104 |
| 104 Engineering | Khôi phục điện, mở đường lên tầng hai | Generator, electrical panel, fuse box proxy, crate | Fuse02_104, Generator_104, FuseBox_104, KeycardLock_104 | Nhận keycard 102, fuses 103/104; trạng thái điện sẽ điều kiện hóa tầng 2 |
| 105 OldWard | Nhánh khám phá tùy chọn | 2 giường, bedside cabinet, medical stand | NarrativeNote_105 (ECHO017), HorrorEvent105 | Không đặt tiến trình bắt buộc trong phòng này |
| 201 PatientWard | Hồ sơ ECHO017 và clue keypad | 2 giường, medical cabinet, bàn hồ sơ | PatientRecord_201, KeypadClue_201 | Cấp clue cho 203; không triển khai mã/record gameplay |
| 202 Operating | Reveal The Watcher, có khoảng quay đầu | Operating table, surgical cart, lighting proxy không collider | MonsterReveal_202 | Future reveal/event; không spawn enemy |
| 203 Laboratory | Nơi nhập mã bốn chữ số | 2 lab benches, equipment, keypad ở cao 1.4 m so với sàn | Keypad_203, ResearchNote_203 | Nhận clue 201, kết quả puzzle mở 204 |
| 204 Control | Điều khiển isolation và audio log | Console, 3 monitor, unlock panel | ControlConsole_204, AudioLog_204, IsolationUnlock_204, FuturePuzzleLockedDoor_204 | Cửa sau puzzle 203; control này mở 205 |
| 205 Isolation | Điểm bắt buộc, nhận khóa thoát và twist | 1 giường kim loại, wall monitor, restraint proxy, key cabinet, accent đỏ | EscapeKey_205, Photograph017_205, FinalChaseTrigger_205, FutureIsolationLockedDoor_205 | Mở bởi 204; lấy EscapeKey rồi quay xuống 101 |

## Tuyến không gian đã chuẩn bị
101 → 102 → 103 → 104 → cầu thang trung tâm phía nam → 201/202 → 203 → 204 → 205 → cầu thang → 101.
105 là nhánh tùy chọn đi từ đoạn nối phía đông tầng 1.
Mọi phụ thuộc là thiết kế tích hợp tương lai; Prompt 02 không thực thi điều kiện truy cập.

## Lưu thông và AI
Hai hành lang rộng danh nghĩa 5 m; 4 Patrol_01…04 nằm ở X=−16,−4,9,24; Z=0, Y=4.15.
Không có The Watcher/NavMeshAgent hoặc FSM trong scene.
ServiceSpaces, CentralStaircase, ExteriorStructure và các marker không được tính là phòng gameplay.
Sử dụng serialized references khi tích hợp, không tìm room/object theo chuỗi ở runtime; tên trong greybox dùng cho authoring/QA.

## Phân công tài nguyên
Thêm nội thất hoàn thiện bằng prefab, giữ đường thông thủy và vùng tiếp cận marker.
Không đặt props/door collider vào lòng cửa hoặc hành lang; sau mỗi thay đổi layout phải chạy lại tests, collision traversal và NavMesh audit theo agent thực.
Generator có quyền sở hữu nhánh Hospital và các Prompt02Generated; tránh chỉnh tay rồi rebuild làm mất thay đổi chưa đưa vào source.
