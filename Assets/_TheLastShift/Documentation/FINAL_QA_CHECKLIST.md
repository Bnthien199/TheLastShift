# FINAL QA — 08B

22/10/2026. **PARTIAL — ReleaseCandidate, chưa release-ready.** Các ô Windows bên dưới chỉ đánh dấu khi đã thử bản executable; không lấy kết quả Editor thay thế.

## Đã xác minh trong 08B

- [x] Windows x64 non-Development build thật, đủ exe/data/runtime; hai scene đúng thứ tự.
- [x] MainMenu tiếng Việt, Help mở/đóng bằng chuột, Quit kết thúc tiến trình.
- [x] Start/double-click Start vào Reception; hình ảnh không đen hoàn toàn hoặc pink.
- [x] Đủ 20 clip, NavMesh và runtime assemblies có trong build; không đóng gói test/editor assemblies.
- [x] 254/254 EditMode và 20/20 PlayMode; route Editor 112/112 bằng CharacterController/raycast thực, không inject item/flag.
- [x] Ending Editor chạy tự nhiên 70s; 3 Replay/Skip; Menu và new-game reset.
- [x] Cảnh lưu 998 objects, 705 renderers, 21 lights, 16 sources, 1 listener, 0 missing script.
- [x] ZIP CRC và SHA-256 mỗi entry đối chiếu tệp gốc (xem PackageIntegrity.json).

## Cần kiểm tra trực tiếp bản Windows

- [ ] Help → Esc; Start → WASD, chuột, Shift, Tab mở/đóng nhiều lần, Esc và bắt lại chuột.
- [ ] Spawn Reception, inventory trống, điện chưa bật, Watcher Dormant; không overlay/audio cũ.
- [ ] Thử cửa thoát thiếu escape_key, generator thiếu fuse và keypad mã sai.
- [ ] Nhặt flashlight → Security102/keycard → Archive103/Fuse01 → Engineering104/Fuse02.
- [ ] Lắp hai fuse, bật generator; quan sát đèn/diffuser/corridor/flashlight đúng bản đã duyệt.
- [ ] Lên tầng 2, Inspect hồ sơ ECHO-017 ở201, đóng bằng phím hỗ trợ.
- [ ] Reveal202, Patrol/Alert/Chase/Search thật; NavMesh hợp lệ, không teleport/foot penetration lớn.
- [ ] Keypad203 mã1408 → Control204/console → Room205/ECHO material → escape_key.
- [ ] Trở lại tầng1 → cửa chính → Completion đúng tiến trình, không inject flag hoặc item.
- [ ] Bị bắt → GameOver → Retry: reset toàn thế giới/input/cursor/pickup/power/Watcher/audio.
- [ ] Nghe ambience 5 vùng, generator, doors, fuse, keypad, Watcher, Caught và cinematic.
- [ ] ECHO-017 đủ4phase/Cycle128/Reception shot/70s dù timeScale0; Skip, Replay nhiều lần.
- [ ] Credits đọc được, Menu về timeScale1; Start tạo thế giới sạch; không stale audio dưới Credits.
- [ ] Điền tên nhóm/ba thành viên khi có dữ liệu thật; không bịa tên.
- [ ] Điều tra thông báo NavMesh lúc khởi tạo, xác minh agent di chuyển được trong player.

## Benchmark / stability còn thiếu

- [ ] 1920×1080 và1366×768, PC quality/VSync/target đã ghi: warmup, ít nhất30s mỗi cảnh đại diện.
- [ ] Menu, Reception, corridor flashlight off/on, Engineering powered, Floor2, Patrol, Chase, Inventory/Inspect, ending, Credits.
- [ ] Frame average/median/P95/P99 và FPS/lows từ trace hợp lệ; không suy từ CPU process.
- [ ] 20–30 phút gồm transition, overlay, doors, encounter, Retry, Completion/Replay/Menu/Start.
- [ ] Theo dõi memory trend, crash/log, duplicate component, input/audio leak và frame degradation.
- [ ] Chỉ công bố release-ready sau khi giải quyết/xác minh các rủi ro MAJOR/BLOCKER và toàn bộ tiêu chí bắt buộc.
