# PROMPT 07A — Watcher Animation & Horror Audio
Ngày19/10/2026 (Asia/Bangkok).

**ANIMATION PASS / AUDIO CONTENT PENDING.**
Animation đã hoàn thành trong scope procedural07A. Audio hooks sẵn sàng; **AUDIO INTEGRATION COMPLETE: CHƯA**, vì chưa có clip thật để gán/nghe/kiểm tra mix.

## 1. Audit, checkpoint và lựa chọn
Unity6000.5.6f1/URP, HospitalLevel. Assets có **0AudioClip,0Model asset**; không có rigged model/animation được cấp phép để dùng. Không tải audio hoặc tạo tone thay thế.
WatcherPresentation hiện12.097vertices,1submesh, một material; không skeleton. Đã đọc layout WatcherSculpt06B và xác minh thứ tự từng loft. Chọn cached vertex deformation theo các nhóm torso/neck/head/arms/forearms/legs; không gắn Animator giả lên mesh không rig.
Backup scene/prefab/mesh và45source/test hiện hữu ở Validation/Prompt07A/Backup. Mesh06B giữ nguyên byte; không chạy lại builder hoặc thiết kế lại quái vật.

## 2. Animation implementation
WatcherVisualAnimator trên VisualRoot, tham chiếu rõ WatcherAI/NavMeshAgent/Body. Mỗi phiên chỉ clone mesh một lần; cache bind vertices, normals/tangents, nhóm và weights cổ. Pose updates tối đa30Hz, dùng array/matrix cache; không regenerate mesh asset, Find/Reflection/GetComponents trong Update, mesh collider hay material instance mỗi frame.
Chỉ thay vertices của runtime mesh; root, DetectionOrigin và agent không bị animate. Normals/tangents được biến đổi từ bind, không RecalculateNormals/Tangents mỗi frame. Source mesh/count được guard; đổi model/layout về sau phải cập nhật group mapping.

- Dormant: thở/sway/head tilt rất nhẹ, chân đứng yên. Native torso vertex đổi khoảng2.14mm; phase/footfalls vẫn0.
- Patrol: tay/chân đối pha, vai lệch và lean nhỏ; cycle lấy từ vận tốc agent thật.
- Alert: recoil ngắn, đầu hướng LastKnownPosition trong giới hạn; không sửa reaction timer.
- Chase: cadence và amplitude lớn hơn, lean mạnh hơn. Blend biên độ tay/chân khi đổi trạng thái để tránh snap.
- Search: amplitude giảm, đầu scan chậm, có idle khi agent dừng.
- Caught: reach cục bộ khoảng0.3s và giữ pose; dùng unscaled delta khi GameOver dừng time scale. Không lunge root, không trì hoãn hay phát thêm Caught event.

Có correction giới hạn để chân không xuống dưới bind-floor. Đây không phải skeletal rig/foot-locking IK; có thể còn foot sliding hoặc clipping nhỏ ở props. Caught chủ yếu bị GameOver UI che; cinematic để07B.

## 3. Footsteps và phân quyền âm thanh
Cadence theo vận tốc NavMeshAgent, Patrol chậm hơn Chase; không bước khi đứng yên/Dormant/Caught. Logical footfall phát ở half-cycle, không spam mỗi frame.
Một WatcherAudioController trên VisualRoot xử lý footsteps/movement textures, dùng **1AudioSource3D mới**: logarithmic rolloff,min1.5/max13m,doppler0,playOnAwake=false,volume0.55. Clip dài sẽ giới hạn lần phát tiếp theo để không chồng tail liên tục.
Giữ nguyên EnvironmentAudioController và15sources cũ: manager này vẫn sở hữu Alert/Chase-start/GameOver one-shots. Adapter mới không lặp các one-shot đó; chỉ nghe footfall từ visual và chọn optional Patrol/Chase/Search loop theo visual state. Một dedicated movement-audio owner, không thêm AI event system hoặc Listener.
Tổng nguồn hiện16=15foundation+1movement; Listener vẫn1. Các14slot foundation giữ rỗng; thêm4category thiếu:footsteps[],patrolTexture,chaseTexture,searchTexture. Manifest ghi **18category nội dung**, không phải18file đã import.
Lượt native cuối:30logical footfalls=30audio requests, **0played**, tất cả sources im lặng. Không tuyên bố audio spatial playback/loudness/loop transitions đã được nghe kiểm chứng khi không có clip. Null safety, cadence và hooks/reset đã được kiểm tra.

## 4. Gameplay preservation và test
45source/test trước07A giữ nguyên byte, gồm AI/perception, lighting/flicker/horror cues, progression, player/input, puzzles/doors/inventory/Inspect. Giữ NavMesh, spawn/waypoints, item placements06C-R và geometry.
998objects/705renderers/21Lights/18circuits,1Watcher/1Listener; không thêm visual collider hoặc agent. Source Watcher mesh byte-identical, saved Body vẫn trỏ mesh asset gốc.

