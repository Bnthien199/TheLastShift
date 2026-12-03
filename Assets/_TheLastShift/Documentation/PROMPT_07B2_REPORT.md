# PROMPT 07B.2 — Watcher Locomotion 2.0 & UI/UX
Thực hiện20–21/10/2026, Asia/Bangkok. Unity6000.5.6f1 / URP17.5.0.

## 1. Kết quả
**ANIMATION IMPLEMENTATION PASS / CHARACTER VISUAL QUALITY PARTIAL / UI FUNCTIONAL PASS / UI VISUAL POLISH PASS trong phạm vi ba độ phân giải đã kiểm tra / AUDIO CONTENT PENDING.**

Phần chức năng và bảo toàn đã được kiểm chứng. Chuyển động có tiếp xúc chân thật thay cho xoay cả chân; chưa nhận là animation photorealistic hoặc rig hoàn chỉnh. Cần người dùng duyệt chuyển động mới trước khi chốt visual acceptance. Không hoàn tác sáu mục07B.1 người dùng đã chấp nhận.

## 2. Audit và checkpoint
Đã đọc PROJECT_STATUS,07B1,07A,06B; kiểm tra WatcherVisualAnimator/AudioController/AI/Perception, WatcherSculpt06B, mesh/prefab/VisualRoot, UIStateManager, các panel, LevelCompletionView, MainMenu, InputActions, font và bindings thật. Không chạy HospitalGreyboxBuilder hoặc các hàm rebuild art.

Checkpoint **55file** trong Validation/Prompt07B2/Backup gồm toàn bộ runtime sources/tests hiện hữu, hai scene, prefab và mesh. Nguồn mesh12.097vertices giữ nguyên. Không tải model/font/audio hoặc thêm package. MainMenu trước đây chỉ là placeholder.

## 3. Phương pháp animation
Đã đối chiếu layout từ tác giả mesh: mỗi chân có553vertex của loft cẳng chân/đầu gối và379vertex của giày; các vòng đỉnh đủ để blend quanh gối/cổ chân. Mesh không có skeleton hoặc skin weights chuẩn.

So sánh: A—deform cache với joint/contact solver; B—tách hierarchy hoặc skinned presentation mới. Chọn **A** để giữ silhouette, source mesh/material, renderer budget và nguồn di chuyển. Upper thigh chủ yếu nằm trong áo, nên dùng hip ảo y1.0m, knee .55m, ankle .12m; chiều dài hai đoạn .45/.43m. Đây là constrained procedural solution, không giả nhận đã có rig.

WatcherContactAnimator mới tiếp quản presentation lúc runtime. WatcherVisualAnimator07A **giữ nguyên byte** để bảo toàn221test và làm fallback/owner của runtime mesh; driver mới tắt việc cập nhật của component cũ và tái sử dụng đúng mesh clone đó. Không có hai animator cùng ghi mesh mỗi frame; không tạo thêm runtime mesh/renderer/collider/Unity Animator.

## 4. Ground contact
Cycle tăng theo **quãng đường XZ thật của root / stride**, chỉ khi locomotion có vận tốc. Stride chuyển từ1.05m ởPatrol sang1.45m ởChase dựa trên proportions/reach; không đổi tốc độ agent để khớp hình ảnh.

Mỗi chân có stance anchor trong world space. Swing dùng nội suy mềm, lift .07–.11m, trái/phải lệch nửa chu kỳ. Điểm đáp dự đoán theo steering corner, cập nhật mục tiêu có cache khoảng.06s trong swing, sample NavMesh gần để tránh bậc thang ngoài vùng Watcher; không sửa NavMesh/path của AI. Floor ray dùng khi lập bước/reset, không raycast liên tục mỗi vertex/frame.

Two-bone solve đặt gối hướng trước, blend vùng gối theo độ cao vertex, xoay giày riêng. Heel strike khoảng−4°/toe-off tối đa7°; correction dùng **minimum thật của các vertex giày**, thay vì nâng nguyên bounds cả chân. Hip ảo có recovery giới hạn.10m dưới áo, không scale kéo dài xương. Native max recovery khoảng.073m, reach residual0.

Khi chân trụ gần vượt reach tại cua, bắt đầu bước thu sớm có swing liên tục. Dừng ngắn có bước thu/settle khoảng.24s; giữ phase khi đi lại, không phát footfall lúc đứng yên. Root/DetectionOrigin tuyệt đối không được driver ghi transform.

