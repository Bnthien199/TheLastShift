# THE LAST SHIFT · 10D.3

Unity 6000.5.6f1 · URP 17.5 · HospitalLevel · 06/11/2026

| Hạng mục | Trạng thái |
|---|---|
| ENVIRONMENT ART | **PARTIAL**. Hình ảnh phân biệt phòng rõ hơn. Nội thất, thiết bị lớn và độ phong phú của nhiều phòng còn cần một lượt art riêng. |
| UI | **PASS trong phạm vi rà soát hình ảnh và hành vi đã thử**. 10 màn hình ở 1366×768 và 1920×1080. |
| LIGHTING | **PASS bảo toàn**. 30 mạch, 33 Light trong scene và hành vi đèn pin giữ theo mốc gốc. |
| GAMEPLAY PRESERVATION | **PASS trong phạm vi đã thử**. Tuyến chính 190/190; Watcher, Subject 017, bốn cửa tầng 3 và ending đã kiểm tra. |
| PERFORMANCE | **Đã đo trong Editor**. Chi phí draw tăng nhẹ; frame-time của cặp mẫu ở cùng mức. |

## Mốc và chất lượng hình ảnh

HospitalLevel trước sửa khớp SHA-256 với mốc 10D.1 (`66fc4a1ae07e90578d38975f9a596e1805cf50287c267a0de8fbde978bb2de41`). Trong thư mục tài liệu dự án không tìm thấy báo cáo 10D.2. Hai lượt chụp dùng trực tiếp scene mở trong Unity; báo cáo không quy thay đổi nào cho 10D.2.

Năm điểm yếu thấy trong BEFORE là **102** có bàn và màn hình nhưng thiếu ngữ cảnh bàn giao thẻ, **204** có cụm console giữa phòng và nhiều mảng trống, **301** gần như chỉ có bàn và rack mẫu, **302** thiếu dấu hiệu nhận biết cửa sổ theo dõi, **304** có kệ lặp và chưa phân biệt rõ kho hồ sơ mật.

| Khu vực | Thay đổi thấy trong AFTER | Việc còn lại |
|---|---|---|
| **101 / 102 / 103** | 101 thêm nhận diện ở mặt quầy và phiếu bàn giao. 102 thêm bảng kiểm soát ra vào phía trên trạm an ninh. 103 thêm bảng mục lục có mã nhóm hồ sơ. 102–103 có sàn gạch cũ và mảng tường trát sơn. | Bảng tường 101 vẫn tối khi chỉ dùng đèn trần. Kệ 103 còn lặp. Bảng 102 cung cấp ngữ cảnh nhưng cần playtest người mới để xác nhận tìm thẻ dễ hơn. |
| **104 / 105** | 104 có bảng sơ đồ điện tách khỏi biển cũ, sàn có vết mòn. 105 có bảng theo dõi điều trị, phiếu ở tường và bề mặt sàn mới. | Chưa thay generator, giường hay rèm. Bố trí 105 vẫn đối xứng. |
| **202 / 204 / 205** | 202 có bảng vô trùng ở tường bên và sau bàn mổ. 204 có sơ đồ tín hiệu và lớp in trên console. 205 thêm hai biển hồ sơ ECHO-017 trong ánh đỏ hiện có. | Watcher lúc lộ diện còn tối. 204 còn rộng và ít chi tiết bên ngoài trạm. Phòng mổ và Isolation mới thay đổi nhận diện bề mặt. |
| **301 / 302** | 301 có đồ thị phân tích mẫu và giấy trên bàn. 302 có biển kênh giám sát trên cửa sổ và phiếu cạnh trạm. Bê tông giảm bóng gương. | Thiết bị bàn, dây và cấu tạo cửa sổ vẫn ở mức hiện có. |
| **303 / 304 / Corridor03** | 303 thêm biển ECHO-017 và vạch sàn cạnh giường. 304 có chỉ mục mật và tem gắn theo kích thước mesh thùng hiện có. Corridor03 có biển định tuyến và vạch dẫn. | Giường/thanh giữ ở 303 và kệ 304 chưa được thay. Các đoạn xa của hành lang vẫn ít dấu mốc. |

Vòng kiểm tra ảnh đầu phát hiện nhãn trước bàn 301 và tem kệ 304 chưa nằm sát bề mặt. Bản chụp cuối bỏ nhãn trước bàn, đưa phiếu về mặt bàn và đặt tem 304 theo bounds của mesh thùng. Một số biển giữ được hình khối trong bóng tối nhưng chữ nhỏ chỉ đọc khi rọi đèn gần.

## Vật liệu và giấy phép

- Một atlas tự dựng `HospitalGraphics10D3.png` (2048×1024), một vật liệu URP/Lit và 13 mesh đồ họa theo khu vực. Đồ họa là biển, phiếu, sơ đồ và vạch sơn. Chúng không phát sáng, không tạo vật cản và không chứa manh mối bắt buộc hay mã mới.
- Ba vật liệu dẫn xuất dùng lại tài nguyên đã có. `T1_StainedHospitalTile` từ **Worn Tile Floor**, `Room_AgedPaintedPlaster` từ **Painted Plaster Wall**, đều CC0 theo [hồ sơ Poly Haven](Validation/Prompt10B2/AssetLicenses.md). `T3_MatteClinicalConcrete` dẫn xuất từ bê tông hiện có theo [hồ sơ 10B](Validation/Prompt10B/AssetLicenses.md). Đổi vật liệu trên 18 mặt sàn/tường. Model, collider, cửa và pickup cũ giữ vị trí.
- Atlas in chữ bằng Liberation Sans (SIL OFL 1.1) và Roboto Bold (Apache 2.0) đã có sẵn cùng giấy phép trong dự án. UI giữ font đang dùng. Tài sản Operating Table CC BY 4.0 và các nguồn cũ giữ attribution trong [hồ sơ môi trường](EnvironmentAssetLicenses.md). Lượt này không thêm nguồn model hay font.

