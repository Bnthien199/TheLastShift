# PROMPT 10C.2E.1 — Chase, escape và safe retargeting

Chốt 05/11/2026; native PlayMode chạy 04/11, EditMode cuối 05/11. **Tổng thể PARTIAL**, giữ Chase trong tập đích an toàn có giới hạn. Không Attack/Damage/GameOver mới; không Windows build/packaging.

## Trạng thái

| Hạng mục | Kết quả |
|---|---|
| DETECTION | PASS trong các ca đã thử |
| CHASE | PARTIAL: lane giữa corridor và staging trong phòng |
| ESCAPE | PASS trong ca native |
| NAVIGATION SAFETY | PASS trong các sample/route đã thử |
| REGRESSION | PASS focused; lưu cả lỗi timing lượt đầu |
| PERFORMANCE | PARTIAL: vẫn còn CPU spike |

## Hành vi và thay đổi

Dormant → Reveal một lần → Patrol; tiếng động → Investigate; sight được xác nhận → Chase; mất evidence → Search → Return → Patrol. Giữ walking **5 m**, sprint **11 m**, stationary không tạo movement noise; occlusion nhân **0,45**, kiểm tra complete NavMesh path/path length. Vision dùng Head_30, raycast thật, range **5,5 m**, FOV **140°**, sample **0,15 s**, xác nhận **0,3 s**. Không đọc vị trí player để đuổi khi thiếu sight/noise hợp lệ.

