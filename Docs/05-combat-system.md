# 05 — Combat System

Trạng thái: đặc tả cập nhật theo Combat Lab v2. Sở hữu: luật damage, tài nguyên và phản ứng. Các hệ số là baseline hiện có trong asset để tiếp tục tuning, chưa phải balance sản phẩm. Phạm vi đã kiểm chứng xem [báo cáo](Reports/mvp1-desktop.md) và [hướng dẫn runtime](16-mvp-playguide.md).

## 1. Fighter state và ưu tiên

Một state chính: `Normal`, `UsingSkill`, `Staggered`, `Downed`, `GettingUp`, `KO`. Grounded/Airborne là trạng thái tiếp xúc độc lập, tránh tích hàng chục boolean mâu thuẫn. Guard là một skill kéo dài, không state cấp cao riêng.

| Từ | Điều kiện | Sang / xử lý |
|---|---|---|
| Normal | Command skill hợp lệ | UsingSkill, tạo instance ID |
| UsingSkill | Hết duration hoặc guard toggle off | Normal, blend stance |
| UsingSkill | Cancel hợp lệ | UsingSkill mới; đóng cửa sổ cũ và đổi instance ID |
| Normal/UsingSkill/Staggered | Impact sau block ≥ ngưỡng stagger | Staggered, ngắt runner |
| Normal/UsingSkill/Staggered | Mất balance đạt điều kiện downed | Downed, tắt drive chủ động |
| Staggered | Hết stun, không downed | Normal |
| Downed | Nằm ít nhất 1 s và có contact với sàn | GettingUp, bật drive phục hồi hữu hạn |
| GettingUp | Ít nhất 0,6 s, grounded, torso lệch <25°, pelvis cao >0,75 m | Normal |
| Bất kỳ | HP ≤ 0 | KO ưu tiên cao nhất |
| KO | Reset session | Normal |

MVP 1 tự phục hồi bằng vật lý: Downed tắt drive; GettingUp dùng lực/torque hữu hạn để đưa cơ thể về thế đứng. Không bảo đảm luôn đứng dậy sau đúng 0,8 s nếu bị cản. Trong cả hai trạng thái tạm không nhận damage; collider vẫn vật lý. Đây là hỗ trợ thử nghiệm cần xem lại trước competitive. KO không tự hồi phục.

Downed chỉ xuất hiện khi cơ thể mất khả năng giữ thế: torso lệch quá 68° hoặc pelvis thấp dưới 0,48 m và có contact sàn, kéo dài 0,18 s. Có thể ngã do tự mất thăng bằng, không cần một hit trước đó. Đòn mạnh/guard break chỉ gây Staggered; giữ 85% hỗ trợ chân/pelvis và 55% cân bằng torso, giảm drive tay còn 35%; không trực tiếp ép state Downed.

## 2. Pipeline một physics tick

1. Input buffer/state/window xác định active body parts cho bước mô phỏng kế tiếp.
2. Pose/balance/movement đặt motor/forces, vật lý mô phỏng.
3. Contact callbacks gom candidate; không tự trừ HP trong từng collider callback.
4. Sau bước mô phỏng, chuẩn hóa contact và gộp cùng hit key, chọn contact impact lớn nhất của bước đó.
5. Kiểm tra cửa sổ, registry, guard, tài nguyên; tính kết quả hai phía từ snapshot trước áp dụng.
6. Commit các hit hợp lệ cùng batch, rồi áp KO/interrupt/state. Phát feedback một lần/hit.

Có thể giải quyết batch vừa thu ở đầu FixedUpdate kế tiếp để dùng loop Unity mặc định; cần ghi rõ độ trễ 1 tick trong instrumentation. Không hứa xử lý trước khi physics tính xong. Nếu sau này cần simulation driver thủ công, thay điểm orchestration và giữ rule thuần.

Hai hit cùng bước hợp lệ được phép trade; KO bên A không hồi tố xóa hit B đã có trong batch. Thứ tự callbacks không được quyết định ai thắng.

## 3. Điều kiện hit

Một hit cần: attacker khác defender; cả hai còn trong phiên đang chạy; attacker part được liệt kê trong damage window đang active; contact với defender; defender không trong bảo vệ Downed/recovery; closing speed vượt ngưỡng; hit key chưa dùng.

Va chạm thường/đứng sát/chạm vách/idle không gây damage. Collider luôn hoạt động ngay cả ngoài active window. Đòn trúng tay không tự truyền nguyên damage lên đầu.

## 4. Impact và damage baseline

Chuẩn hóa normal `n` hướng từ attacker tới defender. Lấy vận tốc tại điểm `p` ngay trước solver hoặc mẫu dự đoán đã lưu từ bước trước; không lấy velocity sau solver nếu nó đã bị hãm về gần 0 rồi kết luận không có hit.

`vClose = max(0, dot(vAttackerAtP - vDefenderAtP, n))`.

