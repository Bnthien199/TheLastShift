# PROMPT 10D.8 — The Watcher tại phòng mổ 202

## Thay đổi đã lưu

- Chỉ renderer Body của Watcher trong HospitalLevel dùng biến thể URP Lit D8_Watcher_AgedFabric. Renderer này chứa phần hiển thị đầu, cổ, thân, cánh tay và bàn tay của mesh WatcherPresentation. Tint (0,65, 0,68, 0,66) → (0,93, 0,96, 0,93), smoothness 0,16 → 0,27, metallic 0, normal scale 0,55. Giữ map gốc và emission bằng 0. Material gốc và prefab nguồn vẫn khớp checkpoint.
- Dời đèn trần Point hiện có và vỏ đèn về phía đầu phòng. Tâm nguồn sáng (−5,50, 6,845, 8,25) → (−6,12, 6,845, 6,45) m, tầm 7,00 → 5,20 m. Giữ màu RGB (0,65, 0,80, 0,83), lớp chiếu 1, Power ON 5,00 và OFF 0,60. Bán kính ngắn hơn giữ mép xa nhất về phía hành lang ở z=1,25 m và thu hẹp tầm chiếu hai bên. Nguồn nằm dưới diffuser vật lý và đứng yên khi Watcher di chuyển. Housing và diffuser đều không có collider. AudioSource đi cùng diffuser không có clip, âm lượng 0 và Play On Awake tắt.
- 5.241 khối YAML vẫn đủ, chỉ bốn khối thay đổi gồm override material Body, hai vị trí của cụm đèn và tầm chiếu. Các collider, AI, mesh, rig, animation, NavMesh, Subject 017, mạch điện, renderer settings và ambient giữ nguyên.

## Hình ảnh

[Bảng ảnh trước và sau](Validation/Prompt10D8/10D8_Watcher_202.jpg) · [Video PlayMode](Validation/Prompt10D8/10D8_Watcher_Reveal_Chase.mp4) · [Ảnh gốc](Validation/Prompt10D8/NativeCaptures)

Camera 1920×1080 và 1366×768 ở cùng góc cho từng cặp. Cả hai lượt đi vào vùng reveal bằng CharacterController. Watcher đứng ở (−7,50, 4,01, 7,00), bắt đầu Patrol và sau đó Chase. Khung áp sát ghi vận tốc agent 2,33 m/s và dịch chuyển thật hơn 0,55 m từ đầu Chase. Các khung ảnh dùng màu và ánh sáng trong GameView. Video 1366×768 gồm 44 khung ở 20 fps, dài 2,2 giây; clip dùng khung Unity liên tiếp và không có track âm thanh.

- **Reveal và Patrol.** Viền đầu, cổ và vai tách khỏi tường. Đèn nằm phía trước và bên phải Watcher tại điểm reveal, cho vật liệu nhận sáng ở mặt hướng về người chơi. Độ sáng pixel mẫu đầu 12,72 → 79,75, vai 17,92 → 54,23 và tay 8,35 → 26,85 trên thang 8-bit.
- **Chase và áp sát.** Viền đầu và vai vẫn đọc được khi Watcher đổi hướng. Phần thân trước dần chìm, nhất là ở 1366×768 khi đèn pin tắt. Bàn mổ giữ được hình khối. Mặt tủ ở cuối phòng tối hơn vì nằm xa đèn.
- **Mất điện.** Phần ảnh ngoài HUD, đèn pin tắt, có độ sáng trung bình 15,40 → 15,69. Mép đầu thấy mờ dưới mức khẩn cấp của đèn cũ. Thân vẫn chìm và Watcher vẫn Dormant. Đèn pin làm nếp áo và bàn tay hiện rõ hơn.

## Nguồn điện và hồi quy

Mỗi lượt chụp kiểm tra 120 tổ hợp trạng thái mạch gồm 30 mạch × ON/OFF × hai độ phân giải. CSV Power khớp từng byte trước/sau. Scene có 33 đèn. Khi OFF, người chơi vào vùng reveal mà Watcher vẫn Dormant. Đèn pin chỉ bật được sau khi nhặt. Trong tuyến chính, cầu chì và công tắc máy phát được thao tác thật. Fixture chụp ảnh đặt cờ điện để lặp góc máy, còn reveal và chuyển động chạy qua trigger/AI thật.

