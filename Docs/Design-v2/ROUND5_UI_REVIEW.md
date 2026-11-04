# Lần 5 — bản duyệt điều khiển, lưu tổ hợp và nhịp va chạm

## Trạng thái và phạm vi

**Đã duyệt và cài đặt:** người dùng đồng ý bố cục, yêu cầu lực văng nặng hơn và không hất bổng cao, rồi yêu cầu cài đặt. Xem [triển khai lần 6](ROUND6_IMPLEMENTATION.md). Nội dung dưới đây lưu lại giai đoạn duyệt UI trước khi cài, không phải trạng thái game hiện tại.

Bản duyệt đã hoàn thành bằng HTML/CSS/SVG, có tương tác và dữ liệu mẫu. **Chưa cài các thay đổi lần 5 vào game Unity.** Theo [AGENTS.md](../../AGENTS.md), “Do not implement or connect the underlying gameplay, combat, persistence, AI, networking, or other feature logic until the user explicitly approves the relevant UI.”

Yêu cầu lần này mở rộng phạm vi đã duyệt trước: Guard có 5 thế và đổi liên tục khi giữ; HUD hai võ sĩ; gán tổ hợp khi lưu; slow motion mỗi lần chạm đòn; chuỗi hất văng rồi KO, bao gồm cùng thua.

Mở [bản thử tương tác](../../output/round5-ui-review/index.html). Không cần mạng. Ảnh và các phép kiểm tra thuộc bản HTML, không phải Unity.

## Cách duyệt

1. Ở **Đấu & đỡ đòn**, nhấn giữ tâm nút ĐỠ: thế trung tâm kích hoạt ngay.
2. Vẫn giữ ngón tay/chuột, kéo lên/phải/xuống/trái rồi kéo về tâm. Thế đang chọn thay đổi ngay, không cần thả.
3. Thả tay để ngừng đỡ. Mất focus hoặc hủy pointer cũng kết thúc giữ.
4. A–D giữ quy tắc cũ: nhấn thường hoặc giữ 0,18 giây, kéo rồi thả để dùng chiêu. Thả mới thực hiện, khác thao tác duy trì Guard.
5. Bấm **Sửa và lưu chiêu → LƯU & GÁN CHIÊU**. Hộp lưu hiện đồng thời 20 tổ hợp của A–D, cho chọn nhiều ô.
6. Chọn loại **Đỡ đòn**, mở lại hộp lưu để chọn thêm tâm và bốn hướng của nút ĐỠ.
7. Ở **Đủ các tổ hợp**, xem/đổi 20 cách gán A–D và 5 thế Guard bằng dữ liệu mẫu. Nhóm Guard chỉ nhận động tác đỡ.
8. Bấm **Chạm đòn**, **Đỡ trúng đòn**, **KO đối thủ**, **KO cả hai** để xem các nhịp trình bày. Đặt lại hoặc Xem lại nhịp KO để duyệt thêm.

Các nút di chuyển/nhảy và frame trong bản duyệt chỉ minh họa UI. Lưu chỉ cập nhật dữ liệu trong bộ nhớ của trang; tải lại trang khôi phục mẫu. Không đọc hoặc ghi thư viện thật.

## Nút Guard và stamina

Người dùng xác nhận stamina vẫn hồi lúc giữ nhưng ít hơn lúc thả. Hai tốc độ cố định đề xuất cho lượt duyệt:

| Trạng thái | Hồi stamina mẫu |
| --- | ---: |
| Đang thả đỡ | 12 ST/giây |
| Đang giữ đỡ | 4 ST/giây |
| Đã KO | Dừng hồi |

Không tăng tốc theo lượng stamina thiếu. Mức trên áp dụng cho cả hai võ sĩ. Bản mẫu dùng quãng thời gian trình bày của trận nên tốc độ theo giây thực chậm đi trong nhịp slow motion; các con số trên tính theo giây của trận.

