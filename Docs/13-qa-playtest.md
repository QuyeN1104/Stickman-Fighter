# 13 — QA, Performance & Playtest

Trạng thái: **kế hoạch kiểm thử; chưa có kết quả đo**. Mục tiêu định lượng là cổng đề xuất cần khóa ở P-00 trên máy primary. Không coi một bảng checklist chưa chạy là đã pass.

## 1. Quy ước

Mỗi lần đo ghi build ID, tuningVersion, Unity, device/OS/refresh rate, target frame rate, physics dt, development hay release, trạng thái nguồn/nhiệt và cấu hình dummy. Dùng cùng cấu hình để so trước/sau. Kết quả chênh nhỏ hơn độ phân giải công cụ phải ghi không kết luận được.

Severity: blocker = crash/data loss/không điều khiển/rig nổ; major = bỏ lệnh, hit sai/duplicate, reset sai, frame gate fail; minor = text/VFX nhỏ không cản task. MVP không bàn giao khi còn blocker hoặc major trong scope. Lỗi ngoài scope ghi deferred rõ ràng.

## 2. Ma trận kiểm thử chức năng

| ID | Cách thử | Kết quả bắt buộc |
|---|---|---|
| Q-RIG | Idle 60 s; đẩy hai hướng; hai fighter contact 100 lần | Không NaN, không joint separation nhìn thấy; drift idle ≤0,15 m; torso nghiêng RMS ≤5° sau ổn định |
| Q-MOVE | Đi/dừng/đổi hướng 20 lần, jump 20, crouch 20; sát vách; tiếp đất | Không xuyên sàn, không double/auto jump; dừng full speed ≤0,30 s; crouch hạ bằng pose; facing không đổi giữa đòn |
| Q-INPUT | 100 gesture có ground truth, multi-touch, giữ nút, pointer cancel, focus/pause | Đúng ≥95/100; duplicate/stuck =0; axis về 0 sau cancel; không skill khi nhả pointer đã hủy |
| Q-SKILL | Exact keys, midpoint, endpoints, missing track, Hold; window boundaries; stop guard | Giá trị đúng epsilon 0,001° ở toán thuần; runtime đóng window khi stop; invalid data bị từ chối |
| Q-HIT | Idle contact, tăng mass/speed giữ biến khác, nhiều collider/contact, window mới, trade | Idle=0 damage; metric không giảm trước cap; một hit key chỉ một damage; trade không phụ thuộc callback order |
| Q-STAMINA | Idle, guard hold, attack, interrupt, jump, regen/exhaustion | Không drain net idle; guard hold có drain; interrupted chỉ tích tới stop; không âm/NaN; regen đúng delay |
| Q-GUARD | Hit cùng điều kiện vào forearm khi guard off/on, hướng sai, đủ/thiếu stamina | On đúng giảm HP/tốn stamina; sai góc/part không block; thiếu tạo break và raw damage |
| Q-STATE | Light/heavy tại từng phase, cancel trong/ngoài window, downed, double KO | Ưu tiên theo 05; heavy đóng damage window; ngoài window không cancel; buffer không ra sau KO |
| Q-LIFE | Reset 50 lần, pause giữa hit, focus lost 20 lần, reset lúc guard/KO | Không lực/commands/hits sót, không callback nhân đôi; Resume không phát input cũ |
| Q-UI | Màn S00–S05, 16:9/20:9/cutout, font tiếng Việt, modal, keyboard và touch | Controls trong safe area; đọc được; không input xuyên modal; Back đúng; tùy chọn hiệu lực |
| Q-FEEL | Tester phân biệt Hit/Block/Break và phản hồi nút, thử shake off | ≥4/5 tester nhận đúng 3 outcome sau hướng dẫn; không phải nhìn debug để hiểu |
| Q-PERF | Quy trình mục 4 | Qua toàn bộ frame/physics/soak/latency gates trên primary |
| Q-PLAY | 5 người theo mục 5 | ≥4/5 hoàn thành task; median responsiveness ≥4/5; không bug input nghiêm trọng |
| Q-EXT | Thêm skill variant + đổi nguồn command theo mục 6 | Không sửa evaluator/actuator/resolver theo tên skill; test regression vẫn pass |

