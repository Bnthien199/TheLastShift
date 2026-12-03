# THE LAST SHIFT — PROMPT 02.1 REPORT
Ngày: 16/10/2026 (Asia/Bangkok).

## 1. Trạng thái
PASS — kiến trúc được tinh chỉnh tại chỗ, giữ layout và các đối tượng cũ, lưu scene và chạy kiểm chứng thực. Không triển khai hệ thống Prompt 03.

## 2. Xác minh môi trường
- Project: F:/Study/CongNgheMoi/CuoiKy/TheLastShift.
- Unity 6000.5.6f1; URP / PC_RPAsset; StandaloneWindows64.
- HospitalLevel đúng path Assets/_TheLastShift/Scenes/HospitalLevel.unity, GUID 6d8d8cf3dd928c740b33245feecf4073.
- MCP instance TheLastShift@87ce168955b6da67; get_active, execute_code, tests, scene validation và Play Mode đều được thực thi.
- Đã đọc generator toàn bộ, PROJECT_STATUS, PROMPT_02_REPORT, HOSPITAL_MAP_SPEC, HOSPITAL_ROOM_INVENTORY, test assembly, prefab/module/material và backup cũ.
- Không phát hiện AGENTS.md trong Assets/các cấp cha đã kiểm tra.
- Git thường bị sandbox chặn; truy vấn chỉ đọc có quyền xác nhận project không phải Git repository. Không init/commit/push hoặc thay lịch sử.
- Console audit đầu: 0 error/warning entries; không compile, scene không dirty.
- Không có concept image được cung cấp trong lượt này; dùng HOSPITAL_MAP_SPEC làm chuẩn, không khẳng định khớp ảnh chưa xem.

## 3. Baseline và chẩn đoán kiến trúc
Chạy lại bộ cũ trước sửa: job 45c6ae9ad37048ceb92725321f493761, 22 passed / 0 failed / 0 skipped, khoảng 1.962 s.
Đo thực: 513 GameObjects, 315 collider tổng / 308 collider hoạt động, 401 Renderer, 15 material dùng trong scene, 1 Directional Light.
Đúng hai tầng Y=0/Y=4, 10 phòng và cầu thang trung tâm phía nam; 7 root nền tảng.
Xác nhận bằng Transform/collider bounds, không suy luận lỗi từ phối cảnh:
- Các setbacks giữa reception, tầng hai và service wings là chủ ý, giữ nguyên.
- Thiếu toàn bộ trần/mái và fascia là khuyết thiếu thật của greybox mở mái.
- Cột/footing lộ rời rạc, cửa chính thiếu canopy và nhận diện kiến trúc.
- Countertop cũ cao 1.32 m, nhãn phòng/floor/debug lớn, hình marker render trong gameplay.
- Giường/bàn mổ có tỷ lệ cần chuẩn hóa; restraint 205 lơ lửng cạnh giường.
Quét serialized scene references tới Hospital từ bên ngoài: chỉ thấy quan hệ Transform.m_Children của EnvironmentRoot; không thấy dependency gameplay ngoài nhánh. Dù vậy đã giữ toàn bộ object identity thay vì dựa vào tên.

## 4. Checkpoint và generator
Checkpoint: Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/
- HospitalLevel_Pre02_1.unity là bản sao Unity có GUID mới, không active, không nằm build scene list.
- HospitalGreyboxBuilder.cs.txt, PROJECT_STATUS.md.txt, HOSPITAL_MAP_SPEC.md.txt.
- SceneBaseline.json: GlobalObjectId, path, position/rotation/scale và activation của 513 đối tượng.
- FileHashes.json: SHA-256 cho 581 tệp ở thời điểm checkpoint, loại nội dung bên trong Backup khỏi baseline.
Build() hiện chỉ chạy trên đúng scene/project, dừng Play Mode và scene đã save/review.
Không còn xóa Hospital hoặc tạo lại marker. Không còn nhánh tạo bệnh viện từ đầu; nếu thiếu Hospital đã được review, generator dừng.
HospitalGreyboxBuilder.Architecture.cs cập nhật/add module có tên ổn định bằng upsert; giữ tất cả đối tượng cũ.
Không auto-run sau compilation/domain reload; không dùng singleton/runtime framework mới.
Kiểm tra cuối: 513/513 GlobalObjectId cũ vẫn còn; hai lượt refinement cho metadata/ID/count giống nhau. Kết quả 778 đối tượng trước/sau, không duplicate player hoặc marker.
Nguồn ngoài generator-owned Hospital được bảo vệ; chỉ tắt Renderer của graphics debug đã xác định trong GameplayRoot. Không đổi marker Transform/script/activation.

