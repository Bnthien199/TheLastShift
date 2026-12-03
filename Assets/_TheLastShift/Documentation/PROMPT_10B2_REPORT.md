# PROMPT 10B.2 — Reception, corridor và cầu thang

24/10/2026 — Unity 6000.5.6f1 / URP. Cảnh: `Assets/_TheLastShift/Scenes/HospitalLevel.unity`.

**TECHNICAL PASS trong phạm vi đã áp dụng; tổng thể PARTIAL. VISUAL ACCEPTANCE PENDING USER REVIEW.** Đây là cải thiện bằng model thật và PBR; chưa tuyên bố hoàn thành chất lượng AAA hoặc ART QUALITY PASS.

## Tài sản đã nhận thực tế

Tải mới **7 model FBX**: Classic Laptop (màn hình, keyboard, trackball tích hợp), School Chair 01, Drawer Cabinet, Wheelchair 01, Painted Wooden Bench, Metal Trash Can, Binder Notebook. Tải thêm **2 bộ PBR**: Worn Tile Floor và Painted Plaster Wall.

Nguồn [Poly Haven](https://polyhaven.com/), giấy phép [CC0 đã xác minh](https://polyhaven.com/license). Tổng **34 file nguồn / 16.815.978 byte**; từng file khớp MD5 và kích thước API. Tác giả, URL trang gốc/tải, giấy phép, SHA-256, ngày tải và vị trí: `Validation/Prompt10B2/AssetManifest.csv`, `AssetLicenses.md`, `DownloadedAssets.json.txt`. Không tải BLEND, không thêm package.

Model FBX đã được Unity import và kiểm tra UV. Mesh tĩnh dẫn xuất giữ UV/tangent, gộp theo từng món; sửa chuyển trục/đơn vị cho FBX một node. Chọn sổ đóng và thùng thường, không đặt tất cả biến thể trong scene. Một Metal Office Desk đã có từ 09B được tái sử dụng, không nhận là tải mới.

## Thay đổi hình ảnh

- **Reception 101:** bỏ render ba bàn lặp phía trước quầy; thay bằng đúng một bàn nhân viên sau quầy, laptop cổ, ghế nhân viên, tủ hồ sơ, sổ, thùng rác, xe lăn. Sáu ghế nhựa khung thép có texture thay hai cụm ghế khối. Giữ nguyên footprint collider ghế cũ nên khoảng giữa ghế vẫn thuộc vùng va chạm liên tục của băng ghế gốc.
- Giữ quầy xây sẵn, nâng vật liệu mặt quầy bê tông mài, panel sơn xanh, khe ghép/nẹp; thay bàn phụ khối bằng mặt bàn/chân ống trong envelope cũ. Thêm bảng thông báo, nhãn khu tiếp nhận, biển hướng dẫn; khay thiết bị nâng đỡ đèn pin đúng vị trí pickup đã duyệt. Chi tiết tự dựng giới hạn ở kết cấu/nẹp/bảng/khay nhỏ, không nhận là model hero nhập ngoài.
- Hai mesh art gộp 06B/09A được tạo **bản dẫn xuất mới**, chỉ bỏ tam giác visual trong Reception để không đè lên đồ mới. File mesh nguồn và nội thất các phòng khác giữ nguyên. Mọi root và component cũ còn đủ.
- **Corridor tầng 1:** PBR sàn và một số mảng tường gần Reception, đường ống/trần thông gió và biển chỉ hướng; lối giữa, cửa và route đuổi bắt giữ thông. Chưa nhập trolley y tế, không dựng trolley giả để bù.
- **Cầu thang 1→2:** dùng lại hai flight có soffit/nosing và hai lan can ống có mount của 10B, đặt thấp hơn đúng 4 m, khớp 20 collider bậc cũ. Tường/landing nhận PBR; thêm biển tầng. **Kết nối 2→3 và toàn bộ Floor03 giữ nguyên component/visual.**

## PBR và ánh sáng

URP/Lit: diffuse sRGB; normal GL nhập NormalMap linear; ARM linear được tách AO.R→Occlusion.G, Metal.B→Metallic.R, 1−Roughness.G→Smoothness.A. Map dùng 1K, mipmaps, nén HQ, instancing nơi phù hợp. UV bề mặt tính theo mét (gạch/tường 2 m), không kéo atlas bàn lên quầy/tường. Giảm smoothness và highlight tường để tránh cảm giác phủ bóng nhựa. Biển chữ mới nhận ánh sáng bề mặt, không phát sáng.

Ảnh gameplay cho thấy đèn Reception cũ cách quầy quá xa. Chỉ dịch **một đèn hiện hữu** từ `(-20,2.9,-3)` tới `(-19.4,2.9,-7.25)`; **giữ cả 30 mạch**, thứ tự/reference/gain OFF/ON/emission giống checkpoint. Không thêm đèn/shadow. Không sửa global exposure, flashlight, ambient lighting hoặc đèn tầng 3.

## Chứng cứ hình ảnh

`Documentation/Validation/Prompt10B2/`: 9 góc camera × Before/After × PowerOff/PowerOn = **36 ảnh Unity thật 1920×1080** (cộng 6 ảnh native = **42 ảnh**, tất cả đúng 1920×1080). Before được chụp lại từ scene checkpoint với cùng camera cuối. Tên góc: ReceptionEntrance, CounterClose, StaffArea, WaitingArea, CorridorWide, CorridorSurface, StairFloor01, StairFloor02, StairFloor03.

Đây là render bằng camera/cấu hình URP gameplay, bật/tắt nguồn qua controller/flag trong lượt preview; không chỉnh exposure hoặc dùng đèn diagnostic để làm ảnh giao. Native PlayMode có ảnh Game View riêng tên `Native_*`, `FullRoute_NativeChase`, `01_ExitSuccess`. Phân biệt preview với chứng cứ chơi thực tế. Không dùng ảnh AI/concept. Manifest ảnh ghi kích thước/hash thực.

## Tác động rendering

| Đo trong Editor | Trước | Sau |
|---|---:|---:|
| Objects | 1.158 | 1.196 |
| Renderer components, gồm disabled | 838 | 871 |
| Enabled active renderers | 671 | 635 |
| Triangle instances của mesh đang render | 140.506 | 270.952 |
| Shared materials thực tham chiếu | 40 | 51 |
| Texture thực tham chiếu | 21 | 58 |
| Ước tính texture runtime bytes trong Editor | 28.517.118 | 132.470.732 |
| Lights / circuits | 33 / 30 | 33 / 30 |

Model xe lăn 40.252 triangles, dùng một lần; laptop 14.448, tủ 26.406, mỗi ghế 5.072. Dữ liệu cuối xem `AfterRenderingFacts.txt`, `AfterModelFacts.csv`. Texture memory trên gồm overhead Editor, không phải VRAM standalone. Số renderer giảm không chứng minh draw calls/frame-time giảm: triangle/material và bộ nhớ tăng đáng kể. Không chứng nhận 60 FPS; chưa đo Windows. Art mới 120 file (không tính meta), 53.315.651 byte (~50,85 MiB) gồm nguồn, map dẫn xuất và mesh; xem manifest.

## Kiểm thử và bảo vệ

- Compile hoàn tất: **0 error**, còn **2 warning CS0618** ở công cụ Editor cũ Floor03Blockout10A và HospitalPolish06CR; không refactor ngoài phạm vi. Không thấy lại warning NavMesh trong Console cuối; không nhận đã sửa nguyên nhân lịch sử. Kết quả: `ConsoleFinal.json.txt`.
- Focused EditMode **64/64 PASS**, 13,21 giây: ReceptionArt10B2Tests, EnvironmentFoundationTests, Floor03FoundationTests, Floor03Power10BTests, ArchitectureRefinementTests. 9 bài mới bảo vệ component/collider/script, 30 circuits, Floor03, UV/PBR và ngân sách art riêng.
- Lượt đầu **62/64**, giữ XML: guard ngân sách gộp art mới và tên biển trùng `CorridorDirection` debug. Đã đổi tên biển, giữ kiểm tra ẩn debug; tính art mới trong budget riêng ≤60 objects/45 renderer/180k triangles/16 materials, giữ budget nền <1.000 objects/≤720 renderer. Snapshot lịch sử đổi từ byte visual sang bảo vệ gameplay/structural; checkpoint 10B2 bổ sung so sánh mọi component gốc.
- Native PlayMode **156/156 bước PASS**, 157,58 giây: raycast nhặt đèn pin/đọc ghi chú, overlay, corridor, fuses/generator thực, toàn bộ cầu thang và 301–304, quay về tuyến chính, keypad 1408, Watcher Chase→Search→Patrol, 205, cửa chính và Completion. Theo dõi nguồn OFF/ON bằng controller; không cấp flag/item giả, không warp AI. Lượt đầu vướng chân giá tài liệu gốc khi đi thẳng xuyên vị trí của nó; giữ log `NativeInitialPathFailed.txt`, đổi hướng tiếp cận rồi chạy lại từ scene mới. Không sửa collider để làm test qua. Log cuối `LiveCriticalPath.txt`, `LiveCriticalProgress.txt`; ảnh Game View riêng giữ nguyên.
- Focused PlayMode **11/11 PASS**, 24,09 giây: PauseAudio08C1PlayTests và Ending07CPlayTests. Bao phủ pause đóng băng Watcher/horror và resume, đóng Inventory/Inspect/Puzzle, Settings/slider/persistence, xác nhận về Menu, GameOver terminal ownership, completion/skip bằng input Unity/Replay/Menu/Start mới. Đây là Editor PlayMode, không phải Windows standalone hay thử phím thật trên EXE. Không chạy toàn bộ suite 26 bài hoặc build Windows.
- Đối chiếu **77/77** file nguồn/cài đặt theo checkpoint mới và **96/96** theo 10B không đổi, gồm NavMesh/AI. Không cấp item/flag giả hoặc warp AI trong native route.
- **3.683 component gốc** còn đủ. Mọi collider, trigger, script gameplay, marker, transforms kiến trúc, inventory, audio, UI và ending giữ nguyên; chỉ ngoại lệ transform đèn Reception đã nêu. Scene validation cuối: **0 issue / 0 missing script / 0 broken prefab**, không auto-repair. Sau QA: HospitalLevel không dirty, không PlayMode/compile; không còn camera/đèn diagnostic. 30 mạch không đổi; không duplicate listener/Canvas/EventSystem từ nhóm art.

## Giới hạn và trạng thái

Chưa có ghế văn phòng xoay, desktop/monitor riêng, điện thoại bàn, clipboard và khay tài liệu chi tiết hoặc trolley y tế phù hợp đã nhập. Không đánh tráo laptop thành desktop hoặc gọi model trường học là ghế văn phòng xoay. Bảng thông báo/paperwork còn đơn giản; biển chữ mới nhận ánh sáng nhưng một số góc vẫn quá tối để đọc rõ, quầy/kiến trúc còn dấu vết blockout. Đây là điểm art chưa đạt, không được suy ra PASS từ kết quả test. Cần người dùng duyệt 9 góc Before/After; nếu vẫn bị đánh giá như blockout thì **VISUAL QUALITY NOT ACCEPTED**, tiếp tục đầu tư asset hero trước khi mở phòng khác.

Không sửa production gameplay code, AI/NavMesh, puzzle 1408, power rules, item anchors, floor plan, Pause/Settings, audio mix, ECHO-017 hoặc Windows build. Không đóng gói Windows. Cảnh/assets đã lưu; bản Windows hiện có vẫn là bản trước lượt art này.

## Tệp sửa/lưu

`Scenes/HospitalLevel.unity`; `Editor/ReceptionPolish10B2.cs`; `Art/Prompt10B2/**`; test mới `Tests/EditMode/ReceptionArt10B2Tests.cs`; 4 guard lịch sử `EnvironmentFoundationTests.cs`, `ArchitectureRefinementTests.cs`, `Floor03FoundationTests.cs`, `Floor03Power10BTests.cs`; báo cáo và `Documentation/Validation/Prompt10B2/**`. Checkpoint giữ scene/meta, 3.683 component, 30 circuit fingerprints, hash file bảo vệ và bản test trước sửa. Danh sách art cuối kèm byte/hash ở `ImportedAndDerivedFiles.csv`.

