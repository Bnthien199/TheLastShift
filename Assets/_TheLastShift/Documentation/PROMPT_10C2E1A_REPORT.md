# PROMPT 10C.2E.1A — Chase stability & Attack readiness

05/11/2026. **Khuyến nghị CONDITIONAL**: bốn vị trí trong 301–304 đạt điều kiện tiếp cận gần; chưa duyệt Attack ở mọi vị trí hoặc Corridor03. **Không triển khai/kích hoạt Attack, Damage hay GameOver; không build/package Windows.**

## Kết quả tiếp cận player thật

Player đi từ Reception bằng CharacterController, thu thập đồ/tương tác thật, mở điện và đi cầu thang lên 303; không teleport, inject inventory hoặc ép AI state. Các lượt chờ có pacing/sprint thật để tạo noise rồi dừng khi Chase; không sửa tốc độ player. Creature chỉ dùng NavMeshAgent sau initial placement hợp lệ. Vị trí chính xác và yaw có trong `Validation/Prompt10C2E1A/Approaches.json`.

| Vị trí đã thử | Khoảng cách root | LOS hiện tại | Readiness |
|---|---:|---|---|
| 303 doorway-side player | 2.553 m | Có | Đạt candidate |
| 303 player behind creature | 2.875 m | Không | KHÔNG đạt |
| 302 player | 2.409 m | Có | Đạt candidate |
| 301 player | 2.385 m | Có | Đạt candidate |
| 304 player | 2.372 m | Có | Đạt candidate |
| Corridor03 player | 0.204 m | Có | KHÔNG đạt |

Điều kiện candidate: cùng Floor 3, Chase có evidence hợp lệ, route gần đã thực sự tới và motor dừng, khoảng cách **2,2–2,8 m**, LOS thật không bị che và envelope Attack không giao vật cản. Vị trí 303 phía sau **không đạt**: khoảng 2,875 m và mất LOS, không phải bằng chứng đường hình học bất khả thi. Corridor03 có LOS nhưng root chỉ cách player **0,204 m**, quá sát và không có close-standoff đã duyệt: readiness bị từ chối, **không tính là thành công**. Không tăng range để làm các ca này PASS.

## Sửa nhỏ, giữ fallback

- Chọn tối đa **16 candidate** tại hai vòng 2,4/2,6 m quanh vị trí player được phát hiện gần nhất; snap lattice 0,1 m, kiểm tra NavMesh complete path, endpoint bằng proxy từ skinned mesh, ưu tiên LOS và khoảng trống Attack. Motor vẫn chứng minh đường/turn thực, không coi endpoint clearance là route PASS. Candidate chỉ mở trong cùng phòng ở cự ly ≤5,5 m; corridor và hành trình liên phòng giữ lane/portal cũ. Không có candidate thì dùng staging an toàn, hoặc Search nếu cả fallback bị từ chối.
- Thêm heading cuối hướng về evidence; request mới vẫn đợi crossing/quay đang commit. Trong phòng, được dừng sớm **chỉ khi normal/blend envelope tại root hiện tại an toàn**. Corridor vẫn giữ dừng tại waypoint cũ. Giữ Chase **2× = 1.066675 m/s**, prefab/Patrol scale1 và tất cả clip/model/rig gốc.
- Sửa vùng mù giữa thân và đầu dài: góc FOV tính từ thân, **raycast LOS vẫn từ Head_30**. Không mở FOV thành 360°, không tăng hearing/range hoặc tracking xuyên tường. Close-target refresh dùng ngưỡng dịch 0,35 m, vẫn tối đa một lần/2 s.
- Kiểm tra geometry snapshot trước commit đường planner, trước turn/path mới cả khi cache miss. Đích bị chặn trong planning dừng trước movement; remove probe thì agent phục hồi và tới đích. Không chứng nhận vật cản mới xuất hiện giữa segment đã commit.

`Subject017AttackEnvelope.asset` riêng được tạo từ **745 pose** của Attack 1,45 s và early joint blends, trong preview riêng; union toàn skin cộng margin 15 mm. Bounds local gốc khoảng (-1,21;0,01;-0,69) → (1,02;1,61;2,28). Runtime chỉ kiểm tra OBB bảo thủ, bỏ qua player vì đây chưa là hit/damage test. Không phát Attack trong gameplay. Đây là chứng cứ khoảng trống sampled/blend, chưa thay thế kiểm thử Attack state, facing/hit và terminal ownership ở prompt sau.

## Native validation và lỗi giữ lại

