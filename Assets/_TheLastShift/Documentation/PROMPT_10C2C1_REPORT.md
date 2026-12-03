# PROMPT 10C.2C.1 — Safe Steering & Continuous Route

Ngày: 28/10/2026 — Unity 6000.5.6f1. Kết quả: **PASS kỹ thuật** trong phạm vi các tuyến/collider đã kiểm tra. Subject 017 vẫn **inactive** trong scene lưu; chưa triển khai hunting AI.

| Hạng mục | Trạng thái |
|---|---|
| CONTINUOUS NAVIGATION | PASS — thuận/ngược, Crawl/FastCrawl, mỗi tuyến 17/17 chặng |
| SKIN CLEARANCE | PASS theo QA native 60 Hz; không ghi nhận penetration vượt ngưỡng gốc 0,00001 m |
| ANIMATION | PASS kỹ thuật: clip gốc, blend/hold, quay, bò lùi, Pause/Resume; độ tự nhiên cần xem trực tiếp |
| GAMEPLAY PRESERVATION | PASS kiểm tra tập trung + hash; không phải chứng nhận chạy lại toàn bộ critical route |

## Nguyên nhân và bằng chứng trước/sau

NavMeshAgent capsule đi được nhưng không bao hết đầu dài, lệch tâm và sweep khi quay. Đường chéo Corridor03 → Door302 của motor cũ làm **Head_30, vertex 5032** xuyên **Wall03_CorridorSouth_1: 2,379 mm** tại root `(2.8093646, 8.0050001, -1.2497282)`, yaw `260.770111°`, FastCrawl_Doorway.

Đã tái hiện đúng lỗi bằng bài gốc trước sửa: NUnit **FAIL mong đợi**. Bài gốc sau sửa **PASS**, 17 chặng, 20.390 lần kiểm tra skin, **214,91 giây thực**; không thay assertion, timeout hoặc dung sai của bài đó. Bằng chứng gốc đã khôi phục đúng byte từ checkpoint; kết quả mới nằm riêng trong [OriginalCorrected](Validation/Prompt10C2C1/OriginalCorrected/ContinuousRoute.json).

## Thay đổi motor/animation

- Profile từ **9.072 mẫu clip và nội suy pose khớp**, bao tam giác theo cell Y/Z, đệm ngang **15 mm**. Blend thực được kiểm chứng thêm bằng Animator native. Runtime dùng proxy, không BakeMesh/quét vertex mỗi gameplay frame. Chỉ chiếu XZ khi collider cao bao trọn chiều cao toàn skin; vật thấp vẫn kiểm tra 3D.
- Planner xét **vị trí + 32 hướng** trên lưới 0,1 m, cho phép bò tiến/lùi và quay tại vị trí đã kiểm tra sweep. Ưu tiên lane hành lang có cả NavMesh raycast và envelope an toàn; fallback weighted A* 1,35. Cache pose/nav/turn; tối đa 8 lượt mở node/update, 32.000 node, 180 giây game/command, hai lần replan trước khi dừng có lý do.
- Agent sở hữu mọi dịch chuyển sau lần spawn QA. Motor giữ agent/velocity trước quay, kiểm tra toàn cung quay với mẫu ≤1° và đệm giữa mẫu. Tái dùng chứng nhận cung quay chỉ khi root đứng yên chính xác; không tự kiểm tra lại một cung đang thu ngắn rồi giữ lặp vô hạn.
- Giữ waypoint approach/exit, đăng ký portal, `RequiresMovementHold`, blend **0,32 s** và chuyển về gait thường. Đích thay đổi trong crossing được hoãn đến khi qua hết cửa; không bỏ checkpoint portal.
- Controller **riêng** dùng phase theo quãng dịch chuyển có dấu, stride Crawl **0,48 m**, FastCrawl **0,72 m**; bò lùi đảo phase, không đảo bằng Animator.speed âm. Giữ tốc độ gốc khoảng **0,1846 / 0,5333 m/s**, root motion tắt. Tham số lựa chọn Crawl thường của API vẫn hoạt động.

## Kiểm tra thực tế

**9/9 EditMode PASS**: contacts/loop/envelope 2A, selector, scale/rig/material, NavMesh độc lập, inactive QA actor, không missing script, và proxy từ chối đúng tư thế lỗi đã ghi nhận.

**16/16 PlayMode tập trung PASS**: 1 bài gốc, 1 harness chứa 4 tuyến độc lập, 14 bài hồi quy. Harness dùng bốn actor QA độc lập trên cùng collider tĩnh gốc, mỗi actor một lần spawn marker 303; đây không phải test crowd. Cả bốn tuyến dùng NavMeshAgent thật, không dịch root thủ công/Warp giữa đường, không chuyển vị trí player hoặc bơm inventory để giả PASS.

| Tuyến | Chặng | Giây game* | Lần kiểm tra skin | Motor trung bình / đỉnh (ms) |
|---|---:|---:|---:|---:|
| ForwardFast | 17/17 | 339.83 | 20,390 | 0.492 / 11.232 |
| ReverseFast | 17/17 | 331.72 | 19,903 | 0.430 / 11.863 |
| ForwardCrawl | 17/17 | 773.98 | 46,439 | 0.224 / 12.051 |
| ReverseCrawl | 17/17 | 758.25 | 45,495 | 0.199 / 9.649 |

