# PROMPT 06C-R — Darker Horror, Item Hiding & Prop Density
Ngày19/10/2026 (Asia/Bangkok). **PASS trong scope06C-R**; không thay trạng thái final-art06B thành hoàn tất.
Unity6000.5.6f1 / URP; HospitalLevel. Checkpoint scene, art mesh và43source/test cũ ở Validation/Prompt06C_R/Backup.

## Ánh sáng
Giữ18circuits/21Light, POWER_RESTORED và các room/task lights. Không đổi ambient toàn cục, flashlight, UI, shadows hoặc thêm đèn. Bảy nguồn corridor hiện hữu chuyển Point→Spot hướng xuống, outer116°/inner78°, giữ vị trí/range; emission corridor giảm thêm0.5 lần. Range tầng1:6.8/7.2/6.8m; tầng2:7/6.2/6.8/6.4m.
|Nguồn|Emergency trước→sau|Powered trước→sau|
|---|---|---|
|Corridor1_0|0.47→0.23|1.35→0.78|
|Corridor1_1|0.50→0.26|1.45→0.92|
|Corridor1_2|0.47→0.23|1.35→0.78|
|Corridor2_0|0.43→0.20|1.28→0.78|
|Corridor2_1|0.35→0.16|1.05→0.65|
|Corridor2_2|0.42→0.21|1.22→0.84|
|Corridor2_3|0.37→0.17|1.10→0.67|

Reception0.95/1.65 thay1.15/2.1; staircase giữ2/2.202/205 và các bề mặt tương tác thiết yếu giữ nguyên đèn riêng.
Để giảm nền sáng đều mà không hạ ambient toàn bệnh viện,41renderer bề mặt corridor dùng4material clone dùng chung với occlusion map cục bộ (64², kênhG khoảng0.21–0.27). Đây là chỉnh đáp ứng indirect light của material, không phải AO bake vật lý. Materials phòng không bị ghi đè.

So ảnh06C cùng góc và vùng x8–92%,y18–88%: độ sáng trung bình có trọng số trên sRGB giảm **45.55% tầng1 /56.41% tầng2**. Linear luminance giảm63.46%/75.38%. Đây là proxy ảnh, không phải phép đo cảm nhận/calibration; xem LuminanceComparison.json. Biển cửa/giao lộ và bậc cầu thang vẫn nhận diện được; Watcher thấy silhouette khoảng7m trong ảnh QA, reveal202 vẫn rõ.

## Chập chờn nhẹ
Một CorridorLightInstability trên LightingRoot, bốn nguồn:Corridor1_2;Corridor2_0/1/3. LateUpdate chỉ nhân cường độ trong0.78–1.0, noise chậm không đồng bộ, không bật/tắt hay strobe. Không thêm âm thanh giả.
Component quan sát lần ghi cường độ mới của LightingStateController và lấy lại baseline, tránh nhân lũy tiến gây tối dần; disable trả steady state. Không gắn vào202/203/205 nên không tranh quyền với cue lights. Retry tạo owner mới; dữ liệu runtime không giữ qua reload.

## Vật phẩm và chỗ giấu
Giữ ID, logic, pickup roots và collider/hit volume cũ; thay visual mesh/scale/offset và đồ đạc bao quanh. Hit volume rộng hơn visual để dễ thao tác. Không có drawer-opening mechanic.
|Vật phẩm|Visual mới / vị trí hiển thị gần đúng|
|---|---|
|Flashlight101|Thân trụ/head/lens, dài khoảng25cm; ô pigeonhole mở trên quầy tại(-18,1.55,-8.91), giấy che một phần. Không hạ mốc tương tác xuống drawer dưới quầy.|
|Security keycard102|86×54mm, dày3mm; mép trước khay giấy/CCTV tại(-6,1.05,7.945), cạnh hồ sơ.|
|Fuse01|Cartridge khoảng12×4cm; trong bin hồ sơ mở trên kệ tại(6,1,8.945).|
|Fuse02|Cartridge khoảng12×4cm; trong hộp dụng cụ mở tại(15,1,8.945), cạnh dụng cụ.|

Chọn thêm ngăn chứa quanh vị trí đã duyệt thay vì chuyển root sang góc phòng mới: giữ toàn bộ186test cũ và collider/interaction preservation, vẫn giảm độ lộ nhờ tỷ lệ đúng và clutter. Thành ô101 đã quay về phía sau để nhìn rõ đèn pin, không che kín bằng geometry.

