# THE LAST SHIFT — PROMPT 05A REPORT

Ngày: 16/10/2026 — Asia/Bangkok.
Kết quả: **PASS trong scope 05A**.

## 1. Audit và bảo toàn

Project F:/Study/CongNgheMoi/CuoiKy/TheLastShift; Unity 6000.5.6f1 / URP. Scene HospitalLevel.
Đã đọc PROJECT_STATUS, PROMPT_04B_REPORT, HOSPITAL_MAP_SPEC và kiểm tra player/camera, UIStateManager, GameProgressionManager, DoorController, marker Room202, hành lang, cầu thang, collider và navigation hiện tại.
AI Navigation 2.0.14 đã có. Trước05A: 0 NavMeshSurface, 0 agent, 0 vertex navigation đang đăng ký. Không tải package/model hoặc dựng lại bệnh viện.

Checkpoint: Documentation/Validation/Prompt05A/Backup/ gồm HospitalLevel.unity.txt, NavMeshAreas.asset.txt, PROJECT_STATUS.md.txt, runtime asmdef, toàn bộ source/test cũ và manifest scene. FinalHospitalLevel.unity.txt là snapshot cuối.
Audit cuối: **968/968 object cũ giữ GlobalObjectId/name/pose/activation**, scene988 objects. Không có khác biệt byte ở bất kỳ source/test trước05A. Giữ6 DoorController,1 camera,1 AudioListener,1 EventSystem.
Door motor/conditions, progression, puzzle, inventory, Inspect, flashlight, input, Player prefab và generator không sửa.

## 2. Watcher prefab

Assets/_TheLastShift/Prefabs/Enemies/TheWatcher.prefab.
Một instance active tại GameplayRoot/Enemies/TheWatcher; không spawn thêm khi kích hoạt.
Root có NavMeshAgent, WatcherAI và WatcherPerception. VisualRoot chứa Body, Head, Neck, Arm_L/R, Leg_L/R; DetectionOrigin là child riêng.
Silhouette primitive tối, cao2.2m, thân mảnh/tay dài, đầu nhỏ không vẽ mặt; material Watcher_Charcoal từ shader URP hiện hữu. Đã xem WatcherPrototype.png từ camera trong scene.
Visual không có collider/Rigidbody, độc lập navigation capsule; prototype không chặn hoặc gây damage cho player. NavMeshAgent là nguồn điều khiển di chuyển duy nhất. Không rig/animation, Chase/Search/Caught/GameOver hoặc respawn.

Spawn sampled: **(-7.50,4.01,7.00)** trong Room202, yaw180°. Không đặt tại cửa hoặc chắn reveal route.

## 3. NavMesh và thông số

NavMeshSurface tại GameplayRoot/WatcherNavigation_Floor02, collect Volume, nguồn PhysicsColliders.
Volume world center=(-4.5,5.6,5.5), size=(29,3.5,16): X[-19,10], Y[3.85,7.35], Z[-2.5,13.5].
Agent type mới **The Watcher**, ID -1372625422. Giữ nguyên agent Humanoid cũ.
Radius=.32m; height=2.1m; climb=.25m; slope45°; minRegionArea=.1; voxel=.08m.
Agent speed1.4m/s, angularSpeed240°/s, acceleration5, stoppingDistance=.16, baseOffset0, autoTraverseOffMeshLink=false. Có thể chỉnh trong Inspector/project navigation settings; thay profile cần bake lại.
Baked asset Settings/Navigation/WatcherFloor02.asset được serialize trên NavMeshSurface và tự đăng ký khi scene chạy, không bake runtime.

349 vertices /153 triangles. Y của polygon4.01…4.97: có đảo trên một số đồ đạc nhưng tuyến đã duyệt chỉ dùng mặt sàn4.01 và các đường Complete; không tạo link lên đảo đó.
Boundary audit SamplePosition radius.25m trả false tại Floor1(-5.5,0,0), chiếu nghỉ thang(5,4,-3.4), Room204(15.5,4,4) và Room205(25.5,4,4).
Vùng này chủ ý không nối tầng1, không nối vào cửa khóa204/205, không có teleport/off-mesh links. Không tháo collider cửa để tạo đường.
Các cánh cửa vẫn hoạt động độc lập; tồn tại path không được coi là bằng chứng cửa mở.

