# PROMPT 02 — EXECUTION REPORT
Ngày: 16/10/2026 (Asia/Bangkok).

## 1. Trạng thái tổng thể
PASS — đã dựng, lưu và kiểm chứng hai tầng/10 phòng/cầu thang đi qua được. Không triển khai gameplay Prompt 03.

## 2. Xác minh môi trường
Project F:/Study/CongNgheMoi/CuoiKy/TheLastShift, Unity 6000.5.6f1, URP PC_RPAsset, StandaloneWindows64.
MCP instance TheLastShift@87ce168955b6da67 trả lời query scene, execute_code, screenshot, tests và Play Mode.
HospitalLevel đã lưu, không dirty trước sửa; 7 roots nền tảng được giữ.
Audit Console ban đầu 0 error/warning entries.
Người dùng xác nhận manual FPS Prompt 01 đã đạt; không yêu cầu xác nhận lại.
Không tìm thấy concept image trong attachments được kiểm tra; dùng đặc tả tọa độ chi tiết của Prompt 02 Final. Không claim visual matching từ ảnh chưa xem.

## 3. Tầng 1
Reception 101 phía tây X=−26…−12, Z=−15…7, diện tích quy hoạch 308 m²; quầy chữ L/countertop, chỗ chờ và biển bệnh viện.
102/103/104 nằm bắc hành lang; 105 ở đông và là nhánh tùy chọn.
Slab sảnh/hành lang/105 được chia không chồng collider. Phần giao bounds với 101 và 105 là lưu thông dùng chung, được mô tả rõ trong HOSPITAL_MAP_SPEC.
Các props và marker theo từng phòng đã dựng; service alcoves không được tính thêm phòng.

## 4. Tầng 2
201–205 dọc phía bắc; 205 đông nhất, có giường kim loại, monitor, restraint placeholder và dải đỏ.
Mặt sàn Y=4, màu clinical green. Hành lang rộng 5 m, các cửa hiện mở.

## 5. Cầu thang
CentralStaircase duy nhất tại X=−1…7, Z=−15…−2.5. Hai vế rộng 3 m, run 8 m/vế, 10 risers × .2 m/vế.
Đi về nam trên vế tây lên Y=2, quay đầu trên landing rồi về bắc trên vế đông lên Y=4.
Không có slab tầng hai phủ ô thang; BoxCollider của bậc thật, không teleport/ramp ẩn.
Collision traversal thực đạt ở 3 và 5 m/s.

## 6. Cửa
9 cửa room thường rộng 1.8 m, cao 2.5 m; main entrance 2.4 m; nối reception–corridor 5 m.
Tường split quanh cửa; không có leaf che lối. Lock markers chỉ trực quan.
Đã test minimum clearance 1.3 × 2.3 m cho 9 cửa và kiểm tra thêm cửa tây/nối sảnh.
Vị trí từng cửa có bảng trong HOSPITAL_MAP_SPEC.

## 7. Player
Giữ nguyên Player.prefab, FirstPersonController.cs và TheLastShiftControls.inputactions cùng GUID.
Spawn (−23,.05,−4), yaw=120°; sau gravity feet xấp xỉ Y=.03.
Một active player/camera/AudioListener.
Đã kiểm tra Play Mode, input asset nền tảng và tham chiếu prefab.
QA tạm tắt component FPS để dẫn CharacterController.Move theo tuyến rồi restore position/rotation/enabled; không sửa source/controller prefab hoặc lưu trạng thái runtime.
Không mô phỏng keyboard/mouse; manual feel mới khuyến nghị kiểm tra thêm, không được mô tả là đã physical input test.

## 8. Markers
Đủ 22 tên bắt buộc (18 vị trí gameplay và 4 patrol) và các marker bổ sung cho note, lock, clue, checkpoint.
32 sphere visuals không collider + PlayerSpawn_101 alias, phân nhóm trong GameplayRoot.
Không pickup/trigger/puzzle/AI logic; The Watcher chưa spawn.
Danh sách tọa độ thực tế có trong HOSPITAL_MAP_SPEC.

