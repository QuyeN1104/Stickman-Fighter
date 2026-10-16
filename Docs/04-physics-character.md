# 04 — Physics & Character Design

Trạng thái: thiết kế cập nhật theo bản sửa rig ngày 2026-10-16; cần tiếp tục calibration cảm giác trên thiết bị thật. Sở hữu: rig, locomotion, balance, collision và morphology.

## 1. Mô hình cơ thể

Dùng Rigidbody2D + HingeJoint2D cho articulated fighter có điều khiển. Không dùng AnimationClip để ghi đè Transform của rigidbody đang mô phỏng. Đây là lựa chọn thiết kế của dự án; khả năng angle/limits/motor/torque của khớp tham khảo [Unity HingeJoint2D](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/HingeJoint2D.html).

Rig v2 có **13 rigidbody, 12 khớp**, bổ sung hai bàn chân và hai cổ chân. Neck là tên khớp head–torso, không thêm body cổ:

```text
Head (1)
  └─ Neck joint ─ Torso (1)
       ├─ Waist joint ─ Pelvis (1)
       ├─ L/R Shoulder ─ UpperArm (2)
       │                    └─ L/R Elbow ─ Forearm (2)
       └─ [chân nối từ Pelvis]
             L/R Hip ─ Thigh (2)
                         └─ L/R Knee ─ Shin (2)
                                        └─ L/R Ankle ─ Foot (2)
```

Mỗi body có ID ổn định, Rigidbody2D, collider và visual child. Fist là điểm contact thuộc forearm. Mỗi bàn chân là rigidbody riêng nối vào shin bằng HingeJoint2D, có capsule nằm ngang để tiếp xúc gót/mũi và vật liệu friction 0,9. Không đếm hai collider cùng forearm thành hai chi gây damage độc lập.

## 2. Baseline rig Normal

Scale chuẩn khoảng 1,8 m. Khối lượng giả lập 60 đơn vị kg: head 5; torso 19; pelvis 12; mỗi upper arm 2; mỗi forearm 1,5; mỗi thigh 5; mỗi shin 2,7; mỗi foot 0,8; tổng vẫn 60. Đây là baseline mô phỏng, không nhằm giải phẫu chính xác.

| Joint | Khoảng góc tương đối ban đầu | Độ mạnh tương đối |
|---|---|---|
| Neck | -35° đến 35° | 0,25 |
| Waist | -35° đến 35° | 1,0 |
| Shoulder L/R | -170° đến 170° native | 1,0 |
| Elbow L/R | -170° đến 170° native | 1,0 |
| Hip L/R | -100° đến 100° native | Stance: torque 220; combat: 135 |
| Knee L/R | -160° đến 160° native | Stance: torque 220; combat: 135 |
| Ankle L/R | -85° đến 85° native | Torque cap 35; speed cap 360°/s ở stance |

Đây là limits native quanh reference angle khi lắp rig, không phải góc giải phẫu trực tiếp. Hai phía facing có reference khác nhau. Knee trong IK luôn chọn nhánh gập về trước, giữ một độ chùng tối thiểu; giới hạn native còn cho phép phản ứng vật lý và đổi facing, chưa phải constraint giải phẫu một chiều hoàn thiện. Không mô tả bản hiện tại như mô phỏng sinh học chính xác.

Trục, reference angle và dấu motor phải hiệu chuẩn bằng bài thử +10° từng khớp. Hai phía có thể cần sign khác nhau; dữ liệu skill dùng góc anatomical thống nhất, adapter joint chuyển sang góc native. Không copy mù giá trị limits nếu prefab lắp đảo orientation. Tài liệu rig trong project khi triển khai phải lưu sign/offset cho từng joint.

Head dùng circle; torso/pelvis và chi dùng capsule/box có độ dày. Collider bàn tay/chân không được mỏng đến mức dễ xuyên. Anchors nằm tại điểm nối thực, không lệch khỏi hình.

## 3. Joint actuator

Mỗi tick: lấy target đã clamp trong limits → tính sai số góc → motor speed mong muốn → giới hạn speed và torque. Mô hình ban đầu:

`speedCmdDeg = clamp(Kp * errorDeg - Kd * actualSpeedDeg, -maxSpeedDeg, maxSpeedDeg)`.

Trong khớp có giới hạn, sai số dùng hiệu target-current theo miền rig đã chuẩn hóa; **không tự chọn đường ngắn vòng 360°** nếu đường đó đi qua giới hạn cấm. Mặc định skill không có track quay nhiều vòng. Kp/Kd và speed/torque lưu cấu hình, tune từng nhóm khớp.

