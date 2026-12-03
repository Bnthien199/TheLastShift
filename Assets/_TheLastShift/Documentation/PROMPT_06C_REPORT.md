# PROMPT 06C — DARK CORRIDORS & HORROR LIGHTING POLISH
Ngày19/10/2026 (Asia/Bangkok). **PASS trong scope06C.**
Unity6000.5.6f1 / URP, project TheLastShift, HospitalLevel.

## Thay đổi có giới hạn
Chỉ sửa7Light hành lang và serialized configuration của LightingStateController trong HospitalLevel. Không sửa source gameplay, tests, prefab, geometry/markers, NavMesh, ambient, UI, flashlight, audio hoặc HospitalHorrorEvents. Không thêm đèn/objects/renderer/shadows/effects/packages.
Giữ18circuits,21Lights,998objects,705renderers. SceneDelta.txt:2717serialized documents giữ nguyên số lượng, chỉ8documents thay đổi (7Light+LightingStateController); không Transform/geometry/gameplay component khác thay đổi.
Checkpoint: Validation/Prompt06C/Backup/HospitalLevel_Pre06C.unity, LightingController.json và các file liên quan. Khôi phục scene checkpoint để rollback.

## Giá trị chính xác
| Light | Emergency trước→sau | Powered trước→sau | Range trước→sau (m) |
|---|---|---|---|
| Corridor1_0 |0.62→0.47|1.85→1.35|8→6.8|
| Corridor1_1 |0.62→0.50|1.85→1.45|8→7.2|
| Corridor1_2 |0.62→0.47|1.85→1.35|8→6.8|
| Corridor2_0 |0.62→0.43|1.85→1.28|8→7.0|
| Corridor2_1 |0.62→0.35|1.85→1.05|8→6.2|
| Corridor2_2 |0.62→0.42|1.85→1.22|8→6.8|
| Corridor2_3 |0.62→0.37|1.85→1.10|8→6.4|

Powered intensity tầng1 giảm22–27%, tầng2 giảm31–43%; đây là tỷ lệ cường độ Light, không phải phép đo độ sáng pixel hoặc cam kết toàn ảnh tối đúng tỷ lệ đó. EmissionColor của diffuser hành lang nhân0.75 ở tầng1,0.65 ở tầng2. Tất cả vẫn Point, vị trí/rotation không đổi; không giả định xoay Point tạo hướng chiếu.
Range ngắn hơn và mức sáng khác nhau tạo khoảng tối rõ hơn. Halo distant fixtures giảm; halo gần trần vẫn có vì nguồn Point/shadowless. Không thử hệ Spot mới để giữ scope/chi phí.

Reception giữ1.15/2.1,range14; Stairwell giữ2/2,range12. Đèn các phòng và bề mặt pickup, fuse/generator, keypad/console/key không chỉnh.202 giữ0.6/2.8,range7;205 giữ0.7/1.4,range6.5.

## Kiểm chứng đã thực hiện
- **186/186 EditMode PASS**,0fail/skip,19.6166638s, một lượt full suite; gồm EnvironmentFoundationTests/HospitalPresentationTests về power và horror restore. Giữ nguyên186tests. EditModeResults.json lưu tên/trạng thái đầy đủ.
- FocusedValidation.txt **RESULT PASS**: cả18circuits đúng emergency rồi powered qua POWER_RESTORED; staircase vẫn2; cue202/203/205 mỗi cue một lần và hết hiệu ứng trả cả18đèn về cấu hình powered. Không sửa timing/conditions.
- Keypad203 thực sự mở Puzzle bằng PlayerInteraction.TryInteract/raycast, đóng overlay bình thường. Không đổi UI alpha hoặc flashlight.
- Duyệt5ảnh: trước điện tối hơn nhưng biển102/103 và giao lộ vẫn đọc được; sau điện sáng hơn mà còn khoảng tối; tầng2 có falloff và chênh mức đèn; bậc/lan can cầu thang rõ; silhouette Watcher nhận ra ở khoảng7m khi không bật flashlight.202 giữ theatrical room light, activation hiện hữu thành công.
- Probe dùng pose QA, trực tiếp đặt POWER_RESTORED/ISOLATION_UNLOCKED, gọi activation/evaluate cue và dừng AI để chụp. Đây là kiểm tra ánh sáng/accessibility có kiểm soát, không phải replay critical path hay Chase thực. Không chạy lại110route/45behavior/27Retry; các kết quả06B chỉ là lịch sử.
- Console runtime và ngay sau Stop:0error/0warning; scene validator0issue/0missing script/0broken prefab. Không chủ động Clear Console. Saved/clean,Play stopped.

## Ảnh Game View
Validation/Prompt06C/:
1.01_Floor01_BeforePower.png
2.02_Floor01_AfterPower.png
3.03_Floor02_AfterPower.png
4.04_Staircase.png
5.05_Watcher_Visibility.png

Hai ảnh tầng1 cùng pose(-10,0.03,0), tầng2(-17,4.03,0), tương ứng ảnh06B khi khả thi. Chụp bằng ScreenCapture trong GameView thật, tách frame chụp và đổi pose để tránh ảnh sai trạng thái. FocusedProbe.cs.txt lưu phương pháp; không ảnh ngoài/reference.

## Còn lại / 07A
Chưa đo FPS/GPU hoặc build Windows; bóng tiếp xúc/halo gần fixture còn hạn chế. Ambient giữ nguyên nên có giới hạn mức đen và tỷ lệ giảm trên ảnh. Cần duyệt trên màn hình đích; không nhận mức tối là phép đo quang học.
Không thay đổi trạng thái PARTIAL của final-art06B hoặc14audio clips pending. Nền ánh sáng/power/events đủ sẵn sàng07A trong scope hiện tại; chưa release-ready.
