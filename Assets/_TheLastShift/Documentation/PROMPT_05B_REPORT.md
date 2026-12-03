# THE LAST SHIFT — PROMPT 05B REPORT

Ngày: 16/10/2026 — Asia/Bangkok.
Kết quả: **PASS trong scope05B**.
**Retry từ đầu HospitalLevel đã hoàn thành. Checkpoint giữa màn: DEFERRED**, không có snapshot/checkpoint được tuyên bố đã hỗ trợ.

## 1. Audit và bảo toàn

Project: F:/Study/CongNgheMoi/CuoiKy/TheLastShift, Unity6000.5.6f1/URP.
Scene: Assets/_TheLastShift/Scenes/HospitalLevel.unity.
Đã đọc05A/04B/PROJECT_STATUS và kiểm tra code AI/perception, agent/prefab/waypoint, cửa, progression, inventory, UI/input và build scenes.
Checkpoint trước sửa: Documentation/Validation/Prompt05B/Backup/ gồm scene, prefab, status và source/test trước05B. FinalHospitalLevel.unity.txt là snapshot cuối.
**988/988 object trước05B giữ identity/name/pose/activation**; scene997 objects,1Watcher,6DoorController,2Canvas,1EventSystem.
Không dựng lại bệnh viện, không bake/tạo NavMesh mới, không đổi điều kiện cửa, GameProgressionManager, inventory, Inspect, FPS, flashlight hoặc input bindings. Trigger202 và tuyến waypoint05A giữ nguyên.

## 2. State machine

WatcherAI hiện hữu được mở rộng, không thêm AI/state manager cạnh tranh.
Enum: Dormant, Patrol, Alert, Chase, Search, Caught.

| Chuyển trạng thái | Điều kiện |
|---|---|
| Dormant→Patrol | Trigger202 hiện hữu +POWER_RESTORED |
| Patrol→Alert | Tầm nhìn được xác nhận0.7s |
| Alert→Chase | Reaction0.8s, dùng thông tin đã quan sát |
| Chase→Search | Mất LOS2.5s, đã tới vùng LKP, đường không Complete/ngoài NavMesh hoặc bị vật rắn chặn1.2s |
| Search→Chase | Xác nhận visibility và đường Complete tới vị trí đang nhìn thấy |
| Search→Patrol | Hết6s mà không reacquire mục tiêu reachable |
| Chase→Caught | Đúng proximity và contact/LOS không bị chắn |

State chỉ được đổi trong WatcherAI. Caught là terminal tới khi scene reload; event Caught không phát lặp.

## 3. Chase và last-known position

Patrol1.4m/s; Chase3.8m/s; Search1.6m/s. Player sprint hiện hữu5m/s; Watcher chậm hơn sprint.
Detection11m/FOV95°/confirm0.7s, eye2.02m và các kiểm tra wall/door/solid/floor05A được giữ.
WatcherPerception thêm LastSeenGroundPosition; chỉ cập nhật khi ray tới player hợp lệ. WatcherAI.LastKnownPosition lấy từ quan sát này, không hỏi vị trí player ẩn để cập nhật search target.
Chase tính lại đường tối đa theo interval0.4s và ngưỡng target movement0.5m hoặc khi cần path mới. Không SetDestination mỗi frame.
NavMesh.SamplePosition theo đúng agent type +CalculatePath Complete trước SetPath. Mục tiêu ngoài vùng hoặc path không hoàn chỉnh chuyển Search tại vùng an toàn/last reachable.
Capsule sweep vật lý giữ agent dừng trước solid; không mở khóa hoặc bỏ collider để đi xuyên cửa.

## 4. Search

