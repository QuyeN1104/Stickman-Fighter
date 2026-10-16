# 07 — Technical Design Document

Trạng thái: kiến trúc đề xuất, chưa triển khai. Môi trường quan sát: Unity 6000.3.16f1; Input System 1.19.0; uGUI 2.0.0; Test Framework 1.6.0. Không thêm SDK chỉ để dự phòng.

## 1. Mục tiêu và giới hạn

Tách input, skill evaluation, motor, combat và presentation để tuning một phần không kéo theo sửa toàn bộ. Giữ dữ liệu và luật toán có thể test ngoài scene. Không cam kết Physics2D deterministic xuyên thiết bị; command log hỗ trợ chẩn đoán, chưa là replay xác thực.

MVP 1 không tạo service layer cho store/cloud/rank, DI container, ECS, event bus toàn cục hoặc generic state-machine framework. Khả năng mở rộng được bảo vệ bằng ranh giới đang có nhu cầu thật.

## 2. Luồng phụ thuộc

```mermaid
flowchart TD
  Touch[Touch / Keyboard / Dummy] --> Commands[Input commands]
  Commands --> Fighter[Fighter runtime and state]
  SkillData[Validated skill data] --> Runner[SkillRunner / Evaluator]
  Fighter --> Runner
  Runner --> Pose[Pose targets]
  Fighter --> Move[Movement and Balance]
  Pose --> Motor[JointActuators]
  Move --> Physics[Rigidbody2D and Joints]
  Motor --> Physics
  Physics --> Contacts[Contact buffer]
  Contacts --> Resolve[CombatResolver and HitRegistry]
  Resolve --> Fighter
  Resolve --> Feedback[UI / Audio / VFX]
```

UI gửi yêu cầu, runtime trả result/snapshot hiển thị. UI không gọi TakeDamage trên đối thủ. VFX không quyết định va chạm. Save không serialize Rigidbody. Không để CombatResolver tham chiếu canvas, audio source hoặc SDK dịch vụ.

## 3. Cấu trúc tối thiểu khi triển khai

```text
Assets/_Project/
  Runtime/
    Input/       # touch, keyboard -> command
    Character/   # rig, body part, movement, balance, actuator
    Skills/      # model, validator, evaluator, runner
    Combat/      # contact, hit registry, resolver, resources, state
    Session/     # lab setup, pause, reset, dummy
    Presentation/# UI, camera, audio, VFX
  Content/       # rig prefab, skill assets, tuning, effects
  Scenes/        # CombatLab; Boot khi có nhu cầu
  Tests/         # EditMode rules; PlayMode integration
  Editor/        # authoring utilities nếu thực sự cần
```

Đây là đích tổ chức, không cần tạo thư mục trống/classes giả. Khi triển khai đưa thử nghiệm `KeyboardCube` ra khỏi scene game; không sửa cơ chế Transform của nó rồi dùng làm motor fighter. Không xóa thử nghiệm khi chưa kiểm tra reference scene.

Bắt đầu một runtime assembly và một test assembly nếu cần. Chỉ tách pure rules hoặc UI thành assembly khi có lợi cho compile/test; không tạo 4 assembly rỗng theo sơ đồ.

## 4. Trách nhiệm module

| Thành phần | Sở hữu | Không sở hữu |
|---|---|---|
| LabSession | Spawn, pause/resume, reset toàn phiên, dummy mode | Damage formula |
| InputRouter / GestureResolver | Pointer lifecycle, binding, commands | Chạy joint motor |
| FighterRuntime | State, resources, runner coordination | Menu hoặc commerce |
| FighterRig / BodyPart | Body/joint IDs, references, facing adapter | Skill timing |
| Movement / Balance | Root force, gait targets, grounded, recovery | HP |
| SkillValidator / Evaluator | Dữ liệu hợp lệ, sample angles/windows | Rigidbody mutation |
| SkillRunner | Instance, time, start/stop/windows | I/O file |
| PoseController / JointActuator | Arbitration targets và motor cap | Damage |
| ContactCollector | Chuẩn hóa candidates, velocities trước solve | Trừ HP |
| CombatResolver / HitRegistry | Kết quả hit/block/trade/state transition | VFX trực tiếp |
| Presentation | Đọc snapshot/result, camera, UI/audio/effect | Authority |

Không bắt buộc mỗi hàng là một class ngay từ đầu; phần nhỏ gắn kết có thể cùng file. Không dồn trách nhiệm không liên quan vào một PlayerController lớn.

## 5. Contracts đang cần thật

Command nhỏ chứa fighterId, sequence, sampleTick, MoveX/CrouchHeld và các intent edge như JumpPressed/StartSkill/StopGuard. Input device timestamp dùng đo latency; simulation tick dùng ordering. Không dùng timestamp client tương lai làm authority online.

Skill definition bất biến trong một lần chạy; runtime instance chứa instanceId, elapsed, facing, windows và reason stop. Resource snapshot chứa HP, stamina, state và skill/time để UI đọc.

HitResult chứa tick, attacker/defender IDs, skill instance, part, contact point, outcome Hit/Block/GuardBreak, damage, stamina drain và reaction. Result là dữ liệu để presentation lựa chọn hiệu ứng; không chứa prefab hoặc AudioSource.

Định nghĩa chỉ thêm field khi module tiêu thụ cần. Không serialize nguyên MonoBehaviour qua network.

## 6. Vòng lặp và clock

