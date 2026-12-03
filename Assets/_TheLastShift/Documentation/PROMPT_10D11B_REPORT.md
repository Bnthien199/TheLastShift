# THE LAST SHIFT — Báo cáo 10D.11B

Unity 6000.5.6f1 / URP 17.5 · 09/11/2026

## Vì sao còn tối

- **Xuống 2 → 1.** Bậc trên cách Stairwell 9,02 m, chỉ còn 1,48 m trước giới hạn range cũ. Tia từ nguồn tới mẫu bậc thông nhưng góc tới mặt bậc khá xiên. Đèn 20 nằm thấp hơn mặt bậc ở đầu xuống và đường tới mẫu cắt cổ bậc. Hai đèn cụm trên bị tách bằng layer và các đường hình học kiểm tra cũng đi qua phần thang phía trên.
- **Xuống 3 → 2 và chiếu nghỉ.** Tâm chiếu nghỉ ở ngoài nón của cả đèn 18 và 19, lệch trục lần lượt 99,32° và 88,45° khi nửa góc ngoài cũ là 70°. Điểm chiếu nghỉ còn nằm ngoài range cũ của đèn 19. Không có shadow realtime từ bốn nguồn này. Các kết quả dò collider cho biết đường hình học, còn phạm vi chiếu thực dùng ảnh Unity. [Đo trước](Validation/Prompt10D11B/BeforeProbe.csv) · [Đo sau](Validation/Prompt10D11B/AfterProbe.csv)

## Chỉnh tại hai bộ đèn hiện có

| Đèn | Range trước → sau | Góc ngoài / trong trước → sau | ON trước → sau |
|---|---:|---:|---:|
| 8 · `Stairwell` | 10,5 → 15,5 m | 146,0 / 104,0 → 146,0 / 116,0° | 13,0 → 19,0 |
| 19 · `F3_StairEast_Light` | 6,35 → 7,4 m | 140,0 / 106,0 → 150,0 / 128,0° | 17,5 → 17,5 |

Đèn 19 giữ tâm phát (6.5720, 9.1500, -8.5000), Euler world đổi từ (28.485, 320.369, 0.000) thành (50.355, 282.547, 0.000) để phủ bậc xuống và chiếu nghỉ. Góc lệch tới chiếu nghỉ còn 54,56°. Đèn 8 giữ hướng và vị trí. Đèn 18 và 20 giữ thông số cũ. Toàn bộ mask, bóng, emitter, vỏ gá, mesh, vật liệu, collider và các hệ thống gameplay khớp bản 10D.11 ngoài bốn khối thông số cho đèn. [Đối chiếu scene](Validation/Prompt10D11B/SceneAudit.json) · [Thông số trước](Validation/Prompt10D11B/BeforeLights.csv) · [Thông số sau](Validation/Prompt10D11B/AfterLights.csv)

## Độ đọc và kiểm thử

- Ở trạng thái điện ON, đèn pin OFF, tỷ lệ mẫu trên mức luma sRGB 0,10 ở vùng bậc/chiếu nghỉ đổi lần lượt **20,56% → 31,81%** (xuống 2 → 1), **52,72% → 62,82%** (xuống 3 → 2), **46,46% → 52,85%** và **0,15% → 25,48%** (hai chiếu nghỉ). Đây là số đo trên vùng ảnh, không phải lux. Ảnh lấy trực tiếp từ camera người chơi trong Unity PlayMode 1920×1080, ghép đúng góc và trạng thái.
- Hồ sơ 10B.2A xác nhận **OFF = 2** là mức khẩn cấp của mạch 8, giữ nguyên qua các bản. Cả bốn giá trị OFF giữ nguyên. Optics dùng chung giữa OFF và ON nên vùng tối có thay đổi nhẹ. Mức tăng luma trung bình lớn nhất trong sáu vùng khi OFF và tắt đèn pin là 0,0055. Đã xem lại khi bật/tắt đèn pin. [Ảnh so sánh](Validation/Prompt10D11B/10D11B_Stairs_Before_After.jpg) · [Số đo ảnh](Validation/Prompt10D11B/Metrics.json)
- Native PlayMode **2/2 đạt**. Bốn gá và hướng phát đạt kiểm tra. Đi bộ/chạy đủ hai chiều ở cả hai cụm, tổng 32 đoạn, có hai phép đẩy ngang vào lan can. Khoảng mất tiếp xúc dài nhất 0,066 giây. Đủ **30 mạch và 33 Light**. Xác nhận 30/30 mạch ở OFF, generator ON và Retry về OFF. Một ca tuyến gốc đạt **190/190 bước** trong 178,57 giây, qua cả ba tầng, keypad 1408 và Ending. [Kết quả Unity](Validation/Prompt10D11B/NativeRegression.xml) · [Điện và di chuyển](Validation/Prompt10D11B/Traversal.txt)
- Kiểm tra cách đếm tam giác. 18673866 là tổng triangle instances của mesh active lúc nạp. 603644 là trung bình do `UnityStats.triangles` ghi trong 288 frame GameView tại các góc thử. Hai chỉ số giữ nguyên giữa hai bản và đo hai thứ khác nhau.

## Giới hạn và khôi phục

Các bậc sát mép bắt đầu xuống 2 → 1 và biển xa vẫn tối hơn giữa vế. Độ tối còn chờ người dùng duyệt. Checkpoint ở `Checkpoints/Prompt10D11B_20261109/HospitalLevel_10D11.unity`. SHA-256 `93c2c8a94b890e1ea62ec7c8288a5e0afd6127bb5c654bd08c93718b750a7f07`. Ảnh gốc và log đo ở `Logs/Prompt10D11B/`.
