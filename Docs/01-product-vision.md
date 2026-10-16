# 01 — Product Vision

Trạng thái: đề xuất v0.1. Sở hữu: mục tiêu sản phẩm, đối tượng, trụ cột và tiêu chí thành công. Cơ chế chi tiết: [GDD](02-game-design-document.md).

## 1. Tuyên bố sản phẩm

Một game võ thuật người que góc nhìn ngang trên điện thoại, nơi người chơi điều khiển cơ thể có khớp vật lý và tự tạo kỹ thuật bằng timeline tư thế. Một đòn đánh có thể bị chặn, làm lệch hoặc mất thăng bằng vì tương tác vật lý thực sự. Tập luyện giúp người chơi hiểu khoảng cách, timing, lực và tư thế; editor giúp biến hiểu biết đó thành phong cách chiến đấu riêng.

Lời hứa trải nghiệm: **bấm có phản hồi ngay, đánh có trọng lượng, thất bại có nguyên nhân nhìn thấy được, sáng tạo có giới hạn công bằng**.

## 2. Đối tượng và bối cảnh

Giả định ban đầu: người chơi thích game đối kháng dễ tiếp cận và thử nghiệm chuyển động, chơi trên điện thoại theo phiên 3–10 phút. Người chơi mới dùng kỹ năng dựng sẵn; người chơi thích sáng tạo dành phiên dài hơn cho editor. Chưa xác nhận độ tuổi mục tiêu, thị trường hay phân loại nội dung; không dùng giả định này để quyết định chính sách store.

Nền tảng ưu tiên: Android, landscape, cảm ứng hai ngón trở lên. Bàn phím PC dùng phát triển và đối chiếu cảm giác. iOS là hướng mở rộng cần kiểm tra build, touch và safe area riêng; không mặc nhiên nằm trong nghiệm thu MVP 1.

## 3. Trụ cột thiết kế

| Trụ cột | Quyết định thiết kế | Dấu hiệu vi phạm |
|---|---|---|
| Điều khiển có chủ đích | Input command, buffer ngắn, state rõ, phản hồi cả khi lệnh bị từ chối | Bấm nhiều lần mới đánh, tự ra đòn ngoài ý muốn |
| Vật lý có thể đọc được | Motor hữu hạn; tay bị chặn thì động tác lệch; feedback chỉ rõ hit/block | Teleport tay qua guard; hiệu ứng hit khi chưa chạm |
| Sáng tạo chuyển động | Built-in và custom cùng format góc khớp | Hai runtime khác nhau cho đòn mặc định và đòn tự tạo |
| Công bằng có giới hạn | Damage/stamina do engine; preset cơ thể và validator | JSON tự khai damage hoặc torque |
| Mở rộng từng bước | Core không biết SDK mạng, store, ads | Nút UI trực tiếp sửa HP hoặc gọi IAP trong CombatResolver |

Vật lý phục vụ trải nghiệm võ thuật; không theo đuổi mô phỏng y sinh chính xác. Hỗ trợ cân bằng, giảm rung và giới hạn tốc độ là công cụ thiết kế hợp lệ nếu công khai và nhất quán.

## 4. Điều người chơi có thể kể lại

- “Tôi đọc được lúc đối thủ chuẩn bị đá và đưa tay chắn đúng chỗ.”
- “Tôi sửa timing vai và khuỷu để cú đấm gọn hơn; nếu xoay quá nhanh thì cơ thể không theo kịp.”
- “Người cao đánh xa hơn nhưng có thể khó đổi hướng; người nhẹ dễ bị đẩy.”
- “Tôi thua vì khoảng cách, sức bền hoặc tư thế, không vì nút cảm ứng bỏ lệnh.”

## 5. Vòng lặp ở ba quy mô

Trong vài giây: quan sát → chọn vị trí → ra đòn/guard/né → tiếp xúc → phản ứng → tái lập thế.

Trong một phiên: chọn loadout → luyện hoặc đấu → xem kết quả → thay đổi kỹ thuật → thử lại.

Dài hạn: xây phong cách → chia sẻ kỹ năng → học từ cộng đồng → thi đấu casual; ranked chỉ mở sau khi có kết quả trận đáng tin cậy. Không dùng lợi thế mua bằng tiền làm động lực cạnh tranh.

## 6. Thước đo thành công

MVP 1 thành công khi cảm giác điều khiển và độ ổn định đạt [cổng QA](13-qa-playtest.md), đồng thời thêm skill dữ liệu và thay nguồn input không cần sửa solver vật lý. Đây là điều kiện được kiểm chứng bằng task mở rộng, không phải lời hứa “không cần viết lại gì”.

MVP 2 thành công khi người mới tạo, lưu, tải và dùng được một skill khác biệt trong trận, không chỉnh damage, torque hoặc stamina.

Sản phẩm dài hạn theo dõi: tỷ lệ hoàn thành hướng dẫn; thời gian đến trận đầu; số người quay lại luyện; tỷ lệ tạo thành công skill; thời gian tìm trận; chất lượng đồng bộ. Chưa đặt KPI kinh doanh khi chưa có cohort thực tế.

## 7. Ngoài mục tiêu

Không xây thế giới mở, cốt truyện dài, hàng chục nhân vật có moveset riêng, mô phỏng giải phẫu hoặc scripting cho người dùng trong giai đoạn đầu. Không tối ưu mạng và thương mại trước khi combat local có bằng chứng tốt.

## 8. Ưu tiên khi có xung đột

Input đáng tin cậy → rig ổn định → phản hồi combat rõ → hiệu năng thiết bị → editor dễ dùng → nội dung nhiều → online → hệ kinh tế. Nếu một hiệu ứng đẹp che khuất tay hoặc làm tăng latency, giảm hiệu ứng.
