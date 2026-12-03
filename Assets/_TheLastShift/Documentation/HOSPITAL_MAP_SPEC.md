# THE LAST SHIFT — Đặc tả bản đồ bệnh viện
Ngày: 16/10/2026 (Asia/Bangkok). Mốc: Prompt 02.1, architectural prototype hai tầng.
Dự án: F:/Study/CongNgheMoi/CuoiKy/TheLastShift.
Scene: Assets/_TheLastShift/Scenes/HospitalLevel.unity.

## Quy ước và căn cứ
1 Unity unit = 1 m. +X đông, +Z bắc, +Y lên. Mặt sàn hoàn thiện tầng 1 Y=0, tầng 2 Y=4; slab dày .25 m nằm dưới cao độ hoàn thiện.
Dựng theo đặc tả tọa độ Prompt 02 Final, không dùng bố trí cầu thang đông bắc đã bị bác bỏ.
Không tìm thấy ảnh concept trong thư mục đính kèm đã kiểm tra; không tuyên bố khớp pixel với ảnh.
Tường cao 3.5 m, dày .25 m; khung cửa đặt ngoài vùng thông thủy. Phần thân tường thường nằm trong ranh giới phòng, riêng tường bắc hành lang có tâm Z=2.625.
Từ Prompt 02.1, trần/mái được đóng khi gameplay; overview dùng Editor cutaway. Ngoại cảnh vẫn là structural prototype.

## Phòng và cửa
Các bounds dưới đây là bounds quy hoạch. Nội thất bị trừ bề dày tường.
Cửa thường rộng thông thủy 1.8 m, cao 2.5 m; kiểm thử thể tích trống tối thiểu 1.3 × 2.3 m.
Không có door leaf/collider phủ cửa, chưa có logic khóa.

| Phòng | Tầng | X | Z | Y mặt sàn | Tâm cửa (X,Y,Z) |
|---|---:|---|---|---:|---|
| 101 Reception | 1 | -26…-12 | -15…7 | 0 | Cửa tây: (−25.875, 0, 0); nối hành lang: (−12.125, 0, 0) |
| 102 Security | 1 | -11…-1 | 2.5…12 | 0 | (-6, 0, 2.625) |
| 103 Archive | 1 | 1…11 | 2.5…12 | 0 | (6, 0, 2.625) |
| 104 Engineering | 1 | 13…23 | 2.5…12 | 0 | (18, 0, 2.625) |
| 105 OldWard | 1 | 24…30 | -12…2.5 | 0 | (27, 0, −2.625) |
| 201 PatientWard | 2 | -20…-11 | 2.5…14 | 4 | (-15.5, 4, 2.625) |
| 202 Operating | 2 | -10…-1 | 2.5…14 | 4 | (-5.5, 4, 2.625) |
| 203 Laboratory | 2 | 1…10 | 2.5…14 | 4 | (5.5, 4, 2.625) |
| 204 Control | 2 | 11…20 | 2.5…14 | 4 | (15.5, 4, 2.625) |
| 205 Isolation | 2 | 21…30 | 2.5…16 | 4 | (25.5, 4, 2.625) |

101 có cửa tây rộng 2.4 m và nối hành lang rộng 5 m theo trục Z.
102–104, 201–205 vào từ phía bắc hành lang. Cửa 105 ở phía nam đoạn nối phía đông hành lang.
205 dùng accent đỏ; mọi phòng đều mở trong giai đoạn greybox.

## Hành lang và phần giao quy hoạch
- Hành lang danh nghĩa cả hai tầng: X=−20…26, Z=−2.5…2.5.
- Tầng 1: phần X=−20…−12 nằm trong sảnh 101, dùng chung mặt sàn sảnh; slab hành lang riêng X=−12…30.
- Tầng 2: slab hành lang X=−20…30.
- Đoạn X=26…30 là phần nối cục bộ để cửa 105/205 có khoảng tiếp cận đầy đủ.
- Bounds quy hoạch 105 giao hành lang ở Z=−2.5…2.5. Dải này là connector dùng chung; vùng buồng bệnh chính X=24…30, Z=−12…−2.5, slab riêng không chồng collider với hành lang.
- Phần bắc/south tường được chia thực sự theo openings; không đặt cửa trang trí trước tường kín.
- ServiceSpaces mỗi tầng có hai hốc tại X=−10…−4 và X=10…16, Z=−6…−2.5; cửa rộng 2 m. Đây không phải phòng gameplay, không mang số.
- Bổ sung hiên cửa tây X=−28…−26, Z=−2…2 ở Y=0 và lan can chặn mép; đây là buffer an toàn ngoài envelope xấp xỉ.
- ExteriorStructure có 7 cột đỡ .4 × .4 m, cao 3.75 m cho phần tầng hai nhô ra, kèm footing. Không thêm phòng hoặc tuyến nhiệm vụ.

