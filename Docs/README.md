# Bộ tài liệu game võ thuật người que

Phiên bản tài liệu: 0.1 · Ngày: 16/10/2026 · Trạng thái: **bản thiết kế đề xuất để triển khai**, chưa phải mô tả game đã hoàn thành.

Tên làm việc: **Stick Fighter Physics**. Tên này dùng để trao đổi trong dự án, chưa phải tên phát hành.

## 1. Bắt đầu ở đâu

| Tài liệu | Câu hỏi được giải đáp |
|---|---|
| [01 — Product Vision](01-product-vision.md) | Game dành cho ai, có điểm khác biệt gì, ưu tiên điều gì? |
| [02 — GDD](02-game-design-document.md) | Người chơi làm gì, vòng lặp, chế độ chơi, thắng thua và tiến trình ra sao? |
| [03 — Controls & Game Feel](03-controls-game-feel.md) | Điều khiển, gesture, buffering, camera và cảm giác phản hồi hoạt động thế nào? |
| [04 — Physics & Character](04-physics-character.md) | Rig, balance, di chuyển, morphology và giới hạn vật lý được thiết kế thế nào? |
| [05 — Combat](05-combat-system.md) | Hit, damage, guard, stamina, stagger, cancel và KO được xử lý ra sao? |
| [06 — Skills & Editor](06-skills-editor.md) | Kỹ năng được biểu diễn, chạy, chỉnh sửa và kiểm tra thế nào? |
| [07 — Technical Design](07-technical-design.md) | Kiến trúc, trách nhiệm module, tick và điểm mở rộng nằm ở đâu? |
| [08 — Data & Persistence](08-data-persistence.md) | Schema, ID, validation, lưu file và tương thích phiên bản ra sao? |
| [09 — UI Screens](09-ui-screens.md) | Luồng màn hình, bố cục, tương tác và trạng thái lỗi là gì? |
| [10 — Art, Audio & Content](10-art-audio-content.md) | Phong cách, phản hồi nghe nhìn và danh mục nội dung cần sản xuất là gì? |
| [11 — MVP 1 Scope](11-mvp1-scope.md) | Bản đầu tiên phải chứng minh điều gì, làm và hoãn những gì? |
| [12 — MVP 1 Plan](12-mvp1-plan.md) | Làm theo thứ tự nào, bàn giao gì, kiểm chứng ra sao? |
| [13 — QA & Playtest](13-qa-playtest.md) | Đo độ mượt và nghiệm thu bằng kịch bản cụ thể nào? |
| [14 — Roadmap & Live Systems](14-roadmap-live-systems.md) | Editor, online, UGC, marketplace, rank và thương mại hóa phát triển thế nào? |
| [17 — Leg Locomotion](17-leg-locomotion.md) | Chân trụ/vung, IK, foot/ankle và nguồn tham khảo hoạt động thế nào? |
| [16 — MVP đang chạy](16-mvp-playguide.md) | Mở scene, thao tác và chỉnh nội dung bản Combat Lab hiện có thế nào? |
| [15 — Decisions & Sources](15-decisions-sources.md) | Phần nào đến từ PDF, phần nào được bổ sung, còn gì chưa xác nhận? |

Đọc nhanh để bắt đầu làm: **01 → 11 → 12 → 13 → 07**. Đọc toàn bộ thiết kế: theo thứ tự bảng.

## 2. Quy tắc sử dụng