Update/EventSystem thu input và hiển thị. FixedUpdate xử lý simulation. MVP dùng Unity auto physics; bộ điều phối ở đầu fixed step hoàn tất batch contact của bước trước, sau đó update state/commands/targets/forces cho bước tới. Physics chạy và callbacks gom batch mới. Tất cả fighters được orchestration cùng session để tránh order theo MonoBehaviour.

Phải ghi mapping tick cho active window và candidate; không kiểm contact cũ với window mới đã tiến sang recovery. Candidate giữ window/instance đã active tại bước nó được sinh. Nếu fighter despawn/reset trước resolve thì discard candidate theo session generation.

Clock simulation = fixed dt cho skills/stamina/stagger. UI flash/camera presentation dùng real/unscaled time khi phù hợp. Pause offline do session điều khiển simulation và input lifecycle; overlay vẫn tương tác. Nếu dùng timeScale=0 cho pause, lưu/khôi phục giá trị trước và không dùng cùng biến cho hit accent.

Sau mất focus: release mọi pointer, clear command buffer, pause offline; resume thủ công không replay touch cũ. Hit accent MVP 1 không thay clock (03).

## 7. Arbitration target

Mỗi tick đúng một target cuối cho mỗi joint. Track vắng không ghi target: tạo fallback gait/crouch/idle trước, overlay các góc tương đối từ skill, rồi tổng hợp từ pelvis qua hierarchy. Rig v2: sau khi tổng hợp world pose, `CombatLocomotion` tính target hip/knee/ankle cho các chân không do skill sở hữu; chân combat giữ track và ankle đi theo shin. Planner chỉ xuất target góc và lực foot đề xuất có cap; `CombatFighter` áp lực và motor ở actuator hiện có. `CombatBalance` đọc COM/vận tốc có trọng số khối lượng và vùng đỡ từ contact thật trước khi lập bước; planner không tự gọi AddForce. Tiếp đất có kiểm contact/vận tốc/sai lệch và khoảng chuyển tải, không hoàn tất chỉ theo timer. Ưu tiên: KO/Downed drive off → stagger/recovery pose → skill tracks → crouch/gait → idle. Balance torque là hỗ trợ riêng có cap/state multiplier; tránh hai controller cùng ghi joint motor và ghi đè lẫn nhau.

Skill không có track chân thì lấy gait/stance theo policy cho phép movement. Foot plant M1 là lực ngang hữu hạn cho chân trụ, không phải lệnh khóa chân từ skill. MVP jab cho MoveX 50%; heavy/low-kick khóa horizontal drive trong active; guard cho 40%. Không khóa velocity hiện có, chỉ giảm drive.

## 8. Authoring và cấu hình

Content do dev: rig prefab/definition, Normal archetype, CombatTuning, skills, feedback profile. Dùng ScriptableObject khi thuận tiện cho Inspector, nhưng runtime HP/stamina/skill elapsed luôn ở instance. Một tuning version gắn trong report để tái lập.

Rendering dùng pipeline hiện có sau khi kiểm scene/project; không chuyển URP chỉ vì tên phiên bản. Không thêm post-processing trong MVP. UI MVP dùng uGUI đã cài, một EventSystem với InputSystemUIInputModule khi triển khai; không trộn UI Toolkit và uGUI cho một màn thử.

## 9. Ranh giới mở rộng và bài chứng minh

| Nhu cầu tương lai | Chuẩn bị trong MVP 1 | Hoãn |
|---|---|---|
| Editor | Data model + validator + evaluator dùng chung | Timeline UI, undo, file save |
| Thêm skill | Content ID, target tracks; không switch theo tên | Hàng chục built-in |
| AI | Dummy phát command cùng contract | Decision tree phức tạp |
| Network | Command và result không dính UI | Netcode, transport, prediction, server |
| Morphology | Joint/part ID, rigVersion, tuning asset | Slider, retarget đầy đủ |
| Persistence | DTO thuần, schemaVersion | Repository abstraction trước khi có I/O |
| Cosmetics | Visual child không đổi collider | Store, entitlement, CDN |

Bài chứng minh MVP: thêm jab-variant bằng data; thay input player bằng scripted source; đổi tuning damage/torque trong content. Không được sửa JointActuator/CombatResolver để nhận tên skill mới. Không khẳng định online sẽ chỉ cần “cắm adapter”; authority/snapshot/prediction vẫn là công việc lớn.

## 10. Hiệu năng và quản lý đời sống

Không ghi log mỗi contact trong release. Buffer contacts/commands có giới hạn theo mỗi tick, đo overflow; nếu overflow trong lab thì báo fail thử nghiệm thay vì lẳng lặng mất hit. Kích thước chọn từ profiling, chưa hardcode hàng nghìn phần tử.

Tránh allocation mỗi tick ở evaluator/resolver; cache references rig, không Find/GetComponent trong vòng contact nóng. Pool VFX chỉ khi profiler cho thấy instantiate gây spike. Unsubscribe callbacks, dọn registry/pointers khi scene đóng hoặc reset. Không tối ưu toán nhỏ trước khi giải quyết solver cost.

## 11. Build và kiểm chứng

Pin Editor theo ProjectVersion, commit manifest/lock/settings khi thay môi trường có chủ đích. Chưa upgrade packages trong task tài liệu. Mỗi milestone gameplay tạo APK chạy thật; Development Build/Profiler cho chẩn đoán, non-development build cho số liệu nghiệm thu. Không suy ra số liệu thiết bị từ Editor Play Mode.

Test thuần: evaluator, validator, gesture, damage, registry, stamina math. Test PlayMode: runtime window lifecycle, reset và trade. Test thiết bị: latency, multi-touch, nhiệt, CCD và UI safe area. Ma trận chi tiết ở 13.
