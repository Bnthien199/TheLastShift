# PROMPT 01 — EXECUTION REPORT
Ngày thực hiện: 16/10/2026 (Asia/Bangkok). Trạng thái: PARTIAL.

## Audit môi trường và MCP
- Dự án: THE LAST SHIFT; productName TheLastShift; companyName DefaultCompany.
- Root: F:/Study/CongNgheMoi/CuoiKy/TheLastShift.
- Unity 6000.5.6f1 (0e0577a1a2ac); không thay phiên bản.
- Instance duy nhất TheLastShift@87ce168955b6da67.
- Scene ban đầu Assets/Scenes/SampleScene.unity, isDirty=false, 3 roots; giữ nguyên byte và GUID.
- MCP connected and responding: get_active, read_console, execute_code, manage_packages, run_tests, play/stop đã phản hồi thực.
- Resource editor/state ban đầu stale_status, sau đó ready_for_tools=true. Không suy luận kết nối từ cấu hình.
- Đã đọc custom-tools (35), danh sách công cụ MCP, project info/editor state và dùng reflection xác minh BuildProfile/EntityId.
- Không thấy AGENTS.md tại các cấp cha của project hoặc trong Assets. Assets ban đầu chỉ có template scene/settings/input/tutorial; không có asmdef của game.
- CIM query process bị hạn chế quyền, không dùng nó làm bằng chứng Editor identity; identity xác nhận qua MCP và ProjectVersion.txt.
- Git read thường bị sandbox từ chối; kiểm tra read-only có quyền đã xác nhận not a git repository. Không commit/push/init.
- ForceText và Visible Meta Files đã có, không sửa.

## Audit package/cấu hình
Unity Package Manager list_packages xác nhận 46 direct/built-in packages:
- URP 17.5.0
- Input System 1.20.0
- AI Navigation 2.0.14
- Unity Test Framework 1.7.0
- uGUI 2.5.0; TMPro.TMP_Text có trong assembly đang load
- MCP for Unity 10.2.1-beta.6 (Git package)
Không cài/xóa/đổi package; giữ manifest và lock.
Graphics default/current pipeline: UniversalRenderPipelineAsset / PC_RPAsset.
Quality Mobile dùng Mobile_RPAsset, PC dùng PC_RPAsset; không có quality thiếu pipeline.
activeInputHandler=1: chỉ Input System mới; giữ input global template, dùng asset riêng cho player.
StandaloneWindows64 đang active; BuildPipeline.IsBuildTargetSupported=true.
GetActiveBuildProfile()=null; cấu hình Windows hiện tại dùng global scene list. Đã đăng ký MainMenu, HospitalLevel ở hai vị trí đầu và giữ SampleScene.
Chưa tạo release build; readiness về platform/package được xác nhận, build thực chưa chạy.

## Triển khai
Tạo đầy đủ thư mục được yêu cầu, Unity sinh .meta.
MainMenu có solid-color background, camera, AudioListener và MenuRoot; chưa có UI/Start/scene navigation.
HospitalLevel: 1 unit = 1 m; phòng thử 12 × 12 m, tường cao 3 m, floor top Y=0, box colliders, một khối 1 m, directional light và ambient lighting.
PlayerSpawn (0,0.05,-3), rotation zero. Player prefab có CharacterController 1.8 m, radius 0.3 m, center Y=.9, stepOffset=.3, skinWidth=.03; camera local Y=1.65, FOV=75, clip=.05–100.
FirstPersonController cài WASD, Shift, mouse-look, gravity và cursor lifecycle bằng Input System; tham chiếu serialized, clone input riêng theo player.
Không inventory/puzzles/AI/flashlight battery/objective/menu hoàn chỉnh hoặc bệnh viện đầy đủ.
Một runtime asmdef và một Editor test asmdef dùng để cách ly NUnit, không phân mảnh theo subsystem.

## Scene hierarchy
```
MainMenu
├─ MenuRoot
└─ Main Camera [Camera, AudioListener, UniversalAdditionalCameraData]

HospitalLevel
├─ EnvironmentRoot
│  ├─ Floor
│  ├─ WallNorth
│  ├─ WallSouth
│  ├─ WallEast
│  ├─ WallWest
│  └─ CollisionTestBlock
├─ GameplayRoot
│  └─ PlayerSpawn
├─ PlayerRoot
│  └─ Player [CharacterController, FirstPersonController; prefab instance]
│     └─ PlayerCamera [Camera, AudioListener, UniversalAdditionalCameraData]
├─ LightingRoot
│  └─ PrototypeDirectionalLight
├─ AudioRoot
├─ UIRoot
└─ DebugRoot
```
AudioRoot/UIRoot/DebugRoot giữ ranh giới ownership audio/UI/QA theo yêu cầu; chưa gắn hệ thống rỗng.

