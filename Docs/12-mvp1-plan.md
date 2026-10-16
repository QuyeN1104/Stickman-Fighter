# 12 — Kế hoạch triển khai MVP 1

Trạng thái: **chưa bắt đầu triển khai**. Plan này tạo Combat Lab theo [11](11-mvp1-scope.md), không triển khai toàn bộ GDD. QA tương ứng: [13](13-qa-playtest.md).

## 1. Giả định lập kế hoạch

Một người triển khai, Unity/C# cơ bản, có máy Android và môi trường build. Ước lượng **13–17 ngày công gồm dự phòng**, không là deadline hai tuần lịch. Nếu có sẵn rig tốt và công cụ build có thể nhanh hơn; nếu calibration không đạt phải đổi lịch theo cổng kiểm chứng.

Một ngày công là khoảng 6 giờ tập trung triển khai/kiểm tra. Không giả định nhiều người hoặc agent làm song song. Mỗi block kết thúc bằng phiên bản vẫn chạy; ghi tuning/build ID trước khi chuyển block.

Chỉ thay file trong scope gameplay cần làm. Repo hiện có thay đổi chưa commit; trước khi viết code kiểm tra diff và bảo toàn thử nghiệm của người dùng, không reset/checkout toàn repo.

## 2. Backlog theo phụ thuộc

| ID | Ước lượng | Phụ thuộc | Đầu ra và điều kiện hoàn tất |
|---|---|---|---|
| P-00 | 0,5 ngày | Không | Khóa thiết bị primary, chế độ refresh, Android build tools; ghi baseline repo, risks và quy ước đo |
| P-01 | 0,5 ngày | P-00 | Scene CombatLab, sàn/vách/camera, một APK trống chạy thiết bị; content folder/tuning tối thiểu |
| P-02 | 2 ngày | P-01 | Rig 13 bodies/12 joints, sign/limits, actuator, balance; đứng 60 s và contact test không bung |
| P-03 | 1 ngày | P-02 | Đi/dừng/nhảy/cúi/grounded/facing; test trái/phải, vách, không khí |
| P-04 | 1 ngày | P-03 | Command router, keyboard, joystick, A/B/C, tap/up gesture, pointer lifecycle và buffer |
| P-05 | 1 ngày | P-02,P-04 | Schema/validator/evaluator/runner; 4 skills data; tests interpolation và window lifecycle |
| P-06 | 1 ngày | P-05 | Contact batch, impact, damage, registry, HitResult; test mass/speed/duplicate/trade |
| P-07 | 1 ngày | P-06 | Combat effort, jump cost, regen, guard angle/break, exhaustion và UI tài nguyên tạm |
| P-08 | 1 ngày | P-07 | State priority, interrupt, jab cancel, downed/recovery, KO/reset sạch |
| P-09 | 1 ngày | P-08 | Intro/HUD/pause/settings/KO, dummy modes, audio/VFX/camera, debug đo tối thiểu |
| P-10 | 2 ngày | P-09 | APK nghiệm thu, Q-* reports, 5 tester, test mở rộng, danh sách lỗi và go/no-go |
| P-11 | 1–5 ngày | Theo lỗi | Dự phòng calibration/performance/fix; rerun test liên quan, khóa build |

Tổng cơ sở 12 ngày công + dự phòng 1–5 = 13–17 ngày công. Không dùng dự phòng để thêm editor hoặc online. Người thực hiện từng block ghi owner khi bắt đầu; hiện chưa gán cá nhân.

## 3. Checklist triển khai từng block

### P-00 — Chuẩn bị và baseline

- [ ] Ghi model, SoC/RAM nếu biết, OS, refresh rate, chế độ nguồn, nhiệt độ môi trường xấp xỉ và thiết bị quay chậm nếu có.
- [ ] Mở đúng Editor 6000.3.16f1, kiểm packages hiện có; chưa upgrade.
- [ ] Đọc diff scene/settings/scripts có sẵn; lập danh sách file sẽ thay.
- [ ] Chọn primary Android và secondary nếu có; nếu chưa có máy, đánh dấu device gate blocked, vẫn có thể làm rules/rig nhưng chưa nghiệm thu M1.
- [ ] Tạo build/report naming: `m1-YYYYMMDD-buildN`, tuning `tuning-m1-N`.

### P-01 — Khung chạy thật

- [ ] Một scene Lab, sàn/vách đúng scale, camera và spawn points.
- [ ] Build APK, cài/chạy, kiểm landscape/safe area; ghi log lỗi nền.
- [ ] Tạo tuning asset đang cần, không tạo service/network folders rỗng.

Done: app mở trên thiết bị, vào Lab không lỗi. Mở Editor thành công chưa đủ.

### P-02 — Rig và calibration (cổng rủi ro lớn nhất)