## 5. Patrol /Chase /Search và body mechanics
Patrol: bước chậm hơn, arm amplitude12°, weight shift khoảng12mm, lean2°. Chase: stride dài hơn, arm22°, lean7°; vẫn NavMeshAgent3.8m/s. Search: scanning head riêng, chân có contact khi dừng. Alert có recoil nhẹ/head orientation. Dormant có chuyển động thở/sway khoảng1.8mm, không walk. Caught chỉ reach ngắn/lean cục bộ bằng unscaled delta; authoritative Caught/UI không đổi.

Pelvis, torso, vai/tay/cổ/đầu dùng hệ pose liên quan nhau; heading render được làm mềm. Render deformation cập nhật mỗi render frame thay cho cap30Hz, contact vẫn gắn displacement thật. Không root motion, không animating camera/detection/hit collider.

## 6. Foot sliding trước/sau
**Fixture so sánh thuật toán**, actor preview được dịch chuyển có kiểm soát4s tại1.4/3.8m/s, cả hai phương pháp gọi ở60Hz:

|Đo|Legacy07A|Contact07B.2|
|---|---:|---:|
|Maximum drift trong một pha trụ,Patrol|khoảng.249m|khoảng.00122m|
|Maximum drift trong một pha trụ,Chase|khoảng.341m|khoảng.00122m|
|Shoe-floor error trong pha tương ứng,Patrol|khoảng.048m|gần0 trong sai số float|
|Shoe-floor error,Chase|khoảng.084m|gần0 trong sai số float|

Legacy không có contact phase, nên pha trụ cũ được **ước lượng bằng nửa chu kỳ chân chuyển lùi**. Không nhận đây là phép đo perceptual hoặc so renderer30Hz trực tiếp. Actor fixture ởtọa độ3000 nên độ phân giải float cũng ảnh hưởng số mm. Nguồn/method đầy đủ trong ContactBeforeAfterAndPerformance.txt.

**Native AI thật**:2372moving samples, velocity agent .20–3.80m/s; maximum horizontal frame-to-frame drift của sole marker khi stance khoảng**.000352m**, cumulative trong một stance khoảng**.001352m**; loại ranh giới QA Warp >.5m. Minimum shoe-floor residual0 trên floor phẳng, reach residual0. Foot-ground test mới còn kiểm tra vertex mesh render thực, không chỉ giá trị logic trả về.

Root velocity dựng từ CSV position/time: mean Patrol≈1.12,Chase≈3.30,Search≈1.34m/s trong các mẫu đang chuyển động. Có acceleration/deceleration/transitions; max Chase≈3.81 do finite-difference/độ chính xác timestamp. Không coi max ngắn trong Search transition là thay nominal search speed1.6. RootVelocity.json và ContactNativeSamples.csv giữ dữ liệu gốc.

## 7. Hiệu năng và allocations
Native final: CPU phương thức pose trung bình **2.271ms**, max **3.484ms**,2372samples. Isolated warmed90poses khoảng**2.355ms/pose**. Runtime mesh vẫn**1.720.464bytes**, một mesh clone do legacy owner quản lý; driver bổ sung arrays cache, không phải tổng memory của game.

Bộ đếm GC.GetAllocatedBytesForCurrentThread trả0 ngay cả allocation đối chứng64KiB. Vì vậy **không dùng số0 để tuyên bố0GC**; các số0cũ dùng cùng API cũng không đủ làm bằng chứng. Code cache arrays/matrices/targets, không Find/reflection/new object mỗi render tick; quantitative allocation profiling đáng tin và Windows/GPU/FPS còn pending.

Mỗi render frame có chi phí cao hơn cap30Hz cũ, đổi lại chân/mesh không giữ pose cũ trong lúc root đã chạy tiếp. Không đưa ra cam kết FPS laptop hoặc whole-game0allocation. UI gradient/border chỉ rebuild khi graphic dirty, cachedquad, không thêm fullscreen effect.

## 8. MainMenu chức năng
MainMenuView trên MenuRoot hiện hữu tạo một Canvas/EventSystem của riêng scene Menu tại Awake, dùng font LegacyRuntime đã có. THE LAST SHIFT, CA TRỰC CUỐI CÙNG và tagline theo yêu cầu; không Save/Continue/Settings giả.

BẮT ĐẦU dùng scene build index đã cấu hình, loading guard chống double click, timeScale1. HƯỚNG DẪN có overlay riêng, ẩn nội dung menu nền và khóa các nút nền, đóng bằng nút hoặc Esc; bindings đã đối chiếu InputActions thật. THOÁT GAME: Application.Quit trong player; Editor hiển thị feedback và giữ phiên mở. Nhánh Windows chưa được chạy trong một build mới; nhánh Editor đã test.

