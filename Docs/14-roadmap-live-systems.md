# 14 — Roadmap, Online & Live Systems

Trạng thái: thiết kế hướng phát triển; chưa có dịch vụ được chọn hay tích hợp. Chỉ lập lịch giai đoạn sau khi qua cổng trước. Không dùng roadmap làm cam kết ngày phát hành.

## 1. Các giai đoạn và cổng

| Giai đoạn | Mục tiêu / scope | Điều kiện vào | Điều kiện ra |
|---|---|---|---|
| MVP 1 — Feel Lab | Rig, input, 4 skills, combat, dummy, đo thiết bị | Môi trường và máy thử | Toàn bộ M1-* qua QA |
| MVP 2 — Create & Keep | Runtime editor, undo, template, save/load, library/loadout; 8 built-in mẫu | Core local ổn, schema có baseline | Người mới tạo/lưu/tải/gán skill; dữ liệu lỗi không phá app |
| Local vertical slice | 2–3 body presets, AI đơn giản, luật rounds, onboarding, feedback hoàn thiện | Editor flow dùng được | Trận local trọn vẹn, body trade-offs được thử, regression giữ được |
| Casual online | Host-authoritative, transport/relay nếu phù hợp, lobby, snapshots, reconnect/leave | Commands/state stable, local profiling đạt | Chơi mạng có latency/loss simulation, kết quả casual rõ giới hạn |
| UGC sharing | Publish, immutable revision, validation server, moderation/report/block | Editor và backend identity đáng tin | Tải/kiểm/revoke content an toàn, quy trình moderation vận hành được |
| Commerce | Cosmetic inventory, ownership, store validation, giao dịch idempotent | Backend và entitlement sẵn | Pending/retry/restore/refund hoạt động đúng, không cấp trùng |
| Competitive | Trusted match authority, verified result, rating/belt/tournament | Networking và integrity đủ bằng chứng | Kết quả không dựa host tự khai; có xử lý disconnect/tranh chấp |

UGC trả tiền có thêm phụ thuộc commerce và moderation; không phát hành marketplace bán skill trước hai phần này.

## 2. MVP 2: phạm vi tiếp theo

Editor 06 và màn S06–S11; JSON local có validate/backup; built-in làm templates; pose vs physics preview; dirty/undo/save/load; loadout; thử sửa một đòn rồi dùng trong Lab. Không bắt buộc online để chia sẻ nội bộ bằng file sandbox kiểm tra được.

Pass: ít nhất 4/5 tester tạo được biến thể skill từ mẫu, save, đóng app, mở lại, load và equip; file hỏng/mới version/trái rig không mất dữ liệu cũ; custom không thể khai damage/torque/stamina. Lúc này mới thêm repository boundary có I/O thật; chưa cần cloud implementation.

## 3. Mô hình online casual

Client gửi command có sequence/tick. Host mô phỏng toàn bộ physics và combat; gửi snapshot root, angles/velocities cần thiết, state/skill time và tài nguyên theo tần suất cố định đã benchmark. Client render interpolation, không gửi Transform mỗi render frame rồi coi là authority.

Hai bên thống nhất rig/content/tuning version trước Ready. Payload custom validate trước match và pin revision/hash. Host vẫn có thể gian lận vì kiểm soát process; casual không cấp belt/rank có giá trị. Relay nếu được chọn chỉ là đường truyền trung gian, không xác minh kết quả.

Trước tích hợp chọn SDK theo tài liệu hiện hành và test compatibility đúng Unity patch. Không khóa vào số version Netcode/giá/free allowance trong PDF. Không hứa mạng không chi phí chỉ vì không chạy dedicated server.

## 4. Bài thử mạng cần có

Thử RTT 50/100/200 ms, jitter và loss 1–5%, disconnect host/client, out-of-order/duplicate commands, stale snapshot, version mismatch và custom payload quá giới hạn. Đo bandwidth mỗi trận, input latency, correction và cảm giác; chỉ chọn snapshot/prediction sau khi có số liệu.

Không giả định replay command local cho kết quả bit-exact xuyên máy. Prediction/reconciliation hoặc rollback Physics2D là dự án riêng, cần state capture/restore đủ bodies/joints và đo divergence. Không làm rollback chỉ bằng lưu root Transform.

Casual đầu không host migration: host rời hủy trận, client rời báo disconnect. Timeout/reconnect đề xuất thử 10 s; mất mạng không tự ghi thắng/rank. Online không cho Pause dừng simulation; menu chỉ tách input cục bộ hoặc đánh dấu không hoạt động theo luật.

## 5. UGC và publication

