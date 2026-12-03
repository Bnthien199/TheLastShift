# PROMPT 10B.2A — Powered lighting và độ đọc hình

24/10/2026 — HospitalLevel, Unity 6000.5.6f1 / URP 17.5.

**TECHNICAL PASS. VISUAL ACCEPTANCE PENDING USER REVIEW.** Không thêm furniture, model, material, nguồn sáng hoặc hệ thống nguồn điện.

## Nguyên nhân đã kiểm tra

- Reception rộng 14×22 m chỉ có một point light mức ON 1,65. Nhiều ánh sáng lên trần, còn bề mặt sử dụng và workstation xa nguồn nhận ít sáng do khoảng cách/góc bề mặt; tăng range đơn thuần không tăng lượng sáng ở đó.
- Ba spot corridor cách nhau 12–14 m, range 6,8/7,2/6,8 m, cone 116°/inner 78°; vùng cuối nón và giữa nguồn bị suy giảm mạnh. Mức ON chỉ 1,8/2,1/1,65.
- Point cầu thang **OFF=ON=2**: generator không tạo mức sáng powered khác emergency ở nguồn này.
- Camera HDR bật, **post-processing tắt**, không có scene Volume; không có exposure giảm sáng đang tác động. URP dùng **Forward+ / Per Pixel**, không phải lỗi vertex lighting hay giới hạn bốn đèn/object của Forward thường. Giữ nguyên pipeline, SSAO và ambient `(0,035; 0,045; 0,060)`.
- Các nguồn trên `Realtime / Shadows None`: không có bóng realtime từ trần/đồ đạc che nguồn. Mặt quay xa nguồn vẫn tối do hướng pháp tuyến và thiếu ánh sáng gián tiếp; không nhầm với shadow occlusion.
- Layer gốc 1 khớp renderer, không phát hiện mismatch gây mất hoàn toàn ánh sáng. Tuy nhiên layer chung dễ làm đèn range rộng chiếu xuyên khu khác vì không có shadow. Cần cô lập receiver trước khi tăng độ phủ.
- PBR albedo/roughness đã được kiểm tra; giữ nguyên cả texture, normal và smoothness, không dùng nâng albedo/global exposure để bù.

## Đèn thay đổi chính xác

| Nguồn hiện hữu | Trước | Sau |
|---|---|---|
| Corridor1_0 | range 6,8; outer/inner 116/78; ON 1,8 | range 12; 156/134; ON 8,5 |
| Corridor1_1 | range 7,2; outer/inner 116/78; ON 2,1 | range 12; 156/134; ON 9 |
| Corridor1_2 | range 6,8; outer/inner 116/78; ON 1,65 | range 12; 156/134; ON 8 |
| Reception | Point; range 14; ON 1,65 | Spot hướng thẳng xuống; range 14; 156/132; ON 10 |
| Stairwell | Point; range 12; ON 2 | Point; range 12; ON 10 |

Giữ nguyên vị trí **mọi asset và nguồn sáng**; chỉ đổi hướng Reception từ +Z sang −Y. OFF của năm nguồn vẫn lần lượt `0,018 / 0,023 / 0,018 / 0,45 / 2`. Màu, diffuser và emission của circuits không đổi.

URP và Unity light masks đồng bộ: Reception `1→4`, corridor tầng 1 `1→8`, cầu thang `1→16`. **284/871 renderer** chỉ bổ sung bit receiver phù hợp; giữ bit cũ để flashlight và nguồn hiện hữu tiếp tục hoạt động. Trong đó 38 renderer ở cầu thang tầng 3 thêm bit 16 để nhận fill của Stairwell, không đổi mesh/material/pose. Không đưa bit này vào nội thất 301–304. Ánh sáng xa khu giảm do cô lập layer, không dùng shadow để che.

**30 circuit references/thứ tự/power owner còn nguyên; chỉ năm poweredIntensity nêu trên đổi. 12 nguồn Floor03 (18–29), transform, URP data và cấu hình circuit giữ nguyên byte.** Generator/GameProgressionManager/LightingStateController là authority cũ, không sửa production code.

Danh sách chi tiết: `Validation/Prompt10B2A/ChangedLightValues.csv`, `ChangedRendererLayers.csv`, `BeforeCircuits.csv`, `AfterCircuits.csv`. **Material chỉnh sửa: không có.**

## Ảnh trước/sau

`Documentation/Validation/Prompt10B2A/` có **28 ảnh matched 1920×1080**: Before/After × OFF/ON cho Reception, StaffWorkstation, Corridor, DoorWallDetail và StairFloor01/02/03. Cộng 6 ảnh native Game View thành **34 PNG**, tất cả xác nhận đúng 1920×1080 và có SHA-256 trong ScreenshotManifest.csv. Camera/cấu hình gameplay khớp; không diagnostic white light, không đổi exposure, không đèn pin trong bộ matched để tách riêng hiệu quả nguồn điện. Controller được đổi flag trong preview rồi scene được reload để hoàn nguyên trạng thái; phân biệt với ảnh native Game View của tuyến chơi thực.