## Cầu thang trung tâm phía nam
Footprint chung X=−1…7, Z=−15…−2.5, duy nhất một CentralStaircase.
- Vế tây: X=−.5…2.5, Z=−4…−12; đi về nam từ Y=0 lên Y=2.
- Vế đông: X=3.5…6.5, Z=−12…−4; đi về bắc từ Y=2 lên Y=4.
- Mỗi vế 10 riser × .2 m, tread .8 m, tổng run 8 m và rise 2 m; góc tương đương atan(2/8) ≈14.04°.
- Hai vế rộng 3 m, cách nhau 1 m; có guard .9 m hai bên khe trung tâm.
- Chiếu nghỉ giữa X=−.75…6.75, Z=−14.75…−12, mặt Y=2.
- Lối dưới dùng slab đáy cầu thang ở Y=0, từ hành lang qua cửa tâm (1,0,−2.625).
- Chiếu nghỉ trên X=3.5…6.5, Z=−4…−2.5, mặt Y=4, nối cửa tâm (5,4,−2.625).
- Không có slab tầng hai phủ toàn ô thang; chỉ có chiếu nghỉ trên. Không teleport và không dùng ramp collider ẩn.
- Bậc có BoxCollider thật; riser .2 nhỏ hơn CharacterController.stepOffset=.3.
- Đã cho CharacterController hiện có đi lên/xuống thực qua Move ở 3 và 5 m/s; không bị kẹt/rơi.

## Player và ownership
Giữ Player prefab/controller/Input Actions nguyên byte.
PlayerSpawn tại (−23,.05,−4), yaw=120° nhìn về quầy lễ tân; PlayerSpawn_101 là alias con tại local zero.
Một Player, một PlayerCamera, một AudioListener đang hoạt động.
Hình học Prompt 01 được giữ, tắt tại DebugRoot/Prompt01Prototype_Archived.
Các root nền tảng được giữ nguyên. Hospital là nhánh dựng tự động dưới EnvironmentRoot; marker thuộc GameplayRoot/{ItemMarkers,PuzzleMarkers,NarrativeMarkers,MonsterMarkers,CheckpointMarkers}/Prompt02Generated.

## Tọa độ marker thực tế
32 marker có hình sphere không collider và 1 alias PlayerSpawn_101. Màu vàng: vật phẩm/narrative; cyan: puzzle; đỏ: danger/patrol; xanh: spawn/safe/exit.
Tất cả chỉ là vị trí, chưa có pickup, trigger, puzzle, checkpoint hoặc AI component.

| Marker | X | Y | Z |
|---|---:|---:|---:|
| FlashlightPickup_101 | -18 | 1.55 | -9 |
| SecurityKeycard_102 | -6 | 1.05 | 8 |
| Fuse01_103 | 6 | 1 | 9 |
| Fuse02_104 | 15 | 1 | 9 |
| EscapeKey_205 | 23 | 5 | 12 |
| Generator_104 | 19 | 1.9 | 9 |
| FuseBox_104 | 22.3 | 1.4 | 5 |
| KeycardLock_104 | 19.2 | 1.4 | 2.42 |
| Keypad_203 | 1.4 | 5.4 | 4.5 |
| ControlConsole_204 | 15.5 | 5.3 | 12 |
| IsolationUnlock_204 | 19.3 | 5.4 | 9 |
| FuturePuzzleLockedDoor_204 | 16.7 | 5.4 | 2.4 |
| FutureIsolationLockedDoor_205 | 26.7 | 5.4 | 2.4 |
| IntroductoryNote_101 | -16 | 1.5 | -6 |
| SecurityNotice_102 | -3 | 1.4 | 11 |
| MaintenanceNote_103 | 6 | 1.15 | 10.5 |
| NarrativeNote_105 | 27.2 | 1 | -10.7 |
| PatientRecord_201 | -15.5 | 5.1 | 12.5 |
| KeypadClue_201 | -12 | 5.4 | 12.8 |
| ResearchNote_203 | 8.5 | 5.15 | 10 |
| AudioLog_204 | 13.5 | 5.25 | 12 |
| Photograph017_205 | 28 | 5.4 | 15.4 |
| MonsterReveal_202 | -5.5 | 4.15 | 4.5 |
| HorrorEvent105 | 27 | 0.15 | -5 |
| FinalChaseTrigger_205 | 25.5 | 4.15 | 4.5 |
| Patrol_01 | -16 | 4.15 | 0 |
| Patrol_02 | -4 | 4.15 | 0 |
| Patrol_03 | 9 | 4.15 | 0 |
| Patrol_04 | 24 | 4.15 | 0 |
| Checkpoint_Reception_101 | -23 | 0.15 | -4 |
| Checkpoint_StairFloor2 | 5 | 4.15 | -1 |
| FinalExit_101 | -25.55 | 1 | 0 |
| PlayerSpawn_101 | -23 | .05 | -4 |