Chase chỉ cập nhật tối đa một lần/**2 s**, khi nguồn đã dịch ít nhất **1,25 m**; mất evidence **6 s**, planning liên tục quá **5 s** chuyển Search an toàn. Không tăng node cap/timeout motor. Giữ portal approach/exit, animation hold, agent sở hữu displacement, revalidate cache và swept proxy. Motor chỉ ngắt lệnh tại pose/waypoint an toàn; crossing/quay đang commit được hoàn tất. Cache D2 được dùng ở scale 1–2, vẫn kiểm tra geometry/profile và từng segment.

Sau lỗi đích sát tường, Chase chọn **x theo lattice 0,1 m, z=-0,3 m** trong Corridor03; phòng chọn staging door-side, riêng 303 có thêm pose sâu z=9. Kết nối vẫn phải qua planner/clearance gốc, không coi anchor là chứng nhận mọi đường vào. Noise sau một Chase cũng dùng tập đích này. Search sau Chase đi đến điểm an toàn gần evidence cuối, chờ **8 s** rồi Return; không thử các offset sát tường. Search noise-only trước Chase giữ hành vi cũ. Đích bị từ chối dừng/tìm kiếm tại pose an toàn, có giới hạn recovery và báo NavigationFault nếu không phục hồi được.

Chase config riêng **2×**, đạt **1.066675 m/s**; Patrol/Return và prefab vẫn scale **1**, FastCrawl **0,533 m/s**. Không thể chạy nhanh hơn player walk/sprint 3/5 m/s. Không đổi model/rig/clips/scale. Trong 1590 contact samples thẳng, ngoài blend/turn, tỉ lệ dịch contact/root khoảng **1.04%**; đây là chỉ số QA, chưa thay thế duyệt hình ảnh của người dùng.

## Kiểm thử thực tế và lỗi được giữ lại

- Chốt **5/5 native PlayMode PASS**: occlusion → sight-confirmed Chase; player đổi hướng, 303 → corridor → 302, safe crossing/retarget; mất dấu/quiet position ổn định → Search/Return/Patrol; Pause đóng băng root/bone/timer; Menu/new game và Retry reset Dormant. Hai test Esc InputSystem thực vẫn PASS cho ending Skip và Pause/Settings/Inventory. Retry dùng UI GameOver sẵn có như một kiểm tra reset riêng, không phải Subject 017 bắt player.
- Native so sánh CC.Move 3/5 m/s ở cùng vị trí có vật cản: walking không nghe, sprint gây Investigate, không Chase chỉ vì noise. Không teleport player, không inject inventory/state trong kiểm tra encounter.
- Chase cuối: **5,028** baked-skin checks, **2** completed portal crossings, **0** penetration được phát hiện / **0** NavigationFault trong test; ngưỡng giữ **0,00001 m**, sampling 60 Hz. Agent di chuyển thật; root delta phải dưới 0,02 m/frame. Không phải chứng nhận mọi triangle/phase/đích tùy ý.
- Bộ hồi quy trước lần chốt: bốn cửa hai chiều ở Crawl/FastCrawl; tuyến xuôi/ngược **34 legs**, **34,700** skin checks; cache miss, geometry invalidation/recovery, blocked target, Pause và Floor 2 rejection. Motor không đổi sau bộ này. Patrol đủ bốn phòng sau physical entry/reveal rồi player đi xuống cầu thang PASS; không activation khi ở tầng 1/2.
- **9/9 EditMode cuối PASS**: original proxy equivalence, recorded head-wall blocker bị reject, waypoint certificates/round-trip/original planner, separate NavMesh, source scale và speed variants. **Critical route 160 bước live PASS** ở lượt chạy riêng: Watcher Chase/Search/Patrol và ending Completion, không inject progression. Không chạy lại toàn bộ project suite.
- Không che lỗi: pilot đầu PASS, nhưng batch sau **14/16** không báo failure, hai lỗi là A* **32.000 node** tại root (2,5;8,005;0), goal (-3,6;8,005;-1,6), và timeout chờ Watcher tuần tra x<-11. Bản chỉ dùng portal anchors tiếp theo **5/6**, Chase đứng tại (10,5;8,005;-1,3). Đã thay bằng lane giữa như trên; test giữ nguyên assertion/tolerance. Critical chạy riêng PASS **không đổi timeout/assertion/Watcher**; điều kiện chờ vị trí tuần tra vẫn có tính timing/flaky, chưa quy kết lỗi gameplay. Các raw job và checkpoint bằng chứng thất bại được lưu.

## Hiệu năng thực đo

Bộ ba **mean / p95 / max**, nearest-rank; CPU Stopwatch quanh motor Tick, không gồm BakeMesh QA/render.

| Chỉ số | Kết quả |
|---|---:|
| Motor/update trong encounter, ms (3691 samples) | 0.091 / 0.049 / 12.144 |
| Lệnh motor bắt đầu trong Chase → root movement, s (8 samples) | 0.450 / 0.550 / 0.550 |
| Mọi lệnh motor trong encounter → movement, s | 0.710 / 2.533 / 2.533 |
| Khoảng target update thật, s | 9.480 / 29.250 / 29.250 |
| Frame wall-time gồm test/BakeMesh/render Editor, ms | 6.737 / 7.816 / 25.102 |

Latency trên tính từ motor Preparing, **chưa gồm thời gian đích bị hoãn khi đang crossing**; không coi là toàn bộ request-to-new-target latency. Target intervals có cả thời gian mất dấu/Search, min **2.100 s**. Cache hit/miss **1/11**, motor replans **0**, safe stops **5**, 6 target updates, 2 Chase starts / 2 lần mất dấu. Route benchmark có peak **16.896 ms**, cao hơn D2 **15,592 ms**: **chưa sửa/chứng nhận hết spike**, cần Profiler trace riêng. Không chứng nhận 60 FPS hoặc standalone.

## Tệp, bảo toàn và giới hạn

Sửa đúng ba runtime script: `Scripts/AI/Subject017Encounter.cs`, `Scripts/AI/Subject017SafeRoute.cs`, `Scripts/Navigation/Subject017Floor3Motor.cs`. Cập nhật `Tests/EditMode/Subject017Encounter10C2DEditTests.cs` để enum có thêm Chase, vẫn giữ các assertion bảo vệ. Thêm bốn PlayMode test files `Subject017Chase10C2E1PlayTests`, `Subject017Routes10C2E1PlayTests`, `Subject017Doorways10C2E1PlayTests`, `Subject017Critical10C2E1PlayTests`; ba bản regression giữ kiểm tra cũ và chuyển output sang thư mục prompt này.

Checkpoint: `Checkpoints/Prompt10C2E1_20261104/BeforeChase.zip`, **281 tệp**, CRC PASS; SHA-256 `d50455a5daf2f03b81fe23352532d54dabf0a9a221aa2760573fa9b596e5993a`. Audit manifest chỉ bốn tệp cũ trên đổi byte. HospitalLevel, prefab, navigation settings/data, resources/credits, Watcher/UI/audio/progression scripts và ProjectSettings trong manifest giữ nguyên. Không chỉnh original imported model/clips. Scene cuối sạch, 0 missing scripts, một encounter, actor inactive/scale1/speed1, một AudioListener, timeScale1. Lưu assets; không ép save scene không thay đổi.

Evidence: `Documentation/Validation/Prompt10C2E1/` — Summary, ChaseResult, native XML/raw jobs, Routes, Doorways, Critical. Không tạo thêm contact sheet/video; số đo không được trình bày như bằng chứng motion quality bằng mắt.

Giới hạn: chưa chứng minh arbitrary targets hoặc vật cản động xuất hiện giữa segment đã commit; chase dùng lane/staging và stationary Search, chưa pursuit chính xác sát player. Chưa đo đầy đủ latency của deferred targets, chưa có Profiler/standalone certification. Visual acceptance vẫn chờ người dùng. **Chưa sẵn sàng tuyên bố Attack/GameOver production-ready**; cần mở rộng kiểm tra đích/retarget và điều tra CPU spike trước prompt tiếp theo.
