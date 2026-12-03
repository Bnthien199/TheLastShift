# Nguồn bản tối ưu 10B.6

27/10/2026. Không tải tài sản hoặc package mới. Không đổi texture, material, importer hoặc giấy phép nguồn.

- Drawer Cabinet — Ulan Cabanilla, https://polyhaven.com/a/drawer_cabinet ; CC0, https://polyhaven.com/license . Source đã xác minh ở `../Prompt10B2/AssetLicenses.md`; derivative giữ UV, normal và tangent, grid 0,5mm. Tủ escape key trong nhóm hero205 được giữ nguyên.
- Binder Notebook — DaDrood, https://polyhaven.com/a/binder_notebook ; cùng CC0. Source và texture đã có từ10B.2, không nhận là tải mới.
- Các mesh zero-area khác là mesh đã author trong project qua các pass trước; chỉ bỏ tam giác cross product bằng0 và compact buffer. Không gán nhãn CC0 cho toàn bộ mesh nội bộ.
- Operating Table CC BY4.0, Watcher, nhóm Isolation205 và Experiment303 giữ nguyên. Attribution CC BY hiện có vẫn trong `Documentation/EnvironmentAssetLicenses.md`; không đổi EndingCredits.json.

`OptimizationAssetManifest.csv` ghi source/hash và sai lệch tối đa thực tế. Source mesh/FBX/maps và bằng chứng license trước đó khớp hash checkpoint. Không thêm normal/AO/roughness giả, không giảm độ phân giải texture. Hai phương án chia vùng bị loại có code/CSV/profile giữ trong checkpoint và evidence; 74 mesh thử không còn tham chiếu đã được dọn khỏiArt, không có trong scene cuối.
