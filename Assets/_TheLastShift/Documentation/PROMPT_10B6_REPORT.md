# PROMPT 10B.6 — Tối ưu hình ảnh toàn bệnh viện

Ngày 27/10/2026. Unity 6000.5.6f1 / URP 17.5. Cảnh: `Assets/_TheLastShift/Scenes/HospitalLevel.unity`.

- **OPTIMIZATION PASS:** đạt dự phòng hình học, giữ chất lượng trong các góc đã kiểm tra; chưa chứng nhận tăng FPS standalone.
- **GAMEPLAY REGRESSION PASS:** 129 EditMode, toàn bộ 28 PlayMode và tuyến chơi native đã chạy.
- **VISUAL QUALITY PENDING USER REVIEW.**
- **SUBJECT 017 READINESS: BLOCKED:** không gian và ngân sách có dự phòng; NavMesh/agent/kích thước model riêng chưa được xác thực.

Không build Windows, đóng gói hoặc tạo Subject 017.

## Baseline thực tế và thay đổi

Đã đọc lại cảnh trước khi sửa. Checkpoint có scene/meta, 4.724 component, 30 circuit, EditorSettings, test gốc và hash tại `Validation/Prompt10B6/Checkpoint/`.

| Chỉ số | Trước | Cuối |
|---|---:|---:|
| GameObjects | 1,560 | 1,560 |
| Components | 4,724 | 4,724 |
| Renderer components | 1,105 | 1,105 |
| Renderer enabled | 787 | 787 |
| Triangle instances enabled | 1,199,909 | 1,127,963 |
| Materials đang dùng | 57 | 57 |
| Textures đang dùng | 67 | 67 |
| Colliders | 551 | 551 |
| Colliders enabled | 544 | 544 |
| Lights | 33 | 33 |
| NavMeshObstacle | 11 | 11 |

Giảm **71.946 triangle instances, tương đương 6,00%**, còn **72.037** dưới trần 1.200.000. Giữ nguyên ngân sách 1.200 renderers. Renderer/material/texture tiết kiệm bằng 0; không tính đồ đã disabled thành tiết kiệm mới.

- **11 tủ drawer:** 26.406 → 21.706 tam giác mỗi instance. Giữ tủ hero chứa escape key của 205.
- **17 sổ nhỏ:** 9.056 → 8.276 tam giác mỗi instance. Hai nhóm tiết kiệm **64.960**.
- Chỉ dùng grid 0,5 mm cho hai model hỗ trợ trên. Sai lệch lớn nhất đo trong world: **tủ 0,461 mm; sổ 0,522 mm**. Đây là tối ưu có sai lệch nhỏ, không gọi là lossless. Giữ UV, normal, tangent, material và collider gốc.
- Bỏ tam giác có diện tích **đúng bằng 0**, compact buffer ở các mesh ống/lan can/fixture/khay và mesh ghép: tiết kiệm thêm **6.986**. Test so sánh mọi tam giác còn lại cùng UV/normal/tangent/color với nguồn.
- Tổng cộng đổi 49 MeshFilter references sang **21 mesh dẫn xuất**. Không sửa mesh/FBX/texture nguồn. Bàn mổ 202, toàn bộ nhóm Isolation 205, thiết bị Experiment 303 và mọi mesh Watcher giữ nguyên.

## Audit và quyết định không áp dụng

`Top20Candidates.csv` ghi đủ 20 vật thể đắt nhất, chi phí, vai trò và quyết định. Baseline: 12 tủ chiếm 316.872 tam giác; 17 sổ chiếm 153.952. Hai wheelchair có 40.252 tam giác/instance và hai laptop 14.448 tam giác/instance được giữ vì mức tiết kiệm ở tolerance nhỏ không đáng đánh đổi chi tiết gần camera. Không thêm LOD khi chưa chứng minh lợi ích.

Không tìm thấy renderer trùng hoàn toàn theo mesh/transform/material hoặc cặp material trùng toàn bộ thuộc tính. Có **256 MeshRenderer disabled**; chúng không đóng góp active triangles nên không xóa để tạo số tiết kiệm giả.

Đã thử chia hai mesh toàn cảnh 06B/09A thành 37 vùng; tiếp tục thử bỏ material slot rỗng. Cả hai vẫn tăng draw calls ở một số góc, nên **đã loại cả hai**. Ví dụ Operating 202: baseline 305 → trial đầu 445 → trial compact 321; bản cuối trở lại 305. Giữ raw profile, CSV và mã thử trong checkpoint; dọn 74 mesh thử không còn dùng. Hai global mesh cũ vẫn là hạn chế culling, cần xử lý riêng sau này.

