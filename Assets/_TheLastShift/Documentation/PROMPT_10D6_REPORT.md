# PROMPT 10D.6 — Operating Theater 202 và Experiment Chamber 303

## Thay đổi trong cảnh

- **202.** Giữ bàn mổ và cụm đèn PBR hiện có. Thêm ray treo 3,65 m với hai đầu dịch vụ, dàn cấp khí và hút 5,50 × 1,67 m ở tường cuối phòng, van, đồng hồ, cổng nối và dây mềm. Hộp dụng cụ PBR dùng mặt xe hiện có. Bỏ phần đồ họa cũ ngay sau tủ, giữ đồ họa bên hông. Đèn hiện hữu FixtureRoom_202_Diffuser chỉnh riêng mức có điện từ 2,80 lên 3,15 (+12,5%). Mức khẩn cấp 0,60 và mạch nguồn giữ nguyên.
- **303.** Giữ nguyên giường, điểm reveal và vùng di chuyển. Khung treo hai dầm ngang, đầu đo đôi và tủ van tạo thành một cụm giám sát trên giường. Bốn bộ ngàm nằm trong thể tích collider giường. Một ngàm đỏ bỏ mở và một dây thả trong giá cũ gợi ca thí nghiệm bị bỏ dở. Cụm cao áp sát trần/tường và giữ đường nhìn từ 302. Ánh sáng 303 giữ nguyên.
- Nguồn model, tác giả, giấy phép và số tam giác từng model có trong [AssetLicenses.md](Validation/Prompt10D6/AssetLicenses.md). Hai model bổ sung là Medical Box và Modular Industrial Pipes 01 của Poly Haven, CC0. Các model và credit CC BY hiện có được giữ lại.

## Ảnh đối chiếu

[Phòng 202](Validation/Prompt10D6/10D6_202.jpg) · [Phòng 303](Validation/Prompt10D6/10D6_303.jpg) · [Ảnh gốc](Validation/Prompt10D6/NativeCaptures)

Mỗi bảng có toàn cảnh, cận thiết bị và khoảnh khắc encounter. Sáu cặp ảnh dùng camera người chơi, Power ON, đèn pin và ảnh gốc 1920 × 1080. Hai tệp Cameras.csv khớp byte. Các góc rộng và cận được đặt trước để so sánh. Hai góc encounter dùng vùng kích hoạt thật rồi tạm dừng để chụp. Bài kiểm tra gameplay độc lập dùng đường đi của người chơi và AI thật.

## Va chạm và bảo toàn

- Cảnh thêm 11 BoxCollider cho các khối chính, 5 ở 202 và 6 ở 303. Mặt trước tủ 202 ở z=13,360 m. CharacterController dừng ở z=13,030 m khi đi từ trong phòng về tường, trước khi chạm tường cũ.
- Ở 303, collider mới thấp nhất ở y=10,080 m. Đỉnh bao Strike/Recovery là y=9,649393 m, cách khối mới thấp nhất 0,430607 m. 4.344 đỉnh mesh dưới y=10 m nằm trong thể tích collider giường hoặc giá có sẵn. Kiểm tra đứng và tia nhìn ngang qua kính 302 đạt. Dấu hình học chính xác của bộ lập tuyến 303 giữ nguyên.
- Cảnh lưu có 33 đèn, 30 mạch, một Subject017Encounter, một AudioListener và 0 script thiếu. So với checkpoint, chỉ SceneRoots, tham chiếu mesh đồ họa 202 và mức sáng có điện của đèn 202 thay đổi trong các khối có sẵn. Toàn bộ khối Subject017Encounter khớp từng byte. Scripts runtime, prefab, NavMesh, âm thanh, cốt truyện và UI giữ nguyên.

## Kiểm thử Unity

Unity Test Framework PlayMode **8/8 ca đạt** sau chạy lại hai ca chụp ảnh và va chạm. [Lượt chính](Validation/Prompt10D6/NativeRegression.xml), [lượt chạy lại](Validation/Prompt10D6/NativeRetest.xml), [lượt xuất chứng cứ](Validation/Prompt10D6/EvidenceCapture.xml).

