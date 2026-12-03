# THE LAST SHIFT · 10C.2E.2

**Trạng thái tổng thể · PARTIAL**  
Unity 6000.5.6f1 · HospitalLevel · 05/11/2026

Subject 017 đã đánh trúng collider thật và mở GameOver đúng một lần ở các vị trí đã kiểm chứng trong phòng 301, 302 và 303. Ở vị trí thử trong phòng 304, bộ kiểm tra không tìm được tư thế đánh an toàn nên giữ Chase. Phòng 304 chưa đạt tiêu chí Attack.

## Attack và quyền mở GameOver

- `Chase → Attack → Caught` khi xác nhận trúng. Khi hụt, Subject 017 chuyển sang `Recovery` trong 2 giây rồi trở lại Chase nếu còn thấy người chơi, hoặc sang Search nếu mất dấu.
- Chỉ bắt đầu từ Chase hợp lệ, khi hai nhân vật ở cùng phòng 301–304, khoảng cách 2,2–2,8 m, đầu quái có tầm nhìn, motor đã tới và dừng, hướng quay hợp lệ, toàn bộ vùng quét của tư thế đánh và hồi phục không chạm vật cản. Đang qua cửa, đang giữ an toàn, quá gần, đang Pause hoặc đã có trạng thái kết thúc đều chặn Attack. Corridor03 nằm ngoài vùng được duyệt.
- Dùng clip Attack gốc 1,45 giây, khóa hướng vào vị trí vừa xác nhận với hiệu chỉnh −9° theo quỹ đạo móng phải. Bài thử cô lập dùng vị trí bắt đầu cố định, collider người chơi bán kính 0,3 m, cao 1,8 m. Ghi nhận 60 mẫu điểm tiếp xúc trong khoảng 0,550–0,817 giây. Cửa sổ kiểm tra runtime là 0,52–0,86 giây của clip.
- Sau khi Animator và người chơi cập nhật, runtime tái tạo 11 điểm bề mặt móng từ mesh, trọng số skin và ma trận xương. Điểm chạm phải nằm trong collider hiện tại của người chơi và đường từ móng tới điểm đó phải thông thoáng. Sai số so với `BakeMesh` trong phép đo native tối đa 0,0022 mm. Không mở rộng collider người chơi.
- GameOver dùng quyền sở hữu hiện có của `UIStateManager` và `WatcherGameOverView`. Pause giữ vị trí và thời gian clip. Retry, Main Menu và New Game trả Subject 017 về Dormant. Dùng lại cue GameOver hiện có với Master/SFX.

## Kết quả theo phòng

| Khu vực | Kết quả PlayMode | Tiếp xúc thực tế |
|---|---|---|
| 301 | PASS ở vị trí đã thử sau khi đi từ Reception | Đỉnh 3280 ở 0,533 s, một hit và một GameOver |
| 302 | PASS khi người chơi đi sâu vào phòng, tại x≈2,17 và z≈4,75 | Đỉnh 3280 ở 0,533 s, một hit và một GameOver |
| 303 | PASS từ tuyến chơi thật qua cầu thang và vùng reveal | Đỉnh 3280 ở 0,533 s, một hit và một GameOver |
| 304 | Chưa đạt Attack tại x≈−5,5 và z≈−5,42 | Chase tiếp tục, 0 Attack, 0 hit |
| Corridor03 và người chơi phía sau | PASS kiểm tra từ chối | 0 Attack, 0 hit |

Các ca 301/302 cô lập phòng được phép đánh để đo riêng mỗi phòng. Người chơi vẫn thực hiện tương tác, mở cửa và di chuyển bằng CharacterController, Subject 017 di chuyển bằng NavMeshAgent. Ca 303 chạy từ Reception với cấu hình Attack mặc định. Ca nấp tường, ca phía sau/Corridor03 và ca Watcher đặt vị trí ban đầu có kiểm soát rồi để hành vi diễn ra trong PlayMode.

## Kiểm thử và bằng chứng

| Hạng mục | Trạng thái | Bằng chứng |
|---|---|---|
| ATTACK ANIMATION | PARTIAL theo phòng | 14.685 mẫu skin kiểm tra trong các ca 301–303, không ghi nhận xuyên vật cản với ngưỡng cũ 0,00001 m. 304 chưa phát Attack ở vị trí đã thử. |
| HIT VALIDATION | PASS trong các ca đã kiểm chứng | Va chạm thật ở 301–303. Chạy thoát lúc lấy đà cho kết quả 1 miss, 0 hit và Recovery → Search. Ca nấp sau tường gốc cho 0 hit và 0 GameOver. |
| GAMEOVER | PASS | Một quyền mở GameOver mỗi lần bắt. Kiểm tra Pause/Resume, Retry, Main Menu/New Game, và Watcher dùng đường GameOver cũ. |
| NAVIGATION SAFETY | PASS trong phạm vi đã chạy | 16 lượt qua cửa với Crawl/FastCrawl, hai hướng qua bốn cửa, 19.916 mẫu. Khoảng cách nhỏ nhất với khung cửa khoảng 77 mm. Giữ chuyển động khi căn cửa 302, từ chối đích tầng 2. |
| REGRESSION | PASS trong phạm vi đã chạy | PlayMode cuối **10/10**, EditMode **9/9**. Tuyến chính **160/160** bước, gồm Watcher và kết thúc. Hai ca Esc/Ending/overlay PASS. |
| PERFORMANCE | Đã đo trong Editor | Xem số liệu bên dưới. |

