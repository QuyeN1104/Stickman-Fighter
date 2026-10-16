# 02 — Game Design Document

Trạng thái: thiết kế tổng thể v0.1. Tài liệu này sở hữu quy tắc phiên chơi và nội dung sản phẩm. Công thức combat ở [05](05-combat-system.md); phạm vi bản đầu ở [11](11-mvp1-scope.md).

## 1. Tổng quan

| Thuộc tính | Thiết kế |
|---|---|
| Thể loại | Đối kháng võ thuật 1v1 dựa trên cơ thể vật lý có khớp |
| Góc nhìn | 2D side-view; không di chuyển vào chiều sâu |
| Nền tảng ưu tiên | Android landscape; PC để phát triển |
| Điều khiển | Joystick trái; nút skill tap/kéo hướng bên phải |
| Nhân vật | Người que có độ dày collider, rig và các tỷ lệ cơ thể khác nhau |
| Khác biệt | Skill là timeline góc khớp có thể tạo và thử bằng vật lý |
| Phiên chơi | Luyện tập lặp nhanh; trận đấu mục tiêu khoảng 2–5 phút |
| Kết nối | Offline trước; casual online rồi mới competitive |

Các con số trong tài liệu là baseline thử nghiệm, chưa qua balance.

## 2. Luồng người chơi

Lần đầu: vào menu → xem hướng dẫn ngắn về di chuyển/đánh/guard → vào phòng tập → thử jab và block → tự chọn tiếp tục luyện hoặc mở đấu local với AI khi tính năng đó có sẵn.

Phiên bình thường: menu → chọn luyện/đấu/editor → chọn cơ thể và loadout → chơi → kết quả hoặc trở lại editor. Không bắt đăng nhập để luyện offline.

MVP 1 đi thẳng vào phòng tập sau màn hướng dẫn một trang; chưa làm chuỗi onboarding hoặc AI đầy đủ.

## 3. Chế độ

| Chế độ | Luật và mục đích | Giai đoạn |
|---|---|---|
| Combat Lab | Một người chơi và dummy cấu hình; reset tức thì; có chỉ số debug tùy chọn | MVP 1 |
| Skill Workshop | Tạo/chỉnh timeline, pose preview và physics preview | MVP 2 |
| Local Sparring vs AI | 1v1 với AI luật đơn giản; không rank | Sau editor cơ bản |
| Casual online | Host có quyền mô phỏng; client gửi input, không cấp rank đáng tin cậy | Sau local slice |
| Ranked/Belt/Tournament | Kết quả do authority tin cậy xác nhận; preset hợp lệ | Giai đoạn competitive |

Không đồng nhất “dummy biết đánh theo chu kỳ” với AI đối kháng hoàn chỉnh.

## 4. Luật đấu tiêu chuẩn đề xuất

- Hai fighter, HP tối đa 100 và stamina tối đa 100 theo cấu hình chuẩn.
- Mỗi round 90 giây simulation. Thắng trận khi thắng 2 round; tối đa 3 round nếu không hòa.
- HP về 0 → KO ngay, kể cả đang trên không. Hết giờ → so tỷ lệ HP còn lại; chênh lệch không quá 0,5 điểm phần trăm → hòa round.
- Hai bên KO cùng physics tick → double KO, round hòa. Hòa round không tăng điểm bên nào. Nếu round 3 kết thúc mà chưa bên nào đủ 2 thắng, bên có nhiều round thắng hơn thắng; bằng nhau → trận hòa. Không có sudden death trong v0.1.
- Giữa round phục hồi HP/stamina và reset rig; không mang lực, hit registry hoặc input buffer cũ qua round.
- Không có ring-out trong bộ luật đầu. Hai vách là collider thật; không gây damage môi trường. Đấu trường không có hố.
- Pause chỉ dừng offline. Rời ứng dụng offline đưa game về pause; quay lại cần Resume. Online cần quy tắc disconnect riêng ở 14.

Combat Lab MVP 1 không có round timer hay bộ đếm thắng: KO hiện kết quả ngắn và nút Reset; reset không tải lại toàn bộ app.

## 5. Hành động cốt lõi

| Hành động | Điều kiện | Kết quả / giới hạn |
|---|---|---|
| Đi trái/phải | Normal; hoặc skill cho phép di chuyển | Lực lên pelvis, tốc độ có trần; không đặt tọa độ |
| Nhảy | Grounded, Normal, còn stamina | Impulse hữu hạn; chỉ một lần mỗi lần nhấn/gesture lên |
| Cúi | Grounded, không stagger | Pose hông/gối hạ người; không scale collider |
| Ra đòn | Skill hợp lệ, state cho phép | Startup → active → recovery |
| Guard | Skill guard đang bật, bộ phận và hướng hợp lệ | Giảm damage, mất stamina, vẫn chịu impulse |
| Né | Di chuyển/cúi đưa hurt part tránh contact | Không có invulnerability vô hình mặc định |
| Cancel/combo | Nằm trong cancel window hợp lệ | Chuyển sang skill được phép; không cắt recovery tùy ý |
| Reset | Chỉ Combat Lab, hoặc sau KO | Khôi phục toàn bộ trạng thái phiên thử |