Điều tra vùng last reachable/LKP, sau đó lấy các offset gần1.4m có NavMesh/path hợp lệ, khoảng1.2s mỗi lần đổi điểm; dừng/nhìn quanh khi tới hoặc bị chặn.
Timer6s luôn tiến triển, kể cả không tìm được path; không đứng kẹt vô hạn.
Reacquisition cần visibility đã xác nhận và đường Complete. Player nhìn thấy nhưng ở ngoài NavMesh không làm Search/Chase nhấp nháy mỗi frame.
Khi người chơi ẩn sau tường hoặc xuống tầng1, memory giữ điểm được thấy cuối cùng. Mất mục tiêu xong về Patrol và tiếp tục tuyến cũ.

## 5. Caught

Chỉ bắt khi State=Chase, khoảng cách3D giữa hai actor≤1.3m và segment từ eye tới ngực CharacterController không có wall/door/prop/floor ngăn cách.
Contact gần không bắt buộc FOV trước mặt, nhưng vẫn phải qua ray obstruction; không bắt xuyên tường hoặc chỉ vì cùng tọa độXZ khác tầng.
Khi caught: stop agent, ResetPath, zero velocity, sau đó đặt isStopped=true; phát terminal state/event đúng một lần.
Native Play probe phát hiện ResetPath có thể đổi stop flag: thứ tự đã được sửa và xác minh cuối agent stopped=true/velocity0.
Không thêm damage animation hoặc death cinematic.

## 6. NavMesh và cửa

Giữ asset WatcherFloor02, agent type The Watcher, capsule radius.32/height2.1 và sáu waypoint05A. Agent không đi Floor1, cầu thang hoặc vào204/205.
Phạm vi NavMesh chủ ý giới hạn quanh corridor/201–203/202; ngay cả khi player đã mở204/205, Watcher vẫn không có navigation vào các phòng ngoài vùng này.
Không sửa DoorController motor/obstruction/access conditions; không cho AI item/flag quyền mở cửa.
Player có thể tách khỏi truy đuổi qua cửa/tường/góc và cầu thang. Probe thực đã chạy sprint xuống cầu thang trong lúc bị đuổi, Watcher tìm kiếm rồi tuần tra lại.
Cửa đóng vẫn là solid boundary. Contact-ray tests chặn caught phía sau wall/closed-door proxy; ray core05A qua cửa thật được giữ nguyên.

## 7. UI và phản hồi

UIStateManager thêm GameOver; Gameplay/Inventory/Inspect/Puzzle giữ hành vi cũ.
TryOpenGameOver lấy quyền từ overlay đang mở trong cùng một lời gọi, dùng input gates/FPS cursor owner hiện hữu; không tạo EventSystem hoặc cursor controller thứ hai.
Game Over chặn movement/look/E/F và không được đóng bằng Escape/Tab/CloseOverlay.
WatcherGameOverView tại UIRoot lắng nghe state, hiện panel bán trong suốt cùng hai nút:
- THỬ LẠI TỪ ĐẦU.
- VỀ MENU.
Thông tin trên panel nói rõ Retry bắt đầu bệnh viện từ đầu.
Phản hồi Chase là dải đỏ nhẹ ở mép trên và dòng cảnh báo, không flashing/audio/postprocess. Dùng Canvas/font/palette hiện hữu.
Không tải audio/model hoặc tinh chỉnh primitive ngoài scope. Ảnh GameOver.png đã được xem trực tiếp từ Game View có overlay.

## 8. Retry và checkpoint

Chọn phương án an toàn được prompt cho phép: SceneManager.LoadSceneAsync HospitalLevel theo cấu hình build hiện có.
Không teleport player để giả checkpoint. Không có persistence đĩa hoặc snapshot giữa màn.
Reload tạo world mới: vị trí/rotation spawn, item IDs, pickup visibility, flags, fuse installation, keypad/console state, door latch/motion, document read và Watcher/UI đều trở lại trạng thái đầu.
Guard loading chặn double-click gây reload lặp. Return to Menu dùng MainMenu build index0; HospitalLevel index1.
Đã kiểm tra scene load thật, không chỉ kiểm tra method tồn tại. Checkpoint sau điện gần cầu thang vẫn deferred.

