# PROMPT 10C.2B-LITE — NavMesh & Safe Locomotion

28/10/2026 — Unity6000.5.6f1 / AI Navigation2.0.14.

**NAVMESH PASS / SPAWN PASS / TRAVERSAL PASS trong các lượt QA đã thử / GAMEPLAY PRESERVATION PASS.** Chất lượng hình dáng/chuyển động vẫn chờ người dùng duyệt như10C.2A.

## Triển khai

- Checkpoint: `Checkpoints/Prompt10C2B_LITE_20261028_Before/BeforeModifiedFiles.zip`, kèm manifest SHA-256 toàn bộ nguồn.
- Data riêng: `Assets/_TheLastShift/Settings/Navigation/Subject017Floor03.asset` (22.828 byte). Agent type **Subject 017 Floor 3 / −334000983**; radius0,65m từ core body rộng1,202m, height1,55m, climb0,05m, slope0°, voxel0,03m. Không dùng tầm với tay làm radius; không đổi scale/mesh/clip.
- Surface riêng `Subject017Navigation_Floor03_QA`: thu collider thật trong volume `(24;2,1;20)m`, tâm `(3;8,8;3)`. Modifier NotWalkable chặn cầu thang xuống, chỉ ảnh hưởng agent type mới. Không overwrite dữ liệu Watcher.
- Prefab variant mới `Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab`, kế thừa Subject017_Doorway; scene instance **inactive** tại marker303 `(10,5;8,3;9)`. Spawn QA lấy vị trí NavMesh hợp lệ quanh marker. Không có auto-activation.
- Motor mới `Scripts/Navigation/Subject017Floor3Motor.cs`: chỉ nhận lệnh QA; NavMeshAgent sở hữu vị trí, motor điều khiển hướng. `updatePosition=true`, `updateRotation=false`, root motion=false; không off-mesh traversal. Đích khác tầng bị từ chối; generic within-zone command không được vượt sang phòng khác.
- Bổ sung `PrepareNarrowApproach` vào bộ chọn animation10C.2A để thu dáng trước khi tới waypoint đăng ký thật. Đăng ký tại2,8m trước mặt cửa, chờ blend0,32s/căn hướng, agent đi theo đường giữa tới1,5m sau cửa, rồi trả clip thường. Tôn trọng `RequiresMovementHold`; dừng nếu lệch tâm>2cm. Tốc độ stride Crawl0,184615m/s; FastCrawl0,533333m/s, tốc độ animation khi đi lấy theo velocity thực.

## Kiểm tra thực tế

- **30/30 đường hoàn chỉnh** giữa sáu điểm đại diện: 301,302,303,304 và hai điểm Corridor03; kiểm tra lại sau khi nạp scene. Không sample được type mới ở tầng2, cầu thang xuống hoặc upper landing bị chặn.
- **16/16 lượt agent thực đạt:** bốn cửa × vào/ra × Crawl/FastCrawl. Mỗi lượt đi khoảng4,30m; không dịch Transform hoặc teleport trong đoạn qua cửa. Collider cửa và toàn bộ BoxCollider gần tầng3 được kiểm tra từ skin thật mỗi native frame60Hz.

| Cửa | Crawl hai hướng: hở frame nhỏ nhất | FastCrawl hai hướng: hở frame nhỏ nhất |
|---|---:|---:|
|301|91,8mm|76,8mm|
|302|91,8mm|76,8mm|
|303|91,8mm|76,8mm|
|304|91,8mm|76,8mm|

Các AABB tính từ toàn bộ vertex skin tách dương khỏi frame, nên toàn bộ triangle nằm ngoài frame tại pose được đo; không dựa vào capsule. Không phát hiện vertex xuyên các collider khác trong các lượt này. Không có failure door/vertex/penetration còn lại cần ghi.