- Baseline E1 tái hiện **1/1 PASS**. Bộ tiếp cận/noise/escape **3/3 PASS**, ghi **36,219** skin checks và 4/6 vị trí đạt candidate; test PASS không đồng nghĩa mọi vị trí đạt readiness. Matrix chạy trước commit guard/min-range cuối; bốn distance đều nằm trong range cuối. 303 được kiểm lại riêng trên bản cuối: khoảng 2,552 m đạt, player thật tiến thêm 0,6 m làm readiness bị từ chối.
- **11/11 native hồi quy cuối PASS**: Chase perception/retarget, cửa và turning; Crawl/FastCrawl qua bốn cửa hai chiều; invalid target giữa Planning → root giữ nguyên → recover; Pause/Resume và Retry/Menu reset; Floor 2 rejection; InputSystem Esc Pause/Settings/Inventory và ending Skip. Critical route thật **160 bước PASS**, Watcher Chase/Search/Patrol và Completion giữ đúng. Retry là kiểm tra reset qua UI cũ riêng, không giả lập Subject 017 bắt player.
- **1/1 đo retarget riêng PASS**, **9/9 EditMode cuối PASS**: proxy equivalence, recorded wall collision, original route certificates, navigation/source invariants. Chase cuối thêm **5,929** skin checks, **0** penetration vào BoxCollider môi trường được phát hiện/NavigationFault trong ca bình thường; chưa chứng nhận mesh–capsule player ở mọi vị trí. Ngưỡng gốc **0,00001 m** giữ nguyên. Probe test có Blocked chủ đích; không nới assertion. Không chạy full project suite hoặc standalone.
- Lỗi prototype được lưu: test player nhắm vào plinth (12,5;8;6,5) bị chặn thật, đã đổi đường đi sang x9; vùng mù FOV và đổi đích staging muộn đã sửa. Candidate/early-stop trong corridor làm planner chạm **32.000 node** ở root (11,3;8,005;-0,3) → goal (2,5;8,005;-1,3); đã thu hẹp về room-only, corridor cũ được giữ và test chạy lại PASS. Không che failure hoặc đổi giới hạn để qua test.

## Latency và CPU

Quan sát thụ động thời điểm nhận target-version → apply sau crossing → root bắt đầu di chuyển thật. **5 request Chase được áp dụng**: mean/p95/max **2.437 / 6.150 / 6.150 s**, min **0,750 s**, theo game time, không tính pause. Bao gồm deferred crossing/pose hold; request bị supersede không được tính latency bằng 0. Đây là latency retarget, khác thời gian riêng của planner.

Motor CPU/update cuối, mean/p95/max **0.268 / 2.059 / 9.955 ms**. Selection mean/max **0.213/1.812 ms**; Chase cuối cache hit/miss **0/12**, replans **0**, deferred targets **10**. Phase Stopwatch (mean/max):

| Phase | CPU |
|---|---:|
| Preparing | 0.076 / 9.955 ms |
| Steering | 0.084 / 3.978 ms |
| Alignment | 1.214 / 1.543 ms |
| Crossing | 0.020 / 0.434 ms |
| Settling | 0.003 / 0.021 ms |
| Planning/revalidation | 2.026 / 3.596 ms |
| Turning | 0.010 / 0.040 ms |

Profiler CPU **617 frames**, raw nén ~19,8 MB ở `Checkpoints/Prompt10C2E1A_20261105/ProfilerCapture.zip`; CSV riêng theo marker tại evidence. Trong cửa sổ đã bắt: selection max **1.873 ms**, steering max **0.146 ms**, Animators.Update toàn scene max **0.071 ms**, QA BakeMesh/skin-check max **13.469 ms**, GC.Collect max **7.543 ms**. Các marker inclusive lồng nhau **không cộng thẳng**. Cửa sổ không bắt được peak planning/revalidation; phase Stopwatch bổ sung ở trên.

**Không kết luận spike motor 12–17 ms cũ do QA hoặc đã sửa**: chưa có tương quan frame đầy đủ. Không tối ưu thuật toán theo suy đoán; spike Editor riêng lẻ không được dùng làm blocker duy nhất. Không chứng nhận FPS/standalone.

## Tệp, bảo toàn và bước tiếp

Sửa ba script: `Subject017Encounter.cs`, `Subject017SafeRoute.cs`, `Subject017Floor3Motor.cs`. Thêm `Scripts/AI/Subject017Approach.cs`, `Resources/Subject017AttackEnvelope.asset`, `Editor/Subject017AttackEnvelope10C2E1A.cs`, bốn PlayMode files `Subject017Stability10C2E1APlayTests`, `Subject017Invalidation10C2E1APlayTests`, `Subject017Doorways10C2E1APlayTests`, `Subject017Critical10C2E1APlayTests` cùng meta/evidence. Không đổi test cũ.

Checkpoint `Checkpoints/Prompt10C2E1A_20261105/BeforeStabilization.zip`: **289 tệp**, CRC PASS, SHA-256 `dde93a0ab924de85540c94ad2618953f77e1f7b6e0bfc4f3eba59ff2ed0ab54e`. Audit manifest chỉ ba runtime script đổi byte; scene/prefab/NavMesh, Watcher, UI/audio, resources/credits, progression và ProjectSettings trong manifest giữ nguyên. Không sửa source model/animation. Scene cuối sạch, 0 missing scripts, một encounter, actor inactive/scale1/speed1, một AudioListener, timeScale1; Profiler tắt. Không thêm ảnh/video để thay cho chứng cứ chuyển động.

**CONDITIONAL cho prompt Attack/GameOver** với gate readiness trong tập vị trí/phòng đã thử. Chưa GO cho Corridor03, mọi vị trí tùy ý hoặc full Attack motion/hit/terminal integration. Cần giữ player có thể mất dấu, thêm native Attack/blend/facing/hit validation ở bước tích hợp; không bật Attack chỉ dựa vào NavMesh capsule hay khoảng cách root.
