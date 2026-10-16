Tài liệu kỹ thuật • Godot 4 • Active Ragdoll + Procedural Animation + IK + Balance Control

Mục tiêu: chuyển động tay/chân linh hoạt, có tiếp xúc và lực vật lý thực, đồng thời giảm ngã nhờ điều khiển tư thế và chiến lược đặt chân. Đây là kiến trúc tham khảo, không phải dự án Godot hoàn chỉnh.

# 1. Hệ tọa độ và cấu trúc cơ thể

Godot 2D: +X sang phải, +Y hướng xuống. Góc quay dương theo chiều kim đồng hồ trên màn hình. Dùng radian cho tính toán. Một khớp nối hai rigid body bằng Joint2D; không gắn toàn bộ chi vào một CharacterBody2D rồi kỳ vọng có động lực học khớp thật.

| Phần                  | Body / khớp              | Vai trò                                   |
|-----------------------|--------------------------|-------------------------------------------|
| Torso + pelvis        | RigidBody2D              | Thân chính; ước lượng tư thế và trọng tâm |
| Head                  | RigidBody2D + PinJoint2D | Khối lượng nhẹ, hạn chế lắc               |
| UpperArm / Forearm ×2 | RigidBody2D + PinJoint2D | Vai và khuỷu tay                          |
| Thigh / Shin ×2       | RigidBody2D + PinJoint2D | Hông và đầu gối                           |
| Foot ×2               | RigidBody2D + PinJoint2D | Cổ chân; collider đủ rộng và có ma sát    |

Thiết kế tối thiểu: 11–13 rigid bodies tùy gộp đầu/bàn chân. Mỗi đoạn có CollisionShape2D và visual tự vẽ bằng Line2D hoặc \_draw(), không cần sprite. Vô hiệu hóa va chạm giữa các bộ phận liền kề; vẫn giữ va chạm chân–mặt đất.

## Giới hạn khớp

Ví dụ khởi tạo (không phải chuẩn giải phẫu): khuỷu tay 0–145°, đầu gối 0–150° theo chiều gập, hông ±60°, cổ chân ±30°. Dấu góc phụ thuộc hướng xương và cách rig. PinJoint2D trong Godot stable hiện hành có `angular_limit_enabled`, `angular_limit_lower/upper` và motor `motor_enabled`/`motor_target_velocity`; dùng giới hạn native trước khi cân nhắc custom solver. Cần khóa phiên bản Godot khi triển khai.

# 2. Forward Kinematics (FK) và IK

FK với một đoạn dài L, gốc p và góc tuyệt đối θ: p_end = p + L(cos θ, sin θ). Với hai đoạn: p_knee = p_hip + L1(cos θ1, sin θ1); p_foot = p_knee + L2(cos(θ1+θ2), sin(θ1+θ2)).

IK hai đoạn, mục tiêu T: d = clamp(\|T−H\|, \|L1−L2\|+ε, L1+L2−ε). Góc gốc φ = atan2(Ty−Hy, Tx−Hx). α = acos(clamp((L1²+d²−L2²)/(2L1d),−1,1)); θ1 = φ ± α. Góc khuỷu/gối tương đối θ2 = ±acos(clamp((d²−L1²−L2²)/(2L1L2),−1,1)). Chọn nhánh nhất quán để gối không lật đột ngột. IK chỉ tạo góc mục tiêu, không dịch chuyển xuyên vật lý.

Để tránh rung, giới hạn tốc độ thay đổi mục tiêu: θ_target ← lerp_angle(θ_target, θ_IK, clamp(k·dt,0,1)); có thể giới hạn thêm tốc độ góc và gia tốc góc.

# 3. Vật lý và bộ điều khiển khớp

Với mỗi khớp, e = wrap_angle(θ_target − θ_actual); ω_rel = ω_child − ω_parent; mô-men τ = clamp(Kp·e − Kd·ω_rel, −τ_max, +τ_max). Với khớp có giới hạn giải phẫu, chọn sai số trên miền góc hợp lệ, không wrap xuyên phía cấm. Đây là PD controller; dùng tốc độ góc tương đối, không dùng tốc độ góc tuyệt đối của một body.

Hai body nhận mô-men bằng nhau, ngược chiều: τ_child = +τ; τ_parent = −τ. Trong Godot RigidBody2D có thể gọi apply_torque(τ) trên hai body ở bước vật lý, nhưng lực và điểm tiếp xúc quyết định chuyển động thực. Tinh chỉnh dấu theo quy ước góc của rig.