## Kiểm thử đã thực thi
- Job EditMode ff8c01652b0f42d78cea6c9583e523b5: total=6, passed=6, failed=0, skipped=0, duration≈0.614 s.
- Input bindings; prefab refs/scale; kiểm tra missing scripts/broken refs ở cả hai scene; spawn nằm trên sàn, ngoài obstacles; active build scene ordering.
- Scene validator HospitalLevel: 0 missing scripts, 0 broken prefabs, 0 issues; auto_repair=false.
- Compiler sau sửa: isCompiling=false, scriptCompilationFailed=false; runtime và test assembly load thành công.
- Play Mode HospitalLevel: player enabled=true, inputClone=true, grounded=true, feet (0,.03,-3), camera local Y=1.65, height=1.8, radius=.3; velocity zero. Đã quan sát frame 16 rồi 1218, không runtime exception trong lần đọc Console.
- Play Mode MainMenu: frame 24, 1 Camera, 1 AudioListener; không error/warning trong lần đọc Console.
- Đã xem ảnh camera: sàn/tường/khối thử render bình thường bằng URP, không vật liệu hồng. Ảnh trong Documentation/Validation.
- Đã thoát Play Mode an toàn, mở lại HospitalLevel, isDirty=false.
- SHA-256 so với 64 tệp Assets/Packages/ProjectSettings ban đầu: chỉ ProjectSettings/EditorBuildSettings.asset thay đổi; không tệp baseline bị xóa. Mọi nội dung sẵn có khác, bao gồm SampleScene và InputSystem_Actions, giữ nguyên.
- Chưa mô phỏng bàn phím/chuột và chưa build Windows; không coi binding audit là bằng chứng vận hành input.

## Console và vấn đề đã xử lý
Ban đầu read_console error/warning: 0 entries.
Test ban đầu gặp CS0619 vì objectReferenceInstanceIDValue đã obsolete. Đã xác minh reflection và thay bằng objectReferenceEntityIdValue.IsValid(), compile và chạy lại 6 test đạt.
Job ab63b5cc91b442f6b9c2c098717e9bdf báo succeeded nhưng total=0 trước khi test assembly compile được; KHÔNG tính là test đạt.
Một lần MCP code runner compile lỗi vì gọi GetScenesForBuild() như static; chưa thực thi mutation, đã sửa dùng global list sau xác nhận active profile null.
Một lần run_tests dùng tham số include_passed_tests không được schema hỗ trợ; đã bỏ và chạy lại.
Sau test thấy một warning từ MCP: [WebSocket] Unexpected receive error: WebSocket is not initialised. MCP vẫn tiếp tục phản hồi; các lần đọc Console trong Play Mode sau đó trả 0 error/warning. Không xóa Console để che lỗi.
Không còn compilation error quan sát được sau sửa. Không khẳng định lịch sử Console chưa từng có lỗi.

## Manual QA cần người dùng thực hiện
1. Mở Assets/_TheLastShift/Scenes/HospitalLevel.unity và Play; click Game view nếu Editor không có focus.
2. WASD: đi mọi hướng; W+D không nhanh hơn W; Shift tăng từ 3 lên 5 m/s.
3. Thử vào bốn tường và khối thử: không xuyên; đứng yên chạm sàn; camera không tự nhấp nhô.
4. Mouse-look: yaw tự do, pitch dừng ở ±85°, chỉnh mouseSensitivity trên Player prefab nếu cần.
5. Escape thả cursor và ngừng move/look; click trái bắt lại; Alt+Tab thả cursor; trở lại click để bắt lại; Stop Play trả cursor bình thường.
6. Mở MainMenu và Play: nền/camera khởi tạo; chưa có nút chuyển scene là đúng phạm vi.
7. Ghi kết quả, máy thử và lỗi thực tế vào PROJECT_STATUS.md/PROMPT_01_REPORT.md; chỉ nâng PASS khi các mục cần thiết đạt.

## Rủi ro/giới hạn và Prompt 02
PARTIAL vì hành vi input và collision trong lúc người chơi điều khiển chưa được xác minh trực tiếp. Không có blocker môi trường còn lại.
MainMenu chưa có scene navigation; mở HospitalLevel trực tiếp để smoke test.
Package MCP beta có warning reconnect sau reload; giữ nguyên package, theo dõi nếu lặp lại.
Profile Windows mới có override scene list phải được kiểm tra riêng. Chưa xác minh build exe.
Prompt 02: NO cho nghiệm thu đầy đủ; hoàn tất manual checklist trước khi triển khai greybox bệnh viện 2 tầng/10 phòng.
Không thay đổi Unity version, package, global input backend, tài nguyên cũ hoặc Git history.

## Danh sách tệp được tạo (đường dẫn tương đối từ project root)
61 tệp, bao gồm folder/asset .meta do Unity quản lý:

