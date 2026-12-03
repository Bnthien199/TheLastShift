# Nguồn asset tầng 3 — Prompt 10B.5

Ngày 27/10/2026. **Không tải hay nhập model bên ngoài mới trong 10B.5.** Tái sử dụng các file đã có; không nhận công mua/tải thêm tài sản. Không dùng FBX bàn mổ CC BY của 10B.4 cho tầng 3.

| Tài sản nguồn | Tác giả / phép dùng | Nguồn và evidence đã có | Dùng trong 10B.5 |
|---|---|---|---|
| Metal Office Desk | Ulan Cabanilla / Poly Haven CC0 | https://polyhaven.com/a/metal_office_desk ; `../Prompt09B/AssetLicense.md`, `../Prompt10B2/AssetLicenses.md` | Bàn 301, console 302; mesh tối ưu riêng, giữ material/texture nguồn |
| School Chair 01 | Ethan Place / Poly Haven CC0 | https://polyhaven.com/a/SchoolChair_01 ; `../Prompt10B2/AssetLicenses.md` | Ghế vận hành 302; derivative 4cm grid, cần người dùng duyệt chất lượng cận cảnh |
| Painted Wooden Bench | Kirill Sannikov / Poly Haven CC0 | https://polyhaven.com/a/painted_wooden_bench ; `../Prompt10B2/AssetLicenses.md` | Chỉ thử trong bản đầu 302; đã thay bằng School Chair, không còn dùng trong scene tầng 3 |
| HospitalBed, MedicalCart, Monitor, IVStand, OxygenCylinder, SteelRack, ArchiveBox, BreakerCabinet | Mesh tác giả nội bộ project từ 10B.3B; không phải model bên ngoài vừa tải | `Assets/_TheLastShift/Editor/Floor01Density10B3B.cs`, `Art/Prompt10B3B/Meshes/` | Derivative riêng và mesh ghép theo phòng; không sửa nguồn/tầng 1–2 |
| Concrete Floor Worn 001 | Dimitrios Savva và Rico Cilliers / Poly Haven CC0 | https://polyhaven.com/a/concrete_floor_worn_001 ; `../Prompt10B/AssetLicenses.md` | Giữ nguyên bộ sàn/tường 10B hiện có; không sao chép texture |
| PBR/metal/enamel/fabric/paper hiện có | Material nội bộ / nguồn đã ghi trong các pass trước | `Art/Prompt06B/Materials/`, `Art/Prompt10B/Materials/`, `Art/Prompt10B3B/Materials/` | Shared materials, không đổi asset nguồn |
| Nhãn ECHO-017 | Glyph từ LegacyRuntime.ttf có sẵn Unity | Atlas alpha bake trong Editor; RGB trắng để URP/Lit đọc đúng | Một atlas nhỏ mới + material alpha-cutout có chiếu sáng; không thêm Canvas/TextMesh runtime/light |

Giấy phép Poly Haven: https://polyhaven.com/license ; CC0 1.0 https://creativecommons.org/publicdomain/zero/1.0/ . Không yêu cầu attribution CC0; giữ provenance. UV, thứ tự submesh và texture nguồn được giữ ở derivative; vertex clustering chỉ dùng tầng 3, grid/max dịch chuyển và triangle trước/sau nằm trong `MeshOptimization.csv`. Không đánh dấu texture giả thành normal/AO mới. Model nội bộ không được mô tả là asset y tế thương mại đã nhập.
