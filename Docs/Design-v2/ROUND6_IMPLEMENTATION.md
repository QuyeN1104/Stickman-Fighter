# Lần 6 — cài đặt điều khiển, stamina, va chạm và KO

## Trạng thái

Đã nối vào game sau khi người dùng duyệt UI lần 5 và yêu cầu lực văng nặng hơn, thiên về phương ngang, không hất bổng cao. Không cần duyệt lại bố cục.

Scene chính vẫn là `Assets/UIReview/Scenes/UIReview.unity`, dùng prefab `Assets/StickFighter/Content/PrototypeFighter.prefab`. Nếu đang ở Play Mode với mã cũ, dừng Play rồi chạy lại để khởi tạo đầy đủ các component và liên kết mới. Không chạy lại trình tạo UI.

## Điều khiển

- **A–D**: nhấn rồi thả để dùng ô thường; giữ 0,18 giây, kéo ít nhất 32 đơn vị UI theo ↑ → ↓ ← rồi thả để dùng ô hướng.
- **GUARD**: giữ tâm để vào thế ngay. Vẫn giữ rồi kéo sang hướng khác hoặc về tâm để đổi thế; không cần thả.
- Thả Guard, pointer cancel, mất focus, pause hoặc đổi màn hình đều hủy giữ.
- Nút Guard theo dõi một pointer; ngón khác vẫn dùng được A–D/di chuyển.
- Bàn phím J/K/L/I dùng ô thường A/B/C/D; Shift trái giữ Guard trung tâm. A/D hoặc mũi tên vẫn di chuyển, Space vẫn nhảy.
- **SET A-D / GUARD** mở 20 ô kỹ năng và 5 ô Guard. Mỗi hướng Guard có chiêu gán riêng; có các thế mặc định khác nhau để dùng ngay.
- Các điểm neo dưới/phải được giữ nguyên qua phần căn safe area, tiếp tục áp dụng bản sửa nút ra ngoài màn hình.

## Máu và stamina

Cả hai võ sĩ có HP **đỏ** và stamina **vàng**, cùng số còn lại và tốc độ hồi.

Mặc định stamina hồi cố định **12 điểm/giây khi thả** và **4 điểm/giây khi đỡ**, tính theo thời gian trong trận. Slow motion làm thời gian trận chậm lại; pause và KO dừng hồi. Không còn thời gian chờ một giây sau khi thả.

Chi phí vào/chuyển Guard tính theo tổng đường đi 11 điểm khớp, dùng cùng tỉ lệ cơ thể và gồm chuyển từ tư thế đang có. Phí được trừ trước khi bắt đầu; giữ yên không bị trừ lặp, đổi sang cùng một chuỗi tư thế không thu phí lại. Đổi sang chuỗi khác lấy góc hiện tại làm tư thế chuyển tiếp.

Thiếu stamina thì chưa chuyển thế; vẫn giữ thế cũ nếu đang đỡ và thử lại có giới hạn nhịp. Thả sớm không hoàn phí. Reset Round khôi phục 100 ST.

Đầu vẫn nhận **100% sát thương**. Khi thực sự trúng thân/tay/chân đang Guard, hệ số còn nhận mặc định là 30% / 15% / 40%.

Mở prefab → **PrototypeFighter > Guard and Stamina** để chỉnh `Stamina Recovery`, `Held Stamina Recovery` và chi phí mỗi đơn vị đường đi. Tốc độ khi giữ được giới hạn thấp hơn tốc độ khi thả.

## Lưu đủ tổ hợp ngay trong editor

Bấm **Save** ở Move Editor để mở hộp lưu mới:

- 4 cột A/B/C/D, mỗi cột 5 cách dùng.
- Hàng Guard gồm tâm và 4 hướng.
- Chọn một hoặc nhiều ô; bỏ hết để chỉ lưu vào thư viện.
- Đấm/Đá không được gán vào 5 ô Guard.
- Chỉ các ô được chọn thay đổi sau khi lưu; các ô còn lại giữ nguyên.

