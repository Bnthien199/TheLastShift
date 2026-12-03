# PROMPT 10C.2D.1 — Planning latency

04/11/2026 (Asia/Bangkok). **PARTIAL mục tiêu <2 s; navigation/clearance PASS.** Không Chase/Attack/GameOver mới; không Windows build/packaging.

## Thay đổi và nguyên nhân

Baseline được chạy lại trong Unity 6000.5.6f1, HospitalLevel compile sạch: tuyến xuôi/ngược 34 chặng, NavMeshAgent thật, skin 60 Hz. Các short approach cần hàng nghìn pose; query clearance quét nhiều box dù obstacle không giao bao ngoài, trong khi planner giới hạn 8 node/frame. Nguồn âm off-grid còn có thể làm search không kết thúc trước node cap. Không tăng timeout hoặc nới kiểm tra va chạm.

- `Subject017ClearanceProfile.cs`: broadphase collider tĩnh theo cell 2 m và AABB bao toàn bộ skin-derived boxes; chỉ bỏ collider chắc chắn không giao bao ngoài, giữ nguyên SAT từng box. Bao ngoài có margin số học 0,0001 m mỗi phía; **không đổi padding/SAT collision**. Cache **turn/line** dùng khóa float chính xác, tối đa 32.768 entry/world; bỏ cache pose miss cao. **Heuristic, corridor-lane gốc và mọi quy tắc tạo route đã hoàn nguyên về baseline**; chỉ thêm counter cho planner. Profile/collider không đổi.
- `Subject017Floor3Motor.cs`: chạy lattice incremental với time slice mục tiêu **2 ms**, tối đa **64 work units/update** thay cho 8 node/frame cố định. Một truy vấn atomic/GC hoặc constructor có thể vượt slice; không phải hard CPU cap. Thêm số đo node/cache. Movement authority, portal hold/exit, timeout 180 s và node cap 32.000 giữ nguyên. Tốc độ gameplay vẫn Crawl **0,184615**, FastCrawl **0,533333 m/s**, scale **1**.
- `Subject017SafeRoute.cs`: nguồn âm off-grid `(10,64; 3,45)` có thể không nằm trong bán kính kết nối 0,051 m của lattice 0,1 m, dẫn đến mở hết 32.000 node. Chọn stance lân cận trên lattice, rồi kiểm tra lại NavMesh/zone/normal clearance; **không đổi** tolerance planner, collision hoặc arrival. Native ca đúng nguồn âm này đã đến `(10,6; 3,4)` với 85 node.

## Số đo trước / sau

Các bộ số dưới đây theo thứ tự **trung bình / p95 / tối đa**, p95 nearest-rank. Hai tuyến cùng điều kiện, mỗi actor chỉ initial spawn một lần; không Warp/teleport khi di chuyển. Planning và command→movement đo game time; CPU đo Stopwatch quanh motor Tick, tách khỏi QA BakeMesh và render.

| Chỉ số | Baseline | Tối ưu |
|---|---:|---:|
| Planning, 18 lệnh nội-zone (s) | 5.209 / 11.750 / 11.750 | 1.518 / 4.583 / 4.583 |
| Lệnh→chuyển động đầu tiên, 34 lệnh gồm portal (s) | 3.305 / 12.183 / 12.200 | 1.351 / 4.983 / 5.033 |
| Motor Tick CPU/update (ms) | 0.424 / 2.856 / 38.962 | 0.107 / 0.071 / 2.591 |
| Node mở / replan | 37465 / 0 | 37465 / 0 |