## 4. Waypoints

Hierarchy riêng GameplayRoot/Enemies/WatcherPatrolPoints. WatcherAI dùng array serialized, không lấy thứ tự child tùy ý.
Sáu điểm đã SamplePosition và tính path Complete từ spawn:

| Index | World position |
|---|---|
| 01 | (-7.50,4.01,5.50) |
| 02 | (-5.50,4.01,4.40) |
| 03 | (-5.50,4.01,0.00) |
| 04 | (-16.00,4.01,0.00) |
| 05 | (8.00,4.01,0.00) |
| 06 | (-4.00,4.01,-1.20) |

Tuyến đi từ trong202 qua cửa mở ra hành lang, tới gần201/203 rồi quay vòng; không yêu cầu tương tác cửa khóa. Arrival threshold.25m, wait.8s.

## 5. State machine

Enum chỉ gồm Dormant, Patrol, Alert. State currentState được serialize để đọc trong Inspector, có StateChanged.
Dormant: agent stopped, không gửi destination, không gọi perception.
Patrol: tính đường khi bắt đầu leg, đi tới waypoint, dừng chờ rồi đổi index. Không SetDestination mỗi frame; dùng agent.CalculatePath + SetPath khi cần leg.
Alert: sau xác nhận tầm nhìn, agent dừng với quãng phanh ngắn, quay về LastSeenPoint; không đuổi theo. Khi mất LOS liên tục2.5s thì về Patrol và tiếp tục waypoint.
Perception interval=.1s. Không có hearing/flashlight modifier.

Đường invalid, agent chưa nằm trên NavMesh, waypoint null/outside hoặc bị kẹt được dừng an toàn, chuyển index và retry sau1.5s. Không tiến triển trong8s sẽ bỏ leg. Log warning ngắn được hạn chế, không lặp mỗi frame.
Một CapsuleCast ngắn theo steering direction kiểm tra vật rắn động trước khi tiếp tục; agent vẫn là movement authority. Patrol area đã tránh toàn bộ locked-door thresholds.

## 6. Kích hoạt Room202

Một trigger WatcherReveal_Room202 tại **(-5.5,5.1,4.5)**, box size(2.4,2.2,2), isTrigger=true. Nó bao vùng reveal marker MonsterReveal_202(-5.5,4.15,4.5), nằm trong phòng thật, không chặn cửa.
WatcherRevealTrigger tham chiếu trực tiếp Player CharacterController, GameProgressionManager và WatcherAI.
Chỉ collider player được chấp nhận. OnTriggerEnter/Stay ghi nhận player đang trong vùng; POWER_RESTORED phải true mới TryActivate.
FlagChanged xử lý trường hợp player đang ở trong vùng trước khi có điện. Nếu rời phòng khi chưa điện, có điện ở ngoài không tự kích hoạt; phải bước vào lại.
Activation một lần theo trạng thái Watcher, không tạo monster mới hoặc cờ progression mới. Không đổi mission progression, cutscene hay jump scare.

## 7. Perception

Detection range11m, horizontal FOV95°, confirmation.7s, eye local(0,2.02,.13).
Target là phần ngực từ CharacterController.bounds.center +.35×bounds.extents.y, không dùng chân/pivot.
Kiểm tra active/valid player → khoảng cách3D → góc ngang → nearest solid ray tới target. Bỏ trigger và collider thuộc Watcher; buffer ray16 hit, đầy buffer thì fail closed.
Ray segment không có vật cản tới target đã biết là nhìn thấy; không bắt buộc CharacterController phải đăng ký raycast trong EditMode. Bất kỳ tường/cửa/solid prop gần hơn đều chặn.
Mất visibility reset confirmation. Không lấy thông tin qua sàn/trần.
OnDrawGizmosSelected hiển thị range/FOV/ray, route và spawn trong Editor; Scene View có state label. Không thêm runtime debug panel hoặc renderer cone/HUD mới.