Test bắt buộc xác nhận dấu bằng hai body tiến vào nhau, tách ra và một body đứng yên. `GetPointVelocity` giải quyết vận tốc điểm gồm thành phần quay; nguồn API ở 04.

MVP dùng proxy mass của body gây hit `mProxy`, không tính mass toàn fighter; đối thủ nặng hơn chủ yếu thay đổi phản ứng solver. `impactEnergy = 0.5 * mProxy * vClose²`. Đây là metric gameplay có ảnh hưởng mass, không phải năng lượng truyền thực của chuỗi khớp.

`baseDamage = C * max(0, impactEnergy)^gamma`.

`rawDamage = clamp(baseDamage * zoneMultiplier, 0, maxDamagePerHit)`. Block giảm HP từ rawDamage; reaction dùng baseDamage riêng, không chia ngược từ damage đã bị cap.

| Tham số | Baseline |
|---|---|
| minHitVelocity | 1,5 m/s |
| C / gamma | 1,3 / 0,75 |
| maxDamagePerHit | 25 HP |
| Zone Head / Torso/Pelvis | 1,35 / 1,00 |
| Zone UpperArm/Forearm / Thigh/Shin | 0,65 / 0,75 |
| HP | 100 |

Nếu ví dụ `mProxy=2`, `vClose=4`, zone torso thì energy=16, rawDamage=10,4 trước block. Đây là ví dụ toán, không chứng minh damage đã cân bằng.

Hệ số technique không cho custom skill tự khai. MVP 1 không thêm bonus damage theo tên/tag; skill mạnh vì timing/contact. Kết hợp impulse và mass hiệu dụng chuỗi khớp là hướng nghiên cứu sau, không trộn nhiều metric chưa calibration.

## 5. Hit registry

Key: `(skillInstanceId, attackingPartId, defenderId, activeWindowId)`. Một chi không làm damage nhiều lần lên cùng đối thủ trong cùng window dù có nhiều contact/sub-collider. Nhiều vùng đầu/thân bị chạm cùng bước ưu tiên candidate guard hợp lệ trước, rồi chọn impact cao nhất trong nhóm cùng loại; không cộng dồn collider. Không để contact mạnh vào đầu bỏ qua tay guard hợp lệ cùng batch.

Một guard đã hấp thụ hit vẫn tiêu thụ hit key; đòn không được tiếp tục xuyên tay rồi ghi damage lần hai lên torso trong window đó. Đây là quy tắc gameplay chủ động. Nhiều chi có thể hit riêng khi skill engine cho phép; skill MVP 1 chỉ một attackingPart mỗi window để dễ đọc.

Chỉ đánh dấu key khi có hit hợp lệ, không đánh dấu vì contact dưới ngưỡng. Window mới hoặc skill instance mới mới được hit lại. Registry xóa khi instance kết thúc và không tái sử dụng ID trong session.

## 6. Guard

Guard high bật một vòng lặp pose giữ tay, có danh sách forearm được bảo vệ. Collider cần thực sự đón contact; guard không giảm damage cho vùng không được che. Hướng chắn dùng guard-facing vector được định nghĩa theo rig, không suy ra tùy tiện từ normal callback.

`quality = clamp01(dot(-incomingDirection, guardOutward))`.

Hợp lệ nếu quality ≥ 0,5 và contact nằm trên guard part đang active. `damageAfterBlock = rawDamage * (1 - 0.8 * quality)`. Block hoàn hảo baseline vẫn chịu 20% chip damage; chưa có parry miễn damage.

Stamina hấp thụ `guardDrain = impactEnergy * 0.4 * quality`. Nếu stamina hiện có ≥ guardDrain: tiêu hao drain, áp damage giảm và reaction giảm. Nếu thiếu: về 0, hit này chịu 100% rawDamage, GuardBreak và stagger 0,6 s. Không cho một stamina lẻ chặn trọn hit nặng.

Guard vẫn chịu impulse vật lý. Knockback không bị xóa bằng cách set velocity 0. Đòn nhẹ có thể bị tay chặn mà skill người phòng thủ không bị ngắt.

## 7. Stamina

Stamina clamp [0,100]. Không có `staminaCost` do người dùng đặt trên skill. Khi skill chạy, tích phân theo tick trên **joint thuộc combat drive**:

`deltaS = sum(Cw * abs(torque * omegaRad) + Ch * abs(torque)) * dt`.

Torque lấy từ bước motor đã mô phỏng; tốc độ đổi deg/s sang rad/s. Cw baseline 0,12; Ch baseline 0,015 theo đơn vị mô phỏng. Hai hệ số khác đơn vị nên không so độ lớn như đại lượng vật lý tương đương. Cần calibration trên rig thực; tránh gọi đây là mô hình sinh lý.

Balance/idle/gait cơ bản không nằm trong tích phân combat MVP 1 để tránh cạn stamina khi không làm gì. Guard giữ torque có thành phần Ch nên vẫn mệt. Jump dùng chi phí engine cố định 8 stamina và cần ít nhất 8; đây là ngoại lệ rõ cho locomotion, không cho user cấu hình.

