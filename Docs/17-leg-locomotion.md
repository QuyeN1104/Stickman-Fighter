# 17 — Chân, cổ chân và bước đi vật lý

Trạng thái: rig v2 trong CombatLab, thay bộ gait sin góc của rig v1. Quy tắc physics chung ở [04](04-physics-character.md); hướng dẫn chơi ở [16](16-mvp-playguide.md). Báo cáo rig v2 ban đầu: [walking](Reports/mvp1-walking.md). Đợt sửa COM/IK/tiếp đất tiếp theo: [balance](Reports/mvp1-balance.md).

## 1. Mục đích và nguyên nhân sửa

Rig cũ chỉ có thigh/shin; chân đung đưa theo tốc độ pelvis, chưa có chân trụ hay điểm đáp. Tăng torque giúp khó ngã hơn nhưng không tạo được bước đi. Rig v2 thêm foot/ankle và planner bước để hình dáng chân, điểm tiếp xúc và chuyển trọng lượng có quan hệ rõ ràng.

## 2. Cấu trúc rig

Mỗi chân là chuỗi `Pelvis → Hip → Thigh → Knee → Shin → Ankle → Foot`. Thigh và shin dài 0,45 m, bàn chân là capsule nằm ngang rộng khoảng 0,34 m, dày 0,12 m. Ankle nối đầu dưới shin tới điểm cao hơn tâm sole 0,04 m. Foot có khối lượng 0,8; shin còn 2,7. Tổng fighter vẫn 60, gồm 13 bodies/12 hinges. CombatLab dùng 8 position iterations trong phiên để giữ các ankle anchors sát nhau dưới contact; hủy Lab khôi phục số cũ.

Giữ nguyên part 0–10. Nối thêm 11 LeftFoot, 12 RightFoot; parent lần lượt 8/10. Native limits: hip ±100°, ankle ±85° quanh reference khi lắp. Gối giới hạn giải phẫu 0–150° theo Facing, đổi sang native bằng reference angle đã chuẩn hóa; khi đổi Facing, hai đầu giới hạn tiến dần 240°/s để không ép khớp đổi chiều tức thời. IK chọn gối gập về trước và không duỗi hết; phản ứng solver vẫn có thể làm pose lệch khi lực vượt drive.

Hai sole đối xứng gót/mũi, có thể đi lùi mà không phải quay bàn chân 180° trong một tick. Sole target lấy hướng theo normal mặt đỡ thay vì luôn nằm ngang. Facing đảo nhánh IK qua các motor hữu hạn; không negative scale hoặc teleport bodies.

## 3. Các pha chân

| Pha | Target và quyền điều khiển |
|---|---|
| Trụ một/hai chân | Phân biệt SingleSupport/DoubleSupport từ contact; giữ foot target world; IK đặt hip/knee, ankle giữ sole gần ngang; lực ngang hạn chế trượt |
| Vung | Một foot target chạy qua cung nâng tới điểm đáp; foot còn lại trụ |
| Tiếp đất | Chân thật chạm nền ở nửa sau quỹ đạo sau khi đã nhấc, hoặc sau khi hết quỹ đạo, và vận tốc đứng đủ nhỏ liên tục khoảng 33 ms; sau đó chờ chuyển tải 33 ms trước bước mới |
| Combat-owned | Track skill sở hữu thigh/shin; ankle đi theo shin; không IK/foot force ghi đè chân đá |
| Airborne | Hủy bước, giữ pose trên không bằng motor; không foot-plant nâng người giữa không khí |
| Recovery | Downed tắt motors; GettingUp dùng pose/drive phục hồi, sau khi grounded tạo lại điểm trụ |

Đây là pha locomotion độc lập với state combat, không thêm các state chính mới vào fighter.

## 4. Chọn và thực hiện bước

