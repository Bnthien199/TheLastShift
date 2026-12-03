# PROMPT 08C.1 — Pause & Audio Settings

Ngày chốt: 23/10/2026. **PASS trong Unity Editor; PARTIAL ở cấp phát hành Windows (chưa rebuild).**

## Chức năng
- Esc tại Gameplay mở Pause, timeScale=0; chặn di chuyển/nhìn/tương tác, Watcher và bộ đếm horror dừng. Tiếp tục trả timeScale=1, khôi phục input/con trỏ, giữ trạng thái ca trực.
- Inventory/Inspect/Puzzle đóng trước; Esc từ Settings về Pause, từ Pause tiếp tục. GameOver và quyền Esc-to-Credits của ending giữ nguyên.
- Về menu có xác nhận mất tiến trình; đồng ý khôi phục thời gian trước tải MainMenu.
- Cài đặt có tại MainMenu và Pause: Tổng/Âm nền/Hiệu ứng, phần trăm rõ, áp dụng ngay và lưu PlayerPrefs. Mặc định 100%; dữ liệu thiếu/ngoài miền/NaN/Infinity về mặc định.
- Master qua AudioListener; Ambience/SFX nhân với gain gốc, không cộng dồn. Giữ ambienceGain=1.45. Dùng nguồn có sẵn cho cinematic SFX để không bị mất khi tắt riêng âm nền; Credits/Skip dừng đúng nguồn.

## Tệp thay đổi
Các đường dẫn dưới đây thuộc Assets/_TheLastShift/:
- Mới: Runtime/Preferences/{AudioPreferences.cs, AudioSettingsPanel.cs, PauseSettingsView.cs, TheLastShift.Runtime.asmref}, cùng metadata Unity.
- Sửa: Scripts/UI/UIStateManager.cs; Scripts/Environment/{EnvironmentAudioController.cs, HospitalHorrorEvents.cs}; Scripts/AI/WatcherAudioController.cs.
- Sửa: Runtime/Audio/{ApprovedAudioInstaller.cs, EndingAudioPresentation.cs, SharedAmbienceCueGain.cs}.
- Test mới: Tests/EditMode/AudioPreferences08C1EditTests.cs; Tests/PlayMode/PauseAudio08C1PlayTests.cs.
- Test cập nhật: Tests/EditMode/{HospitalPresentationTests.cs, ContactAndUI07B2Tests.cs, Ending07CEditTests.cs}.
- Checkpoint trước sửa: Documentation/Validation/Prompt08C1/Backup/. Chứng cứ và snapshot phiên bản mới trong cùng thư mục validation.

## Kiểm thử thực chạy
- Compile thành công. Full EditMode: **259/259 PASS**; full PlayMode: **25/25 PASS**, không skip. XML: EditModeResults.xml và PlayModeResults.xml.
- Trước đó focused PlayMode: 16/16 PASS. Lượt EditMode đầu 258/259: một kiểm tra byte nguồn còn ghim audio ở 06B. Đã bổ sung snapshot 08C1 cho đúng 4 nguồn được phép đổi và 2 tệp test liên quan; không xóa assertion hay ghi đè snapshot cũ. Các ràng buộc scene/NavMesh còn nguyên.
- PlayMode kiểm tra Pause/Resume, vị trí/trạng thái Watcher và bộ đếm horror, đóng overlay, quyền terminal, xác nhận/menu, slider trên nguồn âm thực, không tích gain, lưu qua reload, GameOver/Retry và Skip/Replay/ending.
- Ví dụ gain: nền 0.145 × 40% = 0.058; bước chân 0.55 × 30% = 0.165; generator 0.5 × 30% = 0.15; Master kiểm tra 60%.
- Kiểm tra hiển thị native Editor: Pause.png, AudioSettings.png, MainMenu.png, MenuAudioSettings.png, ConfirmMenu-1.png. Không thấy chữ bị cắt/chồng tại 960×540.
- Hospital: 16 AudioSource, 1 AudioListener, 2 Canvas hiện hữu; không thêm EventSystem. Hai scene và HospitalAudioLibrary.asset khớp byte với checkpoint; scene kết thúc sạch, không dirty.
- Công cụ MCP chụp ảnh báo PlayerLoop recursion tại package ScreenshotUtility.cs:197. Đã xác minh stack trace; chạy lại Pause→Settings→Resume không chụp ảnh: Console 0 error/warning. Không sửa package ngoài phạm vi.

## Giới hạn / bước tiếp
- Chưa kiểm thử bàn phím vật lý và nghe chủ quan trên Windows cho 08C1; kiểm thử Editor sử dụng UI/Input/state qua test và MCP. Không tuyên bố mix nghe đã được duyệt.
- MainMenu vốn không phát âm; slider áp dụng ngay lên nguồn đang phát trong gameplay, không thêm âm preview.
- Không chạy lại tuyến thủ công 112 bước. Không sửa ánh sáng, AI/animation, NavMesh, dữ liệu inventory/puzzle, trigger/story/timing ending hoặc mix gốc.
- **Cần build lại Windows và kiểm thử executable mới** (Esc/WASD/Tab, xác nhận menu, persistence sau thoát/mở, GameOver/Retry, ending Skip/Replay/Menu). ReleaseCandidate 08B hiện tại chưa chứa 08C1.
