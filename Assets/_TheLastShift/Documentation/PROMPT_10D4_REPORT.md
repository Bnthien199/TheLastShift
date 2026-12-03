# PROMPT 10D.4 — Nội thất 3D và bố cục phòng

Ngày 06/11/2026. Unity 6000.5.6f1. Tổng thể **PARTIAL**, chất lượng hình ảnh chờ người dùng duyệt.

| Phạm vi | Trạng thái |
|---|---|
| ROOM 301 | PARTIAL — thiết bị phân tích thật trên bàn cũ, hoãn bàn phụ và giá mẫu lớn |
| ROOM 302 | PARTIAL — CRT, bộ đàm và bàn PBR trong footprint cũ, chưa có console chuyên dụng hoàn chỉnh |
| ROOM 204 | Đã nâng cấp thiết bị và bố cục, chờ duyệt hình ảnh |
| ROOM 303 | DEFERRED, giữ nguyên |
| GAMEPLAY PRESERVATION | PASS trong phạm vi native hồi quy đã chạy |
| VISUAL QUALITY | PENDING USER REVIEW, chưa nhận là overhaul hoàn chỉnh |

## Thay đổi thực tế

301 trước chỉ có một bàn và vài thiết bị đơn giản. Thay cụm màn hình/mẫu cũ bằng Industrial Microscope và Chemistry Set có UV/PBR. Bàn Poly Haven gốc và collider giữ nguyên. Bàn phụ, giá mẫu và thiết bị phía sau đã thử nhưng hiện tắt.

302 thay hai màn hình đơn giản bằng hai CRT thật, đặt bộ đàm bàn ở giữa. Bàn Metal Office Desk tái sử dụng được điều chỉnh để nằm trong footprint collider ledge gốc, cao 1,1025 m, sâu khoảng 0,65 m, dài 3 m. Giữ phần ghế cũ từ mesh Observation302 bằng variant riêng có đủ sáu submesh/material, không sửa source mesh. Ghế mới có collider được hoãn. Khe nhìn sang 303 vẫn thông.

204 thay hai monitor trang trí ở hai đầu bằng CRT, thêm bộ đàm, đồng hồ đo, một giá kim loại chứa thiết bị và bàn bảo trì bên hông. Monitor giữa, console tương tác và vị trí puzzle giữ nguyên. Hai collider Box mới cho giá và bàn bảo trì. Năm renderer trang trí cũ được tắt, không tắt script hoặc interaction root.

Sáu model ngoài tải thành công từ Poly Haven, đều CC0. Gồm Industrial Microscope / Lukas Walzer, Chemistry Set / Jiří Ptáček, Television 02 / Benny Weimer, Vintage Radio Transceiver / Mateusz Sadek, Retro Multimeter / elli moeller, Worn Metal Rack / Luca B. Nguồn, giấy phép và từng file tại [AssetLicenses.md](Validation/Prompt10D4/AssetLicenses.md), [AssetManifest.csv](Validation/Prompt10D4/AssetManifest.csv). Không thêm poster, đèn hoặc tính năng mới.

## Va chạm và hồi quy

Bố trí đầu tiên có đồ lớn tầng 3 làm thay đổi kết quả tiếp cận Room 302. Native test dừng ở safe rejection “Aim/Attack swept envelope obstructed”, không phải Attack PASS. Đối chứng tắt art mới thực hiện được hit. Thử di chuyển ghế và tách nhóm 301/302 vẫn có rejection. Vùng quét kiểm tra tại tư thế đó chạm jamb/tường gốc khi xoay có padding. Không sửa AI, profile, tolerance hoặc geometry để ép qua.

Phương án cuối hoãn các collider mới tầng 3, giữ đúng collision world đã kiểm chứng và chỉ giữ thiết bị nhỏ trên bàn cùng visual thay thế tương thích footprint gốc. `Actual302AttackEligibilityAndEnvironmentClearance` chạy lại PASS, một hit thật và Caught. Bằng chứng [Final302Attack.json](Validation/Prompt10D4/Final302Attack.json). Không kết luận toàn bộ nguyên nhân nội bộ của planner chỉ từ phép đối chứng này.

Kiểm thử thực tế

