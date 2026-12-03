# 10D.14 · Cụm chuyển bệnh và các bề mặt tầng 2

**HospitalLevel đã lưu. Kiểm chứng kỹ thuật đạt 7/7 bài hồi quy. Mỹ thuật chờ người dùng duyệt trong game.**

## Khi đi theo tuyến chính

Ở C02, bản 10D.13 chủ yếu lộ đầu ghế nâu đỏ. Bản mới đặt một cáng chuyển bệnh gấp tựa tường ngay trên ghế. Mặt vải quay về phía người đến từ phòng mổ. Quai lộ ở đầu khung, mép khăn rủ chéo và đai ngang chia dáng đứng khỏi đường tay vịn. Từ khoảng 13 m, vật thể chỉ chiếm một phần nhỏ của khung hình. Có thể đọc dáng đứng trước, tới gần mới phân biệt được vải và quai. [Bốn cặp ảnh C02](Validation/Prompt10D14/01_C02.jpg)

Chỉ chỉnh hướng đèn trần **Corridor2_2**, từ chiếu thẳng xuống sang nghiêng **28°** về cụm ghế. Hướng thế giới mới x +0,376 / y −0,883 / z −0,282. Lượt thử đầu cho thấy vải nhìn dọc như một cạnh mảnh. Cả hướng nhận sáng của vải và góc chiếu đã được chỉnh. Đèn vẫn ở (9 / 6,9 / 0), công suất OFF 0,02 và ON 1,95, tầm 6,8 m, góc ngoài/trong 116°/78°, không đổ bóng. Bài kiểm tra máy phát ghi nhận mạch số 5 lần lượt ở 0,020 → 1,950 → 0,020 sau Retry. Số đèn, emission và 30 mạch giữ nguyên. [Nhật ký các mạch](Validation/Prompt10D14/Traversal.txt) Trong vùng ảnh bao quanh nửa trên của cáng ở 13 m, độ sáng ảnh trung bình đổi từ 7,92 lên 30,42/255. Ở 8 m, giá trị tương ứng là 17,79 và 45,49/255. Vùng đo gồm cả nền giữa các quai. [Tọa độ vùng đo](Validation/Prompt10D14/Measurements.json)

| Khu vực | Xử lý và lý do |
|---|---|
| C02 | Hai mảng tường đối diện trên đường đến ghế dùng hai bề mặt sơn nội bộ khác nhau. Mảng ẩm thấp nằm ở chân tường phía nam. Khu cửa và tim hành lang giữ nguyên. |
| 203 | Thay mẫu bong lặp ở tường bắc bằng sơn hai tông đã dùng trong bệnh viện. Vệt thấm hẹp nối vùng ẩm sát chân tường sau bàn, chừa phần tường sạch quanh bảng. Giữ nguyên máy ly tâm, bàn và khoảng sàn trống. |
| 205 | Tường bắc sau đầu giường dịu hơn, hư hại tập trung thấp. Thay hai vệt quệt lớn ở sàn bằng ba lần tiếp xúc ngắn dần, từ điểm cạnh bánh giường (x 25,57 / z 9,15) ra lối đi. Giữ dấu trên nếp vải. |
| 202 | Dồn vết rộng nhất về chân bàn (x −4,98 / z 8,57). Hai vết ngắt, hẹp dần về phía cửa. Giữ dấu đã bám mặt bàn và khay. |
| 303 | Đã xem từ cửa và khi di chuyển ngang cạnh giường. Đầu đai, mép nệm và dấu tiếp xúc đã có quan hệ rõ, vạch cảnh giới vẫn đọc được. Giữ nguyên phòng. |

[Ảnh tường và phòng 203](Validation/Prompt10D14/02_Tuong.jpg) · [Góc vào phòng và góc xiên 202/205](Validation/Prompt10D14/03_TiepXuc.jpg) · [Mất điện, bật đèn pin](Validation/Prompt10D14/04_MatDien.jpg)

## Bằng chứng và phạm vi

37 cặp ảnh mới từ camera người chơi, 1920×1080, FOV 75°. Tọa độ, trạng thái điện, đèn pin, chất lượng và kích thước khớp từng cặp. Sai khác góc quay lớn nhất theo log làm tròn là 0,0011°. Ảnh tổng hợp chỉ thu nhỏ và đặt nhãn ngoài khung. Ảnh gốc nằm trong `Logs/Prompt10D14/Before` và `After`.

Hai lượt đi thử dùng CharacterController với va chạm hoạt động và camera người chơi. Đi liên tục **13 m** qua C02, thêm **1,05 m** từ bốn góc vào 202/203/205/303 và **0,32 m** ngang ở mỗi vị trí tiếp xúc 202/205/303. Cả tám đoạn đạt đích, ghi nhận 0 va chạm bên trên mỗi lượt. Phần cáng mới nằm trong x 11,450–12,328 m, y 4,796–6,301 m và z −2,493 đến −1,819 m. Điểm gần nhất vẫn cách đường tâm của đoạn đi thử (z −0,64 m) ít nhất 1,17 m. Khi dịch ngang, dấu sàn và mép vải giữ vị trí tương đối với chân bàn hoặc giường trong các khung đã xem. [Ảnh chụp trong lúc di chuyển](../../../Logs/Prompt10D14/After/Walk/) Mỗi đoạn bắt đầu tại vị trí QA đặt trước. Trạng thái mất điện ở tầng trên được đặt để đối chiếu ảnh. Đây là thử nghiệm PlayMode tự động. [Trước](Validation/Prompt10D14/Before_Walk.csv) · [Sau](Validation/Prompt10D14/After_Walk.csv)

