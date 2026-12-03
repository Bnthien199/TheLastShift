# THE LAST SHIFT — PROMPT 03A REPORT
Ngày: 16/10/2026. Trạng thái: **PASS** trong phạm vi Interaction & Inventory Core.
Dự án: F:/Study/CongNgheMoi/CuoiKy/TheLastShift. Scene: Assets/_TheLastShift/Scenes/HospitalLevel.unity.

## Hiện thực
IInteractable và PlayerInteraction dùng PlayerCamera thật, raycast solid gần nhất tối đa 2,5 m, tìm component ở collider/parent, recast lúc tương tác và xử lý reference bị hủy. Prompt uGUI dưới giữa, nền tối alpha 0,82, chữ trắng tiếng Việt; ẩn khi nhìn đi/mất capture hoặc disable.
ItemDefinition có ID/tên/mô tả/icon tùy chọn. PlayerInventory: TryAdd, HasItem, Items read-only, ItemAdded/Changed; chặn trùng ID và dữ liệu không hợp lệ. State tồn tại cùng player trong gameplay scene, không reset khi disable, không save đĩa.
PickupItem chỉ deactivate sau add thành công. FlashlightController dùng một camera Spot Light, intensity=3/range=18/angle=55/shadows tùy chọn; chưa sở hữu thì F không tác dụng.

## Mapping
| ID | Marker | Vị trí |
|---|---|---|
| flashlight | FlashlightPickup_101 | (-18,1.55,-9) |
| security_keycard | SecurityKeycard_102 | (-6,1.05,8) |
| fuse_01 | Fuse01_103 | (6,1,9) |
| fuse_02 | Fuse02_104 | (15,1,9) |
| escape_key | EscapeKey_205 | (23,5,12) |
| patient_record_017 | Chỉ định nghĩa dữ liệu | Không tạo pickup |
Năm pickup trong GameplayRoot/WorldPickups, ngoài nhánh generator; marker giữ nguyên.

## Input / file
Chỉ thêm Gameplay/Interact(E), Gameplay/ToggleFlashlight(F); action/binding cũ nguyên ID/nội dung. Không PlayerInput mới; mỗi component clone riêng action, quản lý enable/disable/dispose.
Mới: Scripts/Inventory/{ItemDefinition,PlayerInventory}.cs; Scripts/Interaction/{IInteractable,PickupItem,PlayerInteraction}.cs; Scripts/Player/FlashlightController.cs; Scripts/UI/InteractionPromptView.cs; Settings/Items/ sáu assets; Tests/EditMode/InteractionInventoryTests.cs.
Sửa Runtime.asmdef thêm Unity.ugui, inputactions, HospitalLevel.unity và PROJECT_STATUS.md. Đường dẫn tương đối ở đây tính từ Assets/_TheLastShift/.

## Kiểm chứng
- 58/58 EditMode PASS: 38 cũ + 20 mới, 0 fail/skip, không sửa test cũ. Unique/events, duplicate, ownership, invalid/destroyed, readonly/state retention, range biên 2,5 m, wall obstruction, parent, consumption, destroyed target, flashlight gating/toggle, assets và scene wiring đều đạt.
- Test Runner khởi tạo đầu mất job qua domain reload, chưa chạy case; clear orphan và chạy lại thành công.
- Play probe thực: grounded, inventory rỗng, light tắt, 1 camera/listener, 0 PlayerInput; cả 5 pickup nhìn/nhặt/ẩn/chống trùng đúng; 5 Changed events; flashlight bật/tắt sau sở hữu; disable input giữ inventory.
- Probe dùng API + actual Physics.Raycast và capsule-clear đứng tại chỗ, **không mô phỏng phím vật lý**.
- 778/778 đối tượng gốc giữ identity/tên/transform/activation; FPS, Player prefab, generator/view và test cũ nguyên hash. Scene cuối 802 objects.
- Validator: 0 missing script/broken prefab/issues. Console compile và Play: 0 error/warning quan sát được. Scene lưu, Play dừng.
Evidence: Documentation/Validation/Prompt03A/{EditModeResults.json,PlayModeProbe.json,PreservationAudit.json,PromptVerified.png}; backup trong Backup/.
Ảnh UI dùng camera-render với Canvas tạm ScreenSpaceCamera trong Play để gồm HUD; scene lưu dùng ScreenSpaceOverlay.

## Ranh giới 03B / còn lại
Sẵn sàng cho Inventory UI, Inspect và một UIStateManager duy nhất. UI đọc Items/Changed/ItemAdded; suspend interaction/flashlight bằng enabled; FPS có OnDisable thả cursor và OnEnable capture khi focus. 03B nên thêm API gate tối thiểu vào FPS nếu cần giữ gravity/collision hoạt động trong overlay. Không cờ overlay cạnh tranh ở từng hệ thống. Chưa có Tab/Inspect/puzzles/doors/AI/battery/save hoặc chuyển gameplay scene; chuyển scene tương lai cần bootstrap/snapshot rõ ràng.
Không blocker kỹ thuật quan trọng quan sát được. Manual keyboard QA còn cần thực hiện; chưa đo FPS hoặc build exe.

## Manual QA
1. Play HospitalLevel, click Game View; WASD/Shift/chuột giữ hành vi cũ, F trước pickup không bật đèn.
2. Tới marker trong bảng, nhìn pickup trong 2,5 m: prompt đúng; nhìn đi/đứng xa/tường chắn thì không nhặt được.
3. E thu từng item và làm nó biến mất; E lại không thêm item. Sau đèn pin, F bật/tắt theo camera.
4. Escape thả cursor và chặn E/F; click để capture lại. Tab/Inspect chưa thuộc 03A.
5. Console sạch; Stop/Play lại khởi tạo đủ pickup, inventory rỗng, đèn tắt.
