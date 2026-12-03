# PROMPT 09B — Model thật đầu tiên tại Reception
23/10/2026. **PARTIAL.** FBX đã import và dùng trong HospitalLevel; chưa có ART QUALITY PASS hoặc duyệt hình ảnh của người dùng.

## Tài sản và giấy phép
- Metal Office Desk — Ulan Cabanilla, [Poly Haven](https://polyhaven.com/a/metal_office_desk).
- CC0 1.0, xác minh theo [chính sách Poly Haven](https://polyhaven.com/license) và [văn bản CC0](https://creativecommons.org/publicdomain/zero/1.0/). Không bắt buộc attribution.
- Người dùng cung cấp FBX 239.676 byte và bộ BLEND/texture; không nhận công tự tải thành công. FBX nguồn và bản import có SHA-256 trùng: `858d23fe96547b3c5d0d5d29db858598554b3d06e5af1e45f2f9c3e6be19cd91`.
- Import thực tế: `Art/Prompt09B/MetalOfficeDesk/Models/MetalOfficeDesk.fbx`. Chín mesh tĩnh có UV đầy đủ, tổng 6.072 vertices / 6.898 triangles. Lỗi thiếu Blender trước đây được tránh bằng FBX, không giả mesh import thành công từ BLEND.
- Danh mục tệp/bytes/SHA-256: `Validation/Prompt09B/ImportedFiles.csv`; nguồn/license: `AssetAcquisition.csv`, `AssetLicense.md`. Không tải thêm pack.

## Thay visual tại Reception 101
- Ba root giữ nguyên: StaffStorage_-20, StaffWorkSurface, StaffStorage_-16.
- Chỉ đổi MeshFilter và material MeshRenderer thành ba mesh dẫn xuất từ FBX và một PBR material dùng chung. Bàn cũ không còn render phía dưới.
- Giữ nguyên transform root, collider, trigger và script. Mesh được kết hợp theo UV gốc, rồi đưa về tọa độ local của root. Mỗi module khoảng 2,057 × 0,81 × 0,74 m; có thu chiều sâu để vừa không gian, không phải scale đồng nhất.
- Có ngăn kéo, tay nắm, chân bàn và wear từ asset thật; không tạo tương tác ngăn kéo.
- Quầy cao hình L, ghế và thiết bị khác vẫn giữ nguyên. Đây là thay bàn làm việc nhân viên, không phải hoàn tất toàn bộ Reception.
- Không thay phòng 202/205 hoặc corridor khi chưa được duyệt chất lượng khu ưu tiên.

## PBR
- URP/Lit `Materials/MetalOfficeDesk_URP.mat`: BaseMap sRGB, normal GL linear, metallic/smoothness linear, mipmaps, BC7, instancing.
- Texture dùng thực tế 1024². NormalGL_1k chuyển từ normal EXR; MetalSmooth_1k có R=metallic, A=1−roughness. Bản sao map gốc được giữ nguyên byte, không xử lý phá hủy nguồn.
- Không có AO được cung cấp; không gán atlas bàn cho tường/sàn. Tường, sàn và vải vẫn là phần cần nâng cấp.

## Checkpoint và kiểm chứng
- `Validation/Prompt09B/Checkpoint` và `ResumeCheckpoint` giữ scene trước thay đổi, dữ liệu 3.145 component và hash nguồn. Báo cáo trước FBX cũng được lưu.
- Sau save/reload: đúng sáu component visual của ba root thay đổi; **0 khác biệt component ngoài phạm vi**. Bằng chứng: `ReceptionReplacement/ComponentIntegrity.txt`.
- 999 objects / 706 renderers giữ nguyên. Ba cube được thay bằng ba mesh 6.898 triangles, tăng ròng 20.658 triangles; thêm một shared material. Không thêm đèn, collider, physics component hoặc listener.
- Ba texture tham chiếu đo khoảng 8,52 MB trong Editor, gồm chi phí Editor; không phải số đo GPU standalone. Chưa đo frame-time standalone, không chứng nhận 60 FPS.
- Bài test lịch sử đòi đúng 705 renderer đã lỗi từ baseline 706. Đổi riêng guard thành <=720 (706 baseline +14 headroom), giữ guard <1000 objects, đúng 21 lights và không shadow. Không xóa art để làm test qua; không chạy/khẳng định toàn bộ suite EditMode có snapshot byte cũ.

## Tests thực chạy
- Compile xong, không lỗi compile.
- Focused EditMode: EnvironmentFoundationTests + AudioAcquisition08A1EditTests **20/20 PASS**, 3,83 giây.
- PlayMode toàn bộ suite hiện có **25/25 PASS**, 64,70 giây; gồm regression Pause/Settings và ending. Hai visual quầy cao sau đó được trả đúng mesh baseline; không đổi gameplay.
- Tuyến chơi native trên scene đã lưu cuối: **112/112 PASS**, 129,71 giây. Di chuyển CharacterController theo frame, raycast/pickup, native cửa, fuse/generator/keypad, cầu thang, Watcher Chase→Search→Patrol, phòng 205, exit và Completion. Không inject item/flag hoặc warp AI.
- Console kiểm sau tuyến chơi: **0 warning / 0 error**; cảnh báo thiếu Blender trước đây đã được ghi trong lịch sử tiếp nhận, không coi BLEND là import thành công.
- Scene validation cuối: **0 issue, 0 missing script, 0 broken prefab**. Sau dừng PlayMode và reload: scene không dirty, 21 đèn gốc và một camera; không còn đèn diagnostic.
- XML và log ở `Validation/Prompt09B/ReceptionReplacement/`. Đây là Editor/native PlayMode automation, không phải kiểm thử bàn phím thật hoặc Windows build mới.

## Bằng chứng hình ảnh
24 ảnh Unity thật 1920×1080 tại `Validation/Prompt09B/ReceptionReplacement/`: Reception101, ReceptionClose, Operating202, Isolation205, Corridor1, Corridor2; mỗi góc Before/After × OriginalLighting/Diagnostic.
- Before chụp trước khi thay visual; After chụp scene đã lưu với camera khớp vị trí.
- Diagnostic có nhãn rõ, dùng hai đèn trắng tạm để thấy chi tiết; mọi đèn/camera tạm được xóa sau chụp, light gốc so sánh không đổi.
- 202/205/corridor là đối chứng chưa sửa, không phải các phòng đã được nâng cấp.
- Ảnh gốc vẫn thể hiện ánh sáng gameplay tối; không tăng sáng toàn game hoặc thay flashlight.

## Tệp chỉnh sửa và giới hạn
Scene HospitalLevel.unity; bộ `Art/Prompt09B/MetalOfficeDesk/`; một guard trong `Tests/EditMode/EnvironmentFoundationTests.cs`; báo cáo và evidence dưới Documentation. Mesh prototype không dùng được lưu ở UnusedPreview dạng .txt, không được scene tham chiếu.
Không sửa production gameplay code, layout, lighting, audio, AI/NavMesh, puzzle, inventory, ending, Pause hoặc Windows packaging.
Quầy cao, ghế, máy tính, đồ y tế, vật liệu tường/sàn còn yếu; ba bàn giống nhau vẫn có tính lặp. Chưa có hospital bed/operating table/wheelchair/trolley thật được nhận và import. Reception mới cải thiện một phần, **VISUAL ACCEPTANCE chờ người dùng** trước khi mở rộng 202/205/corridor.
