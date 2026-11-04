# Lần 11 — rà tính nhất quán thư viện move và Guard

## Phát hiện

| Phần | Hiện trạng trong mã | Hướng xử lý |
| --- | --- | --- |
| My Moves | MoveLibraryController vẫn tạo hai nút EQUIP A/B riêng | Thay bằng Gán nút cho move đang chọn, hiển thị A–C và D |
| Chi tiết move | Chuỗi loại move chứa cả hướng dẫn dài, bị cắt trong ảnh | Tách loại/thời lượng, danh sách nút đang dùng và thông số Guard |
| Save khi sửa | Đổi tên có thể tự sinh ID mới trong SaveDraft | Edit giữ ID; chỉ Copy hoặc Create sinh ID mới |
| Tạo mới | Có ba factory mẫu nhưng UI lựa chọn loại chưa rõ | Chọn Đấm/Đá/Đỡ rồi mở editor với đúng mẫu và frame ban đầu |
| Copy/Delete | MoveStore chưa có API tương ứng | Kiểm soát theo ID ổn định và nội dung đã duyệt; không dùng chỉ số danh sách làm định danh |
| Guard vào thế | Hệ số 8 ST/đơn vị đường đi; Compact Guard từ trung lập tốn khoảng 29,20 ST | Đề xuất hệ số 2, giảm khoảng 75%, vẫn phụ thuộc đường đi thực |
| Guard đang giữ | Mọi động tác dùng chung tốc độ hồi 4 ST/giây | Tính tốc độ hồi theo độ phức tạp của đúng move đang giữ |
| Guard trong editor/HUD | Chưa hiện đầy đủ cả phí vào thế và tốc độ hồi riêng | Cùng đọc một phép tính; hiển thị số thập phân để thấy khác biệt |
| Camera menu | Camera arena xuất RenderTexture và bị tắt theo arena ở menu | Camera hiển thị UI độc lập, không render vật thể, không thêm AudioListener |

Các màn gán/lưu hiện đã có 15 tổ hợp A–C và 5 thế D. Giới hạn 50 chiêu, 20 frame đã được kiểm tra ở lớp dữ liệu; giữ nguyên.

## Bản duyệt

- Nguồn tương tác: move-library-review.html trong vùng visualization của cuộc trò chuyện.
- Ảnh: output/round11-ui-review/{library,assign,create,copy,delete,guard,editor}.png.
- Dữ liệu mẫu chỉ sống trong bản trình bày, không đọc hay sửa thư viện move thật.
- 17 kiểm tra tương tác trình bày ngoài Unity đã đạt: bỏ nút A/B cũ, 20 tổ hợp, không gán đòn vào D, copy không tự gán, đổi tên không thêm chiêu, hủy xóa, xóa copy không xóa gốc, xác nhận liệt kê nút bị ảnh hưởng, chọn ba loại và mẫu năm frame, bố cục hẹp.

## Bản đã cài

Người dùng đã duyệt toàn bộ bố cục và quy tắc. My Moves có Edit, Assign, Copy và Delete trên chiêu đang chọn. Assign mở 15 tổ hợp A–C và 5 thế D, đánh dấu sẵn các ô đang dùng chiêu. Bỏ chọn một ô của chiêu sẽ trả ô đó về mặc định. Tạo mới nạp mẫu Đấm, Đá hoặc Đỡ với 5 frame; chiêu chỉ vào thư viện khi lưu.

Đổi tên khi Edit giữ ID. Copy tạo ID riêng và không tự gán nút. Delete kiểm tra lại bản đã lưu và các gán nút trước khi ghi dấu xóa, sau đó dọn tệp chính và backup của đúng ID. Dấu xóa ngăn backup còn sót khôi phục chiêu và cho phép các ô dùng ID đó về mẫu riêng của từng ô. Các thao tác ghi dùng khóa chung và tiếp tục giữ giới hạn 50 chiêu, 20 frame.

Phí Guard mặc định giảm từ 8 xuống 2 ST mỗi đơn vị đường đi. Compact Guard từ trung lập giảm từ khoảng 29,20 xuống 7,30 ST. Khi giữ, tốc độ hồi cơ sở được chia cho 1 cộng 0,35 lần độ phức tạp đường đi. Thả Guard vẫn hồi 12 ST/giây với cấu hình mặc định. Thư viện, editor và HUD đọc cùng quy tắc. Camera menu dùng lại camera hiển thị hợp lệ hoặc tạo camera nền khi cần.

Biên dịch tĩnh đạt cho 18 tệp runtime, 27 tệp game và 24 tệp test với tham chiếu Unity. Đạt 361 kiểm tra quy tắc cũ, 129 kiểm tra quản lý move và stamina mới, 77 kiểm tra liên kết prefab. Các kiểm tra lưu dữ liệu chạy trên thư mục mẫu và dùng bộ mã hóa JSON thay thế. Play Mode và Unity Test Runner chưa được chạy.
