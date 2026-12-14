# Giấy phép tài sản và package

## Unity và TextMesh Pro

Các tệp TMP Essentials được lưu trong `Assets/TextMesh Pro/` đến từ gói TMP Essential Resources của Unity UI `com.unity.ugui` 2.5.0. Kiểm kê bàn giao đối chiếu byte của 37 tệp với gói chính thức. Nhóm sử dụng các tài nguyên Unity này cùng dự án chạy trên Editor hợp lệ, theo Unity Companion License. Thông báo của package ghi bản quyền uGUI © 2015–2020 Unity Technologies ApS. Giấy phép riêng SIL Open Font License của Liberation Sans nằm cạnh font và tiếp tục đi cùng bản chia sẻ. [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) · [Giấy phép Liberation Sans](../Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt)

Các package Unity và glTFast được Unity Package Manager cài theo manifest và lockfile. Nếu Unity hiện thông báo thiếu TMP Essentials sau lần import, kiểm tra Git LFS và tài liệu package trước. Có thể dùng **Window → TextMeshPro → Import TMP Essential Resources** của đúng phiên bản Editor để khôi phục từ gói Unity. Kiểm tra diff trước khi stage vì Unity có thể cập nhật các asset đã có.

## Model, texture và âm thanh

- Model và texture từ Poly Haven thuộc CC0. [Điều khoản Poly Haven](https://polyhaven.com/license) · [Hồ sơ nguồn](../Assets/_TheLastShift/Documentation/EnvironmentAssetLicenses.md)
- Operating Table của shashkinv1ad và Lesser Cyclops Variant Rig của DM-913 thuộc CC BY 4.0. Giữ nguồn, ghi công và mô tả các chỉnh sửa đã nêu trong thông báo đi kèm. [Operating Table](../Assets/_TheLastShift/Documentation/EnvironmentAssetLicenses.md) · [Subject 017](../Assets/_TheLastShift/Documentation/Validation/Prompt10C1/Subject017_AnimationDemo_LICENSE.txt)
- Hồ sơ âm thanh liệt kê 20 clip CC0 và nguồn tải tương ứng. [Giấy phép âm thanh](../Assets/_TheLastShift/Documentation/AudioLicenses.md)

Đối với tài sản mới từ Asset Store hoặc một nguồn có điều khoản theo tài khoản, xác minh quyền dự án, điều khoản nhóm và số ghế trước khi thêm. Với tài sản yêu cầu tài khoản hay giấy phép riêng, từng người tải qua tài khoản được cấp quyền trong Unity Package Manager hoặc theo hướng dẫn chính thức của nhà cung cấp. Quyền truy cập repo Private không cấp quyền cho tài sản của bên thứ ba. [Điều khoản Unity Asset Store](https://unity.com/legal/as-terms)

## Thư viện đọc mã QR

App ECHO Scanner trên Android dùng ZXing.Net 0.16.11 (`Assets/_TheLastShift/Plugins/ZXing/zxing.dll`, bản netstandard2.0 lấy từ gói NuGet chính thức) để đọc mã QR ghép cặp của phòng 204 từ khung hình camera Vuforia. ZXing.Net thuộc giấy phép Apache 2.0, bản quyền Michael Jahn và các tác giả ZXing. Giữ `LICENSE.txt` đi cùng thư viện. [ZXing.Net](https://github.com/micjahn/ZXing.Net) · [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0)
