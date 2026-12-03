# THE LAST SHIFT — PROMPT 04B REPORT

Ngày: 16/10/2026 — Asia/Bangkok. Kết quả: **PASS trong phạm vi 04B**.

## 1. Project và audit

Project: F:/Study/CongNgheMoi/CuoiKy/TheLastShift. Unity 6000.5.6f1 / URP; scene Assets/_TheLastShift/Scenes/HospitalLevel.unity.
Đã đọc báo cáo 04A, 03B, PROJECT_STATUS, HOSPITAL_MAP_SPEC; kiểm tra code cửa, inventory, raycast interaction, Inspect, UI state, input, marker và collider thực tế. MCP kết nối được, project biên dịch thành công.
Checkpoint trước sửa: Documentation/Validation/Prompt04B/Backup/. Có bản scene gốc Scenes_HospitalLevel.unity.txt, code/test cũ, patient asset, status và danh sách GlobalObjectId. Checkpoint scene giữa các phase: AfterPhase4.unity.txt, AfterPhase7.unity.txt. Bản cuối: FinalHospitalLevel.unity.txt.

## 2. Tái sử dụng cửa

Không sửa DoorController.cs, DoorAccessCondition.cs hoặc IGameFlagProvider.cs. Kiểm tra byte xác nhận DoorController giống bản trước 04B; motor TickMotion/PoseBlocked/ApplyPose và chống đẩy CharacterController được giữ nguyên.
Dùng đúng API DoorController.SetGameFlagProvider(IGameFlagProvider), Initialize(), CanInteract(PlayerInventory), TryInteract(PlayerInventory), StateChanged và DoorAccessCondition.Evaluate.
Sáu DoorController trong scene dùng đúng năm asset hiện hữu tại Settings/Doors; không tạo condition trùng:
- EngineeringDoor_104 → Room104_SecurityKeycard.
- StairPowerGate_West và StairPowerGate_East → Staircase_POWER_RESTORED.
- ControlDoor_204 → Room204_KEYPAD_SOLVED.
- IsolationDoor_205 → Room205_ISOLATION_UNLOCKED.
- MainExitDoor_101 → Exit101_EscapeKey.

Các leaf được lưu ở tư thế mở trong authoring như 04A để giữ các bài kiểm tra architectural clearance; startsOpen=false và Awake áp lại collider Closed trước gameplay. Không suy diễn trạng thái Play từ tư thế Scene View.

## 3. GameProgressionManager

Một HashSet<string> là nguồn cờ duy nhất cho POWER_RESTORED, KEYPAD_SOLVED, ISOLATION_UNLOCKED. IsFlagSet(null/unknown)=false; SetFlag chỉ nhận ba ID hợp lệ, lần lặp trả false và không phát event trùng.
FlagChanged(string) là điểm tích hợp objective tương lai. State chỉ thuộc session, không lưu đĩa.
Bốn cửa dùng flag có gameFlagSource trỏ đúng manager và được gọi SetGameFlagProvider trong Start, sau mọi DoorController.Awake. Không tìm object toàn cục trong runtime.
Chìa thoát chỉ được xác định qua PlayerInventory.HasItem("escape_key"); không có escape-key flag.

## 4. Fuse box và máy phát

FuseBoxController dùng hai installation slot độc lập fuse_01/fuse_02. Chỉ lắp khi sở hữu đúng item; thiếu hiển thị “Chưa tìm thấy cầu chì cần thiết.”; lặp không phát Changed lần nữa. Item vẫn trong inventory.
E tại FuseBox_104 mở PuzzlePanel. Hai nút cập nhật ĐÃ LẮP, vô hiệu hóa slot đã lắp.
GeneratorController chỉ SetFlag(POWER_RESTORED) khi cả hai installation đã hoàn tất; chỉ sở hữu item chưa đủ. Có thông báo tiếng Việt và point light cyan nhỏ; kích hoạt lặp an toàn.
Target hộp cầu chì tại (22.3,1.4,5). Marker Generator_104 giữ (19,1.9,9); nút gameplay ở mặt trước máy tại (19,1.6,7.94). Lần kiểm tra đầu chứng minh proxy thân máy che ray tại marker; đã lưu InitialGeneratorOcclusion.txt, chuyển riêng nút ra mặt trước và chạy lại toàn tuyến đạt. Không sửa thân máy hoặc tường.

## 5. Cầu thang