## 9. Kiểm thử
- Final EditMode job ef7cf09f45cf4eb9802773b9658d9e8c: total=22, passed=22, failed=0, skipped=0, duration≈1.273 s.
- Structural checks: floor/room count, unique IDs, Y=0/4, no overlap room slabs, required marker uniqueness, stair footprint/20 risers/open void, door clearances, corridor centerline, single player/listener, archived prototype.
- Giữ 6 foundation checks, cập nhật duy nhất expectation spawn/sàn cũ sang reception mới.
- Scene validation: totalIssues=0, missingScripts=0, brokenPrefabs=0, auto_repair=false.
- Play Mode real CharacterController traversal: 48 waypoints ở 3 m/s và 48 ở 5 m/s; feet .03…4.03. Gồm mọi cửa phòng, lên thang, tới vị trí tiếp cận EscapeKey_205, xuống thang và về 101.
- NavMesh audit tạm: 11/11 đích PathComplete, có cross-floor route thực từ reception tới 205. Agent radius=.3, height=1.8, climb=.25, slope=45, voxel=.08. NavMesh data được remove/destroy trong finally; chưa phải production bake.
- Rebuild cuối: 513 objects trước/sau, không duplicate player; explicit scene save.
- Compilation và label shader đã kiểm tra, không còn lỗi.
- Không tạo Windows build.
Evidence JSON và route log nằm trong Documentation/Validation/Prompt02.

## 10. Console / chẩn đoán
Ban đầu 0 entries error/warning.
Phát hiện compiler warning FindFirstObjectByType đã obsolete trong editor QA; đã thay bằng reference từ PlayerRoot, không còn trong source cuối.
TextMesh mặc định render xuyên tường trong ảnh đầu; đã dùng URP shader rất nhỏ có ZTest LEqual để sửa, shaderError=false.
Một truy vấn TMP_Settings.defaultFontAsset gặp NullReference do project chưa import TMP settings; không dùng TMP trong label và không cài thêm package.
Job đầu 791378d25b5a432e81207c74a1cb4d81 timeout khởi tạo; job 1f5eb157ac2f4fa297a017a5501727e9 sau đó đạt 22/22.
Một lượt chạy lại 3674cc915e5f4f5b86798b6d4c5f28fb treo trước khi bắt đầu, được clear_stuck bằng MCP; không tính là test đạt. Job cuối ef7cf09f45cf4eb9802773b9658d9e8c chạy xong 22/22.
Lần Console gần cuối có warning MCP “[TestJobManager] Manually cleared stuck job …”; không xóa Console để che warning.
Trong lượt Play Mode đi/chạy cuối: read_console trả 0 error/warning entries; không runtime exception của level được quan sát.
Bằng chứng Console cuối sẽ được lưu riêng; không khẳng định toàn lịch sử không có warning.

## 11. Ảnh kiểm chứng
Thư mục: Assets/_TheLastShift/Documentation/Validation/Prompt02/
- Floor01_Overview.png
- Floor02_Overview.png
- Reception.png
- CentralStaircase.png
- Floor02_Corridor.png
Đã xem cả năm góc. Overview là cutaway: tạm ẩn tầng còn lại và marker để nhìn floorplan; hai tầng và GameplayRoot đã khôi phục active trước save.
Các capture đầu được giữ trong Before, không dùng làm ảnh nghiệm thu.
MainMenu/SampleScene và các assets sẵn có khác không dùng làm scene chụp.

## 12. Tệp sửa/tạo và bảo toàn
Sửa HospitalLevel.unity; sửa expectation spawn trong FoundationTests.cs; cập nhật PROJECT_STATUS.md.
Tạo editor generator/asmdef, HospitalGreyboxTests.cs, 3 unit prefabs, thư viện materials, label shader/material, 3 tài liệu mới, screenshots và evidence/backup.
Không thay package, project settings/build list, controller, Player prefab, Input Actions, MainMenu hoặc SampleScene.
Hash so sánh với baseline 124 tệp trước sửa; manifest chi tiết được bổ sung ở cuối báo cáo.
Hình học Prompt 01 vẫn nằm inactive tại DebugRoot/Prompt01Prototype_Archived.
Không init/commit/push Git hoặc thay remote.

## 13. Rủi ro còn lại
Greybox mở mái, chưa có final art/trần/âm thanh/lighting horror. Cửa chỉ có khung và marker.
Không coi NavMesh agent audit là bảo đảm mọi cấu hình enemy tương lai; phải bake/test lại khi thay agent/door/props.
Chưa đo draw calls/performance hoặc chạy exe Windows; không có yêu cầu build trong prompt.
Manual feel/ergonomics ở scene mới chưa được agent thao tác bằng bàn phím/chuột; collision và tuyến lên/xuống đã được đo bằng real CharacterController.
Không có blocker quan trọng của level construction còn lại.

