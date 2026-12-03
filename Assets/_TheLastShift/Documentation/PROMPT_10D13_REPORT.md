# 10D.13 · Dấu sự cố trên tuyến chơi

**HospitalLevel đã lưu. Mỹ thuật chờ người dùng duyệt.** Tám khu vực được chỉnh trên scene 10D.12. Thay đổi dễ nhận nhất khi đi qua băng ghế C02, đến hai chiếu nghỉ và nhìn sát bàn mổ hoặc giường cố định. Tại đầu hành lang và đầu vế thang, người chơi vẫn thấy hình khối trước khi thấy các dấu nhỏ.

## Những gì quan sát được

| Khu vực | Thay đổi |
|---|---|
| C02 | Túi chuyển bệnh gắn tường, hai vệt bánh xe đổi hướng về băng ghế, bạt chuyển bệnh vắt qua thành ghế, mép rủ về phía người đi từ phòng mổ. Độ cao mặt bạt theo 21 điểm đo trên mép gỗ. Dấu chân tường nằm dưới giá treo. |
| S12 | Ống thu nước đổi hướng tại khớp nối, có đai kẹp và đoạn bọc sửa chữa. Vệt ẩm chảy từ khớp xuống chậu hứng ở góc chiếu nghỉ. Vùng mòn ngắn bám mặt trên tay vịn. |
| S23 | Đai cáng gấp trên móc ở chiếu nghỉ, bên trên còn một quai rỗng. Đã dời quai khỏi hướng nhìn vào đèn sau lượt chụp thử. Vết máu khô nằm tại chiếu nghỉ, mép bậc thoáng. |
| 202 | Dấu tiếp xúc trên bàn nối với vùng tác động dưới sàn rồi tách thành vệt cong, đứt quãng. Có dấu nhỏ trong lòng khay dụng cụ. |
| 205 | Vải xô về một bên giường. Vết ép trên nếp vải và hai đoạn quệt lệch hướng bên bánh giường gợi một lần kéo rồi nhấc lên. |
| 303 | Đầu đai bung xuống cạnh giường. Vết trên nệm và vùng kẹp nhỏ hơn vùng chạm dưới chân giường. Các vệt ngắn tách hướng, còn thấy các vạch cảnh giới trên nền. |
| 203 | Máy ly tâm đang mở nắp, có gioăng, rotor và các ống đã nạp. Giá ống phía người thao tác có cả vị trí trống. Vệt cặn chuyển về chân bàn, bỏ mảng ố tròn nổi bật trên tường sau. |
| 301 | Giá lấy mẫu đứng trên bàn có hai bình kẹp lệch cao độ, ống dẫn về cốc hứng và đồng hồ áp suất. Khoảng trống còn lại giữ đường nhìn tới kính hiển vi và giàn ECHO. |

Năm mặt kiến trúc dùng lại vật liệu sẵn có để giảm lặp, gồm tường đông 202, tường tây và trần 203, tường tây 205 và tường đông 301. Cặn khoáng sáng, vệt bánh xe đục và máu khô nâu đỏ dùng các ô ảnh riêng.

**15 mesh biến thể** thay trên 15 renderer trang trí có sẵn. Tám renderer dùng một vật liệu URP mới cùng một atlas RGBA 2K dẫn xuất từ atlas nội bộ 10D.12. Năm renderer kiến trúc đổi tham chiếu vật liệu. Tổng cộng tác động tới 20 renderer, thêm **0 renderer, 0 collider**, thêm ròng **15.813 tam giác**. Không tải tài sản ngoài. [Đối chiếu từng mesh và mặt tường](Validation/Prompt10D13/SceneAudit.json)

## Ảnh trong Unity

Đã chụp mới trước khi sửa và sau khi lưu. Có 31 cặp ở 1920×1080, camera người chơi, FOV 75°, chất lượng PC. Bộ đo 19 góc có điện dùng đúng tọa độ 10D.12. Các cặp ngoài bộ đo gồm sáu góc có điện và sáu góc mất điện, tất cả đều bật đèn pin. Vị trí, FOV và trạng thái điện khớp từng cặp. Ảnh tổng hợp chỉ thu nhỏ và thêm nhãn ngoài khung.

- [C02, hai đầu vế thang và góc tiếp cận](Validation/Prompt10D13/01_C02_S12_S23.jpg)
- [Toàn cảnh 202, 205, 303, 203 và 301](Validation/Prompt10D13/02_PhongUuTien.jpg)
- [Góc cận nhìn xiên tại bàn và giường](Validation/Prompt10D13/03_MatTiepXuc.jpg)
- [Sáu cặp mất điện, bật đèn pin](Validation/Prompt10D13/04_MatDien.jpg)

14 vị trí góc rộng, góc đến và góc cận đều nối được với điểm trên tuyến đã chơi bằng phép quét capsule 0,30 × 1,80 m có kiểm tra nền. Camera QA đặt trước tại những vị trí này. Trạng thái mất điện tầng trên được đặt riêng để thử ánh sáng. [Kiểm tra vị trí camera](Validation/Prompt10D13/Reachability.txt)

