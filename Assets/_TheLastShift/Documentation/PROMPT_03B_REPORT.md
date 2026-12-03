# THE LAST SHIFT — PROMPT 03B REPORT
Ngày: 16/10/2026 (Asia/Bangkok).

## 1. Trạng thái
**PASS** trong phạm vi Prompt 03B. Đã triển khai, lưu scene và kiểm thử hệ thống thật trong Unity; không có blocker còn lại quan sát được.

## 2. Môi trường
Project: F:/Study/CongNgheMoi/CuoiKy/TheLastShift.
Unity 6000.5.6f1 / URP / StandaloneWindows64.
Scene: F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Assets/_TheLastShift/Scenes/HospitalLevel.unity.
Đã đọc code/data 03A và tài liệu hiện hành, xác nhận MCP bằng truy vấn thật, tạo checkpoint trước khi sửa. Baseline 03A: 58 cases đã đạt.

## 3. UI state và hierarchy
UIRoot:
- GameplayCanvas: Crosshair, InteractionPrompt (view/data source cũ), PickupNotification.
- OverlayCanvas: InventoryRoot và InspectRoot; InventoryPanel/InspectPanel components ở canvas luôn active để quản lý view/events.
- UIStateManager, GameplayHUD; một EventSystem con dùng InputSystemUIInputModule.

Chỉ có Gameplay, Inventory, Inspect. Cho phép Gameplay↔Inventory và Gameplay↔Inspect; chặn mở chồng/conflicting transitions. Puzzle/Paused/GameOver chỉ được ghi chú như hướng mở rộng, chưa hiện thực.
Overlay giữ Player GameObject/FPS component/CharacterController hoạt động. UIStateManager lưu/khôi phục trạng thái input trước đó; gate FPS chặn input ngang/look/sprint, vẫn áp gravity/collision; interaction và flashlight input components được disable/restore. Không thay timeScale. Ánh sáng đang bật vẫn được giữ.

## 4. Inventory UI
Đọc PlayerInventory thật, cập nhật qua Changed; pool sáu slot tái sử dụng cho sáu item đã duyệt, không dựng lại mỗi frame hoặc Instantiate/Destroy khi đóng/mở.
Chỉ hiện item đã sở hữu; có empty state, chọn bằng chuột/navigation, tên và mô tả thật, cyan outline/selected surface. Icon null dùng FL/ID/F1/F2/017/KEY. Không tạo ownership giả, crafting/drop/equipment.

## 5. Inspect
DocumentDefinition ScriptableObject: ID, title, body, type, illustration tùy chọn, relatedItem tùy chọn. DocumentInteractable triển khai IInteractable hiện có; không thêm raycast riêng.
HasBeenRead thuộc instance gameplay, độc lập unique inventory; có FirstRead event. Đọc lặp lại được, document không biến mất. Patient record cấp patient_record_017 tối đa một lần.
InspectPanel bind dữ liệu, header ID, CONFIDENTIAL khi phù hợp, ScrollRect/ContentSizeFitter, close button; photograph hiển thị khu vực “ẢNH TẠM — Chưa có chân dung được duyệt”, không tạo portrait.

## 6. Tài liệu và marker
Tất cả nằm dưới GameplayRoot/Documents, ngoài generator/hospital. Root trùng marker; marker giữ nguyên.

| Document ID | Marker | Root (x,y,z) |
|---|---|---|
| security_shift_101 | IntroductoryNote_101 | (-16,1.5,-6) |
| echo_research_105 | NarrativeNote_105 | (27.2,1,-10.7) |
| patient_echo_017 | PatientRecord_201 | (-15.5,5.1,12.5) |
| photograph_017 | Photograph017_205 | (28,5.4,15.4) |

101/205 có holder/base gameplay riêng để tránh tờ giấy nổi. 105/201 có Paper local Y=-0.183, nằm trên bedside cabinet/record table hiện có, center Y=0.817/4.917. Không đổi nội thất/kiến trúc hoặc chặn cửa/hành lang. Đã tìm vị trí đứng không vướng capsule và mở cả bốn bằng E thật qua Input System ảo.
Nội dung theo brief; mã keypad vẫn là [SẼ ĐƯỢC XÁC ĐỊNH TRONG THIẾT KẾ PUZZLE], không tự đặt mã hoặc tiết lộ thêm ending.

