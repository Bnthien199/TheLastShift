# PROMPT 10B.3B — Floor 1 density / collision

Ngày: 27/10/2026. Unity 6000.5.6f1 / URP 17.5.

**Technical PASS trong phạm vi kiểm tra tập trung. Overall PARTIAL; visual acceptance chờ người dùng duyệt.** Không build Windows, không đóng gói.

## Những gì đã làm

- **105 Old Ward:** thay phần nhìn hai giường bằng mesh có đệm/gối, thanh chắn, đầu giường, khung và bánh xe; thêm xe chăm sóc, màn hình, hai cây IV, bình oxygen, xe lăn, tủ cạnh giường, ghế, thùng rác, rèm và panel đầu giường. Tủ mới đỡ đúng tài liệu gốc tại `(27.2, 0.82, -10.7)`.
- **103 Archive:** thay các mặt kệ/hộp proxy bằng sáu kệ thép với hộp hồ sơ có nắp/tay nắm/nhãn nổi; thêm hai tủ hồ sơ, xe trả tài liệu và hộp tồn. Giữ trục giữa x=6 để tới Fuse 01.
- **102 Security:** hai bàn thật ghép thành bàn trực, monitor/keyboard/điện thoại 3D, cụm sáu màn hình tường, ghế trực, tủ, kệ vật tư, bàn xem hồ sơ và thùng rác. Keycard giữ nguyên vị trí. Màn hình trang trí đang tắt; không thêm hệ thống CCTV gameplay.
- **101 Reception:** thêm khu hồ sơ sát tường, bàn/ghế, điện thoại, khay giấy và hồ sơ trên quầy; thêm cụm ba ghế chờ, ghế băng và tủ vật tư ở phần sảnh còn trống. Thêm collision cho bàn/chair/xe lăn/tủ/ghế băng đã nhập từ 10B.2 và bàn chờ cũ.
- **104 Engineering:** thêm kệ bảo trì, hộp dụng cụ, cuộn cáp, bàn sửa chữa, khay hồ sơ, hai tủ điện và phụ tùng; giữ khoảng tiếp cận Fuse 02, fuse box và generator.
- Corridor: ghế băng và thùng rác trong hốc ven tường, giữ lối đi chính.

## Tài sản / vật liệu

Tái sử dụng tám model CC0 đã có, không tải pack mới: Metal Office Desk, Classic Laptop, Drawer Cabinet, School Chair 01, Painted Wooden Bench, Wheelchair 01, Binder Notebook và Metal Trash Can. Nguồn/tác giả/giấy phép giữ ở [10B2 AssetLicenses](Validation/Prompt10B2/AssetLicenses.md), [10B2 AssetManifest](Validation/Prompt10B2/AssetManifest.csv) và hồ sơ 09B. Các nguồn chính thức có dạng `https://polyhaven.com/a/<asset-id>`; giấy phép `https://polyhaven.com/license`.

Tạo **14 mesh đạo cụ gốc** trong Editor (giường, cart, IV, oxygen, kệ, hộp, tool case, monitor, keyboard/phone, paper tray, cable reel, tủ điện, rèm, headwall), một dẫn xuất monitor tường và hai dẫn xuất mesh gộp để bỏ các phần nhìn bị thay. Các mesh có UV, cạnh bo/tube/caster/chi tiết nổi; không dùng GameObject Cube để tăng số lượng. Đây là mesh tự dựng, không ghi nhận thành asset tải ngoài.

Tổng tài sản mới: **21 file không tính meta, 18,997,741 byte**; 17 mesh + 4 material dùng chung (`MedicalEnamel`, `WardLinen`, `ArchiveCardboard`, `PaperIvory`). Tái sử dụng texture/PBR map sẵn có; không thêm texture nguồn 4K. Xem [CreatedArtFiles.csv](Validation/Prompt10B3B/CreatedArtFiles.csv), [ScenePropInventory.csv](Validation/Prompt10B3B/ScenePropInventory.csv).

Ẩn 45 renderer proxy/visual cũ; giữ root và collider gốc. Hai mesh gộp cũ chỉ bỏ 11,066 + 208 tam giác trong các vùng đồ tầng 1 được thay; file mesh gốc giữ nguyên. Chi tiết [ReplacedVisuals.txt](Validation/Prompt10B3B/ReplacedVisuals.txt).

