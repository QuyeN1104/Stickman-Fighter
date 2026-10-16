# 09 — UI Screens & User Flows

Trạng thái: đặc tả chức năng và wireframe v0.1, chưa phải mockup mỹ thuật. Mỗi màn được gắn giai đoạn; MVP 1 chỉ làm phần có nhãn **M1**.

## 1. Quy chuẩn chung

Landscape, thiết kế tham chiếu 1280×720 logical units; layout co giãn theo aspect, không cố định mọi pixel. Safe area áp dụng cho HUD/controls, không bắt camera game phải thu nhỏ theo cùng panel. Kiểm 16:9, 20:9 và máy có cutout. Không dùng hình điện thoại làm viền trong game.

Touch target tối thiểu 48 dp tương đương; skill chính mục tiêu 64–72 dp. Chữ body mục tiêu 16 sp tương đương, phụ không dưới 14 trên màn thật; chữ trong Unity cần kiểm kích thước cảm nhận thay vì copy số dp thành pixel. Dùng typeface hỗ trợ đầy đủ tiếng Việt.

Nút có trạng thái normal/pressed/selected/disabled; disabled kèm lý do khi thao tác. Loading có progress khi biết, Retry/Back khi lỗi; không spinner vô hạn. Khi mở modal, input combat và các pointer đang giữ phải được release. Đóng modal không replay lệnh cũ.

Màu là tín hiệu phụ: BLOCK có hình khiên/nhãn, KO có chữ, stamina thấp có icon. Không dùng chữ đỏ nhỏ đơn độc. Animation UI ngắn 100–180 ms, không trì hoãn việc bấm Resume/Reset.

## 2. Danh mục màn hình

| ID | Màn hình | Giai đoạn | Điểm vào / điểm ra |
|---|---|---|---|
| S00 | Boot / Content Check | M1 tối thiểu | Mở app → S01 hoặc lỗi retry |
| S01 | Lab Intro / Help | M1 | Lần đầu hoặc Help → S02 |
| S02 | Combat Lab / HUD | M1 | Intro/Resume/Reset → Pause, KO |
| S03 | Pause & Lab Setup | M1 | Pause → Resume, Help, Reset, Settings |
| S04 | KO / Trial Result | M1 | KO → Reset hoặc cấu hình lab |
| S05 | Settings | M1 tối thiểu | Pause/Menu → Apply/Back |
| S06 | Main Menu | M2+ | Chọn Practice, Workshop, Play, Settings |
| S07 | Fighter / Body Preset | M2+ | Menu/Loadout → chọn preset |
| S08 | Skill Library | M2 | Workshop → New/Edit/Equip |
| S09 | Skill Editor | M2 | Library → Preview/Save/Back |
| S10 | Save / Validation / Unsaved Changes | M2 | Editor → save hoặc quay lại sửa |
| S11 | Loadout & Gesture Binding | M2 | Library/Menu → assign/test |
| S12 | Match Setup / Local AI | M2+ | Menu → chọn AI/arena/rules → match |
| S13 | Match HUD | Local slice+ | Setup → pause/result |
| S14 | Match Result | Local slice+ | Match → rematch/menu |
| S15 | Online Lobby / Join | Online | Menu → connect/match/error |
| S16 | Connection Lost | Online | Session → reconnect/leave |
| S17 | Marketplace Browse / Detail | UGC | Menu → search/preview/acquire |
| S18 | Publish / My Publications | UGC | Library → submit/status |
| S19 | Inventory / Shop | Commerce | Menu → preview/purchase/equip |
| S20 | Belt / Leaderboard / Tournament | Competitive | Menu → standings/event/match |
| S21 | Report / Block Creator | UGC | Publication/profile → submit/close |

Không hiển thị các nút online/shop xám trong MVP 1; menu sản phẩm mở ra theo giai đoạn có tính năng thật.

## 3. Luồng MVP 1

```mermaid
flowchart LR
  S00[Boot] --> S01[Hướng dẫn ngắn]
  S01 --> S02[Combat Lab]
  S02 --> S03[Pause / Cấu hình]
  S03 --> S02
  S03 --> S05[Settings]
  S05 --> S03
  S03 --> S01
  S02 --> S04[KO]
  S04 -->|Reset| S02
```

S00 cần kiểm rig/content hợp lệ. Lỗi thiếu asset hiển thị “Không thể mở phòng tập” và tên lỗi ngắn cho tester, có Retry/Exit theo platform; không vào lab với rig thiếu joint. Không tạo splash kéo dài nhân tạo.

S01 một trang: minh họa joystick, A tap/Jab, A kéo lên/Heavy, B/Kick, C/Guard bật-tắt; một câu “Đòn bị chặn có thể lệch; stamina giảm theo công sức.” Nút Vào tập và xem phím PC. Hiện mỗi lần mở build thử để không cần save profile trong M1; khi có settings/profile ở M2 mới nhớ đã xem.

