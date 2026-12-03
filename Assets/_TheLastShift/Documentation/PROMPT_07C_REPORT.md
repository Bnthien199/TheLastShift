# PROMPT 07C — Kết thúc ECHO-017

Ngày 21/10/2026, Asia/Bangkok. Unity6000.5.6f1 / URP17.5.

## Kết quả
**ENDING FUNCTIONAL PASS / CINEMATIC PRESENTATION PASS trong phạm vi overlay + controlled shot / CREDITS FUNCTIONAL PASS, CONTENT PARTIAL (chưa có tên thật) / AUDIO CONTENT PENDING.** Cần người dùng duyệt nhịp kể chuyện trực tiếp; không gọi release-ready.

## Audit và bảo toàn
Đọc status,07B2,07B1 và mã progression/door/completion/UI-state/menu/GameOver/horror/input. Hồ sơ patient_echo_017 xác nhận14/08/2014,DDMM; echo_research_105 nói phục hồi ký ức và giữ bí mật; photograph_017 nói gương mặt giống Minh và SUBJECT017—MEMORY RECONSTRUCTION. Giữ nguyên các tài liệu. Không có tên/vai trò ba thành viên được xác minh trong tài liệu dự án đã kiểm tra.

Checkpoint62files ban đầu +1PlayMode asmdef checkpoint ở Validation/Prompt07C/Backup: toàn bộ runtime/test sources,Hospital/MainMenu,Watcher prefab/NavMesh,status. Không rebuild bệnh viện. Only prior runtime source changed:LevelCompletionView; thêm EchoEndingSequence và Resources/EndingCredits.json. Không đổi authored scenes/prefab/NavMesh/geometry/renderers/lights/circuits/AI/contact solver/door/puzzle/inventory/Inspect/horror/menu/UIStateManager. Byte comparison và baseline regression kiểm chứng điều này. Runtime UI con dùng CompletionRoot/Canvas hiện hữu; không thêm Camera,AudioListener,EventSystem,AudioSource.

## Completion và quyền sở hữu
GameProgressionManager.ExitReady chỉ được đặt khi MainExitDoor_101 thực sự Open và inventory có escape_key. LevelCompletionView vẫn là listener duy nhất của ExitReadyChanged; guard và UIStateManager.TryOpenCompletion nguyên cơ chế. Sau chuyển terminal thành công, IsCompleted=true, lưu timeScale, đặt0 rồi Sequence.Begin. Begin từ chối khi chưa hoàn thành hoặc đã khởi động. Không fake victory flag, không listener cạnh tranh. GameOver terminal không cho Completion chiếm quyền; Caught không ghi đè Completion.

UIStateManager vẫn chặn movement/look/E/F/Tab/Inventory/Inspect/Puzzle và ẩn HUD. Esc do cinematic xử lý thành Skip-to-Credits, không trở lại Gameplay. Menu dùng guard loading và SceneManager cũ; timeScale1; MainMenu Start tạo scene mới. Không có Continue/save.

## Câu chuyện và bốn pha
Đây là một ending duy nhất: Minh tin đã ra viện, sau đó hệ thống cho thấy ca trực là ký ức tái dựng liên quan Subject017; thoát mô phỏng chưa được xác nhận. Không kết luận bệnh lý hoặc bịa nhân vật. Cycle128 là nhãn kể chuyện, không progression/session counter.

- A 0–12s: lời “Cuối cùng... mình đã ra được.” rồi “Nhưng có điều gì đó không đúng.”; lớp tối tăng mềm trong5s từ góc thoát hiện tại.
- B 12–38s: hồ sơ mật An Bình/ECHO, ngày14/08/2014, trạng thái tái dựng; giữ các dòng đã hiện và bổ sung theo nhịp20/27/32s. MINH hiện từ20s; câu kết từ32s được giữ6s.
- C 38–56s: ECHO RECONSTRUCTION SYSTEM / RECONSTRUCTION CYCLE:128 / SUBJECT:ECHO-017 / STATUS:INCOMPLETE / Khởi tạo lại ký ức...;46–54s dùng PlayerCamera nhìn lại vị trí Reception lúc Awake với pan4độ. Fade che đổi góc; không dịch Player/root, không reload/reset. Trả pose/FOV sau shot.
- D 56–70s: THE LAST SHIFT / CA TRỰC CUỐI CÙNG / CA TRỰC KẾT THÚC.; từ62s thêm NHƯNG KÝ ỨC VẪN TIẾP DIỄN.;70s sang credits đứng đọc tới khi chọn nút.

