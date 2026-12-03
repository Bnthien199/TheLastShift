# THE LAST SHIFT — PROMPT 06A

Ngày hoàn tất: 19/10/2026 — Asia/Bangkok.
Trạng thái: **PASS trong phạm vi 06A**.
Âm thanh: **AUDIO SYSTEM READY / CONTENT PENDING**. Không có audio clip trong Assets; chưa có ambience hoặc hiệu ứng âm thanh hoàn thiện để nghe.

## 1. Audit và checkpoint
Unity 6000.5.6f1, URP 17.5.0; scene HospitalLevel. Đã đọc PROJECT_STATUS, 05B, 05A, 04B; đối chiếu scene, progression, cửa, flashlight, AI, UI, pipeline và asset audio.
Trước sửa: 997 GameObjects, 705 renderers, 12 Lights, 0 AudioSources, 1 Camera/AudioListener/EventSystem, 2 Canvas, 0 scene Volume và 0 AudioClip. Ambient Flat (0.58,0.60,0.62), directional intensity 1.3; đèn corridor 2.1, Reception/Stairwell 3.3.
Checkpoint tại Validation/Prompt06A/Backup: scene, manifest 997 objects, source/test/prefab trước sửa, PROJECT_STATUS và PC_RPAsset. Không dựng lại map hoặc chạy HospitalGreyboxBuilder.

## 2. Lighting
Giữ hierarchy và các đối tượng hiện hữu. LightingRoot chứa một LightingStateController; InspectionLighting và các diffuser phòng được tái sử dụng. Không thêm GameObject/renderer.
18 circuit: 7 corridor, Reception, Stairwell và 9 phòng 102–105/201–205. Mỗi circuit lưu mức emergency/powered; ánh sáng chuyển ngay, không flicker.
- Corridor: 0.62 → 1.85, range 8 m.
- Reception: 1.15 → 2.1, range 14 m.
- Stairwell: 2 → 2, range 12 m; giữ ánh sáng an toàn.
- 102/105/201/203/204: 0.48 → 1.65.
- 103: 0.8 → 1.85 để giữ fuse dễ tìm.
- 104: 0.72 → 2.4, màu trung tính lạnh; giữ fuse/generator targets.
- 202: 0.6 → 2.8, focal point lạnh, range 7 m.
- 205: 0.7 → 1.4, sắc đỏ trầm; không nhấp nháy.
Các room point lights dùng diffuser sẵn có, range 7.5 m trừ 202. Diffuser emission điều chỉnh bằng MaterialPropertyBlock, dùng chung material hiện hữu. Không thay Watcher visual hoặc thêm nội dung 06B.

## 3. Điện
Controller đọc chính GameProgressionManager.PowerRestored và FlagChanged; không tạo cờ mới. OnEnable đọc lại trạng thái hiện tại, hỗ trợ manager đã có điện; OnDisable tháo event.
17 circuit tăng sáng, cầu thang ổn định. PowerIndicator của GeneratorController vẫn do code gốc quản lý.
Không sửa GeneratorController, fuse installation, điều kiện cửa hoặc critical path. Trước điện vẫn lấy được đèn pin, thẻ và hai cầu chì.

## 4. URP và atmosphere
Ambient Flat đổi thành (0.18,0.215,0.24); directional giảm 1.3 → 0.035, màu xanh xám lạnh. Tắt shadow của directional yếu để tránh chi phí không cần thiết.
Không thêm fog, scene Volume, rendering package hoặc full-screen effect; không đổi PC_RPAsset/quality settings. Pipeline hiện hữu bật SRP Batcher, additional lights per object 4. Không nhận đây là lighting bake hoặc final art pass.

## 5. Audio foundation và clip còn thiếu
Một EnvironmentAudioController trên LightingRoot, 15 AudioSources tham chiếu trực tiếp; không thêm Listener hoặc tìm đối tượng mỗi frame.
Hospital ambience dùng source 2D. Bốn zone bounds không collider: Floor01, Floor02, Engineering, Room202. Zone phòng ưu tiên cao hơn tầng; volume fade mặc định 0.25/giây, nguồn không có clip dừng an toàn. Khi có nội dung, global ambience có thể chạy cùng zone đang chọn; crossfade có thể chồng hai zone trong thời gian chuyển tiếp.
Zone loop source spatial, logarithmic rolloff, min 2/max 15 m; one-shot local min 1/max 12 m; doppler 0, playOnAwake=false.
Slots còn thiếu, cần file có quyền sử dụng rõ ràng: hospital ambience; bốn zone loops; generator start; door open/close; fuse install; keypad success/failure; Watcher Alert/Chase; Game Over. Tổng 14 clip slots chưa gán. Không tải asset ngoài, không dùng âm tổng hợp để giả nội dung hoàn thiện.

