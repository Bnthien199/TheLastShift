# PROMPT 07B.1 — Critical Gameplay Fix & Difficulty Rebalance
Ngày 20/10/2026 (Asia/Bangkok). Unity 6000.5.6f1 / URP.

**P0 PASS; cân bằng bảo thủ đã kiểm chứng; P2 hoàn thành audit.** Chưa có bằng chứng human first-play đạt 12–15 phút. Final art/audio/platform QA tiếp tục pending.

## 1. Audit và checkpoint
Đã đọc PROJECT_STATUS, PROMPT_06C_R_REPORT, PROMPT_07A_REPORT và mã/scene thật. Dịch vụ MCP ban đầu tắt; đã khởi động lại, người dùng nối Editor, xác nhận TheLastShift@87ce168955b6da67 và HospitalLevel. Không tạo Unity instance mới.

Validation/Prompt07B1/Backup giữ 51 file checkpoint: sources/tests cũ, HospitalLevel, TheWatcher prefab và PC pipeline. Scene trước sửa clean/Play stopped. Không rebuild bệnh viện. PreservationAudit ghi file nào mới/sửa/giữ nguyên.

## 2. Nguyên nhân ánh sáng
Chuỗi fuse → GeneratorController → POWER_RESTORED → GameProgressionManager.FlagChanged → LightingStateController **vẫn chạy đúng**. Không sửa progression để che lỗi. PlayMode test kích hoạt generator qua PlayerInteraction raycast sau khi lắp hai fuse thật.

Các thiếu sót về thể hiện đã xác minh:
- Cả **7 circuit corridor có diffuser=null**. Light đổi intensity nhưng mặt bóng đèn không nhận property block emission.
- Vật liệu LightDiffuser gốc chưa có keyword `_EMISSION`; cờ `EmissiveIsBlack` cũng khiến Unity loại keyword khi import. Chỉ đặt màu property block hoặc bật keyword tạm thời không đủ. Hai lượt regression đầu bắt được lỗi lưu cờ này; bản cuối đặt màu nền emission hợp lệ + RealtimeEmissive, kiểm tra lại sau import và qua tests.
- Flat ambient (.18,.215,.24), directional .035 và emergency corridor .16–.26 tạo nền sáng tương đối đều. Tỷ lệ cường độ nguồn cũ không tương đương độ tương phản cảm nhận.

Spot hướng xuống và local corridor AO06CR được kiểm tra/giữ nguyên. AO material không thay thế occlusion vật lý. PC pipeline giới hạn 4 additional lights/object được ghi nhận, nhưng chưa có bằng chứng đây là nguyên nhân chính nên không đổi pipeline. Flicker chỉ nhân .78–1; probe xác minh bắt baseline powered mới. Ba horror cues/restore vẫn qua regression và full route.

## 3. Sửa ánh sáng chính xác
Nối mỗi corridor tới diffuser hiện hữu gần đúng vị trí của nó; dùng **vật liệu clone mới PoweredFixture**, không ghi đè art đã duyệt. Bật emission và cờ hợp lệ trên asset, property block hiện hữu vẫn sở hữu màu theo power. Không thêm Light, Renderer, collider hay geometry.

|Circuit|Emergency cũ → mới|Powered cũ → mới|
|---|---:|---:|
|Corridor1_0|.23 → .018|.78 → 1.8|
|Corridor1_1|.26 → .023|.92 → 2.1|
|Corridor1_2|.23 → .018|.78 → 1.65|
|Corridor2_0|.20 → .017|.78 → 1.8|
|Corridor2_1|.16 → .012|.65 → 1.5|
|Corridor2_2|.21 → .020|.84 → 1.95|
|Corridor2_3|.17 → .014|.67 → 1.55|

Corridor emissionColor thành (2.2,2.65,2.8), controller nhân .12 emergency/.8 powered. Vùng sáng trên sàn và mặt đèn bật rõ sau generator; bốn circuit instability vẫn dao động nhẹ. Ambient thành (.035,.045,.06), reflection1→.25, directional .035→.008. Không giảm đồng loạt mọi đèn.

Giảm riêng emergency Reception .95→.45,102 .48→.23,103 .8→.28,104 .72→.32 để cần soi quầy/kệ/hộp mở. Powered room/task lights, cầu thang2/2, range/cone, 18circuits/21Lights giữ nguyên. Đèn pin intensity3→7.5; range18m/cone55°/ownership/toggle giữ nguyên.

