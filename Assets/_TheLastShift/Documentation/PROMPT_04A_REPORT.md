# PROMPT 04A — EXECUTION REPORT
Ngày: 16/10/2026 (Asia/Bangkok).
Dự án: F:/Study/CongNgheMoi/CuoiKy/TheLastShift.
Scene: Assets/_TheLastShift/Scenes/HospitalLevel.unity.

## 1. Trạng thái
**PASS** trong phạm vi Door System & Access Control. Scene đã lưu, Play Mode đã dừng. Không có blocker gameplay/compile còn lại quan sát được.

## 2. Hệ thống
- DoorController triển khai IInteractable hiện hữu, dùng PlayerInteraction/PlayerCamera/raycast/E hiện có; không thêm input action hoặc inventory.
- DoorState: Closed → Opening → Open → Closing → Closed; trong chuyển động không nhận thêm tương tác. State/unlock giữ qua disable/enable trong cùng gameplay session.
- DoorAccessCondition ScriptableObject: Unlocked, RequiresItem, RequiresGameFlag; kiểm tra cấu hình trước dùng, item yêu cầu tham chiếu ItemDefinition và query PlayerInventory.HasItem.
- IGameFlagProvider.IsFlagSet(string) là hợp đồng nhỏ để hệ thống 04B cung cấp flag; DoorController.SetGameFlagProvider(provider) nhận provider sau Awake/Initialize, hoặc gán MonoBehaviour triển khai interface vào gameFlagSource. Không tạo global store/ObjectiveManager.
- Khi access lần đầu đạt, cửa giữ trạng thái đã unlock trong session; không tiêu thụ item.
- GameplayHUD thêm ShowNotification(message,duration), dùng lại notification hiện có; pickup notifications giữ hành vi cũ. Door không quản lý cursor.

## 3. Cửa 104
Hierarchy: GameplayRoot/Doors/EngineeringDoor_104/Hinge/DoorLeaf.
Chỉ có một DoorController hoạt động trong scene.
Khung gốc Door_104 ở (18,0,2.625), opening 1.8×2.5 m, không sửa.
Hinge phía tây: (17.18,0,2.625). Leaf collider 1.64×2.38×0.08 m; đáy Y=.05, đỉnh 2.43; đóng center (18,1.24,2.625).
Góc mở -90°, tốc độ 180°/s, mở vào phòng về +Z. Đã xác nhận không vướng tường/props và lối qua cửa đủ cho player hiện có.
Saved authoring pose để cánh mở, giữ đúng contract thông thủy của regression kiến trúc cũ. startsOpen=false và closedLocalEuler=(0,0,0); Awake khép/khóa trước frame gameplay đầu. Đây không phải cửa mở sẵn trong gameplay.

Thiếu security_keycard: E không mở, HUD “Cần thẻ bảo vệ để mở cửa.”
Thẻ vẫn là pickup thực ở SecurityKeycard_102, phòng 102.
Có thẻ: E unlock/mở, HUD “Đã mở khóa cửa phòng kỹ thuật.” Thẻ không mất. Khi mở, prompt thành “[E] Đóng cửa”.
Motion dùng Update/TickMotion, bước góc tối đa 3°; collider luôn bật. Trước mỗi bước kiểm tra pose tiếp theo; character có khoảng đệm 0.12 m để dừng trước skin/contact resolution. Có vật cản thì giữ pose/transition, báo “Lối mở cửa đang bị chắn.”, tiếp tục khi đường trống. Không dùng Animator phức tạp, Rigidbody đẩy người hoặc teleport player.
Một lượt Play đầu phát hiện contact skin có thể giải quyết tiếp xúc trước kiểm tra penetration; đã thêm margin, tăng assertion chống penetration, chạy lại toàn bộ test và probe thành công.

## 4. Điểm tích hợp 04B
Assets dưới Assets/_TheLastShift/Settings/Doors/:

| Asset | Điều kiện | Vị trí đích | Hiện áp dụng |
|---|---|---|---|
| Room104_SecurityKeycard.asset | RequiresItem: security_keycard | Door_104 | Có |
| Staircase_POWER_RESTORED.asset | RequiresGameFlag: POWER_RESTORED | Door_StairFloor01 (1,0,-2.625); cửa trên Door_StairFloor02 (5,4,-2.625) | Chỉ data |
| Room204_KEYPAD_SOLVED.asset | RequiresGameFlag: KEYPAD_SOLVED | Door_204 / FuturePuzzleLockedDoor_204 | Chỉ data |
| Room205_ISOLATION_UNLOCKED.asset | RequiresGameFlag: ISOLATION_UNLOCKED | Door_205 / FutureIsolationLockedDoor_205 | Chỉ data |
| Exit101_EscapeKey.asset | RequiresItem: escape_key | Cửa tây 101 / FinalExit_101 | Chỉ data |

Không tạo cánh/lock hoạt động ở bốn vị trí tương lai, vì vậy vẫn vào tầng hai và phòng 201–205 để test.
04B cần cung cấp provider/điều kiện thực, tạo/gán cửa ở khung đã duyệt và chọn hướng mở an toàn; chưa có generator restoration, keypad, isolation-console hoặc completion logic.
Thiếu provider/flag false sẽ deny nếu asset tương lai được gán vào controller; hiện các asset đó chưa khóa tuyến nào.