## Dựng lại và bảo vệ dữ liệu
Từ Prompt 02.1, Build() là in-place refinement của Hospital đã được review, không xóa Hospital/marker và không tạo scene lại từ đầu.
Menu: The Last Shift/Architecture/Refine Hospital 02.1. Menu Rebuild Hospital Prompt 02 cũ gọi cùng hành vi bảo toàn này.
Điều kiện: đúng project/scene, dừng Play, scene sạch; thiếu ownership marker hoặc Hospital sẽ dừng.
Nguồn chia thành HospitalGreyboxBuilder.cs và HospitalGreyboxBuilder.Architecture.cs; views/gizmos/capture ở HospitalArchitectureViews.cs. Không auto-run trên domain reload.
Giữ 513 GlobalObjectId ban đầu, marker names/coordinates/parent groups/activation và mọi object ngoài nhánh sở hữu.
Bản sao trước pass 02.1: Documentation/Validation/Prompt02_1/Backup/HospitalLevel_Pre02_1.unity, GUID riêng, không đăng ký build.
Scene Visibility cutaway: Cutaway Floor 01 / Cutaway Floor 02 / Restore Cutaway. Không SetActive hoặc đổi collider. Toggle Developer Markers chỉ điều khiển Gizmos Editor.
Runtime marker graphics Renderer.enabled=false, các marker GameObjects vẫn active. Những script gameplay sau này gắn vào marker Transform không bị ngừng hoạt động.
Giữ thay đổi thủ công ngoài các module refinement; chỉnh generator trước khi áp dụng lại các module do nó sở hữu.

## Xác minh và giới hạn
Prompt 02 lịch sử: 22/22 EditMode đạt; collision traversal 48 điểm ở 3 và 5 m/s; NavMesh tạm 11/11 tuyến PathComplete.
NavMesh bake audit dùng agent radius=.3, height=1.8, climb=.25, slope=45, voxel=.08; dữ liệu tạm được gỡ ngay, chưa lưu NavMesh asset hay enemy.
Không suy ra tương thích mọi kích thước The Watcher trong tương lai. Cần bake/test lại khi chốt agent, door state và đồ đạc.
Mã kiểm tra dẫn player bằng CharacterController.Move; không mô phỏng keyboard/mouse. Manual FPS Prompt 01 được người dùng xác nhận; vẫn khuyến nghị manual smoke cho cảm giác không gian.
Chưa làm final horror lighting, texture, âm thanh, logic khóa, inventory, puzzle, AI, chase hoặc ending. Trần/mái prototype được bổ sung tại Prompt 02.1.

## Bổ sung kiến trúc Prompt 02.1
Tọa độ phòng/cửa/floor/cầu thang/spawn/marker trong các bảng trên giữ nguyên.
- Floor01_Ceilings / Floor02_Ceilings trực tiếp dưới Hospital. Phòng và corridor có bottom Y=3.5/7.5, thickness .1 m; service alcove cũng được che.
- Cầu thang chỉ có ceiling cao Y=7.5. Không slab/ceiling thấp Y=3.5/4 phủ void X=−1…7, Z=−15…−2.5.
- Roof 7 panel: MainNorth X=−20.25…30.25, Z=2.5…16.25; MainCorridor X=−20.25…30.25, Z=−2.75…2.5; stair roof X=−1.15…7.15, Z=−15.15…−2.75. Bottom Y=7.65, thickness .1.
- Service roof west X=−10.15…−3.85 và east X=9.85…16.15; Z=−6.15…−2.75, bottom Y=7.65.
- Reception roof X=−26.2…−12, Z=−15.2…7.15; OldWard roof X=23.85…30.2, Z=−12.15…−2.5, bottom Y=3.62.
- Foundation X=−28.4…30.5, Z=−15.4…16.5, bottom Y=−.5, top Y=−.25 khớp slab tầng một.
- Rear façade north tại Z=16.15, east X=30.15, west rear X=−20.15; giữ offsets cũ, không đổi boundaries của gameplay rooms.
- Façade pilaster/grid X=−20,−10,0,10,20,30. Cột/footing cũ chỉ tắt Renderer, collider/ID giữ nguyên ngoài tuyến validated.
- Canopy cửa tây center (−27.05,3.15,0), size (2.5,.18,4.4); cửa kính giả đang mở và không đổi FinalExit_101.
- Counter body H=1.05, top Y=1.13; staff work surface top .81.
- Benches chuyển tới X/Z=(−21,−5.4) và (−17.4,−3.4); chỉ furniture thay đổi, marker/spawn giữ nguyên.
- Giường frame 1.12 × 2.25 m, mattress 1.05 × 2.12; operating table .8 × 2.1 m, H=.9; restraint 205 nằm trên mattress.
- Room signs thường plate 1.15 × .36 m tại Y=floor+2.88; developer floor/marker text không render gameplay.
- 778 GameObjects, 344 collider tổng / 337 hoạt động, 22 material, 10 lights; không đo FPS/draw calls.
- Final 38/38 EditMode, real CharacterController 48 điểm ở 3 và 5 m/s, NavMesh tạm 16/16 PathComplete, bao gồm patrol loop và Room205→Reception.
- Xem PROMPT_02_1_REPORT.md cho proof, menu cutaway, backup/rollback và manual QA. Không physical keyboard/mouse simulation hoặc Windows build trong pass này.