## Material, texture và collision

Audit 57 material/67 texture đang dùng: không có file texture trùng SHA-256 cần gộp. Các texture có importer được kiểm tra không vượt 2K và bật mipmap; texture builtin được ghi riêng. Có 20 material asset không được renderer enabled của Hospital tham chiếu, nhưng có thể dùng ở scene/prefab/authoring khác nên giữ lại. Không giảm resolution, đổi compression, shader, texture nguồn hoặc bằng chứng giấy phép.

**551 collider giữ nguyên byte.** Đã kiểm tra 542 BoxCollider solid đang bật, không có cặp AABB trùng khít. Không thêm/xóa collider đồ lớn, Rigidbody, MeshCollider hoặc NavMeshObstacle. Đủ 30 circuit, ánh sáng, flashlight, cửa, puzzle, inventory, audio, UI và AI/NavMesh Watcher được bảo toàn.

**1.374/1.374 file bảo vệ khớp SHA-256**, gồm runtime/resources/asset/URP/ProjectSettings. EditorSettings bị TestRunner đổi tạm thời đã phục hồi byte chính xác. Nguồn/giấy phép và hash của 21 mesh ở `AssetSources.md`, `OptimizationAssetManifest.csv`; không tải tài sản hoặc package mới.

## Hiệu năng đã đo

**Editor PlayMode**, RTX 4050 Laptop / D3D12, Ryzen 7 7735HS, GameView **1366×768**. Mỗi góc có 45 frame warmup và 120 mẫu; sáu góc, 720 mẫu mỗi phase. Camera/power/resolution matched; player vẫn ở Reception, Watcher Dormant. Power flag được đặt rõ ràng chỉ phục vụ profiling, không tính là test generator. Không đo Windows standalone.

| Góc | CPU frame ms B→A | GPU frame ms B→A | Editor draw calls B→A | Editor submitted triangles B→A |
|---|---:|---:|---:|---:|
| Reception101 | 5.475 → 5.127 | 0.901 → 0.896 | 226 → 226 | 407,460 → 380,428 |
| Operating202 | 5.279 → 5.084 | 1.026 → 1.028 | 305 → 305 | 458,442 → 430,242 |
| Isolation205 | 5.322 → 5.170 | 0.758 → 0.784 | 161 → 161 | 139,906 → 139,906 |
| Experiment303 | 5.467 → 5.514 | 0.869 → 0.874 | 378 → 378 | 248,410 → 247,546 |
| Corridor02 | 6.204 → 5.916 | 1.493 → 1.467 | 1,843 → 1,843 | 1,579,530 → 1,495,550 |
| Corridor03 | 5.969 → 5.724 | 1.230 → 1.202 | 1,273 → 1,273 | 993,696 → 936,028 |

Bản cuối không tăng draw calls; submissions giảm ở nhiều góc. GPU frame time gần baseline, chưa chứng minh tăng tốc đáng kể. CPU median có dao động Editor; **không chứng nhận 60 FPS**. UnityStats là counter của Editor/render pipeline, có thể gồm nhiều pass/camera, không phải số tam giác duy nhất nhìn thấy sau occlusion.

Unity allocated memory trong Editor khoảng **944 → 948 MiB**, chịu ảnh hưởng cache/asset được load; không tuyên bố giảm RAM/VRAM standalone. CPU main thread, static batches, GC memory và từng mẫu nằm trong `PerformanceSummary.csv`, `MemorySummary.txt`, `Before_PerformanceSamples.csv`, `After_PerformanceSamples.csv`. Các trial bị loại được giữ riêng.

## Kiểm thử và Esc ending