## Props theo phòng
284chi tiết mesh gộp thêm, không phải284GameObjects.
-101:ô mở, giấy/khay, cốc, vật dụng chờ;102:khay card/hồ sơ/CCTV, folders và utility clutter.
-103:thùng hồ sơ, bundles/nhãn trên các kệ, bin fuse;104:hộp dụng cụ mở, tools/cables, maintenance crates.
-105/201:bedside stands, cốc, chai và giấy;202:vials/trays và tool silhouettes trên cart.
-203:vials, giấy nghiên cứu và workstation support;204:giấy, cốc/khay console;205:đồ monitoring/ECHO và medical support.
Art mesh tăng33.969→43.625vertices,35.730→42.718triangles; vẫn7submeshes/shared materials. Tổng998objects/705renderers giữ nguyên, không thêm collider/Rigidbody. Không đổi geometry, doors/swing, AI hoặc baked NavMesh. Decoration có thể đi xuyên nếu áp sát; không nhận đây là collision-complete hero props.

## Kiểm chứng thực hiện
-**194/194 EditMode PASS**,0fail/skip,22.433148s:186test cũ+8test mới về giới hạn/tốc độ flicker, không tích lũy dimming, power reset, approved sources và physical visual bounds.43source/test cũ giữ nguyên byte. Một assertion mới ban đầu giả định callback disable tự chạy trong EditMode; đã sửa fixture gọi đúng callback. Một job0test bị orphan domain reload đã clear, không tính PASS.
-**114focused checks PASS**: bốn pickup qua PlayerInteraction raycast; fuse panel/buttons và generator khôi phục điện;18circuits đúng hai trạng thái; reveal202; keypad1408 và console204→205; ba cues kết thúc một lần và khôi phục đúng lighting; note105/record201/photo205 qua raycast→Inspect; escape key và main exit. Cửa exit được chờ motor hoàn tất rồi mới kiểm tra ExitReady.
-**13Retry/flicker checks PASS**: nút Retry thực sự reload HospitalLevel; chỉ một owner/four sources, inventory và cues reset,21Lights/1Camera/1Watcher. Lấy hơn20mẫu frame thật mỗi nguồn trong3s; ratio dao động khoảng0.876–0.996 trong phiên mẫu, luôn trong bounds. Xem FlickerLiveSamples.csv.
-Ảnh/interaction probe dùng pose QA, đặt player theo phòng, gọi reveal API hiện hữu và kiểm soát AI/Warp để nhìn art. Không nhận là native full-route hay Chase replay. Các route110/behavior45 trước06C-R không được tuyên bố chạy lại.
-Scene validator0issue/0missing script/0broken prefab. Console cuối0error,1warning MCP WebSocket transport sau Stop; không phải gameplay error, truy vấn vẫn hoạt động. Không chủ động Clear Console.
-Scene saved/clean,Play stopped. Sau lượt194tests chỉ sửa mặt mở của decoration101, không đổi gameplay/collider hoặc runtime source; focused interaction/Retry và validator kiểm tra trên art cuối.

## Ảnh và nguồn
Đủ7tên yêu cầu ở Validation/Prompt06C_R/:01Reception,02Floor01,03Floor02,04Item101/102,05Item103/104,06Operating202,07Isolation205.
04/05 là hai cặp ảnh GameView thật ghép trái/phải, giữ Item101_Raw…Item104_Raw nguyên bản để đối chiếu; không reference/AI image. Có ảnh bổ sung BeforePower_Corridor,WatcherCorridor_Visibility,Staircase_Visibility.
FocusedProbe.cs.txt/RetryFlickerProbe.cs.txt lưu cách kiểm tra. HospitalPolish06CR.cs chỉ authoring thủ công; không rebuild bệnh viện hoặc auto-run. RebuildDecoration chỉ tái tạo phần trang trí06C-R từ art mesh checkpoint, không gọi hospital builder.

## Giới hạn /07A
Có thể tiếp tục07A trên nền hiện tại. Cần người chơi duyệt thời gian tìm vật phẩm và độ tối trên màn hình đích; chưa đo FPS/GPU/build Windows hoặc kiểm tra input vật lý. Không có chase-route replay mới. Art procedural vẫn có chi tiết dạng khối; final-art06B/14audio clips/ảnh Minh còn pending. Không nhận release-ready.
