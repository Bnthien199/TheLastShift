# SUBJECT 017 — Doorway variants (10C.2A)

Biến thể tích hợp riêng, chưa đặt vào HospitalLevel và chưa có AI/NavMeshAgent.

## Nội dung

- `Crawl_Doorway.anim`: 2,6 giây; `FastCrawl_Doorway.anim`: 1,35 giây. Loop in-place, không root motion.
- Đổi hướng gập khuỷu/gối bằng nghiệm hai đoạn xương; thu bàn tay vào tối đa 2,5 cm CHỈ trong pha nhấc tay (sin²), không dịch điểm tì khi chạm đất. Giữ hướng cổ tay và quỹ đạo cổ chân gốc; không đổi mesh, skin weights, scale hoặc vật liệu.
- Lấy mẫu 120 Hz cộng toàn bộ thời điểm key gốc để tránh sai lệch ở các đoạn đổi pha. Chuyển động tay vẫn hoạt động; không khóa pose.
- Controller mới giữ sáu trạng thái tham chiếu clip gốc và thêm hai trạng thái Doorway. Prefab variant: `Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab`.
- Nguồn gốc, sáu clip cũ, prefab cũ và scene sản xuất giữ nguyên byte.

## Giao diện cho lần tích hợp sau

`Subject017DoorwayAnimator` chỉ chọn animation. Mặc định giữ Idle, không tự kích hoạt hay di chuyển.

1. Bộ điều khiển di chuyển tương lai gọi `SetLocomotion(fast, playbackRate)` khi cần bò.
2. Đăng ký tâm mặt phẳng cửa và hướng xuyên cửa bằng `TryPrepareDoorway(point, direction)` trước khi root cách mặt phẳng 2,7 m; nên đăng ký từ 3 m trở lên. Yêu cầu quá muộn bị từ chối.
3. Tuck bắt đầu khi root còn 3 m; crossfade 0,32 giây giữ pha bước; trả về clip thường sau khi root vượt 1,25 m.
4. Caller giữ quyền di chuyển/đổi hướng, phải tuân theo `RequiresMovementHold`: dừng tiến nếu pose chưa sẵn sàng hoặc chưa thẳng hướng. Animation vẫn chạy để hoàn tất đổi dáng. Không dùng animation root motion song song với motor/agent.
5. Trong vùng cửa, dùng đường giữa, sai lệch ngang tối đa đề nghị 0,02 m và hướng trong ±5°. Trước cửa phải căn hướng; không quay ngang người trong khung. Các con số này không tự tạo hoặc chứng nhận NavMesh.
6. Ghép tốc độ với stride: Crawl = 0,48/2,6 m/s; FastCrawl = 0,72/1,35 m/s, nhân cùng playbackRate. Các thử nghiệm clearance sử dụng playbackRate=1. Tốc độ khác phải kiểm tra lại.
7. `ResetPresentation()` hủy context khi chuyển Idle/Reveal/Attack hoặc reset; caller chọn trạng thái tiếp theo. Pause dùng scaled time/Animator Normal. Không thêm âm thanh hay thay đổi cài đặt SFX.

## Phạm vi đã kiểm tra

128 lượt native: 301–304 × hai hướng × hai gait × bốn pha × thẳng/xoay nhẹ ±5°. Có normal→doorway→normal. Root chạy 4,25 m ở scale 1. Skin mesh thật được bake trong PlayerLoop; khoảng tách AABB của toàn bộ vertex đối với collider khung/tường gốc là chứng nhận bảo thủ cho cả triangle tại pose đã lấy mẫu, không phải capsule.

Độ hở nhỏ nhất: Crawl 49,3 mm; FastCrawl 46,6 mm. Đây là kết quả trong điều kiện đã thử, không bảo đảm mọi góc, offset, tốc độ, vật cản hay đường AI chưa tồn tại. Motion quality và hình dáng chờ người dùng duyệt video native.

## Giấy phép và thay đổi

Model: **Lesser Cyclops Variant Rig**, tác giả **DM-913**, [nguồn Sketchfab](https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

Biến thể 10C.2A của dự án THE LAST SHIFT thay đổi pose khuỷu/gối và thêm lựa chọn animation; không thay đổi topology, UV, weights hay texture của DM-913. Giữ bản gốc và attribution tại `Assets/_TheLastShift/Art/Subject017/ATTRIBUTION.md`. Khi đưa vào gameplay sau này, phải giữ credit này trong game/tài liệu phát hành. Hiện chưa kích hoạt nhân vật trong bệnh viện.