1. Grounded dựa hai bàn chân, không dựa shin chạm sàn. Support có grace tối đa 80 ms, không dùng grace để cho nhảy.
2. `CombatBalance` lấy COM và vận tốc COM theo khối lượng toàn thân; vùng chống đỡ lấy min/max X của contact thật dưới hai bàn chân. Dự đoán capture point `COM.x + velocity.x / sqrt(g/h)`; chỉ là mô hình nền tĩnh, chiều cao COM gần cố định.
3. Bước đầu chọn chân sau theo hướng Move hoặc hướng cần cứu thăng bằng. Sau mỗi lần hoàn tất, chọn chân đối diện để luân phiên; không chọn lại chỉ vì chân vừa đáp chưa vượt chân kia. Mất support hoặc skill sở hữu chân thì khởi tạo lại lựa chọn từ vị trí thực. Capture point vượt chân sau hơn 0,20 m và chân kia còn contact thì lập bước. Điểm đáp nằm trong ±0,42 m quanh pelvis, kiểm raycast và normal nền.
4. Quỹ đạo 0,18 s dùng smoothstep ngang và cung `16*h*u²*(1-u)²`, lift mặc định 0,18 m; vận tốc mục tiêu bằng 0 ở hai đầu. Cúi tăng duration 20%, giảm lift còn 60%. Theo dõi cả vận tốc quỹ đạo để giảm kéo trễ; endpoint được giữ khi đang vung; khi chân thật tiếp đất thì chuyển sang vị trí contact. Nếu chân đã ở cao khi bắt đầu bước cứu, giảm phần nâng thêm để không cộng dồn độ cao.
5. Khi chân đã nhấc khỏi nền ít nhất 0,08 m (cúi: 0,048 m), cho nhận touchdown từ 55% quỹ đạo nếu foot thật contact và tâm foot gần mặt đỡ (dưới điểm đáp +0,10 m); nếu chưa nhấc thì chỉ nhận sau hết quỹ đạo. Dừng cung vung tại touchdown, không tiếp tục kéo chân xuyên contact. Tính lại tâm sole từ raycast và normal để tránh giữ tâm foot trên cao khi đang lăn gót/mũi.
6. Contact và vận tốc đứng <1,0 m/s phải ổn định khoảng 33 ms mới hoàn tất. Lấy X chân thật, chiếu lại lên nền làm điểm trụ; chờ chuyển tải 33 ms trước bước tiếp. Nhả Move vẫn hoàn tất bước; root hãm bằng force.

Gối giải từ tam giác hai đoạn bằng định lý cos. Tính từ hip anchor thật. Cổ chân được chiếu vào miền với tới (tối đa 98,5% tổng chiều dài, tối thiểu theo góc gập gối 150°), cùng điểm này dùng cho đùi, cẳng chân và lực kéo foot; nhánh vuông góc chọn theo Facing. IK xuất world angles để actuator đổi sang native hinge targets. Planner xuất lực đề xuất qua `FootForce`; `CombatFighter` là nơi áp force/motor, không để planner tự tác động rigidbody. Không dùng IK để ghi Transform/position/rotation của rigidbody.

## 5. Độ cao hông và lực đỡ

Độ cao pelvis mong muốn so với mặt nền: idle 1,00 m, di chuyển 0,90 m, crouch 0,72 m. Tham chiếu chuyển dần tối đa 0,8 m/s, tránh đổi độ cao tức thời. Root controller điều chỉnh độ cao bằng lực hữu hạn, cho phép lực hãm xuống tối đa 35% support cap khi còn support để không chỉ nâng mà bỏ qua hãm dao động; IK luôn tính từ hip thật, không dịch hip ảo. Khối lượng dùng cho support được cộng từ bodies, không ghi cứng 60. Support damping mặc định 600. Khi cúi/đứng lại sau cúi, drive các chân không thuộc skill được nhường theo sai lệch độ cao (tối thiểu 10%) để controller hạ/nâng hông không bị motor giữ chiều dài chân cản lại. Chỉ nhường trong Normal có support; khi thả cúi, giữ chuyển tiếp tới khi tham chiếu đã chuyển xong và hông đạt gần độ cao đứng/đi (sai lệch dưới 0,08 m), rồi phục hồi drive đầy đủ. Staggered/UsingSkill/GettingUp không áp phần nhường này. Upright giảm khi mất support; torso lean giới hạn ±8° theo quan hệ COM/capture point/vùng đỡ.

Chân trụ có force ngang PD; chân vung thêm force nâng/hãm và vận tốc mục tiêu quỹ đạo. PD ngang Kp=600/Kd=40; dọc chân vung Kp=400/Kd=18, cap thành phần dọc ±60; motor khớp vẫn có giới hạn torque riêng. Force cap 140 ở chân trụ, 80 ở chân vung và friction sole 0,9. Stance leg motor cap 220, không phải chân khóa vào sàn. Khi chịu tải lớn vẫn được trượt, nhường hoặc ngã. Upright/support có cap và hệ số trạng thái theo 04; rig này là semi-physical có hỗ trợ gameplay.