Năm biến thể mesh dùng renderer và atlas sẵn có. Thêm ròng **2.430 tam giác** trong dữ liệu mesh, **0 renderer, 0 material mới, 0 texture mới, 0 collider**. Bốn renderer tường đổi vật liệu. Khi mở lại scene, Unity đếm 33 đèn, 0 script bị mất. Kiểm tra Console cuối lượt trả về 0 mục lỗi hoặc cảnh báo. Hai tia kiểm tra dọc tim cửa 203 và 204 ở độ cao y = 5,45 m đi hết 3 m từ hành lang mà không chạm collider đặc, giữa các cột khung cửa có sẵn. Camera, collider, NavMesh, AI, luồng gameplay, S12, S23 và 301 khớp checkpoint. Đối chiếu scene chỉ có năm tham chiếu mesh, bốn tham chiếu vật liệu và một hướng đèn thay đổi. [Chi tiết từng tham chiếu](Validation/Prompt10D14/SceneAudit.json)

## Hiệu năng Editor

Báo cáo 10D.13 từng ghi CPU trung bình 5,58 ms và GPU 1,89 ms sau chỉnh. Bảng dưới dùng **hai lượt đo mới**, cùng Editor PID 27412, RTX 4050 Laptop, Direct3D 12, chất lượng PC, 19 vị trí × 48 khung/lượt, có điện và bật đèn pin.

| Trung bình / p95 / lớn nhất | Trước 10D.14 | Sau 10D.14 |
|---|---:|---:|
| CPU, ms | 5,83 / 7,10 / 29,26 | 5,68 / 7,07 / 8,30 |
| GPU, ms | 1,89 / 2,33 / 3,26 | 1,75 / 2,11 / 2,73 |
| Khoảng cách giữa hai khung hình, ms | 5,82 / 7,12 / 23,84 | 5,68 / 7,03 / 8,30 |

| Số đếm | Trước | Sau |
|---|---:|---:|
| Renderer hoạt động / vật liệu phân biệt | 903 / 93 | 903 / 93 |
| Tam giác mesh hoạt động | 18550697 | 18553127 |
| Tam giác gửi vẽ trung bình | 764375 | 765399 |
| Draw calls trung bình | 652,16 | 652,26 |
| SetPass trung bình | 82,26 | 82,47 |

Mỗi lượt thu được 911 mẫu GPU dương trong 912 khung. Hai lượt đều ghi nhận ba tiến trình mang tên Unity. Số khung có hạn và thời gian Editor chịu ảnh hưởng tác vụ nền. Số đo này chỉ mô tả hai lượt PlayMode. [Số liệu từng khung trước](Validation/Prompt10D14/Before_Performance.csv) · [Sau](Validation/Prompt10D14/After_Performance.csv)

## Hồi quy trên scene cuối

| STT | Bài native PlayMode | Kết quả |
|---:|---|---|
| 1 | MainExitRejectsMissingKeyThroughSceneRaycast | Đạt |
| 2 | RealGeneratorPowersEveryCorridorAndEmissiveSurface | Đạt |
| 3 | NativeWalkSprintAllFlightsAndGeneratorRetry | Đạt |
| 4 | D1PlayableThreeFloorReviewAndEnding | Đạt |
| 5 | D1SubjectWatcherSubjectAcrossRetryAndNewGame | Đạt |
| 6 | CrawlUsesAgentThroughEveryDoorBothDirections | Đạt |
| 7 | FastCrawlUsesAgentThroughEveryDoorBothDirections | Đạt |

Tuyến chơi thực tế đạt **190/190 bước** qua máy phát, cửa, keypad 1408, console và Ending. Subject 017 qua bốn cửa cả hai chiều với hai dáng bò, **16/16 lượt**, độ xuyên bằng 0, khoảng hở nhỏ nhất **77,0 mm**. Ca Watcher trong chu kỳ GameOver dùng vị trí khởi đầu đặt trước. [Kết quả Unity](Validation/Prompt10D14/Regression.xml) · [Tuyến chơi](Validation/Prompt10D14/LiveCriticalPath.txt) · [Chu kỳ GameOver](Validation/Prompt10D14/EnemyGameOverCycle.txt)

**Khôi phục** bằng `Checkpoints/Prompt10D14_20261127/HospitalLevel.unity` (SHA-256 `ae1a787750e923685b2e6365a3818e7d976c4637f029171ebc6d617e8128ca9f`). Kiểm tra lại 203 tệp 10D.13 gồm art, báo cáo, ảnh và bằng chứng. Bản scene cuối có SHA-256 `606301b4f0c998903c598b453a35fcd6104871cdca65aeba8348290bb33b5ca9`. Ở đầu hành lang, cường độ chú ý vào cụm cáng vẫn phụ thuộc hướng nhìn và đèn pin. Mức thuyết phục của vật liệu, dấu tiếp xúc và cảm giác khi chơi trực tiếp chờ duyệt.