Ca kiểm tra va chạm ở lượt đầu không ghi được tệp vì thiếu thư mục Temp. Lượt chạy lại tự tạo thư mục và giữ nguyên các ngưỡng va chạm.

- **PASS** · Sáu cặp góc 1920 × 1080, khớp camera và có hai encounter.
- **PASS** · Va chạm CharacterController với tủ mới 202, headroom và vùng quét 303.
- **PASS** · Hai lần bắt thật của Subject 017 ở 303 qua Retry/New Game và một lần Watcher bắt bằng AI thật từ vị trí bắt đầu kiểm soát. Mỗi lượt chỉ nhận đúng một GameOver và đúng thông báo.
- **PASS** · Thoát khi Subject 017 vung đòn, hụt mục tiêu và không GameOver.
- **PASS** · Watcher kích hoạt ở 202 và chuyển sang Chase thật, bật máy phát, kiểm tra 30 mạch, pickup và puzzle, đi ba tầng, thoát đuổi và vào Ending.
- **PASS** · Subject 017 reveal một lần, tuần tra cả bốn phòng khi người chơi đi cầu thang xuống.
- **PASS** · Crawl qua bốn cửa theo hai chiều với kiểm tra mesh skinned.
- **PASS** · FastCrawl qua bốn cửa theo hai chiều với kiểm tra mesh skinned.

Tuyến chính hoàn thành **190/190 bước**.
Tuần tra Subject 017 thực hiện 18020 mẫu kiểm tra skin.

Cảnh cuối SHA-256 a2efbf9dce20eb62120380ee929745980adf2a8da13684b13a1f0ab6b86cee75. Checkpoint 224 tệp tại Checkpoints/Prompt10D6_20261107/Before.zip. SHA-256 d21b3940980aebc9e93b5c15a96fe18330fd57be3b32d5ca9b62d8ea17a9e374. Bản sao mở trong Unity để chạy bộ test cuối được đối chiếu cùng SHA-256 với cảnh lưu vì kết nối MCP của Editor chính mất ổn định.

## Chi phí render

| Chỉ số | 10D.5 | 10D.6 |
| --- | ---: | ---: |
| Renderer đang bật trong cảnh | 836 | 857 |
| Tam giác instance đang bật | 1.420.265 | 1.451.885 |
| Vật liệu tham chiếu bởi renderer đang bật | 75 | 80 |
| Draw call, trung vị / p95 | 452 / 1.473 | 472 / 1.506 |
| SetPass, p95 | 98 | 102 |
| Tam giác gửi render, p95 | 1.710.670 | 1.766.474 |
| Frame Editor, trung vị / p95 / max (ms) | 5,71 / 7,57 / 9,37 | 8,67 / 11,48 / 12,77 |

Tăng 31.620 tam giác instance (+2,23%). Mỗi đợt đo lấy 128 frame tại bốn góc tĩnh không chạy BakeMesh. Thời gian khung hình đo trong Editor. Lượt sau chạy trên bản sao trong khi Editor chính còn mở, nên dùng số liệu làm mẫu chi phí cục bộ. Số liệu này chỉ đại diện cho Editor.

## Trạng thái

- **ROOM 202 / ROOM 303** — Đã lưu bố cục và thiết bị mới, có ảnh đối chiếu.
- **ENEMY VISIBILITY** — Đèn 202 cho thêm chút tương phản quanh bàn mổ; Watcher vẫn là bóng tối ở góc rộng và đọc rõ hơn khi đèn pin hướng vào. Subject 017 vẫn hiện rõ trong vùng reveal; phần tủ cao và đường ống 303 còn chìm khi đèn pin không hướng vào.
- **NAVIGATION SAFETY / GAMEPLAY PRESERVATION** — PASS trong phạm vi các kiểm thử native trên cảnh cuối.
- **VISUAL QUALITY** — Chờ người dùng duyệt. Các góc tối quanh tường 202 và tủ cao 303 vẫn che một phần chi tiết, nhất là khi nhìn lệch khỏi đèn pin.
