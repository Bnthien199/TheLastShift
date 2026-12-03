# Tài sản và tác quyền 10D.5

Không tải model 3D mới. Tái sử dụng Television 02 — Benny Weimer — Poly Haven, CC0 1.0 Universal, https://polyhaven.com/a/television_02. Nguồn model và file tải đã xác minh trong ../Prompt10D4/AssetLicenses.md và AssetManifest.csv của đợt đó. Tám instance CRT dùng cùng mesh/material gốc, không sửa source FBX hay prefab.

Texture mới Blue Metal Plate — Rob Tuytel — https://polyhaven.com/a/blue_metal_plate, CC0 1.0 Universal. Xác minh tại trang asset, https://polyhaven.com/license và https://creativecommons.org/publicdomain/zero/1.0/. Ba map Diffuse, Normal GL, ARM ở 1K, tổng 1.053.858 byte. MD5/size đã khớp API, SHA-256 từng file trong TextureManifest.csv. Metadata chính thức được giữ trong MetalSourceInfo.json và MetalSourceFiles.json. Powered by Poly Haven.

Map dẫn xuất của project giữ nguồn không đổi. ARM.B → Metallic.R, 1−ARM.G → Smoothness.A, ARM.R → AO.G. Normal GL dạng NormalMap/linear, albedo sRGB. UV mặt vỏ thiết bị theo kích thước 2,5 m của texture. Không có texture 4K mới.

Vỏ thiết bị, chassis lắp module, đồng hồ cơ, kim chỉ, núm xoay, gân/miệng thông gió, ray đỡ, gantry, cụm ống kính và cáp là mesh author cục bộ qua CinematicInteriors10D5Authoring.cs. Không gọi đây là model medical nhập ngoài hoặc gán tác giả bên ngoài. Không dùng primitive GameObject để thay đồ nội thất.

InstrumentReadouts.png là đồ họa tĩnh do project tạo, dùng Liberation Sans đã có với giấy phép SIL OFL trong Assets/TextMesh Pro/Fonts. Không phải camera feed hoặc tính năng giám sát chạy thật. Không lấy ảnh preview của Poly Haven làm ảnh Unity. Các material Hardware, Rubber, Ceramic được author trong project. Không thêm audio, font hoặc package ngoài. CC0 không bắt buộc attribution; giữ nguyên mọi team/audio/CC BY credits hiện có.