## 9. EditMode tests

**154/154 PASS,0fail/skip**.
138 case trước vẫn chạy;16 case mới WatcherChaseTests gồm Alert→Chase, memory chính xác, không theo vị trí ẩn, unreachable recovery, bounded Search, catch state/proximity/occlusion/floor/null/idempotence và GameOver từ cả4 overlay.
Hai kỳ vọng05A được cập nhật theo scope05B, không xóa case:
- Enum ba trạng thái→sáu trạng thái.
- Alert mất dấu về Patrol→kiểm tra rõ Alert→Chase→Search→Patrol.
Toàn bộ120 test từ04B trở về trước giữ nguyên byte; logic patrol/perception/activation05A còn phù hợp vẫn chạy.
EditModeResults.json có đầy đủ từng result. Một job completed0 bị orphan sau domain reload, đã clear rồi chạy lại; không tính job đó là test đạt.

## 10. Play Mode

**45 kiểm tra behavior PASS** trong PlayModeBehavior.txt:
Trigger202 thực vẫn kích hoạt; Chase speed<player sprint; target nhìn thấy di chuyển được cập nhật; path requests được giới hạn; player đi8 waypoint sprint/cầu thang xuống tầng1 mà không bị bắt; Search kết thúc và Patrol chạy lại; reacquisition reachable dẫn tới Chase; caught/UI/events/stop terminal đúng.
Probe này có setup item/flag thông qua gameplay APIs và setup pose để cô lập từng tình huống; một lần same-floor agent Warp/chỉnh thời gian đợi chỉ thuộc QA reacquisition, không có trong gameplay code.
Không nhận đây là physical keyboard hay một lượt chơi nguyên vẹn.

**23 kiểm tra Retry/Input/Menu PASS** trong PlayModeRetryAndInput.txt:
Keyboard/Mouse ảo W/look/E/F/Tab/Escape không hoạt động sau GameOver; cursor usable.
Bấm Retry thật hai lần chỉ có1 load; instance Watcher mới Dormant; inventory rỗng,5pickups hiện lại,3flags/ExitReady/fuse slots/document reads/6door states reset; controls/spawn/UI/Canvas/EventSystem đúng.
Return to Menu button tải MainMenu thật, không mang Watcher theo.

**101 bước full critical path thời gian thực PASS,118.2782s** trong LiveCriticalPath.txt:
101→102/thẻ→103/fuse01→104/keycard/fuse02/lắp fuse/máy phát→stairs→201/clue→202/reveal→Chase→sprint xuống tầng1→Search/Patrol→lên lại→203/keypad1408→204/console→205/escape_key→stairs→101/exit.
Unity player loop, perception và NavMeshAgent tiếp tục chạy giữa các bước; cửa chạy motor Update thật. Không thêm item/cờ hoặc Warp actor trong lượt full route này.
Player được dẫn bằng CharacterController.Move ở5m/s, camera/raycast interaction và UI button callbacks; không giả nhận thao tác bàn phím vật lý. Probe đợi một khoảng Patrol an toàn trước khi quay lên làm keypad.
Đã xác minh ExitReady, key không mất, đi qua cửa ra porch và không Caught trong full route.

## 11. Scene/Console và sửa probe

Validator cuối0issue/missing script/broken prefab. Không có duplicate Watcher/UI/navigation.
Không quan sát critical compile/runtime gameplay error trong các lượt cuối.
Probe đầu chờ trigger chưa đủ một physics step: đã sửa cách đợi callback.
Fixture đặt player lên tầng2 nhưng chưa mở cửa thang như đường chơi bình thường: đã mở qua condition power/motor hiện hữu trước khi chạy escape.
Ở full route đầu, player đứng trong quỹ đạo cửa exit nên motor dừng đúng thiết kế. Đổi vị trí đứng probe sang(-23.6,.03,-.8), kiểm tra native cửa mở-90° không obstruct rồi chạy lại toàn route; không sửa cửa.
Các log initial/probe và ExitSwingClearance giữ để truy vết. Không coi lượt chưa hoàn tất là PASS.
Không chủ động clear Console để che lỗi. Lần đọc Console cuối trả0 entry error/warning; trạng thái cuối ghi trong FinalState.txt.