Lối Door_StairFloor01 ở (1,0,-2.625) rộng 3 m, nên dùng hai leaf rộng 1.4 m, cao 2.38 m, dày .08 m:
- West hinge (-.42,0,-2.625), yaw 0, mở -90°.
- East hinge (2.42,0,-2.625), yaw 180°, mở +90°.
Hai cánh mở về phía corridor sát mép, không chắn đường tim corridor, không quét vào bậc đầu. Không đổi structural geometry.
Trước điện, collider thực chặn capsule. Sau điện, dùng E mở từng cánh; unlock được giữ qua đóng/mở. Door_StairFloor02 ở (5,4,-2.625) giữ thông thoáng, không thêm khóa thứ hai. Đã đi lên và xuống bằng CharacterController, không teleport trong tuyến critical path.

## 6. Keypad và hồ sơ 201

Mã: **1408**.
PatientRecord_201 vẫn dùng document asset patient_echo_017, giữ ECHO-017 và Inspect/related item. Manh mối đã thay placeholder:
“Ngày xảy ra sự cố ECHO: 14/08/2014.
Mã truy cập khẩn cấp sử dụng ngày và tháng của sự cố theo định dạng DDMM.”
Không tiết lộ ending.
Keypad_203 target tại (1.4,5.4,4.5), có 0–9, tối đa bốn chữ số, Xóa hết, Xóa số và Xác nhận. Sai/thiếu/non-digit không đặt cờ; 1408 đặt KEYPAD_SOLVED một lần, gửi lại an toàn. Feedback đúng/sai có màu cyan/đỏ tiết chế.

## 7. Cửa 204, console và 205

Cửa 204 tại frame (15.5,4,2.625), hinge x=14.68; khóa trước KEYPAD_SOLVED và mở sau mã đúng.
ControlConsole_204 (15.5,5.3,12) và IsolationUnlock_204 (19.3,5.4,9) là hai marker khác vị trí. Chỉ triển khai một target console tại ControlConsole_204; marker IsolationUnlock không trở thành nút trùng.
Console yêu cầu KEYPAD_SOLVED, qua E/raycast trong phòng 204, đặt ISOLATION_UNLOCKED một lần và báo “HỆ THỐNG ECHO: ĐÃ MỞ KHÓA KHU CÁCH LY.”
Cửa 205 tại frame (25.5,4,2.625), hinge x=24.68; khóa tới khi console chạy. Cả hai cửa dùng leaf/motor 04A mở vào phòng -90°. Không consume item.
Escape key và Photograph017_205 giữ nguyên, portrait vẫn là placeholder chủ ý.

## 8. Cửa thoát 101

MainExitDoor_101 dùng condition Exit101_EscapeKey. Hinge (-25.875,0,1.12), yaw 90°, leaf rộng 2.24 m mở -90° vào lobby; không đổi frame/canopy/porch.
Thiếu escape_key bị từ chối, có key mới mở, key không mất. ExitReady và ExitReadyChanged chỉ phát sau StateChanged(Open) của chính cửa này và kiểm tra inventory thật. Nhặt key hoặc gọi console không hoàn thành game.
Đã đi capsule xuyên qua cửa ra porch sau khi mở. Chưa cinematic/credits.

## 9. Puzzle UI và input

UIStateManager mở rộng enum Puzzle, chỉ Gameplay ↔ Puzzle. Một active puzzle root, không thêm Canvas/EventSystem/input action hoặc cursor controller.
BeginOverlay dùng gate 03B: movement/look bị chặn, PlayerInteraction và FlashlightController tạm dừng; cursor thuộc FPS được release. Escape đóng qua UI/Cancel cũ, Tab bị bỏ qua; Inventory/Inspect giữ cách hoạt động cũ.
PuzzleRoot nằm dưới OverlayCanvas hiện hữu; bảng 620×800 trên reference 1920×1080, mặt nền alpha .91, nền xanh xám/cyan và text tiếng Việt. Không phủ opaque toàn màn hình hoặc blur.
Đã xem trực tiếp KeypadVisible.png và FuseVisible.png từ tool chụp Game View có Overlay UI.

## 10. EditMode regression