## 4. Bằng chứng Game View / đèn pin
Ảnh thật trong Validation/Prompt07B1:
-01_Corridor_BeforePower /02_Corridor_AfterPower: cùng PlayerCamera, pose và hướng nhìn, flashlight tắt. Máy phát được kích hoạt qua raycast thật giữa hai ảnh.
-03_Flashlight_Off /04_Flashlight_On: cùng góc trước điện. 01 là bản sao nguyên ảnh03, không tuyên bố là capture độc lập.
-05_Watcher_Native_Chase: Chase tự nhiên trong full route, nhìn được Watcher với flashlight.
-06_Exit_Locked_NoKey /07_Endgame_Success: cửa từ chối thiếu chìa và ending thật sau full route.

ROI top-origin x25–75%, y38–84%, stride2, loại biển lớn/HUD: mean sRGB có trọng số **3.083914→5.001441 sau điện (+62.2%)**; flashlight **3.083914→9.954882 (3.23 lần)**. Gamma2.2 linear proxy tương ứng khoảng3.82 và6.75 lần. LuminanceComparison.txt giữ số đo; đây là proxy ảnh, không phải đo màn hình/cảm nhận hoặc FPS. Tối trước điện vẫn có đường viền/biển điều hướng, stair fill giữ nguyên; khả năng tìm đồ với người mới cần manual QA.

Probe power/visual: **25 checks PASS**, bao gồm7intensity theo configured ×.78..1 và7emission blocks powered. Test-only setup dùng pose QA, pickup API và FuseBox API; tách biệt hoàn toàn với native full route.

## 5. Nguyên nhân mất Endgame
GameProgressionManager đã có ExitReadyChanged: chỉ phát lần đầu khi MainExitDoor_101 thực sự đạt Open và inventory có escape_key. Trước07B.1 **không có listener trình bày thành công, không có completion UI/state**. WatcherGameOverView chỉ xử lý bị bắt. Vì vậy cửa mở đúng nhưng không có phản hồi kết thúc.

## 6. Luồng hoàn thành
LevelCompletionView đăng ký ExitReadyChanged và kiểm tra trạng thái khi Start. Khi hợp lệ, UIStateManager chuyển sang **Completion**, khác GameOver, đóng overlay cũ, ngắt movement/look/interaction/flashlight input và HUD. Màn tạm có THE LAST SHIFT, thông báo thoát viện và nút VỀ MENU CHÍNH; Time.timeScale=0 sau khi cửa đã hoàn tất motor.

Guard completion/menu chống lặp; GameOver và Completion không ghi đè lẫn nhau. Menu button tải MainMenu một lần, trả time scale về1. Reload scene tạo state/view mới, inventory/flags/fuses/doors/cues reset. Không tạo win flag, không gọi thẳng endgame method để nhận PASS. Không có cinematic ECHO-017.

UI được tạo một lần ở runtime trên Canvas hiện hữu, font được serialize; không thêm Canvas/EventSystem trong HospitalLevel hoặc thêm GameObjects vào scene đã lưu. Không regen UI mỗi frame.

## 7. Cân bằng trước/sau
|Thông số|Trước|Sau|
|---|---:|---:|
|Search duration — scene override|6s|8s|
|Patrol /Chase /Search speed|1.4/3.8/1.6|giữ nguyên|
|Player walk /sprint|3/5|giữ nguyên|
|Range /FOV /confirmation|11m/95°/.7s|giữ nguyên|
|Alert reaction /Caught radius|.8s/1.3m|giữ nguyên|

Không tăng tốc hoặc tầm nhìn. Native Search đầu chạy từ Time166.0502 đến174.054, khoảng8.004s; cầu thang vẫn là đường thoát hợp lệ. Khó hơn chủ yếu ở tìm kiếm trước điện và khoảng thời gian chờ an toàn khi mất dấu. Giữ chỗ giấu/props06CR, ID/roots/hit volumes, manh mối DDMM và code1408; không thêm exact-position marker hoặc puzzle thứ ba. Chưa thay manh mối/cấu trúc nội dung vì chưa có bằng chứng người mới cần đoạn tìm kiếm dài hơn ở đâu.

Giới hạn thiết kế còn nguyên: Watcher chỉ có NavMesh tầng2, không đuổi xuống tầng1; người biết tuyến có thể dùng cầu thang làm chỗ an toàn. 8s là chỉnh bảo thủ đã qua kiểm thử, chưa chứng minh mục tiêu12–15phút. Không nhận automation121s là thời gian first-play người thật.

