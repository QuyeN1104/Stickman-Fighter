# Cài đặt lần 4 — cơ thể, A–D, đỡ đòn và giới hạn chiêu

Ngày cập nhật: 2026-11-03. Người dùng đã duyệt bản UI lần 3 bằng yêu cầu “cài đặt nó đi”. Các phần dưới đây đã được nối vào gameplay hiện tại.

## Mở và sử dụng

Mở scene `Assets/UIReview/Scenes/UIReview.unity`. Gameplay vẫn dùng Canvas, màn hình và prefab võ sĩ hiện có. Các nút mới được dựng trên Canvas lúc chạy; không cần chạy lại trình tạo scene hoặc mở Round3Review.

- Trong Battle hoặc Training: bốn nút **A, B, C, D** thay cho hai nút cũ. Nhấn rồi thả dùng chiêu nhấn thường.
- Giữ ít nhất **0,18 giây**, kéo vượt **32 đơn vị UI** lên/phải/xuống/trái rồi thả để dùng chiêu của hướng đó. Kéo về giữa hoặc giữ yên rồi thả dùng ô nhấn thường. Kéo vượt ngưỡng rồi thả trước thời gian giữ sẽ hủy.
- Mỗi nút theo dõi ngón tay riêng. Mất focus, đổi màn hình hoặc pause hủy thao tác đang chờ.
- **HOLD GUARD** giữ chiêu đỡ đang chọn; thả để dừng. Chiêu Guard gán vào A–D chạy hết thời lượng rồi kết thúc.
- **SET CONTROLS** ở Battle/Training hoặc **SET A-D** ở Library mở bảng 20 ô gán và một ô chọn chiêu cho nút đỡ riêng. Chọn nút/hướng rồi chọn chiêu. Thay đổi lưu ngay. Mở bảng trong trận sẽ pause; đóng bảng rồi bấm Resume để tiếp tục.
- Bàn phím: A/D hoặc mũi tên để di chuyển; Space để nhảy; **J/K/L/I** dùng ô nhấn thường A/B/C/D; **Shift trái** giữ đỡ. Phím di chuyển và nút kỹ năng có tên A/D là hai nhóm điều khiển khác nhau.
- Trong Create a Move, chọn **GUARD MOVE / CREATE GUARD** để bắt đầu tạo thế đỡ. Editor có ba loại Punch/Kick/Guard. Test dùng bản nháp trong ô A nhấn thường, không thay dữ liệu đã lưu.

## Body Proportions trong Inspector

Mở `Assets/StickFighter/Content/PrototypeFighter.prefab`, chọn đối tượng gốc và component **StickmanController > Body Proportions**. Chỉnh khi dừng Play, rồi chạy lại để áp dụng cho võ sĩ mới.

| Tham số | Mặc định | Khoảng chỉnh |
| --- | ---: | ---: |
| Thigh Length | 0,64 | 0,35–0,95 |
| Shin Length | 0,64 | 0,35–0,95 |
| Torso Length | 0,83 | 0,55–1,20 |
| Upper Arm Length | 0,40 | 0,25–0,70 |
| Forearm Length | 0,37 | 0,25–0,70 |
| Head Diameter | 0,52 | 0,35–0,75 |
| Limb Width | 0,18 | 0,10–0,28 |
| Stance Width | 0,46 | 0,25–0,75 |

Đùi và cẳng chân mặc định dài hơn khoảng 25% so với 0,51 trước đây. Muốn tăng chân mà giữ phần thân, tăng Thigh Length và Shin Length.

`FighterProportions` dùng chung cho khung xương thật, hình xem trước và phép tính chi phí Guard. Khi khởi tạo, controller lấy bản sao thông số, đặt lại độ dài xương, độ dày hình vẽ, chiều cao hông và capsule; thay Inspector giữa trận không làm kích thước dò đòn lệch hình vẽ. Mỗi lần khởi chạy game, editor cũng lấy bản sao của hồ sơ prefab.

Đã bỏ hình bàn chân ngang, gót và mũi. Các điểm tì ẩn vẫn phục vụ bước đi/IK; điểm chạm đòn đá nằm ở đầu cẳng chân. Đầu gối chỉ gập theo một chiều trong khoảng 12–150 độ, hông cho phép nâng chân tới 165 độ. Khi đỡ trên mặt đất, điểm cẳng chân thấp nhất được giữ ở sàn.

Cơ chế nền vẫn là một Rigidbody2D/capsule chống xoay cùng tư thế và IK, chưa phải mô hình cơ thể khớp nối cân bằng bằng mô-men lực. Việc giữ điểm tì bằng hình học cần được quan sát trong Play Mode và trên thiết bị trước khi khẳng định cảm giác thăng bằng.

## Chạm đòn, hướng đánh và đẩy lùi