**120/120 PASS, 0 fail, 0 skip**, chạy toàn assembly TheLastShift.EditModeTests; kết quả chi tiết trong EditModeResults.json.
Gồm 95 case trước và 25 case mới. Không xóa test/case; các assertion hành vi cửa, collision, inventory, Inspect, kiến trúc và input cũ vẫn chạy.
Hai kỳ vọng cũ được cập nhật minh bạch vì scope đã thay đổi:
- DoorAccessTests: scene từ một cửa thành sáu, kiểm tra cấu hình và UI/HUD ref của cả sáu; chọn cửa 104 theo security_keycard khi kiểm tra baseline, giữ toàn bộ yêu cầu gốc của cửa 104.
- UIInventoryInspectTests: thay yêu cầu “chưa xác định mã” bằng ngày 14/08/2014 + DDMM + không còn placeholder; giữ các assertion story, document count và photograph.
Case mới phủ flags/unknown/idempotence, fuse đúng/sai/lặp/no-consumption, generator đủ installation, hai cánh cầu thang qua đóng/mở, wrong/correct/repeat keypad, giới hạn bốn số/xóa/confirm, Puzzle input/Tab/Escape, cửa 104/204/205/exit và wiring scene.

## 11. Play Mode và tuyến vật lý

**133/133 kiểm tra critical path PASS**, 58 waypoint thực với CharacterController.Move; feet Y=.03…4.03. Inventory/cờ rỗng đầu session; không thêm item/cờ để bỏ qua chuỗi tiến trình.
Tuyến: 101 → 102 nhặt thẻ → 103 nhặt fuse01 → 104 mở bằng thẻ, nhặt fuse02/lắp hai fuse/chạy máy → cầu thang → 201 Inspect clue → 202 ghé kiểm tra → 203 nhập sai rồi 1408 → 204 mở và chạy console → 205 mở/nhặt escape_key → cầu thang xuống → 101 mở cửa và đi ra.
Tương tác thế giới được kiểm tra qua camera ray và PlayerInteraction.TryInteract, đúng range/nearest solid; nút puzzle dùng onClick thật. FPS Update tạm dừng riêng trong probe dẫn đường, không giả nhận đây là thao tác WASD thủ công.
**10/10 kiểm tra Input System Keyboard/Mouse ảo PASS** qua player loop: E mở fuse panel, W không di chuyển, delta chuột không look, E/F không hoạt động, Tab không stack Inventory, Escape đóng và khôi phục gameplay/cursor.
Probe input riêng có đặt lại pose và thêm flashlight để kiểm tra F; thao tác này diễn ra sau khi critical path đã hoàn tất, không là bằng chứng thu thập item trên tuyến.
Bổ sung traversal 48 waypoint ở 3 m/s qua cả 10 phòng, lên/xuống và trở về; PASS.
30 assertion Play 04A là baseline lịch sử được người dùng chấp nhận; không gộp chúng vào số 143 của lần này hoặc tuyên bố đã chạy lại nguyên probe 04A. Regression motor/obstruction vẫn chạy trong EditMode và source motor giữ nguyên.

## 12. Scene và Console

887/887 object trước 04B còn identity/name/pose/activation theo manifest trước sửa. Scene cuối 968 objects, 1 player camera, 1 AudioListener, 1 EventSystem, 2 Canvas.
Validator: 0 issue, 0 missing script, 0 broken prefab. Hành lang và doorway clearance tests cũ PASS; sáu cửa không chồng thành duplicate tại một frame.
Console sau compile/Play không trả project error. Ở kiểm tra cuối, có 1 warning transport MCP: [WebSocket] Unexpected receive error: WebSocket is not initialised; kết nối đã phục hồi và retry thành công. Không quan sát compile/runtime gameplay error. Không clear Console để che lỗi. Một lần gọi read_console cuối bị ngắt session MCP; execute_code ngay sau đó thành công và đã retry Console. Đây là lỗi transport công cụ, không phải compile/runtime gameplay.
Scene lưu, Play dừng. Session gameplay trong probe không bị lưu thành cờ hoặc inventory trên đĩa.

## 13. Files

Mới:
- Scripts/Progression/GameProgressionManager.cs
- Scripts/Progression/FuseBoxController.cs
- Scripts/Progression/GeneratorController.cs
- Scripts/Progression/KeypadController.cs
- Scripts/Progression/PuzzlePanel.cs
- Scripts/Progression/IsolationConsole.cs
- Tests/EditMode/ProgressionPuzzleTests.cs
- Documentation/PROMPT_04B_REPORT.md và Validation/Prompt04B/ (backup, result JSON/txt, ảnh, probe source .cs.txt).