Tâm và 4 hướng của Guard gán độc lập. Chuyển hướng khi giữ thay thế tư thế hiện tại, không phát đòn khi thả. Để thể hiện trạng thái, HTML tạm dùng phí mẫu 18 ST khi bắt đầu và 8 ST khi đổi thế; **đây không phải công thức gameplay mới**. Giữ nguyên hướng không trừ lặp.

Khi được duyệt, chi phí thật tiếp tục dựa trên tổng quãng đường của các điểm khớp từ tư thế hiện tại tới/chạy qua thế mới, theo yêu cầu trước. Đầu vẫn nhận đủ sát thương; thay đổi giao diện không có nghĩa Guard cao làm đầu được giảm sát thương.

## HUD và hộp lưu

- Hai thanh HP đều đỏ (#e83c4c), hai thanh stamina đều vàng (#ffd531).
- Mỗi võ sĩ có tên, HP, số ST và tốc độ hồi theo trạng thái.
- Bố cục giữ cụm A–D ở góc dưới phải và nút Guard ở giữa dưới, với tên hướng/thế đang giữ.
- Hộp lưu: A/B/C/D × nhấn thường/lên/phải/xuống/trái = 20 ô, cộng 5 ô Guard. Có thể chọn nhiều ô hoặc bỏ hết để chỉ lưu thư viện.
- Động tác Đấm/Đá không thể chọn 5 ô Guard; Guard có thể gán cả vào A–D và nút đỡ riêng.
- Giữ giới hạn 50 động tác và 20 frame. Bản mẫu hiển thị số liệu ví dụ; không thay validator/store hiện hành.

## Nhịp va chạm và KO đề xuất

| Mốc trình bày | Hành vi mẫu |
| --- | --- |
| Chạm đòn | Tia/ring ngắn ngay tại điểm chạm; âm trầm tùy bật |
| Khoảng 0–90 ms | Chậm còn 0,18× |
| Khoảng 90–230 ms | Trả dần về 1×; đối thủ giật lùi |
| Đòn quyết định | HP về 0, nhịp chậm 0,18×; nạn nhân bị hất ra và nhấc lên nhẹ |
| Khoảng 860 ms sau đòn quyết định | Hiện KO sau đoạn hất văng |
| Cả hai về 0 | Hất văng hai phía, hiện DOUBLE KO / CẢ HAI CÙNG BỊ HẠ |

Các mốc tính theo thời gian thực của hiệu ứng mẫu. Chuyển động võ sĩ và lực đẩy trong HTML là hoạt họa dựng sẵn, **không chứng minh mô phỏng Rigidbody2D, quãng bay hoặc xử lý hai đòn đồng thời**.

Cảm giác mạnh/sắc trong bản duyệt đến từ điểm chạm rõ, tư thế tấn công nhanh, tia ngắn, lực giật, nhịp chậm ngắn và khoảng dừng riêng cho KO. Có lựa chọn Giảm chuyển động để tắt rung; âm minh họa chỉ phát sau khi người dùng bật.

## Phần sẽ nối sau khi duyệt

- uGUI dùng lại màn hình hiện có và điểm neo đã sửa ở lần 4, không sinh Canvas/EventSystem mới.
- Guard nhận một pointer, chọn tâm/hướng khi còn giữ, chuyển mượt từ tư thế đang chạy và tính phí chuyển thế thật; hủy an toàn khi đổi màn hình/pause.
- Loadout mới lưu 5 ID Guard và giữ đủ 20 ID A–D; chuyển dữ liệu cũ vào ô Guard trung tâm, không xóa bản gốc.
- SaveDialog chọn nhiều ô; lưu chiêu thành công rồi mới cập nhật các tổ hợp đã chọn. Các ô khác giữ nguyên.
- Một bộ quản lý nhịp duy nhất điều khiển slow motion, có ưu tiên KO và pause; kết thúc/reset không được để kẹt tốc độ chậm. Đòn giữ tiếp xúc không liên tục kích hoạt hiệu ứng mỗi tick.
- Xử lý kết quả các đòn cùng nhịp trước khi chốt KO để hỗ trợ cả hai cùng hết máu. Lực hất theo hướng tác động, có thành phần lên nhẹ, sau đó mới hiện chữ và màn kết quả.
- Tăng độ sắc của phản hồi và đòn mặc định, giữ thời lượng/frame người dùng tự tạo. Không tự tăng sát thương chỉ để tạo cảm giác mạnh.

## Kiểm tra và bằng chứng

- **44 phép kiểm tra UI trong Chrome cục bộ đạt**, gồm đổi đủ 5 thế không thả, không trừ phí giữ lặp, hồi 12/s và 4/s, A–D nhấn/kéo, đủ 25 cách gán, lưu mẫu nhiều ô, KO sau hất văng, DOUBLE KO, giảm rung và bố cục 1280×720.
- Sai số phép đo trong [verification.json](../../output/round5-ui-review/verification.json) do nhịp dựng khung hình; không phải phép đo stamina Unity.
- Đã so sánh hash **143 tệp** mã/tài nguyên/cấu hình trong Assets, Packages, ProjectSettings: không thay đổi tệp nào trong lượt làm bản duyệt này.
- Không chạy Unity, Test Runner, scripted Unity playtest hoặc chỉnh phiên game đang mở.
- Không thay package, project setting, prefab, scene hoặc dữ liệu người chơi.
- Nguồn mới chỉ nằm ở output/round5-ui-review, Tools/check_round5_ui.mjs và tài liệu này.

Ảnh chính: [đấu tập](../../output/round5-ui-review/preview-combat.png), [chuyển Guard](../../output/round5-ui-review/preview-guard-switch.png), [lưu đủ tổ hợp](../../output/round5-ui-review/preview-save-guard.png), [va chạm](../../output/round5-ui-review/preview-impact.png), [hất văng](../../output/round5-ui-review/preview-knockback.png), [KO](../../output/round5-ui-review/preview-ko.png), [cùng KO](../../output/round5-ui-review/preview-double-ko.png).

## Tham khảo và đánh giá phạm vi hình ảnh

Đã tham khảo các skill ui, ui-ugui và craft-game-floors; các reference game-feel.md, vfx.md, visual-scorecard.md. Giữ hình nền Gym và phong cách xanh đậm/xanh ngọc sẵn có; màu HP/ST theo yêu cầu người dùng. Không tạo art bible hoặc commit thay đổi đang dở của người dùng.

Các trang Unity 6000.3 đã đọc để chuẩn bị giai đoạn nối: [Time.timeScale](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/time/timescale), [Time.unscaledDeltaTime](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/time/unscaleddeltatime), [ObjectPool](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/pool/objectpool1), [ParticleSystemRenderer](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/particlesystemrenderer).

Đánh giá sau lượt chỉnh chỉ áp dụng các khung HTML đã xem; không chấm chất lượng gameplay Unity:

- palette discipline: 4/5 — HP/ST có màu thống nhất, giữ màu nhân vật/nền hiện có.
- style uniformity: 4/5 — hình que, chữ đậm và panel theo cùng phong cách.
- lighting depth / 2D outline discipline: 3/5 — dùng lại ảnh Gym, nét nhân vật nhất quán; không có lượt chỉnh lighting 2D Unity.
- silhouette: 4/5 — hai võ sĩ phân biệt rõ, không có hình bàn chân, tư thế hất văng đọc được.
- UI intentionality: 4/5 — 25 ô rõ nhãn, trạng thái Guard riêng, controls nằm trong khung ngang.
- feedback visibility: 4/5 — tia ngay vị trí chạm, nhịp chậm và chữ KO sau hất văng.

Lượt chỉnh hình ảnh đã hạ/cân tỉ lệ nhân vật để tay đỡ cao không bị HP che, giấu thẻ trạng thái khi KO để không che người bay, căn tia va chạm sát đòn và cho toàn bộ bản duyệt vừa chiều cao ngang. Các bước Play/physics của craft skill được để lại vì AGENTS.md yêu cầu duyệt UI trước và cấm chạy Unity tests khi chưa được yêu cầu riêng.
