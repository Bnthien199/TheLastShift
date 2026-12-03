# PROMPT 10C.2A — Subject 017 doorway-safe crawling

Ngày thực hiện: 28/10/2026. Unity 6000.5.6f1 / HospitalLevel.

**ANIMATION CLEARANCE PASS trong điều kiện đã thử.**  
**VISUAL QUALITY PENDING USER REVIEW.**  
**GAMEPLAY PRESERVATION PASS.**

## 1. Checkpoint và nguồn được giữ nguyên

Checkpoint đầy đủ: `Checkpoints/Prompt10C2A_20261028_Before/ProjectSource.zip`, 5.966 file gốc, CRC đạt; SHA-256 `a290a09bbf6bc6b5e5ee8aaf087da44180e97ef89d505b9981249de2ec1352d7`.

Đối chiếu cuối: **5.966/5.966 file gốc giống từng byte**, gồm prefab/mesh/material/rig/sáu clip Subject017, HospitalLevel, khung cửa, collider, Watcher và NavMesh cũ, script gameplay, lighting, audio, ending/credits. File bằng chứng lịch sử bị test ghi lại đã được sao chép sang Prompt10C2A rồi phục hồi từ checkpoint; tùy chọn EnterPlayMode do test runner đổi cũng được phục hồi. Chỉ thêm file tích hợp, kiểm thử và tài liệu mới.

## 2. Thay đổi animation chính xác

- Tạo riêng `Crawl_Doorway` (2,6 s) và `FastCrawl_Doorway` (1,35 s), loop in-place; scale toàn bộ rig `(1,1,1)`.
- Đổi pole khuỷu từ `(±1, 0,15, -0,6)` sang `(±0,30, 0,15, -1)`; pole gối từ `(±0,7, 0,16, 0,8)` sang `(±0,45, 0,16, 0,95)`. Giải hai đoạn xương giữ độ dài chi.
- Thu bàn tay tối đa **2,5 cm trong pha nhấc tay**, theo sin²; không dịch điểm tì trong pha tiếp đất. Giữ hướng cổ tay và quỹ đạo cổ chân gốc. Tay/khuỷu vẫn chuyển động, không khóa pose.
- Bake 120 Hz cộng tất cả thời điểm key gốc; sửa sai lệch nội suy bàn tay FastCrawl 2,4 mm ở bản thử đầu. Kiểm thử cuối kiểm soát sai lệch so với quỹ đạo yêu cầu <1,5 mm, độ dài đoạn xương ±2 mm, stance drift <3 mm ở tốc độ stride đã định.
- Controller và prefab **variant** riêng; mesh 9.964 vertex / 18.164 triangle, weights, UV, avatar và vật liệu vẫn tham chiếu nguồn gốc.

| Clip | Bề ngang gốc | Bề ngang biến thể |
|---|---:|---:|
| Crawl | 2,205403 m | 2,003441 m |
| FastCrawl | 2,249624 m | 2,037791 m |

Đo toàn bộ vertex skin thật: 48 pose/clip của bằng chứng nguồn cũ, 96 pose/clip biến thể; thêm kiểm thử độc lập 240 pha/clip và yaw ±5°. Không dùng `Renderer.bounds` bảo thủ để báo bề ngang. Bề ngang này không tự chứng minh qua cửa.

## 3. Chuyển tiếp và khoảng hở native

`Subject017DoorwayAnimator` chỉ chọn clip, giữ Idle cho đến khi caller yêu cầu locomotion. Crossfade 0,32 s giữ pha; chuyển vào dáng cửa từ khoảng cách 3 m, trả về clip thường khi root vượt mặt cửa 1,25 m. Không sở hữu di chuyển, quay hay root motion. Yêu cầu đăng ký quá muộn (>−2,7 m) bị từ chối; có tín hiệu `RequiresMovementHold` để motor tương lai chờ pose/căn hướng.

**128/128 lượt native đạt:** 301–304 × hai hướng ±Z × hai gait × pha bắt đầu 0/0,25/0,5/0,75 × thẳng/xoay nhẹ ±5°. Mỗi lượt root đi 4,25 m, từ −2,75 m tới +1,50 m qua mặt cửa; tốc độ Crawl 0,184615 m/s, FastCrawl 0,533333 m/s. Có regular→doorway→regular, cả vào/ra, chuyển tiếp và đổi hướng gần cửa.