Sửa:
- Scripts/UI/UIStateManager.cs
- Scenes/HospitalLevel.unity
- Settings/Documents/patient_echo_017.asset
- Tests/EditMode/DoorAccessTests.cs
- Tests/EditMode/UIInventoryInspectTests.cs
- Documentation/PROJECT_STATUS.md
- Các .meta tương ứng Unity quản lý.

Không sửa FPS Controller, Player prefab, PlayerInteraction, inventory, flashlight, Inspect implementation, input asset, các condition asset hoặc greybox generator.

## 14. Bằng chứng và tái chạy

Documentation/Validation/Prompt04B/:
- EditModeResults.json: toàn bộ 120 result.
- PlayModeCriticalPath.txt: 133 assertions/58 waypoints.
- PlayModeInput.txt: 10 kiểm tra phím/chuột ảo.
- AllRoomsTraversal.txt: 48 waypoint/10 phòng.
- PreservationAudit.txt: object và code trước/sau.
- KeypadVisible.png, FuseVisible.png: ảnh UI đã xem.
- CriticalPathProbe.cs.txt: method body để chạy bằng execute_code khi vừa vào Play, HospitalLevel session sạch.
- InputProbe.cs.txt: method body chạy riêng sau critical path; cần Game View focus và chờ callback ghi result.
Hai probe là công cụ QA, không được compile hoặc auto-run vào game. Không chạy critical probe trên session đã có item/cờ.

## 15. Giới hạn

Chưa kiểm tra bàn phím/chuột vật lý, OS Alt+Tab ở pass này hoặc Windows player build. UI và thế giới vẫn là greybox. Chưa persistence, audio, AI, cinematic hoặc credits.
Portrait thiếu là placeholder được duyệt, không phải lỗi 04B. Chưa có blocker quan sát được trong chuỗi đã chạy; việc xác nhận cảm giác chơi bằng tay vẫn thuộc manual acceptance.
Không coi traversal CharacterController bán tự động là đo hiệu năng hoặc kiểm thử NavMesh của monster.

## 16. Manual QA

1. Play HospitalLevel từ session sạch: thử cửa 104, cầu thang, 204, 205 và exit trước khi đủ điều kiện — phải bị khóa.
2. E nhặt thẻ 102 và fuse01 ở 103; mở 104 bằng thẻ, nhặt fuse02. Hộp cầu chì: thử slot thiếu, lắp đúng từng slot; item vẫn trong Tab inventory.
3. E máy phát khi thiếu fuse phải từ chối; đủ fuse thì có đèn/báo điện. Mở hai cánh cầu thang bằng E; đi lên, đóng/mở từ hai phía và xuống lại.
4. Đọc hồ sơ 201: ngày sự cố 14/08/2014 + DDMM. Kiểm tra 202 vẫn thông.
5. Keypad203: thiếu số/sai 0000 không mở204; thử Xóa số/Xóa hết, nhập1408. Cửa204 mở; console mở cách ly; 205 mở sau đó.
6. Nhặt key205, đọc ảnh placeholder. Quay xuống101, key vẫn trong inventory; exit mở và đi được ra porch.
7. Trong hai puzzle: giữ W/chuột/E/F/Tab, chỉ UI hoạt động. Escape/nút × trả gameplay; Tab Inventory và Inspect cũ vẫn đóng/mở đúng. Thử focus/Alt+Tab thực tế.
8. Stop/Play phải reset session. Kiểm tra Console và thử cản đường cửa lúc mở/đóng để xác nhận cảm giác motor04A.

## 17. Khôi phục

Dừng Play trước khi khôi phục. Backup/Scenes_HospitalLevel.unity.txt là nội dung scene trước04B; sao chép lại HospitalLevel.unity khi cần. Phục hồi các source/test/document/status tương ứng từ Backup (tên thư mục được thay bằng dấu _), rồi refresh/compile. Không dùng checkpoint .txt như build scene mới, không tự ý xóa asset ngoài04B.
AfterPhase4/AfterPhase7 giữ các mốc tích hợp giữa chừng; FinalHospitalLevel là snapshot cuối. GUID scene chính giữ nguyên.

## 18. Sẵn sàng Prompt 05

Sẵn sàng làm Monster AI trong bước tiếp theo. Điểm tích hợp: FlagChanged, các cờ authoritative, trạng thái cửa và ExitReadyChanged.
Cần thiết kế/test lại kích thước agent, NavMesh và xử lý cửa cho monster; không suy ra AI traversal từ kiểm thử player hiện tại.
