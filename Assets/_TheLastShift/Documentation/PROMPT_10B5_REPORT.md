# PROMPT 10B.5 — Tầng 3: nội thất nghiên cứu và va chạm

27/10/2026 — Unity 6000.5.6f1 / URP 17.5. Scene `Assets/_TheLastShift/Scenes/HospitalLevel.unity`.

**PARTIAL. VISUAL ACCEPTANCE PENDING USER REVIEW.** Kiểm tra art/collision/bảo toàn scene PASS trong phạm vi đã chạy; chưa hoàn tất toàn bộ facility art. Một bài PlayMode Esc ending thất bại cả lần chạy lại, nên không ghi TECHNICAL/FULL REGRESSION PASS. Không build Windows, đóng gói hoặc triển khai Subject017. Tầng 2 10B.4 được giữ nguyên, vẫn chưa suy ra người dùng đã chấp nhận art.

## Đã thay đổi

- **303 ưu tiên:** bỏ phần nhìn bệ cube trống; giường chi tiết từ kit hiện có với khung, bánh, lan can, nệm/gối, hai đai và khóa giữ. Cart + monitor, IV, bình oxygen; đường conduit/cáp sát tường, tài liệu trên cart, nhãn `ECHO-017 / RESTRAINT TEST / RESTRICTED`. Giường đặt lệch tại `(12.5,8,6.5)`, vùng marker `(10.5,8.3,9)` và trục x=10.5 tới cửa để trống. Đây là giường thí nghiệm được tái sử dụng, **chưa có buồng containment kín, máy gây mê hoặc research instrument chuyên dụng thật**.
- **302:** thay console cube bằng bàn CC0 có UV/PBR, hai monitor hướng về người vận hành rồi nhìn qua kính sang 303, bàn phím/ghi chép và ghế School Chair CC0. Giữ nguyên pane, sill/header và tầm nhìn; không đặt máy vào ô cửa. Trước đó thử bench, sau đã thay ghế. Chưa có bộ console công nghiệp chuyên dụng, nhiều trạm hoặc tủ điều khiển phụ. Ghế tối ưu cần duyệt cận cảnh.
- **301:** giữ bố trí bàn hiện có, dùng derivative giảm chi phí chỉ ở tầng 3; thêm monitor, giá sáu ống mẫu và tài liệu. **Chưa đủ lab hoàn chỉnh**: không có microscope/analyzer/stool hoặc dãy bench chuyên dụng phù hợp đã nhập; không gọi trạm mẫu này là thiết bị phân tích thật.
- **304:** thay hai khối cube lưu trữ bằng hai kệ kim loại có chân, tầng và giằng; tám hộp hồ sơ. Lối giữa và `EchoArchiveKeyItem_304` thông thoáng. Chưa có review workstation, tủ khóa và bộ folder/sign phân loại hoàn chỉnh; mật độ archive còn vừa phải.
- **Corridor03:** tủ điện trong utility recess, giữ ống/grille/biển cũ. Trục đi chính không có solid mới. Chưa thêm cart hoặc emergency equipment mới ở hành lang.

Không có tải/import model ngoài mới. Nguồn/creator/license và dẫn xuất xem `Validation/Prompt10B5/AssetSources.md`, `AssetManifest.csv`, `MeshOptimization.csv`. Texture cũ chia sẻ, không nhân bản bộ texture; chỉ thêm một atlas glyph cảnh báo và material URP/Lit alpha-cutout. Không dùng Cube GameObject làm hero furniture mới.

Cảnh báo native ban đầu Observation302_Refined has more materials (7) than submeshes (6) đã được sửa bằng bỏ slot material rỗng cuối; helper ghép mesh cũng bỏ submesh rỗng. Sau đó chạy lại **14/14 focused EditMode PASS**, gồm 7 bài art mới và 7 bài power/flight/desk; XML EditMode_Final14.xml. Không đổi hình học/collision sau tuyến native 207 bước.

## Collision và bảo toàn

- **5 BoxCollider mới:** cart, oxygen, IV ở 303; ghế 302; tủ utility. **4 collider cũ được fit lại**: bệ 303 chuyển envelope tới giường, console 302, hai storage 304 tới kệ. Giữ root/transform/marker cũ; không chồng thêm collider vào cùng đồ.
- Không thêm Rigidbody, MeshCollider, NavMeshObstacle, gameplay script, Canvas, EventSystem, AudioListener hoặc Light. Không sửa WatcherAI, NavMesh đã bake, physics settings, gameplay, Floor1/2, audio, flashlight, puzzles, ending/credits hoặc Windows builds.
- Đối chiếu **4.700 component gốc** theo GlobalObjectId: không xóa/reparent; chỉ whitelist bốn proxy renderer/collider, mesh bàn 301 và child list Floor03. Các transform khác, 30 circuit và toàn bộ component hệ thống giữ nguyên. **1322/1322 file bảo vệ khớp SHA-256** sau QA; bao gồm source/runtime/resources/asset cũ/ProjectSettings. TestRunner tạm đổi EditorSettings được phục hồi từ checkpoint byte chính xác.

## Chi phí render

| Chỉ số | Trước | Sau |
|---|---:|---:|
| GameObjects | 1,553 | 1,560 |
| Renderer components | 1,099 | 1,105 |
| Renderer đang bật | 785 | 787 |
| Triangle instances đang render | 1,189,551 | 1,199,909 |
| Materials dùng bởi renderer bật | 57 | 57 |
| Textures đang tham chiếu | 66 | 67 |
| Colliders | 546 | 551 |
| Colliders đang bật | 539 | 544 |
| NavMeshObstacle | 11 | 11 |
| Lights | 33 | 33 |
| Texture memory ước lượng trong Editor (byte) | 157,404,025 | 159,087,045 |