Sát thương xét trong toàn bộ thời gian thực hiện chiêu. Mỗi tick hình vẽ, đường đi từ điểm đánh trước đó tới điểm hiện tại được quét với bán kính của tay/chân; không có điều kiện phải đứng gần tâm người đối thủ. Punch tự tạo kiểm tra hai tay, Kick tự tạo kiểm tra hai đầu cẳng chân; đòn mặc định dùng bộ phận đang đánh. Mỗi chiêu chỉ gây một lần sát thương lên cùng đối thủ.

`ContactGeometry` tính thời điểm chạm đầu tiên giữa đường quét và vùng tròn/viên nang. `StickmanController.TryBodyContact` dùng đầu, hai đoạn thân, bốn đoạn tay và bốn đoạn chân theo tư thế đang vẽ để xác định vùng nhận đòn. Tay/chân được giới hạn tại bề mặt đối thủ sau khi xét đòn, giảm hiện tượng xuyên qua người. Không còn dùng gót/mũi của hình đã bỏ để gây sát thương.

Hướng đánh của người chơi giữ theo hướng đã chọn; ý định di chuyển được đọc trước khi bắt đầu đòn. Không tự quay về phía đối thủ. Phản ứng bị đánh dùng xung lực ở Rigidbody2D và tư thế recoil; lực lớn hơn tạo vận tốc đẩy lớn hơn, sau đó giảm bằng lực hãm. Khoảng đẩy thực tế còn phụ thuộc va chạm và môi trường.

## Guard và stamina

Guard là loại động tác thứ ba, không gây sát thương. Thế mặc định nâng hai tay và gập gối để tạo cảm giác cảnh giác. Trong lúc đỡ, tốc độ đi còn 40%.

| Vùng trúng đòn | Sát thương còn nhận khi đỡ |
| --- | ---: |
| Đầu | 100% |
| Thân | 30% |
| Tay | 15% |
| Chân | 40% |

Sát thương theo vùng được làm tròn lên về số nguyên và bảo đảm nhỏ hơn đòn thường với các vùng được bảo vệ. Đòn đầu nhận nguyên sát thương và ngắt thế đỡ; nếu còn giữ nút thì thử vào thế lại sau khi hết choáng, có tính phí vào thế mới. Đòn được đỡ ở thân/tay/chân giảm cả lực đẩy và giữ trạng thái Guard.

Stamina tối đa **100**. Chi phí được tính trước khi vào thế:

1. Lấy góc khớp hiện tại và tư thế mở đầu của chiêu.
2. Tính vị trí 11 điểm trên cơ thể bằng cùng độ dài xương.
3. Lấy mẫu chuyển động chiêu ở 90 Hz, cộng tổng quãng đường di chuyển của các điểm trong hệ tọa độ cơ thể, gồm đoạn từ tư thế hiện tại tới tư thế đầu.
4. Nhân với hệ số mặc định **8 stamina/đơn vị**.

Không tính quãng đường chạy của toàn võ sĩ. Giữ nguyên một tư thế không tạo thêm chi phí; đi vòng rồi trở lại vẫn làm chi phí tăng. Từ tư thế trung tính, Guard mặc định tốn khoảng **29,20 ST**; từ tư thế khác có thể khác. Editor hiển thị ước tính từ tư thế trung tính, HUD trong trận hiển thị phí thực đã trừ.

Thiếu stamina thì không vào thế. Chi phí trừ một lần khi bắt đầu, không trừ lại mỗi frame hoặc khi tiếp tục giữ nút, và không hoàn khi thả sớm. Ngoài Guard, stamina hồi **12/giây** sau một giây kể từ lúc rời Guard hoặc nhận đòn. Reset Round khôi phục 100.

Các hệ số nằm trong **PrototypeFighter > Guard and Stamina** trên prefab. Mẫu editor dùng hệ số mặc định; nếu tùy chỉnh hệ số trên prefab, số hiển thị trong trận vẫn là chi phí thực theo prefab.

## Lưu trữ: 50 động tác, 20 frame

- Tổng tối đa **50 chiêu đã lưu**, dùng chung cho Punch/Kick/Guard. Chiêu mặc định không chiếm chỗ nếu chưa lưu thành chiêu riêng.
- Tối đa **20 thời điểm tư thế trên toàn chiêu**, gồm đầu và cuối. Hợp tất cả thời điểm key của các khớp rồi đếm; không chỉ giới hạn riêng từng track.
- Editor chặn thêm frame ở 20; snapshot Test, validator, trang bị và lưu cũng kiểm tra cùng quy tắc.
- Đủ 50 vẫn cập nhật được chiêu hiện có. Lưu tên mới tạo bản sao nên cần chỗ trống.
- Tệp backup của cùng ID không được đếm hai lần; chiêu chỉ còn backup vẫn chiếm một chỗ.
- Dữ liệu cũ vượt giới hạn không bị tự xóa hoặc cắt bớt. Thư viện nạp tối đa 50 chiêu và báo còn tệp khác được giữ nguyên. Chiêu cũ quá 20 frame có cảnh báo, được mở sửa nếu nằm trong giới hạn tương thích cũ; chỉ được lưu/trang bị lại sau khi giảm về 20.
- Bản gốc lỗi hoặc không tương thích được giữ nguyên; cơ chế tệp tạm và backup của dự án vẫn được dùng.