- Native spawn marker303 → agent đi tới `(10,5;8;5,2)` trong phòng303: PASS; Pause đóng băng root/skin, Resume đi tiếp: PASS; từ chối đích tầng2 và vùng ngoài301–304/Corridor03: PASS. Recheck1/1 sau khi siết phân loại vùng.
- Door302 lệch hướng20°: agent đứng chờ pose/căn hướng, chỉ tiến khi đã thẳng: PASS. Recheck1/1 xác nhận cờ runtime updatePosition/updateRotation.
- **EditMode3/3 PASS; PlayMode5/5 PASS**, gồm một smoke test gốc `SceneExitWithCollectedKeyOpensCompletionAndBlocksGameplay`. Không chạy full suite, không build hoặc package.
- Hai test Editor ban đầu FAIL do truy vấn NavMesh với scene preview chồng lên scene thật và giả định `updateRotation` được serialize trong prefab. Đã dùng một scene đã lưu duy nhất và chuyển kiểm tra cờ đó sang native runtime; chạy lại PASS. Kết quả ban đầu giữ ở `EditInitial.json`.
- Console cuối:0 error/0 warning; scene sạch sau lưu/nạp,0 missing scripts, một AudioListener,33Light/30circuit. Subject017 vẫn inactive; timeScale1/captureFramerate0.

## Bảo toàn và file thay đổi

Đối chiếu checkpoint: chỉ ba file nguồn cũ thay đổi có chủ đích — `Scenes/HospitalLevel.unity`, `Scripts/Presentation/Subject017DoorwayAnimator.cs`, `ProjectSettings/NavMeshAreas.asset`. Mọi block YAML object/component cũ trong HospitalLevel giữ nguyên; chỉ append owner mới vào danh sách root. Hai cấu hình agent cũ và asset WatcherFloor02 giữ nguyên. Các file nguồn còn lại giống từng byte, gồm Floors1–3, puzzle/keypad1408, generator, inventory, ánh sáng, audio, Pause/Settings, ending/credits và sáu clip gốc. Tùy chọn test runner đã phục hồi.

File mới chính: motor; prefabQA; dataNavMesh; `Editor/Subject017Navigation10C2B/Subject017NavigationAuthoring10C2B.cs` và assembly Editor riêng; hai file test `Subject017Navigation10C2BTests.cs` / `Subject017Navigation10C2BPlayTests.cs`; báo cáo này và `Documentation/Validation/Prompt10C2B_LITE/`.

## Giới hạn / tiếp theo10C.2C

- Các lượt cửa bắt đầu tại waypoint approach hợp lệ rồi agent tự đi tới exit; không dùng các lượt độc lập này để tuyên bố đã kiểm tra mọi tuyến liên phòng liên tục. Motor yêu cầu caller đưa tới approach trước; không tự cắt đường tới cửa từ vị trí bất kỳ. NavMesh complete path không tự chứng nhận mọi góc quay của mesh dài/asymmetric.
- Trước AI10C.2C, cần ghép và thử tuyến liên phòng liên tục từ marker303 qua các approach/exit, nhất là quay đầu/phía sâu304 và chuyển lane trong Corridor03; giữ kiểm tra mesh, không bypass bằng resize hay đổi geometry. Chưa có blocker trong các lượt đã chạy, nhưng các tuyến mở rộng chưa được chứng nhận.
- Chưa thêm nghe/nhìn, patrol, chase, attack/GameOver hoặc kích hoạt theo story. Chưa làm IK khóa bàn tay khi pivot/đổi dáng; visual acceptance vẫn pending. Không phát sinh audio mới hay đổi preferences.

Chi tiết: `Connectivity.txt`, `CrawlAgentDoorways.json`, `FastCrawlAgentDoorways.json`, `SpawnMovementPause.txt`, `AlignmentHold.txt`, `EditMode.json`, `PlayMode.json`, `AlignmentRecheck.json`, `Preservation.json`, `FinalScene.json`. Không tạo ảnh/video bổ sung trong lượt LITE này.
