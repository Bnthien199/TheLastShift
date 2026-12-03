# PROMPT 10D.7 — Ánh sáng và vật liệu phòng 202 và 303

## Thay đổi đã lưu

| Đèn hiện hữu | 10D.6 | 10D.7 |
| --- | --- | --- |
| FixtureRoom_202_Diffuser | Point, ON 3,15, OFF 0,60, tầm 7 m, lớp 1 | ON 5,00. Giữ vị trí, màu, tầm, OFF và lớp chiếu |
| F3_Room303_Front_Light | Spot chiếu thẳng xuống, ON 12,00, OFF 0, tầm 4,5 m, góc 150°/115°, RGB 0,72/0,84/0,82, mask 2 | ON 10,20, tầm 5,8 m, góc 140°/115°. Hướng chuẩn hóa (0,3430, −0,7623, 0,5489). RGB 0,78/0,90/0,92, mask 3 |
| F3_Room303_Rear_Light | ON 12,00, OFF 0, mask 2 | Giữ nguyên |

Hai đèn 303 ở mốc gốc chiếu lớp số 2. Skin Subject 017 và mesh thiết bị 10D.6 dùng lớp mặc định số 1. Đèn trước nay chiếu cả hai lớp và hướng từ đèn trần về phía đầu giường và vùng reveal. Đèn sau vẫn tạo mảng tối riêng. Với bán kính 5,8 m và góc ngoài 140°, giới hạn dot hướng về các mặt x ≤ 6,0 (phía 302) và z ≤ 1,5 (Corridor03) lần lượt là 0,3265 và 0,3354, thấp hơn ngưỡng vào nón 0,3420. Đây là kiểm tra biên hình học của tia trực tiếp.

| Vật liệu URP Lit cục bộ | Thông số đã đổi |
| --- | --- |
| Sơn men trên vỏ thiết bị | Tint (0,64, 0,73, 0,67) → (0,75, 0,76, 0,68), smoothness 0,47 → 0,34, normal scale 1,00 → 0,80 |
| Thép của ray, vỏ và xe dụng cụ | Tint (0,40, 0,44, 0,44) → (0,57, 0,60, 0,58), metallic 0,70 → 0,86, smoothness 0,36 → 0,38 |
| Ngàm sơn đỏ ôxít | Tint (0,36, 0,12, 0,062) → (0,47, 0,135, 0,074), smoothness 0,29 → 0,24 |
| Vải đệm 303 | Tint (0,64, 0,65, 0,53) → (0,69, 0,70, 0,62), smoothness 0,08 → 0,12, metallic 0 |
| Nhựa y tế của thân giường và chi tiết dụng cụ | Tint (0,66, 0,69, 0,59) → (0,72, 0,75, 0,69), smoothness 0,30 → 0,29, metallic 0 |
| Ba lớp bề mặt bàn mổ | Hệ số smoothness 1,00 → 0,82 / 0,82 / 0,88. Giữ texture metallic, roughness đã đóng gói và normal gốc |

8 biến thể vật liệu tại Art/Prompt10D7/Materials dùng lại các map hiện hữu, chỉ gán cho 12 renderer thiết bị 202/303. Vật liệu Watcher và Subject 017, camera, exposure, ambient, chất lượng URP, collider, NavMesh và mã runtime giữ nguyên. Đối chiếu YAML có cùng 5.241 khối, chỉ thay tham chiếu vật liệu ở 12 renderer, hai giá trị ON của mạch và dữ liệu ánh sáng của đèn trước 303. Cảnh lưu có 0 script thiếu và một AudioListener.

## Ảnh trước và sau

[Phòng mổ 202](Validation/Prompt10D7/10D7_202.jpg) · [Buồng thí nghiệm 303](Validation/Prompt10D7/10D7_303.jpg) · [Ảnh gốc và các trạng thái điện/đèn pin](Validation/Prompt10D7/NativeCaptures)

Hai bảng dùng camera người chơi, đèn production, Power ON và đèn pin tắt. Các cặp Power OFF có cả đèn pin tắt và bật. Hai CSV camera khớp từng byte. Các góc tĩnh được đặt trước để so sánh. Hai góc reveal dùng vùng kích hoạt thật và giữ khung hình để chụp.

- **202.** Đầu và mép vai tách khỏi tường rõ hơn một chút. Chênh độ sáng ảnh giữa hai vùng mẫu cố định quanh đầu/tường tăng từ 35,85 lên 44,65 trên thang 8-bit. Áo vẫn rất tối ở toàn cảnh, nên mức cải thiện hình khối của Watcher còn hạn chế.
- **303.** Lưng, đầu, cánh tay, móng và khung đo trên giường cùng đọc được khi đèn pin tắt. Mẫu độ sáng vùng lưng tăng từ 5,74 lên 82,87. Điểm sáng nhất trong vùng mẫu nhân vật là 139/255. Đây là số đo pixel ảnh, có tọa độ trong VisualSamples.json.

## Điện và kiểm thử