Ngân sách **1.200.000 triangles / 1.200 renderers** giữ nguyên; còn **91 triangles**. Ngân sách wing 180 objects / 140 renderers cũng giữ nguyên. Bản nháp đầu 1.200.415 triangles bị guard chặn lưu; đã giảm hộp lặp thay vì tăng trần hoặc xóa art tầng dưới. Mesh ghép riêng theo từng phòng, shared materials, shadow-off như scene cũ; không ghép cả tầng. Số Renderer không đồng nghĩa số draw calls. Không đo standalone frame time, không chứng nhận 60 FPS. Vertex clustering có thể làm giảm chi tiết rất nhỏ; số dịch chuyển tối đa ghi thật trong CSV.

## Kiểm tra thực tế

- Compile thành công, không sửa runtime code để chữa lỗi ngoài art.
- **EditMode 128/128 PASS**, 17.31s: 7 bài mới bảo toàn component, collider, ngân sách toàn cảnh/wing, cửa/corridor/marker, pane/thang, UV/material/layers, missing scripts; cùng inventory/interactions/puzzles/doors/Watcher/audio preferences/UI. XML `EditModeResults.xml`.
- **PlayMode 10/11 PASS, 1 FAIL**, 27.42s. Pause/Resume, freeze Watcher, overlay, settings/persistence, menu confirmation, GameOver ownership, ending phases/Skip button/Replay/Menu/Start đều PASS. **`EscapeInputSkipsToCreditsWithoutResumingGameplay` FAIL**: simulated Esc vẫn ở Revelation; chạy riêng lần nữa 0/1 PASS, 1 FAIL dù đã focus GameView trước chạy. Chưa chứng minh đây là lỗi bàn phím thật hay giới hạn focus/input automation; không đổi test/runtime để che lỗi. Hai XML giữ nguyên: `PlayMode_FirstRun.xml`, `PlayMode_EscapeRetry.xml`. Esc-to-Credits qua bàn phím thật cần kiểm tra thêm.
- **Native Unity PlayMode:** `RESULT PASS 207 live steps; seconds=192.0359`. 7/7 isolated CharacterController probe cùng thông số player thực tế va vào giường 303, console 302, bàn 301, hai kệ 304, cart 303 và tủ utility. Bốn mặt của 10 box shapes có raycast; player thật cũng được đẩy vào giường 303 và bị chặn.
- Tuyến player thật: nhặt vật phẩm, fuse/generator ở tầng 1; quan sát 30 circuit OFF/ON; leo thang 1→2→3, đi vào đủ 301–304/vùng reveal, quay lại giữ inventory/flags và Watcher dormant; tiếp tục clue1408→Watcher Chase/Search/Patrol→keypad→console→205/key/photograph017→main exit/Completion. Sáu patrol link Watcher gốc PathComplete. Không teleport player hoặc warp AI/inject inventory/flags để qua tuyến. Các probe vật lý tạm là clone Untagged, đã hủy, không kích hoạt nội dung.
- Không chạy toàn bộ suite lịch sử: các bài snapshot từ 10B.2/10B.3B/10B.4 yêu cầu Floor03 byte-identical vốn không còn áp dụng cho art pass mới; không sửa hay che các assertion cũ. Bảo vệ hiện tại dựa checkpoint ngay trước 10B.5 và test mới. Không báo PASS cho bài chưa chạy.

Console phiên native smoke cuối sau sửa material: **0 error / 0 warning**, một AudioListener; evidence ConsoleAfterFinalSmoke.json.txt, FinalNativeSmoke.txt. Không còn tái hiện cảnh báo material dư hoặc warning NavMesh trong phiên ngắn này; không suy ra đã sửa triệt để warning khởi tạo lịch sử. Kết thúc ở HospitalLevel đã lưu, EditMode, scene không dirty, timeScale=1; missing scripts/broken prefabs=0.

## Ảnh và giới hạn

20 ảnh core Unity **1920×1080**, Before/After cùng camera và ánh sáng Power ON hiện có; không diagnostic light, không đổi exposure hoặc sửa sáng/màu. Hai contact sheets chỉ thu nhỏ/ghép và thêm caption, từng tile đối chiếu pixel với ảnh nguồn. Extra native GameView có kích thước thật riêng trong `ScreenshotManifest.csv`, không gọi tất cả là 1080p. Hai sheet: `ContactSheet_01_Floor3_Overviews.png`, `ContactSheet_02_Floor3_Details.png`.

Ánh sáng hiện có vẫn rất tối ở góc/phần thiết bị sát tường; chưa tự ý nâng đèn hay hậu kỳ để làm đẹp evidence. Chất lượng và mật độ chưa đạt toàn bộ yêu cầu facility hoàn chỉnh, đặc biệt instrument chuyên dụng/containment 303, lab 301 và archive dense. Chờ người dùng đánh giá ảnh; không suy ra art PASS từ test.

Subject017: marker/reveal space, hành lang, cửa và đường ra đã kiểm clearance cho player; **chưa có NavMesh/agent/crawl/chase Subject017 và chưa kiểm navigation quái vật**. Ngân sách hình học gần hết, cần kế hoạch tối ưu/LOD hoặc quyết định ngân sách riêng trước khi thêm model quái vật; không thể gọi sẵn sàng tích hợp trọn vẹn.

## Tệp chính

- `Scenes/HospitalLevel.unity`.
- Mới: `Editor/Floor03Research10B5.cs`, `Tests/EditMode/Floor03Research10B5Tests.cs`, `Art/Prompt10B5/**`, `Documentation/Validation/Prompt10B5/**`, báo cáo này.
- Không sửa bài test cũ, production gameplay code, build settings hoặc package cuối.