Hai lượt ảnh, điện và truy đuổi ở cả hai độ phân giải đạt 1/1 mỗi lượt. [XML trước](Validation/Prompt10D8/BeforeCapture.xml) · [XML sau](Validation/Prompt10D8/AfterCapture.xml).

Hồi quy trên cảnh cuối **3/3 ca đạt** bằng Unity Test Framework. [XML hồi quy](Validation/Prompt10D8/NativeRegression.xml).

- **PASS** · CharacterController va tủ 202, khoảng hở thiết bị và dấu hình học Subject 017 giữ nguyên.
- **PASS** · Hai lần bắt thật của Subject 017 qua Retry và New Game, một lần Watcher chase/catch từ điểm đầu kiểm soát. Nhãn GameOver đúng nguyên nhân trong từng lượt.
- **PASS** · Đường đi thật qua ba tầng, máy phát, cầu chì và puzzle, Watcher reveal, chase, mất dấu, trở lại patrol, người chơi thoát và vào Ending.

Tuyến chính hoàn thành **190/190 bước**.

## Hiệu năng Editor

Cùng một Unity Editor, cùng PID 28568, quality PC, DX12, RTX 4050 Laptop. Mỗi lượt lấy 256 frame ở hai độ phân giải và hai trạng thái Power, đèn pin tắt. Camera và cấu hình render khớp. Mỗi đoạn làm ấm 32 frame. Các đoạn đo chạy theo thời gian thực, tách riêng khỏi video và kiểm tra mesh.

| Chỉ số, trung bình / p95 / max | 10D.7 | 10D.8 |
| --- | ---: | ---: |
| Frame Editor (ms) | 5,32 / 5,77 / 7,18 | 5,35 / 5,89 / 7,40 |
| CPU frame (ms) | 5,32 / 5,74 / 7,19 | 5,35 / 5,99 / 7,47 |
| CPU luồng chính (ms) | 3,82 / 4,08 / 5,64 | 3,84 / 4,18 / 5,75 |
| GPU frame (ms) | 1,42 / 1,83 / 1,84 | 1,41 / 1,83 / 1,84 |
| Draw call | 352,00 / 352,00 / 352,00 | 352,00 / 352,00 / 352,00 |
| SetPass | 50,00 / 50,00 / 50,00 | 50,00 / 50,00 / 50,00 |
| Shadow caster | 0,00 / 0,00 / 0,00 | 0,00 / 0,00 / 0,00 |

Draw call, SetPass và số shadow caster giữ nguyên theo từng góc. Cả cảnh dùng 0 shadow caster realtime trong mẫu. GPU FrameTiming khả dụng ở 256/256 mẫu trước và 256/256 mẫu sau. Số GPU là tổng frame. Chưa tách riêng thời gian của từng đèn. Chênh p95 nhỏ, chưa dùng để kết luận tốc độ thay đổi.

## Trạng thái

- **WATCHER SILHOUETTE — CẢI THIỆN RÕ trong reveal và đầu Chase ở cả hai độ phân giải.**
- **ROOM 202 LIGHTING — ĐÃ XÁC MINH. Ưu tiên viền Watcher, phần cuối phòng tối hơn.**
- **POWER SAFETY — PASS** trong các trạng thái đã kiểm.
- **PERFORMANCE — ĐÃ ĐO CÙNG ĐIỀU KIỆN.** Số liệu thuộc Unity Editor.
- **REGRESSION — PASS**
- **VISUAL QUALITY — CHỜ DUYỆT** theo bảng ảnh và video.

Checkpoint 355 tệp tại Checkpoints/Prompt10D8_20261109/Before.zip, đã kiểm CRC và SHA-256 1e183eab046ff61fc688994c2d6403e211a8baa9b2b4c339e2a0fef239fd8ecf. SHA-256 cảnh cuối e7a13e4cbc9d971cd2f4dd61e0fab6aa2b12cc6c3e8f7e43a0bde0de577d0638.