## 7. Input/cursor
Thêm map UI trong TheLastShiftControls.inputactions: Inventory=Tab, Cancel=Escape, Point=Mouse.position, Click=leftButton, Scroll=Mouse.scroll, Move=arrow-key composite, Submit=Enter.
Gameplay map giữ nguyên toàn bộ nội dung/ID/bindings của 03A. Không PlayerInput, không legacy StandaloneInputModule.
UIStateManager chạy trước FPS, Tab toggle Inventory, Tab bỏ qua trong Inspect, Escape đóng overlay trước. FPS.SetGameplayInputEnabled() là thay đổi tối thiểu: frame vừa đóng overlay không đọc lại Escape/look/move; tránh Escape vừa đóng UI vừa thả cursor. Gameplay Escape vẫn theo controller cũ.
Cursor chỉ do FPS quản lý qua các chuyển trạng thái/focus/click; không có nhiều script ghi mỗi frame. Mất focus thả cursor; overlay không tự bật lại gameplay input. Close khi không focus không ép capture.
Một lỗi 03A được sửa tối thiểu: raycast nhìn xuống có thể đụng capsule Player. PlayerInteraction bỏ qua collider thuộc chính player, sau đó vẫn chọn solid hit ngoài player gần nhất; buffer NonAlloc dùng lại, đầy buffer thì từ chối tương tác. Tường vẫn chặn và giới hạn 2,5 m không đổi.