- **212/212 EditMode PASS**,0fail/skip,26.9254719s:194cũ+18mới. Bao gồm initialization,6state mappings, root/DetectionOrigin authority, Dormant/stationary, Patrol arm/leg deformation, Chase cadence, Alert/Search, Chase→Search continuity, Caught, feet bounds, reset/null audio/single owner/listener. EditModeResults.json lưu đủ tên/trạng thái.
- **45/45 native behavior checks PASS**,18.9187s,8CharacterController stair escape waypoints/10state events: Dormant→reveal/Patrol→Alert→Chase→Search→reacquisition→Caught/GameOver. Fixture có setup bằng existing APIs và pose/agent Warp cho tình huống cô lập; FSM/perception/CC escape thực sự chạy. Đợi Patrol lâu thêm0.8s để chụp pha chuyển động; không đổi AI.
- **31/31 Retry/input/menu checks PASS**: GameOver input gates, double Retry chỉ load một scene, reset world, fresh runtime mesh/phase/footfalls/audio counters; Menu hoạt động. Keyboard/mouse là input ảo QA, không phải kiểm tra thiết bị vật lý.
- Không chạy lại110-step critical route; không tuyên bố full-route/puzzle playthrough mới.
- Một test-job đầu không khởi tạo sau reload nên không tính PASS; đã chạy lại có kết quả đầy đủ. Sau refinement blend đã chạy lại212tests và native evidence/behavior/Retry trên code cuối.

## 5. Evidence thật
Validation/Prompt07A/ có6ảnh yêu cầu:
01_Watcher_Dormant.png;02_Watcher_Patrol.png;03_Watcher_Alert.png;04_Watcher_Chase.png;05_Watcher_Search.png;06_Watcher_Caught.png.
Có thêm02B_Watcher_Patrol_PhaseB.png/04B_Watcher_Chase_PhaseB.png.
Final Observer/AnimationEvidence.txt ghi native state, velocity, phase, vertex samples và pose CPU. Hai pha Patrol:arm delta11.47cm/leg9.85cm; Chase:arm34.28cm/leg20.66cm. Không chỉ kiểm tra component tồn tại.
Camera được đặt theo actor/góc quan sát QA và trả lại trước Retry; không thay AI để chụp. 06 giữ GameOver overlay thật; không nhận đó là cinematic caught view.
Có supplemental motion demo cũ, được đánh dấu PreBlend; ảnh/counter cuối lấy từ Observer.cs.txt+AnimationEvidence.txt, BehaviorProbe.cs.txt và RetryInputProbe.cs.txt. Không setup video capture mới; dùng các frame pairs thật.

## 6. Performance, Console và saved state
Native sampling:pose CPU trung bình khoảng1.219ms,max1.596ms trên máy Editor hiện tại, capped30Hz. Isolated warmed batch code cuối90poses:1.154ms/pose, **0managed bytes** trên thread được đo. Đây không phải cam kết whole-game0GC/FPS/GPU.
Unity runtime mesh memory1.720.464bytes (~1.64MiB), chưa phải tổng memory game. Source asset không đổi; runtime clone giải phóng khi owner bị destroy.
Final scene validator0issue/0missing script/0broken prefab. Console cuối0error và1warning MCP WebSocket transport sau Stop; công cụ vẫn truy vấn được. Không chủ động Clear Console. Có lần validator bị mất session và đã retry thành công; không phải lỗi gameplay.
HospitalLevel và TheWatcher.prefab saved/clean,Play stopped. PreservationAudit/PerformanceSample/ConsoleFinal và final snapshots lưu cùng validation.

## 7. Files và handoff
Mới:Scripts/AI/WatcherVisualAnimator.cs;Scripts/AI/WatcherAudioController.cs;Tests/EditMode/WatcherPresentation07ATests.cs;report/validation artifacts.
Sửa:TheWatcher.prefab và HospitalLevel (components/references/source mới trên existing VisualRoot);PROJECT_STATUS.md. Không sửa EnvironmentAudioController hoặc194tests cũ. Backup giữ source/prefab/scene/mesh để rollback.

Manual QA:quan sát model ở nhiều góc, dừng/đi/đuổi/tìm kiếm, kiểm tra chân/cuffs gần props; xác nhận Caught/GameOver/Retry; kiểm tra input/focus trên thiết bị thật. Khi có clip được cấp phép, gán đúng category rồi nghe spatial attenuation, loop/cue balance và tail overlap.
**Sẵn sàng07B về animation/gameplay foundation.** Audio content/mix, cinematic caught, final-art06B, Windows build/FPS/GPU và ảnh Minh vẫn pending; chưa release-ready.
