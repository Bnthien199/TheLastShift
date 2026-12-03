# PROMPT 10C.2D — Subject 017: Reveal, Patrol & Noise

Kết quả native kiểm thử ngày 28/10/2026; hoàn tất báo cáo ngày 04/11/2026 (Asia/Bangkok). **PASS phạm vi 10C.2D** trong Unity Editor/native PlayMode. **Không phải full hunting AI PASS.** Không có Chase, Attack, damage hoặc GameOver do Subject 017; không build Windows/đóng gói.

## Kích hoạt và trạng thái

Scene có root `Subject017Encounter_Floor03` riêng, trigger bounds center `(10.5, 8.9, 4.2)`, size `(3, 2.4, 2.4)`. Actor QA cũ vẫn được lưu inactive để giữ baseline/test; controller gameplay chỉ kích hoạt nó sau lần player thật đi vào vùng 303. Theo dõi đúng CharacterController đã gán, kiểm tra floor, UI và dịch chuyển hợp lệ; không kích hoạt từ player ở tầng 1/2 hoặc physics probe. Marker gốc giữ nguyên.

Luồng đã triển khai: `Dormant → Reveal → Patrol`; noise mới cho `Patrol/Return/Search → Investigate → Search → Return → Patrol`.

- **Dormant:** actor ẩn, chờ entry hợp lệ. **Reveal:** clip gốc 2,8 s đúng một lần, blend vào/ra và giữ root; timer theo game time.
- **Patrol:** 302 → 301 → 304 → 303, qua Corridor03, nghỉ 1 s ở điểm đến rồi lặp. Dùng FastCrawl **baseline 0,533333 m/s**, scale gameplay **1**.
- **Investigate:** nhớ vị trí noise, chọn stance an toàn gần đó (ưu tiên standoff 1,5 m), không ép root trùng player/sát tường.
- **Search:** di chuyển quanh điểm điều tra bằng các đích đã kiểm tra; tối thiểu 8 s và chờ một lượt di chuyển hợp lệ hoàn tất, rồi Return. Tối đa bốn offset; không phá crossing đang chạy. Dùng Crawl/Idle đã có clearance, chưa bật clip Investigate riêng ngoài envelope đã chứng nhận.
- **Return:** quay lại waypoint patrol đang chờ. Noise mới có thể đổi đích, nhưng không tạo chase/attack hoặc giữ detection vĩnh viễn khi player đứng im/rời phạm vi.

## Hearing và lệnh di chuyển

Đọc displacement thực sau movement, không microphone hay input giả. Stationary `<0,08 m/s`: không phát noise chuyển động; walking: bán kính **5 m**; sprint `≥3,4 m/s`: **11 m** (phù hợp player 3/5 m/s hiện tại). Perception **0,25 s**, retarget tối thiểu **1,5 s** và nguồn đổi **≥1,25 m**. Có raycast vật cản (radius × **0,45**) và kiểm tra complete path/geodesic distance trên đúng agent type Floor3. Không có crouch/slow-walk mới.

`Subject017SafeRoute` dựng itinerary qua **approach 2,8 m → portal crossing → exit 1,5 m**. Đích mới được hoãn đến hết command hiện tại; không gửi cross-room destination trực tiếp tới agent. Target ngoài Floor3 bị từ chối mà route hợp lệ tiếp tục. Không đổi NavMesh/capsule/scale/geometry; agent là chủ sở hữu mọi dịch chuyển sau initial placement.

Giữ toàn bộ C1 swept-proxy, turn hold, blend 0,32 s, pose planner và kiểm tra đường thật. Lỗi/timeout được ghi vào `LastNavigationIssue`, log warning; tối đa hai lần recovery tại pose hiện tại **chỉ khi profile xác nhận an toàn**, không Warp để cứu agent. Nếu không thể phục hồi thì giữ an toàn, báo `NavigationFault`. Timeout motor giữ **180 giây game/command**, max 32.000 node; không có retry vô hạn.

## Kiểm tra native thực tế