Điểm bắt đầu calibration có thể dùng Kp=24, Kd=0,6, maxSpeed=850 deg/s và torque cơ sở=90 đơn vị mô phỏng nhân hệ số từng joint trong bảng. Đây là baseline đang dùng trong asset và đã qua regression desktop; tiếp tục tune từng biến khi đổi rig hoặc thiết bị. Balance có cap riêng, không cộng torque vô hạn lên motor.

**Chân trụ dùng bộ drive riêng:** Kp=18, Kd=0,3, speed cap=480°/s, torque cap=220 cho mỗi hip/knee không thuộc track combat. Target stance tiến tối đa 480°/s, tránh đổi ngay góc gối khi cúi/đứng hoặc trả chân sau kick. Khớp chân do skill sở hữu vẫn dùng drive combat 24/0,6, 850°/s và cap 135; chân còn lại tiếp tục chịu lực. Các thông số stance nằm trong `CombatTuning.asset` (`legJointKp`, `legJointKd`, `legMotorSpeed`, `legMotorTorque`). Không tăng torque mọi khớp để làm cứng toàn thân. Tay không thuộc track combat dùng Kp=18, Kd=0,3, speed/target cap=600°/s và torque=63 để có độ nhường khi bị chạm; lúc Jab/Heavy/Guard sở hữu khớp, drive combat trở lại 24/0,6, 850°/s, torque=90.

Khi target ngoài khả năng thực: motor chạm trần, pose thật bị trễ; không tăng torque vô hạn để đuổi target. Thu thập actual angle, target error và tỷ lệ thời gian chạm torque cap để tìm đòn bất khả thi.

## 4. Balance

Balance là hỗ trợ gameplay hữu hạn, không constraint khóa thẳng đứng và không phải mô phỏng nội lực cơ bắp bảo toàn động lượng hoàn toàn. Torso/pelvis được bù torque PD về upright; hông/gối theo stance. Hỗ trợ nâng pelvis áp khi có support chân (gồm grace 80 ms) hoặc GettingUp; torque upright hữu hạn vẫn có thể giữ tư thế trên không. Khi Staggered, drive tay/cổ/eo còn 0,35; torque cân bằng torso còn 0,55; support pelvis, cân bằng pelvis và drive chân giữ 0,85. Choáng ngắt đòn nhưng không đồng thời làm đầu gối mất phần lớn sức chịu lực. Downed/KO tắt drive; GettingUp bật drive phục hồi. Không dùng FreezeRotation toàn thân để giả đứng vững.

Grounded lấy từ contact của hai bàn chân (part 11/12) với ground, normal đủ hướng lên và nằm gần vùng chân; contact bàn tay với sàn không cho phép nhảy. Cần ít nhất 2 tick contact liên tiếp để grounded; mất contact thì mất grounded, không có coyote jump. Đọc contact đang tồn tại cả khi body ngủ, không chỉ dựa OnCollisionStay. Grounded không dựa vào độ cao pelvis cố định. Riêng lực support được duy trì tối đa 80 ms sau contact chân cuối để không bật/tắt vì một tick chân hở sàn; không áp trong jump lock, không cho coyote jump hay lực nâng kéo dài khi đang bay.

Đề xuất ngưỡng downed: torso nghiêng > 68° hoặc pelvis thấp dưới 0,48 m khi có contact sàn, liên tục 0,18 s. Không yêu cầu có combat hit trước đó. Một lần chạm đất do crouch hợp lệ không tự downed. Cần tune với chiều dài rig.

## 5. Đi, dừng, nhảy, cúi

| Hành động | Cách thực hiện | Baseline và ràng buộc |
|---|---|---|
| Đi | Force hữu hạn lên pelvis theo sai số tốc độ; chân chạy chu kỳ stance | Tốc độ mục tiêu 1,6 m/s; drive cap 700; không đặt position hoặc clamp velocity để xóa recoil |
| Dừng | Lực hãm hữu hạn; chân về stance | Thử dừng từ full speed ≤ 0,30 s; không zero velocity tức thì |
| Air control | Lực ngang nhỏ hơn trên không | 25% drive grounded; không air-jump |
| Nhảy | Impulse lên cụm pelvis/torso theo calibration khối lượng | Apex mục tiêu khoảng 0,8 m trên idle; không bảo đảm chỉ bằng công thức pelvis mass |
| Cúi | Flex hips/knees, điều chỉnh torso | Pelvis hạ khoảng 25% chiều cao stance; không scale collider |
| Đứng dậy | Pose recovery có balance giảm rồi tăng dần | Baseline 0,8 s; chỉ khi không KO |