- Regen 12 stamina/s sau 0,6 s không dùng combat drive/không nhận hit/không nhảy. Guard, Downed và KO không regen; GettingUp có thể hồi nếu đủ delay.
- Stamina > 0 cho phép bắt đầu tấn công, không thu full cost trước.
- Về 0 giữa đòn: đóng windows và ngắt skill, không tự gây choáng chỉ vì cạn sức. Vẫn được đi/cúi, chưa được bắt đầu skill mới hoặc nhảy. Balance nền vẫn hoạt động. Đây là mặc định thử nghiệm, không phải lựa chọn người dùng đã xác nhận riêng.
- Khi dưới 20, combat maxTorque multiplier giảm tuyến tính từ 1 ở 20 xuống 0,5 ở 0; có dấu cảnh báo UI. Không giảm torque balance nền.
- Ngắt skill chỉ giữ số stamina đã dùng tới thời điểm ngắt; cancellation penalty MVP 1 = 0. Không refund effort đã tiêu.

## 8. Stagger, poise và knockdown

Metric interruption MVP: `reactionScore = baseDamage * (block thành công ? 0,4 : 1)`. Chất lượng guard đã quyết định block và HP reduction; không nhân thêm HP blockScale lần nữa vào reactionScore. Không trộn đơn vị energy thô với ngưỡng HP. Poise là ngưỡng theo phase do engine/template đặt, không do custom JSON tự tăng.

| Phase / kết quả | Baseline |
|---|---|
| Normal hoặc startup | Ngưỡng stagger 4 |
| Active jab / heavy | 5 / 8 |
| Recovery | 4 |
| Guard thành công | reactionScore × 0,4; ngưỡng 6 |
| Light reaction dưới ngưỡng | Visual recoil; không dừng runner |
| Stagger đạt ngưỡng | 0,25 s; đóng windows ngay |
| Heavy ≥ 10 | Stagger 0,5 s; balance giảm; downed nếu ngã thật |

Khi đã Staggered mà nhận thêm hit đủ ngắt: thời gian choáng mới bằng `max(thời gian còn lại, thời gian choáng của hit mới)`. Không cộng dồn toàn bộ và không để một hit nhẹ hơn rút ngắn guard-break recovery đang có. Hit dưới ngưỡng không đặt lại bộ đếm.

So sánh dùng `>=` để không có vùng bằng ngưỡng mơ hồ. Không áp extra knockback gameplay trong baseline: dùng impulse solver trước; chỉ thêm lực hữu hạn nếu playtest chứng minh cần. Hit không tự knockdown chỉ vì tên “heavy”.

## 9. Cancel và combo

Skill có window `[start,end)` và danh sách skill kế tiếp do template cho phép. Input buffer còn hạn + window open + không interrupt/KO → chuyển skill. Không cancel khỏi startup hoặc active trừ template engine đã cho phép. Cancel đóng mọi windows của instance cũ; không mang quyền gây damage sang đòn mới.

MVP 1 không có cooldown riêng. Hết duration được bắt đầu đòn mới; trước đó chỉ thử Jab → Jab/Heavy trong đoạn recovery từ 0,30 s. Không cộng thêm 100 ms khóa hành động chỉ vì blend tư thế. Không phát hai skills song song trên cùng joint. Cancel không hoàn stamina và không teleport pose; target combat đổi theo timing của skill mới, motor hữu hạn tạo chuyển động thật; target chân trả về stance được giới hạn tốc độ. Chưa có bộ blend target combat riêng.

Thứ tự tài nguyên trong loop runtime: giải quyết batch hit/block của physics step trước → tích effort motor của step đó → cập nhật skill/state và lệnh cho bước mới. Block dùng stamina trước effort; nếu hai khoản cùng làm cạn stamina, kết quả block không bị hồi tố thay đổi. Hai phía tính hit từ snapshot trước áp kết quả để giữ trade.

## 10. Tình huống biên bắt buộc

Contact đúng thời điểm mở active được nhận theo bước simulation có window active; đúng end không nhận. Hit đủ KO ưu tiên hơn guard break/stagger. Attacker bị KO cùng batch vẫn có trade đã tính. Pause không tiêu hao stamina; reset xóa mọi hit cũ. Guard hướng sai chịu hit thường. Một lần đánh trúng nhiều collider chỉ tạo một âm/VFX chính. Skill bị ngắt không để motor tiếp tục target cuối của đòn vô hạn.

## 11. Mở rộng

Giữ riêng ContactCandidate, HitResult và presentation để sau này thay metric impact, thêm armor, weapon, multiplayer authority. Không mở rộng bằng cách thêm if theo tên skill trong collision callback. Mỗi thay đổi công thức phải cập nhật fixture toán và playtest các skill baseline.
