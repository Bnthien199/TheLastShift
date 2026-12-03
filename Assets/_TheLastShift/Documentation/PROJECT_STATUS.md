# PROJECT STATUS — CURRENT 08B

22/10/2026 (Asia/Bangkok). **PARTIAL / RELEASE CANDIDATE / NOT RELEASE-READY.**

Windows x64 Mono non-Development build SUCCEEDED (118.8MiB BuildReport,0errors). Executable/MainMenu/Help/Quit/Reception smoke-tested at1920x1080 and1366x768. 254/254 EditMode +20/20 PlayMode executed PASS;112/112 Editor route129.6745s; natural70s ending and3Replay/Skip/Menu/newgame checks PASS. No production/gameplay/lighting/NavMesh/mix change.20CC0 clips packed; ambienceGain1.45, Editor mix accepted by user08B.

Standalone full route/input/audio/Watcher/ending/Retry remain unverified. Native log contains NavMesh agent initialization message requiring runtime investigation. Keyboard injection is inconclusive; user cannot test physical keys yet. PresentMon exited1/noCSV; process CPU/memory only, no FPS/P95/GPU timing claim; representative20–30min session NOT TESTED. Credits names CONTENT PARTIAL.

Deliverables: Builds/Windows/ReleaseCandidate/TheLastShift.exe plus runtime; Builds/Windows/FinalSubmission/THE_LAST_SHIFT_Windows.zip with QA_Summary and licenses. See PROMPT_08B_REPORT.md,FINAL_QA_CHECKLIST.md,Validation/Prompt08B. Candidate must not be presented as FINAL READY until standalone criteria pass.

---
# Historical status (superseded by current section above)

# PROJECT STATUS — THE LAST SHIFT

Ngày:21/10/2026 (Asia/Bangkok).
Mốc:Prompt08A — audio readiness/performance.
Trạng thái:**PARTIAL: AUDIO INFRASTRUCTURE PASS / AUDIO CONTENT PENDING / AUDIO MIX NOT VALIDATED / PERFORMANCE PROFILED(Editor) / OPTIMIZATION PARTIAL**. Chưa release-ready.

## Prompt08A — kết quả hiện tại
Baseline saved07C.1 được xác minh và giữ font/padding/fade/timeline70s/story/Cycle128.
0AudioClip trên toànAssets,0file audio,0assignment;14foundation+4movement vàoptional ending còn pending. Không tải/synth clip hoặc cấp license giả.16AudioSources/1Listener giữ nguyên;SourceSettings/manifest lưu.
Chỉ runtime cũ EchoEndingSequence sửa: Completion thật dừng owners/sources gameplay một lần,Replay/Skip không bật lại;Menu/Retry/newgame tạo runtime sạch. UIbutton activation chỉ khi cue đổi. Không đổi controllers audio gốc,Watcher/AI/scene/lighting/puzzles/credits/build settings.
**251/251 EditMode +14/14 PlayMode PASS** (12baseline+2new);**112/112 actual critical route PASS trong121.0921s**. Official Unity XML xác nhận14PlayMode sau callback MCP trễ;không tính stale251EditMode làmPlayMode. Native Completion cleanup PASS.
12scenarios×60samples×2lượt=1440Editor frame samples,1920×1080,Ryzen7 7735HS/RTX4050Laptop/32GB. WatcherPatrol/Chase khoảng1.7ms/pose;1mesh clone1,720,464bytes. Không sửa solver/frequency. Frame-time chênh lệch cówarming/Editor noise,không công nhận speedup hoặc standalone60FPS. GC recorder64KiB calibration qua,nhưng sốGC gồmEditor/probe;GPU/per-component allocation pending.
Protectedfiles/scenes/prefab byte-identical;998objects/705renderers/21Lights/16Sources/1Listener/2Canvas/1ES. Validator0issues;Console0error/1MCP transport warning;scene clean,Play stopped,GameView restored.
Có thể tiếp tục08B Windows build/standalone QA;audio audible/mix vẫn phải bổ sung licensed content. Xem PROMPT_08A_REPORT.md và Validation/Prompt08A.

