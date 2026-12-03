# THE LAST SHIFT — Báo cáo 10D.11

Unity 6000.5.6f1 / URP 17.5 · 09/11/2026

| Hạng mục | Kết quả |
|---|---|
| STAIRS 1–2 | PASS đi bộ và sprint cả hai chiều. |
| STAIRS 2–3 | PASS đi bộ và sprint cả hai chiều. |
| LIGHT PLACEMENT | PASS. Bốn nguồn đã được gá và kiểm tại scene cuối. |
| LIGHTING | PASS kỹ thuật. 30 mạch và 33 Light, kiểm đủ OFF/ON và OFF sau Retry. |
| COLLISION | PASS các đường thử. Hai tay vịn chặn đúng khi đẩy ngang. Có đoạn rời mặt bậc ngắn khi đi xuống. |
| GAMEPLAY PRESERVATION | PASS. Tuyến chơi qua ba tầng, generator, keypad 1408 và Ending. |
| VISUAL QUALITY | Nẹp, gá và hướng đèn nhìn thấy rõ hơn ở vùng nhận sáng. Chờ người dùng duyệt độ tối. |

## Lỗi trong scene và vị trí mới

- **Mạch 8, `Stairwell`.** Point đứng giữa khoảng rỗng, cách tâm tấm khuếch tán cũ 3,05 m và không có tham chiếu diffuser. Vỏ ở Y=7,40 trong khi mặt trần trên cùng ở Y=11,50. Dời vỏ xuống mặt dưới chiếu nghỉ phía trên tại Y=5,75. Dùng Spot tại mặt phát, thấp hơn tâm diffuser 25 mm, hướng xuống vế và nền. Thêm chính diffuser đó vào mạch 8 để sáng theo generator.
- **Mạch 18/19/20.** Sau khi xoay vỏ ở bản cũ, ba đèn đều bị đặt lại tại local `(0,0,0)`, nằm giữa hình chiếu của thân và lồng đèn. Ở phía Đông, vỏ dùng cùng hướng gá với phía Tây khiến mặt ống quay về tường. Vỏ SoffitWash còn cách mặt trong tường dưới khoảng 0,26 m và chiếu ngược lên lõi thang. Xoay các vỏ nằm ngang, mặt phát quay vào vế. Đặt ba emitter ở local Y=−0,103, ngoài lồng. Dời SoffitWash tới sát tường Tây, trước các cổ bậc đầu của vế dưới, để rọi được mặt bậc nhìn từ cửa vào.
- Các nguồn gắn tường giữ parent scale `(1,1,1)`, culling mask `−1` và cấu hình không đổ bóng realtime. Nguồn 8 và 20 dùng receiver mask 16 của cụm dưới. Cụm 2–3 giữ bit 2 và bit 1 của đèn pin, bỏ bit 16 cũ trên các renderer riêng của tầng trên. Spot hướng xuống và tách layer giúp giảm chiếu xuyên sàn của Point cũ.
- Đã đọc đủ 33 nguồn trong scene. Đèn hành lang và đèn pin vẫn có thể góp sáng gần cửa nối. Các nguồn hành lang, directional, Room 202 và Room 303 giữ thông số 10D.10. Bảng đèn ghi hierarchy, transform world/local, scale, hướng, type, cone, range, masks, culling, shadow, diffuser và mạch.

| Mạch / nguồn | Vị trí world trước → sau | Euler world trước → sau | Range trước → sau | OFF / ON trước → sau |
|---|---|---|---|---|
| 8 / `Stairwell` | (3.0000, 6.8000, -9.0000) → (3.0000, 5.6270, -13.0500) | (0.000, 0.000, 0.000) → (33.708, 16.645, 0.000) | 12 → 10.5 | 2 / 10 → 2 / 13 |
| 18 / `F3_StairWest_Light` | (-0.6500, 7.3500, -8.5000) → (-0.5470, 7.0800, -8.5000) | (50.477, 90.000, 0.000) → (35.541, 35.025, 0.000) | 4 → 6.4 | 0.025 / 12 → 0.025 / 17.5 |
| 19 / `F3_StairEast_Light` | (6.6500, 9.3500, -8.5000) → (6.5720, 9.1500, -8.5000) | (50.477, 270.000, 0.000) → (28.485, 320.369, 0.000) | 4 → 6.35 | 0.025 / 12 → 0.025 / 17.5 |
| 20 / `F3_StairSoffitWash_Light` | (6.4000, 3.8000, -10.5000) → (-0.5470, 2.6500, -3.6500) | (325.734, 304.592, 0.000) → (27.202, 154.546, 0.000) | 8 → 6.8 | 0.015 / 8 → 0.015 / 12 |