## 8. EditMode tests

**138/138 PASS, 0 fail/skip**, full assembly TheLastShift.EditModeTests.
Toàn bộ120 test trước giữ nguyên byte và chạy đạt. Thêm18 case trong WatcherFoundationTests:
Dormant, idempotent activation, power requirement, real-player trigger identity, powered entry, exited-before-power, state transitions/Alert loss, cyclic waypoint list, range/FOV/confirmation, wall/closed-door proxy, floor occlusion, interrupted sight, missing player, invalid navigation retry, saved prefab/scene/data/configuration.
Kiểm tra tới waypoint thực được thực hiện trong Play, không coi unit-test đổi index là bằng chứng agent đã di chuyển.
EditModeResults.json lưu từng result.

## 9. Play Mode

**32/32 kiểm tra Watcher PASS** trong PlayModeWatcher.txt, chạy bằng player loop thật:
- Agent có isOnNavMesh=true từ scene đã lưu; Dormant đứng yên, không gửi destination/perception.
- Player CharacterController đi vào trigger trước điện vẫn Dormant; đi ra, bật điện ở ngoài vẫn Dormant; đi vào lại mới kích hoạt.
- Tầm nhìn tự nhiên xác nhận rồi vào Alert; agent dừng, không chase; chuyển player xuống tầng1 làm mất LOS và về Patrol.
- Tới cả6 waypoint và hoàn thành7 arrivals, bắt đầu vòng tiếp; **8 path requests**, không destination spam.
- Tốc độ agent giữ1.4m/s. Riêng phase chờ vòng patrol dùng timeScale2 để rút ngắn thời gian, sau đó trả lại1.
- Agent giữ cao độ tầng2, ở ngoài cầu thang và vùng cửa204/205, hai cửa đó vẫn Closed, không diagnostic navigation tồn đọng.

Probe có đặt pose player tầng2 và SetFlag power để chuẩn bị từng điều kiện; đây là setup kiểm thử riêng, không nhận là chơi đầy đủ hay bàn phím thật. Entry/exit trigger dùng CharacterController.Move qua các frame và callback trigger thực.
Có thêm3 kiểm tra thực ở RealDoorLineOfSight.txt: Door204 Closed chặn ray; mở qua condition hiện hữu; Open cho thấy player ở sau. Perception fixture tạm được gỡ ngay, không tạo WatcherAI thứ hai.

**Regression04B: 133/133 assertions,58 waypoint CC PASS** trong session Play sạch với Watcher đã tích hợp. Dùng lại nguyên probe04B, chỉ chuyển đường dẫn result sang thư mục05A.
Tuyến thẻ→fuse→điện→stairs→hồ sơ201→keypad1408→204/console→205/key→stairs→exit101 vẫn hoàn tất.
Probe04B dẫn CC và gọi interaction API đồng bộ, không chứng minh tuần tra đồng thời theo thời gian thực; agent patrol/activation đã được kiểm tra độc lập bằng probe ở trên.

## 10. Console và sửa lỗi đã xác minh

Không còn lỗi compile/runtime gameplay tái hiện trong các lượt Play cuối; scene validator0 missing script/broken prefab/issue.
Lần tạo đầu có UnityException do new NavMeshPath tại field initializer. Đã chuyển allocation vào BeginLeg, chạy lại compile/tests/Play không tái hiện.
Ba perception unit case ban đầu thất bại vì CharacterController trong EditMode có bounds nhưng không bị raycast hit. LOS đã sửa thành obstruction test tới target đang active; wall/floor tests và cửa thật đóng/mở đều kiểm chứng lại đạt, không sửa yếu test.
Probe Alert đầu đặt giới hạn dịch chuyển6cm ngay lúc chuyển state và thất bại do quãng phanh của agent. Probe cuối kiểm tra vận tốc đã dừng sau.5s và quãng phanh<.3m; không đổi motor hoặc cơ chế chase (không có chase). Log đầu giữ ở InitialAlertBrakingProbe.txt.
Test runner hai lần mất job sau domain reload, completed0; đã clear orphan job bằng API rồi chạy lại. Không coi các job đó là kết quả test.
Console cuối có **1 warning WebSocket transport MCP “WebSocket is not initialised”**; query tiếp thành công. Đây là warning công cụ, không phải AI/gameplay error. Không chủ động clear Console để che lỗi.