## 12. Files

Mới:
- Scripts/UI/WatcherGameOverView.cs.
- Tests/EditMode/WatcherChaseTests.cs.
- Documentation/PROMPT_05B_REPORT.md.
- Documentation/Validation/Prompt05B/ (backup, results, screenshots, probe source text, audits).

Sửa:
- Scripts/AI/WatcherAI.cs.
- Scripts/AI/WatcherPerception.cs.
- Scripts/UI/UIStateManager.cs.
- Tests/EditMode/WatcherFoundationTests.cs (hai kỳ vọng superseded).
- Prefabs/Enemies/TheWatcher.prefab (tham số mở rộng).
- Scenes/HospitalLevel.unity (9 UI objects +bindings).
- Documentation/PROJECT_STATUS.md.
- .meta tương ứng.

Không đổi hình học/marker/door assets, NavMesh data/profile, Player prefab/FPS/Input, GameProgressionManager, inventory, pickup/Inspect implementation, fuse/generator/keypad/console hoặc escape-key logic.

## 13. Manual QA

1. Làm power bình thường rồi vào202: Dormant→Patrol→Alert→Chase. Dùng Shift sprint để chạy, rẽ góc/nấp hoặc xuống thang; Watcher không đi qua cửa khóa hoặc xuống tầng1.
2. Đứng ngoài FOV/sau tường; enemy tới vùng đã thấy, Search khoảng6s rồi Patrol. Tái xuất hiện ở vùng reachable đủ confirmation thì bị đuổi lại.
3. Thử đứng sát bên kia tường/cửa đóng hoặc khác tầng: không được caught. Đứng gần khi bị Chase và không bị chắn: caught một lần.
4. Trong GameOver nhấnWASD/chuột/E/F/Tab/Escape: không điều khiển được. Thử Retry double-click; phải trở lại Reception với world ban đầu, không giả checkpoint.
5. Thử Về Menu và chơi lại theo flow menu hiện hữu.
6. Chơi tới keypad/console/key/exit với AI active; dùng khoảng Patrol an toàn để mở UI. Inventory/Inspect/Puzzle không pause AI; GameOver phải ưu tiên nếu bị bắt khi đang mở overlay.
7. Kiểm tra cảm giác escape, camera/focus, độ phân giải và Console trên bàn phím/chuột thật.

## 14. Giới hạn và readiness

Checkpoint giữa màn deferred; Retry reset toàn màn. Chưa disk save, AI mở cửa, chase xuyên tầng hoặc vào204/205, rig/animation/final monster model, âm thanh/vignette shader/cinematic.
Prototype visual không có solid body collider; contact được kiểm tra bằng proximity+ray trong Chase. Chưa Windows build/performance hoặc physical keyboard/focus QA.
Sẵn sàng final horror/art pass trên gameplay loop đã kiểm chứng, nhưng vẫn cần manual balance/feel, final lighting/audio/animation/art và platform QA. Không nhận đây là bản phát hành hoàn chỉnh.

## Khôi phục source

Dừng Play, đưa hai source mới WatcherGameOverView.cs và WatcherChaseTests.cs (cùng.meta) ra ngoài Assets nếu rollback toàn bộ05B; phục hồi scene/prefab/source/test/status cũ từ Backup, giải tên thư mục dạng dấu_ về đường dẫn gốc, rồi refresh/compile. Không để test/view05B tham chiếu enum mới khi đã phục hồi AI/UI05A. Không xóa asset hoặc thay đổi hình học ngoài scope.
