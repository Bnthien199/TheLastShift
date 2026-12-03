# 10D.12 · An Bình sau sự cố ECHO

Đã lưu `HospitalLevel.unity` và đối chiếu 19 khu vực với bản 10D.11B. **Mỹ thuật chờ người dùng duyệt.** Ảnh phòng mổ cho thấy vệt chuyển bệnh nhân bắt đầu ngay tại bàn. Ở buồng 303, dấu trên đai và vệt kéo trên nền cùng hướng về giường. Hành lang tầng 2 và đầu vế thang vẫn ít chi tiết nhìn được khi đứng xa.

## Thay đổi theo khu vực

| Khu vực | Dấu vết có thể nhìn thấy trong game |
|---|---|
| 101 · Tiếp nhận | Mép quầy mòn, giấy bàn giao lật góc và cốc nghiêng trên quầy. Một ghế chờ lệch khỏi hàng, hồ sơ rơi về phía sảnh. |
| 102 · An ninh | Ghế trực đổ nghiêng 71°, cốc đổ, bìa biên bản mở, dấu bẩn dưới chân bàn CCTV. |
| 103 · Kho hồ sơ | Thùng mở có bìa dựng và nắp gập, hai hộp trên kệ bị kéo lệch, giấy xổ xuống nền cạnh vệt nước. |
| 104 · Kỹ thuật | Loang dầu, dây bảo trì, khay dụng cụ và bìa hồ sơ ở bàn sửa chữa. Mảng ôxy hóa nằm cạnh thiết bị. |
| 105 · Khu điều trị cũ | Chăn nhàu trên giường, băng gạc bung cuộn, ghế chăm sóc xoay lệch và dấu cũ sát chân giường. |
| 201 · Phòng bệnh | Vải nhăn ở giường phía đông, gạc và hồ sơ bệnh nhân rơi bên cạnh. Manh mối ngày tháng vẫn đọc được trong bài chơi. |
| 202 · Phòng mổ | Dấu khô bám các mặt thật của bàn mổ, vũng nhỏ nối với vệt kéo, khay dụng cụ, chai lăn, băng gạc và một dấu tay trên tường bên. |
| 203 · Phòng thí nghiệm | Chai mẫu đứng và đổ trên bàn, phiếu xét nghiệm rơi cạnh vệt cặn. |
| 204 · Điều khiển | Hồ sơ kỹ thuật mở, giấy dưới bàn điều khiển, dây tín hiệu rời và vệt thấm phía sau. |
| 205 · Cách ly | Vải ố, vết bẩn trên giường, dấu kéo sát sàn và vết cào bên tường. Đèn đỏ vẫn là điểm nhận diện chính. |
| 301 · Nghiên cứu | Vệt hóa chất ở bàn và nền, lọ mẫu và phiếu ECHO bị xáo trộn quanh máy có sẵn. |
| 302 · Quan sát | Tập ghi chép rơi trước bàn quan sát, cốc đổ, đầu dây rời và vết xước trên bàn. |
| 303 · Buồng thí nghiệm | Vết khô bám mặt giường và phần cố định, gạc bị kéo bung, khay và lọ mẫu rơi cạnh giường. |
| 304 · Kho hạn chế | Hai thùng mở khác hướng, hồ sơ mật lẫn trên sàn và vệt ẩm ở chân tường. |
| Ba hành lang | Tầng 1 có dấu sơ tán và giấy dạt về mép. Tầng 2 có vệt kéo, gạc và vết cào. Tầng 3 có cặn lâm sàng, giấy quan sát và dấu kéo hẹp. |
| Hai cầu thang | Tay vịn ôxy hóa ở các đoạn được chọn, tường thấm loang, bụi và giấy dạt vào chiếu nghỉ. Chỉ chiếu nghỉ trên có vệt máu khô. |

## Vật liệu, nguồn và va chạm

Thư viện `Assets/_TheLastShift/Art/Prompt10D12/` gồm 38 mesh tĩnh chia theo khu vực, tám vật liệu URP, sáu ảnh bề mặt 1K và một atlas RGBA 2K. Atlas dùng chung cho sơn tróc, ẩm mốc, cặn, dầu, dấu tay, máu khô, sợi vải và ba loại giấy. Lớp bám trên bàn mổ và giường 303 được cắt theo tam giác của mesh gốc. Không cần thay cấu hình renderer URP.

Đã thay vật liệu trên 135 renderer có sẵn, gồm 98 mảng tường, 16 trần, 17 sàn và bốn đoạn lan can. Các vân màu mới dùng lại nguồn CC0 đã nhập của dự án. Atlas, giấy tờ, hình khối đạo cụ và cách sắp đặt được tạo cho đợt này. Số tài sản bên ngoài tải mới bằng 0.

- *Painted Plaster Wall*, Amal Kumar, và *Worn Tile Floor*, Dimitrios Savva. [Hồ sơ nguồn 10B.2](Validation/Prompt10B2/AssetLicenses.md)
- *Concrete Floor Worn 001*, Dimitrios Savva và Rico Cilliers. [Hồ sơ nguồn 10B](Validation/Prompt10B/AssetLicenses.md)

