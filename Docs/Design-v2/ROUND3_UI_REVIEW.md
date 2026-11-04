# Lần 3 — bản duyệt UI: cơ thể, điều khiển và đỡ đòn

## Trạng thái

**Lưu trữ bản duyệt:** người dùng đã yêu cầu “cài đặt nó đi”; chức năng thật đã được nối vào dự án. Xem [cài đặt và hướng dẫn lần 4](ROUND4_IMPLEMENTATION.md). Nội dung và số liệu mẫu bên dưới mô tả giai đoạn duyệt UI trước khi triển khai, không phải trạng thái gameplay hiện tại.

Đây là bản UI với dữ liệu mẫu, theo quy trình UI-first trong AGENTS.md. Chưa nối đỡ đòn, stamina, các ô gán chiêu mới hoặc giới hạn dữ liệu vào trận đấu thật. Không chỉnh sửa scene game hiện tại, prefab võ sĩ, chiêu hoặc tệp lưu của người chơi.

Lựa chọn người dùng đã xác nhận:
- Thay A/B bằng tổng cộng bốn nút A–D.
- Thông số tỉ lệ cơ thể nằm trong Inspector của Unity, nhóm **Body Proportions**. Bảng cơ thể trong bản duyệt là công cụ so sánh, không phải đề xuất thêm một màn hình tùy biến cho người chơi.

## Xem bản duyệt

Mở [bản xem thử có tương tác](../../output/round3-ui-review/index.html). Không cần mạng. Bản này có các màn hình Đấu tập, Cơ thể/Inspector, Tạo chiêu, Thư viện và bảng gán chiêu.

Nguồn UI Unity tách riêng:
- Assets/UIReview/Runtime/Round3UiReview.cs
- Assets/UIReview/Runtime/Round3GesturePreview.cs
- Assets/UIReview/Editor/Round3ReviewBuilder.cs

Menu **Tools > Stick Fighter > UI Review > Open Round 3 Preview** tạo/mở scene riêng Round3Review.unity. Lệnh không thay entry scene hoặc Build Settings của game. Scene chứa một Canvas, GraphicRaycaster và một EventSystem. Bấm Play thủ công để thao tác UI mẫu; công cụ này không gọi các fighter/controller chiến đấu hiện tại. Bản HTML và nguồn uGUI dùng cùng bố cục chức năng và cùng giá trị mẫu; ảnh chụp HTML không phải ảnh Unity.

## Không có hình bàn chân, chân dài hơn

Mẫu được vẽ bằng đùi/cẳng chân, kết thúc bằng đầu tròn ở điểm tì, không có đoạn bàn chân ngang.

Thông số Body Proportions dự kiến:
| Thông số | Mặc định đề xuất | Khoảng chỉnh |
| --- | ---: | ---: |
| Thigh Length | 0,64 | 0,35–0,95 |
| Shin Length | 0,64 | 0,35–0,95 |
| Torso Length | 0,83 | 0,55–1,20 |
| Upper Arm Length | 0,40 | 0,25–0,70 |
| Forearm Length | 0,37 | 0,25–0,70 |
| Head Diameter | 0,52 | 0,35–0,75 |
| Limb Width | 0,18 | 0,10–0,28 |
| Stance Width | 0,46 | 0,25–0,75 |

Đùi/cẳng chân hiện tại là 0,51; đề xuất 0,64 làm tổng chiều dài chân tăng khoảng 25%. Bản mẫu giữ hai điểm tì trên sàn, đầu gối hơi gập, hông nằm giữa các điểm tì. Đây là minh họa tư thế, chưa phải bằng chứng thăng bằng vật lý.

Khi nối vào game sau duyệt: dùng chung thông số cho rig thật và rig tạo chiêu, giữ chiều dài xương cố định, cập nhật capsule/chiều cao hông theo tỉ lệ, giữ điểm chống đỡ ẩn và dùng đầu cẳng chân làm điểm chạm. Các điểm gót/mũi của hình bàn chân cũ phải được bỏ khỏi dò đòn để tránh gây sát thương bằng phần hình đã bỏ.

## Bốn nút A–D

Mỗi nút có 5 ô gán, tổng cộng 20:
- Nhấn thường.
- Giữ và kéo lên / phải / xuống / trái.

Bản duyệt dùng thời gian giữ 0,18 giây và vùng giữa 32 đơn vị UI. Mở vòng chọn khi giữ, làm nổi hướng kéo và xác nhận khi thả tay. Kéo về giữa để chọn nhấn thường. Giữ mà không kéo cũng dùng ô nhấn thường khi thả. Kéo quá nhanh trước khi giữ đủ thì hủy, tránh chọn nhầm chiêu. Pointer cancel, đổi màn hình hoặc mất focus không phát chiêu.

