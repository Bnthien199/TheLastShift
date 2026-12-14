# THE LAST SHIFT

THE LAST SHIFT là đồ án kinh dị tâm lý giáo dục dành cho sinh viên từ 18 tuổi. Trong ca trực tại một bệnh viện bị bỏ hoang, người chơi khôi phục điện, lần theo hồ sơ ECHO-017 và giải mã các manh mối để thoát ra. The Watcher và Subject 017 tạo áp lực trong lúc khám phá. Tầng nghiên cứu là khu vực khám phá tùy chọn.

Game hiện có khám phá góc nhìn thứ nhất, đèn pin, vật phẩm, hồ sơ, khóa mã, truy đuổi và kết thúc ECHO-017. Định hướng học qua trò chơi kết hợp STEM, suy luận logic và AI. Các nhiệm vụ AR, nhận diện vật thể và chức năng theo dõi học tập thuộc lộ trình phát triển.

## Công nghệ và môi trường

| Trạng thái | Công nghệ |
|---|---|
| Đã dùng | Unity **6000.5.6f1**, C#, URP **17.5.0**, Input System **1.20.0**, AI Navigation **2.0.14**, glTFast **6.20.0** |
| Kế hoạch | AR Foundation và ARCore cho nhiệm vụ camera Android. Python và học sâu cho thử nghiệm nhận diện. ONNX cho trao đổi mô hình. Cloud và Docker thuộc phần tích hợp về sau. Phiên bản các công nghệ ở hàng này chưa chốt. |

Cài Unity Hub và đúng phiên bản Editor, Git, Git LFS và IDE C# (Visual Studio hoặc Rider). Khoa cần Android Build Support cùng SDK, NDK và OpenJDK từ Unity Hub. Trường dùng môi trường Python riêng cho huấn luyện và chốt phiên bản sau thử nghiệm tương thích. Unity cần tải dependencies trong `Packages/manifest.json` theo `Packages/packages-lock.json` khi mở lần đầu.

## Tải và chạy

Kho GitHub của nhóm ở chế độ Private. Dùng đúng tài khoản đã nhận lời mời và chấp nhận lời mời trước khi clone. Nếu Git Credential Manager yêu cầu đăng nhập, chạy `git credential-manager github login --browser` rồi hoàn tất trên trang GitHub chính thức. Giữ mật khẩu và token trong trình quản lý thông tin xác thực trên máy. Các lệnh dưới đây áp dụng khi baseline và các nhánh đã có trên kho.

```bash
git lfs install
git clone https://github.com/Bnthien199/TheLastShift.git
cd TheLastShift
git lfs pull
```

Khoa chạy `git switch feature/ar`. Trường chạy `git switch feature/deep-learning`. Trưởng nhóm dùng `git switch fix/stability`. Trong Unity Hub, chọn Add và trỏ tới thư mục vừa clone có đủ `Assets`, `Packages` và `ProjectSettings`. Đợi Unity tải package, nhập tài sản và biên dịch. Mở `Assets/_TheLastShift/Scenes/MainMenu.unity`, bấm Play rồi chọn **Bắt đầu ca trực**. Game tự nạp `HospitalLevel`.

| Điều khiển | Thao tác |
|---|---|
| W, A, S, D | Di chuyển |
| Chuột | Nhìn xung quanh |
| Shift trái hoặc phải | Giữ để chạy nhanh |
| E | Tương tác. Hướng vào hồ sơ trong màn chơi và nhấn E để mở Inspect |
| F | Bật hoặc tắt đèn pin |
| Tab | Mở hoặc đóng túi đồ |
| Esc | Đóng lớp giao diện hiện tại, tạm dừng hoặc tiếp tục. Trong đoạn kết, Esc chuyển tới phần ghi công |

Mở **Cài đặt** từ menu chính hoặc menu tạm dừng. Trang **Chuột / Hình ảnh** có độ nhạy chuột, bộ đếm và giới hạn FPS, VSync, độ phân giải, chế độ màn hình, chất lượng, bóng và tỉ lệ render. Phần âm thanh có Master, Ambience và SFX.

## Phân công

| Thành viên | Nhánh | Phạm vi và bàn giao |
|---|---|---|
| Bùi Ngọc Thiện · trưởng nhóm | `fix/stability` | Gameplay chính, ổn định, hiệu năng, FPS, VSync, độ nhạy chuột và Phase 00.2. Phụ trách ECHO Research Journal, Learning Dashboard, Cloud, Docker, tích hợp PR và nghiệm thu cuối. |
| Cù Đức Khoa | `feature/ar` | Scene và prefab AR độc lập, marker in được, tương tác 3D, kiểm thử Android, video, bản thử hoặc hướng dẫn build và hướng dẫn tích hợp. [Tài liệu AR](docs/AR_DUC_KHOA.md) |
| Vũ Xuân Trường | `feature/deep-learning` | Mã huấn luyện, dữ liệu và cách tái tạo, trọng số, ONNX, đánh giá và confusion matrix, scene inference độc lập, benchmark, video và hướng dẫn tích hợp. [Tài liệu học sâu](docs/DEEP_LEARNING_XUAN_TRUONG.md) |

Thống nhất hợp đồng dữ liệu trước khi tích hợp với scene chính. [Thiết kế giao tiếp](docs/INTEGRATION_CONTRACT.md)

## Làm việc với Git và Codex

`main` là baseline phát triển ban đầu. Ba nhánh làm việc cùng xuất phát từ `develop`. Thành viên chỉ push nhánh được giao và mở Pull Request vào `develop`. Trưởng nhóm kiểm tra trước khi merge và quản lý việc đưa thay đổi đã nghiệm thu lên `main`.