## 8. Audit animation — KHÔNG SỬA
Đã đọc WatcherVisualAnimator hiện tại và quan sát Chase thực tế. Source/mesh/rig/animation giữ nguyên byte.
- Cadence lấy actualSpeed/(1.45+.18×speed) nhưng trajectory chân sinh riêng bằng sin/biên độ22°–35°. Không giải phương trình stance foot world velocity=0, nên speed-driven cadence vẫn trượt chân.
- Hai chân là nhóm vertex xoay nguyên khối ở hông; không gối/cổ chân/toe roll hoặc foot planting.
- KeepAboveFloor nâng cả nhóm theo tám góc bounds, không raycast bàn chân/sàn hay IK: chống xuyên sàn nhưng có thể nâng chân quá cao, nhìn lơ lửng.
- Body lean/bob áp dụng torso độc lập hai chân; pivot/biên độ nhóm khác nhau dễ tạo cảm giác rời khớp/cuff. Không có skin weights liên tục ở đa số đường nối.
- Blends exponential có giảm snap, nhưng chu kỳ chân không chuyển theo chân trụ/contact; vào/ra Search hoặc dừng rồi đi vẫn có thể skate.30Hz presentation làm khựng rõ hơn khi đổi hướng nhanh.

07B.2 nên dùng rig có knees/ankles và skin weights, clips có stride được đo, velocity-based blend + stance locking/IK, ground samples, pelvis/lean phối hợp và transition có contact phase. Có thể tiếp tục procedural nếu bổ sung contact solver thực; không chỉ tăng biên độ hoặc cadence. Chưa thực hiện các nâng cấp đó trong07B.1.

## 9. Kiểm thử đã chạy
-**221/221 EditMode PASS**,0fail/skip,34.279427s:212baseline+9test mới. Tất cả test cũ còn tồn tại. Chỉ cập nhật test snapshot lịch sử HospitalPresentationTests để UIStateManager so với approved07B1 snapshot thay cho byte trước06B; các file khác vẫn theo baseline cũ, và có regression mới cho terminal input/idempotence/balance/emission/preservation.
-**3/3 PlayMode PASS**,0fail/skip,5.9108611s: generator thật/7lights+7emission; exit thiếu chìa qua scene raycast; pickup escape_key thật bằng API trong fixture cô lập rồi raycast cửa, chờ motor và quan sát completion. Không tính fixture có setup này là full route.
-**112/112 full-route steps PASS**,121.1315s; xem mục10.
-Behavior PASS:43assertion messages phân biệt,8CC stair-escape waypoints,10state transitions,19.60092s.417dòng PASS thô có assertion lặp theo frame trong Search; không coi417là test độc lập. Includes natural reveal/Alert/Chase/physical escape/Search/Patrol/reacquisition/Caught/GameOver; fixture dùng pose và agent.Warp cho encounter cô lập, không sửa FSM để pass.
-**32Retry/input/Menu checks PASS**: Caught thật → virtual input gates → nút Retry thật/reload → world reset → MainMenu. Có thêm kiểm tra completion state reset.
-**17completion input/Menu/reset checks PASS** sau native full route: virtual W/mouse/E/F/Tab/Escape bị chặn; duplicate success/GameOver không chiếm state; nút Menu thật double click chỉ1load; scene mới sạch.

Các lượt EditMode ban đầu thất bại đúng1test emission và đã sửa cờ asset; không xóa/giảm assertion. Probe ảnh đầu lỗi chọn Collider ở root cửa thay vì con; đã sửa harness và chạy lại PASS. Không tính các lượt đó là PASS cuối.

## 10. Full critical route
Phiên mới inventory rỗng, powerfalse, WatcherDormant. CharacterController.Move qua đường/cầu thang với tốc độ sprint hiện hữu; không teleport player, không agent.Warp, không TryAdd item, không SetFlag hoặc completion-method injection. Aim camera và gọi PlayerInteraction.TryInteract để mô phỏng E; bấm actual UI button listeners cho fuse panel/keypad; chờ motor/AI frame thật.

