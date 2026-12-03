# PROMPT 10C.2D.2 — Fast response navigation

04/11/2026. **RESPONSE / SAFETY PASS; CPU PEAK PARTIAL.** Không Chase/Attack/GameOver mới, không Windows build/packaging.

## Nguyên nhân và thay đổi

Đo native riêng 301/302/304 xác nhận delay chủ yếu ở A* sinh route/quay đầu, không phải locomotion hoặc portal alignment. Giữ nguyên tốc độ, stride, animation hold và planner C1. Sinh **11 template (~22 KB) trong Editor bằng chính planner gốc**: ba room-side approaches và tám corridor connections đã có trong tuyến xuôi/ngược. EditMode đối chiếu lại **từng waypoint/yaw bằng chính xác giá trị gốc**, cùng JSON round-trip.

`Subject017VerifiedRoutes.cs` + `Resources/Subject017VerifiedRoutes.json` mới; sửa `Subject017Floor3Motor.cs` và `Subject017ClearanceProfile.cs`. Cache chỉ khớp origin gần cùng pose, heading/goal/zone/agent type, scale 1 và narrow locomotion. Chứng chỉ profile SHA-256 và snapshot bounds collider chính xác được kiểm tra; geometry đổi thì rebuild proxy world và từ chối cache. Trước khi đi, revalidate incremental mọi turn/line bằng original swept-envelope, NavMesh raycast và normal-pose clearance, budget giữ **2 ms / max64 units**. Agent tiếp tục sở hữu displacement; portal/hold không đi qua cache. Lỗi cache quay về A* gốc, không retry cache gây loop.

## Latency và CPU

Đơn vị thời gian game, 60 Hz native QA; bộ ba số **trung bình / p95 / max** (nearest-rank). CPU Stopwatch quanh motor Tick, không gồm BakeMesh QA/render.

| Chỉ số | 10C.2D.1 | 10C.2D.2 |
|---|---:|---:|
| Planning 18 lệnh nội-zone, s | 1.518 / 4.583 / 4.583 | 0.024 / 0.067 / 0.067 |
| Command→root movement 34 lệnh, s | 1.351 / 4.983 / 5.033 | 0.555 / 0.983 / 0.983 |
| Motor CPU/update, ms | 0.107 / 0.071 / 2.591 | 0.042 / 0.051 / 15.592 |

| Ca chậm | Planning trước→sau, s | Command→movement trước→sau, s | Prepare / turn trước movement sau, s |
|---|---:|---:|---:|
| 301_Approach | 4.550 → 0.017 | 4.983 → 0.450 | 0.333 / 0.000 |
| 302_Approach | 4.000 → 0.017 | 4.417 → 0.433 | 0.317 / 0.000 |
| 304_Approach | 2.117 → 0.017 | 2.667 → 0.567 | 0.317 / 0.117 |

Locomotion time của ba ca riêng giữ nguyên trong sai số sampling; alignment=0 vì đây là within-room approach, không crossing. Cache accepted **14** lần / **4** key miss, **0** rejection trên hai tuyến. Không runtime A* precomputation: load data trước scene khoảng **2,47 ms**, rồi revalidate. Motor mean/p95 giảm, nhưng peak benchmark **15.592 ms**, live **9.044 ms**, cao hơn baseline: **chưa đạt chứng nhận không spike**, chưa quy kết nguyên nhân nếu thiếu Profiler trace. Không chứng nhận FPS/standalone.

## Kiểm thử và bảo toàn

- **9/9 EditMode, 15/15 native PlayMode PASS**. Hai tuyến 303→302→301→304→303 và ngược hoàn tất, **34,700** skin checks riêng tuyến liên tục; giữ ngưỡng **0,00001 m**, không Warp/Transform travel sau initial QA spawn.
- Crawl/FastCrawl qua cả bốn cửa hai chiều; noise player thật, deferred crossing, Reveal/Patrol/Investigate/Search/Return, Pause/Resume và Retry/Menu PASS. Vật cản tạm làm destination không an toàn: cache bị từ chối, root giữ nguyên; gỡ probe, recover và agent hoàn tất route, không nới clearance. Probe không lưu vào scene.
- Watcher smoke và critical route **160 bước live PASS**, ending/credits giữ nguyên. Không NavigationFault/indefinite hold hoặc penetration trong các ca bình thường; blocked-state trong ca probe là kết quả an toàn có chủ đích.
- Pilot đầu lỗi waypoint JSON thiếu Serializable đã dừng, sửa DTO và guard fail-closed; một lượt MCP mất callback/init-timeout không tính PASS. Các lượt chốt ở trên chạy lại sau sửa.

Checkpoint `Checkpoints/Prompt10C2D2_20261104/BeforeFastResponse.zip`, CRC PASS. Audit 271 tệp cũ: chỉ hai script trên thay đổi, scene/NavMesh/prefab/Script/UI/progression/ProjectSettings trong manifest giữ nguyên byte. Bằng chứng cũ được khôi phục, kết quả mới nằm riêng Prompt10C2D2. Thêm ba test files; không sửa test/threshold cũ.

## Giới hạn trước Chase

Kết quả áp dụng tập command tĩnh đã thử, không mọi noise target. Miss cache vẫn dùng A* incremental; retarget đang crossing vẫn đợi exit an toàn. Snapshot được kiểm tra lúc lookup, cuối revalidation và đầu turn/path leg; chưa chứng nhận vật cản di động xuất hiện giữa một translation/turn đã commit. Chase còn cần profiling peak CPU, kiểm thử arbitrary targets, retarget tần suất cao, dynamic obstacles và tốc độ/animation riêng. Không suy diễn thành hunting AI PASS.