Tốc độ mục tiêu đi được hiệu chỉnh về 1,6 m/s, thời gian vung 0,18 s để bước chân theo kịp quãng đường và tầm với. Tăng tốc độ phải kiểm lại độ trượt, pha contact và step duration, không chỉ tăng root force.

## 6. Combat và dữ liệu cũ

LowKick đổi prep sang thigh +20°, shin -65° theo hệ góc tương đối của rig mới để gối gập về trước. Giữ duration/active window, attacking part 10 và các slot skill cũ. Foot 12 và shin 10 cùng là một chi gây hit, dùng chung hit registry; foot 11 tương tự shin 8. Impact mass proxy của shin+foot vẫn 3,5 dù contact nằm ở đâu trong cụm, velocity lấy tại điểm contact thật.

Ankle của chân combat tính effort như phần drive combat tự động; chân trụ và foot-plant nền không tính phí stamina. Không thay công thức damage/block/stagger chỉ để bù lỗi bước đi. M1 chưa cho author track ankle trực tiếp; feet được điều khiển bởi adapter để dữ liệu skill 0–10 còn dùng được.

Reset đặt toàn rig về spawn, xóa target/pha bước/cờ combat; không tiếp tục điểm đáp của lượt cũ. Scene, prefab NormalFighter và builder phải dùng cùng rig v2.

## 7. Nguồn tham khảo đã đọc

- [Stickman Ragdoll Tutorial — Movement.cs](https://github.com/craftyclawboom/Stickman-Ragdoll-Tutorial/blob/50ce7301559a2d14dc2990f048c379e972daa0a2/Assets/Scripts/Movement.cs): dự án MIT hướng dẫn stickman active ragdoll. Đã đối chiếu cách lực chân đi kèm pha chạy. Commit chính xác đã đọc: `50ce7301559a2d14dc2990f048c379e972daa0a2` (link cây [source](https://github.com/craftyclawboom/Stickman-Ragdoll-Tutorial/tree/50ce7301559a2d14dc2990f048c379e972daa0a2/Assets/Scripts)).
- [ik-proc-anim-2d — ProceduralWalking.cs](https://github.com/mradovic38/ik-proc-anim-2d/blob/c5f32c36d6febf81871f7b310cd08b4beef3526c/Assets/Scripts/ProceduralWalking.cs): dự án MIT, tham khảo bước luân phiên, điểm đặt chân world, raycast điểm đáp và cung bước. Ở CombatLab, target không ghi Transform cơ thể; actuator và lực foot thực hiện chuyển động.
- [CrownRun — Movement.cs](https://github.com/Hexagrim/CrownRun/blob/3d9d229e442fa642919aa6716454de029b5476d6/Assets/Scripts/Movement.cs): game multiplayer active-ragdoll 2D; đã đối chiếu lực lên từng chân và thứ tự pha. Repository công khai nhưng chưa thấy giấy phép; chỉ đọc tham khảo, không nhập mã/assets.
- Unity 6.3: [Hinge Joint 2D](https://docs.unity3d.com/6000.3/Documentation/Manual/2d-physics/joints/hinge-joint-2d-reference.html), [Physics2D.Raycast](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Physics2D.Raycast.html), [Rigidbody2D.GetRelativePoint](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.GetRelativePoint.html).

Không nhập dependency, scene, animation hoặc asset từ các repository trên. Bản triển khai dự án dùng planner/IK và drive riêng phù hợp với combat hiện có.

## 8. Kiểm chứng bắt buộc

Đo từ Rigidbody2D: mỗi foot thật có lift, các bước hoàn tất luân phiên, có chân đỡ phần lớn thời gian, gối idle gập đúng phía, không tự ngã khi đi/cúi/đá, giảm drift khi dừng. Thử đi tiến/lùi, hai facing, sát vách, nhảy/đáp và đổi facing; kiểm lại kick/guard/stagger/KO/reset. Foot/shin cùng hit không được nhân đôi damage.

Arena hiện là sàn phẳng. Nền chuyển động, cầu thang, dốc, root motion từ animation và giải phẫu toàn thân chưa thuộc phần đã kiểm chứng. Mức độ tự nhiên/mượt còn cần người chơi thử; test tự động không thay thế đánh giá này.
