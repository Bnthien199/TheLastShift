# Tài sản dùng trong Prompt 10B
Ngày kiểm tra/tải: 24/10/2026.

## Concrete Floor Worn 001 — 4 map PBR 1K
- Tác giả: Dimitrios Savva (Photography), Rico Cilliers (Processing).
- Trang nguồn chính thức: https://polyhaven.com/a/concrete_floor_worn_001
- Giấy phép: CC0 1.0; xác minh tại https://polyhaven.com/license và https://creativecommons.org/publicdomain/zero/1.0/.
- Attribution không bắt buộc với asset CC0. Metadata được tra từ API chính thức; ghi nguồn công cụ: Powered by Poly Haven — https://polyhaven.com/.
- Đã tải thật: concrete_floor_worn_001_diff_1k.jpg (118806 bytes), nor_gl_1k.jpg (110906), rough_1k.jpg (181942), ao_1k.jpg (124987). Tổng 536641 bytes.
- MD5 từng tệp khớp metadata nguồn; SHA-256 và URL tải cụ thể trong TextureDownloadManifest.json.txt.
- Unity import: Art/Prompt10B/Textures; 1024², albedo sRGB, normal GL dạng NormalMap, AO/roughness linear. Concrete_MetalSmooth.png là dẫn xuất: metallic R=0, smoothness A=1−roughness, không ghi đè nguồn.
- Dùng trên bậc, soffit, landing và sàn tầng 3 với UV theo kích thước 3 m được công bố trên trang asset.
- Không gọi đây là model 3D nhập ngoài. Đây là texture PBR thật gán lên kiến trúc được author trong project.

## Metal Office Desk — tái sử dụng asset 09B đã có
- Tác giả: Ulan Cabanilla.
- Nguồn: https://polyhaven.com/a/metal_office_desk
- CC0 1.0, bằng chứng nguồn: https://polyhaven.com/license.
- Không tải FBX mới trong 10B. Tái sử dụng MetalOfficeDesk_Combined.asset và MetalOfficeDesk_URP.mat đã nhập và ghi provenance tại Validation/Prompt09B/AssetLicense.md.
- Đặt một bàn ở phòng 301, không tạo dãy bàn giống nhau. Không thay bàn/quầy Reception.

## Vật liệu và hình học sẵn có
Wall_AgedPaint và Metal_Brushed của Prompt06B được clone vào Prompt10B; không sửa material/texture gốc dùng ở các tầng cũ. Không nhận chúng là tài sản ngoại nhập mới hoặc bộ PBR đầy đủ.
Mesh mặt bậc/soffit, lan can ống, fixture có lồng bảo vệ và ống thông gió được author cục bộ, chia theo flight/corridor để giữ culling. Chúng là chi tiết kiến trúc, không phải model đồ y tế chất lượng cao.

## Art-content blocker
Trong project chưa có model giường thí nghiệm, containment apparatus, monitor, trolley, cabinet hoặc ghế y tế phù hợp để thay sạch các placeholder 302–304. Không nhập model y tế chưa xác minh giấy phép; không tạo thêm furniture Cube để giả hoàn tất art.
303 chỉ nhận nền/vật liệu và ánh sáng; containment plinth và reveal marker được giữ. 302/304 vẫn còn nội thất blockout. Cần bộ medical/research props có model, UV, texture và giấy phép rõ ràng trước pass nội thất tiếp theo.
