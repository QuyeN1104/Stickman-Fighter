# Rig v2 — Bàn chân, cổ chân và bước đi

Ngày 2026-10-16. Unity 6000.3.16f1, Physics2D 1/60 s, 8 position iterations trong CombatLab. Đây là kiểm chứng prototype sàn phẳng, chưa nghiệm thu mobile hay đánh giá độ tự nhiên từ người chơi.

## Kết quả bàn giao

Đã thay gait sin góc bằng planner chân trụ/chân vung và IK hai đoạn. Thêm hai foot bodies/two ankle hinges: **13 bodies, 12 hinges mỗi fighter, tổng mass vẫn 60**. Part 0–10 giữ ID; foot 11/12 nối vào shin 8/10. Scene, prefab và builder đã đồng bộ.

- Foot target trụ giữ tọa độ world; chân sau vung tới điểm đáp raycast, theo cung nâng. Chỉ hoàn tất bước sau khi chân thật contact sàn.
- IK chọn gối gập về trước, giữ độ chùng; idle/đi/cúi có độ cao pelvis tham chiếu riêng để chân có thể thay đổi chiều dài hiệu dụng.
- Chân thật chỉ nhận motor/force có giới hạn. Không đặt Transform/position của bodies để tạo bước. Cổ chân giữ sole và nhường theo contact.
- Kick sở hữu chân đá, chân kia trụ; thu chân/interrupt lấy lại điểm sàn. Foot/shin dùng chung hit registry và mass proxy 3,5 để tránh nhân đôi damage.
- Tăng position solves trong phiên sau khi phát hiện ankle gap khoảng 4,2 cm khi lặp đi–cúi–đá; giữ tiêu chí integration dưới 4 cm. Thoát Lab trả solver iterations cũ.

Thiết kế và nguồn đã đọc: [17 — Leg locomotion](../17-leg-locomotion.md). Code chủ yếu ở `CombatLocomotion.cs`, `CombatFighter.cs`, contact mapping ở `CombatLab.cs`; cấu trúc rig ở `CombatLabBuilder.cs`.

## Kiểm thử tự động

**23/23 đạt, 0 failed/0 skipped** trên source cuối: [JSON](mvp1-walking-tests.json). Pipeline có thể thiếu leaf results qua domain reload; summary tổng là kết quả toàn lượt.

Phạm vi gồm IK/bone lengths/chiều gập gối, bàn chân thật nhấc và đáp luân phiên ở full speed/hai facing, đứng/dừng, sát vách, cúi đi, đổi facing, jump/landing, ngã/get-up, 10 chuỗi đi–cúi–đá với giới hạn anchor gap, các đòn/guard, interruption/remaining stun, trade/double KO, foot+shin không multi-hit, damage/stamina/window/gestures và 50 resets.

Fixture lực quá mạnh đổi từ impulse 100 của rig cũ sang 180: sole/ankle mới có thể cứu được 100, còn 180 thực sự làm mất tư thế. Không đổi góc/thời gian Downed để ép kết quả.

## Đo từ physics thật

[Dữ liệu](mvp1-walking-measurements.json) lấy bằng live Editor eval, xác nhận player loop chạy rồi mô phỏng thủ công ở 60 Hz. Thời gian sau đây là simulation time, không phải benchmark wall time/render FPS.

| Kịch bản | Kết quả |
|---|---|
| Idle 3.600 ticks, sau settle 120 ticks | Drift lớn nhất 0,0076 m; torso lệch lớn nhất 0,275°; Normal/Grounded |
| Jump rồi crouch | Apex tăng 0,676 m; đáp đất; crouch hạ pelvis 0,236 m |
| Đi tiến full speed, hai facing | 7/6 bước hoàn tất; không Downed; có chân contact 122/150 ticks |
| Đi lùi full speed, hai facing | 7/5 bước hoàn tất; không Downed; có chân contact 116/119 trên 150 ticks |
| Crouch walk | Đi khoảng 2,03 m trong 150 ticks; pelvis khoảng 0,747 m; Normal |
| Đổi facing | Facing -1, gối cùng chiều mới; Normal |
| Impulse đầu 30/100 | Không Downed; cuối lượt Normal |
| Impulse đầu 180/240 | Có Downed, tự đứng dậy; cuối lượt Normal |
| Jab/Heavy/LowKick | Mỗi đòn một hit thật; có effort/damage |
| Guard | Một block thật; tiếp tục giữ guard |

Số bước được đọc sau 150 ticks giữ Move và 90 ticks hãm/đợi; không dùng nó để suy ra chính xác cadence chỉ trong đoạn giữ nút. Dữ liệu lift đo từ body thật, có phản ứng/nảy ngoài quỹ đạo target.

Tâm foot dịch khoảng 0,04–0,13 m trong các đoạn trụ/contact ở full speed. Đây là **dịch chuyển tâm bàn chân**, gồm cả lăn gót/mũi; chưa đo riêng vận tốc trượt tại mặt tiếp xúc. Không tuyên bố foot-plant tuyệt đối hoặc đã qua gate slip surface. Vẫn cần chơi thử để chốt độ nảy, độ bám và dáng bước.

## Bản chạy và giới hạn

Mở `Assets/_Project/Scenes/CombatLab.unity` → Play → PLAY / RESUME. A/D đi, S cúi, Space nhảy, L đá, R reset. Thử tiến/lùi, giữ đi rồi nhả, vừa cúi vừa đi; đổi dummy qua Pause để thử combat.

Bản Linux và archive được tạo lại từ source cuối; kết quả build ở [build JSON](mvp1-walking-build.json). Dấu vân tay runtime/content/scene: [hashes](mvp1-walking-source-hashes.json).

Chưa đo hiệu năng/latency trên điện thoại, contact-surface slip, độ dốc/cầu thang/nền chuyển động hoặc đánh giá cảm giác từ người chơi. Số liệu CPU/frame/soak của rig cũ không áp dụng cho rig này. Không nhập mã/assets/dependencies từ các repository tham khảo.
