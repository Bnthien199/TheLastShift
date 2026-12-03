# PROMPT 10B.4 — Floor 2 Medical Environment

Ngày 27/10/2026. Unity 6000.5.6f1 / URP 17.5. Scene `HospitalLevel.unity`.

**Technical PASS trong phạm vi focused/native. Overall PARTIAL; VISUAL ACCEPTANCE PENDING USER REVIEW.** Không build Windows, không đóng gói, không triển khai Subject017.

## Kết quả theo khu vực

- **202:** nhập và dùng model Operating Table thật ở đúng anchor `(-5.5,4,9)`, gồm bàn tư thế ngả/nhấc lưng theo model gốc và cụm đèn/thiết bị phía trên. Thêm liên kết treo trần, hai cart, monitor bệnh nhân và tủ PBR; bổ sung collision cho cart/oxygen/IV cũ. Loại phần nhìn bàn/đèn cũ và monitor nổi/chồng tủ; giữ spawn/reveal/đường thoát Watcher. **Chưa có máy gây mê/respiratory riêng đã nhập.**
- **205:** giường chi tiết tái dùng với hardware/đai giữ; tủ thật dưới escape key, khung monitor 3D chứa đồ họa ECG gốc, tủ quan sát phụ; cart/oxygen/IV hiện có nhận collision. Photograph017, key, cảnh báo và dữ liệu truyện giữ nguyên. Chưa có model giường containment độc quyền; chất lượng vật liệu vải/nhựa vẫn cần duyệt.
- **201:** thay visual hai giường; thêm giường overflow đặt ngang, cart, IV, rèm có thanh treo lên trần, panel y tế và vật tư. Giữ trục đọc hồ sơ/code 1408. Bàn hồ sơ/tủ phụ cũ còn là phần yếu.
- **203:** bốn module Metal Office Desk có UV/PBR tạo hai dãy workbench; monitor hướng đúng về người dùng, đồ họa gốc trong khung, phím/vial và hộp vật tư. Giữ keypad/entry. **Chưa có microscope/analyzer chuyên dụng phù hợp đã nhập**, không gọi hộp vật tư là máy phân tích.
- **204:** hai bàn thật, ba monitor có bố cục đồng nhất, đồ họa điều khiển cũ khớp khung mới; tủ điện/vật tư và phụ kiện tường thay hộp xanh thô. Console tương tác vẫn giữ root/vị trí/quyền progression. Rack máy chủ chuyên dụng và một số tường vẫn thưa.
- **Corridor02:** cart và ghế băng trong hốc ven tường; tái dùng signs/vent/pipes cũ và nâng mặt sàn PBR. Giữ đường giữa cho truy đuổi. Density dừng ở mức có kiểm soát; chưa làm đầy mọi khoảng trống.

| Nhóm mới | Renderer | Collider mới | Triangle instances |
|---|---:|---:|---:|
| Operating202 | 7 | 5 | 79,924 |
| Isolation205 | 6 | 4 | 37,708 |
| PatientWard201 | 11 | 4 | 28,192 |
| Laboratory203 | 10 | 0 | 33,382 |
| Control204 | 11 | 2 | 26,026 |
| Corridor02 | 2 | 2 | 2,886 |

## Asset, import và giấy phép