| Job | Kết quả | Giây thực |
|---|---:|---:|
| LiveFinal10C2D | 1/1 PASS | 253.57 |
| SpeedAndUI10C2D | 3/3 PASS | 224.62 |
| EditFinal10C2D | 12/12 PASS | 60.51 |
| RegressionFinal10C2D | 12/12 PASS | 456.69 |
| DynamicNoise10C2D | 1/1 PASS | 65.76 |

Tổng job chốt: **12 EditMode và 17 lượt thực thi PlayMode PASS** (credits được kiểm tra lại sau thêm URL; speed harness chứa hai variant độc lập).

- Live test đi bằng **CharacterController thật từ Reception**, E raycast thật, pickup/fuse/generator/doors/stairs thật; không teleport player hay bơm inventory. Dormant ở tầng 1/2, entry 303, Reveal một lần; cùng vùng/khoảng cách walking không thu hút nhưng sprint có. Investigate tới goal, Search di chuyển thật, Return rồi patrol đủ **302 → 301 → 304 → 303**, tám portal. **23,317** kiểm tra skin 9.964 vertex ở 60 Hz, không ghi nhận penetration > ngưỡng gốc **0,00001 m**.
- Dynamic test: player đổi vị trí noise trong crossing; **2 hearing events / 2 deferred targets**, hoàn tất exit và re-entry rồi mới đến goal mới; **4.554** lần kiểm tra skin. Target Floor2 bị từ chối, route đang chạy không mất. Không dịch root thủ công hoặc Warp giữa đường.
- Pause đóng băng root, bone và timer AI; Resume tiếp tục đúng state. Retry qua owner UI sẵn có và Menu-confirm/Start tạo encounter Dormant mới. Test Retry là kiểm tra callback/reset UI hiện có, không giả rằng Subject 017 có attack.
- Nguyên bài C1 continuous route PASS; 16 lượt qua bốn cửa × hai chiều × hai gait và alignment/pause/floor restriction PASS. Watcher native patrol/footsteps, audio prefs, Esc Pause/Settings và Esc-to-Credits/Replay PASS.
- **Tuyến critical gốc: 160 live steps PASS, 165,35 s**, gồm optional Floor3 round-trip, Watcher Chase/Search và completion. Bằng chứng hồi quy cũ đã khôi phục đúng byte; kết quả mới lưu riêng trong `Validation/Prompt10C2D/RegressionEvidence/`.

Lượt live đầu có **FAIL Search đạt 0 điểm** do tái dùng standoff khi chọn offset; đã tách cách chọn điểm Search và chạy lại PASS. Một discovery trả 0 test và một lượt preflight bị API `GetInstanceID` của Unity 6.5 chặn **không tính PASS**; test identity đã sửa. Không nới assertion/dung sai để đạt kết quả.

## Speed QA và hiệu năng

Hai prefab variant **riêng**, chỉ thử FastCrawl; source clips/scale/model/agent và baseline không đổi. Mỗi variant chạy liên tục qua đủ phòng/cửa, cả entry/exit, bao gồm quay và bò lùi. Không chứng nhận scaled Crawl hoặc tốc độ chưa thử.

| Variant / tuyến | Peak m/s | Chặng | Penetration m | Contact slip/root travel* | Motor TB / đỉnh ms |
|---|---:|---:|---:|---:|---:|
| Scale1_5_Forward | 0.800013 | 17/17 | 0.00000 | 0.632% | 0.590 / 12.116 |
| Scale2_0_Reverse | 1.066675 | 17/17 | 0.00000 | 0.795% | 0.639 / 17.076 |

**Maximum tested: scale 2×, FastCrawl khoảng 1,066667 m/s**, chỉ trong điều kiện QA trên; **không áp dụng vào gameplay** và không suy diễn thành tốc độ chase. Phase vẫn theo signed displacement/stride 0,72 m. *Contact ratio đo Hand.L/Foot.R trong stance chuyển động, loại blend/quay; không phải chứng nhận độ tự nhiên của pivot.*

