# PROMPT 09A — Environment art
23/10/2026. **PARTIAL về mục tiêu nâng cấp mỹ thuật tổng thể; tuyến gameplay Editor đã kiểm tra PASS.**

## Mục tiêu và phạm vi
Bổ sung các cụm nội thất bệnh viện cũ, tăng mật độ có chủ đích, ưu tiên Reception 101, Operating 202, Isolation 205 và hành lang. Không xây lại bệnh viện. Đây là một lớp dressing bổ sung; chưa thay thế toàn bộ hình khối đơn giản hiện hữu bằng asset hoàn thiện.

## Thay đổi hình ảnh
- 101: kệ chia ngăn chứa hồ sơ sau quầy, giấy tờ, bàn phím, điện thoại, cụm áp phích và panel tiện ích. Giữ mặt quầy và các đồ nhiệm vụ.
- 202: xe dụng cụ có bánh/lan can/tay đẩy, dụng cụ trên khay, bình oxy và dây dẫn, panel y tế, rèm gấp sát tường sau.
- 205: hai dây đai và khóa trên giường, xe theo dõi và màn hình ECG, bình oxy, panel và biển cách ly; giữ khung giường và reveal.
- Hành lang hai tầng: panel kỹ thuật và ống dẫn có giá đỡ, đặt sát tường, không thêm vật cản trên lối chạy/cầu thang.
- 102: thêm màn hình và giấy tờ trong phạm vi bàn bảo vệ. 103: kệ/hộp hồ sơ có nhãn. 104: kệ bảo trì và panel. 203: xe xét nghiệm và lọ có nắp. 204: kệ thiết bị/hồ sơ. 105/201: panel đầu giường; hai phòng này mới chỉnh nhẹ.
- Các cụm kết hợp kim loại tối/brushed, nhựa ngả vàng, gỗ mòn, vải bạc và atlas bảng/màn hình hiện có. Không sửa giá trị vật liệu cũ, không thêm emission/light.
- Tỉ lệ mới: xe dụng cụ khoảng 0,74×0,54 m, tay đẩy cao 1,03 m; bình oxy khoảng 1,2 m. Đã sửa màn hình mới về đúng mặt bàn và panel về sát tường. Kích thước visual/hitbox flashlight, keycard, fuse hiện hữu giữ nguyên; chưa làm lại toàn bộ beds/cabinets.

## Nguồn và hiệu năng
Mesh authored trong Editor, tái sử dụng các hàm hình học nội bộ 06B và bảy vật liệu/atlas dự án; không tải asset ngoài, không phát sinh license mới.
Khoảng 23.396 đỉnh mới. Gộp năm nhóm thành một object/renderer, submesh theo bảy vật liệu chung, không bóng động mới. Tổng object 998→999, renderer 705→706; không thêm Collider, Light, AudioSource hay runtime script. Một mesh toàn bệnh viện có giới hạn culling; chưa đo frame time/GPU, không tuyên bố 60 FPS.

## Bảo toàn và kiểm thử
- Checkpoint scene trước sửa và JSON của 3.142 component tại Validation/Prompt09A.
- Đối chiếu sau lượt cuối: **0 khác biệt trên 3.142 component cũ**. Không đổi ánh sáng, collider, trigger, anchors, cấu trúc phòng, stairs, NavMesh, AI, audio, Pause/UI hoặc ending.
- Compile thành công; Scene Validate: 0 issue, 0 missing script, 0 broken prefab. Console runtime kiểm tra trong tuyến không có error/warning.
- **25/25 PlayMode PASS** sau thêm dressing; sau gộp renderer, chạy tuyến nhiệm vụ trực tiếp dưới đây trên scene cuối.
- **112/112 bước tuyến nhiệm vụ Editor PASS**, 125,03 giây. CharacterController di chuyển theo frame thật; raycast interaction, door motor và AI thật. Bao gồm nhặt vật phẩm, fuse/generator, clue 201, Watcher Chase/Search/Patrol, keypad 1408, control/isolation, chìa 205, cầu thang hai chiều, cửa thoát và Completion. Không phải kiểm thử bàn phím vật lý/standalone. Trace: LiveCriticalPath.txt.
- Focused EditMode EnvironmentFoundation + AudioAcquisition: **19/20 PASS**. Lượt đầu vượt object budget đã được khắc phục bằng gộp mesh. Lượt cuối bài ShadowAndObjectBudgetsArePreserved vẫn yêu cầu chính xác 705 renderer; hiện 706 vì art mới. Giữ nguyên assertion và ghi nhận FAIL này, không đổi test để che sai khác. Các kiểm tra còn lại đạt. Không tuyên bố toàn bộ 259 EditMode đạt.
- Chưa kiểm tra toàn bộ raycast từ mọi góc hoặc full route Windows; đồ trang trí không collider/layer IgnoreRaycast giúp giữ hit area, nhưng vẫn cần người dùng duyệt mức che khuất và hình ảnh khi chơi.

## Tệp và bằng chứng
- Sửa: Assets/_TheLastShift/Scenes/HospitalLevel.unity.
- Mới: Editor/HospitalArt09A.cs; Art/Prompt09A/Meshes/ gồm năm mesh authoring và Interiors09A.asset dùng trong scene, metadata Unity.
- Báo cáo này và Documentation/Validation/Prompt09A/: HospitalLevel.before.unity.txt, OriginalComponents.json, Integrity.txt, XML test và trace tuyến.
- 20 ảnh so sánh thật 1280×720: Reception101, Corridor1, Corridor2, Security102, Archive103, Engineering104, Operating202, Laboratory203, Control204, Isolation205 với hậu tố before/after. Cùng góc và ánh sáng trước/sau; Engineering được đổi góc cả cặp để tránh camera nằm trong tủ. Có thêm ảnh gameplay từ tuyến.
- Không sửa gói Windows/ZIP 08D. Lượt đóng gói 08D.1 trước đó bị ngắt, không được coi đã hoàn tất.

## Điểm yếu và bước tiếp
Các mặt lớn, bàn/tủ cũ vẫn còn đơn giản; nhiều góc vẫn tối theo lighting đã duyệt. 105/201 chỉnh ít; cảnh 202 bị Watcher che một phần ở góc tổng quan. Chưa đạt mức thay thế asset chất lượng cao cho toàn bộ nội thất. Khuyến nghị lượt tiếp duyệt hình ảnh trong game, tập trung mesh counter/giường/tủ và texture mòn đặc thù theo phòng, chỉ mở rộng khi bảo toàn tuyến đã xác nhận. Không thay lighting để làm ảnh quảng bá sáng hơn.