## 6. Event hooks
Generator start theo POWER_RESTORED; fuse theo Changed; sáu cửa theo Opening/Closing; keypad success theo KEYPAD_SOLVED, failure theo nút Confirm hiện hữu sau handler puzzle; Watcher Alert/Chase/Caught theo StateChanged.
Hooks chỉ quan sát, không sửa gameplay. Keypad failure hook phục vụ luồng Confirm UI; không thêm event vào TrySubmit. Clip null im lặng, không warning lặp. Event subscriptions tháo khi component tắt/scene reload. Không có global event framework hoặc AudioMixer mới.

## 7. Flashlight và UI
Giữ nguyên Player prefab, FlashlightController, intensity 3/range 18/spot angle 55, ownership và input bindings. Không battery. Overlay giữ tia đang bật nhưng chặn thao tác F như thiết kế cũ.
Không sửa Inventory/Inspect/Puzzle/GameOver layout, màu hoặc Canvas; không tạo Camera/EventSystem. Ảnh UI bổ sung và kết quả Play ghi trong Validation.

## 8. Performance và bảo toàn
Cuối: 997 GameObjects, 705 renderers, 21 Lights (+9 room lights), 15 AudioSources, 1 Camera/Listener/EventSystem, 2 Canvas; không thêm mesh/material asset/texture. Không light nào có realtime shadows trong cấu hình 06A, flashlight giữ cấu hình cũ.
18 environmental circuit, 1 directional, 1 flashlight và 1 generator indicator; đèn đều range giới hạn và phần lớn không có nguồn audio đang phát.
Đối chiếu manifest: **997/997 object giữ identity, tên, vị trí, rotation, scale và activation**. NavMesh giữ 349 vertices/153 triangles; 6 DoorController/1 Watcher, không missing script. PC_RPAsset giữ nguyên SHA256.
43 source/test/prefab baseline được đối chiếu SHA256 và giữ nguyên byte, gồm AI, NavMesh logic, player, puzzle, cửa và toàn bộ test cũ. Không hạ ngân sách 1.000 objects hoặc xóa/giảm test.
Chưa đo FPS/GPU frame time hay Windows build; các con số trên là scene counts, không phải benchmark.

## 9. EditMode
**171/171 PASS**, 0 fail/skip: 154 baseline +17 case mới EnvironmentFoundationTests. Kết quả đầy đủ: EditModeResults.json.
Kiểm tra initialization, power event/already powered/idempotence, emergency/stair light, circuit uniqueness, audio null safety/zone priority, single Listener/Camera/EventSystem, source startup, references và object/renderer/shadow budgets.
Lượt test cũ bị gián đoạn không được tính PASS. Khi tiếp tục, kết nối MCP của chat chưa sẵn sàng; đã dùng giao thức MCP cục bộ với chính server để chạy test. Một lần thử CLI không chạy vì Editor đã giữ project; không có test result nào được suy diễn từ lần thử đó.

## 10. Play Mode
**110/110 bước full critical path PASS, 119.6548 giây** trong LiveCriticalPath.txt: lấy flashlight/thẻ/fuses trước điện; kiểm tra ownership/Inventory gate; lắp fuse/chạy generator và xác minh cả 18 circuit; đi thang, đọc201, reveal202, Chase, chạy xuống thang, Search/Patrol; quay lên keypad1408/204/205/key/exit. AI và door motor chạy liên tục; lượt này không item/flag injection hoặc Warp actor.
**45 behavior checks PASS** trong PlayModeBehavior.txt: trigger thực, pursue/repath/memory, 8 waypoint chạy thoát qua thang, Search/reacquire, Caught terminal và Game Over. Probe riêng này có setup QA qua APIs, pose và một same-floor Warp để cô lập tình huống; không đồng nhất với full route.
**26 Retry/Input/Menu checks PASS** trong PlayModeRetryAndInput.txt: input ảo bị chặn trong GameOver, Retry double-click chỉ một reload, reset inventory/documents/fuses/flags/doors/AI, và 3 kiểm tra 06A bổ sung: emergency lights trở lại, audio state mới, đúng 15 sources/1 Listener và clip trống vẫn im lặng. Nút Menu tải MainMenu thật.
Đây là điều khiển QA bằng CharacterController.Move, raycast APIs và UI button callbacks trong player loop thật; không nhận là bàn phím/chuột vật lý.
Hai lượt đầu của đường bổ sung tới flashlight bị ghế chờ/queue post hiện hữu chặn; đã lưu InitialReceptionRoute.txt và InitialQueueRoute.txt, sửa tuyến QA đi quanh vật cản, không di chuyển/xóa chúng. Chỉ lượt hoàn tất mới được tính PASS.