*Thời gian gồm planning, hold, quay và settle. Tổng **132.227** lần BakeMesh/kiểm tra 9.964 vertex ở 60 Hz; CSV trace riêng ở 10 Hz. Bước root lớn nhất **8,889 mm Fast / 3,077 mm Crawl**, không có spike >20 mm. Threshold penetration gốc giữ nguyên. Kiểm tra proxy trên skin thực được lấy thêm mỗi 60 frame.

Hồi quy gồm:

- **16 lượt qua cửa** 301–304 × hai chiều × hai gait, tất cả PASS; min khoảng cách skin-AABB tới frame **91,75 mm Crawl / 76,98 mm Fast**. Alignment hold trước chuyển động PASS.
- Đổi đích giữa crossing/tiếp cận portal, quay đầu 304, tránh unsafe turn, timeout/deadlock và Crawl thường ngoài cửa PASS. Tất cả đích kiểm tra đều đến được.
- Subject 017 Pause/Resume giữ root và bone, từ chối Floor2/stairs; Watcher tuần tra/footsteps native và Pause vẫn PASS.
- Smoke API pickup/fuse/generator/door/keypad; slider/persistence; ending/Skip/Replay/Menu/Start mới PASS. Esc-to-Credits nhận đúng **InputAction callback** từ phím queue native, không gọi thẳng Skip để giả test bàn phím.

Các lần thử trung gian có FAIL: lane quá cứng, thiếu bao blend cánh tay, góc lưới 45°, kiểm tra lại cung quay và giới hạn tìm kiếm. Đã giữ toàn bộ kết quả, không che FAIL; xem [TestRuns.csv](Validation/Prompt10C2C1/TestRuns.csv). Kết quả chốt là các job `FullRouteMatrix_I`, `OriginalContinuous_Final2`, `FocusedEdit_Final`, `FocusedNative_Final`.

## Tệp thay đổi

Các đường dẫn dưới đây nằm trong `Assets/_TheLastShift/`:

- `Scripts/Navigation/Subject017Floor3Motor.cs` — steering, planning, hold/replan, phase theo displacement.
- `Scripts/Navigation/Subject017ClearanceProfile.cs` — profile, proxy world và pose planner mới.
- `Scripts/Presentation/Subject017DoorwayAnimator.cs` — giữ phase khi controller integration có tham số phase.
- `Prefabs/Characters/Subject017_Floor3_QA.prefab` — tham chiếu profile/controller riêng.
- `Settings/Navigation/Subject017Clearance10C2C1.asset`, `Art/Subject017/Steering10C2C1/Subject017_Steering.controller` — asset integration mới.
- `Editor/Subject017SteeringAuthoring10C2C1.cs` — tạo profile, không sửa clip nguồn.
- `Tests/EditMode/Subject017SafeSteering10C2C1Tests.cs`; `Tests/PlayMode/Subject017SafeSteering10C2C1PlayTests.cs`, `Subject017RouteMatrix10C2C1PlayTests.cs` — QA mới.
- Báo cáo này và `Documentation/Validation/Prompt10C2C1/` — JSON/CSV, ảnh thật, audit. Cầu Editor tạm đã gỡ, chỉ lưu bản `.cs.txt` tham khảo.

## Bảo toàn, compile và giới hạn

Checkpoint: `Checkpoints/Prompt10C2C1_20261028_Before/BeforeSteering.zip`, CRC đã kiểm tra, SHA-256 `a2f1092f57d672f536d0c2866c449dc02ab3ce0e7c337d8eec5d3b4c8a511339`. Có manifest **6.149 tệp gốc** và backup bổ sung bằng chứng hồi quy.

Audit: **6.146 tệp gốc nguyên byte**; chỉ ba tệp gốc đổi là motor, selector và prefab QA. Scene HospitalLevel, collider/geometry, NavMesh cả hai enemy, kích thước agent, scale/model/rig/material/clip nguồn, Watcher, 30 power circuits, progression, audio/Pause/Ending/credits và build settings giữ nguyên. Xem [PreservationAudit.json](Validation/Prompt10C2C1/PreservationAudit.json).

Compile sau gỡ cầu tạm: **0 lỗi**, domain reload hoàn tất. Còn hai dòng cảnh báo CS0618 cũ cùng vị trí `Floor03FoundationTests.cs:20` (EntityId → int), không sửa ngoài phạm vi. Không phát hiện NavMesh spawn/path error trong lượt kiểm tra cuối. Unity MCP không sẵn trong phiên công cụ này; các test chạy bằng Unity Test Framework native qua Editor, không mock movement.

Giới hạn: proxy dựa trên mẫu và collider tĩnh lúc spawn; không chứng nhận mọi pose/đích/collider động ngoài phạm vi QA. Planning vẫn có độ trễ ở thao tác chật, cần xem lại caching/budget khi tích hợp AI đổi đích liên tục. Pivot/bò lùi cần duyệt thị giác trực tiếp; ảnh tĩnh không chứng minh motion quality. Số CPU ở bảng là Editor với actor QA; render harness tạm 320×180, đã khôi phục, **không chứng nhận FPS game/Windows**. Không chạy lại full critical route, không triển khai AI, không build Windows hay đóng gói.

## Ảnh tổng hợp

Một [contact sheet](Validation/Prompt10C2C1/ContactSheet.png) từ screenshot Unity thật và trace CSV. Ảnh có đèn QA tạm, đã dọn; các camera không khớp vị trí nên không dùng để so chất lượng art/lighting.
