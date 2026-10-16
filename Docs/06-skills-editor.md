# 06 — Skill System & Runtime Editor

Trạng thái: thiết kế v0.1. Runtime skill có trong MVP 1; editor người dùng bắt đầu MVP 2. Schema chuẩn ở [08](08-data-persistence.md).

## 1. Khái niệm skill

Skill mô tả **ý định chuyển động**, không bảo đảm cơ thể đạt pose. Trong Combat Lab, track lưu góc lệch tương đối với khớp cha ở stance chuẩn; PoseController tổng hợp theo hierarchy và facing trước khi đổi sang target native HingeJoint2D. Mỗi skill gồm metadata, joint tracks, duration và windows. Engine thêm policy về poise, torque và quyền cancel dựa trên template được tin cậy. Built-in và custom đi qua cùng validator, evaluator, runner và actuator.

Các nhóm: Punch, Kick, Guard, Dodge, Low, Aerial; tags chỉ để tìm kiếm và hiển thị. Không dùng tag để tự nhân damage.

## 2. Đánh giá timeline

Time là giây simulation, không frame index. Key time tăng nghiêm ngặt; mỗi joint tối đa một track. Tại key lấy đúng angle của key; ngoài khoảng keys giữ key đầu/cuối. Track vắng không ghi target. PoseController lấy góc tương đối từ gait/crouch/idle theo quyền hành động, rồi hợp nhất track skill; không giữ dư target của skill trước. Trong runtime hiện tại crouch chỉ áp ở Normal.

Segment từ key A đến key B dùng interpolation của **key A**:

| Mode | Công thức với u=(t-A.time)/(B.time-A.time) | Dùng cho |
|---|---|---|
| Hold | Giữ A đến trước B, tại B lấy B | Giữ guard, dừng pose |
| Linear | A + (B-A)*u | Target quay đều |
| Smooth | A + (B-A)*(3u²-2u³) | Chuẩn bị, thu chi, đổi stance |

u clamp [0,1]; angle không nội suy vòng 360° xuyên joint limit. Runtime không lấy tangents chưa dùng. Target thay đổi nhanh vẫn bị speed/torque cap giới hạn ở actuator.

## 3. Windows

Dùng khoảng `[start,end)` để tránh trạng thái Open nhưng không Close khi skill bị hủy. Đây là đơn giản hóa có chủ ý so với event Open/Close trong PDF.

- Damage window: attackingPart + window ID + start/end.
- Guard window: allowed guard parts + start/end.
- Cancel window: thời gian và template policy cho next skill.
- VFX/SFX cue (khi có): thời điểm, stable effect ID whitelist; không chứa prefab path.

Trước mỗi bước physics, lấy `sampleTime = stepStart + dt/2`; window active cho toàn bộ bước khi `start <= sampleTime < end`. Không dùng thêm phép kiểm giao khoảng theo một quy tắc khác. Để tránh bỏ qua window rất ngắn, validator MVP buộc damage/guard window dài tối thiểu 2 fixed ticks. Test tại đầu/cuối phải dùng đúng quy ước sample này. Cues dùng crossed interval, phát một lần dù tick vượt qua timestamp; stop/reset không phát lại cue cũ.

## 4. Runner lifecycle

Validate/compile dữ liệu trước khi dùng → kiểm state → snapshot facing → cấp instance ID → bắt đầu t=0 → mỗi tick evaluate pose/windows → contact resolve → advance → hết duration đóng toàn bộ windows → blend stance.

Cancel, exhaustion, stagger và KO đều đi qua cùng thao tác Stop(reason): đóng windows; xóa registry instance; bỏ cues chưa phát; trả quyền điều khiển joint; không hoàn stamina. Không giữ reference mutable tới bản nháp editor đang sửa.

Guard đặc biệt: vào pose trong 0,15 s, sau đó hold đoạn cuối khi toggle còn bật; guard window chỉ active từ hết startup. Mỗi tick giữ vẫn tính effort; toggle off đóng window rồi blend stance. Không reset instance/hit registry mỗi frame guard hold.

## 5. Danh sách skill

| ID | Vai trò | Duration / active baseline | Giai đoạn |
|---|---|---|---|
| jab | Test phản hồi nhanh | 0,42 s / [0,11;0,28) | MVP 1 |
| heavy-punch | Test torque, stagger, recovery | 0,70 s / [0,20;0,46) | MVP 1 |
| low-kick | Test chân và balance | 0,65 s / [0,10;0,46) | MVP 1 |
| guard-high | Test chặn và isometric effort | Startup 0,15 s, hold đến toggle off | MVP 1 |
| hook | Quỹ đạo vòng | Tuning sau | MVP 2 |
| high-kick | Reach và cân bằng một chân | Tuning sau | MVP 2 |
| guard-low | Che phần dưới | Tuning sau | MVP 2 |
| duck | Né bằng geometry | Tuning sau | MVP 2 |

