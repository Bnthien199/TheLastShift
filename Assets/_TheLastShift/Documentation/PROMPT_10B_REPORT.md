# PROMPT 10B — CẦU THANG, NGUỒN ĐIỆN VÀ VISUAL TẦNG 3
24/10/2026. **PARTIAL.** Đã thực hiện ưu tiên cầu thang/nguồn điện và chi tiết kiến trúc; chưa hoàn tất nội thất y tế 303/302/304. **VISUAL ACCEPTANCE chờ người dùng**, không suy ra ART QUALITY PASS từ test.

## Cầu thang 02–03
- Thay phần nhìn của 20 bậc blockout bằng hai mesh flight riêng có mặt bậc, cổ bậc, mặt dưới nghiêng, má bên và nẹp chống trượt. UV theo đơn vị mét; không ghép cả tầng thành một mesh.
- Hai guard dạng tấm đặc cũ ngừng render; thay bằng tay vịn ống có thanh giữa và trụ. Giữ nguyên collider guard, toàn bộ bậc/landing, root transform và cao độ.
- Dùng concrete PBR cho bậc/soffit/landing và metal chia sẻ cho lan can. Có đèn gắn tường, đèn hắt dưới vế thang, biển chỉ hướng.
- Không tạo lối đi giả dưới các volume collider cũ. Những collider này vẫn là hàng rào an toàn; không đổi kết nối cầu thang.

## Nguồn điện và ánh sáng
- Không sửa LightingStateController hoặc generator code. Append 12 circuit vào controller hiện có: 3 cho lõi thang, 4 corridor, 1 phòng 301, 1 phòng 302, 2 phòng 303, 1 phòng 304. Tổng 18→30 circuits.
- Dùng đúng GameProgressionManager.PowerRestored. OFF: đèn phòng mới intensity=0, đèn emergency thang/corridor 0,015–0,025. ON: thang 12, đèn hắt 8, corridor/301/302 10, phòng 303 12, phòng 304 7,5. Đây là Unity intensity, không quy đổi thành lux đo thực tế.
- Không đổi 18 circuit hoặc 21 Light gốc. URP đã bật light layers từ trước; không đổi pipeline asset. Đèn mới chỉ dùng mask=2; renderer tầng 3 dùng mask=3 để vẫn nhận flashlight/đèn cũ. Renderer tầng 1/2 không có bit 2, nên không nhận đèn mới.
- 12 đèn mới đều Spot, không shadow; cone rộng cho mảng sàn/tường, riêng đèn hắt theo soffit. Diffuser emission dùng cơ chế MaterialPropertyBlock sẵn có của controller.

## Từng khu vực
- **Corridor03:** fixture có thân, hai tube và lồng bảo vệ; thanh treo nối trần, đường ống có giá treo và grilles thông gió. Có UV/material tường/sàn và bảng tên tĩnh. Không có cart hoặc utility cabinet chi tiết mới.
- **301:** thay đảo blockout bằng **một** Metal Office Desk đã có license từ 09B. Fit collider của riêng placeholder bàn theo mesh thật; không thay collider cầu thang hoặc interaction anchor. Không xếp dãy bàn lặp. Chưa có computer/lab apparatus thật.
- **302:** cập nhật ánh sáng/sàn và giữ ô quan sát; console vẫn blockout, chưa có monitor hoặc seating chi tiết.
- **303:** hai đèn, sàn PBR và bảng tên; giữ nguyên Subject017RevealPoint_303 và khoảng đi quanh bệ. **Containment equipment/experiment bed/monitor vẫn chưa có model phù hợp; không gọi phòng này là showcase hoàn chỉnh.**
- **304:** cập nhật ánh sáng/sàn/bảng tên. Hai khối lưu trữ cũ vẫn blockout, chưa thay bằng shelves/cabinets chi tiết.
- Bảy bảng tên được bake thành mesh glyph + atlas tĩnh từ font Unity, giữ nội dung/vị trí và depth-test. Khắc phục chữ phụ thuộc atlas font động bị mất sau reload; không thêm runtime text script hay đổi font/UI ở tầng cũ.