Unity xác nhận **33 đèn, 30 mạch**, cùng cấu hình bóng đổ. Mỗi lượt chụp kiểm tra 120 trạng thái của đèn mạch từ cảnh thật. Chỉ hai giá trị Power ON ở bảng trên thay đổi. Power OFF của 303 giữ cả hai đèn tắt, và đèn pin cần nhặt trước khi bật. Ở góc rộng OFF và đèn pin tắt, độ sáng ảnh trung bình phần ngoài HUD gần như giữ nguyên, 202 là 15,61 → 15,65 và 303 là 3,73 → 3,78 trên thang 8-bit. Lượt tuyến chính kiểm tra công tắc máy phát và cầu chì qua tương tác thật, riêng fixture ảnh dùng cờ điện để lặp đúng khung hình.

Hai lượt ảnh và điện trong Editor chính đạt 1/1 mỗi lượt. [Lượt trước](Validation/Prompt10D7/BeforeCapture.xml) · [Lượt sau](Validation/Prompt10D7/AfterCapture.xml).

Hồi quy PlayMode **6/6 ca đạt** trên bản sao cùng SHA-256 với cảnh cuối. Phiên kết nối Editor hết thời gian chờ khi yêu cầu chạy dài. Bản sao chỉ dùng cho hồi quy. [XML gốc](Validation/Prompt10D7/NativeRegression.xml).

- **PASS** · CharacterController chạm tủ 202, khoảng hở 303 và dấu hình học bộ lập tuyến giữ nguyên.
- **PASS** · Subject 017 reveal, chase, attack và bắt thật hai lượt ở 303. Watcher chase/catch bằng AI thật từ vị trí khởi đầu kiểm soát. Kiểm tra đúng nhãn GameOver, Retry, Menu và New Game.
- **PASS** · Người chơi thoát lúc vung đòn của Subject 017, đòn hụt và gameplay tiếp tục.
- **PASS** · Reveal và chase Watcher ở 202, nhặt vật phẩm, cầu chì, máy phát, 30 mạch, puzzle, tuyến ba tầng và Ending.
- **PASS** · Crawl qua cả bốn cửa hai chiều, kiểm tra mesh skinned theo ngưỡng gốc.
- **PASS** · FastCrawl qua cả bốn cửa hai chiều, kiểm tra mesh skinned theo ngưỡng gốc.

Tuyến chính **190/190 bước**.

## Hiệu năng Editor

Cả hai lượt lấy mẫu trên cùng PID 32492, một Unity Editor, DX12, RTX 4050 Laptop, quality PC, GameView 1920×1080, camera và trạng thái khớp. Mỗi lượt có 384 frame ở sáu góc cố định, không BakeMesh trong các đoạn đo. Phân vị tính trên dữ liệu gốc. FrameTiming GPU khả dụng cho 381/384 và 384/384 mẫu.

| Chỉ số | 10D.6 | 10D.7 |
| --- | ---: | ---: |
| Frame Editor (ms), trung bình / p95 / max | 6,56 / 9,26 / 16,14 | 5,74 / 6,76 / 8,39 |
| CPU frame (ms), trung bình / p95 / max | 6,59 / 9,33 / 16,56 | 5,73 / 6,70 / 8,25 |
| CPU luồng chính (ms), trung bình / p95 / max | 4,47 / 6,46 / 13,01 | 3,94 / 4,49 / 5,48 |
| GPU frame (ms), trung bình / p95 / max | 1,84 / 2,62 / 5,75 | 1,80 / 2,37 / 3,00 |
| Draw call, trung bình / p95 | 520,33 / 1065,00 | 520,33 / 1065,00 |
| SetPass, trung bình / p95 | 63,33 / 86,00 | 63,33 / 86,00 |
| Shadow caster, trung bình / p95 | 0,00 / 0,00 | 0,00 / 0,00 |

Draw call và SetPass giữ nguyên ở từng góc. Shadow caster ghi nhận 0 ở cả hai lượt. Số GPU toàn cảnh là từ FrameTiming, chi phí từng đèn chưa được tách riêng. Riêng góc rộng 303, GPU p95 tăng 1,65 → 2,17 ms. Các mẫu Editor này mô tả chi phí ở góc kiểm tra, chưa đủ để kết luận tốc độ đã tăng hoặc suy ra FPS Windows.

## Trạng thái

- **WATCHER VISIBILITY — PARTIAL.** Viền đầu/vai rõ hơn, thân còn tối khi tắt đèn pin.
- **SUBJECT017 VISIBILITY — CẢI THIỆN RÕ.** Khung và nhân vật đọc được trong reveal. Một số hốc tủ và mặt sau thiết bị vẫn chìm.
- **MATERIALS — ĐÃ ÁP DỤNG.** Giữ texture gốc và thu hẹp độ bóng của các bề mặt chính.
- **LIGHTING SAFETY — PASS** cho các trạng thái và vùng chiếu đã kiểm tra.
- **PERFORMANCE — ĐÃ ĐO CÙNG ĐIỀU KIỆN.** Chi phí GPU cục bộ 303 tăng nhẹ ở góc rộng.
- **REGRESSION — PASS.** Duyệt thẩm mỹ vẫn chờ người dùng.

Checkpoint 287 tệp tại Checkpoints/Prompt10D7_20261108/Before.zip, kiểm tra CRC và SHA-256 8c1a0353df0b709f6040f67efbafbfc7121615f39722a6191c86020b5426d4bc. SHA-256 cảnh cuối a984f453421ddb75ed91dbafd0ec95ae9edab49206cb09de177206c58855e7cb.