Chọn Kp vừa đủ, tăng Kd để giảm dao động; giới hạn τ_max; tránh đổi góc mục tiêu tức thì. Các giá trị phụ thuộc khối lượng, chiều dài, inertia và physics ticks, không có bộ thông số chung cho mọi rig.

# 4. Cân bằng và chống ngã

## 4.1. Trọng tâm và vùng đỡ

COM = Σ(mi·pi)/Σmi, với pi là tâm khối lượng thế giới của từng body. Khi cả hai chân tiếp đất, vùng đỡ theo phương ngang xấp xỉ từ mép trái đến mép phải của các vùng tiếp xúc. Khi một chân tiếp đất, vùng đỡ hẹp hơn nhiều. COM nằm trong vùng đỡ là dấu hiệu hữu ích cho cân bằng tĩnh, KHÔNG bảo đảm cân bằng động.

## 4.2. Capture point và vị trí đặt chân

Trong mô hình con lắc ngược tuyến tính (LIPM), với độ cao COM gần như không đổi h: ω0 = sqrt(g/h); x_capture = x_COM + v_COM/ω0. Đây là xấp xỉ cho địa hình phẳng và tiếp xúc đủ ma sát; không dùng máy móc khi đang nhảy hoặc h biến thiên mạnh.

Mục tiêu bước chân: x_step = clamp(x_capture + k_v·v_desired + k_p·(x_desired−x_COM), x_min, x_max). Giới hạn độ dài bước, tránh giao cắt chân và kiểm tra nền bằng RayCast2D/ShapeCast2D. Chỉ cập nhật chân swing; chân stance cố gắng giữ tiếp xúc.

## 4.3. Thân người và hông

Đặt thân hơi nghiêng về hướng di chuyển: θ_torso_target = clamp(k_lead·v_desired, −θ_max,+θ_max). Khi lệch cân bằng, ưu tiên torque hông/cổ chân và dịch chân swing về phía capture point. Không ép đặt vị trí torso bằng teleport mỗi frame vì phá vỡ mô phỏng vật lý.

## 4.4. Chuyển trạng thái hỗ trợ

| Trạng thái     | Điều kiện                               | Hành động                                        |
|----------------|-----------------------------------------|--------------------------------------------------|
| Double support | Hai chân tiếp đất                       | Ổn định COM, chuẩn bị nhấc chân                  |
| Single support | Một chân tiếp đất                       | Khóa mục tiêu stance, swing foot tiến            |
| Landing        | Swing foot chạm nền                     | Giảm vận tốc va chạm, chuyển trọng lượng         |
| Recovery       | Thân nghiêng mạnh / COM ra khỏi vùng đỡ | Bước cứu thăng bằng, tăng damping có giới hạn    |
| Airborne       | Không chân nào tiếp đất                 | Tư thế gọn, không dùng ground-balance controller |

# 5. Quỹ đạo chân và tay procedural

Trong pha swing s ∈ \[0,1\], dùng smoothstep u = 3s²−2s³; x_foot = (1−u)x_start + u·x_goal; y_foot = (1−u)y_start + u·y_goal − H_step·sin(πs). Với +Y xuống, dấu trừ giúp nhấc chân. Sau đó giải IK lấy góc đùi/gối và gửi đến PD controller.

Trong pha stance, mục tiêu bàn chân giữ ở tọa độ thế giới tại điểm chạm (không phải tọa độ tương đối thân); có thể dùng bộ điều khiển tiếp xúc mềm, không đóng băng rigid body. Nếu trượt, kiểm tra ma sát, lực ngang và mục tiêu vận tốc.

Tay đánh ngược pha chân: θ_arm_L = A·sin(phase+π), θ_arm_R = A·sin(phase). Điều chỉnh biên độ theo tốc độ; thêm độ trễ nhẹ ở khuỷu tay. Khi nhảy, chuyển sang pose riêng, không tiếp tục áp dụng swing cycle mặt đất.

# 6. Kiến trúc Godot đề xuất

World (Node2D) → Stickman (Node2D) → Bodies (RigidBody2D × N), Joints (PinJoint2D × N), FootSensors (RayCast2D/Area2D), BalanceController (Node), GaitPlanner (Node), IKController (Node), DebugDraw (Node2D).

