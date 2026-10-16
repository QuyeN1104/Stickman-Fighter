# 15 — Decisions, Assumptions & Sources

Trạng thái: sổ quyết định v0.1 · Ngày đối chiếu: 16/10/2026. “Chốt v0.1” là baseline thiết kế để bắt đầu, không có nghĩa đã được người dùng phê duyệt từng chi tiết hoặc đã thử thành công.

## 1. Tài liệu gốc

PDF: **Tài liệu thiết kế và kế hoạch phát triển game võ thuật người que trên Unity 6.3 LTS.pdf**, 72 trang, nằm ở thư mục gốc. Đã đọc toàn bộ text trích xuất. Chưa đánh giá độ chính xác của mọi phát biểu dịch vụ, ngày phát hành và chính sách trong PDF.

| Chủ đề / trang PDF (số trang hiển thị) | Chuyển thành tài liệu | Cách xử lý |
|---|---|---|
| MVP hai tuần, tr.1–2 | 01,11,12 | Tách M1 feel và M2 editor theo mục tiêu hiện tại |
| Luồng gameplay/kiến trúc, tr.2–8 | 07 | Giữ boundaries; bỏ scaffolding dịch vụ chưa dùng |
| Rig/motor/interpolation/input, tr.9–18 | 03,04,06 | Chi tiết hóa sign, limits, gesture lifecycle và facing |
| Damage/registry/stamina/guard/interruption, tr.18–27 | 05 | Giữ physical intent; chốt metric baseline, trade và exhaustion |
| Morphology, tr.26–28 | 02,04,14 | Giữ trade-offs; nhiều presets hoãn khỏi M1 |
| Data/editor/validation, tr.28–36 | 06,08,09 | Schema/limits/dirty/undo/lỗi lưu được bổ sung |
| Cloud/network, tr.37–43 | 07,14 | Định hướng theo authority, chưa chọn SDK/provider |
| Cosmetics/IAP/ads/UGC/rank, tr.43–53 | 09,14 | Giữ đầy đủ nhóm chức năng, ghi rõ chưa triển khai |
| Editor/preview/loadout/movement/balance, tr.53–60 | 03,04,06,09 | Tách preview ghost và physics; thêm lifecycle |
| Plan/tests/risks/config, tr.61–70 | 11,12,13 | Đổi sang plan theo cổng với tiêu chí đo thật |
| Nguồn tham khảo, tr.71–72 | 15 | Đối chiếu chọn lọc core API; chưa xác minh toàn bộ services |

Mốc trang có thể giao nhau vì một chủ đề trải nhiều trang. Không coi bảng này là trích dẫn cho các số balance mới được bổ sung.

## 2. Quyết định thiết kế v0.1

| ID | Quyết định | Lý do / tác động | Tài liệu sở hữu |
|---|---|---|---|
| D-01 | Giữ Unity 6000.3.16f1 | Đúng ProjectVersion hiện có; không đổi môi trường trong task docs | 07 |
| D-02 | Physics2D articulated, motor cap; không Transform animation combat | Bảo vệ khác biệt của game | 04 |
| D-03 | M1 chỉ Interaction Lab; editor/custom persistence sang M2 | Ưu tiên độ mượt và chứng minh core trước | 11 |
| D-04 | Rig v2: 13 bodies/12 joints; hands gộp forearm, foot/ankle riêng | Thay rig v1 sau phản hồi chân trượt và thiếu pha bước; thêm sole/ankle để chịu lực và dùng IK hai đoạn | 04,17 |
| D-05 | Data skill chung built-in/custom, cùng validator/runtime | Tránh hai hệ kỹ năng phải duy trì | 06,08 |
| D-06 | Windows là interval, sample giữa physics step | Đóng/mở có quy tắc; stop không để window treo | 06 |
| D-07 | M1 3 nút, chỉ một swipe Up; guard toggle | Kiểm chứng input tối thiểu nhưng đủ loại hành động | 03 |
| D-08 | Visual hit accent baseline, chưa đóng băng physics | Timeline dừng không có nghĩa rigidbody dừng; cần thử riêng | 03 |
| D-09 | Effort combat tách balance/idle; jump cost engine cố định | Tránh đứng yên cạn stamina, giữ calibration đơn giản | 05 |
| D-10 | Damage mass body proxy, không tuyên bố năng lượng truyền thực | Metric nhỏ, test được; cho phép nâng cấp sau | 05 |
| D-11 | Batch hit cho phép trade; registry theo part/window | Không phụ thuộc callback order hoặc collider count | 05,07 |
| D-12 | Schema enum số khóa ID; không tangents v1 | Phù hợp serializer hiện có, không thêm field tương lai | 08 |
| D-13 | Không dựng interfaces mạng/store/cloud trong M1 | Boundaries input/data/result đã đủ cho nhu cầu hiện tại | 07 |
| D-14 | uGUI cho M1 vì package đã có | Một framework UI cho Lab; chưa viết UI trong task này | 07,09 |
| D-15 | Tắt toàn bộ self-collision nội bộ rig M1 | Hạ rủi ro jitter/kẹt; collision đối thủ vẫn bật | 04 |
| D-16 | Protect damage khi downed/recovery trong M1 | Tránh lock trong lab, phải hiển thị và đánh giá lại competitive | 05 |