Actual Start → HospitalLevel, Completion → Menu → actual Start, double clicks và fresh reset đều đã chạy. Không còn cần QA gọi trực tiếp LoadScene để thay nút Start như07B.1.

## 9. HUD
Prompt rộng/readable hơn, nền tối phân biệt chữ môi trường; crosshair3px, pickup/cue notification đủ chỗ; warning Chase restrained red. Thêm F/ĐÈN PIN:BẬT–TẮT chỉ khi sở hữu. Ownership cập nhật theo event, mỗi frame chỉ so sánh bit on/off, không gán text/layout lại nếu không đổi. Không hiển thị sẵn cả route hoặc vị trí đồ ẩn.

## 10. Inventory
Tái sử dụng InventoryPanel/SlotView và6slots. Header tiếng Việt, phân cấp rõ; grid bên trái, selection/cyan border, tên/context đang có bên phải; closehintTab. Panel alpha.76, không opaque. Không đổi ID, storage, equipment/flashlight ownership hoặc các listener chọn item.

## 11. Inspect
Tăng không gian panel, giữ medical-document identity, body26px tại reference1920, ScrollRect/ContentSizeFitter/Overflow hoạt động như cũ. Đã mở cả101/105/201/205. Không rewrite narrative, không thêm rotation/zoom chưa tồn tại. Ảnh017 vẫn placeholder được ghi rõ, không tạo chân dung tùy ý.

## 12. Fuse UI
Hai slot/button lớn, missing/installed/disabled thể hiện rõ trên panel kỹ thuật; hint/feedback và close có phân cấp. Thử thiếu và đủ hai fuse qua UI. Không đổi FuseBoxController, quyền sở hữu hoặc generator conditions. Chỉ style/layout, không puzzle mới.

## 13. Keypad
Giữ layout số rõ ràng, display4digit44px, Clear/Delete/Confirm phân biệt. Đã nhập0000 để thấy lỗi và1408 để thấy success qua button/raycast thật. Không thêm keyboard-digit parser riêng; giữ hành vi click/navigation/Submit hiện hữu, không xử lý phím hai lần.

## 14. GameOver
Panel tối bán trong suốt, tiêu đề đỏ “BẠN ĐÃ BỊ GIỮ LẠI”, hai nút Retry/Menu lớn. Giữ WatcherGameOverView, Caught, input gates và reset. Ảnh được lấy sau Caught thực; không cinematic chết hoặc audio giả.

## 15. Completion
Giữ nguyên LevelCompletionView/ExitReadyChanged và UIStateManager.Completion đã chấp nhận07B.1. Skin chỉ style root tạo động: THE LAST SHIFT, “CA TRỰC ĐÃ KẾT THÚC”, biên bản rời viện/người chơi đã thoát, Menu rõ ràng. Time restore, input blocking, idempotence và Completion/GameOver exclusivity giữ nguyên. Không ECHO-017 twist/cinematic.

## 16. Ba độ phân giải
**1920×1080,1600×900,1366×768**: GameView fixed resolution thực, kiểm tra Screen.width/height trước capture, có thời gian chờ end-frame. CanvasScaler1920×1080,ScaleWithScreenSize/match.5. Test tự động có static size checks; native ValidateLayout kiểm tra góc text trong màn, preferredHeight và target tối thiểu32px.

39layout checks trong224-step UI probe, thêm3GameOver và3Completion từ flow thật, tất cả0issue. Không tính DocumentContent overflow cố ý có ScrollRect là lỗi. Agent đã xem ảnh thật MainMenu/Inventory/Inspect/Fuse/Keypad/GameOver/Completion, gồm1366×768; chữ chính và dấu tiếng Việt đọc được. Ảnh/manifest giữ resolution nguồn, không dùng ảnh tham chiếu/AI.

## 17. Game-flow regression
**112/112 live critical-route steps PASS trong121.2173s**, khởi động bằng BẮT ĐẦU thật. Inventory rỗng, powerfalse, WatcherDormant. CC.Move ở tốc độ sprint hiện hữu, native motor/AI/raycast/button listeners; không player teleport, agent Warp, item/flag/completion injection trong route.

Flashlight101 → card102 → fuse103 →104/fuse02 → fusepanel/generator/power → stairs → record201 → reveal202/Chase → CC escape qua stairs/Search/Patrol →203/1408 →204console →205/key →101/exit → Completion. Ba horror cues đúng1lần, AI còn hoạt động, không bị bắt.

