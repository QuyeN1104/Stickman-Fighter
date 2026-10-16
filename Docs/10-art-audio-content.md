# 10 — Art, Audio & Content Specification

Trạng thái: art direction và danh mục sản xuất đề xuất; không có asset mỹ thuật đã tạo trong task tài liệu.

## 1. Ngôn ngữ hình ảnh

Người que tối giản nhưng có độ dày, khớp dễ nhận ra và silhouette đọc được ở màn nhỏ. Cơ thể và effect không dùng cùng độ sáng với nền. Võ thuật dựa trên tư thế, góc tay/chân và timing; không cần chi tiết khuôn mặt để truyền đạt trúng đòn.

MVP dùng sàn/trời trung tính, hai fighter khác sáng tối và ký hiệu P1/Dummy. Màu phụ phân biệt đội nhưng không là tín hiệu duy nhất. Không thêm background nhiều layer, glow hoặc blur làm mất contact. Camera 2D không nghiêng và không rung mạnh.

## 2. Phân lớp visual và physics

SpriteRenderer/visual attachment là child đọc pose body. Cosmetic tóc/áo/effect không có collider hay Rigidbody gameplay. Limb visual có thể dài theo collider nhưng không tự sửa collider từ animation. Attack trail chỉ bật khi vung, không giả hitbox dài hơn tay thật.

Đầu, torso, pelvis, upper arm/forearm/thigh/shin dùng sprite hình học hoặc vẽ tối giản; có pivot tương ứng body. Vạch màu nhỏ hoặc marker giúp đọc vai/khuỷu trong build calibration; có thể ẩn trong sản phẩm.

## 3. Feedback profiles

| Profile | Hình | Âm | Haptic/camera |
|---|---|---|---|
| Swing | Trail ngắn tùy tốc độ; không flash tại mục tiêu | Whoosh nhỏ | Không rung |
| Light hit | Flash contact nhỏ 35–45 ms | Impact ngắn | Rung ngắn tùy chọn; camera rất nhẹ |
| Heavy hit | Flash lớn hơn 60–75 ms, không che cả fighter | Impact trầm hơn | Rung/camera mạnh hơn có cap |
| Block | Shape khiên/tia lệch và nhãn BLOCK | Âm chắn phân biệt | Rung nhẹ riêng |
| Guard break | Shape vỡ + VỠ THẾ | Cue vỡ thế một lần | Impulse camera hữu hạn |
| Exhausted | Thanh stamina pulse + icon | Cue nhẹ tối đa một lần mỗi lần cạn | Không shake |
| KO | Text/panel rõ, drive mềm | Cue KO một lần | Không lặp rung kéo dài |

Mỗi profile là content do dev tune, ánh xạ từ HitResult/outcome/impact. Effect không trực tiếp sửa HP, motor hoặc timeScale. Nhiều contact của cùng hit chỉ phát một feedback chính. Có cooldown/cap khi nhiều hit đồng thời để tránh âm quá lớn.

## 4. Âm thanh

MVP cần jab swing, kick swing, light impact, heavy impact, block, guard break, KO và UI click tối giản. Có thể dùng placeholder hợp lệ về quyền sử dụng, đánh dấu nguồn/license. Không cần nhạc nền trong Combat Lab; nhạc menu phát triển sau.

Âm gameplay phản hồi ngay khi result được commit; không chờ hết animation UI. Dùng volume master/SFX; khi pause có thể giảm/mute gameplay loop, không tắt click Resume. Tránh clipping bằng gain profile và giới hạn âm đồng thời. Không yêu cầu mixer phức tạp trước khi số nguồn âm thực tế cần.

## 5. Nội dung theo giai đoạn

| Loại | MVP 1 | MVP 2 / local slice | Sản phẩm sau |
|---|---|---|---|
| Fighter rig | 1 rig Normal, 2 màu/marker | 2–3 preset cơ thể đã test | Preset mở rộng có kiểm định |
| Arena | 1 sàn phẳng + vách | Thêm 1 biến thể không hazard | Arena có art riêng, luật rõ |
| Skills | Jab, heavy punch, low kick, guard high | Hook, high kick, guard low, duck | Chỉ thêm sau khi tuning ổn |
| UI | Intro, Lab, Pause, KO, Settings | Menu, Library, Editor, Loadout | Online, marketplace, rank |
| Effects | Hit, block, break, KO tối giản | Profile rõ light/heavy | Cosmetics effect tách gameplay |
| AI | 3 dummy modes | AI luật đơn giản | Nhiều phong cách có reaction delay |

## 6. Quy trình authoring một skill

Tạo từ template → đặt keys → kiểm validator → pose preview → physics test hai facing → đánh đứng/guard → đo effort và damage → kiểm reset → đặt cue/VFX → lưu content version. Chỉ gán vào loadout mặc định khi tất cả bước đạt. Đòn không đạt reach hoặc thường tự ngã không được che bằng tăng damage.

Mỗi skill record cần ID, mô tả vai trò, duration/phases, attacking part, target joints, windows, restrictions, expected contact test, người tune/ngày và video tham chiếu. Không cần viết lore cho từng skill MVP.

## 7. Tiêu chí chất lượng asset

Silhouette đọc được trên màn nhỏ; không phân biệt hai tay chỉ bằng màu quá gần nhau; sprite pivot/collider khớp; effect không che 2 frame liên tiếp vùng contact chính khi test jab nhanh; UI tiếng Việt không fallback ô vuông. Âm không clipping ở volume mặc định và tắt rung/shake thực sự có hiệu lực.

Mọi asset ngoài phải có nguồn/license trong manifest khi nhập; chưa chọn nhà cung cấp hoặc mua asset trong task này. Không khóa style sản phẩm vào placeholder của MVP.
