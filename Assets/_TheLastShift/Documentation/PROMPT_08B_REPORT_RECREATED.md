# PROMPT 08B — BÁO CÁO TÁI TẠO

Tái tạo ngày 22/10/2026 từ bản nội dung dự phòng và bằng chứng đã lưu của lượt 08B. Không chạy lại build hoặc kiểm thử trong lần tái tạo báo cáo này.

22/10/2026 (Asia/Bangkok). **Tổng thể PARTIAL — chưa release-ready.** Đã tạo và chạy Windows build thật; không thay bằng kết quả Editor. Những tiêu chí standalone chưa xác minh được giữ trạng thái pending.

## Build và baseline

- Unity6000.5.6f1, URP17.5.0; AMD Ryzen7 7735HS, RTX4050 Laptop, RAM31994MB. Đây là máy QA, không phải cấu hình tối thiểu đã chứng nhận.
- Giữ baseline07B.1 gameplay/lighting,07B.2 Watcher/UI,07C.1 ending polish và08A.2 audio. Người dùng xác nhận duyệt mix08A.2 trong chỉ dẫn08B; giữ ambienceGain1.45.
- Checkpoint cấu hình và source hashes tại `Validation/Prompt08B/Backup/`. **Không sửa production code, scene, prefab, NavMesh, WAV, AI, difficulty, timing hoặc mix.** Không có tối ưu suy đoán.
- Target StandaloneWindows64, PE x64; Mono2x, stripping Disabled, PC quality; VSync0/targetFrameRate−1 theo cấu hình hiện tại. Input System1.20; URP PC_RPAsset. Không đổi backend.
- BuildPipeline qua Unity MCP, clean_build/detailed_report, non-Development. Chỉ truyền MainMenu rồi HospitalLevel cho lần build này; SampleScene vẫn được giữ trong cấu hình Editor lịch sử nhưng không có trong player hai scene.
- **BUILD SUCCEEDED**: build job UTC21/10/2026 20:33:45–20:36:33,168,7s; BuildReport124573273bytes (~118,8MiB),0error/1warning CS0108: trường `EchoEndingSequence.tag` che `Component.tag`. Không sửa runtime chỉ để xóa warning cosmetic.
- Exe: `F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Builds/Windows/ReleaseCandidate/TheLastShift.exe` cùng `_Data/`, MonoBleedingEdge và DLL/runtime do Unity sinh. `level0`/`level1`, Runtime/Audio assemblies có thật; không đưa Editor/Test assemblies vào player.
- BuildResources xác nhận đủ20clip CC0, NavMesh WatcherFloor02 và font assets đã packed; tiếng Việt hiển thị trong menu thật.

## Kết quả phân biệt theo môi trường

| Tiêu chí | Kết quả08B |
|---|---|
| Build Windows x64 | PASS |
| Standalone launch/menu/scene smoke | PASS trong phạm vi đã thử |
| Standalone full playthrough | NOT VERIFIED |
| Standalone performance60FPS | NOT VERIFIED |
| Audio resources/reference | PASS; nghe/phát đủ cue standalone chưa xác minh |
| Credits content | PARTIAL: còn tên nhóm/3thành viên |
| Final release ready | NOT READY |

- Chạy chính executable non-Development ở1920×1080 fullscreen và1366×768 windowed. Ảnh thật của MainMenu, Help, Reception được lưu với nhãn Standalone; không dùng ảnh Editor thay cho Windows.
- MainMenu: tiếng Việt đọc được, Help mở/đóng bằng click, Quit kết thúc tiến trình, Start/double-click vàoReception. Không thấy pink material hoặc màn hình đen hoàn toàn trong phạm vi Reception. Scene load xong, tiến trình không crash trong các lượt smoke. Alt+F4 kết thúc phiên sạch.
- Input: click UI hoạt động; Esc/Tab do công cụ gửi chưa tạo được phản hồi đáng tin cậy. Người dùng trả lời chưa thể thử bàn phím thật. Vì thế **không xác nhận WASD/Tab/Esc/mouse-look**, không kết luận chắc chắn game input hỏng, không sửa binding theo suy đoán. Điều này giới hạn tuyến chơi standalone bằng công cụ hiện có.
- Log Windows có `Failed to create agent because there is no valid NavMesh` lúc khởi tạo HospitalLevel; NavMesh asset được packed. Chưa xác định agent chỉ chưa đăng ký ở thời điểm đó hay mất navigation thật; **phải xác minh Watcher runtime trước release**. Editor agent/path/Chase hoạt động không đủ để bỏ qua thông báo này. Không đổi NavMesh/AI khi chưa có root cause.
- Không quan sát managed initialization exception/crash trong log smoke; thông báo navigation nói trên được giữ trong danh sách rủi ro, không gọi runtime sạch hoàn toàn.

