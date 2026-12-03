# PROMPT 08A — Audio readiness & performance
21/10/2026, Asia/Bangkok. **PARTIAL tổng thể: AUDIO INFRASTRUCTURE PASS / AUDIO CONTENT PENDING / AUDIO MIX NOT VALIDATED / PERFORMANCE PROFILED (Editor) / OPTIMIZATION PARTIAL.** Chưa release-ready.

## Baseline và phạm vi
Đã xác minh Unity6000.5.6f1/URP17.5,HospitalLevel,compile/Console ban đầu sạch.07C.1 thực sự tồn tại: giữ font/padding credits và fade45–46/54–55s. Checkpoint8files liên quan ở Validation/Prompt08A/Backup; không rebuild,download/build Windows hoặc chỉnh đèn/AI/topology.

## Nội dung và quyền sở hữu audio
Tìm toàn bộ Assets bằng AssetDatabase lẫn phần mở rộng âm thanh: **0AudioClip,0file âm thanh,0clip được gán**. Không có license audio để xác minh; không suy license từ tên file. AudioInventory.csv có header và0rows. AudioAssignments.txt ghi14foundation categories +4movement categories còn thiếu; optional ending drone/cue cũng pending. Không tạo beep/clip giả,không thêm Source/Listener/mixer.

EnvironmentAudioController tiếp tục sở hữu ambience/4zones,generatorStart,door open/close,fuseInstall,keypad success/failure,Alert/Chase-start/GameOver. WatcherAudioController sở hữu footsteps vàPatrol/Chase/Search texture, lấy footfall từcontact driver. Không tạo listener hay manager thứ hai; event hooks gốc giữ nguyên byte. Ba horror cues vẫn là visual/text khi không có clip.

Audit SourceSettings.csv:16sources,1listener; ambience chính2D,world zones3D(logarithmic,min2,max15,doppler0),world one-shots3D(min1,max12,doppler0),movement3D(min1.5,max13,doppler0). Giữ volume/attenuation/loop cấu hình cũ vì chưa có clip để nghe. Không gọi spatial/mix/mastering hoặc playback PASS;0active sources trong mọi mẫu chỉ xác nhận null-safe/silent. Long-loop compression/streaming cần quyết định sau khi có file thật.

## Thay đổi nhỏ
Chỉ runtime cũ **Scripts/UI/EchoEndingSequence.cs** thay đổi:
1. Begin chỉ sau Completion hợp lệ, gọi StopGameplayAudio một lần: ngừng subscriptions bằng cách disable hai controller audio hiện hữu và Stop mọi AudioSource thuộc scene hiện tại. Các source không bị xóa/tạo; state/gameplay không thay đổi. Ngăn exploration/footsteps/Chase tiếp tục dưới ending dù timeScale0. Replay/Skip chỉ trình bày; Menu/new scene tự tạo controller mới với runtime state sạch. Không thêm cinematic Source vì không có clip hợp lệ.
2. Menu/Replay/Skip.SetActive chuyển từ mỗi frame sang khi đổi cue, bỏ3lời gọi dư/frame khi cue giữ nguyên. Không đổi layout,palette,story,Cycle128,timeline70s,fade07C.1 hoặc Completion ownership.

Không sửa WatcherContactAnimator/VisualAnimator/AI/perception,EnvironmentAudioController/WatcherAudioController,UIStateManager,puzzles,doors,lighting,scene/prefab/build settings. Watcher buffers/mesh đã cache; không hạ tần suất30Hz hay đổi pose để lấy hiệu năng. UI hiện hữu dùng event/cue updates; không có bằng chứng cần redesign/Canvas mới.

## Đo hiệu năng trước/sau
Ryzen7 7735HS,RTX4050 Laptop GPU,31994MB RAM; Windows Editor1920×1080. Editor-only Prompt08AProfile chạy12scenario,15warmupframes loại khỏi mẫu,60frames/scenario/lượt;720mẫu trước +720sau. Scene setup dùng pose/pickup API/agent Warp và scheduler ending để cô lập tải; không phải full route hay thời gian chơi thật. GPU timing không có kết quả đáng tin,không suy0ms từ counter trống.

Frame time trung bình/P95 (ms):

|Cảnh|Trước|Sau|
|---|---:|---:|
|Menu|2.982 /4.527|3.050 /3.734|
|Reception|5.617 /6.092|5.512 /5.901|
|Corridor F off|5.401 /5.923|5.479 /6.055|
|Corridor F on|5.442 /5.914|5.330 /5.631|
|Engineering powered|5.350 /6.051|5.083 /5.621|
|Operating active|5.332 /5.749|5.486 /6.284|
|Patrol|5.295 /5.823|5.277 /5.829|
|Chase|5.670 /6.698|5.386 /5.793|
|Inventory|5.833 /6.419|5.639 /6.153|
|Inspect|6.162 /6.956|5.639 /6.107|
|Cinematic|3.966 /4.411|3.729 /4.305|
|Credits|4.118 /5.027|3.647 /3.996|