Tổng planning: **ForwardFast: 50.02 → 14.43 s; ReverseFast: 43.75 → 12.88 s**. Cache world: **4,717 hits / 133,353 misses (3.42%)**; hit còn thấp trong một vòng cold, lợi ích chính là broadphase/time-slice. Cache local ghi riêng trong Summary.json. CPU gồm cả moving/hold, nên p95 toàn motor có thể thấp hơn mean khi planning chỉ chiếm ít tick; peak vẫn ghi đầy đủ. Encounter AI CPU native: **0.004 / 0.004 / 2.429 ms**; baseline 10C.2D chỉ có mean ~0,00575 và max 16,779 ms, **không có p95 để so sánh**. Peak motor tái đo có thể khác 27,026 ms lịch sử do biến thiên Editor. Không chứng nhận FPS/standalone.

## Validation

- **7/7 EditMode PASS**: 800 pose đối chiếu broadphase với phép kiểm tra cũ, turn/line lặp lại để kiểm tra cache; recorded head-wall blocker vẫn bị từ chối; prefab/agent/profile/Floor3-only baseline giữ nguyên.
- **13/13 native PlayMode PASS**: tuyến xuôi 303→302→301→304→303 và ngược, 34 chặng; **36,323** skin checks riêng hai tuyến; ngưỡng penetration gốc **0,00001 m** và proxy-containment assertion không đổi. Tất cả cửa 301–304 × hai chiều × Crawl/FastCrawl, alignment holds, không xuống Floor2; regression đúng nguồn âm off-grid.
- Reveal đúng một lần từ player thật; Patrol, walk/sprint hearing, Investigate, Search→Return→Patrol; noise đổi khi điều tra/crossing được hoãn đến điểm an toàn, không bỏ crossing. Pause/Resume, Retry/Menu, đích tường không hợp lệ và Floor2 bị từ chối; không NavigationFault/permanent deadlock trong các ca chạy.
- Watcher native footstep/patrol PASS; nguyên critical route **160 live steps PASS** với kết thúc gốc. Bằng chứng trước giữ nguyên byte, kết quả hồi quy mới lưu riêng.
- Thử nghiệm heuristic/connector gây **unsafe-turn hold/replan exhaustion** tại 302/Return: đã lưu `RejectedConnector/` và rút toàn bộ thay đổi route/heuristic. Bản cache pose + slice 1,25 ms pass gameplay nhưng tăng planning tối đa lên **27,22 s**, nên cũng bị rút (`RejectedPoseCacheSlice/`). Bản cuối bỏ pose memo, thêm rejection bao ngoài bảo thủ và dùng slice 2 ms dựa trên profiling. Lỗi fixture reference đã destroy cũng đã sửa và chạy lại; các lượt fail/ngắt kết nối **không tính PASS**. Không nới collision assertion/tolerance.

## Bảo toàn và giới hạn

Checkpoint `Checkpoints/Prompt10C2D1_20261104/BeforePlanningOptimization.zip`, 262 tệp, CRC PASS. Audit cuối: chỉ **ba script runtime trên** đổi trong 262 tệp cũ; các scene, NavMesh, prefab, script cũ khác và ProjectSettings trong manifest nguyên byte. Không chỉnh model/clip, audio asset, gameplay ngoài Subject017 hoặc lighting. Editor setting tạm do test tool đã khôi phục. Thêm ba test file `Subject017Planning10C2D1EditTests.cs`, `Subject017Planning10C2D1PlayTests.cs`, `Subject017Encounter10C2D1RegressionPlayTests.cs` cùng report/evidence.

Console cuối: **0 error / 0 warning**. HospitalLevel sạch, timeScale=1, đúng một actor được lưu inactive với speedScale=1, **0 missing script**.

Cache dùng world collider/profile tĩnh đã chụp tại spawn, đúng foundation cũ; thay đổi collider động sau spawn cần thiết kế invalidation riêng. Retarget vẫn đợi command/crossing hiện tại hoàn tất, không chứng nhận tức thời cho mọi target. Kết quả chỉ áp dụng các tuyến/pose đã thử, không mọi tình huống. Readiness 10C.2E: conditional; cần xử lý các lệnh còn vượt 2 s trước yêu cầu chase phản ứng nhanh.