## UI

Menu chính có thẻ hồ sơ ECHO và bố cục hai vùng dễ nhận ra. Pause, Audio Settings, Inventory, Inspect, Keypad và GameOver dùng cùng palette xanh bệnh viện, màu chữ ngà và đường viền mảnh. Prompt có phím E dễ phân biệt. Cảnh báo Chase có nền tương phản, chữ lớn hơn và đậm hơn. Credits tăng cỡ chữ thân bài từ 22 lên 23, giữ nguyên nội dung.

Đã kiểm tra bằng ảnh native cả 10 màn hình ở hai độ phân giải. Cặp ảnh dùng cùng góc camera, độ phân giải và trạng thái đèn pin; điện tắt tại 102/103 và bật tại các khu vực còn lại. Ảnh dùng camera người chơi và ánh sáng sản phẩm. Bộ chụp đặt người chơi ở điểm cố định trong PlayMode, dùng luồng UI hiện có để mở panel. Tuyến chơi thật kiểm tra riêng bên dưới.

- [Tầng 1 · BEFORE/AFTER](Validation/Prompt10D3/10D3_Floor1.jpg)
- [Tầng 2–3 · BEFORE/AFTER](Validation/Prompt10D3/10D3_Floor2_Floor3.jpg)
- [UI · BEFORE/AFTER](Validation/Prompt10D3/10D3_UI.jpg)

## Kiểm thử và ngân sách

**Lượt hồi quy chính:** 10 PASS, 2 FAIL trong 12 ca. 10 ca đạt gồm tuyến thật **190/190 bước**, kiểm tra 10 vật cản lớn, 30 mạch điện, Watcher, Subject 017 phòng 303/304, miss, Pause và bốn ca cửa tầng 3. Các ca cửa kiểm tra hai hướng, hai kiểu bò và giữ ngưỡng xuyên mesh cũ.

**Esc chạy lại với Game View có tiêu điểm:** 2/2 PASS cho Skip-to-Credits, Pause/Settings và ưu tiên overlay. Hai lỗi lượt đầu là phím tự động không tới InputAction khi Editor mất tiêu điểm; giữ XML và trace cả hai lượt.

**Settings, overlay và ending bổ sung:** 8/8 PASS. Bài thử kiểm tra thanh âm lượng/persistence, Inventory/Inspect/Puzzle, Retry/Menu, các phase và Replay.

[XML lượt chính](Validation/Prompt10D3/NativeGameplayResults.xml) · [Esc chạy lại](Validation/Prompt10D3/NativeEscRetestResults.xml) · [UI và ending](Validation/Prompt10D3/NativeUiBehaviorResults.xml).

| Số đo | Trước | Sau |
|---|---:|---:|
| Renderer đã lưu | 1.106 | 1.119 |
| Tam giác mesh trong scene | 1.194.817 | 1.194.875 |
| Vật liệu tham chiếu duy nhất | 63 | 67 |
| Collider / Light / mạch điện | 552 / 33 / 30 | 552 / 33 / 30 |
| Draw call, trung vị / p95 | 361,5 / 1.846 | 370,5 / 1.873 |
| SetPass, trung vị / p95 | 45,5 / 102 | 49 / 110 |
| Frame-time Editor, trung vị / p95 / đỉnh | 5,32 / 6,43 / 12,42 ms | 5,27 / 6,23 / 11,12 ms |

448 mẫu mỗi lượt, Game View 1366×768, camera đứng yên ở 13 khu vực và một góc nền UI; loại khung chụp, không dùng `BakeMesh`. Draw call/SetPass lấy từ UnityStats trong Editor. Sai khác frame-time giữa hai lượt nhỏ; chưa tách chi phí CPU/GPU và chưa đo FPS Windows. [Số liệu và thông số camera](Validation/Prompt10D3/).

## Hoàn nguyên và bước art tiếp theo

Checkpoint `Checkpoints/Prompt10D3_20261106/BeforeArtUI.zip`, 445 tệp, CRC PASS, SHA-256 `f8a6d95e93379226972c48d477e9364516389015ecc54e056920134b498fc319`. Đối chiếu scene giữ nguyên mọi block cũ ngoài danh sách SceneRoots và 18 tham chiếu vật liệu. 440/445 tệp trong manifest khớp nguyên byte. Hai tệp UI dưới Runtime/Preferences nằm ngoài manifest chính; bổ sung bản gốc từ checkpoint trước và đối chiếu ngược từng thay đổi trong `BeforePreferences.zip` (SHA-256 `76817db8a7742e60f6ce40671c0e1df74dfc620b776515d44803867445574e46`). HospitalLevel sạch, 0 missing script; giữ nguyên cấu hình, NavMesh và nguồn AI.

Ưu tiên tiếp theo là playtest tìm keycard/fuse trong bóng tối, tăng khả năng đọc silhouette Watcher ở 202 bằng chỉnh cục bộ sau duyệt, rồi thay các model còn thô ở 204/301/302 bằng thiết bị có provenance rõ. Các góc 101 và 205 cần kiểm tra thêm trên màn hình người chơi. Rà soát hiện tại bằng PlayMode tự động; duyệt art chủ quan còn chờ người dùng.
