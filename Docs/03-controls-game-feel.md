# 03 — Controls & Game Feel

Trạng thái: baseline thử nghiệm v0.1. Sở hữu: input và cảm giác phản hồi. Nghiệm thu: [13](13-qa-playtest.md).

## 1. Nguyên tắc

Nhìn thấy nút phản hồi ở render frame kế tiếp; gameplay nhận lệnh ở physics tick kế tiếp đủ điều kiện. Độ trễ vật lý để tay đi tới đối thủ khác với độ trễ nhận input. Phải đo cả hai; không đánh giá độ mượt chỉ bằng FPS trung bình.

Touch, keyboard và dummy chuyển thành cùng command; UI không trực tiếp điều khiển khớp hoặc HP.

## 2. Mapping MVP 1

| Input | Cảm ứng | Bàn phím | Lệnh |
|---|---|---|---|
| Đi | Joystick trục X | A/D hoặc trái/phải | MoveX từ -1 đến 1 |
| Nhảy | Joystick vượt ngưỡng lên một lần | Space hoặc W nhấn xuống | JumpPressed |
| Cúi | Giữ joystick xuống | S hoặc xuống | CrouchHeld |
| Jab | Tap A | J | StartSkill(jab) |
| Heavy punch | Kéo A lên rồi thả | K | StartSkill(heavy-punch) |
| Low kick | Tap B | L | StartSkill(low-kick) |
| Guard high | Tap C bật/tắt | I bật/tắt | StartSkill(guard-high) / StopGuard |
| Pause | Nút góc trên | Escape | PauseRequested |
| Reset lab | Nút Reset | R | ResetRequested |

A/B/C là nhãn khu vực UI, không là phím A/B/C. Guard toggle được ghi rõ trên nút; tránh hiểu nhầm giữ nút là guard. Trong sản phẩm có thể thêm hold guard sau playtest nhưng không pha hai cách kích hoạt trong v0.1.

Sản phẩm mở rộng tối đa 4 nút × (tap + 4 hướng) trước khi cân nhắc 8 hướng. MVP 1 chỉ 3 nút, mapping không được gán hiện “Chưa gán”, không tự chuyển thành tap.

## 3. Joystick

- Vị trí cố định trong safe area; bán kính thao tác baseline 72 dp tương đương, dead zone 15% bán kính. Sau dead zone remap liên tục về [0,1].
- MoveX là liên tục; thả/cancel pointer → về 0 ở lần cập nhật input kế tiếp.
- Up vượt +0,70 tạo JumpPressed một lần; phải trở lại dưới +0,30 trước khi cho phép nhảy lần nữa. Giữ lên không auto-hop.
- Down dưới -0,60 tạo CrouchHeld; thoát khi lên trên -0,35 để tránh rung ngưỡng.
- Khi vừa lên vừa ngang, vẫn nhận MoveX; không tăng tốc đường chéo. Crouch giảm tốc độ đi xuống 40% baseline.
- UI ở ngoài safe area hoặc bị system gesture chiếm không được giữ lại trạng thái đi cũ.

## 4. Gesture skill

Mỗi nút giữ `pointerId`, vị trí down và vị trí hiện tại độc lập. Pointer joystick không thể kích hoạt skill; pointer skill không chiếm joystick. Pointer thứ hai chạm cùng nút bị bỏ qua đến khi pointer chủ kết thúc.

1. Down trong vùng nút: bắt pointer, hiện highlight tức thì.
2. Drag: tính delta theo tọa độ canvas đã đổi về cùng scale; hiện sector preview, chưa phát skill.
3. Up: nếu khoảng cách cuối < 18 dp tương đương → Tap; ngược lại phân loại sector cuối. Phát đúng một command.
4. Cancel/focus lost/pause: bỏ gesture, xóa highlight, không phát skill.

Ngưỡng dp là mục tiêu kích thước cảm nhận, cần quy đổi theo Canvas scale và đo trên thiết bị, không tin tuyệt đối DPI thiết bị báo về.

Bốn sector theo trục chiếm ưu thế của delta. Nếu `abs(y) >= abs(x)`, chọn Up/Down theo dấu y; còn lại chọn Right/Left theo dấu x. Bốn đường chéo bằng nhau ưu tiên trục dọc. Vị trí preview dùng cùng resolver cuối.

Kéo xa khỏi nút vẫn kết thúc gesture nếu pointer đã capture; kéo vào vùng Cancel chuyên dụng (giai đoạn UI hoàn thiện) sẽ hủy. MVP 1 dùng pointer cancel của hệ thống, không đặt thêm vùng Cancel.

## 5. Buffer và ưu tiên lệnh

Baseline buffer skill **100 ms simulation**, tối đa 1 lệnh chờ; lệnh mới thay lệnh cũ. Lệnh chỉ thực thi nếu còn hạn và state/window cho phép. Không đợi vô hạn qua stagger, downed hoặc pause.

- Normal: thực thi skill ở tick kế tiếp.
- UsingSkill: nhận vào buffer; chỉ nối trong cancel window hoặc khi về Normal và chưa hết hạn.
- Staggered/Downed/KO: từ chối và xóa buffer; không tự ra đòn sau khi đứng dậy.
- Hit accent: buffer vẫn có thể nhận input nhưng thời gian simulation vẫn chạy; hết hạn thì bỏ. Không kéo dài buffer bí mật vì VFX.
- Guard đang bật: di chuyển chậm được phép; input tấn công hợp lệ thoát guard rồi bắt đầu skill ở tick kế tiếp. Jump thoát guard khi grounded và đủ điều kiện.