## 4. S02 — Combat Lab / HUD

```text
┌──────────────────────────────────────────────────────────────────────┐
│ P1  HP ███████  S █████    [Dummy: Đứng]    HP █████ S █████ Dummy     │
│ [Help]                                         [Reset] [Pause]       │
│                                                                      │
│             Fighter A          Contact           Fighter B            │
│───────────────────────────── sàn ───────────────────────────────────│
│                                                                      │
│     Joystick                        [C: Guard ○]      [A: Jab ↑Heavy] │
│                                                    [B: Low kick]     │
└──────────────────────────────────────────────────────────────────────┘
```

HUD top thể hiện HP/stamina từng bên bằng thanh + số trong build thử. Một nhãn state ngắn khi Staggered/Downed/KO; không phủ text lên tay. Camera nằm sau UI, joystick/skill dock nằm trong safe area. Vùng giữa tránh nút che contact.

- A hiển thị mũi tên lên cho heavy; khi kéo hiện sector và nhãn kỹ năng trước khi thả.
- C hiển thị “Guard ON/OFF”; startup có vòng tiến trình ngắn, không hiện active sớm hơn runtime.
- Reset là nút riêng, đưa lab về đúng cấu hình dummy hiện tại. Trong lab không cần xác nhận vì reset không mất dữ liệu bền vững.
- Dummy mode đổi trong Pause, không popup che trận. Sau Apply & Reset xóa mọi state cũ.
- Debug overlay mặc định tắt: FPS/frame time, physics ms, input accepted tick, current skill, target error, torque saturation, damage và effort hit gần nhất. Chỉ dùng build tester, không là HUD sản phẩm.
- Lệnh không hợp lệ hiện thông báo cạnh nút tối đa 1 lần/0,5 s để tránh spam; không tạo popup.

## 5. S03 — Pause & Lab Setup

Modal che nhẹ nền, simulation offline dừng, camera không gây shake tiếp. Nút Resume, Reset Lab, Dummy Mode (Stand/Guard cycle/Jab cycle), Help, Settings. Resume là default focus bàn phím; Back/Escape tương đương Resume trừ khi đang ở modal con.

Đổi dummy yêu cầu **Apply & Reset** để không đổi behavior giữa hit đang resolve. Phải chỉ rõ reset HP/stamina. Pause do mất focus hiện nhãn “Đã tạm dừng”; không tự Resume khi app quay lại.

## 6. S04 — KO / Trial Result

Hiện “P1 KO” hoặc “Dummy KO” hoặc “Double KO”, chỉ số cuối của HP/stamina, nút Reset và Cấu hình Lab. Không có phần thưởng/currency. Không bắt đợi animation dài để reset. Input combat bị tắt; nhấn key cũ không trở thành skill sau reset. Báo cáo debug xuất bằng công cụ tester, không đẩy người chơi vào màn telemetry.

## 7. S05 — Settings

M1 có master/SFX volume, shake on/off, haptics on/off; thay đổi có hiệu lực ngay và giữ trong phiên. Back quay Pause; không resume combat tự động. M2 thêm lưu settings, music và bố trí controls. Nếu thiết bị không hỗ trợ rung, toggle hiện không khả dụng và lý do; game vẫn chơi bình thường.

## 8. S06–S08 — Menu, Fighter, Skill Library

Menu sản phẩm ưu tiên Practice và Workshop; Play mở sau khi chế độ đấu sẵn sàng. Không cần đăng nhập cho local. Fighter screen cho xoay/chọn preset qua nút, preview reach/mass mô tả ưu nhược điểm, không dùng tổng “power score” không có căn cứ. Đổi body làm validate lại loadout và hiển thị skill chưa test.

Library: tab Built-in/My Skills, danh sách có tên/tag/rig/last modified; New from template, Edit copy, Test, Equip, Delete bản local. Built-in chỉ copy, không xóa. Empty state: “Chưa có kỹ năng tự tạo” + Tạo từ mẫu. Load fail có Retry và giữ thông tin file lỗi; không biến lỗi thành danh sách trống giả.

## 9. S09 — Skill Editor

```text
┌ [Back] Tên skill *                     [Undo] [Redo] [Save] ─────────┐
│ Preview: Tư thế mục tiêu / Chuyển động thực                          │
│       Ghost + fighter         Joint: Right Elbow                    │
│                               Angle [slider] 47°                    │
│                               Segment: Smooth / Linear / Hold       │
├────────────────────────────────────────────────────────────────────┤
│ Time 0.00     0.25      0.50     ...   [Play/Pause] [Test]            │
│ Shoulder ◆────◆────────◆                                           │
│ Elbow    ◆──────◆──────────◆                                       │
│          ▲ playhead             [Add Key] [Delete] [Add Pose]       │
└────────────────────────────────────────────────────────────────────┘
```