## Collision và bảo toàn gameplay

**72 BoxCollider mới**, không MeshCollider/Rigidbody/trigger mới. Đồ lớn có collider khớp bounds mesh hoặc cụm bao đơn giản; hồ sơ/hộp nhỏ trên kệ không cản người chơi. Giữ collider cũ nên một số chỗ lõm dưới bàn/kệ vẫn có bao va chạm bảo thủ.

| Nhóm mới | Renderer | Collider mới |
|---|---:|---:|
| OldWard105 | 18 | 12 |
| Archive103 | 87 | 11 |
| Security102 | 25 | 11 |
| Reception101 | 34 | 14 |
| Engineering104 | 15 | 7 |
| Corridor01 | 2 | 2 |
| Collision bù cho đồ cũ | 0 | 15 |

Trong native PlayMode, cả 72 collider đều bật, không trigger, layer cho phép va chạm với player và raycast trúng cả bốn mặt. Năm vùng cửa không giao với collider mới. **Năm phép đẩy CharacterController thật** bị chặn: bàn staff 101, ghế trực 102, kệ đầy 103, giường 105, bàn bảo trì 104. [ColliderSanity.csv](Validation/Prompt10B3B/ColliderSanity.csv), [LiveCriticalPath.txt](Validation/Prompt10B3B/LiveCriticalPath.txt).

Toàn bộ **3,787 component gốc** được giữ; chỉ đổi các tham chiếu mesh/hide visual đã chỉ định. Transform/collider/script/audio/light/UI/AI gốc nguyên vẹn; Floor 2–3, NavMesh, 30 circuit, vị trí pickup/interaction, 1408, Pause/Settings và ending/credits giữ nguyên. **520/520 file được bảo vệ không đổi SHA-256.** Checkpoint: `Validation/Prompt10B3B/Checkpoint/`; [SceneIntegrity.txt](Validation/Prompt10B3B/SceneIntegrity.txt), [ProtectedFilesComparison.csv](Validation/Prompt10B3B/ProtectedFilesComparison.csv).

## Số liệu và hiệu năng

| Chỉ số | Trước | Sau |
|---|---:|---:|
| GameObject | 1,196 | 1,471 |
| Component | 3,787 | 4,496 |
| Renderer component | 871 | 1,052 |
| Renderer đang bật | 635 | 771 |
| Triangle instances đang bật | 270,952 | 1,003,868 |
| Material dùng trong cảnh | 51 | 56 |
| Texture dùng trong cảnh | 58 | 58 |
| Collider | 457 | 529 |
| Light | 33 | 33 |
| Rigidbody | 0 | 0 |

Triangle instances tăng khoảng **3.70 lần**; renderer hoạt động tăng 136. Model/material được dùng lại, grouping theo phòng; thêm 0 light và 0 shadow light. Texture Editor estimate: 132,208,588 → 132,470,732 byte; số này phụ thuộc cache/import Editor, không phải chứng nhận bộ nhớ player.

Ngân sách mới: <=1,200 renderer toàn cảnh, <=1,200,000 triangle instances đang bật và <=20 material riêng trong nhóm mới. Giới hạn legacy `<1000` object / `<=720` renderer vẫn giữ; chỉ loại nhóm 10B3B khỏi phép đếm legacy, nhóm mới được kiểm tra riêng. **Chưa đo frame-time/GPU ở standalone; không chứng nhận 60 FPS.**

## Kiểm tra thực sự đã chạy