## 5. File tạo/sửa
Gốc đầy đủ: F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Assets/_TheLastShift/.
Mới:
- Scripts/Interaction/DoorController.cs
- Scripts/Interaction/DoorAccessCondition.cs
- Scripts/Interaction/IGameFlagProvider.cs
- Tests/EditMode/DoorAccessTests.cs
- Settings/Doors/ năm asset trong bảng trên.
- Documentation/PROMPT_04A_REPORT.md và Validation/Prompt04A/ evidence/checkpoint.
Sửa:
- Scripts/UI/GameplayHUD.cs: public notification API, pickup gọi chung API.
- Scenes/HospitalLevel.unity: nhánh Doors/cánh cửa và references.
- Documentation/PROJECT_STATUS.md.

Không sửa PlayerInteraction, PlayerInventory, UIStateManager, InteractionPromptView, FPS, Player.prefab, Input Actions, assembly definitions, generator, MainMenu hoặc SampleScene. Không thêm package/third-party art.
Checkpoint: Documentation/Validation/Prompt04A/Backup (scene text, HUD/status, object baseline và hashes).

## 6. EditMode
**95/95 PASS**, 0 fail/skip: 80 existing +15 new, khoảng 5.92 giây test execution cuối.
Không sửa/yếu hóa 80 test cũ; hash nguyên vẹn.
Cases mới: unlocked mở, thiếu/có thẻ và không consume, spam khi chuyển động, cycle/prompt/state, disable/resume, invalid item/flag, provider injection, player obstruction cả mở/đóng và không penetration, Inventory/Inspect blocking, scene authoring-vs-runtime initialization, future data.
Test Runner có một job khởi tạo mất qua domain reload; đã clear orphan, kết quả cuối từ run thực hoàn tất.
Evidence: Documentation/Validation/Prompt04A/EditModeResults.json.

## 7. Play Mode
**30 assertions PASS**, 0 fail trong probe cuối. Dùng Keyboard ảo QueueStateEvent vào PlayerLoop thật; không bấm phím vật lý.
Đã xác nhận:
- Awake khởi tạo cửa đóng/khóa; CharacterController.Move thật không đi xuyên cánh đóng.
- E ảo không thẻ bị từ chối và HUD đúng tiếng Việt.
- E ảo nhặt pickup thẻ thật trong 102; raycast tìm DoorController qua parent collider.
- E ảo có thẻ mở một transition; 8 lần TryInteract khi đang chuyển động đều bị từ chối.
- Cửa mở đủ -90°, không vướng static geometry; player không bị di chuyển bởi cửa.
- Capsule clearance thực tại opening đạt; CharacterController.Move thật đi từ hành lang qua cửa.
- E ảo từ bên trong đóng; đứng trong swing arc khiến cửa dừng trước tiếp xúc, không đẩy player. Player tự di chuyển tránh ra thì cửa đóng tiếp.
- Thẻ vẫn trong inventory, unlock giữ lại sau đóng.
- Inventory và Inspect chặn cả direct Door API lẫn PlayerInteraction API trong UI state thật.
- Chỉ một active door restriction; input settings được khôi phục, thiết bị QA gỡ bỏ, pose setup của player được phục hồi trước Stop.
Các dịch chuyển setup QA chỉ để đưa player tới vị trí thử; DoorController không sửa transform player.
Evidence: Documentation/Validation/Prompt04A/PlayModeResults.json; probe đầu được giữ trong Backup/InitialPlayProbe.json.

## 8. Console / scene
Compile và probe cuối: không có gameplay/compile error hoặc warning quan sát được. Sau Stop xuất hiện một warning transport của package MCP-FOR-UNITY: “WebSocket is not initialised”; các query MCP tiếp vẫn trả lời. Không phải exception của door/gameplay.
Scene validator: 0 missing script / broken prefab / issues.
PreservationAudit.json: **879/879 objects cũ giữ nguyên ID/tên/world position/rotation/local scale/activation**; 887 objects cuối, 1 player/camera/EventSystem, 1 DoorController.
Hash baseline chỉ GameplayHUD.cs đổi theo scope; tất cả scripts cũ khác, test cũ, input asset, Player prefab và generator giữ nguyên.
Hospital/marker/doorframe/cầu thang/trần/tuyến đi không sửa.

## 9. Giới hạn / manual QA
Không save đĩa, relock API hoặc full game progression. Flag provider sẽ được cấp bởi 04B; cả ba future flag chưa có implementation ở 04A.
Collider motor là prototype transform-driven một cửa; dừng khi có vật cản, người chơi cần tránh cung xoay để cửa hoàn tất. Margin 0.12 m đang phù hợp player hiện tại; đánh giá lại nếu thay collider/player scale.
Kiểm thử phím vật lý/cảm giác và Windows build chưa thực hiện.

Manual:
1. Play HospitalLevel: cửa 104 phải đóng, không đi xuyên được. Nhìn cửa trong 2.5 m, E hiện lý do thiếu thẻ.
2. Vào 102, nhặt thẻ bằng E. Trở lại 104: E mở vào phòng; thử E liên tiếp khi đang quay; thẻ còn trong Tab Inventory.
3. Đi qua cửa; nhìn cánh mở và E đóng. Đứng trong cung xoay: cửa dừng; tránh ra: cửa tiếp tục. Không có teleport/đẩy người.
4. Mở Inventory/Inspect, nhấn E: cửa không đổi state; đóng UI và tương tác lại bình thường.
5. Kiểm tra stairs/204/205/exit không bị future locks mới chặn. Stop/Play lại khởi tạo 104 đóng/khóa và pickup/inventory mới cho session.
6. Quan sát Console; phân biệt warning transport MCP nêu trên với lỗi gameplay.

## 10. Sẵn sàng 04B
Sẵn sàng nối POWER_RESTORED, KEYPAD_SOLVED, ISOLATION_UNLOCKED và escape_key qua data/interface hiện có. Không triển khai bất kỳ fuse/generator/keypad/objective/AI/checkpoint/cutscene/pause hoặc game completion nào trong 04A.