Update dùng Time.unscaledDeltaTime; không WaitForSeconds hoặc Time.timeScale=1 giữa cinematic. Advance(delta) là scheduler kiểm tra số hữu hạn/delta không âm, chỉ chạy khi owner thật đã completed. QA cô lập dùng scheduler này để xem layout; native70s không gọi Advance từ QA.

## Camera và trình bày
Tái sử dụng một PlayerCamera/AudioListener, cache pose Reception khi scene khởi tạo và pose exit khi Begin. Chỉ đổi camera transform ở đoạn memory shot, giữ player/AI/physics nguyên trạng. Skip,credits,disable,destroy và Menu đều restore. Replay chỉ chạy presentation; không cấp đồ/reset AI/puzzle hoặc đăng ký lại progression. No Timeline/Cinemachine package thêm; Timeline có sẵn nhưng không cần tạo hệ phụ.

LegacyRuntime font hiện hữu hỗ trợ dấu; CanvasScaler hiện hữu. Palette EchoUIStyle lạnh, không strobe/glitch/gore/cinematic death. Text xuất theo khối đọc được, không typewriter nhanh. Không video file và không tuyên bố FPS.

## Credits và điều khiển
Nguồn sửa tại **Assets/_TheLastShift/Resources/EndingCredits.json**: team,members[3],acknowledgement. Thay chỗ trống bằng tên/vai trò thật; không điền tên giả. Category Game Development/Unity-C#/Environment-UI/Testing; mỗi thành viên điền rõ vai trò. Nếu asset thiếu hoặc member list null, vẫn hiển thị chỗ trống có nghĩa. Không gán soundtrack/creator/license chưa có. Có lời cảm ơn đồ án học tập.

Bỏ qua hoặc Esc/gamepad east → Credits, giữ Completion/timeScale0. Xem lại chỉ hợp lệ ở Credits và không loading; timer về0,StartCount vẫn1. Về Menu dùng nút cũ, chống tải lặp, khôi phục camera/timeScale. UI/camera không DontDestroyOnLoad.

## Âm thanh
Audit hiện tại **0AudioClip**. Cinematic im lặng, không tạo/download/credit audio giả. Không thêm audio manager/source. AUDIO CONTENT PENDING; người dùng xử lý license riêng.

## Kiểm thử
**251/251 EditMode PASS**,0fail/skip,46.1017898s (246baseline+5mới). **12/12 PlayMode PASS**,0fail/skip,23.7331452s (6baseline+6mới). Không cộng các lượt chạy thành tổng test. Bản cuối đã có panel border/primary-ink polish. EditMode chạy trước thay đổi cấu hình reference phục vụ test phím ảo; runtime không đổi sau lượt này.

Năm EditMode tests mới: credits editable/null fallback, baseline tests byte-identical, protected sources/world byte-identical, một listener/owner và timing budget. Sáu PlayMode tests mới: locked exit, genuine door motor→ExitReady→sequence/unscaled clock, phase/skip/replay/camera/gameplay-state invariants, GameOver separation, credits→Menu→actual Start/fresh world. Existing246+6 không sửa/xóa assertion.

Isolated PlayMode exit fixture nhặt escape_key bằng PickupItem API rồi dùng cửa thật; không nhận đó là full route. Timed phase tests nhảy scheduler chủ ý để kiểm tra boundaries; native evidence mới là bằng chứng chờ70s thực. Không coi các probe step/assertion là số NUnit tests.

## Regression và evidence
**112/112 full critical-route steps PASS trong130.1888s**. Actual MainMenu Start, nhặt toàn bộ đồ/raycast/button puzzle, CC.Move ở tốc độ sprint hiện hữu qua cầu thang, reveal/Chase/Search/Patrol,1408/isolation/key/mainexit và cinematic thật. Không player teleport/agent Warp/TryAdd item/SetFlag injection trong route. Natives có3horror cues đúng1lần. Đây là automation biết đường, không first-play duration. Route chạy trước polish chỉ thêm panel border và trả màu chữ về primary ink; quyền sở hữu/timing/flow không đổi. LiveCriticalPath và probe giữ nguyên để phân biệt.
Native ending sau full route: đủ4pha→credits trong69.99728s theo observer. Lượt final presentation fixture riêng (pickup API + actual player E/raycast/door motor) chạy lại70.00883s, Time.timeScale0, player không dịch, StartCount1, một Camera/Listener/EventSystem và camera được khôi phục. Không tăng timer từ QA trong hai lượt native70s. Bản cuối02..09 chụp từ lượt fixture này;01fullroute và06fullroute giữ bản gốc riêng. Các mốc trong mã là12/38/56/70s; observer ghi thời điểm frame đầu nhận pha, có thể trễ khi Editor/MCP dừng frame, không phải đo FPS.
**15/15 rendered layout captures PASS**,0issue tại1920x1080/1600x900/1366x768: classified record,full revelation,cycle128,final title,credits. Canvas/text bounds,preferredHeight và button target được kiểm tra sau khi xác nhận Screen dimensions; QA kiểm soát timer qua scheduler và giữ presentation ở từng pose, không nhận đây là native70s. Đã xem ảnh thật1366credits/revelation và1920record/credits/Reception; dấu/nút/chữ không chồng/cắt. Tổng28PNG với manifest0dimension mismatches. Final credits Menu double-click→MainMenu→actual Start double-click→freshworld PASS, inventory0,ExitReady reset,cinematic Dormant,Gameplay,timeScale1.