Live baseline: motor **0.450 ms TB / 27.026 ms đỉnh**, encounter AI **0.006 / 16.779 ms**. Từ CSV, đợt planning liên tục dài nhất khoảng **11.80 giây game**, tổng planning baseline khoảng **50,02 s** trong full route. Đây là độ trễ nhìn thấy được dù không deadlock; cần xử lý caching/budget khi làm chase sau này. QA render tạm 320×180 đã khôi phục; số đo Editor CPU, **không chứng nhận 60 FPS/Windows**.

## Bảo toàn, attribution và tệp

Audit **6.337 tệp gốc**: **6.333 nguyên byte**, bốn tệp đổi đúng phạm vi: `HospitalLevel.unity`, `Subject017Floor3Motor.cs`, `EndingCredits.json`, `EchoEndingSequence.cs` (font credits 23→22 để thêm attribution). Trong **4.319 YAML document cũ** của scene, chỉ danh sách SceneRoots đổi; thêm năm document cho root/transform/trigger/noise/encounter. Hospital geometry/colliders cũ, model/rig/material/clip, Watcher/NavMesh, 30 circuits, progression, audio, Pause và ending ownership/timeline giữ nguyên. Editor setting do test tool thay tạm cũng đã khôi phục.

Credit giữ nguyên ba thành viên và CC0 audio, thêm **Lesser Cyclops Variant Rig — DM-913 — CC BY 4.0 (adapted)** cùng URL nguồn/giấy phép; chi tiết thay đổi trong `SUBJECT017_ATTRIBUTION.md`. Native layout **430,21/440** units ở font 22: không clipped. Không thêm audio manager/listener hay cue riêng; mix/SFX preferences hiện có được giữ nguyên.

Tệp thêm: `Scripts/AI/Subject017Encounter.cs`, `Subject017PlayerNoise.cs`, `Subject017SafeRoute.cs`; `Editor/Subject017EncounterAuthoring10C2D.cs`; ba test file `Subject017Encounter10C2DEditTests.cs`, `Subject017Encounter10C2DPlayTests.cs`, `Subject017Speed10C2DPlayTests.cs`; `Prefabs/Characters/Subject017_SpeedQA_1_5.prefab`, `Subject017_SpeedQA_2_0.prefab`; attribution/report/evidence. Actor QA/prefab và test cũ được giữ.

Checkpoint: `Checkpoints/Prompt10C2D_20261028_195156`; `BeforeEncounter.zip` SHA-256 `7351d865dd30b0fc5a3dc61d024dee236dadff35ed81b6d04e3a8e062a481652`, CRC đã kiểm tra; có manifest và backup evidence bổ sung. Xem `PreservationAudit.json`, các job JSON, `LiveResult.txt`, `DynamicNoise.txt`, `StateTransitions.txt`, `SpeedQA/Results.json`, `PlanningTiming.json` trong thư mục Validation/Prompt10C2D.

## Giới hạn còn lại

- Chỉ chứng nhận các tuyến/nguồn âm và sampling đã thử, không mọi target/pose. Proxy world cache dựa trên collider tĩnh; tình huống collider động phức tạp cần kiểm tra thêm.
- Planning có thể giữ lâu; lúc target không có stance/path an toàn, AI dừng có chẩn đoán thay vì xuyên vật cản. Pivot/bò lùi và chất lượng model vẫn cần duyệt trực tiếp.
- Chưa vision, chase, attack/caught, damage hoặc sound cue riêng của Subject 017. Đây là enemy **không gây sát thương** đúng phạm vi 10C.2D, không phải full hunting AI.
- Không build Windows, không sửa FinalSubmission; executable hiện có chưa chứa cập nhật này.

## Chốt báo cáo 04/11/2026

Đã đối chiếu SHA-256 của bốn tệp gốc thay đổi với audit sau kiểm thử: khớp cả bốn. Các job JSON gốc đều succeeded, không có test failed trong năm job chốt. Phiên hiện tại không có Unity đang chạy và MCP tại localhost:8080 chưa kết nối; **không chạy lại compile/Console/PlayMode hôm nay**. PASS ở trên dựa trên lượt native đã lưu ngày 28/10, không phải một lượt chạy mới. Báo cáo được lưu trực tiếp trên đĩa; Unity sẽ import tài liệu khi mở lại dự án.
