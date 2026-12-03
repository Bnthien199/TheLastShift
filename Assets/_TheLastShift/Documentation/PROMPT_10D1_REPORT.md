# THE LAST SHIFT · 10D.1

**GameOver và hồi quy · PASS**  
**Duyệt trải nghiệm · Đã rà soát bằng PlayMode tự động, chờ playtest thao tác tay**  
Unity 6000.5.6f1 · HospitalLevel · 06/11/2026

## GameOver theo kẻ địch

| Kẻ địch | Trước | Sau |
|---|---|---|
| The Watcher | “Bạn đã bị The Watcher bắt.” | “Bạn đã bị The Watcher bắt.” |
| Subject 017 | “Bạn đã bị The Watcher bắt.” | “Bạn đã bị Subject 017 bắt.” |

Dòng thứ hai vẫn là “Thử lại sẽ bắt đầu bệnh viện từ đầu.” `WatcherGameOverView` lấy nhãn `GameOverBody` và câu Watcher từ UI hiện có. Hai luồng bắt truyền `GameOverCause` riêng. Chữ chỉ được ghi trong callback sau khi `UIStateManager` đã giữ quyền GameOver và trước khi hộp thoại hiện ra. Yêu cầu bị từ chối không thể thay chữ. Retry và New Game nạp lại view với trạng thái ban đầu. Bố cục, nút, âm thanh và timeScale dùng luồng hiện hành.

## Kết quả kiểm thử

- **8/8 PlayMode** gồm **7/7** ca chiến đấu, Pause/Esc và ending, cộng **1/1** lộ trình đánh giá ba tầng với **190/190 bước** và Completion thật. Ca Esc kiểm tra tới Credits.
- Subject 017 bắt sau tiếp xúc ở hai lần đi thật từ Reception qua Room 303. Chuỗi Subject 017 → Retry → Watcher → Menu → New Game → Subject 017 hiển thị đúng cả ba lần. Ca Watcher dùng vị trí bắt đầu có kiểm soát, sau đó AI gốc tự đuổi và bắt. Mỗi lượt mở GameOver một lần, từ chối kẻ địch thứ hai sửa chữ. TimeScale của GameOver là 1.
- Né lúc lấy đà dẫn đến hụt và Search. Tường, phía sau và Corridor03 cho 0 hit. Pause giữ clip, vị trí và bàn tay, rồi Resume mở đúng thông báo Subject 017 khi chạm.
- **6/6 EditMode** kiểm tra GameOver giành quyền từ các overlay và GameOver/Completion không thể thay thế lẫn nhau.
- **10 phép thử va chạm** dùng CharacterController thử trên collider thật. Quầy 101, giường 105, bàn mổ 202, bàn nghiên cứu 301, console 302, giường và xe 303, hai kệ 304 và tủ Corridor03 đều chặn tại hướng thử. Lượt quay đầu dừng ở một điểm đặt camera 101 sát quầy. Lượt sau đổi điểm đặt camera sang lối đi đã xác nhận và hoàn tất.

## Rà soát hình ảnh và chuyển động

| Tầng | Quan sát từ camera người chơi | Ưu tiên |
|---|---|---|
| **1** | 101 mất điện chỉ còn silhouette và biển chỉ đường. Đèn pin làm rõ đầu quầy, còn khi có điện thì thấy rõ sàn, ghế chờ và quầy ngay cả khi tắt đèn pin. 102/103 có thiết bị và đồ lưu trữ nhưng vật nhỏ cạnh màn hình và giữa các kệ cần quét đèn mới nổi bật. Generator 104 dễ nhận ra nhờ màn hình và biển cảnh báo. 105 có giường, rèm và khoảng đi rõ, nhưng hai giường đối xứng và tường sau ít chi tiết. | **P1** kiểm tra độ nổi của keycard và fuse với người chơi lần đầu. **P2** thêm dấu vết sử dụng cho 105 và bớt lặp ở kệ 103. |
| **2** | 202 có điểm nhìn rõ ở bàn/đèn mổ. Watcher hiện ra và tiến tới trong cùng tuyến, nhưng thân xám hòa vào phần tường tối lúc mới xuất hiện. Dòng cảnh báo Chase nhỏ, đỏ sẫm. 204 có cụm console ở cuối phòng, hai bên còn trống và khá đồng dạng. 205 có ánh đỏ và biển cách ly tạo nhận diện riêng; thiết bị ở góc khuất chìm vào nền. | **P1** kiểm tra khả năng nhận ra Watcher và đọc cảnh báo Chase ở 202. **P2** tăng nhận diện hai bên 204 và chi tiết góc tối 205. |
| **3** | 301 và 302 phân biệt được nhờ bàn thí nghiệm và trạm quan sát, nhưng bàn/mặt tường còn phẳng và khoảng trống quanh bàn lớn. 303 có giường và Subject 017 làm điểm nhìn. 304 rõ dạng kho, các thùng lặp và chi tiết hồ sơ khó nhận ra từ lối giữa. Corridor03 có biển gần cửa đọc được, các đoạn xa vẫn dễ lẫn do mảng tường và vùng sáng lặp lại. | **P1** kiểm tra silhouette của tay/móng Subject 017 ở tầm gần. **P2** thêm chi tiết kể chuyện phân biệt 301, 302 và 304, cùng dấu mốc dọc Corridor03. |