**43distinct behavior assertions PASS**,8CC stair waypoints,10state transitions,19.77262s. **33Retry/input/Menu checks PASS**, gồm new contact reset. **18Completion/input/Menu/actual Start reset checks PASS** sau chính full route. **224UI flow steps PASS**,129distinct assertion messages; các số step/assertion không phải số NUnit tests.

UI/behavior fixtures có pose QA, pickup/FuseBox API hoặc agent.Warp cho encounter cô lập; được ghi trong probe/log. Isolated UI completion dùng escape_key collected bằng API và raycast cửa thật; **ảnh13 cuối đã chụp lại từ native full route**. Không nhập kết quả fixture thành full-route evidence.121s là automation biết sẵn tuyến, không human first-play duration.

## 18. Automated tests cuối
**246/246 EditMode PASS**, 0 fail/skip, 46.1204s; 221 baseline và25 mới. Chạy lại sau sửa Help.
**6/6 PlayMode PASS**, 0 fail/skip, 10.7840744s; 3 baseline và3 MainMenu mới. Chạy lại sau sửa Help.

Toàn221baseline giữ nguyên và chạy;16test source files baseline (gồm PlayMode07B.1) byte-identical, không sửa assertion/snapshot để hợp thức hóa thay đổi. Test mới bao gồm logical/rendered contact, stance drift cảPatrol/Chase15/30/60Hz, swing clearance/liftoff, bone reach, idle/stop/transitions, root/detection authority, null safety, Vietnamese font, layouts, bindings và MainMenu flow.

Các lượt triển khai đầu243/239test và6PlayMode đã PASS; lượt cuối được liệt kê riêng, không cộng dồn thành số test. Native các lượt đầu bắt được target ở bậc thấp/cua202 và nhảy đầu swing; đã sửa planner/contact và chạy lại qua ngưỡng. Một lệnh observer mất response do MCP reload không được tính PASS.

## 19. Console và validator
HospitalLevel/MainMenu validators:0issues/0missing scripts/0broken prefabs. Console cuối:0error và1warning CS0618 từ Editor/HospitalPolish06CR.cs:86 cũ. Cleanup QA ban đầu báo Invalid index do RemoveCustomSize dùng chỉ số tương đối; đã sửa chỉ số tuyệt đối, kiểm tra lại0size QA và khôi phục selection4. Không sửa runtime để xử lý warning cũ.
Không chủ động Clear Console; Unity ClearOnPlay có thể xóa log theo cấu hình. Cảnh lưu sạch, Play stopped khi bàn giao. QA GameView size được trả về lựa chọn ban đầu và các size QA tạm được dọn.

## 20. Bảo toàn scene/prefab
FinalPreservationAudit: **RenderSettings block, LightingStateController circuits, CorridorLightInstability và FlashlightController serialized blocks byte-equivalent trước/sau**. Flashlight7.5 và Search8s giữ nguyên; AI speeds1.4/3.8/1.6. All gameplay/detection/progression/door/lighting/horror/inventory/inspect/UI-state sources giữ nguyên byte. Chỉ WatcherAudioController cũ thêm adapter contact.

HospitalLevel vẫn **998authored objects,705renderers,21lights,18circuits,16AudioSources,2Canvas,1EventSystem/Camera/Listener/Watcher,6doors,3cues**. New UI runtime children không thêm Canvas thứ ba trong hospital. MainMenu có Canvas/EventSystem riêng khi chạy, không carry từ hospital. Original collider poses/bounds và6NavMesh paths qua baseline regression.

Watcher source mesh byte-identical; NavMesh asset byte-identical06B. Prefab chỉ thêm contact/ref audio; scene giữ spawn/patrol/detection, physics và art. Không rebuild/overwrite validated art hoặc thay calibration ánh sáng đã được người dùng chấp nhận.

## 21. Ảnh/video và dữ liệu
Validation/Prompt07B2 có8ảnh Idle/PatrolContact/Swing/ChaseContact/Swing/Search/Turning/Caught; cặp pose có chuyển động thật. Các tên bốn Watcher ở mục26 yêu cầu được lưu alias copy từ native captures, không giả nhận capture độc lập.

Ba thư mục1920x1080/1600x900/1366x768 có UI thật, gồm Help,4Inspect, fuse thiếu/đủ, keypad sai/đúng, HUD/Inventory/GameOver/Completion. Root có đủ05_MainMenu…13_Completion; ScreenshotManifest và SourceAliases ghi dimensions/nguồn. ContactNativeSamples.csv,AnimationNativeEvidence,RootVelocity,NativeStance,performance/flow logs và mã probe lưu để review/replay.

