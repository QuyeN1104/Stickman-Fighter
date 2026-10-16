# Combat Lab v2 — Kiểm chứng bổ sung

Ngày 16/10/2026. Phạm vi: bản desktop semi-physical để thử combat; các cổng mobile và playtest người dùng trong tài liệu 13 vẫn là yêu cầu chưa được chứng minh.

## Sửa lỗi và kết quả chức năng

Đã tái hiện lỗi nhận thêm hit làm ngắn thời gian choáng: guard break còn 0,5 s nhưng hit sau ghi đè bằng 0,25 s. Runtime hiện lấy `max(thời gian còn lại, thời gian hit mới)`, không cộng toàn bộ và không làm hồi phục sớm. Reset cũng xóa danh sách joint đang tính effort của bước cũ.

Toàn bộ suite `StickCombat.Tests`: **18/18 pass**, 0 fail/skip. Trong đó có 13 test luật/toán và 5 bài tích hợp vào Play mode.

Các bài mới kiểm tra:

- Giữ thời gian choáng còn lại; hit nhẹ không ngắt skill; hit mạnh ngắt và đóng cửa sổ damage; không tiếp tục thu effort của phần chưa thực hiện.
- Hai KO cùng batch vẫn là double KO. Candidate vào đầu mạnh hơn không bỏ qua guard hợp lệ, bất kể thứ tự gửi candidate. Guard thiếu stamina bị phá thế, không tự chuyển thành ngã.
- 50 lần reset giữa skill/guard và input chờ: tọa độ, vận tốc, tài nguyên và lệnh được làm sạch.

Trade/guard-order dùng candidate tổng hợp để cô lập luật giải quyết batch. Các test trong `CombatPhysicsTests` kiểm tra contact thực, chuyển động và phục hồi vật lý. Không dùng test candidate tổng hợp để kết luận trajectory hoặc collision detection đã đúng.

## Build và nguồn

Release Linux: `build_8b2aa2efb575` — Succeeded, 0 errors. Development để profiling: `build_bd644c597215` — Succeeded, 0 errors. Hai build dùng cùng mã runtime; hash từng file lưu trong [bằng chứng tổng hợp](mvp1-v2-results.json).

Build release hiện ở `Builds/CombatLab/`; bản Development riêng ở `Builds/CombatLabProfile/`. Không phân phối thư mục BurstDebugInformation_DoNotShip.

## Giới hạn bằng chứng

Các số CPU của Development không thay thế frame-presentation của release hoặc benchmark Android. Test bằng chuột/bàn phím không chứng minh multi-touch vật lý. Chưa có điện thoại kết nối, chưa có bài đo touch-to-motion bằng camera tốc độ cao hoặc playtest 5 người.