## 5. Kiến trúc bên ngoài
- Envelope mặt bắc/đông và đoạn chuyển tiếp phía tây gắn các offsets thành một khối bệnh viện có setbacks rõ.
- Grid façade 10 m tại X=−20,−10,0,10,20,30; pilasters và dải fascia/plinth có quy luật.
- Giữ nguyên collider cột/footing cũ ngoài tuyến gameplay, ẩn Renderer rời rạc; không xóa đối tượng hoặc tham chiếu.
- Cửa sổ là frame/frosted-panel proxies, chưa phải cửa sổ xuyên tường hoặc shader kính cuối.
- Foundation X=−28.4…30.5, Z=−15.4…16.5; mặt trên Y=−.25 khớp đáy slab tầng một.
- Fascia tầng/mái và cap stairwell; sửa vùng roof panels tiếp giáp để tránh chồng mặt đồng phẳng ở các nhánh service.
- Entrance phía tây có canopy, posts, bảng AN BINH HOSPITAL, threshold/landing có sẵn và hai leaf kính giả đang mở.
- Giữ FinalExit_101 và khoảng đi qua cửa; không thêm logic khóa.

## 6. Trần, mái, cutaway
- Floor01_Ceilings / Floor02_Ceilings: 10 trần phòng, 2 trần hành lang, 4 trần service alcove và 1 trần cao stairwell.
- Mặt dưới trần phòng/hành lang ở Y=3.5 và 7.5; thickness .1 m.
- Chỉ trần cao Y=7.5 nằm trên cầu thang; không có trần/floor mới tại Y=3.5/4 phủ ô thang.
- Roof có 7 panel nhẹ; khối chính/stairwell/service bottom Y=7.65, reception/105 bottom Y=3.62.
- Menu: The Last Shift/Architecture/Cutaway Floor 01; Cutaway Floor 02; Restore Cutaway.
- Công cụ dùng SceneVisibilityManager và SessionState/GlobalObjectId, không SetActive và không đổi collider.
- Thử thực: hide 255 / 302 đối tượng cho hai chế độ, restore về 0 hidden; active flags và collider enabled giữ nguyên, scene không dirty.
- PNG overview có caption CUTAWAY; capture tạm dùng Renderer.forceRenderingOff trong try/finally, không ghi activation/collision vào scene.
- Kết thúc: forcedOff=0, hidden=0, mọi ceiling/roof gameplay hoạt động.
- Trong Play Mode, raycast từ camera lên chạm Ceiling_Room101 ở khoảng 1.82 m; ảnh 04 lấy từ PlayerCamera thật khi Play Mode, không ẩn trần.

## 7. Reception 101
Giữ footprint 308 m², vị trí tây, player spawn/yaw và mọi marker.
- Counter body cao 1.05 m, top 1.13 m với overhang .08 m mỗi cạnh chính.
- Staff work surface cao .81 m, storage, monitor/foot và ghế proxy.
- Giữ rõ chữ L; bố trí lại hai bench có sẵn vào vùng nhìn của spawn, thêm bàn nhỏ/notice board và wayfinding.
- Biển phòng/hospital được đặt trên nền bảng và giới hạn kích thước, không còn chữ lớn trên sàn.
- Ảnh PlayerCamera xác nhận nhìn thấy counter, khu chờ và đường dẫn tới corridor.
Tọa độ item/note/exit không đổi.

## 8. Hành lang và phòng
Hai hành lang giữ kích thước/collider thông thủy cũ; trim có khoảng ngắt theo cửa.
Thêm baseboard, protection rail, housing/diffuser đèn, wayfinding và room signs dùng shared materials.
Tầng 1 ấm/blue-gray; tầng 2 green-gray, ánh sáng mát và biển restricted; 205 accent đỏ có kiểm soát.
9 Point Lights kiểm tra không shadow cộng Directional Light gốc, tổng 10; không bake/post-processing/flicker mới.
Room details: security notice board, archive aisle giữ nguyên, engineering sign, curtain proxy 105, computer lab, monitor wall 204.
Chuẩn hóa 5 giường: frame 1.12 × 2.25 m, mattress 1.05 × 2.12 m, headboard/legs phù hợp.
Operating table .8 × 2.1 m, cao .9 m; đèn mổ có stem. Restraint 205 nằm trên mattress, monitor có bracket.
Mọi thay đổi furniture tránh marker và tuyến chase/escape; không tạo phòng mới.

