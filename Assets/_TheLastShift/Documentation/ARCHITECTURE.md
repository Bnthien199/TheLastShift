# THE LAST SHIFT — Kiến trúc
## Nguyên tắc
Một scene HospitalLevel cho prototype và một scene MainMenu. Không singleton, service locator, event bus toàn cục hoặc gameplay FindObject/Find.
Namespace gốc TheLastShift; mọi phụ thuộc scene được gán trong Inspector/prefab. Chỉ triển khai logic cần dùng.
1 Unity unit = 1 m; Y hướng lên; Z hướng tiến; mặt sàn thử ở Y=0; origin giữa phòng.

## Thư mục
- Scenes: scene game; giữ Assets/Scenes/SampleScene.unity để bảo toàn template.
- Scripts/Core: sau này là GameManager, GameState, CheckpointManager.
- Scripts/Player: hiện có FirstPersonController; sau này tách PlayerMovement/PlayerLook khi phát sinh nhu cầu độc lập; PlayerInteraction và PlayerInventory là trách nhiệm riêng.
- Scripts/Interaction: sau này IInteractable, DoorController, PickupItem; chỉ tạo InteractableBase nếu có logic chung thực tế.
- Scripts/Inventory: định nghĩa item ID, inventory state; không chứa UI.
- Scripts/Puzzles: sau này FuseBoxPuzzle/KeypadPuzzle; state cục bộ và kết quả qua interface/event cụ thể.
- Scripts/AI: sau này MonsterAI, MonsterState, MonsterPerception; không đọc trực tiếp UI/inventory.
- Scripts/Objectives: sau này ObjectiveManager và objective definitions.
- Scripts/UI: sau này UIManager/MainMenuUI/PauseMenuUI.
- Prefabs: Player, Environment, Interactables, UI theo chủ sở hữu.
- Materials/Models/Textures: tài nguyên game; Audio/Music/Ambience/SFX/Voice chia theo loại; Lighting cho cấu hình ánh sáng.
- Settings: InputActionAsset và cấu hình chia sẻ; Tests/EditMode: kiểm tra contract assets; Documentation: báo cáo và ảnh kiểm chứng.
- Third-party mới đặt Assets/ThirdParty/<Vendor>; không di chuyển tài nguyên template hiện có.

## Scene và vòng đời
MainMenu: MenuRoot + Main Camera; solid-color background, 1 AudioListener. Chưa có chuyển scene.
HospitalLevel: EnvironmentRoot chứa geometry; GameplayRoot/PlayerSpawn; PlayerRoot/Player prefab/PlayerCamera; LightingRoot/PrototypeDirectionalLight.
AudioRoot, UIRoot, DebugRoot là điểm giao quyền sở hữu cho audio, UI và QA; hiện chưa có component hệ thống.
Không DontDestroyOnLoad trong Prompt 01. Player spawn feet (0,0.05,-3), yaw=0; sau gravity chạm sàn ở Y xấp xỉ 0.03 do skinWidth.
Build Profiles: GetActiveBuildProfile() trả null khi audit; dùng global scene list của cấu hình Windows hiện hành. MainMenu index 0, HospitalLevel index 1, SampleScene index 2. Profile mới overrideGlobalScenes cần kiểm tra lại thứ tự.

## Hiện thực controller
FirstPersonController chỉ sở hữu locomotion/look, vertical velocity và trạng thái capture con trỏ.
Serialized references: CharacterController cùng GameObject, camera Transform con, InputActionAsset.
Mỗi player Instantiate input asset, enable/disable theo component và destroy clone; không sửa hay disable global project input.
Walk 3 m/s, sprint 5 m/s, gravity 20 m/s², terminal fall 50 m/s, sensitivity 0.1 độ/pixel, pitch ±85°.
Normalize Move để diagonal không nhanh hơn; CharacterController.Move xử lý collision. Không dùng deltaTime cho mouse delta.
Escape/mất focus/pause/disable thả con trỏ; click trái trong ứng dụng có focus bắt lại. Khi thả con trỏ, locomotion/look ngừng, gravity vẫn chạy; đây chưa phải hệ thống Pause.
Chỉ có WASD/chuột/Shift; chưa hỗ trợ gamepad, jumping, rebinding UI hay save settings.
Một TheLastShift.Runtime.asmdef tham chiếu Unity.InputSystem; một EditMode asmdef chỉ Editor để NUnit không lọt vào build. Không tách assembly theo từng subsystem.

## Sở hữu state trong các prompt sau
- GameManager trong GameplayRoot là chủ GameState (Playing/Paused/Won/Lost); UI gửi yêu cầu, không tự sửa timescale/cursor/game state.
- PlayerInventory sở hữu item state, key item ID bền vững; UI chỉ hiển thị.
- CheckpointManager nhận snapshot rõ ràng (spawn ID, inventory IDs, puzzle/objective IDs); không giữ raw scene object trong dữ liệu lưu.
- ObjectiveManager sở hữu tiến độ; objective definition bằng ScriptableObject khi cần; trigger gọi API cụ thể.
- Puzzle sở hữu nghiệm/tiến độ riêng, phát sự kiện completion; DoorController nhận điều kiện mở qua reference/interface.
- MonsterAI sở hữu FSM; MonsterPerception cung cấp cảm nhận; NavMeshAgent chỉ dẫn đường.
- PlayerInteraction raycast từ serialized camera tới IInteractable; không phụ thuộc implementation cửa/item.
- UIManager nhận GameState/Objective/Inventory qua reference; scene composition nối các đối tượng.
- Flashlight chỉ hệ thống player/lighting trong milestone tương lai; chưa mô hình hóa battery.

## Tích hợp và rủi ro
Ưu tiên composition scene/prefab thay vì framework DI. Chỉ thêm bootstrap/persistence khi xuất hiện nhiều gameplay scene.
Checkpoint phải phối hợp atomic với inventory, cửa và puzzles để tránh softlock tại phòng 205.
Chốt ownership cursor/timeScale với PauseMenu trước khi thêm pause; không để nhiều component cùng ghi.
AI/navigation chưa bake NavMesh; đường nối hai tầng cần kiểm thử kích thước agent và cầu thang.
Không tạo full hospital hoặc bất kỳ future-system class rỗng nào.