## Prompt07C — lịch sử
Ending chính thức nối duy nhất từ LevelCompletionView/ExitReady thật, giữ Completion terminal authority.70s unscaled:A12s thoát/fade,B26s hồ sơ Minh/ECHO017,C18s Cycle128/Reception,D14s final title→credits. Không tự reset/restart gameplay. Skip/Esc→credits,Replay presentation-only,Menu loading guard/time1,actual Start freshworld.
**251/251 EditMode +12/12 PlayMode PASS**;246+6baseline không sửa. **112/112 native route PASS trong130.1888s**,actual Start→key/exit→cinematic,không teleport/item/flag injection. Native70s saufullroute vàfinal isolated70.00883s PASS.15layout captures/3sizes0issues,28PNG/manifest0mismatch. Postcredits actual Menu→Start fresh reset PASS.
18baseline test source files byte-identical; chỉ runtime cũ LevelCompletionView sửa. Hospital/MainMenu scene,Watcher prefab/NavMesh vàprotected runtime/lighting/contactsolver byte-identical.998objects/705renderers/21Lights/16AudioSources/1Camera/Listener/ES/2Canvas.07B.2 đã được người dùng chấp nhận8/8 theo yêu cầu07C; không chỉnh lại.
Credits chỉnh tại Resources/EndingCredits.json,ba chỗ trống tên/vai trò,không bịa người hoặc soundtrack.0AudioClip;silently functional,license content pending.
Hospital/MainMenu validators0issues. Console cuối0error/1MCP transport warning. Scene clean,Play stopped,GameView restored. Xem PROMPT_07C_REPORT.md và Validation/Prompt07C. Cần duyệt cinematic trực tiếp/điền credits/platform QA trước phát hành.

## Prompt07B.2 — lịch sử
Contact locomotion theo displacement, chân trụ/swing/knee/ankle/stop/turn và adapter footfall. MainMenu có Start/Help/Quit; HUD/Inventory/Inspect/Fuse/Keypad/GameOver/Completion được tinh chỉnh. Help ẩn menu nền để tránh chồng chữ.
**246/246 EditMode +6/6 PlayMode PASS** sau sửa Help; giữ nguyên221baseline và16baseline test source files. **112/112 native route steps PASS trong121.2173s**, actual Start→Completion, không teleport/item/flag injection. Behavior43, Retry33, Completion18, UI224steps PASS; không cộng probe checks vào NUnit total.
Native2372moving samples: max cumulative stance drift1.352mm, reach residual0, CPUmean2.27ms/pose. GC counter thất bại calibration64KiB, không công nhận0GC. 64PNG evidence/aliases, UI ba kích thước; Help chụp lại sau sửa cuối.
Lighting/flashlight blocks, gameplay/AI/progression/UI-state sources, mesh/NavMesh giữ nguyên. Chỉ nguồn runtime cũ WatcherAudioController thêm adapter. 998objects/705renderers/21Lights/16AudioSources/2Canvas/1ES. Search8s và speeds1.4/3.8/1.6.
Hospital/MainMenu validators0issues. Console cuối0error/1obsolete warning từ HospitalPolish06CR cũ. Scene clean,Play stopped;0size QA,khôi phục GameView. Chưa Windows build/duyệt chuyển động trực tiếp. Xem PROMPT_07B2_REPORT.md và Validation/Prompt07B2.

## Prompt07B.1 — lịch sử
Đã sửa corridor power presentation:7diffuser references+emission flags, ambient/corridor/emergency contrast và flashlight7.5; giữ18circuits/21Lights. Thêm Completion state/view riêng, cửa thật với escape_key → màn thắng/title/Menu/input lock/idempotence/reset. Search scene override6→8s; speed/range/reaction giữ nguyên. **221/221 EditMode +3/3 PlayMode PASS;112/112 native full route PASS trong121.1315s**, không item/flag/Warp injection. Behavior43distinct assertions/8CC stair escape,32Retry và17completion/Menu/reset checks PASS. Validator0issues;Console cuối0error/0warning;scene saved/clean,Play stopped. Chỉ audit animation, không sửa rig/mesh/animation. Human12–15min chưa được chứng minh; MainMenu vẫn placeholder khôngStart (new-game reset kiểm tra QA scene load). Sẵn sàng07B.2 về kỹ thuật; xem PROMPT_07B1_REPORT.md và Validation/Prompt07B1.

## Đã lưu từ06B (lịch sử)
- Nâng vật liệu/texture và props bệnh viện, ưu tiên Reception101, Engineering104, Operating202, Isolation205; bổ sung corridor/203/204 và phòng phụ.
- Watcher đã refinement spline sculpt: vai lệch/cổ cong, nếp áo và bàn tay năm ngón;12.097vertices/23.232triangles, một material có normal map. Giữ nguyên AI, perception, agent và navigation.
- Ba cue visual/text một lần tại202/203/205, không chặn input hoặc ghi progression; Retry reset đủ ba.
- Tái sử dụng18lighting circuits/21Lights,15AudioSources/1Listener của06A. Không thêm audio manager.
- Đủ12ảnh Unity GameView tại Documentation/Validation/Prompt06B.

