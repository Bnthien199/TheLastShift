# PROMPT10C.2C — SUBJECT017 HUNTING AI

Ngày28/10/2026. **OVERALL: BLOCKED — dừng tại navigation gate theo điều kiện STOP của yêu cầu.** Chưa triển khai hoặc kích hoạt hunting AI trên nền route đang xuyên tường.

| Hạng mục | Kết quả hiện tại |
|---|---|
|NAVIGATION|**BLOCKED:** tuyến liên tục bị va chạm ở Corridor03 → approach302. NavMesh connectivity/bốn cửa riêng lẻ của10C.2B không phải chứng nhận tuyến này.|
|DETECTION|**NOT IMPLEMENTED / NOT TESTED**; chưa thêm nghe/nhìn.|
|AI|**NOT IMPLEMENTED / NOT TESTED**; chưa thêm activation/reveal/patrol/chase.|
|ANIMATION|**PARTIAL:** tái sử dụng FastCrawl_Doorway thật; tay thu vào không giải quyết bao đầu/thân khi chạy chéo trong hành lang. Chưa duyệt visual.|
|GAMEOVER|**NOT INTEGRATED / NOT TESTED** cho Subject017; giữ nguyên ownership cũ.|
|REGRESSION|**SOURCE PRESERVATION PASS**; chưa chạy lại tuyến gameplay/ending native trong lượt này, không tuyên bố regression runtime PASS.|

## Checkpoint và phạm vi

Checkpoint: `Checkpoints/Prompt10C2C_20261028_Before/BeforeIntegration.zip` (117 file có thể cần tích hợp), kèm manifest SHA-256 của **6.120 file nguồn**. ZIP kiểm tra CRC đạt; SHA-256 `45d6674c2af5e40e2c9b8e59d48e10b662fd3ef0a56aafd8ba4bc764f01f66d5`.

Đối chiếu sau kiểm thử: **6.120/6.120 file nguồn gốc giống từng byte**. HospitalLevel, motor10C.2B, NavMeshData, agent settings, prefab/mesh/sáu source clip, Watcher, geometry/collider, nguồn điện/30circuit, inventory/keypad, Pause/Settings, audio và ending/credits không bị sửa. Subject017 trong scene sản xuất vẫn inactive.

Chỉ thêm kiểm thử `Assets/_TheLastShift/Tests/PlayMode/Subject017ContinuousRoute10C2CPlayTests.cs`, báo cáo và bằng chứng tại `Documentation/Validation/Prompt10C2C/`. Cầu nối Test Framework Editor-only dùng khi MCP lỗi được lưu dạng text trong thư mục bằng chứng, không để chạy nền sau kiểm tra. Không build Windows, package hoặc thêm art.

## Native test đã thực thi

Unity6000.5.6f1 / Test Framework thật trong Editor. MCP server có phản hồi nhưng client của phiên chat lỗi initialize; dùng `TestRunnerApi` của Unity thay cho công cụ MCP. Kết quả không được giả lập.

Test: `TheLastShift.Tests.Subject017ContinuousRoute10C2CPlayTests.Continuous303To302To301To304To303WithoutWarps`.

- Kế hoạch:303 →302 →301 →304 →303, với waypoint approach/exit nền10C.2B.
- **Một lần spawn hợp lệ duy nhất** tại marker303, resolve lên NavMesh tầng3; sau đó mọi dịch chuyển root do NavMeshAgent. Không Warp/teleport giữa các chặng, không dịch player, không inject inventory và không mock enemy movement.
- Hoàn thành chặng marker303 → approach cửa303 `(10,5;8;4,3)` và cửa303 → Corridor03, gồm hold/căn hướng và trả gait thường.
- **Dừng ở chặng thứ ba**, Corridor03 → approach302 `(2,5;8;-1,3)`. Chưa tới302/301/304 hoặc trở lại303; không ghi PASS cho các chặng chưa chạy.
- **Kết quả:0 PASS /1 FAIL**, thời gian test38,853s (toàn batch38,943s). Có **2.358 lần kiểm tra skin sống** ở bước mô phỏng60Hz, đối chiếu vertex với BoxCollider gốc; dừng ngay khi phát hiện penetration.

## Va chạm chính xác

