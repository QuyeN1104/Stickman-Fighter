# 08 — Data, Validation & Persistence

Trạng thái: contract v0.1 đề xuất. Combat Lab hiện dùng ScriptableObject CombatSkill cho runtime, chưa có import/export JSON. Schema JSON dưới đây là contract dự kiến cho MVP 2; lưu custom và migration thực bắt đầu khi triển khai giai đoạn đó. Không coi ví dụ JSON là file có thể load trong bản hiện tại.

## 1. Ba miền dữ liệu

| Miền | Ví dụ | Quyền sửa / lưu |
|---|---|---|
| Developer content | Rig, tuning, template, built-in skills, cosmetics | Asset trong project; runtime chỉ đọc |
| Player local | Settings, draft skill, loadout, body preset | DTO + JSON trong vùng persistent của app |
| Authoritative backend | Ownership, publication, rating, verified result | Server quyết định; local chỉ cache |

Không sửa ScriptableObject dùng chung để lưu HP, ownership hay tiến trình của một người. ID content ổn định, không lưu asset path hoặc Unity instance ID.

## 2. Skill schema v1

Wire format dùng **số enum đã khóa** để phù hợp JsonUtility; giao diện hiển thị tên từ bảng mapping. Đây là lựa chọn khác ví dụ enum string trong PDF. Không giả định JsonUtility tự chuyển string enum. Tham khảo giới hạn field/structured JSON trong [Unity JSON Serialization](https://docs.unity3d.com/6000.3/Documentation/Manual/json-serialization.html).

| Field | Kiểu | Ý nghĩa / validation |
|---|---|---|
| schemaVersion | int | 1; version lớn hơn runtime hiểu → từ chối |
| skillId | string | ASCII ID stable, ≤64 ký tự, không là file path |
| rigId / rigVersion | string / int | humanoid-v1 / 2 theo content catalog của rig có ankle |
| templateId | string | punch-basic / kick-basic / guard-high; whitelist engine |
| name | string | 1–48 ký tự hiển thị, không control chars |
| duration | float | 0,20–3,00 s với đòn hữu hạn |
| jointTracks | array | Mỗi joint tối đa 1 track |
| jointTracks[].joint | int | ID trong rig catalog |
| jointTracks[].keys | array | Time tăng, finite, angle trong limits |
| keys[].time / angleDeg | float / float | Simulation seconds / anatomical degrees |
| keys[].interpolation | int | 0 Hold, 1 Linear, 2 Smooth |
| windows | array | kind, windowId, start, end, partIds |

Joint IDs cố định: 0 Neck, 1 Waist, 2 LeftShoulder, 3 LeftElbow, 4 RightShoulder, 5 RightElbow, 6 LeftHip, 7 LeftKnee, 8 RightHip, 9 RightKnee; rig v2 nối thêm 10 LeftAnkle, 11 RightAnkle. Part IDs: 0 Head, 1 Torso, 2 Pelvis, 3 LeftUpperArm, 4 LeftForearm, 5 RightUpperArm, 6 RightForearm, 7 LeftThigh, 8 LeftShin, 9 RightThigh, 10 RightShin; rig v2 nối thêm 11 LeftFoot, 12 RightFoot. Runtime M1 chưa cho author ankle track: foot do locomotion/skill adapter điều khiển; validator giữ whitelist part 0–10 trừ pelvis. Không đổi thứ tự enum khi thêm phần mới. Rig v1/v2 có hình học và chiều gập gối khác nhau: migration leg tracks phải calibration, không chỉ sửa số version. LowKick built-in đã được cập nhật cho rig v2; JSON migration vẫn thuộc MVP 2.

Window kind: 0 Damage, 1 Guard, 2 Cancel. Cancel không dùng partIds; policy next skill lấy từ template catalog. Guard hold là runtime policy từ template, duration chỉ mô tả đoạn vào pose; không loop toàn bộ startup.

## 3. Ví dụ payload

Ví dụ tối thiểu minh họa định dạng, **không phải nội dung skill đã calibration**. Track vắng lấy stance. Thời gian cửa sổ cần được compile theo template trước khi dùng UGC.

```json
{
  "schemaVersion": 1,
  "skillId": "jab-example-v1",
  "rigId": "humanoid-v1",
  "rigVersion": 2,
  "templateId": "punch-basic",
  "name": "Jab example",
  "duration": 0.42,
  "jointTracks": [
    {
      "joint": 4,
      "keys": [
        { "time": 0.0, "angleDeg": 20.0, "interpolation": 2 },
        { "time": 0.11, "angleDeg": -15.0, "interpolation": 1 },
        { "time": 0.22, "angleDeg": -90.0, "interpolation": 2 },
        { "time": 0.42, "angleDeg": 20.0, "interpolation": 2 }
      ]
    }
  ],
  "windows": [
    { "kind": 0, "windowId": 0, "start": 0.11, "end": 0.22, "partIds": [6] },
    { "kind": 2, "windowId": 1, "start": 0.30, "end": 0.42, "partIds": [] }
  ]
}
```

## 4. Validator và compile

Thứ tự: giới hạn bytes trước parse → parse DTO → kiểm field bắt buộc/version → rig/template → keys/windows → compile policy tin cậy → runtime immutable. Built-in cũng phải qua validator khi author/import; lỗi content làm fail build/test hoặc không cho start skill, không crash giữa trận.

Baseline giới hạn: file ≤256 KiB; tối đa 10 tracks, 64 keys/track và 512 keys tổng; tối đa 32 windows; duration trong khoảng; finite cho mọi float; không key time âm hoặc vượt duration; không joint trùng hoặc key trùng thời gian. Không tự sort/sửa file nhập rồi che lỗi; editor có thể sort trước save vì đó là hành vi đã hiển thị.

Window start < end, nằm trong duration, ID duy nhất; duration window ≥2 fixed ticks; part đúng whitelist template; không overlap damage windows trên cùng part nếu template không cho multi-hit. Không cho user nạp torque, damage, stamina multiplier, poise, arbitrary class/script/prefab path.

DTO parse bỏ qua unknown fields có thể hợp lệ về mặt JsonUtility nhưng **không được cấp quyền gameplay**: runtime chỉ compile các field đã biết, policy luôn lấy catalog. Khi import/publication sau này cần schema parser/validator nghiêm ngặt hơn nếu muốn từ chối unknown fields; không tuyên bố JsonUtility làm việc đó.

Lỗi trả code + path (`jointTracks[0].keys[2].time`) + thông báo người dùng. Không chỉ trả bool khiến UI không biết sửa ở đâu.

## 5. Loadout, profile và settings

Loadout v1: schemaVersion, loadoutId, rigId/rigVersion, bodyPresetId, bindings[{buttonId, gestureId, skillId}]. Gesture IDs cố định: 0 Tap, 1 Up, 2 Right, 3 Down, 4 Left. Một cặp button/gesture không được trùng. Binding tới skill mất hoặc không tương thích được đánh invalid, không tự ghi đè save gốc.

Settings v1: schemaVersion, masterVolume, sfxVolume, musicVolume, shakeEnabled, hapticsEnabled; clamp volume [0,1]. Tùy chỉnh vị trí UI thêm khi thực sự triển khai, không nhét vào contract chưa dùng.

Profile local chỉ có display name, selected preset, selected loadout và tutorial progress. Không là nguồn sự thật cho belt, currency trả tiền hoặc quyền sở hữu.

## 6. Layout file MVP 2

```text
persistentDataPath/
  settings.json
  profile.json
  skills/<safe-skill-id>.json
  loadouts/<safe-loadout-id>.json
  backups/...
```

ID chỉ chứa `[a-zA-Z0-9_-]`; không dùng name làm filename, không cho `../`, separator hay absolute path. Import là sao chép dữ liệu vào sandbox với ID nội bộ hợp lệ, không tải/execute remote code. `persistentDataPath` là thiết kế sử dụng vùng app; đường dẫn thực cần kiểm trên platform khi triển khai.

## 7. Ghi file không mất dữ liệu

MVP 2: serialize và validate trước → ghi file tạm cùng thư mục → đóng/flush → replace/rename theo khả năng platform → giữ backup bản hợp lệ gần nhất. Không xóa bản cũ trước khi ghi xong. Tính atomic của thao tác replace cần test trên thiết bị; không hứa crash-proof ở mọi filesystem.

Lỗi đầy bộ nhớ/quyền/JSON: giữ dirty draft trong RAM, báo “Chưa lưu được”, cho Retry/Save As. Load file hỏng: giữ file để khôi phục/chẩn đoán, thử backup, báo người dùng; không ghi file mặc định đè lên. Xóa skill có xác nhận và liệt kê loadout bị ảnh hưởng; không xóa built-in.

MVP 1 chưa có save custom: reset/restart lab dùng lại assets chuẩn; UI không có nút Save giả.

## 8. Version và migration

schemaVersion = hình dạng dữ liệu; rigVersion = tập joint/limits và mapping; skill revision = lần sửa nội dung; tuningVersion = luật engine. Không gộp tất cả thành một số version.

Chỉ viết migrator khi có v2 thật. Migration tạo copy, giữ backup, validate kết quả; fail giữ nguyên nguồn. File version mới hơn runtime báo không hỗ trợ và không downgrade bằng cách bỏ field. Thêm field tùy chọn chỉ tương thích nếu default giữ semantics cũ.

## 9. Publication và dữ liệu online sau này

Published skill tách metadata (publicationId, authorId, title, revision, hash, moderation status) khỏi payload immutable. Hash tạo từ canonical representation đã định nghĩa, không hash JSON tùy whitespace hoặc thứ tự field rồi cho là content identity. Match pin revision/hash, rigVersion và tuningVersion.

Backend validate lại, kiểm ownership và transaction; client cache không chứng minh đã mua. Không có secret backend trong APK. Ranh giới này là yêu cầu kiến trúc dài hạn, không có backend được triển khai trong MVP 1.
