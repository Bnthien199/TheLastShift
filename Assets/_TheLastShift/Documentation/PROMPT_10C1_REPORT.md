# PROMPT 10C.1 — SUBJECT 017

Ngày: 28/10/2026. Unity 6000.5.6f1 / URP 17.5.

**MODEL PARTIAL · ANIMATION PASS trong preview · GAMEPLAY PRESERVATION PASS. Tổng thể PARTIAL, chờ duyệt tạo hình.** Không tạo AI, không kích hoạt trong HospitalLevel, không build Windows.

## Model, nguồn và import

- Dùng [Lesser Cyclops Variant Rig](https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0) của [DM-913](https://sketchfab.com/SuperKapoo913), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Người dùng tải ZIP chính thức; license.txt và metadata glTF khớp nguồn/giấy phép. Cho phép thương mại, sửa đổi, phân phối có ghi công và nêu thay đổi.
- ZIP thực tế: `Assets/lesser_cyclops_variant_rig.zip`, 4.598.289 byte; CRC PASS. SHA-256 `42a22060f8487eb24749a517679c16e23b53ae1da4f99d81e6cb2f81c2a516de`.
- Import thành công bằng Unity glTFast 6.20.0: glTF + BIN, một mesh, bộ xương và clip Lurk gốc 15 giây. Không dùng clip Lurk để giả định có sáu trạng thái.
- Derivative giữ topology/UV/weights, chuẩn hóa hướng/tỉ lệ và bind pose sang scale dương; Generic Avatar hợp lệ. Không ép Humanoid lên rig bất đối xứng. Vật liệu URP Lit riêng: BaseColor, Normal và Metallic/Smoothness; chuyển G roughness thành alpha smoothness, metallic = 0, smoothness multiplier = 0,38. Texture gốc không bị sửa mẫu ảnh.
- Ghi công trong preview, video và `Art/Subject017/ATTRIBUTION.md`; hồ sơ từng file: `Documentation/Subject017AssetManifest.csv`. EndingCredits.json và audio credits giữ nguyên vì model chưa dùng trong game chính; phải đưa credit model vào bản game khi tích hợp/phát hành ở 10C.2.

## Prefab và animation

- Prefab: `Assets/_TheLastShift/Prefabs/Characters/Subject017.prefab`.
- Scene: `Assets/_TheLastShift/Scenes/Subject017Preview.unity`; mở rồi Play để chọn sáu trạng thái. Không thêm scene vào Build Settings.
- Sáu clip skeletal mới, 30 Hz: Idle 4,8 s; Crawl 2,6 s; FastCrawl 1,35 s; Investigate 4,8 s; Reveal 2,8 s; Attack 1,45 s. Bốn clip đầu loop; hai clip cuối one-shot. Crossfade 0,32 s trong preview; chuyển động có pelvis/spine/neck, hai tay và hai chân.
- Crawl/FastCrawl dùng pha chống tay/chân luân phiên và giải khớp khi bake. Clip in-place; root tiến trong preview tương ứng 0,48 m/2,6 s và 0,72 m/1,35 s. Đây chưa phải tốc độ AI được phê duyệt. Đã sửa ngón cái trái xuyên sàn ở bản thử đầu.
- Prefab chỉ có Transform, Animator, SkinnedMeshRenderer. Script điều khiển/di chuyển demo nằm trên đối tượng preview riêng.

## Bằng chứng và kiểm tra thực tế

Trong `Documentation/Validation/Prompt10C1/`:

- `Subject017_AnimationDemo.mp4`: 27 giây, 960×540, 24 hình/giây, 648 khung native PlayerLoop/Animator liên tiếp; giải mã lại đủ 648/648, không bỏ khung. MPEG-4 Part 2/mp4v, không âm thanh; mở bằng trình phát Windows nếu trình xem web không hỗ trợ codec. `VideoValidation.json` chứa hash và thông số. Time.captureFramerate dùng cho ghi hình, không phải chứng nhận FPS thực tế.
- `Subject017_ContactSheet.png`: sáu trạng thái trích từ video. `Subject017_FrontSide.png`: hai góc nhìn. `Subject017_Front/Side/Idle/Crawl/FastCrawl/Investigate/Reveal/Attack.png`: ảnh 1920×1080 do Unity URP render từ pose skeletal lấy mẫu. Ảnh tĩnh không thay thế bằng chứng playback.
- **23/23 EditMode PASS**: 15 test model/rig/clip/loop/tiếp đất và 8 test bảo vệ scene 10B.6. **7/7 PlayMode PASS**: ba test SUBJECT 017, Watcher footsteps/nav, Pause/Resume, ending Esc và ưu tiên overlay. Kết quả chi tiết trong `EditModeResults.json`, `PlayModeResults.json`.
- Bước audit đầu chạy 33 test, có **hai FAIL lịch sử** ở `Floor03Research10B5Tests.EveryOriginalComponentAndEveryProtectedSystemIsPreserved` và `ObservationPaneAndStairCollidersRemainByteIdentical`. Chúng so MeshFilter với checkpoint 10B.5 trước tối ưu zero-area của 10B.6: Rail03_West và F3_StairWest_Fixture. GUID hiện tại khớp các derivative 10B.6. Không sửa test/asset để giấu lỗi; lưu bằng chứng ở `Checkpoint/InitialRegressionJob.json.txt`.
- 49 pose/clip: min surface Y ≈ −0,00778 m, nằm trên sàn preview Y = −0,01 m; giữ độ dài đoạn chi và kiểm tra skin hữu hạn. Test stance với root travel đã ghi: sai lệch dưới 3 mm. Bước dịch khớp lớn nhất trong test crossfade 60 Hz ≈ 31,9 mm. Đây là kiểm tra có phạm vi, không chứng nhận mọi góc nhìn/địa hình.
- Console cuối: 0 error/warning hiện có; biên dịch thành công. Trong lượt compile đã thấy cảnh báo CS0108/CS0618 ở mã cũ; không sửa ngoài phạm vi. Cảnh báo tên material preview do công cụ mới tạo đã được sửa.

## Chi phí và bảo toàn

- 9.964 đỉnh import, 18.164 tam giác, 100 bone bindings, 1 SkinnedMeshRenderer, 1 material da, 3 texture 2048². Khoảng 26,8 MiB texture và 2,40 MiB mesh theo bộ đếm Editor, không phải đo VRAM standalone.
- 60 warm-up + 600 lệnh Animator.Update trong native PlayMode: trung bình **0,012484 ms/lệnh**, chưa gồm rendering/GPU skinning. Không tuyên bố 60 FPS.
- Hospital giữ 1.127.963 enabled triangle instances. Cộng số học một nhân vật sau này sẽ là 1.146.127; hiện chưa có instance trong scene. Không đổi ngưỡng budget.
- Checkpoint tại `Validation/Prompt10C1/Checkpoint/`. So SHA-256: **1.538/1.540 tệp cũ giữ nguyên**; hai tệp đổi là Packages/manifest.json và packages-lock.json do thêm glTFast 6.20.0, Burst 1.8.29 → 1.8.30; Mathematics giữ 1.4.0, đổi dependency depth. Không đổi scene, Watcher, gameplay, lighting, audio, UI, ending, Build Settings hay test cũ.
- Marker `Subject017RevealPoint_303` giữ (10,5; 8,3; 9), chỉ có Transform. Editor kết thúc ở HospitalLevel, scene sạch, EditMode, timeScale = 1, captureFramerate = 0.

## Tệp mới và giới hạn cho 10C.2

Tạo `Art/Subject017/` (source, mesh, material, texture, avatar/controller/sáu clip, attribution/README), prefab và scene preview; `Scripts/Presentation/Subject017PreviewDriver.cs`; `Editor/Subject017Authoring10C1.cs`, `Subject017Validation10C1.cs`; hai file test Subject01710C1; manifest, báo cáo và Validation. Hai package JSON là các tệp cũ duy nhất thay đổi.

Model còn đặc điểm cyclops, chưa có sculpt khuôn mặt/y khoa riêng; cần người dùng duyệt tạo hình và chuyển động. Chưa kiểm chứng đọc hình thể dưới ánh sáng thực tầng 3. Bề ngang toàn bộ chi tới **2,42 m**, dài tới 2,96 m: phải xử lý pose/scale, collider và clearance trước đường hẹp/marker 303. Chưa có terrain IK, turn-in-place hoặc đồng bộ chân tay với tốc độ/đổi hướng AI. Preview chỉ là làn thẳng hữu hạn; tắt Cycle sau một lượt hoặc khởi động lại Play để về đầu làn. Không dùng hạn chế này để thêm patrol AI.

10C.2 cần duyệt art, kiểm tra NavMesh/agent cho tầng 3 và route 303, thiết kế quyền sở hữu animation/root movement rồi mới bật nhân vật. Không rebake NavMesh hoặc sửa Watcher trong 10C.1.