## Regression và gameplay

- **254/254 EditMode PASS**,0fail/skip, chạy đầy đủ trong08B (46,77s). **20/20 PlayMode PASS**,0fail/skip, chạy đầy đủ trong08B (57,99s). XML lưu riêng; không dùng số lịch sử làm kết quả mới, không cộng probe vào NUnit total.
- **112/112 route Editor PASS trong129,6745s**: di chuyển CharacterController theo frame thật, camera aim/raycast interaction và UI onClick, chờ motor cửa/AI. Không SetFlag, inject item, Warp hoặc teleport actor trong tuyến này. File QA route chỉ chỉnh assertion audio cũ từ "0clip im lặng" sang xác minh cue thật/owner dừng; không sửa test hoặc production.
- Route đi qua flashlight/keycard/fuses/generator/power/stairs/patient record/Watcher/1408/console/isolation/key/main exit/Completion; Chase/Search/Patrol và3horror cue một lần được kiểm tra. Điều khiển là tự động, không phải người chơi bằng bàn phím.
- Ending Editor chạy tự nhiên đến Credits ở elapsed70, timeScale0; observation ghi MemoryLoop38,17/FinalTitle56,00/Credits70. Ba lần Replay/Skip, Menu timeScale1 và double-Start tạo game sạch (inventory0,powerfalse,Dormant) PASS. Nội dung ECHO-017/Cycle128 không đổi.
- Suite kiểm tra GameOver/Retry, negative puzzle/exit, inventory/inspect, contact footsteps, audio lifecycle và menu/completion. Các kết quả này thuộc Editor. Standalone full-route/negative-path/Watcher/caught/Retry/power/flashlight/all-audio/ending/reset còn pending và có checklist riêng.
- Cảnh lưu:998objects,705renderers,21lights,16sources/1listener,0missing script; scene clean. Integrity đối chiếu baseline sources/scenes, byte NavMesh/prefab qua test cũ; không rebuild map.

## Performance và stability

- PresentMon có sẵn nhưng hai cách gọi capture trả exit1, không xuất frame CSV/stdout/stderr có nội dung. Không có median/P95/P99/FPS/lows hoặc GPU timing đáng tin. Không giả định60FPS, không suy frame time từ CPU process.
- Thu30s process CPU/memory tại Reception1080p và MainMenu/Reception768p; dữ liệu gốc và bảng tổng hợp ở PerformanceSummary.csv. Đây là mức sử dụng tiến trình, **không chứng nhận mượt/60FPS hoặc bottleneck CPU/GPU**. Editor đã dừng PlayMode khi lấy các mẫu này; các ứng dụng khác vẫn có trên máy.
- Chỉ xác minh hình ảnh/scene startup tại hai độ phân giải; chưa đo được đầy đủ11scenario A–K bằng frame trace. Không hạ độ phân giải âm thầm, không giảm ánh sáng/mesh/audio, không tối ưu khi chưa có chứng cứ định lượng.
- Phiên20–30phút có encounter/Retry/Completion lặp: **NOT TESTED**. Không gọi thời gian idle/Editor tests là long-session standalone. Chưa đủ dữ liệu kết luận không leak/degradation.

## Credits, đóng gói và bằng chứng

