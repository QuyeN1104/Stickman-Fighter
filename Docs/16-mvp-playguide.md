# 16 — Combat Lab: bản MVP có thể chạy

Trạng thái: bản thử nghiệm local semi-physical. Đây là hướng dẫn mã hiện có; các tài liệu 01–15 vẫn chứa thiết kế dài hạn, không phải mọi tính năng đã được triển khai.

## Mở và chơi

1. Mở project bằng Unity **6000.3.16f1**.
2. Mở `Assets/_Project/Scenes/CombatLab.unity`, nhấn Play.
3. Chọn **PLAY / RESUME** trên bảng hướng dẫn.

| Phím | Hành động |
|---|---|
| A/D hoặc trái/phải | Di chuyển |
| Space/W hoặc lên | Nhảy; không tự nhảy liên tục khi giữ |
| S hoặc xuống | Cúi |
| J | Jab |
| K | Đấm nặng |
| L | Đá thấp |
| I | Guard bật/tắt |
| R | Reset hai fighter và các tài nguyên |
| Esc | Pause/resume |
| F3 | Bật/tắt thông tin chẩn đoán |

Có joystick và nút trên màn hình để thử bằng chuột/cảm ứng. Chạm **JAB / UP** để Jab; kéo lên rồi thả để Heavy. Hai nút còn lại là Low Kick và Guard. Gesture phát skill khi nhả, highlight không đồng nghĩa đã ra đòn.

Trong Pause, **CHANGE DUMMY + RESET** chuyển Stand → Guard → Jab → Sparring. Sparring tiến lại gần và đánh đơn giản, chưa phải AI đối kháng hoàn chỉnh. Camera shake và âm thanh có thể tắt trong Pause. Settings chỉ giữ trong phiên.

Có bản Linux độc lập tại `Builds/CombatLab/CombatLab.x86_64`; chạy cùng thư mục `CombatLab_Data` và các thư viện đi kèm. Archive `Builds/CombatLab-linux-x64.tar.gz` chứa bản phân phối đầy đủ. Để đánh trúng, tiến sát vào tầm tay/chân; bấm skill từ xa vẫn tốn effort nhưng không gây damage.

## Những gì đang có trong mã

Hai rig 13 Rigidbody2D, 12 HingeJoint2D; collider có độ dày, giới hạn motor và bỏ self-collision trong cùng rig. Đi/nhảy/cúi qua lực và target khớp, không animate Transform cơ thể. Đặt lại Transform chỉ dùng khi reset phiên thử.

Giữ thăng bằng bằng lực/torque hữu hạn. Ngưỡng nghiêng/mất độ cao kéo dài mới chuyển Downed; hit mạnh/guard break chỉ tạo phản ứng combat, không trực tiếp ra lệnh ngã. GettingUp dùng lực hỗ trợ có giới hạn, không teleport về tư thế đứng.

Rig v2 có hai foot/ankle riêng, bước luân phiên theo điểm đặt chân world và IK gập gối về trước. Xem [thiết kế chân](17-leg-locomotion.md).

Bản sửa drive nền 2026-10-16: chân trụ có drive riêng mạnh hơn, trả target mềm; khi choáng vẫn giữ 85% hỗ trợ chân/pelvis. Tay ở stance có độ nhường hơn, trở về drive combat khi ra đòn/guard. Tư thế cúi không bị hủy chỉ vì chân hở contact một nhịp. Xem [thông số physics](04-physics-character.md).

State: Normal, UsingSkill, Staggered, Downed, GettingUp, KO. Grounded độc lập. Guard là skill có pha vào và giữ pose; không hết quyền chắn khi vượt duration của pha vào.

Damage dùng mass của chi, vận tốc tiếp cận tại contact, hệ số vùng và cap. Contact được gom theo hit; guard hợp lệ ưu tiên trước contact damage khác trong cùng batch. Hai hit cùng tick được tính trước khi áp trạng thái. Tốc độ contact lấy từ mẫu trước physics; đây là xấp xỉ gameplay, chưa là phép đo năng lượng truyền chính xác.

Stamina tính dần từ torque/tốc độ khớp do skill điều khiển; balance và gait nền không bị tính phí. Block tiêu hao stamina. Mặc định thử khi cạn: ngừng skill, vẫn đi/cúi; chưa tự choáng chỉ vì cạn sức. Nhảy cần 8 stamina. Regen sau 0,6 giây nghỉ. Trong loop hiện tại, hit/block của bước trước được giải quyết trước khi thu effort bước đó; đây là thứ tự cố định của MVP, không phụ thuộc thứ tự component.

Hit đủ mạnh khi đang choáng giữ ít nhất thời gian choáng còn lại; không làm nhân vật hồi phục sớm hơn.

Không có cooldown riêng: chờ hết duration hoặc cancel hợp lệ. Jab có thể nối Jab/Heavy từ 0,30 giây. Timing đang dùng: Jab 0,42 s, active 0,11–0,28; Heavy 0,70 s, active 0,20–0,46; LowKick 0,65 s, active 0,10–0,46; Guard vào pose 0,15 s rồi giữ.

## Sửa và thêm chiêu

`Assets/_Project/Content/` chứa `CombatTuning.asset` và bốn skill assets. Duplicate skill asset để thử biến thể, sửa joint tracks rồi gán vào `skills` của fighter trong scene. Mỗi fighter hiện chọn một skill cho mỗi SkillKind; thay biến thể cùng kind để thử, không thêm nhánh tên skill vào motor/combat.

Part IDs: 0 head, 1 torso, 2 pelvis, 3/4 tay trái trên/dưới, 5/6 tay phải trên/dưới, 7/8 chân trái trên/dưới, 9/10 chân phải trên/dưới; 11/12 bàn chân trái/phải. Part 11/12 do locomotion/ankle adapter điều khiển tự động; validator skill M1 vẫn nhận track 0–10, trừ pelvis 2. Track là góc lệch tương đối với khớp cha ở stance gốc; đối xứng theo facing. Interpolation thuộc key bắt đầu segment: Hold, Linear hoặc Smooth.

`Tools > Stick Combat > Create Combat Lab` tạo lại scene từ builder và giữ các content assets đã có. Lưu scene đang mở trước khi dùng. Công cụ này tái dựng CombatLab; không dùng để bảo toàn các chỉnh sửa thủ công trong scene đó.

## Kiểm tra và giới hạn

Test Runner: chạy assembly `StickCombat.Tests` trong EditMode; các bài tích hợp tự vào Play và dùng Physics2D thật. Kết quả cụ thể và phạm vi đã kiểm tra ghi trong `Docs/Reports/`.

Chưa có editor tạo skill trong game, JSON custom, online, morphology hay Android build đã kiểm chứng. Joint limits của lab còn rộng để tune hai hướng; chưa mô phỏng giới hạn giải phẫu đầy đủ. Chưa có số đo độ trễ touch-to-motion hay xác nhận 60 fps trên điện thoại. Không coi bản desktop hoặc mô phỏng nhiều tick là bằng chứng mobile đã đạt.
