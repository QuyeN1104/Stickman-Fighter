# Lần 7 — sửa HUD, nút đỡ, stamina đánh hụt và âm KO

Các chỉnh sửa này sửa hành vi trong phạm vi UI/chiến đấu đã duyệt.

- Đưa cả cụm Guard về neo dưới/phải, ngay bên trái A–D. Khoảng trống giữa nút Guard và cột A/C là 135 đơn vị trên thiết kế 1600 × 900; giữ khoảng cách này trên màn rộng.
- Console Unity xác nhận NullReferenceException ở OfflineGameController.Health, gọi từ RefreshHealth. Đường cập nhật thanh máu mẫu cũ bị lỗi trước khi đến HUD mới, khiến cả HP và ST nhìn như không thay đổi. Đã bỏ các tham chiếu/bar/đồng hồ mẫu cũ khỏi controller. HUD mới đọc trực tiếp Health và Stamina của hai fighter; cập nhật sau Update của fighter và khi nhận thông báo sát thương.
- AttackProfile có chi phí stamina đáng tin cậy: đấm 12, đá 18. Chiêu tự tạo dùng mức của loại Đấm/Đá đã chọn. Không phụ thuộc vào việc đòn có chạm đối thủ.
- Kiểm tra đủ stamina trước khi nhận chiêu. Trừ đúng một lần khi BeginAttack thực sự bắt đầu, gồm cả chiêu lấy từ hàng đợi. Thay/hủy chiêu đang đợi không thu phí; chiêu đã bắt đầu bị hủy không hoàn phí. Chi phí Guard theo đường đi và tốc độ hồi 12 ST/giây khi thả, 4 khi đỡ vẫn giữ nguyên.
- Bỏ tải/phát clip âm thanh KO. Tia chạm, slow motion, chữ KO và các âm khác giữ nguyên. Cue KO vẫn đi qua phần hình ảnh kể cả không có clip.

## Kiểm tra hồi quy

Thêm NUnit cho HUD Training/Battle khi không có tham chiếu thanh cũ, HP/ST của cả hai, HP về 0, vị trí nút đỡ trên ba tỉ lệ màn hình, và vòng đời stamina chiêu: đánh hụt, chiêu tự tạo, không trừ lặp, thay/hủy chiêu đang đợi, thiếu stamina, controller từ chối chiêu.

Kết quả kiểm tra ngoài Unity:

- Biên dịch tĩnh đạt: 18 nguồn runtime, 25 nguồn game và 20 nguồn test.
- 332 kiểm tra C# quy tắc/dữ liệu mẫu đạt; công cụ dùng JsonUtility thay thế riêng, không xác nhận native Unity serialization.
- 79 liên kết prefab/UI và tham chiếu scene chính đạt.
- Bốn phương thức chuyển động ngoài phạm vi cùng cổng đổi hướng được giữ nguyên.
- git diff --check không báo lỗi khoảng trắng.

Theo AGENTS.md, không chạy Unity Test Runner, Play Mode hoặc scripted playtest. Biên dịch C# và các kiểm tra quy tắc ngoài Unity không thay thế kiểm tra tương tác thực tế trong Editor/điện thoại.

Nếu game đang chạy bản cũ, dừng Play rồi chạy lại để khởi tạo lại giao diện và controller. Không cần tạo lại scene, không xóa dữ liệu chiêu đã lưu.