RawCSV/summary có CPU main/render,GC,total used memory,poseCPU,drawCalls,Canvas.BuildBatch vàsource activity. Ví dụ Patrol main5.286→5.268ms,render1.369→1.365ms;Watcher pose1.716→1.724ms. Chase pose1.711→1.697ms. Đây là dao động bình thường khi source animator không đổi; không công nhận tăng tốc Watcher. PoseCPU trong cinematic/credits là giá trị cuối trước khi pause,**không phải chi phí tick khi pause**.

Memory total(Editor-wide)1594.91–1622.05MiB trước,1616.93–1646.67MiB sau; cache/Editor/CSV cùng tồn tại nên không suy leak từ hai lượt. Body chỉ1runtime mesh reference,1,720,464bytes; không tạo mesh clone thứ hai. Source activity luôn0.

ProfilerRecorder GC hợp lệ, nhận allocation đối chứng64KiB (peaks74917/75637bytes), tốt hơn counter cũ trả0. Tuy nhiên CSV strings/lists và Editor tạo khoảng10KB/frame trong lượt đo; **không dùng để tuyên bố game0GC hoặc toàn bộ số đó do game**. CPU/render/draw metrics có Editor/MCP/SceneView overhead. Không quy đổi thành FPS Windows hay hứa60FPS laptop đích. Short60-frame windows không chứng minh spike dài hạn. Chênh lệch trước/sau không đủ tách warming/caching khỏi tối ưu; OPTIMIZATION PARTIAL.

Render audit:21lights,0shadowed lights,URP additional lights/object4; runtime active renderers687 sau pickup,khác705authored kể cả inactive. Không đổi shadows/emission/ambient/range/spot/flicker. Đề xuất kiểm tra culling/batching/overdraw vàlong-session memory trong08B trên build trước khi thay đổi gây khác hình ảnh.

## Kiểm thử và toàn tuyến
**251/251 EditMode PASS**,0fail/skip,37.6794567s; tất cả baseline giữ nguyên. **14/14 PlayMode PASS**,0fail/skip,22.9447628s;12baseline+2AudioLifecycle08A. PlayMode bằng chứng là XML chính thức Unity (PlayModeResults.xml), đã đọc đủ tên case; không dùng phản hồi MCP nhầm251EditMode như14PlayMode. MCP có callback trễ/job orphan sau domain reload; đã kiểm tra Editor idle và clear orphan, không restart thêm khi có XML hợp lệ.
**112/112 live critical-route PASS trong121.0921s**, bắt đầu bằng actual MainMenu Start, CC.Move/sprint/cầu thang,rà tương tác/nhặt đồ thật,fuse/generator/power/flashlight,WatcherChase/Search/Patrol,1408/isolation/key/exit→cinematic. Không item/flag injection/player teleport/agent Warp trong route. NativeCompletionAudio.txt xác nhận Completion thật disable đúng hai owners,16sources silent,timeScale0. Isolated profiler/test fixtures được tách rõ khỏi route; không nhận121s là human first-play time.

Test mới AudioLifecycle08APlayTests: cửa thiếukey không tắt audio owners,real pickup+door motor→Completion tắt owners; footsteps không thêm request khi terminal,Skip/Replay không bật lại;GameOver giữownership cũ,actual Retry tạo controller/counters mới. Không tạo AudioClip để hợp thức hóa playback. Các test cũ giữ nguyên assertion.

## Console,files và bàn giao
Compile thành công; HospitalLevel validator0issues/0missing scripts/0broken prefabs. Console cuối0error/1warning WebSocket transport sau Stop (‘WebSocket is not initialised’), không phải gameplay. Scene clean,Play stopped,GameView restored. Audit6protected files byte-identical (hai audio controllers,contact animator,hai scenes,Watcher prefab);998authoredGO/705renderers/21Lights/16Sources/1Listener/2Canvas/1ES. Test sources baseline không sửa. Các số memory/render phía trên là runtime active/Editor stats, không đổi authored scene.

Mới:Editor/Prompt08AProfile.cs (QA explicit,không autorun),Tests/PlayMode/AudioLifecycle08APlayTests.cs,report/status/validation. Sửa:EchoEndingSequence.cs vàPROJECT_STATUS.md. Các lỗi công cụ trong phát triển: UnityStats.batches đã đổi ở6.5; helper được sửa dùng drawCalls sau reflection. Không tính lượt compile lỗi/MCP reload thànhPASS. Không chủ động Clear Console.

Giới hạn: chưa nghe được bất kỳ clip thật nào; seamless loops,overlap loudness,distances,import compression,mix vàcinematic cue content chưa thể duyệt. Không đo đáng tin GPU,per-component allocation hoặc standalone60FPS. Giữ nguồn Watcher/lighting được duyệt vì chưa có tối ưu đủ chắc để nhận đổi hình ảnh. Khung profiling có nhiễu và chỉ làbaselineEditor.

Manual trước08B: nhập file cólicense,điềnmanifest,nghe before/after power/Alert/Chase/steps/distance/Caught;thửRetry/Menu/ending/Skip/Replay;đảm bảo source không lặp vàkhông Chase dướicredits. Sau đó chạy Windows build/cold-warm benchmark1920/1366,long session,FPS/GPU/memory vàlicensed audio mix. **Sẵn sàng08B về code/regression,không coi audio hoàn tất hoặc game release-ready.**