| Cửa | Lượt | Crawl: hở nhỏ nhất | FastCrawl: hở nhỏ nhất | Xuyên frame |
|---|---:|---:|---:|---:|
| 301 | 32 | 49,3 mm | 46,6 mm | 0 |
| 302 | 32 | 49,3 mm | 46,6 mm | 0 |
| 303 | 32 | 49,3 mm | 46,6 mm | 0 |
| 304 | 32 | 49,3 mm | 46,6 mm | 0 |

Native Animator chạy bằng PlayerLoop ở bước mô phỏng 60 Hz, không `SampleAnimation` hoặc `Animator.Update` thủ công trong đoạn đi qua cửa. Bake skin mỗi ba frame (**20 Hz; tổng 39.616 pose-mesh**). AABB thế giới tính từ toàn bộ vertex skin luôn tách khỏi BoxCollider khung/tường nguyên bản theo ít nhất một trục; đây là chứng nhận bảo thủ cho cả triangle tại các pose đã đo. Không dựa vào capsule hay NavMesh.SamplePosition. Các probe độc lập chạy song song để giảm thời gian test, không phải bài test đám đông/hiệu năng.

Tái hiện lại blocker nguồn trong native PlayMode: Crawl tại cửa302 xuyên **2,089 mm**, vertex7654 / UpperArm.L_24; FastCrawl lệch ngang +0,09 m xuyên **21,114 mm**, vertex6824 / Elbow.L_23. Hai test này PASS nghĩa là tái hiện đúng lỗi cũ. Dữ liệu chạy mới ở `Validation/Prompt10C2A/OriginalBlockerReproduced/`.

Không phát hiện vertex/triangle xuyên frame ở các lượt biến thể đã thử; không có danh sách va chạm còn lại trong ma trận này. Không chứng nhận quay ngang người, offset tùy ý, tốc độ khác, vật cản ngoài khung cửa hoặc đường AI chưa tồn tại.

## 4. Kiểm thử và bảo toàn gameplay

- **EditMode 29/29:** sáu test biến thể, 15 test nguồn Subject01710C1, tám test VisualOptimization10B6. Kiểm tra scale/mesh/material, tiếp đất, loop, độ dài chi, biến dạng hữu hạn, pose động, envelope, từ chối đăng ký muộn, source/controller/gameplay owners.
- **PlayMode 11/11:** ba test doorway (128 lượt và Idle/Pause/Resume/hold), một test quay native, năm hồi quy gameplay và hai test tái hiện blocker nguồn.
- Hồi quy đã chạy thực tế: Watcher patrol/footstep/đứng yên; Pause đóng băng Watcher và horror timer rồi tiếp tục; phím Esc bằng InputSystem có explicit Editor routing cho Pause/Settings/Inventory; Esc-to-Credits giữ completion ownership; scene exit với key mở Completion và chặn gameplay.
- Không chạy lại toàn tuyến 112/160 bước; không thay đổi gameplay scene. Main scene cuối vẫn sạch: 1.560 GameObject, 33 Light / 30 circuit, một agent Watcher, một AudioListener, không Subject017 mới, không script thiếu, marker303 `(10,5; 8,3; 9)`, timeScale=1, captureFramerate=0.
- Lần native đầu dừng do bộ lọc test cửa304 chỉ lấy hai jamb mà chưa lấy hai tường CorridorSouth dùng chung. Đã sửa **test**, không đổi collider; chạy lại ma trận đạt. Lỗi nội suy FastCrawl ban đầu cũng được sửa và kiểm thử lại, không bỏ qua failure.
- Không có lỗi compile hoặc runtime gameplay trong kiểm tra cuối. Có warning metadata màu của VideoImporter/WindowsMediaFoundation đối với MP4 bằng chứng (`Color primaries 0 ... fallback`); không liên quan animation, NavMesh hoặc gameplay. Video đã giải mã đủ mọi frame; màu video chờ người dùng xem.