```text
.gitignore
Assets/_TheLastShift.meta
Assets/_TheLastShift/Audio.meta
Assets/_TheLastShift/Audio/Ambience.meta
Assets/_TheLastShift/Audio/Music.meta
Assets/_TheLastShift/Audio/SFX.meta
Assets/_TheLastShift/Audio/Voice.meta
Assets/_TheLastShift/Documentation.meta
Assets/_TheLastShift/Documentation/ARCHITECTURE.md
Assets/_TheLastShift/Documentation/ARCHITECTURE.md.meta
Assets/_TheLastShift/Documentation/PROJECT_STATUS.md
Assets/_TheLastShift/Documentation/PROJECT_STATUS.md.meta
Assets/_TheLastShift/Documentation/PROMPT_01_REPORT.md
Assets/_TheLastShift/Documentation/PROMPT_01_REPORT.md.meta
Assets/_TheLastShift/Documentation/TEAM_WORKFLOW.md
Assets/_TheLastShift/Documentation/TEAM_WORKFLOW.md.meta
Assets/_TheLastShift/Documentation/Validation.meta
Assets/_TheLastShift/Documentation/Validation/screenshot-20261016-001135.png
Assets/_TheLastShift/Documentation/Validation/screenshot-20261016-001135.png.meta
Assets/_TheLastShift/Lighting.meta
Assets/_TheLastShift/Materials.meta
Assets/_TheLastShift/Materials/PrototypeFloor.mat
Assets/_TheLastShift/Materials/PrototypeFloor.mat.meta
Assets/_TheLastShift/Materials/PrototypeWall.mat
Assets/_TheLastShift/Materials/PrototypeWall.mat.meta
Assets/_TheLastShift/Models.meta
Assets/_TheLastShift/Prefabs.meta
Assets/_TheLastShift/Prefabs/Environment.meta
Assets/_TheLastShift/Prefabs/Interactables.meta
Assets/_TheLastShift/Prefabs/Player.meta
Assets/_TheLastShift/Prefabs/Player/Player.prefab
Assets/_TheLastShift/Prefabs/Player/Player.prefab.meta
Assets/_TheLastShift/Prefabs/UI.meta
Assets/_TheLastShift/Scenes.meta
Assets/_TheLastShift/Scenes/HospitalLevel.unity
Assets/_TheLastShift/Scenes/HospitalLevel.unity.meta
Assets/_TheLastShift/Scenes/MainMenu.unity
Assets/_TheLastShift/Scenes/MainMenu.unity.meta
Assets/_TheLastShift/Scripts.meta
Assets/_TheLastShift/Scripts/AI.meta
Assets/_TheLastShift/Scripts/Core.meta
Assets/_TheLastShift/Scripts/Interaction.meta
Assets/_TheLastShift/Scripts/Inventory.meta
Assets/_TheLastShift/Scripts/Objectives.meta
Assets/_TheLastShift/Scripts/Player.meta
Assets/_TheLastShift/Scripts/Player/FirstPersonController.cs
Assets/_TheLastShift/Scripts/Player/FirstPersonController.cs.meta
Assets/_TheLastShift/Scripts/Puzzles.meta
Assets/_TheLastShift/Scripts/TheLastShift.Runtime.asmdef
Assets/_TheLastShift/Scripts/TheLastShift.Runtime.asmdef.meta
Assets/_TheLastShift/Scripts/UI.meta
Assets/_TheLastShift/Settings.meta
Assets/_TheLastShift/Settings/TheLastShiftControls.inputactions
Assets/_TheLastShift/Settings/TheLastShiftControls.inputactions.meta
Assets/_TheLastShift/Tests.meta
Assets/_TheLastShift/Tests/EditMode.meta
Assets/_TheLastShift/Tests/EditMode/FoundationTests.cs
Assets/_TheLastShift/Tests/EditMode/FoundationTests.cs.meta
Assets/_TheLastShift/Tests/EditMode/TheLastShift.EditModeTests.asmdef
Assets/_TheLastShift/Tests/EditMode/TheLastShift.EditModeTests.asmdef.meta
Assets/_TheLastShift/Textures.meta
```

## Tệp sẵn có được sửa
- ProjectSettings/EditorBuildSettings.asset: thêm hai scene mới ở đầu global scene list; giữ SampleScene và global input config object.

## Trạng thái xác minh cuối
Editor dừng Play Mode; HospitalLevel đã lưu, isDirty=false; isCompiling=false; scriptCompilationFailed=false.
Lần đọc Console cuối: 0 error/warning entries. Build profile active=null, GUID cả ba build scenes hợp lệ.
Runtime namespace TheLastShift.Player, test namespace TheLastShift.Tests; kiểm tra nguồn không thấy UnityEditor trong runtime, không có gameplay scene search hoặc class FirstPersonController trùng.