Đọc ảnh cho thấy panel quầy, mặt ghế, keyboard, vân sàn, silhouette cửa, bậc và lan can rõ hơn; trần/cạnh xa nguồn vẫn tối. Đây là nhận xét kiểm tra, **không phải người dùng đã duyệt**. Biển ở góc xa và mặt quay khỏi nguồn vẫn có thể cần flashlight.

Chỉ số pixel vùng trung tâm >0,1 sRGB khi ON: Reception `14,24→35,47%`, workstation `6,16→15,07%`, corridor `2,46→34,90%`, cầu thang tầng 1 `11,48→51,89%`. Đây là phép đo ảnh cùng camera, không phải lux hay chứng nhận chất lượng. Mean toàn ảnh Reception không tăng vì đã bỏ uplight lên trần; không nhận sáng toàn phòng hơn chỉ từ mean. OFF Reception tối hơn; corridor OFF gần baseline; cầu thang tầng 1 OFF có cùng số đo baseline. Không bật nguồn room tầng 3 khi mất điện.

## Kiểm chứng

- Checkpoint trước chỉnh: scene/meta, 3.787 component và 30 circuit fingerprints; SHA-256 **520 file** gameplay/art/prefab/settings. Đối chiếu hiện tại **520/520 không đổi**, gồm flashlight, AI/NavMesh, audio, UI, ending/credits và URP settings.
- Compile hoàn tất, không lỗi. **Console runtime sau tuyến native: 0 error / 0 warning**; scene validate **0 issue / 0 missing script / 0 broken prefab**, không auto-repair. Editor đang dừng, scene không dirty, không compile, timeScale=1. Cảnh báo API cũ khi recompile các helper lịch sử không phải runtime lighting error; không nhận đã sửa nguyên nhân NavMesh lịch sử.
- Focused EditMode **72/72 PASS**, 17,52 giây. Thêm 8 bài bảo vệ toàn bộ vị trí/collider/mesh/gameplay/camera; chỉ năm nguồn được phép thay; giữ các circuit OFF và 12 nguồn tầng 3; generator event; mask URP thực và không thêm shadow. Bốn snapshot test cũ cập nhật đúng năm powered values và renderer-light-layer exceptions, thay giả định cầu thang không đổi sáng bằng hành vi ON>OFF; các trường khác vẫn được so sánh.
- Native PlayMode **156/156 bước PASS**, 157,55 giây. Đọc đủ **30 nguồn OFF và 30 nguồn ON** trước/sau tương tác generator thực. Flashlight trước/sau pickup, raycast ghi chú/đồ nhặt, corridor, fuse/generator, stairs ba tầng và 301–304, keypad 1408, Watcher Chase→Search→Patrol, phòng 205, main exit và Completion đều đạt. Không cấp item/flag giả hoặc warp AI. Đây là Editor PlayMode, không phải Windows standalone hoặc kiểm tra bàn phím thật. Probe đầu fail vì so cường độ tuyệt đối của Corridor1_2. Mã **CorridorLightInstability** đã có điều chế bốn đèn `0,78–1`; chỉ sửa probe để áp dụng biên này đúng các fixture được chỉ định, các nguồn khác vẫn kiểm tra chính xác. Giữ `NativeInitialProbeFailure.json.txt`; không sửa hiệu ứng hoặc nới toàn bộ kiểm tra.
- Scene integrity cuối: đối chiếu **3.787 component / 0 thay đổi ngoài scope**, không thêm/bớt component; chỉ lighting fields/layer mask và góc chiếu Reception nằm trong ngoại lệ đã kiểm. Camera, mọi vị trí, collider, mesh, vật liệu và gameplay còn nguyên.

## Hiệu năng và giới hạn

Giữ nguyên **1.196 objects / 871 renderer components / 33 lights / 30 circuits / 0 shadow lights**; không thêm mesh, texture, material, lightmap hoặc camera. Range/cone corridor rộng hơn có thể tăng pixel lighting/culling cost; light layers hạn chế receiver ngoài khu. Chưa có standalone frame-time/GPU measurement; không nhận 60 FPS hoặc hiệu năng tốt hơn.

Point cầu thang không shadow nên thiếu contact shadow ở một số chỗ; mặt riser/backs xa key light còn tối để giữ tương phản. Không bật shadow nặng hoặc tăng ambient toàn viện. Nội thất và chất lượng art ngoài phạm vi giữ nguyên; Windows build hiện có chưa nhận lượt lighting này. **Cần người dùng duyệt bộ OFF/ON trước khi chốt visual.**

Tệp sửa: `Scenes/HospitalLevel.unity`; công cụ Editor mới `PoweredReadability10B2A.cs`; test mới `PoweredReadability10B2ATests.cs`; kỳ vọng lighting trong `EnvironmentFoundationTests.cs`, `Floor03FoundationTests.cs`, `Floor03Power10BTests.cs`, `ReceptionArt10B2Tests.cs`; báo cáo và `Documentation/Validation/Prompt10B2A/**`. Không sửa runtime scripts hoặc vị trí đồ.