Không có Recorder package hoặc ffmpeg trong PATH; không cài mới, không xuất video. Cặp khung và CSV không thay thế đánh giá chuyển động liên tục của người chơi; không gọi realistic chỉ vì drift nhỏ.

## 22. Files
Runtime mới:Scripts/AI/WatcherContactAnimator.cs;Scripts/UI/MainMenuView.cs;HospitalUIStyle.cs;EchoPanelGradient.cs.

Runtime sửa:Scripts/AI/WatcherAudioController.cs (chọn logical footfall/state từ contact driver, vẫn fallback legacy).

Authoring:Scenes/HospitalLevel.unity;Scenes/MainMenu.unity;Prefabs/Enemies/TheWatcher.prefab. Editor-only helper:Editor/Prompt07B2QA.cs. Test mới:Tests/EditMode/ContactAndUI07B2Tests.cs;Tests/PlayMode/MenuFlow07B2PlayTests.cs. Report/status/validation và metadata tương ứng.

Không sửa WatcherVisualAnimator07A, AI/perception, LevelCompletionView hoặc UIStateManager. Full danh sách/hash-equivalence nằm trong FinalPreservationAudit.

Rollback: khôi phục HospitalLevel/MainMenu/prefab/WatcherAudioController từ Backup (tên path đổi slash thành underscore,đuôi.txt); di chuyển hai test07B2 mới ra ngoài Assets nếu muốn baseline221. Không xóa test cũ. Sources07B2 mới có thể giữ không gắn hoặc đưa ra ngoài Assets để review. Backup không phải bản sao Library/fullproject.

## 23. Giới hạn
- Không skeletal rig/skin weights hoàn chỉnh; thigh bị áo che, có thể còn seam/cuff/hem clipping hoặc bước thu gấp khi cua sát. Hip recovery nhỏ là approximation dưới áo. Visual character acceptance vẫn PARTIAL.
- Current mesh topology hardcoded12.097vertex layout; thay topology cần cập nhật mapping, không tự tương thích mọi model.
- Contact tốt trên hospital floor phẳng/NavMesh hiện tại; không công nhận general terrain/stair locomotion hoặc navigation mới. Watcher vẫn chỉ tầng2 theo gameplay đã duyệt.
- Chưa Windows build/GPU/FPS/per-frame GC profiling đáng tin, chưa kiểm tra thiết bị input vật lý. Không tuyên bố photorealism, final art hoặc12–15phút người mới.
-0approved AudioClip;49logical footfall requests/0played là null-safety, không phải mix/spatial playback đã nghe.

## 24. Manual acceptance checklist
Từ MainMenu thử Bắt đầu/Hướng dẫn/Esc/Thoát Editor; kiểm tra vào game sạch. Nhìn Watcher đi/chạy/cua/dừng gần202 và mép cầu thang, ưu tiên gối/cổ chân/hem và step cadence. ThửTab/Inspect/scroll/Fuse/keypad; đọc dấu tiếng Việt ở ba kích thước. Kiểm tra chỉ một overlay/cursor/input gate, không UI che đồ ẩn bằng objective marker. Thử Caught→Retry, complete exit→Menu→Start và toàn bộ world reset. Xác nhận ánh sáng/flashlight07B.1 vẫn như đã duyệt. Ghi lại chỗ chuyển động còn thiếu tự nhiên để chỉnh tiếp có mục tiêu.

## 25. Readiness07C
Có nền locomotion contact và UI/menu/endgame chức năng đã kiểm chứng, checkpoint và route mới. Có thể phát triển07C trên nền kỹ thuật này; **cần duyệt character motion/visual mới**, Windows/performance/audio content trước khi nhận production final-quality. Không triển khai cinematic/twist07C trong lượt này.


Chốt QA21/10: xem ảnh Help phát hiện chữ menu nền xuyên qua; đã ẩn MenuContent khi Help mở, chụp lại ba kích thước (06_MainMenu_Help_Resolutions.txt:3layout checks/0issue), kiểm tra hiddenMenu=True, chạy lại246+6tests PASS. Native route/behavior/locomotion evidence thu trước thay đổi Help và helper Editor này. Helper cleanup đã compile và kiểm tra thực tế; không chạy lại runtime suite sau sửa helper chỉ dùng Editor.
