# 11 — MVP 1: Interaction & Physics Feel

Trạng thái: phạm vi bàn giao đề xuất v0.1. Đây là tài liệu quyết định **làm gì trong bản đầu**. Kế hoạch thực hiện: [12](12-mvp1-plan.md); cổng kiểm chứng: [13](13-qa-playtest.md).

## 1. Mục đích

Xác nhận hai giả thuyết trước khi đầu tư editor/online:

1. Điều khiển người que vật lý có thể đáp ứng nhanh, ổn định, dễ đọc khi di chuyển, ra đòn và block trên điện thoại thật.
2. Runtime đủ tách biệt để thêm một skill bằng dữ liệu và đổi nguồn input mà không sửa solver/combat theo từng skill.

MVP 1 là **Combat Lab chơi được**, không phải game thương mại thu nhỏ. Chỉ có màn hình thử đơn giản, 1 arena, 1 body preset và một người điều khiển đấu dummy có cấu hình. Đây là thay đổi phạm vi có chủ ý so với “MVP hai tuần gồm editor” trong PDF.

## 2. Câu hỏi phải trả lời

- Từ ngón tay tới chuyển động đầu tiên có đủ nhanh, có bỏ lệnh hay nhầm gesture không?
- Fighter có đứng, đi, dừng, nhảy, cúi và phục hồi sau contact mà không rung/joint bung không?
- Jab/đòn nặng/kick có trọng lượng khác nhau; block và stagger có nguyên nhân nhìn thấy được không?
- Physics và render có giữ nhịp trên máy mục tiêu sau 10 phút, không chỉ lúc vừa mở app?
- Tạo skill biến thể có thực sự chỉ sửa data? Keyboard/touch/dummy có đi qua cùng đường command?

## 3. Phạm vi bắt buộc và truy vết

| ID | Yêu cầu | Bằng chứng nghiệm thu | Plan / QA |
|---|---|---|---|
| M1-01 | Một arena và 2 rig 13 bodies/12 joints, motors hữu hạn, no Transform animation | Video đứng/contact, rig config | P-01,P-02 / Q-RIG |
| M1-02 | Đi/dừng/nhảy/cúi/grounded và facing | Thử cả hai hướng, không kẹt/auto-hop | P-03 / Q-MOVE |
| M1-03 | Touch multi-pointer + keyboard, tap/kéo A lên | Log command và video thao tác | P-04 / Q-INPUT |
| M1-04 | Skill data, validator, evaluator Hold/Linear/Smooth, runner lifecycle | Unit tests và 4 skill runtime | P-05 / Q-SKILL |
| M1-05 | Contact damage theo speed/mass proxy, active window, hit registry | Numeric fixture và repeated-hit tests | P-06 / Q-HIT |
| M1-06 | Stamina tích lũy combat effort, jump cost, regen/exhaustion | Log theo tick, interrupt không thu full cost | P-07 / Q-STAMINA |
| M1-07 | Guard high, block angle, guard break | Cùng contact với guard on/off và stamina thấp | P-07 / Q-GUARD |
| M1-08 | Light/heavy reaction, cancel Jab → Jab/Heavy, downed/recovery, KO | State tests, trade test và video | P-08 / Q-STATE |
| M1-09 | Intro, HUD, pause, settings phiên, KO/reset; dummy stand/guard/jab | Chạy toàn bộ flow, reset sạch | P-09 / Q-UI,Q-LIFE |
| M1-10 | Feedback contact, sound, tùy chọn rung/shake, camera | Blind recognition/playtest | P-09 / Q-FEEL |
| M1-11 | APK + đo frame/physics/latency và playtest | Report thiết bị, build, tuning, số liệu | P-10 / Q-PERF,Q-PLAY |
| M1-12 | Chứng minh thêm skill/đổi nguồn input | Diff skill variant và scripted input source | P-10 / Q-EXT |

Thiếu bất kỳ hàng bắt buộc nào thì ghi **chưa đạt MVP 1**, dù demo có thể xem được. Không đánh pass bằng cảm giác của người triển khai.

## 4. Danh mục bàn giao

