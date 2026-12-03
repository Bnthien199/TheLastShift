# PROMPT 10C.2 — SUBJECT 017

Ngày 28/10/2026 · Unity 6000.5.6f1 / URP 17.5.

**Tổng thể BLOCKED tại kiểm tra khoảng trống. Đã thực hiện điều kiện dừng của prompt: không thu nhỏ prefab, không cho chi xuyên tường để triển khai AI.**

| Hạng mục | Trạng thái thực tế |
|---|---|
| NAVIGATION | **BLOCKED** — gait hiện tại va khung cửa. Chưa tạo/bake surface hay agent tầng 3; chưa có complete-path/movement PASS cho SUBJECT 017. |
| AI | **BLOCKED / chưa triển khai** — chưa có reveal event, noise detection, patrol/chase/search/return/catch trong gameplay. |
| ANIMATION | **PARTIAL** — sáu clip cũ vẫn đạt kiểm thử độc lập; Crawl/FastCrawl không qua cửa an toàn trên các tuyến thử. Chưa chứng nhận đồng bộ agent, turns, stopping hoặc pause của enemy tích hợp. |
| GAMEPLAY REGRESSION | **PASS trong phạm vi đã chạy** — 23/23 EditMode, 6/6 PlayMode hồi quy và đường native 160/160 bước. |
| PERFORMANCE | **NOT VERIFIED** — chưa có hai hệ AI chạy cùng nhau; không dùng benchmark animator 10C.1 làm kết quả dual-enemy/FPS. |

## Checkpoint và bảo toàn

Checkpoint nguồn đầy đủ: `Checkpoints/Prompt10C2_20261028_Before/ProjectSource.zip`.

- Bao gồm Assets, Packages, ProjectSettings, UserSettings và root metadata: **5.903 tệp**, 1.029.083.871 byte nguồn; ZIP 1.031.793.108 byte, CRC PASS. Library/Temp/Logs và bản Windows có sẵn không nằm trong checkpoint nguồn.
- SHA-256 ZIP: `5e739643c7064cccef9dc3e56bf2360ba4d3976bea2d83b968488128f4dc8b74`.
- Sau kiểm tra, **5.903/5.903 tệp cũ giống hệt checkpoint theo SHA-256**. Test cũ ghi đè ba ảnh/log 10B.6 và thay tùy chọn Editor; đã sao lưu kết quả mới sang `Validation/Prompt10C2/Regression/Traversal/`, rồi phục hồi đúng các bản cũ từ ZIP. Xem `ProtectedFilesVerification.json`.
- HospitalLevel, Watcher/prefab/animation/NavMesh tầng 2, source SUBJECT 017, sáu clip, puzzles, inventory, audio/preferences, credits, Build Settings và **30 power circuits / 33 lights** giữ nguyên. Không có enemy mới trong scene production. Không build Windows/FinalSubmission.

## Số đo và blocker

Prefab chưa có collider gameplay. Đã phân loại vertex theo skin weights để đo thân/đầu riêng, không lấy toàn bộ tầm vươn chi làm bán kính agent:

- Envelope thân + đầu khi bò: rộng khoảng **1,20 m**, dài **2,19 m**; vùng thân cao khoảng 1,02 m, đỉnh cao khoảng **1,47 m** so với root. Tâm thân lệch về trước và trái; không thể coi đó là capsule đặt đúng root mà không kiểm tra bổ sung.
- Envelope vertex thực của toàn bộ chi: khoảng **2,21 m Crawl / 2,25 m FastCrawl**. Con số khoảng 2,42 m ở 10C.1 là bounds bảo thủ của mesh, không phải bán kính thân.
- Cửa 301/302/304 thông thủy **2,20 m**. Tường cửa 303 có gap rộng hơn nhưng hai collider khung cửa vẫn chừa **2,20 m**; chiều cao thông thủy 2,70 m.
- Điểm 303: 96 pose Crawl/FastCrawl tại root thử `(10.5, 8.01, 9)`, yaw 180° không chạm solid được kiểm tra. Marker gốc `(10.5, 8.3, 9)` không đổi. Đây chỉ là kiểm tra hình học điểm xuất hiện, chưa phải spawn recovery/NavMesh PASS.
- Quét 48 pose/gait, hai hướng qua cửa, tám pha vào cửa, bước tuyến 5 cm: **128/128 trường hợp đi giữa cửa có va chạm**. Kiểm tra lệch tâm cho thấy không có một offset cố định giữ được khoảng hở kỹ thuật 2 cm suốt các lượt thử. Một số pha có khe rất nhỏ nếu bỏ khoảng hở; không đủ để kết luận đi qua an toàn khi đổi pha/quay/chase.

**Tái hiện trong native PlayMode với scale (1,1,1), Animator thực và root dịch theo nhịp clip:**

| Ca | Di chuyển trước chạm | Collider / vị trí | Kết quả |
|---|---:|---|---|
| Crawl giữa cửa 302 | 2,126 m | `Doorway302_Jamb-1`; root `(2.5, 8.01, 0.62615)`; upper arm trái | Vertex vào khung khoảng **2,09 mm** tại lần dừng đầu tiên. |
| FastCrawl lệch tâm +9 cm, pha đầu 0,625 | 2,249 m | Cùng jamb; root `(2.59, 8.01, 0.74889)`; elbow trái | **15 vertex** trong collider; sâu nhất **21,11 mm**. |