## 8. Hiển thị
Palette theo brief (#101923/#172632/#203340, cyan #79C5D8, chữ #E5EDF2/#99ACB8, đỏ #B64A4A).
Alpha: Inventory main 0.76; slot 0.72, selected 0.80; Inspect fullscreen overlay 0.65; document surface 0.98; prompt/notification 0.50. Môi trường vẫn thấy phía sau; không blur/HDR UI glow/third-party framework.
Hai CanvasScaler 1920×1080, anchor theo tỉ lệ. LegacyRuntime.ttf đã kiểm tra ảnh/glyph tiếng Việt, không tải font.
Đã kiểm tra 1920×1080, 1600×900, 1280×720: không clipped UI text trong các view khảo sát, nút đóng trong màn hình. Nội dung dài mở rộng và cuộn được; ảnh typography thể hiện ă â ê ô ơ ư đ / á à ả ã ạ / ế ề ể ễ ệ.

## 9. File
Gốc bên dưới là F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Assets/_TheLastShift/:
- Mới Scripts/UI/{UIStateManager,InventoryPanel,InventorySlotView,InspectPanel,GameplayHUD}.cs.
- Mới Scripts/Inspect/{DocumentDefinition,DocumentInteractable}.cs.
- Mới Settings/Documents/{security_shift_101,echo_research_105,patient_echo_017,photograph_017}.asset.
- Mới Editor/{TheLastShiftUIBuilder,Prompt03BValidation}.cs: composition guard chống tạo trùng; QA chỉ chạy khi gọi chủ động.
- Mới Tests/EditMode/UIInventoryInspectTests.cs và PlayerSelfOcclusionTests.cs.
- Sửa Scripts/Player/FirstPersonController.cs (input gate), Scripts/Interaction/PlayerInteraction.cs (self collider), Scripts/UI/InteractionPromptView.cs (màu phím E).
- Sửa Settings/TheLastShiftControls.inputactions; Editor/TheLastShift.Editor.asmdef và Tests/EditMode/TheLastShift.EditModeTests.asmdef thêm reference InputSystem/uGUI cần thiết.
- Sửa Scenes/HospitalLevel.unity; mô tả Settings/Items/patient_record_017.asset được cập nhật khỏi placeholder cũ, giữ ID/name.
- Documentation/PROMPT_03B_REPORT.md, PROJECT_STATUS.md; hoàn tất lưu PROMPT_03A_REPORT.md.
Player.prefab, generator/view cũ, MainMenu, SampleScene, Packages và kiến trúc hospital không sửa. Runtime asmdef giữ cấu hình 03A. Checkpoint: Documentation/Validation/Prompt03B/Backup.

## 10. Regression
**80/80 EditMode PASS**, 0 fail/skip, khoảng 6,86 giây test execution: 58 cases hiện có +22 cases mới. Không xóa/yếu hóa test cũ.
Evidence: F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Assets/_TheLastShift/Documentation/Validation/Prompt03B/EditModeResults.json.
Một lượt trước phát hiện reference UI action không persistent; đã sửa serialization trỏ trực tiếp subasset của inputactions và chạy lại đạt.

## 11. Tests mới
20 UI cases: transitions, conflict, Tab/Cancel, suspension, inventory owned/empty/selection/fallback, repeat document/read grant, nội dung Việt, title/body binding, EventSystem/reference/canvas, input bindings, photo placeholder, restore prior gates, transparency/scroll.
2 cases self collider: bỏ qua collider sở hữu bởi player nhưng vẫn không nhặt qua wall. Các tests khoảng cách/tường cũ vẫn đạt.

## 12. Play Mode
**101 assertions PASS**, 0 fail, kèm 7 bản ghi layout trong PlayModeValidation.json.
Thiết bị Keyboard/Mouse ảo QueueStateEvent vào PlayerLoop thật, Game View có focus; không dùng phím/chuột vật lý.
Đã xác nhận:
- Tab mở/đóng Inventory; Escape đóng Inventory/Inspect, không thả cursor kép; Tab bị bỏ qua trong Inspect.
- Pointer click chọn item và click close button; tên/mô tả đúng.
- WASD/sprint/mouse delta/E/F bị chặn trong overlay; đứng trên sàn giữ pose. W/look hoạt động lại sau đóng UI; click capture lại cursor.
- F trước ownership bị từ chối qua API; F ảo sau ownership bật/tắt thật, F trong overlay không đổi đèn.
- Năm pickup cũ được thu bằng API tương tác + actual camera raycast, unique/visible state đúng.
- E ảo mở cả bốn document; đọc lại vẫn hoạt động; patient item chỉ nhận một lần, inventory cuối đúng sáu item.
- Focus-loss callback được mô phỏng và release cursor đúng; chưa thao tác OS Alt+Tab bằng tay.
- Long-content fixture chỉ dùng trong Play, không lưu vào story assets. Input settings values và Game View size được khôi phục, thiết bị QA được gỡ.

## 13. Console / bảo toàn
Compile và Play gameplay: 0 error/warning quan sát được trong lúc QA. Kiểm tra cuối sau đó có 1 warning của package MCP-FOR-UNITY: WebSocket is not initialised (McpLog.cs:45); không có error. Truy vấn MCP tiếp theo vẫn thành công, Editor ready; warning thuộc transport công cụ, không thuộc gameplay. Validator: 0 missing scripts / broken prefabs / issues.
PreservationAudit.json: 802/802 object cũ giữ identity; không có khác biệt name/pose/scale/activation ngoài UI được duyệt. Gameplay map cũ nguyên nội dung; Player prefab, generator/view và các test cũ nguyên hash. FPS chỉ thêm input gate đã duyệt.
Cuối: 879 objects, 1 player, 1 camera, 1 AudioListener, 1 EventSystem, 2 canvases, 5 active pickups, 4 documents; scene sạch/lưu, UI Gameplay, Play Mode dừng.

## 14. Ảnh bằng chứng
Thư mục thật:
F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Assets/_TheLastShift/Documentation/Validation/Prompt03B/
- 01_Inventory_Empty.png
- 02_Inventory_WithItems.png
- 03_Inventory_ItemSelected.png
- 04_Inspect_Notice101.png
- 05_Inspect_ECHO105.png
- 06_Inspect_Patient017.png
- 07_Inspect_Photograph205.png
- 08_Gameplay_InteractionPrompt.png
Tám ảnh trên là **ScreenCapture từ Game View thật 1920×1080**, gồm ScreenSpaceOverlay UI, không mockup/Camera.Render thay thế.
Bổ sung: 09_Inventory_1600x900.png, 10_Inspect_1280x720.png, 11_Typography_Scroll_1280x720.png. Đã xem trực tiếp ảnh Inventory selected, document 720p, photograph và typography/scroll.

## 15. Giới hạn
Không blocker còn lại quan sát được. Inventory view hiện có sáu slot cho sáu ID đã duyệt; tăng pool/layout nếu thiết kế sau thêm item. Read/inventory là state gameplay session, chưa persistence qua scene/save đĩa.
Portrait/icon là fallback chủ ý. Không full pause menu, puzzles, doors/locks, AI, final art hoặc Windows build/performance profiling. Gravity vẫn chạy khi overlay, không đóng băng player đang rơi. Kiểm thử OS Alt+Tab/cảm giác bàn phím thật vẫn nên thực hiện.

## 16. Manual QA
1. Play HospitalLevel, click Game View; Tab mở inventory rỗng, Tab/Escape/close button đóng; WASD/chuột/Shift tiếp tục bình thường.
2. Nhặt đèn/thẻ/hai cầu chì/chìa khóa bằng E tại marker 03A. Tab chỉ hiện item đã nhặt; chọn từng slot kiểm tra tên/mô tả. F chỉ hoạt động sau khi có đèn.
3. Giữ/thả WASD trong Inventory/Inspect, di chuột và nhấn E/F: không di chuyển/look/tương tác/toggle. Đóng bằng Escape không cần nhấn lại Escape/click để thoát panel; không drift.
4. E đọc tài liệu 101/105/201/205; Escape đóng, Tab không đóng Inspect. Đọc 201 hai lần chỉ có một patient_record_017; tài liệu vẫn ở thế giới. Photograph phải là placeholder rõ ràng.
5. Thử ba độ phân giải trên; kiểm tra tiếng Việt, close button và crosshair/prompt. Thử Alt+Tab lúc mở/đóng UI; trở lại Game View và click khi cursor đã release.
6. Stop/Play khởi tạo sạch; Console không có lỗi mới. Không mong đợi keypad/door/puzzle/AI ở mốc này.

## 17. Sẵn sàng Prompt 04
Sẵn sàng tích hợp hệ thống gameplay tiếp theo qua UIStateManager, PlayerInventory events và IInteractable hiện hữu. Scene/asset đã lưu, chế độ Gameplay được phục hồi; không triển khai ngoài phạm vi 03B.