D-03/D-08/D-09/D-12/D-13 là điều chỉnh từ khuyến nghị gốc, được ghi tường minh để tránh nhầm là sao chép nguyên PDF.

## 3. Giả định và câu hỏi còn mở

| ID | Giả định / chưa biết | Cách xử lý tiếp |
|---|---|---|
| A-01 | Android landscape là ưu tiên, chưa chỉ định máy tối thiểu | Khóa primary ở P-00 trước đo/acceptance |
| A-02 | Một người làm, 13–17 ngày công | Điều chỉnh bằng giờ làm thực, không coi là hai tuần lịch |
| A-03 | Chưa có gameplay ngoài KeyboardCube trong khảo sát C# | Kiểm lại trước triển khai; không suy ra từ package đã cài |
| A-04 | 60 Hz physics, 60 fps target | Profile rig thật; thay baseline phải rerun tests |
| A-05 | HP/stamina 100, mọi timing/threshold là tuning khởi điểm | Version tuning và đo, không hardcode vào luật |
| A-06 | Chưa chọn name/lore/audience age/content rating | Quyết định trước sản xuất nội dung/phát hành |
| A-07 | Chưa chọn backend/SDK mạng/IAP/ads | Kiểm compatibility, giá và policy ở giai đoạn dùng thật |
| A-08 | Chưa có minh chứng physics feel/latency/heat | QA M1 bắt buộc, không báo đã đạt |
| A-09 | Chưa chốt commercial rights và update policy cho skill mua | Chốt trước marketplace trả tiền |
| A-10 | Chưa có thiết bị quay/capture platform được xác nhận | Nếu thiếu chỉ báo internal metrics; không pass end-to-end/cadence |

## 4. Nguồn đã đối chiếu trực tiếp

Các nguồn chính thức đã mở ngày 16/10/2026. Chúng xác nhận khả năng/giới hạn API, **không xác nhận cấu hình game này sẽ đạt độ mượt**.

| Nguồn | Điều dùng trong bộ tài liệu |
|---|---|
| [Unity 6.3 — HingeJoint2D](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/HingeJoint2D.html) | Angle/speed/limits/motor và GetMotorTorque theo timestep; hỗ trợ hướng articulated fighter |
| [Unity 6.3 — Time.fixedDeltaTime](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Time-fixedDeltaTime.html) | Fixed interval theo game time, chịu ảnh hưởng timeScale; 60 Hz là baseline của dự án |
| [Unity 6.3 — JSON Serialization](https://docs.unity3d.com/6000.3/Documentation/Manual/json-serialization.html) | Structured JSON, field serialization, giới hạn Dictionary; không tự hứa parser nghiêm ngặt |
| [Unity 6.3 — Rigidbody2D.GetPointVelocity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D.GetPointVelocity.html) | Velocity điểm world có tính angularVelocity, cần cho limb impact |

Nguồn local đã đọc: `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Assets/Scripts/KeyboardCube.cs`, danh mục scene/script và git status. Chưa chạy Unity hoặc Android build.

## 5. Thông tin không chuyển thành khẳng định hiện hành

Không tái khẳng định ngày phát hành Editor, giá/free tier Relay, trạng thái Economy/Multiplay, version Netcode được khuyên dùng, thay đổi ads hoặc chính sách Apple/Google chỉ từ PDF. Những điều đó có thể đổi và không cần để quyết định MVP 1. Roadmap chỉ giữ yêu cầu nghiệp vụ: authority đáng tin, ownership an toàn, moderation, input/network tách biệt. Khi lựa chọn dịch vụ phải kiểm tài liệu chính thức tại thời điểm đó.

## 6. Quy trình thay đổi thiết kế

Ghi vấn đề + bằng chứng (build/video/metrics) → đề xuất một thay đổi nhỏ → nêu file/quy tắc/tests bị ảnh hưởng → thử với tuningVersion mới → so cùng kịch bản → giữ hoặc hoàn lại. Thay scope M1 phải sửa 11,12,13 cùng nhau. Thay schema phải có compatibility/migration plan. Không sửa threshold QA sau đo mà không ghi lý do và kết quả baseline cũ.

Mỗi quyết định mới ghi ID, ngày, trạng thái Proposed/Accepted/Superseded, lý do, lựa chọn bị loại có liên quan và tài liệu sở hữu. Không tạo hội đồng phê duyệt cho tuning nhỏ; giữ lịch sử đủ để hiểu vì sao game hoạt động như hiện tại.
