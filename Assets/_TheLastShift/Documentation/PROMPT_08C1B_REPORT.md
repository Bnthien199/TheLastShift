# PROMPT 08C.1B — Windows rebuild & verification

23/10/2026 (Asia/Bangkok). **BUILD PASS; standalone QA PARTIAL — chưa đủ điều kiện cập nhật gói phát hành.**

## Build thực tế
- Unity 6000.5.6f1, Windows x64, Mono, non-Development; MainMenu → HospitalLevel. Giữ cấu hình hiện có, không đưa SampleScene vào player.
- Build mới: `F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Builds/Windows/ReleaseCandidate08C1B/TheLastShift.exe`. Chạy cùng toàn bộ thư mục runtime đi kèm.
- Job `build-a59bea4f4e`, UTC 05:36:48–05:37:16; BuildReport **Succeeded**, 124.587.281 bytes, khoảng 27,7 giây, 0 error/1 warning CS0108 có sẵn tại EchoEndingSequence.tag.
- RuntimeInitializeOnLoads.json chứa AudioPreferences và PauseSettingsInstaller. SHA256 Runtime DLL mới `059cc03873e9345ff8c522f052f95be4b2595b09d8a5f909414f22f7cb28a65e`, khác bản 08B. Không dùng executable cũ để kiểm tra.
- 110 kiểm tra hash source/test/settings/scene trước và sau: khớp hoàn toàn sau khôi phục serialization preloadedAssets mà Input System tự thêm lúc build. Bản cấu hình tự sinh được lưu riêng. Không sửa gameplay, AI, NavMesh, lighting, audio mix, animation hay source production.
- Baseline 08C.1: 259/259 EditMode và 25/25 PlayMode PASS; không chạy lại bộ này vì không sửa mã. Không lấy kết quả Editor thay cho standalone.

## Kết quả trên executable mới
| Kiểm tra | Kết quả |
|---|---|
| Launch, MainMenu tiếng Việt, nút Cài đặt | PASS |
| Ba slider và phần trăm phản hồi chuột | PASS |
| Đóng/mở lại executable, giữ Master 58% / Ambience 40% / SFX 25% | PASS |
| Quay lại từ Settings, Start tải bệnh viện/Reception | PASS |
| Esc Gameplay → Pause → Resume | NOT VERIFIED |
| Watcher dừng/tiếp tục khi Pause | NOT VERIFIED |
| Tab/Inventory, Inspect/Puzzle rồi Esc đóng trước | NOT VERIFIED |
| Settings từ Pause, Esc Settings → Pause | NOT VERIFIED |
| Xác nhận mất tiến trình trước về MainMenu | NOT VERIFIED |
| GameOver/Retry; Completion/Skip/Replay/Menu | NOT VERIFIED |
| Âm lượng nghe thực tế và từng nhóm nguồn trên Windows | NOT VERIFIED |

Chuột hoạt động trên menu; phím Esc tự động không mở/đóng overlay, Tab không mở Inventory, kể cả thử lại sau lấy focus vùng chơi. Không đủ bằng chứng phân biệt giới hạn gửi phím của công cụ với lỗi nhận bàn phím thật. Người dùng trả lời chưa thể thử lúc này. Không kết luận standalone PASS hoặc lỗi gameplay chỉ từ việc gửi phím thất bại.

Sau QA đã trả PlayerPrefs âm lượng về 100%/100%/100% bằng dịch vụ AudioPreferences sẵn có; ambienceGain vẫn 1.45. Kiểm tra persistence nêu trên dùng hai lần chạy player riêng, không phải reload scene trong Editor.

## Log và NavMesh
- Lưu log thật tại `Documentation/Validation/Prompt08C1B/StandaloneSession1.log.txt` và `StandaloneSession2.log.txt`. Log xác nhận đường dẫn managed của bản ReleaseCandidate08C1B.
- Không thấy exception input/audio trong các đoạn đã thực thi. Không bao phủ phần gameplay chưa tới. Có thông báo D3D12 info queue 0x80004002.
- Sau tải Hospital vẫn xuất hiện một lần: **Failed to create agent because there is no valid NavMesh**.
- BuildReport xác nhận packed `Settings/Navigation/WatcherFloor02.asset`. Surface, dữ liệu và agent cùng type -1372625422; Editor SamplePosition tại spawn (-7.50, 4.01, 7.00) tìm được mesh trong 1m.
- Chưa xác minh agent phục hồi/di chuyển trong player. Thứ tự khởi tạo là giả thuyết, chưa đủ căn cứ sửa. Giữ cảnh báo này là release blocker; không rebake hoặc sửa AI.
- Console Editor cuối lượt: không lỗi, còn warning CS0108 nêu trên. Scene sạch, không dirty.

## ZIP / README / hash
- **Chưa cập nhật** ZIP, README và SHA256SUMS của FinalSubmission, đúng điều kiện chỉ cập nhật sau khi build mới qua QA.
- ZIP hiện tại vẫn là bản cũ, 50.195.009 bytes; SHA256 `43e1bf8f975b008f373578b2ff2d223521684c1dd4d365d4fc7050b495bb633b`. Không gọi ZIP đó là 08C.1.
- Manifest/hash build ứng viên phục vụ đối chiếu QA tại `Validation/Prompt08C1B/CandidateBuildManifest.csv` và `CandidateAndExistingReleaseHashes.txt`; đây không phải xác nhận phát hành.
- Thay đổi lượt này: thư mục build ứng viên mới, báo cáo này và chứng cứ Validation/Prompt08C1B. Không thêm tính năng.

## Kiểm tra thủ công còn cần
1. Mở đúng executable ReleaseCandidate08C1B; Start, thử WASD/chuột, Esc Pause/Resume; quan sát Watcher đang đi/chase dừng rồi tiếp tục.
2. Tab → Esc; mở tài liệu Inspect → Esc; mở puzzle → Esc: đóng overlay trước, Esc tiếp mới Pause.
3. Pause → Settings: kéo cả ba slider, nghe riêng ambience/SFX; Esc về Pause; thử tiếp tục.
4. Pause → Về menu: hủy rồi đồng ý; Start ca mới, thời gian/chuyển động bình thường.
5. GameOver → Retry; hoàn thành ECHO-017, Esc Skip, Replay và Menu.
6. Xác nhận Watcher thật sự đi được sau cảnh báo NavMesh; giữ Player.log của phiên này.
7. Khi các mục đạt, cập nhật README điều khiển Esc mới, đóng gói ZIP mới, đối chiếu hash từng tệp sau giải nén rồi mới thay FinalSubmission.

Blockers: bàn phím thật chưa được thử, các nhánh standalone phụ thuộc bàn phím chưa xác minh, cảnh báo NavMesh chưa có bằng chứng phục hồi. Không cần thay đổi scene hay hệ thống chỉ để vượt giới hạn công cụ.