## 9. Biển phòng
Giữ hệ TextMesh + material chiều sâu đã được kiểm chứng trong dự án; không chuyển typography hoặc phụ thuộc TMP trong pass này.
Biển 102–104/201–205 có plate 1.15 × .36 m, chữ fit kích thước; 105 có cùng quy cách; 101 có biển reception/entrance riêng.
Đủ tên 101 RECEPTION, 102 SECURITY, 103 ARCHIVE, 104 ENGINEERING, 105 OLD WARD, 201 PATIENT WARD, 202 OPERATING, 203 LABORATORY, 204 CONTROL, 205 ISOLATION.
Label kỹ thuật cũ vẫn tồn tại nhưng Renderer tắt. Không có floating room text lớn trong Game view.

## 10. Cầu thang
Giữ nguyên các bậc, landing, footprint và collider tuyến lưu thông.
Ẩn mặt rail block cũ, giữ collider bảo vệ; thêm handrail thanh, posts, nosing và lighting housing không collider.
Không teleport/ramp mới; không dịch cầu thang, cửa nối hoặc riser.
Đã đo head/body clearance trong tests và đi thực bằng CharacterController ở cả hai tốc độ.

## 11. Debug marker visibility
32 marker trực quan + PlayerSpawn_101 alias giữ nguyên position, parent group, ID và activation.
64 Renderer của MarkerVisual/MarkerLabel tắt; trong Play Mode GameplayRoot có 0 Renderer enabled.
Editor-only Gizmos/Handles.Label vẽ vị trí, menu Toggle Developer Markers; có thể tắt Scene View Gizmos.
Không deactivate marker, không đổi layer/culling mask trên Player.prefab, không chặn tương lai pickup/trigger.
Gizmos là công cụ Editor; không được đóng gói vào player build.

## 12. EditMode regression
Final job e9827f394227490795083cbf2fa9453a: total=38, passed=38, failed=0, skipped=0, duration≈3.423 s.
22 test cũ giữ nguyên nội dung; 16 ca mới kiểm tra:
- Mọi GlobalObjectId cũ còn; structural transforms/floor/step không đổi.
- 10 ceiling phòng đúng cao độ/activation.
- Corridor/stairwell ceiling và 7 roof panels hoạt động.
- Body clearance ở đủ 20 bậc.
- Marker position/parent/activation; debug Renderer không render.
- Compact signs, không Rigidbody, dưới budget 1000 GameObjects.
Lượt đầu test mới lỗi vì legacy sibling Floor_PierFooting trùng tên; đã sửa test để resolve bằng GlobalObjectId thay vì tên. Không làm yếu hoặc sửa bộ 22 test cũ.
Scene validation cuối: 0 issues, 0 missing scripts, 0 broken prefabs, auto_repair=false.
Compilation failed=false; mọi shader dùng trong scene kiểm tra không có shader error.

## 13. CharacterController / Play Mode
Tuyến: 101 → 102 → 103 → 104 → 105 tùy chọn → thang → 201–205 → vị trí tiếp cận EscapeKey → thang → 101.
Lượt cuối: 48 waypoints đạt tại 3 m/s và 48 tại 5 m/s; feet range .03…4.03.
Dùng CharacterController.Move thật và gravity, tạm tắt FPS component rồi restore trong finally; không thay controller source hoặc prefab.
Player enabled, grounded, 1 AudioListener; runtime camera/trần/signage được xem, không exception quan sát được.
Không mô phỏng keyboard/mouse; manual feel vẫn được liệt kê riêng.
Đã Stop Play Mode an toàn, HospitalLevel đã lưu và không dirty.

## 14. Navigation audit
16/16 tuyến PathComplete:
- 11 đích cũ từ reception tới phòng và điểm tiếp cận EscapeKey.
- 4 đoạn khép kín Patrol_1→2→3→4→1.
- Tuyến ngược Room205_to_Reception qua thang.
Bake tạm agent radius=.3, height=1.8, climb=.25, slope=45, voxel=.08; data được remove/destroy trong finally.
Không tạo NavMesh production asset, không The Watcher/AI; phải bake lại với cấu hình enemy và trạng thái cửa thực khi tích hợp.

## 15. Console
Audit đầu 0 error/warning; các lượt Play Mode cuối read_console trả 0 error/warning entries.
Một warning WebSocket “not initialised” của MCP xuất hiện sau lượt test đầu, kết nối tiếp tục hoạt động.
Không xóa Console. Không có lỗi compile/shader/runtime còn lại được quan sát.
Không nhận failed test đầu là pass; bằng chứng job cuối và Console được lưu JSON.