## Asset, PBR và giấy phép
- Tải thật 4 map 1K Concrete Floor Worn 001: albedo, normal GL, roughness, AO; tổng 536.641 byte. Tác giả Dimitrios Savva và Rico Cilliers; [nguồn chính thức](https://polyhaven.com/a/concrete_floor_worn_001), [CC0](https://polyhaven.com/license).
- Mỗi file khớp size/MD5 của metadata nguồn, có SHA-256 và URL trong TextureDownloadManifest.json.txt. Chuyển roughness sang smoothness alpha, metallic=0; không sửa file nguồn. Material URP/Lit, đúng sRGB/linear, normal importer, mipmap.
- Desk tái sử dụng từ 09B, Ulan Cabanilla, [Poly Haven](https://polyhaven.com/a/metal_office_desk), CC0; không tải hoặc nhận công nhập FBX mới trong 10B.
- Metal_Brushed / Wall_AgedPaint cũ được clone để chỉ chỉnh tầng 3. Không gọi các map albedo cũ là một bộ PBR đầy đủ. License/provenance: Validation/Prompt10B/AssetLicenses.md.

## Chi phí và phạm vi
| Chỉ số | Trước | Sau |
|---|---:|---:|
| Scene objects | 1119 | 1158 |
| Renderer components (kể cả disabled) | 813 | 838 |
| Renderer enabled | 682 | 677 |
| Light components | 21 | 33 |
| Circuits | 18 | 30 |
| Floor03 objects | 120 | 159 |
| Floor03 renderer components | 107 | 132 |
| Floor03 renderer enabled | 107 | 102 |

Ngân sách Floor03 <=180 objects / <=140 renderers vẫn giữ. Có 12 URP AdditionalLightData tiêu chuẩn để lưu light-layer config, không có gameplay script mới. Không thêm shadow map. Sau chỉnh sửa đo được 23.854 triangle instances trên MeshFilter đang render của Floor03; atlas bảng tên 512². Đây không phải số draw call. Số draw call/frame-time/GPU memory standalone chưa đo; không chứng nhận 60 FPS.

## Kiểm chứng
- Checkpoint scene/meta, 3.570 component và các file test trước sửa tại Validation/Prompt10B/Checkpoint.
- Compile thành công, kiểm tra cuối isCompiling=false; scene không dirty. Lỗi kiểu uint/int trong helper authoring đã sửa, không còn compile error.
- Focused EditMode lần cuối: **73/73 PASS**, 11,08 giây; gồm kiến trúc/Watcher, bảo toàn scene, collision, 18 circuit gốc, 12 circuit mới và generator power event. XML: EditModeResults.xml.
- Native PlayMode: **152/152 bước PASS**, 156,56 giây; đi lên/xuống đủ 301–304 rồi tiếp tục tuyến 201→202→203→204→205→exit. Nhặt đồ, raycast, fuse/generator, keypad 1408, cửa, cầu thang, Watcher Chase/Search/Patrol và Completion PASS. Không teleport player hoặc warp AI. Chỉnh hướng/phủ của riêng đèn hắt và đầu nối mesh sau lượt này không đổi collider/logic; đã chạy lại 73 EditMode và chụp lại ảnh cuối.
- Native_PowerOff.csv / Native_PowerOn.csv ghi 12 nguồn mới trước/sau thao tác generator thật, intensity/enabled khớp giá trị controller và mask=2. Lượt đi tầng 3 không đổi inventory/flags và không kích hoạt reveal tầng 2 từ tầng 3.
- Đối chiếu 3.570 component trước sửa: không có thay đổi ngoài visual tầng 3, append circuit và fit collider riêng bàn 301. Toàn bộ transform và collider cầu thang cũ giữ nguyên. MCP scene validate: **0 issue / 0 missing script / 0 broken prefab**.
- 96/96 tệp hệ thống được theo dõi trùng SHA-256 sau kiểm thử; runtime code, audio/credits, NavMesh/settings và ProjectSettings giữ nguyên.
- Console cuối: 0 error, còn warning “Watcher: Agent chưa nằm trên NavMesh.” Không sửa AI/rebake để tắt warning; lượt native sau đó vẫn kiểm được Chase/Search/Patrol và Completion. Lưu cảnh báo trong ConsoleAfterQA.json.txt, chưa kết luận triệt để nguyên nhân cảnh báo. Một số request MCP ngắt do reload/keep-alive, kết quả test lấy từ XML chính thức và log native.
- Không chạy lại toàn bộ suite PlayMode 26 test; production gameplay code không đổi. Native route kiểm các puzzle/cửa/Watcher/Completion. Pause/Settings/audio/ending được bảo toàn bằng kiểm component/hash; không giả PASS riêng cho các bài chưa chạy.

## Evidence thực tế
Validation/Prompt10B có 28 ảnh Unity 1920×1080: Before/After × PowerOff/PowerOn cho cầu thang, corridor, 301/302/303/304 và overview. Camera matched; dùng profile/camera settings gameplay, không thêm đèn diagnostic hoặc chỉnh exposure. Overview có cutaway trần, ghi rõ nhãn.
Đây là preview hai trạng thái controller trong Editor; kiểm nguồn điện thực tế nằm trong native PlayMode. Tổng 34 ảnh đều được kiểm đúng 1920×1080 và SHA-256 trong ScreenshotManifest.csv. Có thêm 4 ảnh Game View thật trong lượt đi các phòng, tên Native_Room30x_Powered_FlashlightOn.png; những ảnh đó có flashlight bật như tuyến chơi.
Ảnh normal gameplay được giữ cả vùng tối; không dùng ảnh diagnostic để tuyên bố sáng hơn. Mặt dưới thang vẫn có vùng tối do cấu trúc che và hướng chiếu sáng; cần người dùng duyệt mức độ horror/readability.

## Art-content blocker và việc tiếp theo
Project hiện thiếu bộ model y tế/nghiên cứu chi tiết đã kiểm UV, file import và license cho containment/bed/ECG/trolley/cabinet/seating. Không tạo thêm furniture Cube để giả hoàn tất. Room303 vẫn chưa đạt mục tiêu art; 302/304 cũng còn yếu. Cần một bộ medical/research props phù hợp trước pass nội thất tiếp theo.
Toàn bộ nội dung tầng 3 vẫn tùy chọn. Không đổi layout tầng 1/2, NavMesh/AI, inventory, puzzle 1408, door progression, ECHO-017 timeline, audio mix, Pause/Settings hay Windows package.

## Tệp thay đổi
Scenes/HospitalLevel.unity; Editor/Floor03Polish10B.cs; Art/Prompt10B/*; Tests/EditMode/Floor03Power10BTests.cs; các guard tương thích append-circuit trong EnvironmentFoundationTests.cs và Floor03FoundationTests.cs; báo cáo và Validation/Prompt10B/*, kèm meta. Không sửa source runtime gameplay.