Bộ 100 gesture M1 gồm 50 Tap A và 50 Swipe Up A; ghi intent trước thao tác. Các hướng chưa gán vẫn được unit-test trong resolver nhưng không tính vào độ chính xác thao tác M1. Thử B/C và multi-touch riêng, yêu cầu không duplicate/stuck.

RMS torso lấy góc lệch upright trong 50 s cuối sau warm-up 10 s, không gồm phản ứng khi chủ động đẩy. Drift là khoảng cách pelvis khỏi vị trí idle đầu phần đo; ghi cả độ lệch lớn nhất, không lấy cuối đoạn để bỏ qua rung giữa chừng.

## 3. Tests tự động có giá trị

EditMode tối thiểu:

- Interpolation đúng endpoint, key exact, linear midpoint, smooth endpoint, Hold và không chia 0; invalid trùng key bị validator chặn.
- Gesture tại dead zone và bốn ranh giới; sector preview/resolver thống nhất; invalid gesture không fallback thành tap.
- Damage tăng theo speed/mass trong miền chưa clamp; separating velocity cho 0; zone và cap đúng.
- Registry: same key bị chặn, khác defender/window được nhận; multiple collider chọn strongest candidate.
- Stamina: tích phân mẫu torque/omega/dt; omega đổi sang rad; phần giữ torque khác 0; stop không tính phần tương lai.
- Validator: NaN/Infinity, duration âm, joint lạ/trùng, key quá nhiều/time không tăng, part/window trái template, schema mới hơn.

PlayMode tối thiểu: stop/interrupt đóng window; reset toàn rig + registry + input; hai hit cùng tick trade; guard break ưu tiên đúng. Test save roundtrip/corrupt/migration chỉ bắt buộc ở MVP 2 khi có persistence, chưa viết giả để tăng test count M1.

Tests không dùng trajectory physics chính xác từng float xuyên máy làm tiêu chí pass. Dùng tolerance và invariant (không xuyên/không nổ/đúng quy tắc) cho integration.

## 4. Quy trình performance và latency

### 4.1 Điều kiện chạy

Chọn primary Android ở P-00 và ghi thông tin. Nếu có máy secondary yếu hơn, chạy đối chiếu và báo phạm vi hỗ trợ; không tuyên bố hỗ trợ thiết bị chưa đo. Tắt tác vụ nền chủ động, ghi có cắm sạc hay không, giữ cấu hình ổn định. Không so release trên máy mát với development trên máy nóng.

### 4.2 Kịch bản 10 phút

Warm-up 60 s trước cửa sổ đo. Sau đó đo **10 phút active gameplay**: 2 phút đi/nhảy/cúi; 3 phút jab/kick/heavy vào dummy stand; 3 phút dummy guard/jab và player block/trade; 2 phút lặp mixed actions. Reset cần thiết nằm trong log; đánh dấu đoạn transition và báo riêng, không xóa spike không có lý do. Đồng thời chạy Q-LIFE như lượt riêng.

Chạy 3 lượt trên primary; ghi nhiệt/hiện tượng throttling mỗi lượt. Mỗi lượt phải đạt, không lấy trung bình ba lượt để che một lượt fail. Pause/loading không nằm active trial nhưng phải báo riêng latency reset/load.

### 4.3 Ngưỡng tạm

| Chỉ số | Mục tiêu M1 |
|---|---|
| Median frame interval | ≤16,9 ms với target 60 fps |
| p95 / p99 frame interval | ≤20 ms / ≤33,3 ms |
| Long hitch | Không frame interval >100 ms trong active trial sau warm-up |
| Physics CPU p95 | ≤6 ms mỗi physics step trên primary |
| Crash / NaN / joint explosion | 0 |
| Input stuck / duplicate | 0 |
| Touch-to-motion onset p95 | ≤100 ms trên 30 jab hợp lệ mỗi phía facing |
| Accepted command → runner start | ≤2 fixed ticks trong Normal, ngoài pause/interrupt |