## Kiểm chứng06B (lịch sử)
- **186/186 EditMode PASS**,0fail/skip:171test cũ giữ nguyên byte+15test mới.
- **110/110 full critical path PASS trong129,5854s**, không item/flag injection hoặc actor Warp.
- **45/45 behavior PASS**,8stair escape waypoints; **27/27 Retry/Input/Menu PASS**.
- **4/4 document raycast→Inspect PASS** trong probe bổ sung có đặt pose QA.
- Giữ997/997object gốc, tổng998;705renderers,21Lights,15AudioSources,1Camera/Listener/EventSystem,2Canvas,6doors/1Watcher.
- 46source/test trước06B giữ nguyên byte; không thay171test cũ. NavMesh giữ349vertices/153triangles.
- Validator0issue,0missing script; Console cuối0error;1warning MCP WebSocket transport sau Stop (không phải gameplay). HospitalLevel saved/clean,Play stopped.
- Biên bản đầy đủ, giới hạn phương pháp QA và lịch sử lỗi công cụ nằm trong PROMPT_06B_REPORT.md.

## Phần còn lại
Art procedural vẫn có dấu vết low-poly/proxy; cần duyệt hình ảnh và hero-prop/Watcher/exterior pass để đạt realistic final-art. Chưa có rig/animation cuối, contact shadows vẫn hạn chế.
14optional audio slots06A chưa có clip hợp lệ; ba cue06B hiện visual/text. Ảnh Minh pending.
Chưa xác minh Windows build, FPS/GPU laptop hoặc physical input/focus. Retry reload toàn HospitalLevel; checkpoint giữa màn deferred. AI vẫn theo phạm vi navigation05A/05B.
Gameplay/event foundation có thể dùng cho bước tiếp; chưa release-ready và chưa công nhận hoàn thành final-art.

## Lịch sử
Prompt06A: PASS trong scope lighting/atmosphere/audio foundation;171tests,110route steps,45behavior,26Retry. Báo cáo và Validation/Prompt06A giữ nguyên.
Prompt06B: xem PROMPT_06B_REPORT.md và Documentation/Validation/Prompt06B cho kết quả, snapshot, checkpoint và12ảnh.

Tiếp tục06B:186/186tests,45/45behavior,27/27Retry chạy lại PASS sau refinement. Scene/prefab byte-identical trước refinement,46nguồn cũ giữ nguyên. Ảnh07 đã cập nhật sau tải lại scene; xem mục22 báo cáo và Validation/Prompt06B/Refinement. Full route110/110 và4document là evidence của lượt trước refinement.

## Prompt06C (19/10/2026)
Chỉ chỉnh7đèn hành lang: intensity/range/emission, giữ18circuits/21Lights, cầu thang/room lights/flashlight/UI và gameplay.186/186 EditMode PASS; focused power/3cue restore/keypad PASS; đủ5ảnh. Không chạy lại full route/AI/Retry. Scene saved/clean,Play stopped; validator0issue,Console truy vấn cuối0error/0warning. Xem PROMPT_06C_REPORT.md và Validation/Prompt06C. Sẵn sàng07A về lighting foundation; final art/audio/platform QA vẫn pending.

## Prompt06C-R (19/10/2026)
Corridors tối hơn khoảng46%/56% theo proxy ảnh cùng góc;7existing Spot sources hướng xuống, local corridor material occlusion; không hạ global ambient.4fixtures chập chờn nhẹ. Sửa tỷ lệ4pickups và thêm ngăn mở/clutter quanh roots giữ nguyên.284chi tiết gộp;998objects/705renderers/21Lights/18circuits giữ nguyên.194/194tests,114focused interaction/light checks,13Retry/flicker checks PASS; đủ7ảnh yêu cầu và raw evidence. Không chạy lại native full route/Chase. Scene saved/clean,Play stopped; validator0issue;0error và1MCP transport warning sau Stop. Xem PROMPT_06C_R_REPORT.md. Sẵn sàng07A trong scope hiện tại; final art/audio/platform QA vẫn pending.

## Prompt07A (19/10/2026)
Cached mesh animation cho6state, tối đa30Hz, root/agent/perception giữ quyền như cũ. Giữ nguyên mesh06B; thêm một movement AudioSource3D, tổng16=15foundation+1; vẫn1Listener và một dedicated movement-audio owner. Không có AudioClip/rigged model, không tải hoặc tạo âm thanh thay thế.212/212 EditMode (194+18),45native behavior/8CC stair escape,31Retry/input/menu checks PASS. Đủ6ảnh+2phase frames; native vertex motion thật. Code cuối sampled pose CPU khoảng1.219ms; isolated batch0managed allocation. Scene saved/clean,Play stopped; validator0issue;0error/1MCP transport warning sau Stop. Không chạy lại110route. Xem PROMPT_07A_REPORT.md và Validation/Prompt07A. Sẵn sàng07B về animation foundation; audio content/mix/final-art/platform QA còn pending.
