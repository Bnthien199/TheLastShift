# PROMPT 08A.1A / 08A.1 — Âm thanh

Ngày 21/10/2026. **Đã thu thập, import và tích hợp 20 clip CC0. Mix chờ người chơi nghe duyệt.**

## Thay đổi

- Tải từ trang chính thức Kenney và OpenGameArt, xác minh CC0 trên từng trang; lưu bằng chứng giấy phép. Chỉ nhập 20 tệp WAV được chọn, không đưa cả gói vào Assets.
- Có 5 bước chân concrete, cửa mở/đóng, fuse latch, keypad đúng/sai, motor engage, motor loop, thiết bị điện, tiếng thở, Alert/Chase/GameOver, memory/title transition và drone dài.
- Xử lý mono cho âm thanh vị trí, giảm peak tối đa 0.75, fade mép; crossfade vòng lặp đã ghi trong manifest. Giữ sample rate gốc. Drone dài Streaming/Vorbis; hiệu ứng ngắn PCM/DecompressOnLoad.
- `Resources/HospitalAudioLibrary.asset` lưu đủ 20 tham chiếu. Mô-đun `Runtime/Audio/` gán vào slot sẵn có khi HospitalLevel tải: EnvironmentAudioController sở hữu cue; WatcherAudioController sở hữu tiếp đất và tiếng thở. Binding chỉ chạy khi tải scene, không reflection từng frame hoặc đăng ký thêm sự kiện gameplay.
- Giữ 16 AudioSources, 1 AudioListener. Cue thế giới/Watcher dùng cấu hình 3D sẵn có, Doppler 0. Không thay đổi AI, tốc độ, mesh, đèn, cửa, puzzle hay tiến trình.
- Ending dùng lại nguồn ambience: bắt đầu fade sau mốc 0.3 giây, theo clock unscaled; memory/title cue theo phase, Skip/Credits/Menu dừng, Replay khởi động lại. Không đổi timeline 70 giây hoặc quyền sở hữu completion.
- Credits runtime có dòng ghi công tự nguyện CC0; giữ nguyên ba trường thành viên chưa điền và không bịa tên.

## Tệp thêm

- `Audio/{Ambience,Interactions,Watcher,Cinematic}/`: 20 WAV và metadata Unity.
- `Runtime/Audio/`: HospitalAudioLibrary.cs, ApprovedAudioInstaller.cs, EndingAudioPresentation.cs, TheLastShift.Audio.asmdef.
- `Resources/HospitalAudioLibrary.asset`.
- `Tests/EditMode/AudioAcquisition08A1EditTests.cs`, `Tests/PlayMode/AudioAcquisition08A1PlayTests.cs`.
- `Documentation/AudioLicenses.md`, `AudioAssetManifest.csv`, báo cáo này và `Validation/Prompt08A1/` (checkpoint, giấy phép, signal QC, XML, kiểm tra nguyên trạng).

Scene, nguồn hai audio controller, EchoEndingSequence và EndingCredits.json **không thay đổi**, đã đối chiếu byte với checkpoint. Installer là lớp cấu hình tương thích cho các slot private hiện có; nếu đổi tên slot sau này phải cập nhật lớp binding.

## Kiểm tra

- Giải mã 20/20 tệp: dữ liệu hữu hạn, không im lặng, peak ≤0.75; SHA-256 từng tệp nhập khớp manifest. Unity nhận 20/20 AudioClip, đủ tham chiếu, không slot thiếu.
- Lượt EditMode tổng: 251 bài cũ PASS; 1/3 bài mới PASS, 2 bài mới phát hiện tối ưu sample rate xuống thấp và sai kiểu tên property trong phép duyệt tham chiếu. Đã giữ sample rate gốc và sửa phép duyệt của test; chạy lại **3/3 bài mới PASS**. Không sửa assertion hoặc test cũ.
- **17/17 PlayMode PASS**, gồm 14 bài hồi quy và 3 bài mới: tiếp đất Patrol thật phát bước chân và dừng khi đứng yên; fuse/generator/cửa/keypad phát cue đúng sự kiện; ending unscaled, Skip/Replay/Menu và giải phóng audio. Các bài Menu/GameOver/Retry/ending cũ đều PASS.
- Console cuối: 0 error, 0 warning. HospitalLevel mở ở EditMode, scene không dirty; asset đã lưu. Không chạy lại tuyến 112 bước vì không phát hiện hồi quy gameplay.

## Giới hạn / bước tiếp

- Chưa duyệt bằng tai: cân bằng âm lượng, độ liền vòng lặp, sắc thái tiếng thở/Chase và độ nặng cửa cần nghe trong game. Không coi kiểm tra phát clip là phê duyệt mix.
- Hospital/corridor dùng chung psychological drone; Operating Theater dùng nền thiết bị, Engineering dùng motor. Chưa có bản thu hiện trường bệnh viện riêng.
- Generator engage là fade-in từ bản ghi motor loop, không phải bản ghi ignition thật. Các biến thể bước chân ngắn chưa phải foley riêng cho Watcher.
- Loại piano_sting.mp3 do thực tế là QuickTime container. Freesound Generator.wav của Ohrwurm có CC0 nhưng yêu cầu login, không tải hoặc vượt hạn chế; trang tải thủ công tùy chọn trong AudioLicenses.md. Không có tệp bắt buộc cần tải thủ công để chạy cấu hình hiện tại.
- Sẵn sàng nghe duyệt 08A.1 rồi sang build/QA độc lập 08B; chưa tuyên bố chất lượng mix hoặc performance bản standalone đã được phê duyệt.
