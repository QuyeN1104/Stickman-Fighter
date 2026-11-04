# Lần 2: chạm là gây sát thương, đánh theo hướng đã chọn

## Vì sao có hình ảnh chạm nhưng không mất máu?

Bản trước còn giữ ba giới hạn từ prototype:

- Chỉ cho gây sát thương trong khoảng 25–58% thời lượng đấm hoặc 25–62% thời lượng đá. Chiêu tự tạo có thể chạm trước/sau khoảng này.
- Chiêu tự tạo luôn lấy tay phải/chân phải làm điểm đánh, kể cả khi người chơi chỉnh chiêu bằng tay trái/chân trái.
- Sau khi đã phát hiện chạm, vẫn loại hit nếu khoảng cách giữa hai thân vượt MaxRange. Điều này không phản ánh tiếp xúc thực tế của các chi đang được vẽ.

PrototypeFighter hiện dò trong toàn bộ thời gian thực hiện chiêu, kể cả lúc bắt đầu và thu về. Chiêu tự tạo kiểm tra cả hai tay hoặc cả hai chân; bàn chân có cả đầu bàn chân và gót. Đòn mẫu vẫn chỉ kiểm tra chi đang đánh. Các điểm được quét liên tục giữa hai khung hình, và vẫn kiểm tra được tiếp xúc đứng yên.

Khi đã xác nhận chạm capsule đối thủ, sát thương được tính trong khung hình đó, không xét lại khoảng cách hai thân. AttackContacts.ResolveContact giữ điều kiện đang đánh, đúng chi, còn sống và một hit/mục tiêu/chiêu. Đứng yên hoặc đi sát nhau ngoài chiêu không tự gây sát thương. Sát thương và lực đẩy vẫn lấy từ AttackProfile, không lấy từ dữ liệu chiêu tự tạo.

Điểm quét của khung hình tiếp theo được lấy sau khi giới hạn hình ảnh chi tại mặt tiếp xúc. Cả hai chân của chiêu tự tạo đều có giới hạn chống xuyên. Khi reset/cancel, lịch sử điểm đánh được xóa. Collider tắt và tọa độ không hợp lệ không được dùng làm tiếp xúc.

## Vì sao đánh lại quay phải?

OfflineGameController.Attack trước đây gọi player.Face(opponent.Position.x) trước mọi lần đánh. Trong Training, dummy đứng bên phải nên người chơi bị ép quay phải.

Lệnh này được bỏ. Hướng di chuyển hiện tại được đọc trước khi bắt đầu đòn, và StartSkill chốt hướng đó trước khi khóa hướng trong thời gian đánh. Nhấn trái và đánh cùng khung hình sẽ bắt đầu chiêu hướng trái; nếu không giữ hướng nào thì giữ nguyên hướng đang nhìn. Chiêu đang diễn ra không bị lật qua lại giữa chừng. Máy tính vẫn tự quay về phía người chơi.

## Kiểm tra

Đã bổ sung kiểm tra cho chạm bằng chân trái, chạm ở đầu/cuối chiêu, chạm ngoài giới hạn khoảng cách thân cũ, gót chân, một hit/chiêu, cancel và chiêu tiếp theo. Các kiểm tra hướng gồm đánh trái/phải ngay khi đổi hướng, giữ hướng khi không có input và đối xứng điểm đánh.

Mã runtime, gameplay và mã kiểm tra được kiểm tra biên dịch ngoài Unity. Luật tiếp xúc thuần C# được kiểm tra ngoài Unity. NUnit và Play Mode chưa được chạy vì AGENTS.md yêu cầu cho phép riêng; kết quả ngoài Unity không thay thế việc xem và chơi thử chiêu trong Editor.

Tài liệu API đối chiếu: [Physics2D.ClosestPoint](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/closestpoint) và [Physics2D.CircleCast](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/circlecast).