- Compile thành công. **142/142 EditMode PASS**, 17.84s: 6 test mới + inventory/interaction/puzzles/doors/UI/audio preferences/Watcher/power. XML: `EditModeResults_Final.xml`.
- **11/11 PlayMode PASS**, 26.20s: Pause, Watcher/horror freeze/resume, overlay priority, slider output/persistence, Menu confirmation, ending ownership/timeline, Skip/Replay/Menu và GameOver authority. XML: `PlayModeResults.xml`.
- **144/144 native route steps PASS**, 141.42s. CharacterController.Move và interaction raycast thật trong Editor PlayMode: vào/ra đủ 101–105, vòng khu chờ mới, năm phép đẩy đồ lớn, flashlight/notes/keycard/Fuse01/Fuse02, fuse box/generator, cả 30 circuit OFF/ON, corridor/stairs, 1408, Watcher Chase/Search/Patrol tự nhiên, escape key/exit/Completion. Không teleport người chơi, không thêm item/flag để vượt progression.
- Scene save/reload và scene validation: xem `FinalSceneValidation.json.txt`; kết quả cuối 0 issue / 0 missing script / 0 broken prefab.
- Console cuối: native PlayMode: 0 error / 0 warning (không Clear Console). Sau compile công cụ chụp ảnh: 0 error, hai CS0618 cũ ở Floor03Blockout10A.cs và HospitalPolish06CR.cs, cùng một cảnh báo MCP WebSocket chưa khởi tạo. MCP vẫn đọc/lưu scene thành công; không sửa runtime để dập cảnh báo. Khôi phục EditMode, scene sạch, timeScale=1; không giữ camera/QA component tạm.

**Kết quả lỗi được giữ minh bạch:** lượt đầu 137/141 PASS, chưa nạp nhóm test mới; bốn fail gồm budget legacy (đã sửa phạm vi và test lại PASS) và ba assertion 07C cũ đòi credits placeholder/scene-byte/test-source-byte của thời điểm 07C. Ba assertion 07C này chưa được sửa, không thuộc lượt final 142 test. XML đầu vẫn giữ. Lượt thứ hai 140/142: hai điều kiện test mới chưa phân biệt hộp nhỏ trên kệ và sai số float collider; đã sửa điều kiện, chạy lại PASS. Probe va chạm đầu trượt vòng góc ghế xoay nên chưa chứng minh chặn; đổi probe giữ hướng tiếp cận, năm lần đẩy cuối PASS. Một lượt native khác bị domain reload ở bước 91/141; không tính PASS, giữ `NativeInterruptedProgress.txt`. Lượt cuối hoàn thành mới được dùng kết luận.

## Bằng chứng và giới hạn

Hai contact sheet: [tổng quan](Validation/Prompt10B3B/ContactSheet_01_Floor1_Overviews.png), [cận cảnh](Validation/Prompt10B3B/ContactSheet_02_Prop_Closeups.png). 20 ảnh Before/After gốc 1920×1080 từ Unity, cùng camera, Power ON và ánh sáng gameplay đã duyệt; không thêm đèn chẩn đoán, không chỉnh exposure/màu hậu kỳ. Góc Reception được render lại Before từ checkpoint nguyên bản để khớp camera; scene tạm đã xóa, checkpoint gốc vẫn còn. Montage chỉ thu nhỏ để ghép; từng ô đã đối chiếu pixel. [ScreenshotManifest.csv](Validation/Prompt10B3B/ScreenshotManifest.csv) ghi kích thước/hash thật; ảnh native bổ sung giữ kích thước GameView thực tế.

| Phòng | Kết quả / phần còn yếu |
|---|---|
| 105 | Density và collision đạt kiểm tra; giường/thiết bị tự dựng còn cần người dùng duyệt chất lượng, vật liệu vải/nhựa chưa đạt mức photoreal. |
| 103 | Cải thiện density rõ nhất, trục Fuse thông; hộp/kệ còn lặp, collider gốc có bao bảo thủ. |
| 102 | Có workstation/CCTV/storage nhiều lớp; một số tường vẫn thưa, màn hình đang tắt; ghế trực dùng School Chair, chưa có ghế xoay/radio riêng. |
| 101 | Tăng khu hồ sơ và khu chờ có collision; sảnh rộng và góc xa vẫn tối, chưa chứng nhận visual hoàn thiện. |
| 104 | Có khu bảo trì/phụ tùng; generator hero gốc và một số mặt tường vẫn mang chất prototype. |

**Chưa chạy full regression hoặc Windows build.** Ba assertion lịch sử 07C vẫn cần bảo trì riêng. Không đổi ánh sáng để che giới hạn asset; không nhận ART QUALITY PASS từ số lượng object/test. Người dùng cần duyệt hai contact sheet để quyết định chấp nhận visual.
