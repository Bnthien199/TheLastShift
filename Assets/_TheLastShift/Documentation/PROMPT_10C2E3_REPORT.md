# THE LAST SHIFT · 10C.2E.3

**Tổng thể · PASS trong phạm vi kiểm thử**  
Unity 6000.5.6f1 · HospitalLevel · 05/11/2026

## Nguyên nhân và bản sửa

Tái hiện bằng tuyến chơi từ Reception với CharacterController và NavMeshAgent. Tại x = −5,499, z = −5,416 trong phòng 304, bản trước giữ Chase, 0 Attack và 0 hit. Bộ chọn thử 16 điểm theo góc cách nhau 45°, cách người chơi 2,4 hoặc 2,6 m. Tại gốc motor ghi được (−5,00, −3,876), 16 điểm cũ bị loại gồm 1 vướng vùng quét tại góc bắt đầu, 2 vướng kiểm tra tư thế bò, 8 ngoài NavMesh, 5 ngoài vùng phòng. Điểm gần cửa vướng jamb 304, tường hành lang hoặc tủ hồ sơ tùy góc. Hai tư thế thành công sau sửa đều có hướng hợp lệ và tầm nhìn thật. Tư thế đánh được tìm thấy lệch khoảng 25° về một bên trục hướng ra cửa. Rà soát NavMesh và vùng quét trên lưới cho thấy vẫn có tư thế trong phòng qua được các bước kiểm tra khoảng cách, hướng và tầm nhìn.

Riêng phòng 304, khi danh sách cũ hết điểm hoặc chỉ chọn được điểm xa hơn 2,45 m, bộ chọn thử thêm tối đa 51 điểm hướng về cửa, cách nhau 5°. Điểm mới phải thuộc đúng NavMesh, có đường hoàn chỉnh, có tầm nhìn và vượt qua cả kiểm tra xoay locomotion lẫn vùng quét Attack/hồi phục. Motor vẫn tự xác minh và thực hiện đường đi. Điểm xa cũ được giữ khi không có điểm gần hơn đạt kiểm tra. Khoảng cho phép bắt đầu Attack vẫn là 2,2–2,8 m. Clip, cửa sổ hit 0,52–0,86 s, các điểm bề mặt móng và collider giữ nguyên.

## Các vị trí thử

| Người chơi (x, z) | Vị trí Subject 017 (x, z) | Kết quả native |
|---|---|---|
| (−5,499, −5,416), bản trước | Chase tới gần (−5,00, −3,88) | 0 Attack, 0 hit |
| (−5,499, −5,416), bản sửa | (−4,50, −3,30), cách 2,340 m | Móng 3280 chạm ở 0,533 s, một GameOver |
| (−5,499, −6,249), lượt thử đầu | (−5,10, −3,70), cách 2,58 m | Attack phát, móng không chạm, 1 miss rồi Recovery |
| Cuối lối đi, lượt cuối | (−5,30, −3,90), cách 2,358 m | Người chơi (−5,499, −6,249), móng 3280 chạm ở 0,533 s, một GameOver |
| Điểm khảo sát sát tủ (−4,00, −4,60) và (−6,00, −4,60) | Không thấy tư thế đạt qua rà soát tĩnh | Chỉ khảo sát; không tính là ca Attack đã chạy |

Lần thử đầu ở cuối lối đi dừng ở assert tọa độ vì người chơi dịch ngang khi tạo tiếng động. Sau khi sửa giới hạn vị trí trong bài thử, lượt kế tiếp ghi nhận đòn hụt thật ở 2,58 m. Đây là ca hụt dẫn tới thay đổi ưu tiên điểm gần. Cả hai lượt giữ trong kết quả gốc.

## Kết quả