Preview trên khoảng 55% chiều cao, timeline dưới khoảng 30%, phần còn lại toolbar; trên máy nhỏ panel joint là drawer, không thu chữ thành quá nhỏ. Timeline có scroll ngang khi zoom; joint list scroll dọc, gesture hai vùng phân biệt. Numeric input có keyboard không che Save/Done; đóng keyboard không phát input game.

Chọn key hiện angle/time/mode; chọn khoảng trống đặt playhead. Drag key có preview và commit khi nhả; pointer cancel quay vị trí trước drag. Delete disabled khi chưa chọn. Add Pose tạo một bước undo cho tất cả joint. Test chuyển physics mode, reset sandbox; scrub chuyển pose mode và báo rõ. Dirty `*` biến mất chỉ sau save thành công.

## 10. S10 — Save, lỗi validation, rời bản nháp

Save modal nhập tên, summary rig/template, nút Save/Cancel. Lỗi chỉ rõ joint/time và cho nhảy tới key lỗi. Hết dung lượng: “Chưa lưu được, bản nháp vẫn đang mở” + Retry/Save As. Chưa có valid runtime thì Test/Equip bị vô hiệu, Pose Preview vẫn có thể sửa.

Back khi dirty: Save & Leave / Discard / Continue Editing. Discard không xóa bản save trước. Lưu đè skill local có revision; xóa skill cần xác nhận và nhắc loadout liên quan. Không hỏi xác nhận mỗi lần chọn joint.

## 11. S11 — Loadout & Binding

Hiển thị bố cục nút bên trái, danh sách slot Tap/Up/Right/Down/Left bên phải. Chọn slot → chọn skill tương thích → Test Gesture → Apply. Slot không gán hiện “Trống”. Skill sai rig có cảnh báo và không được assign. Apply thay loadout giữa trận chỉ có hiệu lực sau reset/round mới; không biến đổi skill đang chạy.

## 12. S12–S14 — Trận local

Setup chọn body, loadout, AI difficulty, arena và luật đã hỗ trợ; summary rõ trước Start. HUD trận tái sử dụng HP/stamina/controls, thêm timer và round score; bỏ Reset/debug. Pause offline có Resume/Restart/Leave; restart/leave cần xác nhận vì bỏ trận hiện tại. Result hiển thị thắng/hòa/thua, số round, Rematch/Training/Menu; chưa thưởng online.

## 13. S15–S16 — Online

Lobby có Host/Create và Join code, trạng thái Connecting/Waiting/Ready/Starting; chỉ host Start khi cả hai Ready và cùng content/tuning version. Input mã lỗi hiện tại chỗ; không lộ token. Cancel join ngừng request và dọn session.

Mất kết nối có trạng thái Reconnecting, timeout hiển thị, Leave; không báo thắng trước authority. MVP casual không host migration: host rời → trận hủy, không rank. Tùy chọn pause local không dừng mô phỏng đối thủ.

## 14. S17–S18, S21 — Marketplace / Publish / Moderation

Browse có tìm tên/tag, preview skill, tác giả, revision, rig compatibility, giá/loại quyền sở hữu và trạng thái tải. Detail có Test trong sandbox trước acquire; không hứa hiệu quả damage. Acquire/Buy tách khỏi Equip; transaction Pending/Success/Failed/Already owned, thao tác retry không mua hai lần.

Publish hiển thị payload version/hash, tên/mô tả, consent và checklist validation; Submit → Pending Review, không lên Published ngay trên client. My Publications hiển thị Draft/Pending/Published/Hidden/Removed cùng lý do và quyền sửa/gửi lại.

Report chọn lý do, text ngắn và Submit/Cancel; chặn tác giả phải có quản lý unblock. Publication bị removed vẫn phải xử lý loadout/replay theo chính sách version retention (14), không crash khi mở detail.

## 15. S19–S20 — Shop, Inventory và Competitive

Inventory phân biệt Owned/Equipped; preview không cấp ownership. Store có trạng thái pending, restore khi platform hỗ trợ, giá từ store, không hardcode. Không có banner trên trận/editor canvas tương tác.

Belt/Leaderboard thể hiện season, rating/tier, kết quả đã verified và thời điểm cập nhật. Tournament chỉ có đăng ký/check-in/bracket khi backend/rules đã sẵn; trường hợp rút lui, timeout và kết quả tranh chấp cần luồng riêng trước phát hành. Chưa đặt chi tiết trả phí hoặc công thức rating trong thiết kế MVP.

## 16. Checklist bàn giao UI

Mỗi màn đang làm phải có normal/empty/loading/error/disabled theo nhu cầu thực; Back hoạt động thống nhất; không mất pointer khi multi-touch; không chữ thiếu dấu; không bị notch/keyboard che; font/contrast đọc được trên thiết bị; modal không cho input xuyên xuống scene. Đối chiếu Q-INPUT và Q-UI trong 13.