## 14. Manual QA khuyến nghị
1. Mở HospitalLevel, Play và click Game view; xác nhận spawn nhìn về quầy lễ tân.
2. WASD/Shift qua 102,103,104; thử tùy chọn 105 rồi quay về trung tâm.
3. Vào cầu thang ở X≈1, đi nam tới landing Y=2, sang X≈5 rồi đi bắc lên Y=4. Làm lại khi giữ Shift, quay đầu giữa vế, xuống và lên nhiều lần.
4. Lần lượt vào 201–205, tới cabinet/marker EscapeKey, rồi quay xuống 101.
5. Đi qua cửa chính phía tây lên hiên; xác nhận lan can chặn mép và không rơi.
6. Kiểm tra chuột/Escape/click/Alt+Tab, collider đồ đạc, tỷ lệ và camera headroom; ghi nhận vấn đề nếu có.
7. Stop Play Mode; tránh save runtime changes hoặc chỉnh tay nhánh generator trước rebuild.

## 15. Sẵn sàng Prompt 03?
YES cho tích hợp hệ thống gameplay kế tiếp: geometry, cửa, marker, tuyến player và navigation cơ sở đã xác minh.
Manual walkthrough vẫn hữu ích cho đánh giá cảm giác; không phải bằng chứng mà agent tự nhận đã thực hiện.

## Manifest và xác minh cuối
So với 124 tệp baseline: 3 tệp có sẵn sửa có chủ đích, 121 tệp còn lại giữ nguyên SHA-256, không xóa tệp nào.
Tệp sửa:
- Assets/_TheLastShift/Documentation/PROJECT_STATUS.md
- Assets/_TheLastShift/Scenes/HospitalLevel.unity
- Assets/_TheLastShift/Tests/EditMode/FoundationTests.cs