Ví dụ thao tác trên nhánh AR. Thay đường dẫn stage bằng đúng các tệp đã sửa và thêm các tệp `.meta` đi cùng asset mới.

```bash
git switch feature/ar
git pull --ff-only origin feature/ar
git status --short --branch
git diff
git add -- Assets/_TheLastShift/AR/EchoAR.unity Assets/_TheLastShift/AR/EchoAR.unity.meta
git diff --cached
git commit -m "Thêm scene thử nghiệm ECHO AR"
git push origin feature/ar
```

Trên GitHub, mở **Pull requests → New pull request**, chọn base `develop` và compare là nhánh của mình. Ghi mục đích, tệp chính, cách chạy và kết quả kiểm thử. Khi cần lấy thay đổi chung, làm sạch working tree, chạy `git fetch origin` rồi `git merge origin/develop` trên nhánh của mình. Nếu xung đột, dùng `git status` để xem tệp, thống nhất với người phụ trách, xử lý rồi stage đúng tệp và chạy `git merge --continue`. Dùng `git merge --abort` nếu cần quay về trước khi merge đang dang dở. Với scene, prefab và `.meta`, xác minh lại liên kết trong Unity sau khi giải quyết. Cấm force push và push trực tiếp lên `main` hoặc `develop`.

Trước khi giao việc cho Codex, yêu cầu kiểm tra nhánh và thay đổi chưa commit. Giới hạn chỉnh sửa trong phần được giao. Giữ thay đổi của người khác và các tệp `.meta`. Cấm tự merge hoặc commit thông tin đăng nhập. Kết thúc mỗi việc bằng danh sách tệp đổi, bài đã chạy và giới hạn của kết quả.


### Trưởng nhóm · Kiểm thử và tích hợp

Làm việc trên `fix/stability`. Mỗi sửa lỗi cần ghi cách tái hiện, kiểm thử trước và sau, rồi mở PR vào `develop`. Trước khi nghiệm thu, review riêng PR của Khoa và Trường, xác nhận hợp đồng dữ liệu, kiểm tra clone sạch và chạy tuyến chính từ MainMenu. Bàn giao báo cáo kiểm thử, kết quả tích hợp và baseline hoặc build ứng viên đã xác minh.

- [ ] Ghi kết quả biên dịch, smoke test và các lỗi tồn đọng.
- [ ] Xác minh các PR không sửa chéo phần dùng chung ngoài phạm vi đã thống nhất.
- [ ] Ghi commit và checklist phát hành trước khi đưa bản đã duyệt lên `main`.

> Prompt Codex cho trưởng nhóm. Kiểm tra nhánh fix/stability và thay đổi chưa commit. Đọc báo cáo độ ổn định mới nhất, tái hiện đúng lỗi được giao và chạy hồi quy liên quan. Báo tệp sửa, kết quả thực tế và điểm cần review. Chờ quyết định của trưởng nhóm trước khi merge hoặc phát hành.
## Trạng thái hiện tại

**GAMEPLAY READY** cho tuyến chơi hiện tại trên Windows. Người chơi đã xác nhận độ nhạy chuột, di chuyển, camera, FPS, VSync, âm thanh, tương tác và hành vi của cả hai địch. Hotfix 00.2B.1 tách vùng nhấn của ba nút Cài đặt và sửa đường quay lại từ trang Chuột / Hình ảnh. Bản Windows hotfix đã biên dịch và khởi động. Kiểm thử giao diện đạt 1/1 EditMode, 8/8 PlayMode và một bài bổ sung ở 2560×1440 trong Game View. [Báo cáo hotfix](PHASE00_2B1_UI_HOTFIX_REPORT.md)

Phase 00.F đã biên dịch và chạy lại tuyến ba tầng trên mã sau hotfix, đạt **190/190 bước** trong Unity PlayMode. Tuyến này đã tới Credits trong Windows QA của 00.2B. Ở lượt di chuyển 1080p giới hạn 60 FPS sau sửa VSync, trung bình đạt 59,96 FPS, 1% low đạt 56,80 FPS và P99 là 16,84 ms. Vẫn có một khung 57,38 ms khi Subject 017 xuất hiện. Nguyên nhân còn mở. Các đường dẫn Builds và Checkpoints trong báo cáo là bằng chứng lưu trên máy QA. [Báo cáo trải nghiệm và phân loại lỗi](PHASE00_2B_GAMEPLAY_EXPERIENCE_REPORT.md)

Phase 00.1 vẫn ghi **FAIL** trong lịch sử. Có 32/360 bài EditMode chưa đạt, gồm các đối chiếu snapshot, collider và ngân sách tài nguyên. Lượt PlayMode theo lớp ghi 40 đạt và 1 lỗi trong 41 bài có XML. Bài Esc mô phỏng trong Editor còn phụ thuộc focus. Nhóm tiếp tục theo dõi các mục này và nghiệm thu phát hành riêng. [Báo cáo khôi phục](Assets/_TheLastShift/Documentation/PHASE00_1_RECOVERY_REPORT.md)

Tài sản bên thứ ba tuân theo giấy phép riêng. [Giấy phép môi trường](Assets/_TheLastShift/Documentation/EnvironmentAssetLicenses.md) · [Giấy phép âm thanh](Assets/_TheLastShift/Documentation/AudioLicenses.md) · [Ghi công model Subject 017](Assets/_TheLastShift/Art/Subject017/Source/LesserCyclops_DM913/license.txt)

[Tài nguyên và giấy phép dùng trong nhóm](docs/THIRD_PARTY_NOTICES.md)
