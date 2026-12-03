# THE LAST SHIFT — Quy trình nhóm
## Git
Audit không tìm thấy Git repository trong project hoặc thư mục cha. Đã chuẩn bị .gitignore; chưa tạo remote, commit hoặc push.
Quy trình người phụ trách repo thực hiện tại F:/Study/CongNgheMoi/CuoiKy/TheLastShift:
1. Kiểm tra checklist thủ công và đọc toàn bộ thay đổi.
2. Chạy git init -b main.
3. Chạy git add .gitignore Assets Packages ProjectSettings; kiểm tra git status và git diff --cached.
4. Commit baseline sau review; chỉ thêm remote được cả nhóm thống nhất. Không force push/reset history.
Giữ Assets và .meta đi cùng nhau, Packages/manifest.json, packages-lock.json, ProjectSettings. Không version Library/Temp/Obj/Logs/UserSettings/Build/Builds/IDE caches.
Visible Meta Files và ForceText đã được xác minh; không tạo lại .meta làm mất GUID. Thư mục trống trong Git được tái tạo qua folder .meta đã commit khi Unity import.

## Nhánh và người phụ trách
- main: bản đã tích hợp, compile và smoke test đạt; không làm việc trực tiếp hằng ngày.
- feature/<area>-<task>: thay đổi nhỏ theo hệ thống; PR được ít nhất một thành viên khác review thủ công.
- Technical A: movement/input/core/checkpoint; Technical B: interaction/puzzle/AI/navigation; support: asset/audio/UI/docs và hỗ trợ QA.
- Phân vai này là đề xuất; chốt tên người chịu trách nhiệm trong nhóm trước milestone.
- Commit message mô tả hành vi và mục đích; không commit generated IDE files, log hoặc thông tin bí mật.

## Scene và prefab
Chốt một người giữ quyền chỉnh HospitalLevel tại một thời điểm. Người khác chỉnh prefab riêng và gửi integration notes.
MenuRoot/UIRoot thuộc người làm UI; EnvironmentRoot/LightingRoot thuộc level owner; Player prefab thuộc controller owner; GameplayRoot do core owner điều phối.
Không cùng sửa một scene/prefab trên hai nhánh kéo dài. Không đổi GUID hoặc di chuyển tài nguyên không báo trước.
Dùng prefab overrides có chủ ý; review Apply/Revert trước save. Không merge scene YAML bằng cách chọn toàn bộ ours/theirs.
Khi xung đột, giữ bản sao an toàn, phối hợp chủ sở hữu, dùng UnityYAMLMerge nếu cấu hình; mở scene và xác minh references sau merge.

## Tích hợp
1. Cập nhật main vào feature theo quy ước nhóm, tránh thay lịch sử nhánh dùng chung.
2. Unity 6000.5.6f1; đợi Package Manager/import/compile xong.
3. Chạy TheLastShift.EditModeTests; kiểm tra Console và cả hai scene.
4. Chạy HospitalLevel: WASD/Shift/look/collision/cursor/focus; kiểm tra MainMenu khởi tạo.
5. Đọc diff, GUID/meta, build scene list và dependency mới; không tự tăng package version.
6. PR có phạm vi, kết quả test thực, hướng dẫn QA và rủi ro; review thủ công rồi merge.
7. Người tích hợp kiểm tra lại từ checkout sạch trước khi gắn milestone stable.
Build Windows chỉ khi milestone hoặc thay đổi build config cần kiểm chứng; build readiness không đồng nghĩa build thành công.

## Nhịp làm việc
4.5 tuần phát triển + 1.5 tuần QA/tối ưu/tài liệu. Mỗi ngày tích hợp thay đổi nhỏ; tránh để scene ownership khóa nhiều ngày.
Báo sớm blocker; không mở rộng ra hệ thống ngoài milestone. Lưu kết quả manual QA vào PROJECT_STATUS.md và PROMPT_01_REPORT.md.