Loadout mới lưu **20 ô + chiêu Guard riêng** theo schema 2 tại vị trí lưu hiện có. Khi đọc schema 1, A/B cũ chuyển sang ô nhấn thường A/B; các hướng và C/D nhận mặc định. Chiêu hỏng/không hợp lệ không được thực thi; thông báo và dùng chiêu dự phòng. Không di chuyển hoặc sửa tệp lưu thật của người dùng trong quá trình triển khai này.

## Mã nguồn chính

- Runtime: `FighterProportions.cs`, `SkillLoadout.cs`, `GuardRules.cs`, `ContactGeometry.cs`, các lớp `Moves`.
- Điều khiển cơ thể và contact: `Assets/Scripts/StickmanController.cs`.
- Vòng đời trận và Guard: `PrototypeFighter.cs`, `OfflineGameController.cs`.
- UI thật: `CombatControls.cs`, `SkillGestureControl.cs`, `SkillBindingsPanel.cs`, `MoveEditorController.cs`, `MoveLibraryController.cs`.
- Bản UI lần 3 vẫn được giữ riêng để tham khảo, không điều khiển trận thật.

## Kiểm tra và giới hạn xác nhận

- Biên dịch C# tĩnh ngoài Unity bằng thư viện Unity 6000.3.16f1: runtime, presentation/game và nguồn test.
- **178 kiểm tra C# ngoài Unity đạt**: phân vùng sát thương, gesture, quét chạm, độ dài xương, chi phí Guard, frame hợp nhất, ghi 50/chặn 51, cập nhật ở mức đầy, 20 ô gán, API loadout cũ, backup và bảo toàn chiêu cũ.
- Công cụ `Tools/verify_round4_rules.ps1` dùng tệp mẫu riêng trong `Temp/Round4DataCheck-*`. Nó thay Unity JsonUtility bằng bộ đọc/ghi JSON dành riêng cho công cụ; kết quả không chứng minh native Unity serialization.
- Đã thêm/cập nhật NUnit tests cho các quy tắc và vòng đời đỡ, nhưng **chưa chạy**.
- Không mở Play Mode, không chạy Unity NUnit hoặc scripted playtest trong đợt này, theo AGENTS.md. Biên dịch và phép tính ngoài Editor không chứng minh cảm giác chuyển động, tương tác uGUI, tích hợp physics hoặc hiệu năng Android.
- Kiểm tra liên kết prefab và bảo toàn các phương thức nguyên mẫu bằng công cụ đọc mã nguồn; chạy `git diff --check` trước khi bàn giao.

Các lượt test Unity được ghi trong tài liệu cũ là bằng chứng của phiên bản trước, không phải xác nhận cho thay đổi lần này.

## Sửa lỗi A–D không hiển thị

Sau phản hồi của người dùng, đã đọc scene đang mở và thông số UI thực tế: bốn nút đã tồn tại trong phiên OfflineGame, nhưng UiReviewSafeArea đổi điểm neo dưới phải của chúng thành trên trái. Ví dụ nút C có anchor (0, 1), vị trí (-185, 20), nằm ngoài vùng hiển thị. Lỗi này cũng ảnh hưởng scene UIReview dùng chung mã.

AnchorRegion giờ chỉ chuyển đổi các vùng gốc neo ở góc trên trái; giữ nguyên điểm neo đã được chỉ định cho UI lúc chạy. Bản sửa gồm 4 dòng và các trường hợp hồi quy cho A–D trên ba tỉ lệ màn hình, nút giữa dưới và việc áp dụng layout hai lần. Nguồn game/runtime/test biên dịch tĩnh thành công; các NUnit mới chưa được chạy.

Đã chỉnh lại 14 RectTransform trong Battle/Training của phiên game người dùng đang mở và chụp UI sau khi làm mới phần vẽ. Không khởi chạy Play Mode mới, không chạy Test Runner, không thực hiện thao tác chiến đấu hoặc tự bấm Resume. Ảnh này xác nhận vị trí hiển thị hiện tại, không chứng minh hành vi chiến đấu.

- [Trước khi sửa](../../output/button-visibility/button-visibility-before.png)
- [Sau khi sửa](../../output/button-visibility/button-visibility-after-ui.png)

Phiên hiện tại vẫn đang ở bảng Pause; người dùng bấm Resume để tiếp tục. Các lần chạy mới dùng bản sửa layout đã lưu trong mã nguồn.