Draft local → client validate → upload request → backend validate schema/rig/template/bounds → sandbox kiểm exploit nếu cần → moderation metadata → Published immutable revision. Mỗi bản publish gắn author, version, content hash và trạng thái Draft/PendingReview/Published/Hidden/Removed.

Tên/mô tả/thumbnail cũng là UGC cần report/block và quy trình xử lý. Không nạp script, URL asset hoặc prefab theo payload kỹ năng. Hash chứng minh identity payload, không tự chứng minh payload an toàn hoặc tác giả sở hữu.

Chính sách retention đề xuất: hidden/removed không hiện trong tìm kiếm và không cấp mới; cached skill bị revoke khỏi trận online khi backend chỉ định; match record giữ metadata/hash để giải thích lịch sử. Replay cũ chỉ chạy nếu có content/tuning tương thích, chưa cam kết phát mọi replay qua mọi update. Quyền dùng offline sau gỡ cần quyết định sản phẩm trước commerce.

## 6. Marketplace và giao dịch

Tách definition, ownership và equipped. Request acquire/purchase có transaction/idempotency key; backend kiểm balance/entitlement, cập nhật nguyên tử theo khả năng datastore, trả receipt/result. Retry không mua hai lần. Pending không coi đã sở hữu. Client không tự gửi “đã mua” rồi được cấp quyền.

Version phát hành không ghi đè payload cũ; policy người mua nhận update mới hay giữ bản cũ phải rõ trước bán. Không quảng cáo skill gây nhiều damage bảo đảm; damage phụ thuộc cơ thể/contact/tuning. Trước marketplace trả tiền phải đánh giá nguy cơ pay-to-win và luật competitive về skills hợp lệ.

Dịch vụ cloud/provider chưa chọn. Core không tham chiếu SDK để có thể thay adapter khi quyết định triển khai. Việc nào cần backend thực phải có threat model và kiểm thử trust boundary cụ thể ở giai đoạn đó.

## 7. Cosmetic, vũ khí và armor

Skin/tóc/hiệu ứng thuần visual không đổi mass/collider/torque. Inventory chứa stable IDs; entitlement là trạng thái authoritative, equipped là lựa chọn người dùng. Remote content chỉ thêm khi số lượng asset và tốc độ cập nhật chứng minh cần CDN/catalog.

Vũ khí/giáp tác động gameplay cần definition riêng cho mass, collider, attachment, durability nếu có, cùng validation/tuning và queue/rules riêng. Không nhét chúng vào cosmetic rồi vô tình thay combat. Chưa chốt durability hoặc hệ nâng cấp; không nằm backlog M1/M2.

## 8. Ads và IAP

Ưu tiên cosmetic tự chọn. Không banner trên trận hoặc canvas editor. Nếu triển khai ads chỉ đặt ở khu vực menu/result phù hợp; không ép ad để reset/luyện. Store price/currency do store trả, không hardcode trong UI. Receipt/entitlement cần xác minh theo platform và chính sách tại thời điểm triển khai; có pending, restore, refund/revoke và retry.

Chưa chọn SDK ads, provider IAP, mức giá, giới hạn miễn phí, phí marketplace hoặc loại tiền. Đây là quyết định sản phẩm tương lai, không là phần đã xác minh trong tài liệu này.

## 9. Rank, belt và tournament

Trusted match authority xuất verified MatchResult → rating service → tier/belt/leaderboard. Không cho host casual hoặc local profile quyết định cộng rank. Match result cần matchId, players, content/tuning version, outcome và chữ ký/xác thực theo backend được chọn; xử lý lặp một lần.

Chưa chốt Elo/Glicko, số màu đai, mùa hay bracket. Trước triển khai phải khóa placement, tie, disconnect, abandon, anti-smurf và appeal rules. Tournament cần check-in, eligibility, lịch, timeout, xử lý no-show và quyết định trọng tài. Bảng xếp hạng đơn thuần không giải quyết trust của đầu vào.

## 10. Vận hành và nâng cấp

Mỗi update core có tuningVersion và regression fixture. Feature mới không tự thay kết quả trận đang chạy: pin phiên bản cho session. Remote config có giới hạn và rollback, không cho thay torque/damage giữa round tùy người chơi.

Theo dõi crash, input errors, network loss, transaction failures và moderation queue khi có các hệ đó. Tối thiểu hóa dữ liệu người dùng, có chính sách lưu/xóa phù hợp trước phát hành. Chính sách store, luật và giá dịch vụ cần kiểm tra chính thức khi chọn; tài liệu này không thay việc xác minh đó.