Pipeline \_physics_process: (1) đọc input; (2) đọc trạng thái tiếp xúc; (3) đo COM, vận tốc, góc thân; (4) chọn trạng thái gait; (5) lập mục tiêu bàn chân và tay; (6) giải IK; (7) clamp góc; (8) PD tính torque; (9) tác dụng torque. Tránh trực tiếp set global_position của rigid bodies khi chạy bình thường.

## GDScript minh họa PD torque

```gdscript
# Ví dụ cho góc tương đối không đi qua nhánh wrap và đã được chuẩn hóa theo rig.
func drive_joint(parent: RigidBody2D, child: RigidBody2D, target: float,
        kp: float, kd: float, max_torque: float, lower: float, upper: float) -> void:
    var center := (lower + upper) * 0.5
    var relative := child.global_rotation - parent.global_rotation
    var actual := center + wrapf(relative - center, -PI, PI)
    var error := clampf(target, lower, upper) - actual
    var rel_omega := child.angular_velocity - parent.angular_velocity
    var torque := clampf(kp * error - kd * rel_omega, -max_torque, max_torque)
    child.apply_torque(torque)
    parent.apply_torque(-torque)
```

Ghi chú: target là góc tương đối child–parent. Nếu hướng trục local không trùng, thêm rest_angle offset. Mô-men chỉ nên được gọi trong physics tick. Chọn torque controller này hoặc motor native để điều khiển cùng một khớp, tránh hai actuator cùng đuổi mục tiêu. Ví dụ này xuất torque trực tiếp; Unity CombatLab dùng tốc độ motor HingeJoint2D với cap torque, nên không sao chép hệ số PD hoặc cộng thêm torque đối ứng vào motor native. Với rig nhiều khớp, torque có thể tương tác nhau; cần thử nghiệm và giới hạn ổn định.

# 7. Quy trình thử nghiệm và điều chỉnh

| Giai đoạn      | Bài kiểm tra                  | Tiêu chí                                    |
|----------------|-------------------------------|---------------------------------------------|
| A. Đứng yên    | Đặt hai chân trên sàn         | Thân không rung tăng dần, bàn chân ít trượt |
| B. Đẩy nhẹ     | Lực ngang nhỏ lên thân        | Tự phục hồi bằng hông/cổ chân               |
| C. Bước đơn    | Ra lệnh đi 1 bước             | Chân swing không xuyên đất, chạm nền êm     |
| D. Đi liên tục | Giữ A/D trong vài giây        | COM được kiểm soát, chuyển chân ổn định     |
| E. Địa hình    | Dốc thấp, bậc thấp            | Raycast chọn điểm đặt chân hợp lệ           |
| F. Nhiễu       | Thay đổi khối lượng / lực nhỏ | Không bùng nổ dao động                      |

Thứ tự tune: collision và mass → ma sát chân → torque limit → PD đứng yên → COM/torso controller → bước cứu thăng bằng → gait → IK tay. Log COM, capture point, foot contacts, torque và độ lệch góc để phân tích nguyên nhân ngã.

# 8. Giới hạn và hướng mở rộng

Active ragdoll 2D không thể bảo đảm không ngã trong mọi tình huống. Khi chân mất ma sát, bị đẩy quá mạnh hoặc bước không đủ dài, controller vẫn có thể thất bại. Có thể nâng cấp bằng state estimation, feed-forward torque, contact-aware control, tối ưu hóa vị trí chân và MPC. Trước khi thêm thuật toán phức tạp, cần kiểm tra ổn định solver và kích thước collider.

# 9. Nguồn đọc thêm

Godot RigidBody2D: https://docs.godotengine.org/en/stable/classes/class_rigidbody2d.html

Godot PinJoint2D: https://docs.godotengine.org/en/stable/classes/class_pinjoint2d.html

Godot RayCast2D: https://docs.godotengine.org/en/stable/classes/class_raycast2d.html

Godot physics interpolation: https://docs.godotengine.org/en/stable/tutorials/physics/interpolation/using_physics_interpolation.html

Godot demo projects: https://github.com/godotengine/godot-demo-projects

Thuật ngữ tham khảo: two-bone inverse kinematics, proportional-derivative control, linear inverted pendulum model, capture point, support polygon, foot placement controller.