Động tác được lưu hợp lệ trước, rồi mới lưu loadout. Mỗi tệp tiếp tục dùng ghi nguyên tử và backup. Nếu lưu chiêu thành công nhưng cập nhật loadout thất bại, chiêu vẫn được giữ và hộp lưu báo rõ lỗi; không xóa chiêu hoặc giả báo gán thành công.

Loadout **schema 3** lưu 20 ID A–D và 5 ID Guard. Schema 1/2 vẫn đọc được: giữ A/B hoặc 20 ô cũ, chuyển Guard cũ vào tâm, dùng mặc định cho các hướng mới. API A/B cũ vẫn giữ các hướng Guard đã gán.

Giới hạn **50 động tác / 20 thời điểm tư thế hợp nhất** giữ nguyên. Các chiêu mặc định không chiếm thư viện nếu chưa được lưu riêng. Cập nhật chiêu có sẵn, kể cả chiêu chỉ còn backup hợp lệ, không chiếm thêm một chỗ. Không tự xóa các tệp cũ vượt giới hạn.

## Va chạm và KO đồng thời

Các fighter hoàn thành tư thế trước. `CombatExchange` sau đó:

1. Thu thập các điểm chạm của cả hai.
2. Giới hạn tay/chân ở bề mặt đối thủ và lưu điểm quét tiếp theo.
3. Áp dụng tất cả sát thương và xung lực đã thu thập.
4. Sau cùng mới phát thông báo bị đánh/KO.

Như vậy việc người thứ nhất hết máu không xóa đòn trúng đã được thu thập của người thứ hai. Hai thanh máu về 0 cùng nhịp cho kết quả **DOUBLE KO / DRAW**.

Dò đòn vẫn dùng đường quét tay/đầu cẳng chân vào các vùng đầu, thân, tay, chân theo tư thế thật, không có giới hạn khoảng cách tới tâm người. Mỗi chiêu chỉ gây một lần sát thương cho cùng đối thủ.

## Nhịp vật lý và cảm giác nặng

`CombatTimeEffects` là nơi duy nhất quản lý tốc độ của trận offline và fixed timestep:

| Trạng thái | Nhịp mặc định |
| --- | --- |
| Chạm đòn | 0,18× trong 70 ms |
| Hết nhịp chạm | Trả dần về 1× trong 140 ms |
| Đòn KO | 0,22× trong 300 ms, trả về 1× trong 550 ms |
| Sau 1,05 giây thực | Hiện KO hoặc DOUBLE KO |
| Sau 1,6 giây thực | Mở kết quả; Training giữ KO cho tới Reset |

Pause giữ nguyên tiến độ hiệu ứng. Reset, đổi trận và thoát không để kẹt tốc độ chậm hoặc fixed timestep đã thu nhỏ. Các khoảng chờ KO dùng thời gian thực nên vẫn kết thúc trong slow motion.

Ngoài chạm đòn có sát thương, va chạm vật lý mới có vận tốc tương đối từ 2 đơn vị/giây cũng tạo nhịp ngắn; tiếp xúc đứng yên/OnCollisionStay không kích hoạt mỗi tick.

**Lực văng dùng Rigidbody2D và xung lực, không dịch chuyển vị trí cơ thể để giả bay.**

- Hướng ngang đi ra khỏi người đánh; hướng dọc của đòn chỉ góp một lượng nâng rất nhỏ, không kéo đối thủ ngược xuyên qua người đánh.
- Khối lượng lớn hơn cho vận tốc văng thấp hơn.
- Vận tốc ngang sau KO tối đa mặc định **4,8 đơn vị/giây**.
- Thành phần nhấc lên không vượt **0,55 đơn vị/giây**; đòn ngang/hướng xuống không tự tạo cú hất lên.
- Giữ trọng lực sẵn có, chặn việc giữ nguyên vận tốc nhảy cao khi nhận KO. Đang rơi thì tiếp tục rơi.
- Lực hãm ngang khi KO trên sàn là **8 đơn vị/giây²**, trên không 1,5; hit thường hãm 16.
- Hình võ sĩ nghiêng theo chiều lực, hạ nhẹ thân và gập khớp; không xoay lộn trên không như bản minh họa.
- Nhân vật vẫn dùng một Rigidbody2D/capsule và pose/IK của prototype; chưa chuyển thành ragdoll từng khớp.