Ảnh GameView thật dưới Validation/Prompt07C, tên01…10 theo yêu cầu. Manifest ghi dimensions; probe sources/logs lưu cùng thư mục. 01ExitSuccess nằm lúc mở cửa hợp lệ;02fade;03record;04revelation;05cycle;06Reception;07title;08credits;09buttons;10MainMenu. Không dùng ảnhAI/reference để làm evidence.

## Console, scene và bàn giao
HospitalLevel và MainMenu validators:0issues/0missing scripts/0broken prefabs. Console cuối:0error và1warning MCP WebSocket transport ‘WebSocket is not initialised’ sau Stop; không phải gameplay. Không chủ động Clear Console (Unity ClearOnPlay/recompile có thể đổi log). EditorUtility.scriptCompilationFailed=False sau sửa reference. Scene HospitalLevel clean,Play stopped; size QA được dọn/selection GameView khôi phục. Audit:56old source/test files giữ nguyên,1old runtime đổi (LevelCompletionView),3new.cs;18baseline test sources byte-identical; Hospital/MainMenu/Watcher prefab/NavMesh byte-identical.998GO/705renderers/21Lights/16AudioSources/1Camera/Listener/ES/2Canvas.0AudioClip.

## Giới hạn và manual QA
Tên/vai trò nhóm chưa được người dùng điền; không có audio/voice. Không Windows build/GPU/FPS/GC profiling hay thử input vật lý trong lượt này. Chuyển động/lighting07B2 đã được người dùng duyệt8/8 theo yêu cầu07C và không thay đổi. Cinematic là overlay chữ/shot có kiểm soát, không phim có rig/diễn xuất mới. Chất lượng cảm xúc/nhịp đọc nên duyệt trực tiếp, không suy ra từ test xanh.

Manual: hoàn thành tuyến với chìa thật, kiểm tra cửa motor Open rồi fade; đọc Minh/017/2014 và câu chưa xác nhận; quan sát Reception không xuyên geometry; Esc ởA/B/C/D về credits không sáng lại gameplay; Replay nhiều lần; Menu doubleclick; Start inventory rỗng/time1; Caught/Retry vẫn bình thường; đọc ba độ phân giải; điền tên credits trước nộp.

## Sẵn sàng Prompt08
Có nền ending/cinematic/credits và reset đã kiểm tra theo scope này. Tiếp tục08 trên checkpoint; không gọi release-ready. Cần duyệt cinematic trực tiếp, điền credits, tích hợp licensed audio và platform QA trước bản phát hành.

Rollback: khôi phục LevelCompletionView.cs từ Backup (slash thành underscore,đuôi.txt); đưa EchoEndingSequence.cs và hai test07C ra ngoài Assets nếu muốn quay baseline; giữ tests cũ. Resource JSON có thể giữ không dùng. Checkpoint không phải bản sao Library/toàn dự án.


Bổ sung file cấu hình test:Tests/PlayMode/TheLastShift.PlayModeTests.asmdef thêm reference Unity.InputSystem để test phím ảo biên dịch; checkpoint riêng Backup/PlayModeTests.asmdef.txt. Không thay assertion baseline. Lượt đầu test mới thiếu reference; đã sửa. Lượt Esc đầu không nhận virtual keyboard khi Editor mất focus; fixture cho phép input không focus và khôi phục setting trong finally, GameView được focus. Lượt cuối Esc qua cùng toàn12tests. Một lượt khởi tạo test timeout/Play transition và các phản hồi MCP reload không được tính PASS. Không sửa production input để làm xanh assertion.