## 16. Screenshot evidence
Gốc: Assets/_TheLastShift/Documentation/Validation/Prompt02_1/
- 01_Exterior.png
- 02_Floor01_Overview.png
- 03_Floor02_Overview.png
- 04_Reception_PlayerView.png
- 05_Floor01_Corridor.png
- 06_Floor02_Corridor.png
- 07_CentralStaircase.png
- 08_Isolation205.png
Đã xem đủ 8 góc. 02/03 ghi rõ CUTAWAY, không dùng chúng làm bằng chứng trần runtime. 04 là camera thật trong Play Mode với visibility gameplay đầy đủ.
Không đổi camera prefab hoặc lưu temporary capture camera.

## 17. Performance và tệp thay đổi
| Chỉ số | Trước | Sau |
|---|---:|---:|
| GameObjects, gồm archive | 513 | 778 |
| Collider tổng | 315 | 344 |
| Collider hoạt động | 308 | 337 |
| Material dùng trong scene | 15 | 22 |
| Lights | 1 | 10 |
Thêm 29 collider cần thiết: ceilings/roof/envelope/canopy/foundation. Trang trí không giữ collider thừa, không Rigidbody hoặc MeshCollider phức tạp.
Dùng unit prefabs và shared materials; không khẳng định FPS/draw calls vì chưa đo.
Tệp sửa có chủ đích: HospitalGreyboxBuilder.cs, HospitalLevel.unity, PROJECT_STATUS.md, HOSPITAL_MAP_SPEC.md.
Tệp mới chính: HospitalGreyboxBuilder.Architecture.cs, HospitalArchitectureViews.cs, ArchitectureRefinementTests.cs, 7 material, report, backup và evidence.
Player.prefab, FirstPersonController.cs, Input Actions, MainMenu, SampleScene, Packages, ProjectSettings và 22 test cũ phải giữ SHA-256; manifest cuối ghi kết quả so sánh.

## 18. Giới hạn còn lại
Đây là structural blockout; façade windows/door glass là proxy, chưa có chi tiết art, kính trong, weathering hoặc thế giới bên ngoài.
Setbacks/layout được giữ nên silhouette vẫn có nhiều nhánh; chúng đã có roof/fascia/transition, không ép thành hộp chữ nhật làm đổi gameplay.
Cột/footing cũ còn collider ngoài tuyến gameplay, graphics ẩn để giữ identity; chưa phải mô hình kết cấu kỹ thuật dân dụng.
Một số vùng phụ chỉ dùng ambient/ánh sáng kiểm tra. Chưa bake lighting, chưa đo performance, chưa build Windows exe.
Không thực hiện inventory/inspect/pickup/puzzles/AI/checkpoint/UI/cutscene/final horror lighting.
Không còn blocker quan trọng trong phạm vi refinement đã kiểm chứng.

## 19. Nghiệm thu thủ công và rollback
Manual smoke:
1. Mở HospitalLevel, Play, click Game view; thử nhìn quầy chữ L, khu chờ và wayfinding.
2. WASD/Shift qua 102/103/104, thang trung tâm phía nam, 201–205 rồi quay về 101.
3. Đi sát rail/nosing, quay đầu ở landing, nhìn lên trần; không có head clip hoặc vướng đồ.
4. Kiểm tra room signs, vùng tiếp cận fuse/keypad/control/key; debug sphere/technical text không hiện.
5. Qua cửa tây đang mở vào hiên; thử Escape/click/Alt+Tab. Stop.
6. Trong Scene View, dùng Cutaway Floor 01/02 rồi Restore Cutaway; kiểm tra GameObjects/collider vẫn active.
7. Toggle Developer Markers bật/tắt Gizmos; tránh save runtime changes.

Rollback khi cần:
- Dừng Play, giữ bản sao thay đổi mới cần bảo toàn; mở scene khác.
- Khôi phục bytes từ Backup/HospitalLevel_Pre02_1.unity vào đường dẫn HospitalLevel.unity, giữ .meta gốc.
- Khôi phục HospitalGreyboxBuilder.cs từ bản .cs.txt; chuyển hai file Editor mới và test mới ra ngoài Assets nếu quay hoàn toàn về source Prompt 02 (tránh partial class/test contract không khớp).
- Khôi phục status/map từ backup khi cần; giữ tài nguyên mới không dùng cũng an toàn, không xóa GUID tùy tiện.
- Refresh, đợi compile, mở lại scene và chạy bộ test tương ứng. Không tự động rollback trong tác vụ này.