- **129/129 EditMode PASS**, 16.47 giây: 8 bài tối ưu mới cùng inventory/interactions/puzzles/doors/UI/Watcher/audio preferences. Không chạy toàn bộ EditMode lịch sử có các snapshot pre-art không còn áp dụng; không báo chúng PASS.
- Lượt PlayMode đầu **27/28**. Bài traversal cũ nhắm `(4.2,8,5)` nằm trong ghế 302 đã có từ 10B.5; player dừng x=3,38 đúng collider. Cập nhật waypoint 302 sang x=3,2 và đường 303 qua trục trống x=10,5/z=9. Giữ mọi assertion/timeout, thêm bảy probe vật lý, không sửa cảnh để vượt test.
- **Toàn bộ 28/28 PlayMode PASS ở lượt cuối**, 246.18 giây. Gồm GameOver/Retry, Pause/Settings/persistence, audio/mix/lifecycle, ending/Skip/Replay/Menu/Start và traversal.
- Native trong suite: **160/160 bước PASS**, 165,12 giây. Bảy probe CharacterController cùng thông số player bị chặn thật tại giường 303, console 302, bàn 301, hai kệ 304, cart 303, tủ utility; clone Untagged đã được hủy. Player thật đi qua ba tầng và đủ 301–304, giữ inventory/flags của nhánh optional, bật generator thật và kiểm 30 circuit, clue 1408 → Watcher Chase/Search/Patrol → keypad/console/205/escape key → Completion. Một AudioListener; horror cue 0–2 đúng một lần. Không teleport player/warp AI/inject đồ hoặc flags để vượt tuyến.
- Test traversal cũ tự ghi đè hai log live tại Prompt10A trong lượt thất bại đầu; bản fail đã lưu `LegacyTraversal_FirstFailure_*`. Đã chuyển output fixture sang `Prompt10B6/TraversalRegression` để tránh tiếp tục ghi lịch sử.
- **Test Esc gốc PASS** ở lượt tái hiện và hai lượt suite hiện tại; file `Ending07CPlayTests.cs` **byte-identical**. Hai test mới gửi event InputSystem thật, kiểm callback=1, Credits/Completion/timeScale=0, cùng ưu tiên Esc qua Pause/Settings/Inventory.
- **Chưa chốt nguyên nhân chính xác của lỗi Esc 10B.5.** Phép dò tự thêm với kỳ vọng focus chặn phím đã nhận event, nên thất bại ở giả thuyết đó; XML/source probe giữ trong evidence và đã loại probe không hợp lệ khỏi suite. Không dùng nó để kết luận bug sản phẩm. Hiện không tái hiện lỗi ending và chưa có bằng chứng để đổi production input. Không sửa UIStateManager/EchoEndingSequence hoặc giảm assertion gốc.

Console sau QA: **0 error / 0 warning**. Cảnh đã lưu, EditMode, không dirty, timeScale=1; không missing script/broken prefab.

## Subject 017 và hình ảnh

Marker 303 `(10.5,8.3,9)`, marker archive, vùng reveal, cửa, hành lang và thang giữ nguyên; đã kiểm capsule và tuyến chơi thật. Năm điểm tầng 3 không có collider chặn capsule player nhưng **không có NavMesh gốc trong radius 0,3 m**. NavMesh Watcher cao nhất y=4,97, dưới tầng 3 y=8; tuyến hiện tại không đưa Watcher lên tầng 3.

**BLOCKED cho sign-off Subject 017:** cần model/kích thước crawling, agent type và NavMeshSurface/geometry collection riêng; sau đó kiểm radius/height/step/slope, avoidance, cửa và spawn/patrol/chase bằng chính monster. Nên ưu tiên collider đơn giản cho bước bake sau và bảo toàn NavMesh Watcher. Chưa tạo hoặc rebake trong prompt này. Dự phòng 72.037 tam giác không chứng nhận đủ CPU/AI/GPU cho monster chưa tồn tại.

Hai contact sheet dùng 20 ảnh core **1920×1080**, matched camera, actual Power ON; chỉ thu nhỏ/ghép, không chỉnh sáng/màu hoặc thêm đèn. Ảnh native phụ có kích thước thật riêng trong manifest. Isolation 205, Experiment 303, hai corridor, fixture và detail control khớp pixel trong phép so; cận cảnh tủ có 0,00323% pixel delta>3/255, sổ 0,00993%. Điều này chỉ chứng minh các góc đã chụp, **không thay thế người dùng duyệt mọi góc**. Không tuyên bố chất lượng art đã được chấp nhận hay các phòng thiếu thiết bị của 10B.5 đã hoàn thiện.

Tệp chính thay đổi: `HospitalLevel.unity`; mới `Art/Prompt10B6/Meshes/**`, `Editor/VisualOptimization10B6.cs`, hai file test tối ưu/input mới; sửa riêng fixture `Tests/PlayMode/Floor03TraversalTests.cs`; báo cáo và `Validation/Prompt10B6/**`. Không sửa production gameplay code, build settings hoặc Windows build/package.