- `EndingCredits.json` còn các placeholder rõ ràng; không có tên thật mới. Giữ chúng, báo CREDITS CONTENT PARTIAL.20asset CC0 đối chiếu manifest/checksum; provenance/license evidence và credit tự nguyện có sẵn. Không tải thêm nội dung/đưa scratch downloads vào gói.
- `Builds/Windows/FinalSubmission/THE_LAST_SHIFT_Windows.zip` chứa toàn bộ runtime cần chạy, README và tài liệu audio. Chỉ loại folder do Unity ghi `*_BurstDebugInformation_DoNotShip`; giữ nguyên folder đó ở output gốc, không xóa DLL/data hoặc project.
- `BuildManifest.csv` ghi size/SHA256 từng tệp player. `PackageIntegrity.json` và `SHA256SUMS.txt` ghi hash exe/ZIP; CRC ZIP và hash của từng entry so với source được kiểm tra sau đóng gói. Kích thước/hashes cuối xem các tệp này.
- Gói ngoài ZIP gồm README_VI.txt,RELEASE_NOTES.txt,AudioLicenses.md,AudioAssetManifest.csv,QA_Summary.txt,BuildManifest.csv,SHA256SUMS.txt. Project source/caches/backup/log Editor không đưa vào ZIP.
- Tài liệu: FINAL_QA_CHECKLIST.md,RELEASE_NOTES_08B.md,PROJECT_STATUS.md đã cập nhật. Bằng chứng BuildResult/Resources,SceneValidation,RegressionResults,StandaloneLaunch,PerformanceSummary,ConsoleFinal,FinalQASummary và XML nằm trong `Assets/_TheLastShift/Documentation/Validation/Prompt08B/`.

## Rủi ro và việc cần làm trước release

1. **Có thể MAJOR / chưa xác định:** thông báo agent/NavMesh lúc khởi tạo player. Cần quan sát actual Watcher navigation, reveal/chase/search/caught; nếu lỗi thật, sửa tối thiểu và rebuild/retest.
2. **Thiếu kiểm chứng bắt buộc:** physical input và full standalone canonical route, audio/ending/Retry/reset. Chưa có căn cứ gắn nhãn PASS hoặc xác định BLOCKER từ keyboard injection thất bại.
3. **Performance/stability pending:** trace30s đại diện ởhaires và session20–30phút; chưa chứng nhận target60FPS hoặc minimum hardware.
4. **Content pending/MINOR:** tên credits; CS0108 cosmetic. Chỉ điền tên khi được cung cấp thật.

Giữ trạng thái **ReleaseCandidate/PARTIAL/NOT READY** cho đến khi các tiêu chí standalone bắt buộc được xác minh và không còn BLOCKER/MAJOR thật. Các đường dẫn executable,ZIP,manifest và checklist ở trên là deliverable thực; không tuyên bố hoàn tất full Windows QA.


## Đối chiếu bằng chứng khi tái tạo

- `EditModeResults.xml`: tổng 254, PASS 254, FAIL 0, skipped 0.
- `PlayModeResults.xml`: tổng 20, PASS 20, FAIL 0, skipped 0.

Gói Windows: **199 tệp**, 124,594,162 byte. ZIP: **50,195,009 byte**. Kết quả CRC: PASS; hash từng entry: PASS (bằng chứng của lần đóng gói08B).

- ZIP SHA-256: `43e1bf8f975b008f373578b2ff2d223521684c1dd4d365d4fc7050b495bb633b`
- EXE SHA-256: `e0f2357d8e9db65fc9f144e51124e3b366089de2d8496979070510e2282c8596`

### Process metrics đã thu trong08B

CPU/memory không phải FPS; không có frame-time median/P95/P99 hoặc GPU timing hợp lệ.

- MainMenu768_ProcessMetrics: 30.465 giây; working set 500.19–500.25 MiB; private max 742.68 MiB; CPU trung bình 10.46% trên16logical.
- Reception1080_ProcessMetrics: 30.432 giây; working set 583.2–583.21 MiB; private max 869.29 MiB; CPU trung bình 16.84% trên16logical.
- Reception768_ProcessMetrics: 30.433 giây; working set 548.46–572.74 MiB; private max 817.15 MiB; CPU trung bình 18.84% trên16logical.

### Khác biệt cấu hình được ghi nhận

51 kiểm tra source/scene/cấu hình giữ nguyên byte. ProjectSettings/ProjectSettings.asset có một thay đổi serialization: m_BuildTargetBatching từ danh sách rỗng thành Standalone StaticBatching=1/DynamicBatching=0. Không coi đây là tối ưu có speedup đã đo. Xem ProjectSettingsNormalization.txt và InitialBaselineComparison.txt.

**Kết luận giữ nguyên: PARTIAL / RELEASE CANDIDATE / NOT RELEASE-READY.** Cần xác minh input vật lý, full standalone route, thông báo NavMesh, audio/ending/Retry, frame-time và phiên chơi20–30phút trước khi duyệt phát hành.
