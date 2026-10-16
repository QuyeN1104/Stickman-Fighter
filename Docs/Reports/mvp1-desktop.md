# MVP 1 — Desktop verification

Ngày: 16/10/2026. Trạng thái: **bản Combat Lab desktop chạy được; chưa nghiệm thu mobile hoặc toàn bộ cổng M1 trong tài liệu 11–13**.

## Build và môi trường

- Unity 6000.3.16f1, Linux x86_64 non-development Player.
- Build ID `build_c4bdef093f88`: Succeeded, 0 errors, dung lượng theo BuildReport 93.437.882 bytes.
- Scene: `Assets/_Project/Scenes/CombatLab.unity`; 22 Rigidbody2D, 20 HingeJoint2D cho hai fighter.
- Máy thử hiển thị Intel UHD Graphics TGL GT1, Mesa OpenGL 4.6, desktop 1920×1080 @60 Hz; game window 1280×720.
- Warning build: Pipeline không có runtime config nên bị tắt trong Player. Không cần Pipeline để chơi.

## Bằng chứng

[Raw test/build results](mvp1-desktop-results.json), [đánh bằng pointer](mvp1-desktop-attacks.png), [guard trước dummy Jab](mvp1-desktop-guard.png).

| Kiểm tra | Kết quả / phạm vi |
|---|---|
| Rules EditMode | 13/13 pass: interpolation, gesture, active interval, validation, damage, effort |
| Physics integration | Summary 2/2 pass: standing/movement, ba đòn mỗi đòn một hit, guard giữ quá duration, clean reset; jump/crouch, physical loss of balance/recovery và light/heavy interruption |
| Reset regression | Assert tọa độ spawn ngay sau reset; không giữ vị trí physics từ đòn trước |
| Standalone startup | Mở Player, hiện hướng dẫn, Resume thành công |
| Keyboard | Di chuyển, Jab/Heavy/LowKick, Guard, Reset/Pause/F3 được thử bằng sự kiện bàn phím thật |
| Pointer | Click Jab và kéo lên Heavy trong uGUI thật; bộ đếm hit và HP đổi |
| Guard | Đổi dummy sang Jab qua Pause; ảnh ghi nhận 2 hit / 2 block, HP giảm ít và stamina giảm |
| FPS hiển thị | HUD khoảng 60 FPS ở các capture gameplay; đây là giá trị làm mượt, không phải benchmark p95/p99 |
| Runtime log | Không thấy NullReferenceException, MissingReferenceException hay exception gameplay trong lượt thử desktop |
| Bảo toàn workspace | SampleScene, manifest, package lock và ProjectSettings.asset khớp hash snapshot trước triển khai |

Các bài tích hợp dùng bước Physics2D thực trong test, không phải đo real-time rendering. Probe calibration trước regression cuối từng đo nhảy khoảng 0,67 m, cúi khoảng 0,20 m; không dùng các số probe này làm cam kết cho mọi cấu hình hoặc thiết bị.

## Những gì chưa được chứng minh

Chưa có Android module/thiết bị kết nối trong môi trường hiện tại; chưa tạo hoặc cài APK. Chưa đo touch-to-motion p95, frame presentation p95/p99, physics CPU budget trên điện thoại, nhiệt/throttling hoặc playtest 5 người. Mouse không chứng minh multi-touch trên điện thoại. Chưa chạy đủ bài soak 10 phút của QA.

Editor kỹ năng trong game, JSON custom, morphology, online và commerce chưa nằm trong bản này. Đây là bản để thử core logic và tuning semi-physical; chưa được đánh dấu đạt mọi tiêu chí MVP mobile.