| Thuộc tính | Giá trị |
|---|---|
|Collider|`Wall03_CorridorSouth_1`|
|Hierarchy|`EnvironmentRoot/Hospital/Floor03/Corridor03_RestrictedSpine/Wall03_CorridorSouth_1`|
|Gait / stage|`FastCrawl_Doorway` / `Moving`|
|Bone / vertex|`Head_30` /5032; sáu vertex nằm trong collider ở frame phát hiện|
|Native frame / phase|2378 / normalizedTime11,59510231 (pha chu kỳ0,59510231)|
|Root|`(2,8093646;8,0050001;-1,2497282)`|
|Yaw|260,770111°|
|Vertex thế giới|`(1,1474127;8,9109440;-2,4023788)`|
|Độ xuyên lớn nhất tại frame đầu|**0,002378798m ≈2,379mm**|

Đây là vertex skin nằm trong collider thật, không phải capsule overlap hoặc kết luận từ ảnh. Root vẫn nằm trên NavMesh hợp lệ. Đầu vươn dài phía trước và lệch bên; radius0,65m cùng quỹ đạo capsule không bảo đảm toàn mesh tránh tường khi đi chéo/quay. Clip Doorway thu khuỷu/gối nhưng giữ đầu/thân gốc, vì vậy việc bốn cửa thẳng đạt trước đó vẫn không chứng minh tuyến liên phòng an toàn.

Đây là blocker của **routing/steering hiện tại**, không phải kết luận rằng mọi tuyến khả thi đều bị chặn. Cần xử lý sweep của bao đầu/thân trong chọn lane, vào approach và quay/destination-change, rồi chạy lại cả vòng liên tục; không sửa geometry, scale hoặc nới ngưỡng test. Theo điều kiện STOP, lượt này không tiếp tục gắn chase, detection hay attack để che lỗi nền.

## Bằng chứng và hiệu năng

- `ContinuousRouteBaseline_TestResults.json`: kết quả/stack trace trực tiếp từ Unity Test Framework.
- `ContinuousRoute.json` và `.csv`: collider/bone/vertex/depth, frame, root/yaw/gait/path stage thực.
- `Subject017_ContinuousRoute_BLOCKED_ContactSheet.png`: **một contact sheet** từ bốn ảnh Unity1920×1080 thật. Đây là QA route với đèn phụ chẩn đoán tạm thời; không phải gameplay hunting/chase. Hình ảnh không thay thế kiểm tra chuyển động/collision đã đo.
- Không có chase video vì chưa có chase hợp lệ; không dùng clip QA để giả video truy đuổi.
- Chi phí riêng bước BakeMesh/kiểm tra collider trung bình **1,618ms** trong Editor trên2.358 mẫu. Không phải frame time toàn game hoặc chứng nhận FPS; chưa đo chi phí AI hai enemy vì Subject017 AI chưa được triển khai.
- Compile nạp kiểm thử thành công; log có cảnh báo API obsolete CS0618. Test Framework cũng cảnh báo `Files generated by test without cleanup` vì các file CSV/JSON/PNG bằng chứng được cố ý giữ lại trong Documentation/Validation. Failure native ở trên được giữ nguyên, không bỏ qua hoặc đổi assertion để lấy PASS.

## AI/detection dự kiến — CHƯA TRIỂN KHAI

Luồng yêu cầu còn pending: `Dormant → Reveal (một lần) → Patrol → Investigate → Chase → Search → Return → Patrol`, nhánh `Attack → GameOver` phải dùng ownership cũ. Chưa có state machine hoặc thông số nghe/nhìn mới được gắn vào prefab/scene. Chưa kiểm tra sprint/walk, thoát truy đuổi, catch, Retry/Menu hoặc các thay đổi mục tiêu trong cửa.

Cấu hình nền vẫn giữ: agent type−334000983, radius0,65m, height1,55m, voxel0,03m; Crawl0,184615m/s / FastCrawl0,533333m/s; approach2,8m / exit1,5m; blend0,32s; giới hạn lệch tâm2cm và hướng±5° trong cửa. Không tăng radius mù quáng hay thay đổi nguồn animation để bỏ qua blocker.

Attribution nguồn giữ tại `Art/Subject017/ATTRIBUTION.md`: **Lesser Cyclops Variant Rig — DM-913 — CC BY4.0**, [nguồn](https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0), [license](https://creativecommons.org/licenses/by/4.0/). Chưa thay EndingCredits vì chưa đưa Subject017 thành enemy playable; credit ingame này vẫn phải bổ sung, giữ các credit hiện tại, khi navigation gate đạt và activation được tích hợp.

**Điều kiện mở lại phần hunting:** sửa và xác nhận toàn tuyến303→302→301→304→303, gồm quay/đổi đích thật và skin clearance; sau đó mới triển khai activation/detection/AI/GameOver cùng12 nhóm kiểm thử yêu cầu. Giữ nguyên nền10C.2B đã lưu.