- **Tầm nhìn sản phẩm** nằm ở 01–10 và 14. Một tính năng xuất hiện ở đây không có nghĩa phải làm trong MVP 1.
- **Phạm vi bàn giao MVP 1** chỉ do 11 quyết định; 12 chuyển phạm vi đó thành công việc; 13 quyết định bằng chứng nghiệm thu.
- Mọi số gameplay và ngân sách hiệu năng trong bộ tài liệu là **baseline đề xuất để thử**, trừ thông tin môi trường đã quan sát. Không số nào là kết quả benchmark.
- **Chốt thiết kế v0.1** = quy tắc dùng để lập trình bản thử. **Giả định** = lựa chọn làm việc có thể thay sau phản hồi. **Hoãn** = có định hướng nhưng chưa triển khai. **Cần quyết định** = chưa đủ bằng chứng để khóa.
- Nếu đổi một quy tắc, sửa tài liệu sở hữu quy tắc trước, sau đó cập nhật các tài liệu liên quan. Không duy trì nhiều bản công thức damage hoặc nhiều bộ tiêu chí Done khác nhau.
- Mã yêu cầu `M1-*`, công việc `P-*` và kiểm thử `Q-*` dùng để truy vết trong 11–13. Chỉ đánh dấu hoàn tất khi có build và bằng chứng.

## 3. Hiện trạng khi bắt đầu biên soạn (lịch sử)

Kiểm tra ngày 16/10/2026:

| Hạng mục | Quan sát |
|---|---|
| Unity | `ProjectSettings/ProjectVersion.txt`: `6000.3.16f1` |
| Packages | Input System `1.19.0`, uGUI `2.0.0`, Test Framework `1.6.0` đã khai báo |
| Gameplay C# nhìn thấy | `Assets/Scripts/KeyboardCube.cs`: di chuyển Transform bằng bàn phím |
| Scene | Có `Assets/Scenes/SampleScene.unity`; chưa kiểm chứng chạy trong Editor |
| Combat, rig, skill editor | Chưa thấy mã triển khai trong lần khảo sát này |
| Thay đổi có sẵn | Scene, packages, project settings và script đang có thay đổi; bộ tài liệu không sửa chúng |

`KeyboardCube` là thử nghiệm input, không phải nền tảng movement vật lý của fighter. Không suy ra combat đã tồn tại từ tên scene hay packages.

## 4. Nguồn và phạm vi biên soạn

Nguồn gốc là PDF 72 trang tại thư mục gốc. Bộ này giữ luận điểm chính: **keyframe → góc khớp mục tiêu → motor có giới hạn lực → va chạm thật → kết quả combat**. Người chơi tạo chuyển động; engine quyết định sức mạnh.

Thay đổi quan trọng theo yêu cầu hiện tại: MVP hai tuần trong PDF được tách thành **MVP 1 kiểm chứng tương tác** và **MVP 2 kiểm chứng sáng tạo kỹ năng**. Editor người dùng và lưu kỹ năng tùy chỉnh vẫn thuộc sản phẩm, được đặc tả chi tiết; không bị xóa khỏi tầm nhìn.

Các dịch vụ, giá, SDK và chính sách store được đề cập trong PDF không được mặc nhiên xem là thông tin còn hiệu lực. Xem 15 về nguồn đối chiếu và giới hạn xác minh.

## 5. Bản triển khai hiện tại

Đã thêm Combat Lab local trong `Assets/_Project/`, skill/tuning assets, HUD và test assembly. Xem [hướng dẫn chơi MVP](16-mvp-playguide.md) để biết chức năng hiện có và giới hạn; xem `Reports/` cho bằng chứng kiểm tra. Snapshot ở mục 3 ghi lại thời điểm trước triển khai, không còn mô tả mã gameplay mới nhất.

Bản sửa khớp/chân sau phản hồi: [kết quả và cách thử](Reports/mvp1-rig-fix.md).

Rig v2 bổ sung bàn chân/cổ chân và planner bước: [thiết kế](17-leg-locomotion.md), [kiểm chứng](Reports/mvp1-walking.md). Báo cáo rig trước đó thuộc phiên bản chưa có planner này.

Đợt sửa theo đánh giá active ragdoll: COM/contact support, IK nhất quán, giới hạn gối và touchdown: [kết quả](Reports/mvp1-balance.md). Báo cáo này thay baseline bước đi trước đó; không tạo build mới.