### 5.1 Chân trụ, chân vung và gối

`CombatBalance` tính COM/vận tốc theo khối lượng toàn thân và vùng đỡ từ contact thật dưới hai bàn chân. Capture point `COM.x + velocity.x / sqrt(g/h)` định hướng bước đi/cứu thăng bằng. Đây là xấp xỉ cho nền tĩnh và độ cao COM gần cố định, chưa là bộ điều khiển mọi địa hình.

`CombatLocomotion` giữ điểm trụ trong world. Chọn chân sau khi capture point vượt nó hơn 0,20 m và chân kia còn contact. Điểm đáp raycast nằm trong ±0,42 m quanh pelvis. Bước đầu chọn chân sau, các bước kế tiếp luân phiên hai chân; mất support/combat thì chọn lại từ vị trí thật. Một chân vung tại một thời điểm; chân combat-owned không nhận IK/lực foot-plant.

Quỹ đạo 0,18 s dùng smoothstep ngang và cung `16*h*u²*(1-u)²`, lift 0,18 m; tốc độ hai đầu bằng 0. Force chân vung dùng cả sai số vị trí lẫn vận tốc mục tiêu. Cúi tăng duration 20%, giảm lift còn 60%. Cho touchdown từ 55% quỹ đạo sau khi chân đã nhấc, hoặc sau hết quỹ đạo; yêu cầu contact và tâm foot dưới điểm đáp +0,10 m. Dừng cung ngay khi touchdown, chiếu tâm sole theo normal nền. Contact với vận tốc đứng <1,0 m/s phải giữ khoảng 33 ms, rồi chờ chuyển tải 33 ms trước bước tiếp. Chân đang ở cao khi bắt đầu bước cứu được giảm phần nâng thêm. Không hoàn tất theo timer đơn thuần.

Đùi/cẳng chân dài 0,45 m. IK tính từ hip anchor thật, chiếu cổ chân về miền với tới: tối đa 98,5% tổng chiều dài, tối thiểu ứng với gối gập 150°. Cùng điểm đã chiếu dùng để tính đùi, cẳng chân và lực foot; không dịch hip ảo. Gối chọn nhánh theo Facing, giới hạn giải phẫu 0–150° đổi sang native reference; khi Facing đổi, giới hạn chuyển dần 240°/s. Motor hữu hạn đuổi target, không đặt pose rigidbody bằng Transform.

Foot PD ngang Kp=600/Kd=40; dọc chân vung Kp=400/Kd=18, cap ±60. Cap tổng 140 chân trụ và 80 chân vung; khi Staggered còn 85%. Sole target theo normal mặt đỡ; khi đá, ankle theo shin. Root có drive ngang, support theo khối lượng tổng và độ cao nền, balance thân/hông hữu hạn. Tham chiếu pelvis idle/đi/cúi là 1,00/0,90/0,72 m trên nền, chuyển dần 0,8 m/s. Support damping 600; khi còn support, lực dọc có thể hãm xuống tối đa 35% support cap để giảm nảy. Khi cúi/đứng lại, drive chân nhường theo sai lệch độ cao (sàn 10%) rồi phục hồi; không áp nhường này khi Staggered/GettingUp; upright giảm còn 25% khi mất support. Torso lean hiệu chỉnh theo COM/vùng đỡ, cap ±8° ngoài lean crouch. Đây là semi-physical có hỗ trợ gameplay.

Khi mất support/nhảy/GettingUp, planner hủy bước và dùng pose airborne/recovery; khi đáp đất lấy lại điểm trụ từ chân thật. Reset xóa pha, điểm đặt và thông tin balance cũ.

Cúi chỉ bắt đầu khi grounded; giữ pose đã nhận qua nhịp hở contact tới khi nhả nút/nhảy/đổi state. Hạ pelvis khiến IK gập gối về trước. Không scale collider để tạo cúi.

Fighter bodies dùng layer **Ignore Raycast (2)** để raycast đặt chân chỉ tìm môi trường; physics collision với sàn/fighter vẫn bật. Nếu thêm layer/mask môi trường khác, phải cập nhật query và collision matrix cùng nhau. Bản này kiểm chứng arena sàn phẳng; chưa nghiệm thu cầu thang, nền chuyển động hay địa hình dốc.