- [ ] Một hinge được điều khiển tới ±10° xác nhận sign/limits/motor torque cap.
- [ ] Lắp 13 bodies/12 joints, collider đủ dày và anchors khớp.
- [ ] Disable self-collision theo instance, giữ collision với fighter khác.
- [ ] Balance hữu hạn; thu angle error, torque saturation và ground contacts.
- [ ] Đứng 60 s, đẩy nhẹ, thả pose; tune từng biến; lưu video/config.

**G1:** Q-RIG đạt trước khi triển khai combat. Nếu thất bại, dành dự phòng cho rig; không tiếp tục UI/editor để che tiến độ.

### P-03 — Locomotion

- [ ] Movement bằng force hữu hạn, chân theo gait, dừng không zero velocity.
- [ ] Grounded từ chân; nhảy impulse; crouch bằng pose.
- [ ] Facing chốt đúng, không negative scale rigidbody hierarchy.
- [ ] Test lặp đi/dừng/nhảy/cúi và tiếp đất hai hướng; kiểm stamina jump chỉ 1 lần/press.

Dùng input thử tối thiểu trước khi P-04 hoàn chỉnh; không tạo đường di chuyển riêng cho bản chính thức.

### P-04 — Input và latency

- [ ] Continuous axes tách edge commands; pointer ID độc lập.
- [ ] Gesture tap/up đúng ngưỡng; direction preview cùng resolver.
- [ ] Keyboard/touch/scripted command cùng contract; không button gọi damage.
- [ ] Buffer 100 ms, cancel/focus/pause clear input; ghi tInput/tAccept/tSkillStart.
- [ ] Test một ngón joystick + ngón khác skill, hủy pointer, giữ lên không auto-hop.

### P-05 — Skill runtime bằng data

- [ ] DTO/runtime snapshot, rig ID/version, template catalog và validator.
- [ ] Evaluator Hold/Linear/Smooth, track vắng về stance, exact keys/endpoints.
- [ ] Runner instance, facing, startup/active/recovery, guard hold, Stop(reason).
- [ ] Author jab, heavy, low kick, guard bằng content; không AnimationClip khác runtime.
- [ ] Test interval ranh giới theo sample giữa bước, stop đóng window và không cue lặp.

**G2:** điều khiển → target → motor → chuyển động thật chạy được trên máy. Số nhận lệnh có thể đo trước khi thêm damage.

### P-06 — Contact và damage

- [ ] Thu velocity điểm có angular contribution trước solve, chuẩn hóa normal.
- [ ] Gom contact, chọn impact mạnh nhất cùng hit key, resolve cùng batch cho trade.
- [ ] Active window/registry/zone/cap theo 05; idle không damage.
- [ ] Numeric tests mass/speed monotonic trước clamp; repeated contact không multi-hit.

### P-07 — Guard và tài nguyên

- [ ] Effort từng tick, torque và omega đúng đơn vị; loại balance nền khỏi combat cost.
- [ ] Regen delay, jump cost, exhaustion/reduced combat torque.
- [ ] Guard part + angle + window; chip damage, stamina drain và break khi thiếu.
- [ ] Log skill bị interrupt và xác nhận chỉ trừ effort đã thực hiện.

### P-08 — Vòng combat và reset

- [ ] State priority, light không ngắt, heavy ngắt và đóng window.
- [ ] Jab cancel theo window; buffer không tự chạy sau stagger/KO.
- [ ] Downed/recovery protection hiển thị; KO ngừng input combat.
- [ ] Reset toàn bodies/resources/registry/commands/dummy clock, không impulse sót.

**G3:** đi → ra đòn → chạm → HP/stamina đổi → block/stagger/KO → reset; đây là combat loop hoàn chỉnh, trước polish.

### P-09 — Màn hình và feedback

- [ ] S00–S05 theo 09; settings trong phiên, không Save giả.
- [ ] Dummy Stand/Guard cycle/Jab cycle qua command; Apply & Reset.
- [ ] Phân biệt Hit/Block/Break bằng shape, nhãn và âm; shake/rung có tắt.
- [ ] Camera giữ hai fighter, controls không che contact, hỗ trợ cutout.
- [ ] Debug overlay bật/tắt; không logging nóng gây sai số benchmark.

### P-10/P-11 — Đo, sửa và đóng gói

- [ ] Chạy test tự động luật thuần và integration quan trọng.
- [ ] Warm-up/soak/performance/gesture/latency theo Q-PERF và Q-INPUT.
- [ ] 5 tester làm cùng task; ghi số liệu và vấn đề quan sát, không chỉ “thấy mượt”.
- [ ] Thêm jab-variant bằng data, đổi nguồn input, lưu diff chứng minh.
- [ ] Sửa blocker, retest đúng phạm vi, khóa build/report và quyết định.