## 20. Sẵn sàng Prompt 03?
YES — layout và route giữ nguyên; trần/mái/biển/marker presentation đã hoàn thiện cho prototype, hồi quy và navigation đều đạt.
Manual walkthrough vẫn khuyến nghị cho cảm giác điều khiển; không được tính là agent đã physical input test.

## Manifest hash và danh sách đường dẫn tương đối cuối
Tệp có sẵn sửa: 4; tệp bị xóa: 0; thay đổi thuộc nhóm bảo vệ: 0.

Tệp sửa:
- Assets/_TheLastShift/Documentation/HOSPITAL_MAP_SPEC.md
- Assets/_TheLastShift/Documentation/PROJECT_STATUS.md
- Assets/_TheLastShift/Editor/HospitalGreyboxBuilder.cs
- Assets/_TheLastShift/Scenes/HospitalLevel.unity

Tệp tạo trong pass, bao gồm .meta/backup/evidence (62):

```text
Assets/_TheLastShift/Documentation/PROMPT_02_1_REPORT.md
Assets/_TheLastShift/Documentation/PROMPT_02_1_REPORT.md.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/01_Exterior.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/01_Exterior.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/02_Floor01_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/02_Floor01_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/03_Floor02_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/03_Floor02_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/04_Reception_PlayerView.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/04_Reception_PlayerView.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/05_Floor01_Corridor.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/05_Floor01_Corridor.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/06_Floor02_Corridor.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/06_Floor02_Corridor.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/07_CentralStaircase.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/07_CentralStaircase.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/08_Isolation205.png
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/08_Isolation205.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/FileHashes.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/FileHashes.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/HOSPITAL_MAP_SPEC.md.txt
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/HOSPITAL_MAP_SPEC.md.txt.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/HospitalGreyboxBuilder.cs.txt
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/HospitalGreyboxBuilder.cs.txt.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/HospitalLevel_Pre02_1.unity
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/HospitalLevel_Pre02_1.unity.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/PROJECT_STATUS.md.txt
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/PROJECT_STATUS.md.txt.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/SceneBaseline.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/Backup/SceneBaseline.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/BaselineEditModeResults.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/BaselineEditModeResults.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/EditModeResults.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/EditModeResults.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/FileChanges.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/FileChanges.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/PlayModeConsole.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/PlayModeConsole.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/ValidationSummary.json
Assets/_TheLastShift/Documentation/Validation/Prompt02_1/ValidationSummary.json.meta
Assets/_TheLastShift/Editor/HospitalArchitectureViews.cs
Assets/_TheLastShift/Editor/HospitalArchitectureViews.cs.meta
Assets/_TheLastShift/Editor/HospitalGreyboxBuilder.Architecture.cs
Assets/_TheLastShift/Editor/HospitalGreyboxBuilder.Architecture.cs.meta
Assets/_TheLastShift/Materials/Greybox/Ceiling.mat
Assets/_TheLastShift/Materials/Greybox/Ceiling.mat.meta
Assets/_TheLastShift/Materials/Greybox/CounterOak.mat
Assets/_TheLastShift/Materials/Greybox/CounterOak.mat.meta
Assets/_TheLastShift/Materials/Greybox/Facade.mat
Assets/_TheLastShift/Materials/Greybox/Facade.mat.meta
Assets/_TheLastShift/Materials/Greybox/GlassTint.mat
Assets/_TheLastShift/Materials/Greybox/GlassTint.mat.meta
Assets/_TheLastShift/Materials/Greybox/LightDiffuser.mat
Assets/_TheLastShift/Materials/Greybox/LightDiffuser.mat.meta
Assets/_TheLastShift/Materials/Greybox/SignBacking.mat
Assets/_TheLastShift/Materials/Greybox/SignBacking.mat.meta
Assets/_TheLastShift/Materials/Greybox/Trim.mat
Assets/_TheLastShift/Materials/Greybox/Trim.mat.meta
Assets/_TheLastShift/Tests/EditMode/ArchitectureRefinementTests.cs
Assets/_TheLastShift/Tests/EditMode/ArchitectureRefinementTests.cs.meta
```

Tất cả Assets/Packages/ProjectSettings còn lại trong baseline giữ SHA-256. Baseline bắt đầu sau khi tạo khung thư mục backup; Prompt02_1.meta được tính thêm vào createdDuringPass.
