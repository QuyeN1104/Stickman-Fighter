# Lần 10 — đổi Guard ngay khi kéo, A–C đánh và D đỡ

## Phạm vi đã duyệt

Người dùng duyệt bản xem trước `output/round10-controls-review/controls.png`: A/B hàng trên, C/D hàng dưới. Có đúng ba nút đánh A–C và một nút đỡ D màu vàng, không còn nút Guard riêng thứ năm. Màn gán và màn lưu chiêu có ba cột A–C và cột D cho năm thế đỡ.

## Thay đổi

- A–C giữ thao tác nhấn hoặc giữ/kéo rồi thả để tung kỹ năng. D giữ tâm để đỡ ngay, tiếp tục giữ và kéo để đổi giữa bốn hướng, quay lại tâm để dùng thế trung tâm, thả để ngừng đỡ.
- Mốc kéo đỡ được giới hạn cách ngón tay 24 đơn vị UI và đi theo khi kéo xa. Sau một lần kéo dài, người chơi có thể đổi hướng bằng một đoạn ngắn; không phải đi vòng quanh điểm chạm ban đầu.
- Ngưỡng vào hướng đỡ là 12 đơn vị UI, vùng quay về tâm 8 đơn vị. Biên góc nhỏ quanh đường chéo tránh ngón tay rung làm đổi thế và trừ stamina liên tục. Không dùng thời gian giữ 0,18 giây của nút đánh cho D.
- Mỗi lựa chọn hướng mới được gửi ngay trong sự kiện kéo. Khi cần thử lại sau thiếu stamina/phản ứng trúng đòn, nhịp thử là 40 ms thời gian thực thay cho 250 ms thời gian trận. Pause vẫn dừng xử lý. Đây không phải thời gian chờ bắt buộc khi người chơi đổi hướng.
- Không đủ stamina thì giữ thế cũ, hiện “GUARD SWITCH / NOT ENOUGH STAMINA”. Không bỏ qua chi phí đường đi hoặc thời gian bị khựng vì trúng đòn.
- Hủy input, mất focus, ngừng giữ và tắt màn hình đều hủy kéo. Một input không sở hữu ngón tay sẽ không phát sự kiện thả để hủy nhầm thế đỡ khác.
- Bảng hướng D chỉ xuất hiện khi giữ, đặt phía trên cụm nút. Nút D nằm dưới/phải với cùng kích thước nút đánh. Thanh máu/ST và bản sửa vòng đời chữ KO được giữ.
- J/K/L dùng A/B/C. I hoặc Shift trái giữ thế đỡ trung tâm; thả một phím khi phím còn lại vẫn giữ không làm ngừng đỡ.
- Gán/lưu có 15 tổ hợp đánh A–C và 5 thế D. D chỉ nhận động tác Guard qua bảng gán/lưu. Giới hạn thư viện 50 chiêu và 20 frame giữ nguyên.
- Dữ liệu loadout cũ vẫn đọc bằng schema hiện có; các ô D tấn công cũ được giữ trong dữ liệu để tránh mất nội dung nhưng không còn tạo nút đánh D hoặc được kích hoạt. Không xóa các chiêu trong thư viện. Năm thế Guard đã gán tiếp tục dùng cho D.

## Kiểm tra

Thêm kiểm tra C# độc lập cho kéo dài rồi đổi lên/phải/xuống/trái bằng đoạn ngắn, về tâm, đứng yên, rung gần đường chéo, tọa độ không hợp lệ, hủy và nhấn lại.

Thêm/cập nhật NUnit cho ba nút đánh + một D đỡ trên ba tỉ lệ màn hình, đổi Guard ngay trước lần cập nhật animation, không thu phí lặp cho cùng thế và lý do từ chối khi thiếu stamina. Giữ các kiểm tra HUD và KO khởi tạo trên màn hình ẩn.

Theo AGENTS.md, không chạy Unity Test Runner, Play Mode hoặc scripted playtest. Kiểm tra ngoài Unity không xác nhận tương tác cảm ứng/vật lý thực tế trên thiết bị.

Kết quả ngoài Unity sau khi lưu:

- Biên dịch thành công: 18 nguồn runtime, 25 nguồn game/presentation, 20 nguồn test. Phần test dùng đúng các tham chiếu của Unity và runtime mới biên dịch trong bộ nhớ.
- 361 kiểm tra C# quy tắc/dữ liệu mẫu đạt, gồm 29 kiểm tra mới về nhận hướng đỡ và tương thích loadout. Bộ thay thế JsonUtility chỉ dùng cho công cụ ngoài Unity.
- 79 kiểm tra liên kết UI/prefab và tham chiếu scene chính đạt.
- Bốn phương thức chuyển động ngoài phạm vi cùng các quy tắc quay hướng/nhảy được bảo toàn.
- Đối chiếu 13 tệp đã lưu không khác bản sửa đã chuẩn bị; không có khoảng trắng thừa. git diff --check đạt.
- Chưa thực thi các NUnit hoặc Play Mode. Ảnh duyệt là hình trình bày, không phải ảnh xác nhận game đang chạy.
