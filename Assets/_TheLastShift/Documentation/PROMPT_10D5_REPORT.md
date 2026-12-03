# PROMPT 10D.5 — Cinematic hospital interiors

06/11/2026, Unity 6000.5.6f1 / URP 17.5. Scene cuối `Assets/_TheLastShift/Scenes/HospitalLevel.unity`. Không build Windows hoặc đóng gói.

| Phạm vi | Kết quả |
|---|---|
| 301 | Đã thay đổi hình khối lớn, chờ duyệt art |
| 302 | Đã dựng trạm quan sát nhiều màn hình và khung cửa, chờ duyệt art |
| 204 | Đã nâng cấp cụm console/thiết bị tường, chờ duyệt art |
| 303 | DEFERRED, giữ nguyên |
| VISUAL QUALITY | PENDING USER REVIEW, chưa nhận là art quality PASS |
| NAVIGATION SAFETY | PASS trong phạm vi native QA đã thực hiện |
| REGRESSION | 12/12 native PASS trên scene cuối, thêm 1/1 capture PASS |

## Hình khối và bố cục

301 trước chỉ có bàn thiết bị và poster. Nay có chassis phân tích treo tường 4,8 × 1,1 m, các khoang instrument có mặt lắp chìm/viền chamfer, hai CRT thật, đồng hồ cơ mặt gốm, núm điều khiển, gantry và đầu cảm biến treo phía trên bàn với ống kính/đường cáp. Bàn, tương tác và collider footprint cũ giữ nguyên. Poster tường được bỏ bằng mesh variant, giữ giấy trên bàn. Trọng tâm thị giác trải từ bàn qua đầu máy lên cụm phân tích, không chỉ thêm props nhỏ.

302 thêm cụm ba CRT trên cao có ray, vỏ che và kết cấu đỡ; kết hợp hai CRT bàn hiện có thành trạm năm màn hình. Khung kim loại có chiều dày thật quanh cửa quan sát, dây kỹ thuật đi dọc biên kính. Khung nằm trong collider kính gốc, không bịt phần nhìn sang giường 303. Bỏ graphic header cũ che vị trí phần cứng mới. Readout là hình tĩnh, không thêm chức năng camera/video.

204 thay ba monitor tường dạng khối đơn giản bằng CRT thật và vỏ lắp ghép. Mặt console có các panel service với đồng hồ, louver, vít và mép nổi thay graphic phẳng. Giữ console puzzle ở vị trí cũ, bàn bảo trì/giá của 10D.4 vẫn hoạt động. Thêm collider phù hợp cho cụm lớn, không thêm Rigidbody.

Mesh thiết bị cơ khí là author cục bộ, CRT tái sử dụng model CC0 đã xác minh; không tuyên bố tải thêm bộ thiết bị y tế chất lượng cao. Nguồn/giấy phép chi tiết trong [AssetLicenses.md](Validation/Prompt10D5/AssetLicenses.md). Texture Blue Metal Plate của Rob Tuytel được tải thật, ba map PBR 1K kiểm hash thành công. Năm material mới được dùng chung giữa các phòng, cùng atlas readout tĩnh. Không dùng ảnh concept hoặc preview model thay screenshot.

## An toàn điều hướng và gameplay

Tám solid mới trên tầng 3 đều cao hơn vùng Attack hoàn chỉnh, khoảng hở đứng tối thiểu 15.06 cm. 2496 đỉnh thấp của khung/cáp đã đối chiếu với collider kính hoặc footprint bàn có sẵn. Cáp mảnh trên bàn dùng collision footprint bàn khi phù hợp; không bỏ collider của thiết bị lớn để ép test. Bốn solid mới còn lại thuộc 204. Không đèn hiện hữu nào nằm trong solid mới.

Obstacle token 306 số nguyên của planner tầng 3 khớp tuyệt đối baseline. Đây chỉ là một kiểm tra bảo toàn, không thay proof chuyển động. Native route thuận/ngược đã hoàn thành ForwardFast 17/17, 17416 lượt skin; ReverseFast 17/17, 17286 lượt skin, dùng NavMeshAgent thật và kiểm skinned mesh ở 60 Hz với ngưỡng gốc. Mỗi actor chỉ spawn một lần để setup, không Warp/Transform travel trên các chặng. Cả hai có depthMetres = 0.