[Đèn trước](Validation/Prompt10D11/BeforeLights.csv) · [Đèn sau](Validation/Prompt10D11/AfterLights.csv) · [Hình học trước](Validation/Prompt10D11/BeforeGeometry.txt) · [Hình học sau](Validation/Prompt10D11/AfterGeometry.txt)

## Hình học và vật liệu

- Thêm nẹp ochre nhám có gân cho cả 40 bậc, mảng số và mũi tên theo hướng đi ở hai chiếu nghỉ giữa, đế gá tay vịn sát tường, nắp bảo vệ lan can thấp và lồng đèn chiếu nghỉ. Biển có lớp sơn tự phát sáng nhẹ để đọc trong tối và không phát ra nguồn Light riêng. Các chi tiết mới thuộc 11 mesh thị giác, tổng 1.958 tam giác. Bốn vật liệu mới dùng chung theo nhóm bề mặt. Tận dụng vết mòn của tường sơn sẵn có.
- Chuyển mặt bậc và chiếu nghỉ sang biến thể bê tông có roughness cao hơn. Dùng lại normal, AO, albedo và bản đồ smoothness 1K của Concrete Floor Worn 001 từ Prompt 10B. Tái sử dụng bản đồ BrushedMetal đã tạo cho dự án. Mesh nẹp, gá và stencil được tạo riêng cho cảnh. [Concrete Floor Worn 001 của Dimitrios Savva và Rico Cilliers](https://polyhaven.com/a/concrete_floor_worn_001) · [Giấy phép CC0](https://polyhaven.com/license)
- Hai cặp vế giữ độ rộng 3,00 m, mặt bậc 0,80 m, cao bậc 0,20 m và các cao độ Y=0 / 2 / 4 / 6 / 8. Các chi tiết thêm chỉ có MeshFilter và MeshRenderer. Collider, CharacterController, cửa, asset NavMesh và mã AI giữ nguyên theo đối chiếu. [Đối chiếu scene](Validation/Prompt10D11/SceneAudit.json)

## Điện, di chuyển và hồi quy

- Scene cuối đạt 3/3 ca hồi quy native và 1/1 ca chụp sau. Ca hành trình sử dụng phím W và Shift trong Unity Input System, quay thân để đổi hướng. Di chuyển qua bậc bằng FirstPersonController và CharacterController. Đo 8639/9432 frame có grounded, đoạn mất tiếp xúc dài nhất 0.066 giây, mức tăng Y trong một frame lớn nhất 0.063 m. Tốc độ ngang đo được tới 3.00 m/s khi đi và 5.00 m/s khi chạy. Hai phép đẩy ngang xác nhận tay vịn chặn nhân vật.
- 30/30 mạch đúng ở OFF, 30/30 ở ON qua generator sau hai cầu chì và 30/30 về OFF qua Retry. Đèn pin bật được trên đường thang và trở về OFF sau Retry. Bốn đèn kiểm bám vỏ và hướng phát, 33 Light qua mọi trạng thái.
- Hai agent có type riêng. NavMesh query của Watcher nhận tầng 2 và từ chối tầng 3. Query của Subject 017 nhận tầng 3 và từ chối tầng 2. Tuyến native qua ba tầng kiểm hành vi quái, vật phẩm và khóa cửa theo tiến trình. Tuyến gốc đạt 190/190 bước trong 178.66 giây, gồm 1408 và lối ra. Ca Ending kiểm Skip, Replay và quyền camera. Kiểm tra scene trả 0 script thiếu và 0 prefab mất nguồn. Unity Console sau kiểm thử trả 0 lỗi và 0 cảnh báo. [Kiểm thử](Validation/Prompt10D11/NativeRegression.xml) · [Di chuyển và điện](Validation/Prompt10D11/Traversal.txt) · [Tuyến chơi](Validation/Prompt10D11/RegressionEvidence/Prompt10D1/LiveCriticalPath.txt)

## Ảnh trước/sau và hiệu năng

- [Cầu thang 1–2](Validation/Prompt10D11/10D11_Stairs_12.jpg) · [Cầu thang 2–3](Validation/Prompt10D11/10D11_Stairs_23.jpg)
- Có 64 ảnh gốc 1920×1080 từ camera người chơi trong PlayMode. Cùng tọa độ, hướng, FOV, chất lượng và trạng thái đèn cho mỗi cặp. Ca chụp đặt vị trí camera và trạng thái điện có kiểm soát để so hình. Ca traversal riêng chạy bằng bàn phím qua CharacterController thật. [Ảnh và nhật ký máy](Validation/Prompt10D11/NativeCaptures)
- Ở chân vế 1–2, tỷ lệ mẫu pixel vùng giữa trên mức luma sRGB 0,10 tăng từ 43,95% lên 56,57% khi có điện và tắt đèn pin. Ở góc nhìn xuống vế 2–3, chỉ số giảm từ 63,31% xuống 38,08% do ánh sáng tập trung hơn vào mặt bậc. Các góc chụp khi mất điện tối hơn. Đây là số đo từ ảnh đã render. [Số đo ảnh](Validation/Prompt10D11/Metrics.json)

Mỗi bản có 288 mẫu ở sáu góc chính, điện ON và đèn pin OFF. Cùng Unity Editor, 1920×1080, chất lượng PC, RTX 4050 Laptop / Direct3D12. Thống kê tam giác active lúc khởi tạo gồm các mesh khác trong scene. Tam giác vẽ lấy từ bộ đếm GameView. Chênh lệch số đếm toàn scene không phải số tam giác art được thêm.

| Chỉ số | Trước | Sau |
|---|---:|---:|
| Renderer active khi khởi tạo | 854 | 865 |
| Triangle instances từ mesh active khi khởi tạo | 18188671 | 18673866 |
| Vật liệu active riêng biệt | 83 | 87 |
| Draw calls (mean / p95 / max) | 634.833 / 1649.000 / 1649.000 | 653.500 / 1662.000 / 1662.000 |
| SetPass (mean / p95 / max) | 62.833 / 98.000 / 98.000 | 69.500 / 104.000 / 104.000 |
| Tam giác được vẽ (mean / p95 / max) | 600341.333 / 1648908.000 / 1648908.000 | 603644.000 / 1652340.000 / 1652340.000 |
| CPU frame ms (mean / p95 / max) | 5.529 / 6.209 / 7.196 | 5.607 / 6.298 / 7.634 |
| Main thread ms (mean / p95 / max) | 3.838 / 4.390 / 5.166 | 3.900 / 4.397 / 5.938 |
| GPU frame ms (mean / p95 / max) | 1.815 / 2.124 / 2.318 | 1.869 / 2.183 / 2.417 |
| Editor frame ms (mean / p95 / max) | 5.531 / 6.221 / 7.362 | 5.615 / 6.366 / 7.619 |

[Phân phối theo cụm thang](Validation/Prompt10D11/Metrics.json)

## Khôi phục và giới hạn

- Checkpoint `Checkpoints/Prompt10D11_20261109/Before.zip` chứa 423 tệp gốc. SHA-256 `09cca87274397d67c95e5d429f7dff459b3bc21e3d92625bdfe45b2c6b9b8789`. Bản sửa chỉ lưu vào HospitalLevel, thư mục art 10D.11 và hai ca kiểm PlayMode.
- Lượt chụp đầu vướng bộ đếm mesh khi gặp renderer biển chữ. Đã sửa ca đo và chụp lại trên scene gốc. Unity tự ghi lại 14 trường mặc định của Subject 017 trong lượt lưu scene. Đã khôi phục chính xác khối dữ liệu cũ trước khi chạy kiểm thử cuối. [Lượt chụp ban đầu](Validation/Prompt10D11/BeforeInitialCapture.xml)
- Các khoảng ngoài vùng đèn cố định vẫn tối, nhất là khi mất điện. Biển ở tường xa đọc rõ nhất khi chiếu đèn pin. Đánh giá ở Editor, chưa có phép đo khung hình standalone.