Phép thử tiếp xúc cô lập PASS 1/1. Ma trận chiến đấu trước lượt cuối có **8 PASS, 1 FAIL, 1 SKIP**. Ca 302 gần cửa hết thời gian chờ Attack, sau đó PASS ở vị trí sâu hơn. Ca 304 là SKIP do từ chối an toàn, không tính là Attack thành công. Lần dựng thử nấp tường đầu tiên cũng không vào Attack đúng thời hạn. Bài thử sau từ vị trí trung tâm chạy qua cửa gốc và xác nhận tường chặn tầm nhìn. Lượt cuối kiểm tra lại 302, 303, Watcher, tuyến chính, cửa và Esc. Số 10/10 không bao gồm một ca Attack thành công ở 304.

Kết quả gốc trong [Validation/Prompt10C2E2](Validation/Prompt10C2E2/), gồm [PlayMode cuối](Validation/Prompt10C2E2/FinalNativePlayModeResults.xml), [EditMode](Validation/Prompt10C2E2/FinalNativeEditModeResults.xml), [ma trận trước lượt cuối](Validation/Prompt10C2E2/FirstCombatMatrixResults.xml), [mẫu tiếp xúc](Validation/Prompt10C2E2/Controlled303SurfaceContact.csv) và [log 160 bước](Validation/Prompt10C2E2/Critical/LiveCriticalPath.txt).

## Chi phí trong Editor

| Phép đo | Kết quả |
|---|---|
| Kiểm tra bắt đầu Attack, các ca 301–303 | 0,045–1,200 ms/lần |
| Kiểm tra vùng quét, trung bình theo ca | 0,014–0,021 ms/lần, đỉnh 0,125 ms trong ca chạy thoát |
| Hit validation khi trúng, gồm mở GameOver | 1,734–3,423 ms, trong đó mở GameOver 1,674–2,091 ms |
| Hit validation khi hụt | Trung bình 0,001–0,004 ms/lần, đỉnh 0,056 ms |
| Đỉnh motor và AI trong ma trận đã đo | 10,340 ms và 19,201 ms |
| Thời gian khung Editor ở 301–303 | Trung bình 8,12–9,37 ms, p95 8,42–11,26 ms, đỉnh 79,55 ms |

Số đo khung bao gồm tải của Editor và kiểm thử skin. Runtime chỉ xử lý các điểm móng đã chọn trong cửa sổ hit. Các tư thế chưa thử và tiếp xúc thoáng qua giữa hai khung vẫn nằm ngoài phạm vi xác nhận.

## Tệp và checkpoint

- AI và hit profile: `Subject017Encounter.cs`, `Subject017Encounter.Combat.cs`, `Subject017Approach.cs`, `Subject017StrikeProfile.cs`, `Resources/Subject017StrikeProfile.asset`.
- Motor, UI và audio: `Subject017Floor3Motor.cs`, `UIStateManager.cs`, `WatcherGameOverView.cs`, `EnvironmentAudioController.cs`.
- Công cụ kiểm chứng: `Editor/Subject017StrikeAudit10C2E2.cs`, bốn bộ PlayMode `Subject017*10C2E2PlayTests.cs` và `Subject017Encounter10C2DEditTests.cs`.
- Checkpoint `Checkpoints/Prompt10C2E2_20261105/BeforeAttack.zip`, 421 tệp, CRC PASS, SHA-256 `8e79cc04f0c0e19d2ef847cb19e0cbacbe7325fdd1be53ce25531e43f7fd3648`. So với manifest, 414 tệp cũ khớp và 7 tệp cũ đổi đúng phạm vi. HospitalLevel, collider, model/rig/clip gốc, Watcher AI/NavMesh, tiến trình và ending/credits khớp checkpoint.
- HospitalLevel sạch, 0 missing script, 1 AudioListener, Subject 017 Dormant với scale (1,1,1), timeScale 1. Console cuối 0 lỗi và 0 cảnh báo. Kiểm thử chạy trong Editor.