Native regression gồm kiểm footprint/sightline mới, CharacterController access/collision, Attack/hit 301 và 302, hit thật ở vị trí lịch sử 304, chuỗi Subject 017 → Retry → Watcher → Menu → New Game, wind-up escape/Miss/Recovery, Pause trong Attack, Crawl/FastCrawl qua bốn cửa hai chiều, full route thuận/ngược và critical route 190/190 bước. Case 303 có real catch trong chuỗi Retry/New Game. Tuyến chính xác nhận raycast pickups, fuse/generator, 30 circuits, keypad, stairs, console 204, Watcher và completion. Không chạy full EditMode hoặc benchmark standalone. Đây là PlayMode tự động, không thay thế playtest của người dùng.

Ban đầu có 12 FAIL do bước phục hồi YAML của agent ghi lặp CRLF làm hỏng liên kết component. Đã sửa đúng định dạng, xác nhận lại block AI với checkpoint, rồi chạy lại trên scene cuối. Fixture phụ có một FAIL khi đọc mesh static-batch không readable; sửa cách đọc mesh asset gốc bằng transform thật, không nới assertion. Giữ cả InvalidSceneRegression.xml và StaticBatchFixtureFailure.xml. MCP báo timeout khởi tạo trong khi runner native vẫn chạy; kết luận PASS dựa trên [NativeRegression.xml](Validation/Prompt10D5/NativeRegression.xml) đủ 12 ca và log/JSON native, không dựa trên trạng thái MCP.

## Bằng chứng và hiệu năng

Hai contact sheet [301–302](Validation/Prompt10D5/10D5_301_302.jpg) và [204](Validation/Prompt10D5/10D5_204.jpg), mỗi phòng có góc rộng và cận. Sáu cặp capture Unity 1920×1080, camera/rotation/flashlight trùng byte trong CSV, cùng power ON, ánh sáng production. Không tăng exposure, không có diagnostic lights. Camera/điện được đặt cho ảnh tĩnh bằng fixture, không dùng capture làm proof đi tuyến.

Renderer đang bật 818 → 836; triangle instances 1,390,413 → 1,420,265, tăng 29,852 (2.15%); material 70 → 75. Giữ 33 đèn, 30 circuits, một AudioListener, không missing script. Không có texture 4K mới hoặc hàng trăm material.

Mỗi phía 192 frame Editor không BakeMesh QA. Median/p95/max 5.764/7.069/7.731 → 5.385/5.963/6.416 ms. Draw calls median/p95 449/709 → 471/733; SetPass p95 91 → 95. Submitted triangles p95 962,110 → 1,000,866. Đây là mẫu Editor, không kết luận FPS tăng hoặc chứng nhận standalone.

## Checkpoint, file và giới hạn

`Checkpoints/Prompt10D5_20261106/Before.zip`, 349 file, SHA-256 6337d3cc0c39f8c04135634c5647836d25f3a1a4c1cdbb68bf24699129726e82. Bằng chứng trước được lưu trong PreviousValidation.zip và đã phục hồi sau khi sao lưu kết quả mới.

File cũ sửa duy nhất HospitalLevel.unity. Source code/resources cũ giữ nguyên hash. Thay đổi scene cũ chỉ hai MeshFilter graphic dùng variant, tắt renderer graphic 204 và ba renderer monitor cũ bằng prefab override, thêm root D5. Không đổi transform/collider gốc, AI, NavMesh, animation, UI, audio, puzzle, progression, ending hoặc credits. So sánh dữ liệu YAML chuẩn hóa newline tại SceneDiff.json. File mới gồm `Art/Prompt10D5/`, editor-only `CinematicInteriors10D5Authoring.cs`, fixture `CinematicInteriors10D5PlayTests.cs` và tài liệu.

SHA-256 scene dùng cho toàn bộ hồi quy và capture cuối `bd4833c9a3fd1ab1e0f0390324e41ec0a1e1f995b06cb3525d8d7873745a8e53`; không thay layout sau hồi quy. Phòng 303 hoãn. Góc tối và khoảng sàn trống vẫn có, vật liệu/kiến trúc ngoài các cụm thiết bị chưa overhaul, readout không phải feed động. Chưa có duyệt hình ảnh, chơi thử thủ công hoặc Windows QA. Không nhận chất lượng art PASS từ số lượng mesh hoặc test PASS.