- Unity project chạy được trên đúng Editor, nội dung và tests cần thiết; không yêu cầu SDK backend.
- APK non-development để thử cảm giác; Development Build nếu cần profiler.
- Một scene CombatLab, một rig prefab/tuning bộ chuẩn, 4 skill assets.
- Report QA/playtest có build ID, thiết bị, số liệu, lỗi còn lại, video và quyết định go/no-go.
- Hướng dẫn thao tác ngắn và cách đổi dummy/reset.
- Ví dụ skill data biến thể cùng ghi chú nơi thêm/tuning, không cần runtime editor.

Đây là danh sách sản phẩm của **giai đoạn triển khai sắp tới**; task hiện tại chỉ tạo bộ tài liệu.

## 5. Hoãn rõ ràng

Runtime editor, custom save/load, Undo, library/loadout UI chuyển MVP 2; đã được đặc tả ở 06/08/09. Morphology nhiều preset, AI thực và luật đấu round chuyển local slice. Online/Relay, accounts, rank, tournament, marketplace, IAP/ads, cloud và remote content phát triển sau theo 14.

Hit-stop thật, 8 hướng, curve tangents, self-collision nâng cao, vũ khí và armor không nằm baseline M1. Visual hit accent vẫn bắt buộc. Không tạo sẵn interface ICommerce/INetworkSession rỗng để đánh dấu “mở rộng”.

## 6. Tiêu chí mượt và ổn định

**Máy mục tiêu chưa được chỉ định**: P-00 phải ghi model/OS/refresh rate và chọn máy primary trước nghiệm thu. Mục tiêu tạm: 60 fps với p95 frame interval ≤20 ms, p99 ≤33,3 ms; không spike >100 ms trong active trial sau warm-up; physics CPU p95 ≤6 ms. Q-PERF chỉ rõ cách đo, không lấy số này làm cam kết cho mọi điện thoại.

Input visual ≤1 render frame sau callback; command hợp lệ ≤2 physics ticks; touch-to-motion onset p95 ≤100 ms. Gesture đúng ≥95/100; không input stuck hoặc duplicate. Rig không joint separation/tunnelling rõ trong kịch bản chuẩn; 10 phút soak không crash/NaN/bùng lực. Tiêu chí định lượng đầy đủ ở 13.

## 7. Tiêu chí khả năng mở rộng

Thêm jab-variant chỉ đổi skill asset/data và binding/content list; không thêm case tên skill trong evaluator, actuator hoặc resolver. Scripted dummy dùng cùng command contract với touch/keyboard; thay source không đổi combat. Tuning torque/damage ở asset không yêu cầu biên dịch lại logic. Đây là mức mở rộng M1 cam kết; chưa chứng minh rollback hoặc server authority.

## 8. Quy tắc cắt scope khi trễ

Cắt mỹ thuật phụ, nhạc, debug chart đẹp, camera shake phức tạp, polish menu trước. Không cắt input lifecycle, validation, reset, motor cap, active-window/hit-registry, guard/stamina và thiết bị thật rồi vẫn gọi “đạt”. Nếu rig chưa ổn ở cổng đầu, dừng thêm tính năng và điều chỉnh lịch.

Giả định kế hoạch: một người triển khai có Unity/C# cơ bản, làm tập trung, có điện thoại Android và môi trường build. Nếu chỉ làm thời gian rảnh, chuyển sang work blocks, không hứa giữ hai tuần lịch.

## 9. Quyết định sau thử

**Go:** qua mọi QA bắt buộc, đa số tester đọc được combat và thao tác đáng tin → MVP 2 editor.

**Iterate:** rig/input/performance chưa đạt nhưng nguyên nhân rõ → vòng tuning giới hạn 2–3 ngày công rồi đo lại đúng test.

**Revisit design:** lặp tuning vẫn không đạt, hoặc tester không kiểm soát được physics → giảm độ phức tạp rig/drive hoặc đổi hỗ trợ balance bằng thử nghiệm riêng; ghi rõ tác động vào vision, không lặng lẽ chuyển sang animation thuần.