MVP 1 cố định locomotion stamina đơn giản: đi chậm/idle không tiêu hao net, nhảy dùng chi phí engine cố định (05). Tích phân motor combat không gồm balance/idle để không cạn stamina khi đứng.

## 6. Collision matrix

| Cặp | Collision vật lý | Damage |
|---|---|---|
| Fighter A với B | Có, toàn bộ chi có độ dày | Chỉ khi damage window hợp lệ |
| Fighter với Ground/Wall | Có | Không có damage môi trường trong v0.1 |
| Chi cùng fighter | Tắt self-collision trong MVP 1 | Không tự damage |
| Preview ghost với arena | Không | Không |
| VFX/UI với fighter | Không | Không |

Không tắt collision toàn bộ layer Fighter–Fighter để giải quyết self-collision. Dùng bỏ qua collision theo cặp cùng rig; hai fighter có thể dùng cùng layer. Khi spawn/despawn/reset phải thiết lập và dọn các cặp đúng instance. Self-collision chọn lọc là bài toán sau MVP 1 vì dễ làm rig kẹt.

## 7. Step, render và tốc độ cao

Baseline physics 1/60 s. Render độc lập, thử interpolation rigidbody để giảm rung hình; kiểm tra phần latency tăng thêm. Gameplay không lấy pose render đã nội suy để tính contact. [Unity fixedDeltaTime](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Time-fixedDeltaTime.html) là tham chiếu API; 60 Hz là lựa chọn thử của dự án.

CCD hiện bật ở forearm/shin/foot; kiểm lại khi đổi tốc độ hoặc collider. Sau khi kiểm tra anchors/mass/collider/torque, rig v2 dùng 8 position iterations trong phiên CombatLab để giảm hở ankle dưới contact kick; khôi phục cấu hình cũ khi hủy Lab. Velocity iterations quan sát là 8, timestep vẫn 1/60 s. Đây là thay đổi precision cho chuỗi khớp dài hơn, cần đo lại chi phí trên thiết bị. Mọi thay đổi timestep tạo một cấu hình benchmark mới và chạy lại test damage/stamina/gesture, không coi giảm physics Hz là tối ưu miễn phí.

Vận tốc điểm tiếp xúc phải bao gồm quay của limb, xem [Rigidbody2D.GetPointVelocity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.GetPointVelocity.html). Chỉ dùng root velocity sẽ bỏ mất cú đấm khi pelvis đứng yên.

## 8. Morphology sau MVP 1

Các trường heightScale, armLengthScale, legLengthScale, limbThicknessScale, torsoWidthScale và totalMass là nội dung do engine kiểm soát. Giai đoạn đầu chỉ preset, không slider tự do. Range thử sau này: chiều dài 0,9–1,1 chuẩn; mass 48–78, phải kiểm lại solver.

Chỉ rebuild rig trước trận hoặc trong preview sandbox: điều chỉnh chiều dài/collider/anchors → phân bổ mass → cập nhật inertia theo physics → kiểm tra overlap → reset pose → calibration. Không scale hierarchy đang chiến đấu. Giữ joint ID và rigVersion để skill tái sử dụng, nhưng khả năng thực hiện có thể khác; editor cần báo khác biệt target/actual.

## 9. Reset và tình huống lỗi

Reset ở ranh giới session: ngừng runner → xóa commands/contact/hit registry → đưa toàn bộ bodies về spawn pose → zero linear/angular velocity → reset HP/stamina/state/dummy timer → khởi tạo targets → tiếp tục ở tick sạch. Không chỉ kéo pelvis về gốc trong khi tay còn velocity.

Nếu có NaN, body rơi khỏi bounds hoặc joint tách bất thường: dừng phiên lab, ghi seed/config/tick và cho Reset; không âm thầm tiếp tục tích damage. Build nghiệm thu không được tự reset để che lỗi ổn định.

## 10. Calibration bắt buộc

Thứ tự: một hinge → một tay → torso/pelvis/chân đứng → đi/dừng → nhảy/cúi → hai rig contact → jab → heavy → guard. Mỗi bước lưu tuning asset và video. Đừng sửa skill, mass và timestep cùng lúc; khó xác định nguyên nhân. Chỉ nhân preset sau khi rig Normal qua cổng QA.

## 11. Tham khảo locomotion

Thiết kế bước/IK và nguồn tham khảo ghi tại [17 — Leg locomotion](17-leg-locomotion.md). Bản sửa trước chỉ tăng sức chân không thay thế được planner bước; rig v2 thay gait sin góc bằng cơ chế chân trụ/chân vung.
