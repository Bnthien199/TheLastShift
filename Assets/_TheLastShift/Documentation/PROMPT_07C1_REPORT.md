# PROMPT 07C.1 — Polish Lite
Ngày21/10/2026. **PASS trong phạm vi polish nhỏ; sẵn sàng tiếp tục08A.**

## Thay đổi chính xác
Chỉ sửa runtime **Scripts/UI/EchoEndingSequence.cs**:
- Nút Menu của ending: nhãn20→23px, khung360×58→460×62, cùng cỡ chữ và khoảng đệm với Replay.
- Chia dòng danh mục credits sau UNITY·C#, tránh một dòng quá dài ở1366×768. Giữ đủ ba thành viên và mọi mục credits.
- CanvasGroup chữ quanh memory shot mờ dần45–46s, hiện dần54–55s; thay thao tác bật/tắt đột ngột. Fade nền, nội dung ECHO017/Cycle128, mốc12/38/56/70s, unscaled clock, owner và Skip/Replay/Menu giữ nguyên.

Checkpoint6files trước sửa ở Validation/Prompt07C1/Backup. LevelCompletionView,WatcherContactAnimator,EndingCredits.json và hai scene được đối chiếu byte-identical. Không đổi gameplay/AI/geometry/lighting/items/puzzles/audio/build settings; không thêm Canvas/EventSystem/package/asset tải ngoài. UI07B.2 còn lại không có lỗi mới rõ ràng để sửa an toàn nên giữ nguyên.

## Credits
EndingCredits.json vẫn có members[3] chỉnh sửa được, đánh dấu ĐIỀN TÊN/VAI TRÒ, không tên giả/credit âm thanh giả; không xóa mục đang chờ. Đã xem ảnh credits GameView1366×768 sau chỉnh: không cắt/chồng chữ, hai nút rõ và đồng nhất.

## Kiểm tra đã chạy
- Compile thành công, scriptCompilationFailed=False.
- **5/5 EditMode** Ending07CEditTests PASS,3.5513s.
- **9/9 PlayMode** Ending07CPlayTests + MenuFlow07B2PlayTests PASS,18.7842s: locked/valid exit, unscaled time, phases,Skip/Esc,Replay,camera restore,GameOver separation,Menu và actual Start freshworld.
- Native UI spot-check1366×768: Inventory,Inspect,Credits đều0layout issues. Fixture dùng pickup API/cửa thật, không phải full route. Scheduler kiểm tra alpha tại45.5/46/54.5/55s lần lượt0.5/0/0.5/1; nhãn Menu/Replay23px,460×62.
- Native Watcher probe cuối24.1065s: đi/chạy/rẽ/dừng đều quan sát được,2917pose frames, contact initialized, residual ground cuối0/0; xem ảnh Chase thật. Không phát hiện lỗi cục bộ mới đủ cơ sở sửa an toàn; **không sửa animation/AI**. QA fixture có setup pose/Warp riêng, không phải tuyến chơi.
- Bộ quan sát QA đầu chọn nhầm contact component ở root, phát sinh NullReference trong callback tạm; đã sửa lookup tới component con và chạy lại. Không phải lỗi runtime game. Không chủ động Clear Console; Play mới có ClearOnPlay của Editor.
- Console cuối truy vấn **0error/0warning**; Hospital validator0issues/missing scripts/broken prefabs. Play stopped,scene clean,GameView restored.
- **Không chạy lại251/12toàn bộ hoặc112-step route**; các số baseline07C là lịch sử, không nhận là kiểm thử mới.

## Giới hạn / bàn giao
Chỉ hai ảnh mới (credits1366 và Watcher), log/test JSON ở Validation/Prompt07C1. Chưa kiểm tra Windows/FPS/GC/input vật lý hoặc duyệt lại cinematic70s thời gian thật trong lượt lite; không cần thiết cho chỉnh chữ/fade nhỏ. Tên nhóm/thành viên,licensed audio và giới hạn character mesh đã biết vẫn pending. Có thể tiếp tục08A trên baseline này; chưa gọi release-ready.