| Hạng mục | Trạng thái | Bằng chứng |
|---|---|---|
| ROOM 304 | PASS tại hai vị trí | Cả hai ca dùng tuyến thật từ Reception, qua reveal và cửa phòng 304. |
| ATTACK | PASS trong các ca đã chạy | 17.058 mẫu skin ở hai ca 304, không ghi nhận xuyên vật cản với ngưỡng cũ 0,00001 m. Quái dừng trước đòn; đòn lấy đà không bắt ngay. |
| HIT VALIDATION | PASS | Móng phải phải chạm CharacterController trong cửa sổ hit. Hành lang, tường che và người chơi thoát khỏi móng đều được kiểm tra. |
| GAMEOVER | PASS | Một hit và một lần mở UI mỗi ca bắt. Hành vi Watcher, Pause/Resume, Retry, Main Menu và New Game qua kiểm thử. |
| REGRESSION | PASS | 17/17 PlayMode, 9/9 EditMode. Ca 301–303 vẫn xác nhận hit thật. 16 lượt qua bốn cửa theo hai hướng, hai kiểu bò; tuyến chính 160/160 bước và ending. |
| VISUAL REVIEW | Đã kiểm tra video, chờ người dùng duyệt | [Video PlayMode](Validation/Prompt10C2E3/Subject017_Combat_10C2E3.mp4) dài 11,25 s, 225 khung. 304 tiếp cận → trúng → GameOver; 303 né ngang → hụt → hồi phục. Camera, đèn pin và ánh sáng gameplay; video không có audio. Cảnh hit quay trước khi bổ sung ưu tiên điểm gần, ca cuối xác nhận lại cùng vị trí và thời điểm hit. |

Baseline 304 là SKIP do từ chối an toàn. Hai lượt trước bản sửa cuối ghi 1/2 và 3/4 PASS, với ca cuối lối đi lần lượt dừng ở assert tọa độ rồi hụt thật. Lượt 17/17 dùng bản ưu tiên điểm gần đã kiểm chứng.

## Chi phí trong Editor

| Phép đo | Vị trí cũ | Cuối lối đi |
|---|---:|---:|
| Khởi phát Attack | 0,050 ms | 0,036 ms |
| Kiểm tra vùng quét, trung bình / đỉnh | 0,013 / 0,032 ms | 0,019 / 0,038 ms |
| Hit validation, gồm chuyển GameOver | 1,646 ms | 1,605 ms |
| Mở GameOver trong mẫu hit | 1,536 ms | 1,538 ms |
| Đỉnh AI / motor | 2,777 / 2,443 ms | 2,831 / 2,182 ms |
| Khung Editor, trung bình / p95 / đỉnh | 7,15 / 8,25 / 24,38 ms | 7,69 / 9,39 / 28,57 ms |

Ca né ngang đo trung bình 0,201 ms mỗi kiểm tra hit, đỉnh 0,281 ms. Trong hai ca 304, 18/19 khung trên 16,7 ms trùng với một lần GC được ghi nhận. Bước BakeMesh/kiểm tra skin riêng của QA đạt tới 18,67 ms trong ca cuối lối đi. Đỉnh khung 28,57 ms có 17,57 ms ở bước này và tổng AI/motor dưới 0,05 ms. Đây là tương quan trong Editor; chưa tách được chi phí render của phần thời gian còn lại.

## Tệp và giới hạn

- Mã chạy game sửa ở `Scripts/AI/Subject017Approach.cs` và `Scripts/AI/Subject017Encounter.Combat.cs`. Kiểm tra mới ở `Tests/PlayMode/Subject017Room30410C2E3PlayTests.cs`, tái dùng fixture chiến đấu 10C.2E.2.
- Checkpoint `Checkpoints/Prompt10C2E3_20261105/BeforeRoom304.zip` có 437 tệp, CRC PASS, SHA-256 `1ed7eb0011459fe3e46e6f65517836e3478c1cec01c98c64104f343ffcba722a`. So sánh manifest có 434 tệp cũ khớp và 3 tệp cũ đổi đúng phạm vi. Scene, hình học/collider, NavMesh, Watcher, strike profile và clip gốc khớp checkpoint. HospitalLevel sạch, 0 missing script, 1 AudioListener. Compile 0 lỗi; còn cảnh báo CS0618 có sẵn ở test cũ.
- Chỉ các điểm đã thử được duyệt. Tư thế thiếu chỗ, bị che hoặc nằm ngoài vùng cho phép vẫn dùng hành vi an toàn. Hộp GameOver chung trong video vẫn có dòng chữ nhắc The Watcher khi Subject 017 bắt người chơi.
- Bằng chứng gốc gồm [lượt native cuối](Validation/Prompt10C2E3/FinalNativePlayModeResults.xml), [EditMode](Validation/Prompt10C2E3/FinalNativeEditModeResults.xml), [baseline](Validation/Prompt10C2E3/BaselineRoom304Results.xml), [rà soát tọa độ gốc](Validation/Prompt10C2E3/Room304ExactBaseline10C2E3.txt) và [log tuyến chính](Validation/Prompt10C2E3/Regression/Critical/LiveCriticalPath.txt).