Prefab → **StickmanController > Impact Feel** có Maximum Knockout Speed, Maximum Knockout Lift và Knockout Ground Braking để giảm thêm các giới hạn mặc định. Các giới hạn an toàn ở quy tắc runtime vẫn áp dụng.

Phản hồi sắc hơn qua thời gian hòa tư thế đòn ngắn hơn, phản ứng tay nhanh hơn, recovery mặc định giảm nhẹ, tia chạm ngắn và âm trầm hơn. **Không đổi sát thương hay tự đổi thời lượng/frame chiêu người dùng đã tạo.** Rung vẫn theo thiết lập Shake/Reduced Motion hiện có.

## Kiểm tra

- Biên dịch tĩnh ngoài Editor đạt: **18 nguồn runtime + 25 nguồn game/presentation + 19 nguồn test**.
- **332 kiểm tra C# ngoài Unity đạt**: Guard 5 hướng, tốc độ hồi, nhận diện chuỗi tư thế giống nhau, 25 ô lưu, di trú schema, bảo toàn ô không chọn, giới hạn lực văng, ưu tiên KO, pause/reset/time restore và các quy tắc cũ.
- Công cụ: `Tools/verify_round6_rules.ps1`; tệp mẫu riêng ở `Temp/Round6DataCheck-*`.
- Kiểm tra dữ liệu ngoài Editor dùng bộ thay thế JsonUtility dành riêng cho công cụ. Không coi đây là bằng chứng native Unity serialization.
- **83 kiểm tra đường dẫn prefab/UI đạt**; bốn phương thức chuyển động ngoài phạm vi và cổng đổi hướng cũ được bảo toàn.
- Đã thêm NUnit cho luật mới và kiểm tra hai đòn chí mạng được áp dụng trước thông báo KO, nhưng **chưa chạy**.
- Không chạy Unity Test Runner, Play Mode hoặc scripted gameplay verification theo AGENTS.md. Cảm giác lực, layout uGUI và tích hợp physics còn cần quan sát khi chạy game; không khẳng định đã playtest.
- `git diff --check` được dùng trước khi bàn giao. Không nâng package, không đổi project setting, không commit/push và không sửa tệp lưu thật.

Các ảnh trong bản duyệt lần 5 minh họa thiết kế; không phải ảnh xác nhận phiên Unity sau cài đặt. Người dùng đã yêu cầu giảm độ bay của bản đó trong phần triển khai này.

## Tệp chính và tài liệu đã dùng

- `GuardGestureControl.cs`, `CombatControls.cs`, `MoveSavePanel.cs`, `SkillBindingsPanel.cs`: input/UI.
- `SkillLoadout.cs`, `GuardRules.cs`, `MoveStore.cs`, `MoveFactory.cs`: quy tắc và dữ liệu.
- `CombatExchange.cs`, `PrototypeFighter.cs`: thu đòn cùng nhịp và vòng đời chiến đấu.
- `CombatTimeState.cs`, `CombatTimeEffects.cs`: nhịp slow motion/KO và pause.
- `ImpactMotion.cs`, `StickmanController.cs`: hướng xung lực, lực hãm và tư thế nặng.
- `GameFeedback.cs`: tia chạm/âm thanh; hiệu ứng dùng lại pool sẵn có.

Đã dùng hướng dẫn Unity ui/ui-ugui, create-2d-physics và references/legacy-2d-physics.md, cùng game-feel/vfx đã đọc ở bước duyệt. Dự án dùng hệ Rigidbody2D/Collider2D legacy, Unity 6000.3.16f1. Các bước chạy physics trong skill được để lại theo quy định không chạy Unity tests của AGENTS.md.

API đã đối chiếu: [Rigidbody2D.AddForce](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/addforce), [linearVelocity](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity), [Time.timeScale](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/time/timescale).