**P0** chưa ghi nhận lỗi chặn tiến trình ở các đoạn đã chạy. Cả hai hộp GameOver hiển thị đúng dấu tiếng Việt, hai dòng thân bài và hai nút tại Game View 1366×768. Ở video 303, đầu và nhịp bò đọc được khi rọi đèn pin, nhưng phần lưng sáng gắt lúc đến gần và tay/móng chìm vào nền. Các khung đã xem không cho thấy xuyên rõ ràng; bằng chứng Watcher của lượt này là ảnh reveal/chase, còn chất lượng đặt chân, trượt chân và góc quay kéo dài cần xem khi chơi tương tác. Video Subject 017 cho thấy tiếp cận, lấy đà, hit và dừng khi mở UI; chưa đánh giá mọi góc xoay sát nội thất.

## Baseline Editor

Đo `Time.unscaledDeltaTime` ở các đoạn đi bộ gameplay trên camera thật 1366×768, bỏ thời điểm chụp ảnh, overlay, cầu thang và các bước thử va chạm. Lộ trình đo không chạy QA `BakeMesh`.

| Tầng | Mẫu | Trung vị | p95 | Đỉnh |
|---|---:|---:|---:|---:|
| 1 | 7.839 | 5,78 ms | 7,20 ms | 25,46 ms |
| 2 | 6.818 | 5,88 ms | 7,22 ms | 12,11 ms |
| 3 | 3.983 | 5,81 ms | 7,01 ms | 26,37 ms |

Đỉnh tầng 1 xảy ra khi cả hai kẻ địch Dormant; đỉnh tầng 3 trong Reveal. Mẫu đỉnh không ghi nhận lượt GC cùng khung. Số đo bao gồm tải Editor và chưa tách CPU/GPU; không suy ra FPS standalone.

## Trước bản Windows playable

1. Playtest thao tác tay cả hai lần chạm trán, gồm khả năng thấy Watcher từ cửa 202, thoát Subject 017 khi lấy đà và đọc UI trên màn hình thực.
2. Ưu tiên khả năng đọc silhouette/cảnh báo và các vật tiến trình ở 102/103. Duyệt hình ảnh trước khi thay ánh sáng hoặc vật liệu.
3. Sau khi duyệt, xử lý chi tiết kể chuyện ở những phòng còn thưa và đo frame-time trên bản Windows.

## Tệp và bằng chứng

- Mã sản phẩm đổi ở `WatcherGameOverView.cs` và điểm gửi nguyên nhân trong `Subject017Encounter.Combat.cs`. Hai fixture PlayMode cũ có thêm móc thu thập bằng chứng, hai tệp kiểm thử 10D.1 dùng lại lộ trình và hành vi cũ. HospitalLevel mở sạch, 0 missing script, 1 AudioListener, 0 lỗi compile. Cảnh báo API cũ của test vẫn xuất hiện.
- Checkpoint `Checkpoints/Prompt10D1_20261105/BeforeGameOverReview.zip` có 439 tệp, CRC PASS. SHA-256 `e03e16b080e05aed0eb5c14fabe436994e3218d1b2a3fda1884ba707b38ad9e3`. Manifest xác nhận scene, Watcher AI/NavMesh, hình học, ánh sáng, tài nguyên âm thanh/ending trong phạm vi checkpoint giữ nguyên.
- [Ảnh tổng hợp ba tầng](Validation/Prompt10D1/Hospital_ThreeFloor_10D1.jpg) · [Video Subject 017 8,6 giây](Validation/Prompt10D1/Subject017_GameOver_10D1.mp4). Hai tệp dùng camera người chơi và ánh sáng gốc. Video có một điểm cắt từ Reveal sang Chase, không có audio.
- [PlayMode chiến đấu](Validation/Prompt10D1/NativeCombatResults.xml) · [PlayMode ba tầng](Validation/Prompt10D1/NativeThreeFloorReviewResults.xml) · [EditMode](Validation/Prompt10D1/FocusedEditModeResults.xml) · [Log 190 bước](Validation/Prompt10D1/LiveCriticalPath.txt) · [Mẫu frame-time](Validation/Prompt10D1/EditorFrameBaseline.csv).
