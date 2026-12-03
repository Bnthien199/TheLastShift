# PROMPT 08A.2 LITE — Tăng nền bệnh viện

22/10/2026 — Đã lưu điều chỉnh. **Chờ người dùng nghe duyệt mix.**

- Nguyên nhân: installer đặt nền 2D ở 0,10, nền hai tầng 0,075 và nền phòng 0,20. Nền phòng dùng 3D logarithmic, min/max 2/15 m; tại Reception cách nguồn tầng 1 khoảng 32,94 m nên lớp này suy hao mạnh. Nền bệnh viện 2D không bị suy hao khoảng cách. Không có mức nào gần trần 1,0; WAV đã có headroom, không cần tăng sample.
- Thêm cấu hình `HospitalAudioLibrary.ambienceGain = 1.45`: tăng 45% biên độ tuyến tính (~3,23 dB), clamp 0–1. Giữ nguyên attenuation và cân bằng tương đối; mọi lớp nền đang nghe đều được nhân cùng hệ số. Không khẳng định cảm nhận âm lượng tăng đúng 45%.

| Lớp | Cũ | Mới |
|---|---:|---:|
| Hospital 2D | 0,10 | 0,145 |
| Floor 1 / Floor 2 | 0,075 | 0,10875 |
| Engineering / Operating Theater | 0,20 | 0,29 |

- Fade rate 0,25 → 0,3625 để giữ thời gian chuyển vùng tương đương. Chỉ vùng ưu tiên được giữ target; vùng khác fade về 0. Không nhân gain lặp qua từng frame.
- GameOver dùng chung nguồn nền 2D: thành phần nhỏ `SharedAmbienceCueGain` trả nguồn về 0,10 trước callback phát sting Caught, giữ gain sting cũ 0,05. Nền chung trở về mức cũ trong GameOver. Ending vẫn tự sở hữu nguồn với volume tối đa 0,12 và one-shot scale 0,65, không nhận hệ số 1,45.
- Không tăng Watcher footsteps/breathing (source 0,55), Alert/Chase (source 0,50), cửa, generator start, fuse, keypad hoặc AudioListener. Không sửa WAV/import settings, AI, animation, NavMesh, đèn hoặc gameplay.

## Tệp

- Sửa: `Runtime/Audio/ApprovedAudioInstaller.cs`, `Runtime/Audio/HospitalAudioLibrary.cs`, `Resources/HospitalAudioLibrary.asset`.
- Thêm: `Runtime/Audio/SharedAmbienceCueGain.cs`, `Tests/PlayMode/AmbienceMix08A2PlayTests.cs`, báo cáo này và bằng chứng/checkpoint trong `Documentation/Validation/Prompt08A2/`.
- Đối chiếu checkpoint: EnvironmentAudioController, EndingAudioPresentation, HospitalLevel và MainMenu giữ nguyên byte. Scene không dirty, tài sản đã lưu.

## Xác nhận

- **8/8 PlayMode PASS**: A/B gain 1,00 và 1,45 tại Reception trước điện, corridor tầng 1, Engineering, corridor tầng 2, Operating Theater; Chase/Caught thực qua NavMesh/perception; Completion/Memory/Credits; hồi quy tương tác, bước chân, Retry và Skip/Replay/Menu.
- Target nền tăng đúng 1,45×, phát clip thật, fade đúng tốc độ; tại điểm ổn định chỉ có nền chung và một loop vùng. Mẫu output hữu hạn, peak lớn nhất đo trong lượt A/B cuối khoảng 0,0825 (<1); đây là phép đo mẫu, không phải kiểm định clipping mọi tình huống hoặc duyệt bằng tai.
- Vẫn 16 AudioSources / 1 AudioListener. GameOver source trở lại 0,10; ending source 0,12, Credits im lặng. Kiểm tra Caught chờ qua LateUpdate rồi Update theo thứ tự hiện có; không sửa hệ thống animation/audio Watcher.
- **3/3 EditMode audio PASS**: checksum đủ 20 WAV khớp manifest cũ, tham chiếu clip và metadata hợp lệ. Compile sạch, không lỗi/cảnh báo từ mã game; Console có cảnh báo kết nối MCP “WebSocket is not initialised” sau domain reload. Không chạy tuyến 112 bước vì không phát hiện hồi quy.
- Cần người dùng nghe lại 5 khu vực và tình huống Chase để duyệt độ rõ tương đối; lớp nền 3D vẫn yếu ở xa nguồn theo thiết kế hiện có. Chưa tuyên bố mix chủ quan được phê duyệt.