## 11. Console
Các lần đọc Console sau EditMode, full route, behavior và Retry trả **0 error/warning entry**. Lần đọc cuối sau Stop/refresh có **1 warning của MCP transport**: `[WebSocket] Unexpected receive error: WebSocket is not initialised`; các truy vấn tiếp theo vẫn thành công. Không có critical compile/gameplay error quan sát được. Validator cuối: 0 issue, 0 missing script/broken prefab. Kết thúc Play stopped, HospitalLevel saved/clean.
Không clear Console để che lỗi. Cảnh báo transport nếu có được phân biệt với compile/gameplay errors.

## 12. Ảnh thật
Validation/Prompt06A:
1. 01_Reception_BeforePower.png
2. 02_Engineering_BeforePower.png
3. 03_Engineering_AfterPower.png
4. 04_Floor01_Corridor.png
5. 05_Floor02_Corridor.png
6. 06_OperatingTheater202.png
7. 07_Isolation205.png
8. 08_FlashlightOn.png

Ảnh từ Unity Game View, không concept render. Các góc trưng bày dùng pose camera/player QA; riêng lượt full route không teleport/Warp hoặc thêm item/cờ. 02 và 03 chụp cùng pose để so trước/sau máy phát. Ảnh bổ sung có overlay đã xem: 09_Inventory.png/09_Inventory_GameView.png, 10_Inspect_GameView.png, 11_Fuse_GameView.png, 12_Keypad_GameView.png, 13_GameOver_GameView.png. Bản 08 cuối dùng camera nhìn tường gần để thấy beam rõ; không chỉnh thông số đèn pin. Capture camera-rendered không chứa ScreenSpaceOverlay được thay bằng ScreenCapture Game View cho ảnh UI; không dùng ảnh world-only để chứng minh UI.
Dừng Play sau kiểm thử, khôi phục authoring scene và trạng thái emergency ban đầu.

## 13. Files
Mới: Scripts/Environment/LightingStateController.cs; Scripts/Environment/EnvironmentAudioController.cs; Tests/EditMode/EnvironmentFoundationTests.cs; báo cáo này; Validation/Prompt06A (checkpoint, kết quả, probe source và screenshots), cùng .meta.
Sửa: Scenes/HospitalLevel.unity (light/audio components và serialized bindings, RenderSettings); PROJECT_STATUS.md. Tái sử dụng LightDiffuser material vốn đã hỗ trợ emission.
Không sửa Player/Watcher prefab asset, gameplay scripts, Input Actions, DoorAccessCondition, NavMesh data/profile, architecture hoặc marker transforms.

## 14. Giới hạn và manual acceptance
Chưa có clip nên chưa kiểm chứng chất lượng nghe, cân âm, loop seam hoặc spatial cảm nhận. Cần gán nội dung có license rồi nghe trên tai nghe/loa thật.
Shadowless practical lights giữ chi phí thấp nhưng có thể rò sáng qua tường và thiếu contact shadows. Mô hình/material còn greybox; không nhận là art hoàn thiện.
Manual QA: chơi trước điện ở Reception/102/103/104; tìm flashlight/fuses không kẹt; quan sát đổi sáng khi chạy generator; thử F/Tab/Inspect/Puzzle; đi thang không flashlight; vào202 và chạy thoát; đọc201, keypad1408, console204, key205, exit; thử GameOver/Retry/Menu; xem độ sáng/contrast ở màn hình thực và nhiều độ phân giải. Nghe lại tất cả zone/events sau khi có clip.
Không nhận đã test physical keyboard/focus, bản Windows hoặc hiệu năng laptop thực tế.

## 15. Readiness 06B
Sẵn sàng tiếp tục 06B trên nền lighting/power/audio đã kiểm chứng. Audio content vẫn pending; cần bổ sung clip có license và nghe cân âm. Chưa release-ready, chưa Windows/performance QA.
06B chưa được triển khai trong pass này. Giữ nguyên placeholder photo, Watcher prototype và reveal trigger; không thêm horror event hoặc thay ending.
