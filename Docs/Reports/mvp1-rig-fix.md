# Sửa độ mềm khớp và sức chịu lực chân — 2026-10-16

Unity 6000.3.16f1, Rigidbody2D/HingeJoint2D, physics 1/60 s. Phạm vi: prototype CombatLab; không phải nghiệm thu mobile hay mô phỏng giải phẫu hoàn chỉnh.

## Vấn đề và thay đổi

- Trước sửa, Staggered giảm cả chân, lực nâng và torque giữ thân xuống 35%. Hiện giữ 85% hỗ trợ chân/pelvis, 55% cân bằng torso; drive tay/cổ/eo còn 35%. Đòn mạnh vẫn ngắt skill, nhưng không làm chân lập tức mất phần lớn sức trụ.
- Chân trụ dùng Kp/Kd 18/0,3, torque cap 220, speed cap 480°/s, thay drive chung 24/0,6 và torque chân 135. Target stance có tốc độ chuyển hữu hạn. Chân đang thực hiện track kick vẫn dùng drive combat; chân còn lại tiếp tục trụ.
- Tay nghỉ dùng Kp/Kd 18/0,3, torque cap 63, speed/target cap 600°/s để nhường theo contact; track tấn công/guard dùng drive combat cũ. Thu tay/chân về stance không đổi target đột ngột.
- Support giữ tối đa 80 ms qua nhịp mất contact chân; không cho nhảy ngoài Grounded hay thêm lực nâng trong jump lock. Gait dựa tốc độ thực và không chồng lên pose cúi.
- Sửa vòng lặp cúi bị hủy vì chân tạm hở contact: cúi bắt đầu khi grounded, giữ tư thế đã nhận tới khi nhả nút/nhảy/đổi state.

Không thay damage, stamina, skill timings, timestep, khối lượng hay solver iterations. Các lực/torque vẫn có cap; Downed tiếp tục do mất tư thế vật lý kéo dài, không gán trực tiếp theo tên đòn/guard break.

## Kiểm chứng

Toàn bộ assembly **19/19 tests đạt**, 0 failed/0 skipped: [kết quả](mvp1-rig-tests.json). Danh sách leaf results của Pipeline mất một phần qua domain reload; summary là kết quả toàn lượt.

Bài `Lab_LegsKeepSupportDuringStaggerAndRepeatedTransitions` đã thất bại trước sửa vì Downed sau cú đẩy vừa khi đang choáng. Sau sửa, nhóm [3 integration tests](mvp1-rig-physics-tests.json) đạt:

- Cú đẩy đầu impulse 50 sau reactionScore 10: cả hai facing không Downed, pelvis luôn trên 0,55 m trong 3 s rồi về Normal.
- 10 chuỗi đổi hướng đi → cúi → đá: không tự Downed; khoảng cách anchors đo trong hệ tọa độ physics dưới 0,04 m, vị trí không NaN.
- Jump/landing, hạ pelvis khi cúi, lực đẩy mạnh gây ngã và phục hồi, idle, di chuyển/hãm, Jab/Heavy/LowKick, guard và reset vẫn đạt.

Impulse 50 là fixture calibration đặt lên đầu, không phải ngưỡng damage hoặc định nghĩa “đòn vừa” áp dụng cho mọi tình huống. Dữ liệu trước/sau: [baseline](mvp1-rig-baseline.json), [sau sửa](mvp1-rig-after.json). Cùng bài reactionScore 10 → impulse lên đầu, 120 tick ổn định trước tác động, 600 tick quan sát:

| Impulse | Torso nghiêng cực đại trước/sau | Downed trước/sau |
|---|---|---|
| 20 | 38,9° / 21,0° | Không / Không |
| 30 | 42,6° / 41,3° | Không / Không |
| 50 | 99,8° / 50,9° | Có / Không |
| 80 | 112,0° / 116,6° | Có / Có |
| 100 | 91,4° / 90,3° | Có / Có |

Tất cả lượt sau sửa về Normal cuối khoảng quan sát. Với impulse 50, pelvis thấp nhất tăng từ 0,129 lên 0,923 m. Lực quá lớn vẫn gây ngã; không chỉnh ngưỡng Downed để che mất thăng bằng. Ở impulse 80, native solver có khoảng hở anchors cực đại 0,043 m thoáng qua; chưa khẳng định zero joint separation dưới mọi tải.

Bản Linux build `build_1ed9ece8f2fa` **Succeeded**, 0 errors: [build report](mvp1-rig-build.json). Một cảnh báo cho biết Pipeline không bật trong Player; không ảnh hưởng runtime game. Console Editor có 0 errors. Archive `Builds/CombatLab-linux-x64.tar.gz` đã được tạo lại từ build này. Dấu vân tay source/tuning: [hashes](mvp1-rig-source-hashes.json).

## Thử bản mới

Mở `Assets/_Project/Scenes/CombatLab.unity`, Play → PLAY / RESUME. A/D đi, S cúi, Space nhảy, J/K/L đánh, I guard, R reset. Chọn dummy Jab/Sparring trong Pause để thử phản ứng thực.

## Giới hạn

Chưa kiểm tra trên điện thoại hoặc lấy đánh giá cảm giác từ người chơi trong đợt sửa này. Joint limits cơ học còn rộng cho hai facing; chưa có giới hạn giải phẫu một chiều hoàn chỉnh, foot placement/IK hoặc tự bước cứu thăng bằng. Thay đổi tập trung điều khiển khớp và sức trụ hiện có, cần chơi thử để chốt độ mềm và khả năng chống ngã.