Cùng tick: ưu tiên KO → heavy interrupt/guard break → downed → cancel hợp lệ → bắt đầu skill → di chuyển. Hai lệnh skill cùng tick dùng số sequence, lệnh nhận sau cùng thắng; JumpPressed chỉ tiêu thụ một lần. UI Pause/Reset xử lý bởi session trước tick tiếp theo, không đưa vào CombatResolver.

Jump buffer baseline 80 ms, coyote time 0 ms trong MVP 1 để dễ kiểm tra grounded; chỉ bổ sung coyote sau khi đo nhu cầu. Không auto-jump sau khi hồi stamina.

## 6. Quy tắc quay mặt

Normal grounded quay mặt về đối thủ khi cách ngang > 0,25 m; khi gần trùng X giữ hướng cũ. Không đổi hướng giữa UsingSkill, Staggered hoặc Downed. Facing được chốt lúc bắt đầu skill. Sau khi qua đầu đối thủ, chỉ cập nhật khi về Normal.

Facing đổi bằng cấu hình stance/joint angle đã hiệu chuẩn, không dùng negative scale cả hierarchy Rigidbody. Root không teleport qua đối thủ. Cần kiểm thử skill cả trái và phải để xác nhận quy ước góc.

## 7. Chuyển pose

Runtime hiện làm mượt bằng curve target và motor có giới hạn lực. Các khoảng blend riêng dưới đây là mục tiêu polish; chưa có bộ blend target tách biệt trong Combat Lab. Không coi các số blend này là thời gian khóa hành động đã triển khai.

Idle → di chuyển/cúi blend target 80–120 ms. Recovery → idle blend 100 ms. Đây là nội suy target, không sửa pose thật. Đòn mới giữ đúng startup đã thiết kế, không cắt startup để “nhanh hơn”. Khi reset có thể đặt pose thật vì phiên mô phỏng vừa kết thúc.

Một bàn tay phản hồi chậm do thiếu torque phải được giải quyết bằng tuning motor/skill; không che bằng cách bỏ thời gian nhận lệnh.

## 8. Feedback và camera

| Sự kiện | Hình | Âm / rung | Gameplay |
|---|---|---|---|
| Down nút | Highlight, sector preview | Không cần âm mỗi lần drag | Chưa start skill |
| Skill được nhận | Viền nút nháy ngắn | Âm vung khi đến cue | Runner bắt đầu |
| Lệnh bị từ chối | Nhãn nhỏ “Đang hồi đòn” / “Đang choáng” | Không spam âm | Không đổi state |
| Hit nhẹ | Flash tại contact, HP giảm | Hit ngắn; rung nhẹ nếu bật | Skill có thể tiếp tục |
| Block | Tia guard và nhãn BLOCK | Âm chắn riêng | HP giảm ít, stamina giảm |
| Guard break | Vòng vỡ, nhãn VỠ THẾ | Âm nặng riêng | Stagger |
| KO | Fighter mềm, panel kết quả | Cue KO một lần | Tắt input combat |

Camera theo trung điểm hai pelvis bằng smoothing theo thời gian, không theo số frame. Baseline thời gian bắt kịp 150 ms; zoom giữ cả hai rig với lề 15%, có min/max. Không xoay camera. Arena Lab đủ hẹp để không zoom đến mức nút/chi khó nhìn. Shake nhỏ, không tác động physics; tùy chọn off.

## 9. Hit-stop: quyết định cho MVP 1

PDF đề xuất dừng skill/pose vài chục ms. Chỉ dừng target không dừng động lượng Rigidbody, vì vậy không được coi đó là đóng băng cơ thể an toàn.

**Baseline MVP 1:** hit accent bằng VFX/SFX/flash và camera impulse, không pause physics, không pause timeline, không đổi `Time.timeScale`. Tuning cảm giác này trước. Bài thử riêng so sánh một phương án hit-stop offline do session điều khiển với baseline nếu người chơi vẫn thấy impact nhẹ. Chỉ đưa hit-stop thật vào baseline sau khi có kiểm thử resume lực/velocity, nhiều contact, input và pause; chưa hứa tương thích online.

Thời gian flash mục tiêu 35–75 ms real time. Đây là phản hồi hình ảnh, không tạo thêm stun. Stun thật dùng simulation time do CombatResolver quyết định.

## 10. Ngân sách cảm giác

Mục tiêu thử trên thiết bị đã khai báo: visual nút ≤ 1 render frame sau callback; command hợp lệ bắt đầu ở tick kế tiếp, không quá 2 tick khi tiếp giáp frame; touch-to-motion onset p95 ≤ 100 ms đo bằng quay chậm. Jab startup baseline 110 ms được đo riêng với onset, không lấy thời điểm contact thay cho motion onset.

Độ chính xác gesture mục tiêu ≥ 95% trên bài test 100 lần; không có input kẹt sau pause/cancel. Cổng nghiệm thu đầy đủ và cách đo ở 13.