Frame interval đo theo trình bày/cadence bằng công cụ platform hoặc timestamp đáng tin; Unity CPU frame time không tự chứng minh khung hình đã xuất đều. Báo tách CPU/GPU/render intervals khi công cụ có. Nếu chỉ có `unscaledDeltaTime`, gọi là app frame interval estimate, ghi giới hạn chưa đo presentation cadence. Muốn đánh gate cadence đầy đủ cần capture platform; không đổi nhãn số đo để pass.

Physics CPU lấy profiler/counter phù hợp trên Development Build để chẩn đoán; frame gate và cảm giác đo non-development. Báo overhead khác biệt, không gộp hai số thành cùng một phiên đo.

### 4.4 Đo latency

Instrumentation: tInput callback → command queued → accepted tick → runner start → target bắt đầu đổi → actual joint bắt đầu đổi. Report tách khoảng input path và physical response; jab contact startup là chỉ số khác.

Touch-to-motion: quay slow-motion ≥120 fps nếu có, cùng thấy ngón tay và màn hình; onset là khung đầu actual forearm/shoulder đổi ≥2° so với pose đầu hoặc dịch đầu tay ≥1 cm world. Ghi sai số ít nhất ±1 frame camera. Đo trong Normal, stamina đủ, không bị đối thủ giữ tay; 30 lần cho mỗi facing. Nếu thiếu thiết bị quay, chỉ báo latency nội bộ, **chưa pass end-to-end gate**.

Touch highlight mục tiêu frame kế tiếp sau callback; để đo thời gian từ chạm vật lý tới highlight cũng cần video. Chậm onset có thể do rig/torque, còn queue chậm do input; sửa đúng nguyên nhân.

## 5. Playtest cảm giác

5 người chưa tham gia triển khai, ít nhất 3 người không quen project. Đây là mẫu nhỏ cho quyết định MVP, không đủ kết luận đại diện thị trường.

Mỗi người: tối đa 2 phút hướng dẫn, 8 phút tự làm task. Không hướng dẫn bằng debug hoặc làm hộ:

1. Đi tới dummy, dừng trước tầm đánh; nhảy và cúi 3 lần.
2. Tap 10 jab, kéo lên 10 heavy và 10 low kick bằng cảm ứng; ghi intent trước thao tác để phân biệt lỗi người dùng với resolver.
3. Giữ joystick và đồng thời ra đòn; pause/resume trong khi giữ input.
4. Bật guard để chặn 5 jab dummy, quan sát stamina; thử chặn khi gần cạn.
5. Tạo một tình huống heavy interrupt hoặc downed; KO/reset rồi chơi lại.

Sau thử chấm 1–5: điều khiển đáp ứng, dễ phân biệt hit/block, dễ đọc tư thế, cảm giác trọng lượng, mức mệt/ngón tay che khuất. Hỏi “Lúc nào game làm khác điều bạn muốn?” và ghi ví dụ cùng video/tick, tránh chỉ hỏi có thích không.

Pass Q-PLAY: ít nhất 4/5 tự hoàn thành các thao tác cốt lõi sau hướng dẫn; median responsiveness ≥4; không ai gặp bỏ/kẹt input do bug tái hiện được. Nếu physics có lực nhưng người chơi không hiểu nguyên nhân thua, quay lại feedback/camera/pose, không thêm nội dung để bù.

## 6. Thử khả năng mở rộng

A. Copy jab thành `jab-variant`, đổi 2 key times/angles trong giới hạn, validate và bind thay slot test. Diff cho phép ở data/content registration/binding; không case theo tên trong runner/evaluator/actuator/resolver. Chạy hit/stamina/window regression.

B. Ngắt source touch/keyboard của một fighter và gắn scripted sequence phát cùng command (move, jab, guard). Không gọi joint hoặc HP trực tiếp. Đảm bảo pause/reset clear source state. Đây là bằng chứng ranh giới input, không là bài chứng minh mạng deterministic.

C. Đổi damage scale/torque tuning qua content, xác nhận effect ở runtime mà không sửa code. Tuning mới có version riêng; hoàn lại baseline trước benchmark so sánh.

## 7. Mẫu report bắt buộc khi triển khai