Mỗi nút nhận pointer riêng để vẫn có thể dùng ngón khác cho di chuyển. Bảng gán cho phép đổi chiêu của từng nút/từng hướng bằng dữ liệu mẫu; không ghi vào loadout thật.

Nút **ĐỠ ĐÒN** riêng dùng thao tác giữ. Kiểu Guard cũng xuất hiện riêng trong bộ tạo và thư viện, và có thể được gán vào các ô A–D theo thiết kế cuối sau duyệt.

## Đỡ đòn và stamina

Bản duyệt minh họa tư thế cảnh giác hơn bằng cách đưa hai tay lên và giữ thân vững.

Hệ số mẫu cho phần sát thương còn nhận:
- Đầu: **100%**, luôn giữ nguyên như khi không đỡ.
- Thân: 30%.
- Tay: 15%.
- Chân: 40%.

Đây là các giá trị đề xuất để duyệt, không phải luật chiến đấu đã được triển khai. Nút thử vị trí dùng một đòn mẫu 20 damage: đầu nhận 20, thân 6, tay 3, chân 8 khi chọn Guard.

Chi phí mẫu khi vào thế:
| Thế | Tổng đường di chuyển mẫu | Stamina mẫu |
| --- | ---: | ---: |
| Gọn | 0,84 đơn vị | 17 |
| Chuyển thế | 1,46 đơn vị | 29 |
| Phức tạp | 2,10 đơn vị | 42 |

Chi phí phụ thuộc tổng đường di chuyển **để vào tư thế**, không phụ thuộc số frame đơn thuần. Giữ nguyên tư thế không tạo thêm quãng đường, nên không cộng chi phí chuyển động liên tục. Cách tính thực sau duyệt sẽ lấy đường đi các khớp trong hệ tọa độ cơ thể, gồm chuyển từ tư thế hiện tại; không tính quãng đường chạy của cả võ sĩ. Tư thế đi vòng rồi trở về vẫn phải tốn hơn đường đi ngắn. Hệ số và quy tắc hồi stamina cần được đưa ra thông số để cân chỉnh.

Vị trí đầu/thân/tay/chân phải được nhận diện từ các bộ phận đang vẽ; capsule thân hiện tại không đủ để phân loại vùng nhận đòn. Chưa dùng vị trí trung tâm capsule để giả lập cơ chế này trong gameplay.

## 50 động tác / 20 frame

UI có bộ đếm, trạng thái đủ 50/50 và nút lưu mới bị vô hiệu hóa; timeline dừng ở 20 frame. Đấm, đá và đỡ dùng chung tổng giới hạn 50.

Khi nối dữ liệu sau duyệt:
- Chặn tạo mới ở 50; cập nhật một động tác hiện có không tăng số lượng.
- Kiểm tra tối đa 20 thời điểm tư thế trên toàn động tác, gồm tư thế đầu/cuối; không chỉ giới hạn riêng mỗi joint track.
- Áp dụng cùng giới hạn ở editor, validator, store, snapshot thử chiêu và loadout.
- Không tự xóa các tệp cũ nếu đang quá 50 hoặc quá 20 frame. Hiển thị rõ, cho cập nhật/giảm frame trước khi lưu theo giới hạn mới; bảo toàn bản gốc.
- Bản hiện tại vẫn là 128 động tác, 64 key/track và editor thêm tối đa 16 tư thế. Các giới hạn thật chưa được đổi trong bước UI-first này.

## Kiểm tra

- Kiểm tra cú pháp và biên dịch các nguồn UI C# mới với thư viện Unity đã cài, bên ngoài Editor.
- Kiểm tra bản HTML bằng trình duyệt cục bộ: bốn nút, nhấn và kéo bốn hướng, hủy thao tác, giữ/thả đỡ, 20 cách gán, slider tỉ lệ, điểm tì, đầu/thân nhận sát thương mẫu, giới hạn UI 20/50 và bố cục ngang 1280×720.
- Không chạy Unity NUnit, Play Mode hoặc playtest điều khiển Editor. AGENTS.md yêu cầu cho phép riêng.
- Ảnh PNG và verification.json trong output/round3-ui-review là bằng chứng của bản HTML. Chưa xác nhận layout hoặc tương tác bằng cách chạy Unity; chưa xác nhận thăng bằng, giảm sát thương, stamina hay giới hạn lưu trong game.

## Quyết định cần duyệt

Duyệt bố cục bốn nút, thao tác giữ-kéo-thả, nút đỡ riêng, nhóm Inspector và các trạng thái UI. Sau duyệt mới triển khai và nối vào gameplay/persistence theo AGENTS.md.