87 tệp mới thuộc workflow này (bao gồm .meta, backup, capture trung gian và evidence):
```text
Assets/_TheLastShift/Documentation/HOSPITAL_MAP_SPEC.md
Assets/_TheLastShift/Documentation/HOSPITAL_MAP_SPEC.md.meta
Assets/_TheLastShift/Documentation/HOSPITAL_ROOM_INVENTORY.md
Assets/_TheLastShift/Documentation/HOSPITAL_ROOM_INVENTORY.md.meta
Assets/_TheLastShift/Documentation/PROMPT_02_REPORT.md
Assets/_TheLastShift/Documentation/PROMPT_02_REPORT.md.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/01_Floor01_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/01_Floor01_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/02_Floor02_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/02_Floor02_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/03_Reception.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/03_Reception.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/04_CentralStaircase.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/04_CentralStaircase.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/05_Floor02_Corridor.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/05_Floor02_Corridor.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/FoundationTests.before.cs.txt
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/FoundationTests.before.cs.txt.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/HospitalLevel.before.unity.txt
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/HospitalLevel.before.unity.txt.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/InitialHashes.json
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/InitialHashes.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/PROJECT_STATUS.before.md.txt
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/PROJECT_STATUS.before.md.txt.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/WithMarkers_Floor01_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/WithMarkers_Floor01_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/WithMarkers_Floor02_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Before/WithMarkers_Floor02_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/CentralStaircase.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/CentralStaircase.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/EditModeResults.json
Assets/_TheLastShift/Documentation/Validation/Prompt02/EditModeResults.json.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Floor01_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Floor01_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Floor02_Corridor.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Floor02_Corridor.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Floor02_Overview.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Floor02_Overview.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/Reception.png
Assets/_TheLastShift/Documentation/Validation/Prompt02/Reception.png.meta
Assets/_TheLastShift/Documentation/Validation/Prompt02/RouteValidation.json
Assets/_TheLastShift/Documentation/Validation/Prompt02/RouteValidation.json.meta
Assets/_TheLastShift/Editor.meta
Assets/_TheLastShift/Editor/HospitalGreyboxBuilder.cs
Assets/_TheLastShift/Editor/HospitalGreyboxBuilder.cs.meta
Assets/_TheLastShift/Editor/TheLastShift.Editor.asmdef
Assets/_TheLastShift/Editor/TheLastShift.Editor.asmdef.meta
Assets/_TheLastShift/Materials/Greybox.meta
Assets/_TheLastShift/Materials/Greybox/DangerRed.mat
Assets/_TheLastShift/Materials/Greybox/DangerRed.mat.meta
Assets/_TheLastShift/Materials/Greybox/Floor01BlueGrey.mat
Assets/_TheLastShift/Materials/Greybox/Floor01BlueGrey.mat.meta
Assets/_TheLastShift/Materials/Greybox/Floor02ClinicalGreen.mat
Assets/_TheLastShift/Materials/Greybox/Floor02ClinicalGreen.mat.meta
Assets/_TheLastShift/Materials/Greybox/FrameDark.mat
Assets/_TheLastShift/Materials/Greybox/FrameDark.mat.meta
Assets/_TheLastShift/Materials/Greybox/GreyboxDepthText.shader
Assets/_TheLastShift/Materials/Greybox/GreyboxDepthText.shader.meta
Assets/_TheLastShift/Materials/Greybox/GreyboxLabels.mat
Assets/_TheLastShift/Materials/Greybox/GreyboxLabels.mat.meta
Assets/_TheLastShift/Materials/Greybox/Mattress.mat
Assets/_TheLastShift/Materials/Greybox/Mattress.mat.meta
Assets/_TheLastShift/Materials/Greybox/ObjectiveYellow.mat
Assets/_TheLastShift/Materials/Greybox/ObjectiveYellow.mat.meta
Assets/_TheLastShift/Materials/Greybox/PropGrey.mat
Assets/_TheLastShift/Materials/Greybox/PropGrey.mat.meta
Assets/_TheLastShift/Materials/Greybox/PuzzleCyan.mat
Assets/_TheLastShift/Materials/Greybox/PuzzleCyan.mat.meta
Assets/_TheLastShift/Materials/Greybox/ReceptionWarm.mat
Assets/_TheLastShift/Materials/Greybox/ReceptionWarm.mat.meta
Assets/_TheLastShift/Materials/Greybox/SafeGreen.mat
Assets/_TheLastShift/Materials/Greybox/SafeGreen.mat.meta
Assets/_TheLastShift/Materials/Greybox/Screen.mat
Assets/_TheLastShift/Materials/Greybox/Screen.mat.meta
Assets/_TheLastShift/Materials/Greybox/StructureGrey.mat
Assets/_TheLastShift/Materials/Greybox/StructureGrey.mat.meta
Assets/_TheLastShift/Prefabs/Environment/Greybox.meta
Assets/_TheLastShift/Prefabs/Environment/Greybox/UnitFloor.prefab
Assets/_TheLastShift/Prefabs/Environment/Greybox/UnitFloor.prefab.meta
Assets/_TheLastShift/Prefabs/Environment/Greybox/UnitProp.prefab
Assets/_TheLastShift/Prefabs/Environment/Greybox/UnitProp.prefab.meta
Assets/_TheLastShift/Prefabs/Environment/Greybox/UnitWall.prefab
Assets/_TheLastShift/Prefabs/Environment/Greybox/UnitWall.prefab.meta
Assets/_TheLastShift/Tests/EditMode/HospitalGreyboxTests.cs
Assets/_TheLastShift/Tests/EditMode/HospitalGreyboxTests.cs.meta
```

Ngoài ra phát hiện 365 tệp mới dưới Assets/TextMesh Pro so với baseline. Không có thao tác ImportPackage/cài TMP resources trong workflow này; nguồn khởi tạo chưa xác minh. Giữ nguyên các tài nguyên đó, không xóa và không tính là geometry/art do generator tạo. Danh sách đầy đủ được tách trong FileChanges.json.

Manifest/evidence bổ sung sau khi chốt danh sách: Documentation/Validation/Prompt02/FileChanges.json và ConsoleFinal.json, cùng .meta của chúng.
Trạng thái cuối: HospitalLevel được lưu, isDirty=false; hai tầng/GameplayRoot active; Play Mode đã dừng; isCompiling=false, scriptCompilationFailed=false. Lần đọc Console cuối trả 0 error/warning entries; warning MCP trước đó đã được ghi ở mục 10.