**G4:** tất cả M1-* có bằng chứng; fail nào cũng có issue, không đổi threshold sau đo để pass.

## 4. Mốc lịch tham khảo

| Ngày công | Kết quả mục tiêu |
|---|---|
| 1 | Thiết bị + APK nền |
| 2–3 | Rig và balance qua G1 |
| 4 | Movement cơ bản |
| 5 | Input command và mobile multi-touch |
| 6 | Skill runtime qua G2 |
| 7 | Damage/registry |
| 8 | Guard/stamina |
| 9 | State/combo/reset qua G3 |
| 10 | UI/feedback/dummy hoàn chỉnh |
| 11–12 | QA, playtest và bằng chứng mở rộng |
| 13–17 | Dự phòng theo lỗi và khóa G4 |

Nếu deadline cố định 14 ngày lịch, cần biết số giờ thực trước khi cam kết; không tự nhét 17 ngày công vào hai tuần. Khi trễ, áp quy tắc cắt scope của 11 và báo chức năng nào chưa đạt.

## 5. Theo dõi tiến độ

Mỗi block ghi: Not started / In progress / Blocked / Done, build ID, tuning ID, tests chạy, fail còn lại và link video/report. Blocked phải có nguyên nhân cụ thể và bước tháo gỡ. Done không dựa vào số file đã tạo.

Báo cáo cuối giai đoạn dùng mẫu 13. Chỉ sau Go mới lập plan MVP 2 chi tiết; không làm hai MVP cùng lúc.


## 6. Sổ rủi ro triển khai MVP 1

| Rủi ro | Mức | Dấu hiệu / cổng phát hiện | Xử lý và giới hạn |
|---|---|---|---|
| Rig không đứng ổn, rung hoặc bung khớp | Rất cao | Q-RIG / G1 fail | Kiểm anchors/sign/mass ratio; tune drive trước; chưa thêm skill |
| Balance quá mạnh làm combat vô lực | Cao | Heavy không làm lệch pose; torque saturation dài | Giảm cap theo state, so video đẩy/guard; không khóa rotation |
| Limb xuyên đối thủ | Cao | Q-HIT/soak video có xuyên | Kiểm collider thickness/speed/CCD; chỉ đổi dt sau benchmark |
| Sai normal/velocity hoặc contact callback lặp | Cao | Damage khi tách ra hoặc multi-hit | Fixture dấu, velocity tại điểm, batch/registry chung |
| Touch nhầm skill/kẹt joystick | Cao | Q-INPUT fail multi-touch/focus | Pointer ownership/cancel; đo trên thiết bị, không chỉ chuột |
| Effort khiến idle cạn hoặc guard miễn phí | Cao | Q-STAMINA fail | Tách balance/combat drive; kiểm rad/s và torque sample |
| Nóng máy, frame pacing xấu sau vài phút | Cao | Q-PERF lượt 2/3 fail | Đo solver/CCD/effects; giảm nội dung/drive complexity có kiểm tra |
| Không có máy hoặc công cụ đo latency | Cao | P-00 / Q-PERF thiếu evidence | Ghi gate chưa đạt; tiếp tục rules/Editor, không tuyên bố mobile pass |
| Scope quay lại editor/online trước khi core ổn | Cao | G1/G2 chưa đạt nhưng task mới tăng | Giữ 11 làm scope; đưa yêu cầu sang roadmap và lập lịch sau |
| Chỉnh sửa làm mất thay đổi có sẵn | Cao | Diff vượt scope / thao tác reset repo | Kiểm git status/diff trước triển khai; không tự discard thay đổi |

Người nhận block chịu trách nhiệm xử lý rủi ro trong block; người tích hợp kiểm lại G1–G4. Không cần thêm vai trò quản lý riêng cho nhóm một người.

## Cập nhật calibration rig — 2026-10-16

Đợt sửa sau phản hồi chân yếu/khớp cứng tập trung P-02/P-03/P-08: drive chân trụ riêng, giữ lực chân khi Staggered, chuyển target stance có giới hạn tốc độ, tay nghỉ có độ nhường, và giữ pose cúi qua nhịp hở contact. Thông số thuộc [04](04-physics-character.md); kết quả thuộc [báo cáo rig](Reports/mvp1-rig-fix.md). Không dùng regression Editor để đánh dấu xong các cổng mobile/playtest của P-10.

Cập nhật rig v2: P-02 thêm foot/ankle, P-03 thay gait sin góc bằng step planner + IK; giữ tổng mass 60 và ID part cũ. Regression phải đo bàn chân thật nhấc/đặt luân phiên và độ trượt chân trụ, không chỉ kiểm root đã dịch chuyển. Xem [17](17-leg-locomotion.md).