- Batch đầu 9 ca có 8 PASS, 1 SKIP Room 302, giữ XML gốc.
- Sau phương án an toàn, Room 302 có 1/1 PASS. Batch gameplay cuối có 5 PASS và 1 FAIL do Unity chạy fixture collider cũ còn tìm bàn phụ đã hoãn. Sau ImportAsset và biên dịch lại, hai ca art/collider chạy 2/2 PASS, giữ nguyên ngưỡng khoảng tiến 0,12–1,45 m.
- Attack/hit 301, Pause trong Attack, Crawl và FastCrawl qua cả bốn cửa hai chiều PASS với skin kiểm tra thật. 302 hit/GameOver PASS. Các ca Miss/Recovery, Subject → Retry → Watcher → Menu → New Game, reveal/spawn/pause/floor restriction PASS trong batch trước.
- Tuyến chính native 190/190 bước PASS, gồm pickups/raycast, fuse/generator, 30 mạch điện, keypad, cầu thang, console 204, Watcher và ending. Không chạy lại toàn bộ tuyến sau khi hoãn collider tầng 3, thay bằng kiểm tra tập trung nêu trên.
- Tổng 11 ca khác nhau gồm 10 ca gameplay/collision và một ca capture đã có kết quả PASS qua các lần chạy. Đây là kiểm thử tự động, không thay thế playtest thủ công.

XML tại `Validation/Prompt10D4/InitialRegression.xml`, `Final302Regression.xml`, `FinalGameplayWithStaleFixture.xml`, `FinalArtChecks.xml`. Không che SKIP/FAIL trước khi sửa.

## Hình ảnh và hiệu năng

Hai contact sheet cuối [301–302](Validation/Prompt10D4/10D4_301_302.jpg), [204](Validation/Prompt10D4/10D4_204.jpg). Sáu cặp native capture 1920×1080, metadata camera/rotation/flashlight trùng tuyệt đối, power ON, ánh sáng production. Fixture đặt vị trí camera và trạng thái điện cho ảnh tĩnh, không dùng ảnh này làm chứng cứ traversal. Không tăng exposure, không có diagnostic light.

Renderer đang bật 800 → 818, triangle instances của MeshFilter 1,128,021 → 1,390,413, material sử dụng 61 → 70. Inventory trước được suy ra từ đúng các renderer/mesh gốc đã checkpoint, phương pháp trong FinalSceneSnapshot.json.

Mỗi phía 192 frame Editor đứng yên, không BakeMesh QA. Frame median/p95/max 6.457/8.326/9.827 → 5.307/6.265/7.101 ms. Draw calls median/p95 637.5/1360 → 647/1371. Submitted triangles p95 1,070,946 → 1,576,390. Số liệu UnityStats có workload Editor, không chứng minh art làm game nhanh hơn hoặc chứng nhận FPS standalone. Tăng geometry/material là chi phí thực tế, không dùng số lượng để nhận art PASS.

## Bảo toàn và giới hạn

Checkpoint `Checkpoints/Prompt10D4_20261106/Before.zip`, 347 file, SHA-256 a6ba3e7edcfe88b6d976d57aff7ce0fd2ae4805d56140746266dfd1d4549143d. PreviousValidation và NavigationEvidenceBefore bảo toàn bằng chứng trước, đã phục hồi sau khi lưu kết quả mới.

File có sẵn sửa duy nhất `Scenes/HospitalLevel.unity`. File mới trong `Art/Prompt10D4/`, `Tests/PlayMode/HeroInteriors10D4PlayTests.cs` và tài liệu 10D4. Diff gốc chỉ năm renderer tắt, một MeshFilter visual dùng variant ghế, SceneRoots thêm nhóm art. Block AI tự thêm giá trị mặc định khi Unity save đã khôi phục từ checkpoint. Collider, transform kiến trúc, light, NavMesh và component gameplay gốc không thay đổi. Giữ 33 đèn, 30 circuits, một AudioListener, không missing scripts. Không sửa UI, audio, ending, credits, mã production hoặc build settings.

301 còn trống vì hoãn đồ lớn để giữ combat ổn định. 302 chưa có video feed/console chuyên dụng mới, ghế cũ vẫn là visual hiện hữu. 204 còn các monitor tường đơn giản và góc tối. 303 chưa nâng cấp. Ba collider của bố trí thử đang tắt cùng object dưới D4_HeroInteriors, không tham gia physics/NavMesh. Chưa có duyệt hình ảnh hoặc playtest người dùng. Không build Windows, không đóng gói.