Hai probe là kiểm tra di chuyển tạm thời, **không phải NavMeshAgent hay AI**. Chúng dừng khi phát hiện va chạm. Hai bài test tái hiện đều PASS vì tìm đúng blocker; điều đó không có nghĩa navigation PASS. Đây không phải chứng minh mọi đường cong đều bất khả thi, mà là bằng chứng prefab/gait hiện tại chưa đủ an toàn trên các tuyến đại diện. Không thay radius để bỏ qua phần mesh va tường.

## Audit hệ thống và phần chưa chạy

- Player hiện đi 3 m/s, sprint 5 m/s; chưa có crouch hoặc nút/chế độ slow-walk riêng. Không tạo hoặc tuyên bố có crouch. Chưa thấy bus gameplay noise từ player; event Footfall hiện hữu thuộc Watcher presentation, không thay thế tín hiệu tiếng động của player.
- Watcher dùng surface riêng `WatcherNavigation_Floor02`, agent type `-1372625422`, NavMeshData GUID `9c3f7a5e50343fe41a14f4879f015739`; không sửa/bake lại.
- GameOver hiện do UIStateManager và WatcherGameOverView sở hữu, Retry/Menu đã có. Chưa nối thêm catch/audio/terminal owner cho SUBJECT 017.
- Reveal một lần, các state AI, hearing theo vận tốc/attenuation, close vision, thoát chase, chống xuống tầng 2, SFX preferences và restart enemy: **chưa kiểm thử vì dừng trước tích hợp**. Không có kết quả giả lập được gọi là AI PASS.
- CC BY 4.0 của DM-913 và attribution gốc giữ nguyên; bản sao ghi công kèm bằng chứng ở `EvidenceAttribution.md`. Chưa đưa model vào playable game nên chưa đổi EndingCredits. Khi triển khai thực tế phải thêm ghi công vào credits phù hợp, giữ narrative/timing/audio credits.

## Kiểm tra và bằng chứng

- **23/23 EditMode PASS**, 6,53 s: rig/clip/skin/loop và các bảo vệ scene 10B.6.
- **6/6 PlayMode hồi quy PASS**, 183,94 s tổng test: Watcher native patrol/footsteps; exit và Completion khi không thăm tầng 3 trong ca fresh-scene; Esc-to-Credits bằng Input System native; ưu tiên overlay/Pause; đi lại tầng 3 và critical route. Full route **160/160 bước**, log ghi **165,0247 s**, có Watcher Chase/Search/Patrol và Completion cuối tuyến.
- **2/2 PlayMode tái hiện blocker PASS**, 15,01 s tổng test. Không tính chúng thành test AI/navigation thành công.
- Không chạy toàn bộ test suite; vấn đề assertion snapshot 10B.5 đã ghi ở 10C.1 vẫn nằm ngoài phạm vi sửa. Không đổi test cũ để che lỗi.
- Compile cuối thành công, Console hiện tại 0 error/warning; scene audit 0 missing scripts, 0 broken prefab. Lỗi serializer ở bài test mới trong lượt compile đầu đã sửa bằng JsonUtility, không thêm package/asmdef dependency.

Bằng chứng trong `Assets/_TheLastShift/Documentation/Validation/Prompt10C2/`:

- `Floor03_ClearanceOverview.png`: footprint collider/floor thực; tuyến màu cam là tuyến yêu cầu, **chưa phải complete NavMesh paths**.
- `Subject017_ClearanceContactSheet.png`: ảnh native và ảnh dựng lại contact với vật liệu unlit/khối collider đỏ, có nhãn chẩn đoán. Ảnh chẩn đoán không phải ánh sáng gameplay hay bằng chứng enemy đã playable.
- `NativeClearance_*.json/.csv/.png`, `DiagnosticClearance_*.png`, `DoorClearanceSweep.json/.csv`, `PortalOffsetFeasibility.json`, `SpawnClearance.json`, `SkinSamples.bin` và metadata lưu số đo/probe.
- `EditModeResults.json`, `RegressionResults.json`, `ClearanceTestResults.json`, `Regression/Traversal/` lưu kết quả chạy lần này. Không có video chase thực vì AI chưa được triển khai; không dùng video preview 10C.1 làm video gameplay.

Tệp mới có mã: chỉ `Tests/PlayMode/Subject017Clearance10C2PlayTests.cs` và meta. Các thay đổi khác là checkpoint, báo cáo, dữ liệu/ảnh chẩn đoán; không có thay đổi mã production.

**Bước cần giải quyết trước khi tiếp tục 10C.2:** tạo variant animation tích hợp có tư thế thu tay/gối qua cửa, giữ nguyên source và scale 1. Mốc thử ban đầu có thể là bề ngang pose qua cửa không quá 2,10 m để dành 5 cm mỗi bên cửa 2,20 m; vẫn phải kiểm tra lại toàn bộ chuyển pha, props, quay và route. Sau khi variant qua gate mới chốt collider/agent, bake surface tầng 3 riêng, thử complete paths + movement và triển khai AI. Không tự sửa layout hoặc thu nhỏ nhân vật trong lượt này.
