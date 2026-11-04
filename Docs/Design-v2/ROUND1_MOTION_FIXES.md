# Lần 1: bước chân, giới hạn chân và phản ứng trúng đòn

Ngày: 03/11/2026. Dự án: Unity 6000.3.16f1; scene chơi hiện tại: `Assets/UIReview/Scenes/UIReview.unity`.

## Cách dự án hiện hoạt động

Game dùng `Content/PrototypeFighter.prefab`, `StickmanController` và `PrototypeFighter`. Mỗi nhân vật có một Rigidbody2D và một CapsuleCollider2D. Thân di chuyển trong mô phỏng vật lý 2D; các chi được dựng tư thế bằng mã và IK hai đoạn. `PhysicalFighter` là thử nghiệm cũ, không phải nhân vật được tạo trong game hiện tại.

Bản sửa tiếp tục dùng cấu trúc này. Không thêm rigidbody vào từng chi. Input và tác động vật lý nằm trong controller; luật sát thương vẫn thuộc AttackProfile/AttackContacts; cách tính bước/độ với và phản lực được tách thành FighterKinematics và CombatImpact.

## 1. Đi chậm, bước mượt

- Tốc độ đi: từ 6 xuống 2,4 đơn vị/giây, áp dụng vào prefab đang được game sử dụng.
- Tăng tốc 10 và giảm tốc 14 đơn vị/giây² để vào/dừng chuyển động từ từ.
- Một lần đưa chân từ điểm đặt cũ đến điểm đặt mới mất 0,34–0,44 giây; bước chỉnh tư thế khi đánh là 0,24 giây.
- Bỏ đoạn liên tục rút ngắn thời gian bước tới khoảng 0,065 giây. Đích chân chỉ được hiệu chỉnh trong 65% đầu bước.
- Điểm đặt chân dự đoán quãng đường tăng/giảm tốc của thân và chừa nửa sải chân phía trước khi tiếp đất, để nhịp bước dài hơn không kéo chân trụ quá xa phía sau.
- Đường chân dùng nội suy bậc năm; độ nhấc dùng đường cong có vận tốc và gia tốc bằng không ở hai đầu. Chân chống vẫn giữ điểm đặt trong thế giới.
- Giảm biên độ vung tay khi đi. Nhân vật không dùng nhịp chạy cũ ở tốc độ đi mới.

Có thể chỉnh `moveSpeed`, `moveAcceleration`, `moveDeceleration` trên PrototypeFighter.prefab.

## 2. Chân nâng cao và gối an toàn

Giới hạn hông trong editor và runtime được mở tới ±165°. Editor cho gối trong khoảng -150° đến 0°, ngăn người dùng bẻ gối sang chiều ngược. Khi dựng nhân vật thật, IK chừa ít nhất 12° gập gối và tối đa 150°. Chiều dài đùi/cẳng chân giữ nguyên.

Giới hạn khoảng với được tính từ chiều dài xương và góc gối 12° bằng định lý cos, thay vì cho phép gần duỗi thẳng hoàn toàn. Hông được đặt theo cùng khoảng với trước khi giải IK, tránh chân trụ bị kéo quá dài. Các tư thế authored cũng được giới hạn trước khi đưa vào rig.

Chiêu cũ có gối dương vẫn được kiểm tra đầy đủ khi đọc. Chỉ các góc gối dương hợp lệ theo định dạng cũ được đổi thành 0° trong bộ nhớ và có thông báo. Không tự ghi lại hoặc xóa tệp đã lưu; các dữ liệu hỏng khác vẫn bị từ chối.

## 3. Trúng đòn có giật người, đẩy lùi và chặn chi xuyên người

Nguyên nhân trước đây: ResolveHit thêm impulse, nhưng FixedUpdate lập tức kéo vận tốc về tốc độ điều khiển với mức giảm tốc 65. Tay chân là hình ảnh nên capsule thân không tự ngăn hoạt ảnh đấm đi xuyên đối thủ.

Bản sửa:

1. Dò trúng đòn bằng CircleCast liên tục từ vị trí tay/chân của khung hình trước tới vị trí hiện tại. Đòn nhanh không phụ thuộc vào các điểm mẫu rời rạc. Cửa sổ đánh, cự ly, trạng thái sống và giới hạn một hit/mục tiêu/đòn vẫn được giữ.
2. Khi trúng đòn, hủy đòn đang đánh và đòn đang chờ của người nhận. Tạo trạng thái phản ứng ngắn, chặn đi/nhảy/đánh/quay trong thời gian đó.
3. Áp dụng impulse vào Rigidbody2D để đạt vận tốc lùi theo hướng rời người đánh. Vận tốc ban đầu phụ thuộc impulse, sát thương và khối lượng, có chặn tối đa 7 đơn vị/giây. Trong phản ứng, dùng mức hãm riêng 12, nên input di chuyển không triệt tiêu cú đẩy.
4. Tư thế hông/thân/ngực/đầu ngả theo hướng nhận lực, tay co về, thân hạ nhẹ. Phản ứng tăng nhanh rồi giảm mượt. Bàn chân trượt theo thân trong lúc bị đẩy, sau đó trở về nhịp đi.
5. Dò cả đoạn bắp tay/cẳng tay với capsule đối thủ; giải lại IK để chặn tay ở bề mặt. Nếu quá gần để đặt tay an toàn, tay được thu về. Chân đang đá cũng được giới hạn ở mặt tiếp xúc. Không kéo dài xương để đạt đích.
6. Pause/cancel/reset xóa phản ứng và các đòn chờ. Luồng KO/kết quả hiện có được giữ.

Mô hình lực: `v = min(7, impulse / max(0.1, mass) + min(100, damage) * 0.035)`, thời gian phản ứng là `v / 12 + 0.12` giây. Với mass = 1, đấm 12 damage/3 impulse cho v = 3,42; đá 18 damage/4,5 impulse cho v = 5,13. Khoảng trượt lý tưởng là khoảng 0,49 và 1,10 đơn vị trước khi dừng; tường, tiếp xúc và bước mô phỏng có thể làm khoảng thực tế ngắn hơn.

## Kiểm tra và giới hạn bằng chứng

- Đã kiểm tra các phép tính bước chân, khoảng với/góc gối và lực lùi bằng C# ngoài Unity. Mã runtime/gameplay và mã NUnit được biên dịch trong bộ nhớ với thư viện cài đặt của Unity; đây là kiểm tra biên dịch, không phải chạy test hay chạy Editor.
- Đã thêm NUnit cho lực lùi, đường bước, nâng chân cao, gối ngược, nạp chiêu cũ và CircleCast qua đối thủ mỏng.
- Chưa chạy NUnit, Play Mode hoặc playtest điều khiển Editor. AGENTS.md của checkout yêu cầu người dùng cho phép riêng trước các thao tác này.
- Kết nối Editor hiện báo lệnh trạng thái không tương thích. Yêu cầu cập nhật Unity CLI beta.13 lên beta.15 chưa được chấp thuận.
- Cần xem trực tiếp nhịp chân, đá cao, đấm/đá ở hai hướng, nhận đòn khi đang di chuyển/nhảy/đánh, đứng sát tường, pause/reset và KO. Kiểm tra cảm giác mượt và chống xuyên chi cần chạy game; kiểm tra mã không chứng minh được các kết quả này.
- Nhân vật vẫn có một capsule đại diện thân/đầu. Đây là phản ứng thủ tục và vật lý thân, chưa phải mô phỏng va chạm độc lập từng bộ phận.
- Các tệp Docs/11-mvp1-scope.md, Docs/12-mvp1-plan.md và Docs/13-qa-playtest.md được AGENTS.md nhắc tới không tồn tại trong checkout này. Đã đối chiếu README hiện tại, ACCEPTANCE_CHECKLIST.md và USER_PLAYTEST.md trong Design-v2.

Tài liệu Unity 6000.3 đã đối chiếu: [Rigidbody2D.AddForce](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/addforce), [Physics2D.CircleCast](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/circlecast), [Rigidbody2D.linearVelocity](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity).