MVP 1 author bằng Inspector/asset hoặc JSON dev; không đòi UI editor để thử được 4 skills. Thêm một biến thể jab là bài kiểm tra khả năng mở rộng, không bắt buộc thêm slot UI sản phẩm.

## 6. Editor: mục tiêu và phạm vi

Người chưa biết animation có thể lấy template, sửa 2–3 pose, chạy thử và gán skill. Không yêu cầu hiểu torque hoặc viết script. Chỉ chỉnh góc/time/interpolation, không trực tiếp sửa mass, damage, poise, maxTorque hay stamina.

MVP 2 editor gồm preview, timeline track, joint selector, angle slider/number, Add/Delete/Move Key, Add Pose, Smooth/Linear/Hold, Play/Pause/Test, Undo/Redo, Save As, Load. Không curve tangents, graph editor, IK kéo endpoint, import script hoặc tạo prefab.

## 7. Quy trình tạo skill

1. Chọn template Punch/Kick/Guard và body preset hỗ trợ.
2. Tạo bản nháp có ID mới; built-in không bị ghi đè.
3. Chọn joint và playhead. Chỉnh angle trong joint limits.
4. Add Key tạo/replace key tại cùng timestamp có xác nhận ngắn nếu ghi đè; Add Pose tạo key cho toàn bộ joints được template cho phép.
5. Di chuyển key theo time grid 1/60 s trong UI; lưu time giây. Không cho trùng key; thao tác bị từ chối hoặc snap sang tick trống gần nhất và báo vị trí.
6. Chọn interpolation segment bằng key đầu.
7. Scrub xem ý định pose; Test xem physics thực với dummy.
8. Validator hiển thị lỗi theo joint/time. Save chỉ cho phép khi không có lỗi blocking.
9. Save xong có thể Equip; mở Combat Lab để thử trong cùng runtime.

## 8. Hai loại preview

**Pose Preview:** rig ghost không mô phỏng, có thể đặt Transform trực tiếp để scrub chính xác. Tách hoàn toàn khỏi rig chiến đấu. Nhãn “Tư thế mục tiêu” luôn thấy.

**Physics Preview:** clone skill đã validate, reset sandbox, chạy actuator/balance/collision thật. Hiển thị target ghost tùy chọn và actual rig để thấy chênh lệch. Nhãn “Chuyển động thực” cùng stamina dùng thực tế. Preview này không cam kết damage chính xác trong mọi tình huống vì contact phụ thuộc đối thủ.

Chuyển mode luôn dọn velocity, windows và timeline runtime. Không scrub ngược một mô phỏng rồi giả coi đó là rollback chính xác; scrub đưa về Pose Preview. Test lại bắt đầu từ reset sạch.

## 9. Document và undo

SkillDocument giữ dữ liệu nháp và selection; không phụ thuộc MonoBehaviour hay UI. Một drag slider/move key là một thao tác undo khi pointer up, không tạo hàng trăm bước. MVP 2 dùng stack snapshot nhỏ hoặc command tối thiểu, giới hạn 50 thao tác; không cần framework tổng quát. Undo/Redo cập nhật dirty flag theo revision đã save.

Đổi selection không làm dirty. Add/delete/move/angle/interpolation/name/duration làm dirty. Rút duration ngắn hơn key/window cuối bị từ chối và chỉ rõ phần vượt. Không âm thầm xóa dữ liệu.

## 10. Cửa sổ gameplay cho custom

Editor đầu dùng template do dev kiểm soát. Người chơi chọn attacking limb và khoảng phase trong giới hạn template; active/cancel/poise được compile từ template, không chấp nhận policy tự khai trong file nhập. Guard template whitelist forearm/shin.

Giai đoạn advanced có thể cho chỉnh thời gian active/guard với giới hạn và preview rõ; chỉ mở sau khi validator và cân bằng chống exploit qua QA. Chỉ torque cap không đủ chống mọi exploit vì contact/chattering/window cũng có thể bị lạm dụng.

## 11. Loadout và tương thích

Binding `(buttonId, gesture)` trỏ `skillId`; gesture là Tap/Up/Right/Down/Left, không dựa vào số enum tự đổi theo phiên bản. Slot có skill thiếu hoặc sai rig phải hiện cảnh báo và vô hiệu hóa; người chơi chọn thay, không crash hoặc tự mua/tải nội dung.

Tải bản update skill tạo version mới; loadout online sau này pin version/hash. Bản local draft có thể sửa nhưng runner luôn dùng snapshot. Nhân vật khác morphology dùng chung góc nếu cùng rigVersion; editor báo chưa test preset đó thay vì bảo đảm mọi đòn giữ hiệu quả.
