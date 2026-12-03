# SUBJECT 017 — character presentation, Prompt 10C.1

- Prefab: `Assets/_TheLastShift/Prefabs/Characters/Subject017.prefab`.
- Scene xem thử: `Assets/_TheLastShift/Scenes/Subject017Preview.unity`. Mở scene rồi bấm Play; nút góc trái chọn Idle, Crawl, FastCrawl, Investigate, Reveal và Attack. Tắt Cycle để giữ trạng thái. Cảnh chưa nằm trong Build Settings.
- Đây là Generic skeletal rig. Không ép Humanoid lên armature bất đối xứng có các đoạn spine/neck và hand/foot IK tách nhánh.
- Prefab chỉ có Transform, Animator và SkinnedMeshRenderer; không AI, nav agent, collider, trigger, audio hoặc script gameplay.
- Controller: `Art/Subject017/Animations/Subject017.controller`. Gọi `Animator.CrossFadeInFixedTime(stateName, .32f, 0, 0)` từ presentation owner tương lai. Chưa có owner gameplay ở prompt này.
- Clip in-place. Để minh họa tiếp đất, preview di chuyển root 0,48 m/2,6 s ở Crawl và 0,72 m/1,35 s ở FastCrawl; đây là hợp đồng thử nghiệm của clip, không phải thông số AI đã phê duyệt. 10C.2 cần đồng bộ pha/tốc độ, xử lý tăng tốc, xoay, dừng và địa hình.
- Preview chỉ là làn thẳng hữu hạn. Sau một vòng tự chạy, tắt Cycle hoặc dừng/mở Play để đưa nhân vật về đầu làn; không có cơ chế đi tuần/AI trong preview.
- Giữ nguyên 18.164 tam giác, 9.964 đỉnh import, 100 bone bindings. Không đổi ngưỡng budget cũ. Hospital vẫn khoảng 1.127.963 enabled triangle instances vì chưa có SUBJECT 017 trong scene.
- Màu da và animation được phép chỉnh; source gốc giữ riêng. Xem `ATTRIBUTION.md` và `Source/LesserCyclops_DM913/license.txt` trước khi chia sẻ/phát hành.

Giới hạn: model gốc có đặc điểm cyclops; chưa phải nhân vật y khoa được sculpt riêng hoàn toàn. Chưa kiểm thử đọc hình thể dưới ánh sáng thật tầng 3, chưa có turn-in-place/terrain IK, chưa có Windows performance measurement. Cần người dùng duyệt chất lượng hình ảnh và chuyển động trước 10C.2.
