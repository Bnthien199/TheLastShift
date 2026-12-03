# SUBJECT 017 — nguồn model và giấy phép

Ngày kiểm tra: 28/10/2026.

This work is based on **[Lesser Cyclops Variant Rig](https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0)** by **[DM-913](https://sketchfab.com/SuperKapoo913)**, licensed under **[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)**.

Nguồn xác minh: `Source/LesserCyclops_DM913/license.txt`, metadata tác giả trong `scene.gltf` và metadata công khai của trang gốc. Người dùng tải ZIP qua trang chính thức; không lấy dữ liệu từ viewer hoặc vượt đăng nhập.

CC BY 4.0 cho phép sử dụng thương mại, sửa đổi và phân phối với điều kiện ghi công, dẫn giấy phép và nêu thay đổi. Giữ tệp này cùng prefab/asset khi chia sẻ. Tác giả gốc không bảo chứng dự án THE LAST SHIFT.

Thay đổi cho bản SUBJECT 017: chuẩn hóa tỉ lệ và hướng; tạo bản mesh/bind pose tương đương trong hệ tọa độ Unity với scale dương; giữ topology, UV và skin weights; vật liệu URP Lit, sắc da lạnh, chuyển kênh roughness sang smoothness không phá texture gốc; sáu clip skeletal mới và Generic Avatar. Clip `Lurk` gốc vẫn nằm trong source, không được gọi là sáu animation mới.

Ghi công hiện trong giao diện cảnh `Subject017Preview` và nhãn video demo. HospitalLevel và ending chưa dùng model này; khi tích hợp/phát hành ở 10C.2, phải đưa dòng ghi công đầy đủ ở trên vào credits/tài liệu đi kèm bản game. EndingCredits.json và audio credits hiện tại được giữ nguyên.

ZIP người dùng: `Assets/lesser_cyclops_variant_rig.zip`, 4.598.289 byte.
SHA-256: `42a22060f8487eb24749a517679c16e23b53ae1da4f99d81e6cb2f81c2a516de`.
CRC toàn bộ ZIP: PASS trước import.

Bộ nhập: Unity glTFast 6.20.0, gói chính thức `com.unity.cloud.gltfast`, giấy phép Apache-2.0 nằm trong package. Không cài mã thực thi từ ZIP model; ZIP chỉ có glTF, BIN, PNG và license.txt.