| Trường | Nội dung hiện tại |
|---|---|
| Build / commit / tuning | Chưa có build M1 |
| Primary / OS / refresh | Chưa chọn |
| Unity / target / physics dt | Kế hoạch: 6000.3.16f1 / 60 fps / 1⁄60 s |
| Q-* đã chạy / fail | Chưa chạy |
| Frame median/p95/p99 và số hitch | Chưa đo |
| Physics CPU p95 | Chưa đo |
| Touch-to-motion p95 / sai số | Chưa đo |
| Gesture accuracy / stuck / duplicate | Chưa đo |
| Playtest completion / ratings | Chưa thử |
| Extension diff | Chưa triển khai |
| Video/log/profiler location | Chưa có |
| Blocker/major còn lại | Chưa kiểm chứng |
| Quyết định | Chưa đủ bằng chứng Go |

Report đặt `Docs/Reports/m1-<build-id>.md` khi có dữ liệu; lưu capture lớn ngoài repo hoặc theo chính sách dự án, link tới đúng build. Không thu account/PII không cần thiết; tester có thể dùng mã P01–P05. Checklist được cập nhật với actual result, không ghi “pass dự kiến”.

## 8. Bổ sung QA cho rig v2 có foot/ankle

- Xác nhận 13 bodies/12 joints, tổng mass 60; part 0–10 giữ ID, feet 11/12 có anchors đúng.
- Đi full speed tiến/lùi ở cả hai facing: mỗi bàn chân thật nhấc khỏi sàn ít nhất 0,07 m, bước luân phiên và chỉ hoàn tất sau contact. Đo foot Rigidbody2D, không dùng target hay hình nội suy để kết luận.
- Theo dõi phần lớn tick còn ít nhất một chân đỡ, độ trượt world từng chân trong pha trụ, độ bật nảy, RMS torso và drift idle. Baseline độ trượt thử ≤0,12 m mỗi pha trụ trên sàn phẳng; đo bằng tích phân vận tốc tiếp tuyến của điểm contact so với nền. Báo dịch chuyển tâm foot riêng vì nó còn gồm lăn gót/mũi, không tự xem đó là slip mặt tiếp xúc. Chưa coi đây là yêu cầu animation không trượt tuyệt đối.
- Dừng rồi kiểm gối hơi chùng về trước (signed bend theo facing âm), không khóa thẳng. Cúi thực sự hạ pelvis bằng thay chiều dài hiệu dụng của chân; giữ nguyên collider.
- Thử sát vách, đổi facing, jump/landing, crouch-walk, kick kết thúc/interrupt khi chân đang vung và reset giữa bước. Giữ chân còn lại trụ khi kick.
- Contact cùng kick vào shin và foot chỉ một hit; mass proxy dùng tổng shin+foot=3,5. Grounded không được bật chỉ vì shin/tay chạm sàn.
- Các con số CPU/frame/soak của rig v1 không tự áp dụng cho rig v2. Chạy lại trên thiết bị mục tiêu trước nghiệm thu mobile.

## 9. Regression sau sửa balance/IK

- Đi tiến/lùi ở cả hai Facing: thêm kiểm COM toàn thân, vùng đỡ contact, gối chỉ gập về phía hợp lệ; anchor gap dưới 0,04 m trong toàn đoạn đi.
- Trong 150 ticks đi full command, cần hơn 130 ticks có ít nhất một foot contact; mỗi foot lift trên 0,07 m và tâm foot không cao quá 0,36 m trên arena phẳng. Đây là regression Editor, không thay thế Q-FEEL hoặc nghiệm thu mobile.
- Bước hoàn tất phải luân phiên chân (trừ sau khi mất support khởi tạo lại); không chỉ kiểm số bước tổng. Phải đi qua Landing: đã touchdown, contact/vận tốc đứng ổn định; tâm sole được chiếu theo mặt đỡ. Không cho timer tự hoàn tất bước giữa không khí.
- Test IK ngoài tầm với/coincident phải kiểm cả hai chiều dài xương, không chỉ kiểm không NaN. Test reference ±334° phải ra giới hạn gối đúng chiều, không tạo góc native lệch nguyên vòng.
- Dữ liệu và giới hạn phiên sửa ở [báo cáo balance](Reports/mvp1-balance.md). Build Linux cũ không chứa các sửa đổi này.