Kết quả chi tiết: `EditCorrected.json`, `EditRegressionFinal.json`, `NativeFinal.json`, `VideoFinal.json`, `RegressionFinal.json`, `Crawl_NativeClearance.json`, `FastCrawl_NativeClearance.json`, `ProtectedFilesVerification.json`. Các failure ban đầu được giữ trong `EditInitial.json` và `NativeInitialSetupFailure.json`.

## 5. File mới và bằng chứng

Các đường dẫn dưới đây tương đối với `Assets/_TheLastShift/`:

- `Scripts/Presentation/Subject017DoorwayAnimator.cs`
- `Editor/Subject017DoorwayAuthoring10C2A.cs`
- `Editor/Subject017DoorwayEvidence10C2A.cs`
- `Art/Subject017/Doorway10C2A/{Crawl_Doorway.anim,FastCrawl_Doorway.anim,Subject017_Doorway.controller,README.md}`
- `Prefabs/Characters/Subject017_Doorway.prefab`
- `Tests/EditMode/Subject017Doorway10C2ATests.cs`
- `Tests/PlayMode/Subject017Doorway10C2APlayTests.cs`
- `Tests/PlayMode/Subject017DoorwayVideo10C2APlayTests.cs`
- Báo cáo này, metadata Unity đi kèm và `Documentation/Validation/Prompt10C2A/`.

**Đúng hai contact sheet:**

1. `Subject017_OriginalVsDoorway.png`: pose gốc/biến thể, cùng camera và pha0,625; ánh sáng preview riêng. Đây là ảnh pose sampled skin, không dùng làm chứng nhận chuyển động.
2. `Subject017_NativeDoorClearance.png`: bốn khung cửa thật, ảnh từ native PlayMode; ghi rõ đèn phụ chẩn đoán tạm thời. Khoảng hở lấy từ toàn bộ lượt test, không suy ra từ ảnh.

Ảnh gốc 1920×1080, contact sheet 1920×1270. Không đổi ánh sáng sản xuất; đèn/camera chẩn đoán chỉ tồn tại trong test rồi hủy.

**Video:** `Subject017_Door302_Native.mp4`, native Crawl và FastCrawl đi qua Door302, có vào/ra clip Doorway, **745 frame / 24 fps / 31,04 s**, source960×540 + khung chú thích thành960×600, không âm thanh. Chỉ ghép các frame PlayerLoop thật, không sinh chuyển động hoặc nội suy video. Đã giải mã toàn bộ745frame. Dùng fixed simulation delta, không phải đo FPS thời gian thực. Xem `NativeVideoFrames.csv` và `VideoIntegrity.json` cho time/state/root và SHA-256 thực tế.

## 6. Giới hạn và tích hợp sau

- **Chờ người dùng duyệt hình dáng/chuyển động qua video.** Kiểm thử hình học không thay thế đánh giá tự nhiên, tiếp xúc tay/chân và biến dạng da bằng mắt; chưa có chứng nhận tự giao cắt triangle-triangle trên mọi pose hoặc kiểm tra mọi góc quay.
- Bộ điều khiển tương lai phải đăng ký portal sớm, căn theo tâm cửa trước khi tiến, tuân thủ hold, giữ hướng trong ±5° và gắn cùng tỉ lệ tốc độ/stride. Sai lệch ngang tối đa đề nghị2cm để giữ reserve; offset này chưa được coi là lượt native đã kiểm tra. PlaybackRate khác1 và quay gắt phải kiểm tra thêm.
- Hai clip mới khoảng6,6MB ở dạng YAML trên đĩa. Không thêm renderers/triangles/light trong scene sản xuất; chưa đo chi phí sampling clip/AI trong gameplay có hai enemy, không tuyên bố FPS.
- Không thêm enemy activation, Floor3 NavMesh, NavMeshAgent, hearing/vision, patrol/chase, Attack/GameOver integration; không Windows build hoặc đóng gói.
- Attribution được giữ: **Lesser Cyclops Variant Rig — DM-913 — CC BY4.0**, [nguồn](https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0), [giấy phép](https://creativecommons.org/licenses/by/4.0/). README biến thể ghi rõ thay đổi pose; attribution nguồn và credits hiện tại không bị sửa. Giữ credit này khi tích hợp playable sau này.