Đã chụp thêm 13 khung/phòng ở góc xiên, dịch camera ngang 24 cm rồi quay về vị trí ban đầu. Trong ba đoạn đã xem, lớp bám theo mặt bàn/giường và các vệt sàn giữ vị trí. Thử nghiệm chỉ bao phủ dải góc này. [Chuỗi ảnh góc xiên](Validation/Prompt10D13/GocXien_LopBam.webp) · [Số đo ảnh ở vị trí lặp](Validation/Prompt10D13/ObliqueMetrics.json)

Trong vùng cắt kiểm tra, khi camera trở lại cùng tư thế, tỷ lệ điểm ảnh có ít nhất một kênh RGB lệch quá 12/255 là 0% ở 202 và 303, khoảng 0,84% ở 205. Chưa xác định nguồn dao động nhỏ tại 205.

## Chi phí Editor

Cùng Editor, RTX 4050 Laptop, D3D12 và 19 góc. Mỗi lượt ghi 48 khung/góc, tổng 912 khung. Bảng tách số đo cũ khỏi hai lượt so sánh mới. [Số đo và phân vị](Validation/Prompt10D13/Measurements.json)

| Chỉ số | Hồ sơ 10D.12 | Trước, đo lại | Sau 10D.13 |
|---|---:|---:|---:|
| Renderer hoạt động / vật liệu phân biệt | 903 / 92 | 903 / 92 | 903 / 93 |
| Draw calls trung bình | 650,9 | 650,95 | 652,26 |
| SetPass trung bình | 83,3 | 82,21 | 82,53 |
| Tam giác gửi vẽ trung bình | 754.835 | 754.833 | 764.377 |
| CPU trung bình / p95, ms | 6,07 / 7,49 | 5,26 / 5,79 | 5,58 / 6,33 |
| GPU trung bình / p95, ms | 1,69 / 2,03 | 1,85 / 2,20 | 1,89 / 2,24 |

So với lượt trước cùng phiên, tăng **0,315 SetPass**, **1,316 draw calls**, khoảng **9.544 tam giác gửi vẽ** và **0,318 ms CPU** trung bình. Hình khối bổ sung tập trung vào vải gấp, thiết bị bàn và phụ kiện gắn tường. Những số này mô tả lượt đo Editor.

## Gameplay, giới hạn và khôi phục

**7/7 bài hồi quy PlayMode đạt trên scene cuối.** [Kết quả gốc của Unity](Validation/Prompt10D13/Regression.xml)

- Tuyến **190/190 bước** đi qua ba tầng, thu nhặt, máy phát, cửa, keypad 1408, console 204 và Ending. Ray tại lối thoát từ chối người chơi thiếu chìa. [Nhật ký tuyến](Validation/Prompt10D13/LiveCriticalPath.txt)
- Đi bộ và chạy hai chiều qua hai cầu thang, kiểm tra lan can trong, máy phát và Retry. Cả 30 mạch được kiểm tra ở ba trạng thái OFF, ON, OFF sau Retry. [Nhật ký cầu thang và mạch](Validation/Prompt10D13/Traversal.txt)
- Chu kỳ Subject 017 → Retry → Watcher → Menu → New Game → Subject 017 cho đúng nguyên nhân GameOver mỗi lần. Ca bắt của Watcher dùng điểm khởi đầu đặt trước và AI thật. [Nhật ký bắt người chơi](Validation/Prompt10D13/EnemyGameOverCycle.txt)
- Subject 017 đi qua bốn cửa ở tầng 3, hai chiều, hai dáng bò, **16/16 lượt**. Độ xuyên bằng 0, khoảng hở nhỏ nhất **77.0 mm**, ngưỡng gốc lớn hơn 15 mm. [Crawl](Validation/Prompt10D13/CrawlAgentDoorways.json) · [FastCrawl](Validation/Prompt10D13/FastCrawlAgentDoorways.json)

Kiểm tra scene theo từng khối dữ liệu xác nhận cùng tập đối tượng và component. Chỉ tham chiếu mesh/vật liệu thay đổi. Unity ghi nhận 0 script bị mất và 0 mục lỗi/cảnh báo trong Console khi kiểm tra cuối. Dữ liệu của 33 đèn, transform, collider, AI, NavMesh và tương tác khớp bản khôi phục. SHA-256 của 121 tệp baseline được kiểm tra lại, gồm báo cáo, hình ảnh, hồ sơ kiểm thử và thư viện art 10D.12.

C02 nhìn dọc từ đầu hành lang vẫn tối. Móc và vết mòn nhỏ trên tay vịn rõ hơn khi tới gần. Góc rộng 203 còn nhiều sàn trống. Mức thuyết phục khi người chơi tự khám phá chờ duyệt.

**Khôi phục** bằng `Checkpoints/Prompt10D13_20261125/HospitalLevel.unity` trong dự án. Các mesh và vật liệu 10D.12 gốc vẫn còn đầy đủ. Ảnh gốc đủ độ phân giải nằm trong `Logs/Prompt10D13/Before/` và `Logs/Prompt10D13/After/`. Bằng chứng chọn lọc nằm cùng báo cáo trong `Validation/Prompt10D13/`.