Đủ flashlight101 → card102 → fuse103 → cửa104/fuse02 → fuse panel/generator → power gates/stairs → record201 → reveal202/natural Chase → chạy thoát xuống tầng1/Search/Patrol → trở lại203/1408 →204console →205/escape_key →101/main exit → Completion screen. Ba horror cues đều phát đúng1lần; AI không bị vô hiệu để hoàn thành. Ảnh07 chụp sau chính lượt này. LiveCriticalPath/Progress và probe source lưu cùng evidence.

Đây là automated route có biết sẵn tuyến, không phải human usability test hoặc vật lý bàn phím/chuột thật.

## 11. Console /scene /preservation
Validator cuối **0issue/0missing script/0broken prefab**; Console cuối truy vấn0error/0warning. Một lần validator bị ngắt MCP plugin session sau test reload, retry thành công; không nhận đó là lỗi gameplay. HospitalLevel saved/clean, Play stopped. Không chủ động Clear Console; Unity ClearOnPlay có thể xóa log theo cấu hình Editor.
Giữ geometry hai tầng/10phòng, pickups và cửa/access,18circuits/21lights,705renderers,998authoredGameObjects,16AudioSources,1Listener/Camera/Watcher/EventSystem,2Canvas. UI runtime thêm các phần tử con trên Canvas cũ.

AI/perception/animation sources giữ nguyên, chỉ searchDuration override trên scene. Watcher prefab/mesh gốc, NavMesh và PC pipeline không đổi. All previous collider/interaction transforms và6NavMesh paths qua regression. Không overwrite validated art, không chạy hospital builder.

## 12. Files và rollback
Sửa:Scenes/HospitalLevel.unity;Scripts/UI/UIStateManager.cs;Tests/EditMode/HospitalPresentationTests.cs;Documentation/PROJECT_STATUS.md.

Mới:Scripts/UI/LevelCompletionView.cs;Materials/Prompt07B1/PoweredFixture.mat;Tests/EditMode/GameplayRepair07B1Tests.cs;Tests/PlayMode/CriticalGameplay07B1PlayTests.cs và asmdef; report này, metadata và Validation/Prompt07B1/*.

Không sửa LightingStateController, progression, doors, generator, puzzles, inventory/Inspect, AI/animation/audio runtime sources. PreservationAudit.txt ghi theo từng file.

Rollback difficulty chỉ cần trả searchDuration6 và emergency/flashlight values từ bảng/scene checkpoint. Rollback toàn07B1: đưa các sources/tests mới ra ngoài Assets trước; khôi phục UIStateManager, HospitalPresentationTests và scene từ Backup (tên file path thay slash bằng underscore, đuôi.txt). Không xóa test baseline; material mới không dùng có thể giữ để review. Backup không phải bản sao Library/full project.

## 13. Giới hạn và manual QA
- Chưa có human first-play12–15phút; cần đo ít nhất vài người mới, ghi thời gian từng đoạn tìm đồ, số lần bị bắt, chỗ bị kẹt, độ tối trên màn hình đích.
- MainMenu baseline vẫn là placeholder chưa có nút Start. Nút ending/Retry đã tải đúng scene. Reset new game được kiểm tra bằng QA scene load từ Menu, không tuyên bố tương tác Start vốn chưa có.
- Không kiểm tra Windows build/FPS/GPU hoặc input thiết bị vật lý. Shadows/contact-light leakage cũ chưa nâng cấp; PC light limit4 giữ nguyên. Không thêm shadows hàng loạt khi chưa có budget/máy đích.
-0AudioClip theo baseline07A; hooks/audio mix/final art pending. Animation chưa nâng cấp.

Checklist người chơi: Play HospitalLevel sạch; tìm flashlight rồi so Foff/on; tìm card/fuses trong khay/kệ/hộp mở; nhấn generator khi thiếu fuse và khi đủ; nhìn corridor bật điện; thử main exit khi thiếukey; chạy né Watcher/đóng cửa/cắt LOS/thang thoát; hoàn tất1408/205/key/exit; thử W/E/F/Tab/Escape trên ending rồi Menu; bị bắt/Retry và xác minh mọi đồ/điện/cửa reset.

## 14. Sẵn sàng07B.2
Có checkpoint, P0 đã sửa và chứng minh qua generator/exit thực, full-route mới, terminal UI riêng và regression. Có thể tiếp tục07B.2 tập trung rig/ground-contact/locomotion. Human duration/difficulty acceptance, MainMenu hoàn chỉnh, final art/audio và platform performance vẫn pending; chưa release-ready.