**Operating Table — shashkinv1ad**, [nguồn gốc Sketchfab](https://sketchfab.com/3d-models/operating-table-e3a4512227d34b098e2ef0d11c8a80fd), [bản FBX AiZity](https://aizity.com/assets/free-3d-model-download/operating-table-3d-model), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Giấy phép đối chiếu bằng metadata API công khai của tác giả và CREDITS.txt trong ZIP. Người dùng tự tải ZIP sau đăng nhập vào Assets; agent kiểm tra CRC, giải nén và giữ file nguồn. Không vượt đăng nhập.

Import Unity thực sự: **45,868 triangles**, 3 submesh/material, UV hợp lệ, 11 texture nguồn 1K. Bake đúng unit/axis của FBX vào mesh mới; 3 material URP/Lit, Base Color sRGB, Normal linear, Metallic=glTF MR.B, Smoothness=1−MR.G. Ghép texture slot theo metadata viewer/FBX; giữ alpha của material01, cull theo nguồn; không tự bịa AO. Tắt emission cố định để không tạo nguồn sáng luôn bật. Không thêm light/shadow. [HeroImport.txt](Validation/Prompt10B4/HeroImport.txt).

Tái dùng model/texture đã có: Metal Office Desk, Drawer Cabinet, Painted Wooden Bench (Poly Haven CC0); bộ giường/cart/IV/monitor/panel/hộp tự dựng từ 10B.3B. Không tải/nhận là đã nhập model gây mê hay máy phân tích. Tổng thư mục art mới **41 file không tính meta, 30,755,459 byte**. [AssetManifest.csv](Validation/Prompt10B4/AssetManifest.csv), [ScenePropInventory.csv](Validation/Prompt10B4/ScenePropInventory.csv).

Attribution đầy đủ lưu tại [EnvironmentAssetLicenses.md](EnvironmentAssetLicenses.md) và `Art/Prompt10B4/Imported/OperatingTable/CREDITS.txt`. **Bản phát hành tương lai dùng model phải kèm notice này hoặc attribution tương đương trong README/license bundle.** EndingCredits.json và cinematic hiện tại không đổi. Windows hiện có chưa chứa thay đổi này.

## Visual replacement / collision / navigation

Ẩn **33 renderer proxy cũ**, giữ root; hai mesh gộp cũ chỉ bỏ **21,911 + 128 triangles** trong vùng đồ tầng 2 được thay. Giữ buffer vertex/UV/normal và mọi triangle ngoài tầng 2. Tám mặt sàn (5 phòng, hành lang và 2 hốc) dùng PBR worn tile với UV theo mét; không đổi vertex/collider sàn, layout hay vị trí gameplay. Màn hình cũ được trích UV/đồ họa gốc để đặt đúng lên khung mới. [ReplacedVisuals.txt](Validation/Prompt10B4/ReplacedVisuals.txt), [CombinedMeshPreservation.txt](Validation/Prompt10B4/CombinedMeshPreservation.txt).

**17 BoxCollider mới**, **13 collider proxy gốc được chỉnh bounds** cho mesh mới; dùng lại compound collider của các giường cũ. Không chồng thêm collider lên desk/console/cart đã có proxy tương ứng; không thêm Rigidbody/MeshCollider. Hộp/paper nhỏ trên bàn và rèm mềm giữ non-blocking.

**11 NavMeshObstacle box carving cục bộ** chỉ ở đồ lớn có vùng an toàn giao NavMesh cũ; CSV ghi mẫu vị trí chứng minh cần tránh. Đây là component tránh đồ tĩnh, không sửa AI, speed/perception hoặc file NavMesh đã bake. Không bake lại. Các link patrol gốc đều `PathComplete`. [NavMeshNeed.csv](Validation/Prompt10B4/NavMeshNeed.csv), [NativePatrolPaths.csv](Validation/Prompt10B4/NativePatrolPaths.csv).

## Chi phí thực tế

| Chỉ số | Trước | Sau |
|---|---:|---:|
| GameObject | 1,471 | 1,553 |
| Component | 4,496 | 4,700 |
| Renderer components | 1,052 | 1,099 |
| Renderer đang bật | 771 | 785 |
| Triangle instances đang bật toàn scene | 1,003,868 | 1,189,551 |
| Material đang dùng | 56 | 57 |
| Texture đang dùng | 58 | 66 |
| Collider components | 529 | 546 |
| Collider đang bật | 522 | 539 |
| NavMeshObstacle cục bộ | 0 | 11 |
| Light | 33 | 33 |

Tăng **185,683 triangle instances (+18.50%)**, giữ nguyên trần **1,200,000 triangles / 1,200 renderer components**; không nâng budget để qua test. Đây là số toàn scene đang bật, không phải GPU triangles sau culling. Texture Editor estimate **132,470,732 → 157,666,169 byte**; không coi là VRAM/player benchmark. Shared mesh/material và nhóm theo phòng; chưa có frame-time standalone, **không chứng nhận 60 FPS**. Carving có chi phí cập nhật ban đầu; chưa đo spike CPU ở executable.

## Kiểm tra đã chạy

- Compile thành công; **144/144 EditMode PASS**, 16.48s: 8 test mới (bảo toàn transform/runtime/tầng1/tầng3, collider, asset UV/PBR, budget, doorway/story approaches) cùng nhóm chức năng inventory/puzzle/door/UI/Watcher/power. Trần legacy giữ nguyên, chỉ tách root art 10B4 khỏi phép đếm legacy và áp budget toàn scene hiện có.
- **11/11 PlayMode PASS**, 27.43s: Pause/Settings/audio persistence, freeze/resume, overlay, ending/Skip/Replay/Menu và GameOver authority.
- **202/202 native steps PASS**, 190.09s. Phần physics đầu dùng một CharacterController QA sao chép chính xác thông số player trên collider thật trong scene; sáu phép đẩy 202/table, 205/bed, 201/overflow, 203/bench, 204/console, corridor/cart đều bị chặn. Probe không làm progression/reveal thay đổi và đã hủy. [NativeCollisionSummary.txt](Validation/Prompt10B4/NativeCollisionSummary.txt).
- **33 box shapes** (đồ mới + proxy/bed cũ) trúng ray cả bốn mặt, đúng collision layer; năm doorway không bị đồ mới chiếm. **6/6 link patrol complete** với carving.
- Tiếp theo player thật đi liên tục bằng CharacterController.Move và interaction raycast: đủ 101–105 và 201–205, flashlight/keycard/fuse/generator, tất cả 30 circuit OFF/ON, clue201/1408, console204, escape key và **Document_photograph_017**, Watcher Chase/Search/Patrol tự nhiên, vòng 301–304 tùy chọn rồi về, exit/Completion. Không teleport player hay thêm inventory/flag để vượt progression.
- Source scene save/reload sạch; **0 missing script / 0 broken prefab / 0 validation issue**. Console cuối native: **0 error / 0 warning**. Không có cảnh báo NavMesh trong lượt native cuối; không nhận là đã sửa căn nguyên warning khởi tạo lịch sử.
- **541/541 hash file được bảo vệ khớp ban đầu**: gameplay scripts, resources/credits, audio, prefab, art cũ, pipeline và ProjectSettings. Mọi component gốc 4,496 còn tồn tại; các transform/owner gameplay, 30 circuit, Floor1 art, Floor3/future Subject017 giữ nguyên. Test Runner tạm đổi tùy chọn Enter Play Mode; đã khôi phục và xác minh đúng SHA-256 baseline. Checkpoint gốc và proof lưu cùng thư mục validation.

XML/log: `EditModeResults.xml`, `PlayModeResults.xml`, `LiveCriticalPath.txt`, `ColliderSanity.csv`. **Không chạy full suite**; các assertion 07C lịch sử đòi placeholder credits/scene-byte/test-byte cũ đã ghi ở 10B.3B không nằm trong 144 test này, chưa được bảo trì trong lượt này. Không kiểm tra executable/Windows.

## Bằng chứng và file

- [ContactSheet_01_Floor2_Overviews.png](Validation/Prompt10B4/ContactSheet_01_Floor2_Overviews.png)
- [ContactSheet_02_Floor2_Closeups.png](Validation/Prompt10B4/ContactSheet_02_Floor2_Closeups.png)

24 ảnh Unity gốc 1920×1080, cùng camera và Power ON; không đèn chẩn đoán, không đổi exposure hoặc màu hậu kỳ. Before 202 được render lại từ checkpoint khi sửa góc tránh Watcher che bàn; scene tạm đã xóa. Montage chỉ resize để ghép và được so pixel từng ô. Native GameView bổ sung giữ kích thước thực tế; xem [ScreenshotManifest.csv](Validation/Prompt10B4/ScreenshotManifest.csv).

File thay đổi/thêm:

- `Assets/_TheLastShift/Scenes/HospitalLevel.unity`
- `Assets/_TheLastShift/Editor/Floor02Medical10B4.cs`
- `Assets/_TheLastShift/Tests/EditMode/Floor02Medical10B4Tests.cs`
- `Assets/_TheLastShift/Tests/EditMode/EnvironmentFoundationTests.cs`
- `Assets/_TheLastShift/Art/Prompt10B4/**`
- `Assets/_TheLastShift/Documentation/EnvironmentAssetLicenses.md`
- `Assets/_TheLastShift/Documentation/Validation/Prompt10B4/**`
- `Assets/_TheLastShift/Documentation/PROMPT_10B4_REPORT.md`

Phần còn yếu: 202 thiếu máy gây mê riêng; 205 còn dùng kit bed chung; 203 thiếu analyzer/microscope; 204 thiếu server/rack chuyên dụng; một số tường/khoảng trống và độ đọc chi tiết ở góc tối còn hạn chế. Giữ ánh sáng đã duyệt. Mức đầy/đẹp của từng phòng cần người dùng đánh giá hai contact sheet; không nhận ART QUALITY PASS từ kết quả tự động.