Ba ghế ở 101, 102 và 105 di chuyển cùng collider con. Điểm thấp nhất của mỗi mesh chạm sàn ở sai số hiển thị dưới 0,1 mm. Hai bìa hộp dịch nhẹ trên kệ 103. 38 renderer bổ sung dành cho chi tiết nhỏ và lớp bám, với 0 collider mới. Đối chiếu scene xác nhận năm transform nội thất thay đổi, các thay đổi khác trên đối tượng cũ chỉ là tham chiếu vật liệu và danh sách gốc. Unity xác nhận 33 đèn, 0 script bị mất và đủ cả 135 tham chiếu vật liệu. Console sau hồi quy có 0 mục lỗi hoặc cảnh báo. Các khối dữ liệu của AI, NavMesh, đèn, puzzle và UI khớp checkpoint.

## Hình ảnh và hiệu năng

19 cặp PlayMode, 1920×1080, điện ON, đèn pin ON, cùng camera người chơi, FOV 75° và chất lượng PC. Sai lệch góc lớn nhất tính từ quaternion đã ghi tròn là 0,0012°. Ảnh chỉ thu nhỏ và thêm nhãn bên ngoài khung. Các góc chụp được đặt trước cho QA. Tuyến chơi được kiểm tra riêng.

[01 · Tầng 1](Validation/Prompt10D12/01_Before_After.jpg) · [02 · Tầng 2](Validation/Prompt10D12/02_Before_After.jpg) · [03 · Tầng 3](Validation/Prompt10D12/03_Before_After.jpg) · [04 · Hành lang và thang](Validation/Prompt10D12/04_Before_After.jpg)

| Phép đo Editor, cùng 19 góc | 10D.11B | 10D.12 |
|---|---:|---:|
| Renderer hoạt động / vật liệu phân biệt | 865 / 87 | 903 / 92 |
| Draw calls / SetPass trung bình | 635,6 / 69,7 | 650,9 / 83,3 |
| Tam giác gửi vẽ trung bình | 748.899 | 754.835 |
| CPU trung bình / p95 / đỉnh, ms | 5,98 / 7,51 / 13,74 | 6,07 / 7,49 / 11,02 |
| GPU trung bình / p95 / đỉnh, ms | 1,88 / 2,40 / 2,89 | 1,69 / 2,03 / 2,51 |

Mesh mới có **10.721 tam giác**. Tổng chỉ số mesh cộng theo renderer lúc nạp là 18.673.866 và 18.534.884 ở hai lần chạy. Giá trị này biến động giữa các lần nạp và có thể cộng lặp bộ đệm dùng chung. Không dùng chênh lệch đó để kết luận đã giảm hình học. Mỗi lượt lấy 912 khung Editor, loại mẫu GPU bằng 0. Chi phí dễ thấy nhất là tăng khoảng 14 SetPass. Chưa đo bản standalone.

## Kiểm thử trên scene đã lưu

- Tầng 1, **2/2 PASS**. Ray tương tác tại lối thoát từ chối khi thiếu chìa và máy phát thật cấp điện cho đèn.
- Scene cuối, **5/5 PASS**. Bài cầu thang kiểm tra đi bộ và chạy hai chiều qua cả hai cụm, chặn lan can trong, cùng 30 mạch ở OFF → ON → OFF sau Retry.
- Tuyến chơi **190/190 bước**. CharacterController đến cả phòng 301–304, quay về tuyến chính, nhặt vật phẩm, kích hoạt The Watcher, thoát truy đuổi, nhập 1408, vận hành console 204, mở cách ly và hoàn tất Ending.
- Hai nguyên nhân GameOver được xác nhận trong chu kỳ Subject 017 → Retry → Watcher → Menu → New Game → Subject 017. Nhật ký ghi Reveal, Patrol, Chase, Attack và Caught. Lần bắt của Watcher trong ca này dùng điểm bắt đầu đặt trước và AI thật.
- **16/16 lượt** qua bốn cửa tầng 3, mỗi cửa hai chiều với Crawl và FastCrawl. NavMeshAgent thực sự di chuyển. Độ xuyên mesh đo được bằng 0, khoảng cách nhỏ nhất đến khung cửa **77.0 mm**. Các ngưỡng kiểm tra gốc được giữ nguyên.
- Chụp PlayMode là phép đo hình ảnh riêng. [XML hồi quy cuối](Validation/Prompt10D12/Regression.xml) · [Số đo ảnh](Validation/Prompt10D12/ArtMeasurements.json) · [Đối chiếu scene](Validation/Prompt10D12/SceneAudit.json).

## Trạng thái

| Hạng mục | Kết quả |
|---|---|
| FLOOR 1 / FLOOR 2 / FLOOR 3 | Đã thực hiện và đối chiếu cả 14 phòng, ba hành lang. |
| STAIRCASES | Đã xử lý cả hai cụm thang. Vị trí và thông số đèn 10D.11B khớp bản gốc. |
| HORROR ATMOSPHERE | Có ba mức dấu vết từ sơ tán đến mất kiểm soát. Mức thuyết phục thị giác chờ duyệt. |
| GAMEPLAY PRESERVATION | **PASS** trong các ca PlayMode bên trên. |
| VISUAL QUALITY | **PENDING USER REVIEW.** Một số monitor và tủ lớn còn khá gọn. Ở C02 và hai đầu vế thang, các dấu nhỏ dễ mất trong vùng tối. Chưa đánh giá riêng cả 19 góc ở trạng thái mất điện. |

Ảnh gốc và số đo từng góc nằm tại `Logs/Prompt10D12/Before/` và `Logs/Prompt10D12/Final/`. Checkpoint phục hồi là `Checkpoints/Prompt10D12_20261122/HospitalLevel.unity`, kèm các mốc từng tầng. Không có bản Windows hay gói phát hành mới.