Không có grab, parry thưởng đặc biệt, khóa khớp, vũ khí hay kỹ năng bay phép trong MVP 1. Counter v0.1 là đòn thật chặn/phá skill bằng impact đủ mạnh, không phải trạng thái “counter” tự gây damage.

## 6. Không gian chiến đấu

Đấu trường thử: sàn phẳng dài 12 m, cao trống tối thiểu 6 m; fighter chuẩn cao khoảng 1,8 m; khoảng cách xuất phát 3 m. Đây là scale đề xuất để tune, không là tỷ lệ cơ thể thực.

Hai vách ngăn rời khu vực; camera nhìn thấy cả hai fighter. Không có vật trang trí mang collider ngoài sàn/vách. Mặt sàn phải có độ bám cho bước đi nhưng không làm chân khóa cứng. Camera và màu nền không làm mờ tay khi ra đòn.

Khoảng cách được học qua reach thực, không qua auto-snap vào đối thủ. Không tự dịch chuyển nhân vật để cú đấm trúng.

## 7. Nhân vật và cơ thể

Một rig chuẩn dùng chung, các preset Normal / Tall-Light / Short-Heavy phát triển ở giai đoạn sau. MVP 1 chỉ Normal để tách vấn đề điều khiển khỏi balance morphology.

Chiều dài, khối lượng và inertia ảnh hưởng reach, tốc độ tăng tốc, effort và phản ứng lực. Không hứa preset nào luôn mạnh hơn. Không dùng skill có tọa độ tay tuyệt đối vì không tái sử dụng tốt giữa các body. Giới hạn và quy trình rebuild rig ở 04.

HP/stamina là tài nguyên theo fighter instance, không sửa asset dùng chung. Cosmetics thay hình, không thay collider. Vũ khí/giáp có gameplay về sau cần bộ luật riêng và kiểm định competitive.

## 8. Kỹ năng và chiến thuật

Built-in tạo từ cùng dữ liệu với custom. Kỹ năng nhanh giúp chiếm nhịp, nặng giúp phá thế nhưng hồi lâu, kick cho reach đổi lấy balance. Guard đúng vị trí bảo vệ khu vực thực sự được che; không tạo khiên toàn thân.

Combo xuất phát từ timing cancel và vị trí thực. Hai đòn nối hợp lệ không được bảo đảm cùng trúng nếu đối thủ bị đẩy ra ngoài tầm. Skill kết thúc phải blend trở lại stance, tránh nhảy target tức thời.

## 9. AI

Combat Lab có ba chế độ dummy: đứng cân bằng; guard theo chu kỳ; jab theo chu kỳ. Dummy nhận command qua cùng đường với người chơi, không sửa HP trực tiếp. Baseline Stand không ra lệnh skill; Guard cycle bật ở t=0, tắt ở t=1,5 s và lặp mỗi 2,5 s; Jab cycle phát jab mỗi 1,5 s khi Normal. Chu kỳ tính bằng simulation time, không tích hàng đợi nếu bị choáng. Reset đồng bộ đưa chu kỳ về đầu để so sánh.

AI thật sau này dùng các trạng thái giữ khoảng cách, tiếp cận, tấn công, guard, hồi stamina, phản ứng bị stagger. Hạn chế tần suất ra quyết định và thêm reaction delay có cấu hình; không đọc input người chơi để phản đòn tức thì. Mức khó thay timing và lựa chọn, không cộng HP bí mật.

## 10. Hướng dẫn và tiến trình

Hướng dẫn dạy từng khái niệm: đi/dừng → khoảng cách → startup/recovery → block → stamina → tạo skill từ template. Người chơi có thể bỏ qua và mở lại.

Bản đầu mở sẵn mọi skill thử; không grind. Dài hạn mở cosmetic và dấu mốc luyện tập; kỹ năng mua hoặc tải vẫn bị cùng giới hạn vật lý và validator. Rank phản ánh kết quả có xác minh, không phản ánh tiền chi.

## 11. Tùy chọn và tiếp cận

Âm lượng nhạc/SFX riêng; giảm camera shake; tắt rung; tùy chỉnh kích thước/vị trí controls trong giai đoạn hoàn thiện. Có nhãn và hình dạng phân biệt hit/guard, không dựa duy nhất vào đỏ/xanh. Chữ đủ tương phản, không đặt trên chi tiết chuyển động. MVP 1 có tắt rung/shake và hướng dẫn bàn phím/cảm ứng.

## 12. Ranh giới chưa khóa

Chưa chốt tên thương mại, lore, số arena sản phẩm, nội dung season, mức giá, công thức rating và giới hạn thiết bị tối thiểu. Đây không cản trở Combat Lab. Khi cần đưa vào sản xuất phải tạo quyết định có kiểm chứng theo 15; không tự coi các mục này là yêu cầu đã phê duyệt.