## 11. Files

Mới:
- Scripts/AI/WatcherAI.cs
- Scripts/AI/WatcherPerception.cs
- Scripts/AI/WatcherRevealTrigger.cs
- Tests/EditMode/WatcherFoundationTests.cs
- Prefabs/Enemies/TheWatcher.prefab
- Materials/Watcher_Charcoal.mat
- Settings/Navigation/WatcherFloor02.asset
- Documentation/PROMPT_05A_REPORT.md
- Documentation/Validation/Prompt05A/ (backup, JSON/log, probe source .cs.txt, screenshot, audits).

Sửa:
- Scenes/HospitalLevel.unity: thêm20 objects cho navigation, prefab, route và trigger.
- ProjectSettings/NavMeshAreas.asset: thêm riêng agent type The Watcher, giữ Humanoid.
- Documentation/PROJECT_STATUS.md.
- .meta tương ứng.

Không sửa runtime asmdef hoặc bất kỳ source/test trước05A.

## 12. Bằng chứng và khôi phục

Validation/Prompt05A gồm EditModeResults.json, PlayModeWatcher.txt, PatrolProgress.txt, RealDoorLineOfSight.txt, Prompt04BRegression.txt, NavMeshWaypoints.txt, NavMeshBoundaryAudit.txt, PreservationAudit.txt và WatcherPrototype.png.
WatcherProbe.cs.txt là method body execute_code cho session Play mới, cần đúng HospitalLevel; callback tự khôi phục timeScale/runInBackground/input gate khi xong.
Regression04BProbe.cs.txt giữ probe04B với output mới. Không chạy các probe trên session đã có inventory/cờ; đây là QA, không compile/auto-run vào game.
Khi rollback, dừng Play, phục hồi HospitalLevel.unity và NavMeshAreas.asset từ Backup, refresh/reload. Backup status/source/test cũ cũng có sẵn. Không xóa asset ngoài scope05A hoặc gọi generator rebuild. NavMesh/prefab mới có thể giữ như asset chưa dùng khi scene cũ được phục hồi.

## 13. Giới hạn và manual QA

Chưa physical keyboard/mouse, OS focus test hoặc Windows build. Chưa chase/search/caught/damage/checkpoint, hearing, animation hoặc final model.
Visual prototype không có solid collider; chủ ý chưa làm body-contact gameplay, tránh chặn cửa/reveal. Agent avoidance và sweep dùng cho navigation của Watcher; không nhận là hệ thống va chạm combat.
NavMesh chỉ dành vùng05A, không dùng để hứa monster đi cả bệnh viện hoặc cầu thang. Các đảo trên đồ đạc không nằm trong route đã kiểm tra.

Manual:
1. Play session sạch: Watcher trong202 phải Dormant. Làm fuse/generator bình thường rồi lên tầng2; chỉ bật điện chưa được patrol.
2. Đi vào202 qua cửa thật; xem state sang Patrol/Alert, không spawn thêm hoặc bị kẹt cửa.
3. Đứng trong FOV khoảng<11m đủ.7s: Alert dừng/quay nhìn, không đuổi/đánh. Nấp sau tường hoặc ra khỏi FOV: mất dấu2.5s rồi tuần tra lại.
4. Quan sát route qua202/hành lang201–203, dừng.8s mỗi điểm. Không đi xuống thang hoặc vào204/205 đóng.
5. Chơi lại hồ sơ/keypad/console/key/exit; Inventory/Inspect/flashlight không thay đổi. Kiểm tra Console.
6. Chọn Watcher trong Scene View để xem Gizmos/state; Game View bình thường không có cone/debug panel.

Sẵn sàng **Prompt05B** từ foundation đã kiểm chứng. Thiết kế Chase/Search/Caught và điều hướng cửa/cầu thang phải được triển khai, bake và test riêng; chưa có các tính năng đó trong05A.
