# Kế Hoạch Phát Triển & Sửa Lỗi Chi Tiết — Stick Fighter (P0 → P3)

Tài liệu này tổng hợp lộ trình hoàn thiện sản phẩm theo thứ tự ưu tiên từ sửa lỗi cốt lõi (**P0**), hoàn thiện tính năng Single-Player (**P1**), phát triển hệ thống Đa người dùng (**P2**), đến tối ưu phát hành Android (**P3**).

---

## 0. Nền Tảng Hiện Có (Đã Hoàn Thành & Commit `c61a6b7`)

- **Core Gameplay**: Di chuyển, nhảy, đòn đánh (A–C × 5 cử chỉ), Guard đa hướng (D), Move Editor (`SimpleEditor`), Training, VS Computer.
- **Economy & Progression**:
  - `CurrencyWallet` (`economy-v1.json`) — đơn vị tiền tệ duy nhất **Coins**.
  - `MatchHistoryDatabase` (`match-history-v1.json`) — lưu lịch sử trận đấu (atomic write + `.bak`).
  - `AchievementManager` (`achievements-v1.json`) — 8 thành tích thuộc 3 nhóm `Combat`, `Creation`, `Training`.
  - `ShopManager` (`inventory-v1.json`) — 11 vật phẩm thuộc 3 nhóm `Skins`, `Accessories`, `Move Packs`.
- **Production Assets & UI**:
  - 13 sprite chuẩn RGBA (`128×128` và `256×256`), 8 frame đồng xu xoay 360°, `UiSpriteAnimator`, `UiIdleMotion`.
  - Toàn bộ 20 màn hình UI đã dọn chữ mẫu, sửa lỗi kẹt Back-stack overlay và chuẩn hóa Toast thông báo nổi góc trên giữa.

---

## 1. Mức Ưu Tiên P0 — Sửa Lỗi Tồn Đọng & Kiểm Thử End-to-End (**[x] ĐÃ HOÀN THÀNH**)

### [x] P0.1 — Đếm Combo & Guard Blocks Thực Tế Cho Match History & Achievements
- **Vấn đề hiện tại**: Trong `Assets/StickFighter/Presentation/OfflineGameController.cs` (hàm `FinishKnockout()`), giá trị `maxCombo` và `guardBlocks` đang truyền cứng tạm thời là `3` và `0`. Điều này khiến lịch sử trận đấu chưa phản ánh đúng kỹ năng người chơi và thành tích `IRON WALL` (đỡ 20 đòn) chưa tự tăng tiến độ.
- **Tệp liên quan**:
  - `Assets/StickFighter/Presentation/CombatExchange.cs` / `PrototypeFighter.cs`
  - `Assets/StickFighter/Presentation/OfflineGameController.cs`
- **Giải pháp kỹ thuật**:
  1. Thêm bộ đếm theo trận trong `OfflineGameController`: `matchMaxCombo`, `matchCurrentCombo`, `matchGuardBlocks`, `matchDamageDealt` (reset về `0` trong `StartMatch()` và `ResetMatch()`).
  2. Lắng nghe sự kiện va chạm/đỡ đòn từ `exchange.ContactResolved` và `opponent.Damaged` / `player.Damaged`:
     - Khi người chơi đánh trúng đối thủ (không bị đỡ): tăng `matchCurrentCombo`, cập nhật `matchMaxCombo = Mathf.Max(matchMaxCombo, matchCurrentCombo)`, cộng dồn `matchDamageDealt`.
     - Khi người chơi bị trúng đòn hoặc hết cửa sổ combo (`> 1.5s` không nối đòn): reset `matchCurrentCombo = 0`.
     - Khi người chơi đỡ đòn thành công (`player` đang giữ Guard và chặn sát thương): tăng `matchGuardBlocks++`.
  3. Truyền đúng `matchMaxCombo`, `matchDamageDealt`, `matchGuardBlocks` vào `new MatchRecord(...)` và `achievementManager.OnMatchFinished(...)`.
- **Tiêu chí nghiệm thu**:
  - Đấu 1 trận trong Play Mode, đỡ đòn thành công ít nhất 2 lần và đánh combo 3 đòn → `match-history-v1.json` ghi nhận đúng `maxCombo` và `guardBlocks`; tiến độ `IRON WALL` tăng từ `0/20` lên `2/20`.

### [x] P0.2 — Cân Chỉnh Tỉ Lệ, Vị Trí & Hướng Lật Phụ Kiện Trên Rig Võ Sĩ
- **Vấn đề hiện tại**: `PrototypeFighter.EquipAccessory(accessoryId, sprite)` đã gắn được sprite lên `Neck`, `LeftElbow`/`RightElbow`, `Waist`, nhưng chưa được kiểm nghiệm trực quan ở góc camera trận đấu (`orthographicSize = 1.95`) và chưa xử lý offset khi võ sĩ quay trái/phải.
- **Tệp liên quan**:
  - `Assets/StickFighter/Presentation/PrototypeFighter.cs`
- **Giải pháp kỹ thuật**:
  1. Chạy `Battle` / `Training` với lần lượt 3 phụ kiện (`acc_headband`, `acc_gloves`, `acc_belt`).
  2. Chuẩn hóa `localPosition`, `scale`, `sortingOrder` cho từng khớp xương sao cho băng trán khớp đầu, găng tay ôm đúng đầu nắm đấm ở hai cánh tay, và đai vô địch nằm ngang eo.
  3. Kiểm tra khi `StickmanController.FaceHosted(...)` lật `visual.localScale.x`, đảm bảo các `SpriteRenderer` phụ kiện con tự lật tự nhiên theo xương cha mà không bị ngược mặt hay lệch trục.
- **Tiêu chí nghiệm thu**:
  - Cả 3 phụ kiện hiển thị đúng vị trí trên võ sĩ ở cả trạng thái đứng yên, chạy, nhảy, đấm, đá và khi quay trái/phải.

### [x] P0.3 — Playtest End-to-End 1 Trận Đấu Hoàn Chỉnh Đến KO
- **Mục tiêu**: Xác minh toàn bộ vòng lặp kinh tế & tiến trình không có ngoại lệ trong Unity Play Mode:
  1. Bắt đầu ở `Home` (kiểm tra `WalletText` khớp `economy-v1.json`).
  2. Vào `Shop`, mua 1 Skin (ví dụ `Neon Cyan` - 500 Coins) → kiểm tra ví trừ đúng 500 Coins và tự động trang bị.
  3. Vào `Battle`, đánh thắng CPU đến KO → kiểm tra màn hình `Results` hiện `+100`, ví tăng thêm 100 Coins, võ sĩ mang đúng màu `Neon Cyan`.
  4. Mở `Achievements` → kiểm tra tab `MATCH HISTORY` hiện đúng bản ghi trận vừa thắng; tab `ACHIEVEMENTS` mở khóa `FIRST BLOOD`, bấm `CLAIM` nhận thêm `+100` Coins thành công.
- **Tiêu chí nghiệm thu**: Không phát sinh bất kỳ lỗi `NullReferenceException` hay cảnh báo đỏ nào trong Console Unity.

### [x] P0.4 — Cập Nhật Bộ Script Kiểm Tra Tĩnh (`Tools/`)
- **Vấn đề hiện tại**:
  - `Tools/check_ui_scene_setup.py` đang assert cứng `18` prefab trong `UIReview.unity` (hiện tại đã là `20` màn hình).
  - `Tools/check_offline_bindings.py` cần đồng bộ lại danh sách kiểm tra tên button/text sau đợt dọn chữ `"PREVIEW"`.
- **Tệp liên quan**:
  - `Tools/check_ui_scene_setup.py`
  - `Tools/check_offline_bindings.py`
- **Tiêu chí nghiệm thu**: Cả 2 script Python chạy thoát mã `0` (`PASS`).

---

## 2. Mức Ưu Tiên P1 — Hoàn Thiện Tính Năng Single-Player & Trải Nghiệm

### P1.1 — Bộ Keyframe Chuyển Động Riêng Cho 3 Move Packs Trong Shop
- **Vấn đề hiện tại**: Khi mua `Dragon Uppercut`, `Tornado Kick`, hoặc `Iron Wall Guard` trong Shop, hệ thống đang nhân bản từ `MoveFactory.CreateDefault(kind)` nên động tác giống đòn cơ bản.
- **Tệp liên quan**:
  - `Assets/StickFighter/Runtime/Moves/MoveFactory.cs`
  - `Assets/StickFighter/Presentation/OfflineGameController.cs`
- **Giải pháp kỹ thuật**:
  1. Bổ sung 3 hàm tạo preset trong `MoveFactory`:
     - `CreateDragonUppercut()`: Tư thế hạ thấp lấy đà → xoay hông vươn vai tay phải đấm móc thẳng lên trời (tạo lực hất dọc mạnh).
     - `CreateTornadoKick()`: Nhấc gối xoay người → vung chân đá quét ngang tầm trung với biên độ rộng.
     - `CreateIronWallGuard()`: Thu cằm, hai cẳng tay khép chặt trước ngực và trán, đường đi khớp ngắn để giảm tối đa chi phí stamina vào thế.
  2. Gọi đúng các factory này trong `OfflineGameController.OnShopMovePackPurchased(packId)`.
- **Tiêu chí nghiệm thu**: Mua và gán từng chiêu mới vào nút `C`, test trong `Training` thấy rõ quỹ đạo đòn đánh khác hẳn chiêu mặc định.

### [x] P1.2 — Tích Hợp Tab `SKINS` & `ACCESSORIES` Trong Màn Hình `CUSTOMIZE FIGHTER`
- **Trạng thái**: Đã triển khai `Button TAB_MOVES`, `Button TAB_SKINS`, `Button TAB_ACCESSORIES`, `GearTabContainer` trong `LibraryScreen.cs`, kết nối `CustomizeGearController.cs` vào `OfflineGameController.cs`, và thay thế các nút chữ (`< Back`, `HOME`, `PAUSE`, `RESET`, `SETTINGS`) bằng sprite icon `128×128` sắc nét.
- **Vấn đề hiện tại**: `LibraryScreen.cs` đã đổi tên thành `CUSTOMIZE FIGHTER` và có `EquippedGearPill`, nhưng chưa có tab để người chơi đổi Skin / Phụ kiện đã mua trực tiếp tại đây mà vẫn phải quay qua `Shop`.
- **Tệp liên quan**:
  - `Assets/UIReview/Editor/LibraryScreen.cs`
  - `Assets/StickFighter/Presentation/MoveLibraryController.cs`
  - `Assets/StickFighter/Presentation/OfflineGameController.cs`
- **Giải pháp kỹ thuật**:
  1. Thêm 3 tab đầu màn hình `LibraryScreen`: `MOVES` | `SKINS` | `ACCESSORIES`.
  2. Tab `MOVES` giữ nguyên lưới chiêu thức và bảng gán tổ hợp A–D / Guard.
  3. Tab `SKINS` và `ACCESSORIES` hiển thị danh sách vật phẩm `shopManager.IsOwned(id) == true`, cho phép bấm chọn `EQUIP` (hoặc `UNEQUIP` với phụ kiện) ngay tại chỗ và cập nhật `EquippedGearPill`.
- **Tiêu chí nghiệm thu**: Người chơi đổi Skin và Phụ kiện mượt mà ngay trong `CUSTOMIZE FIGHTER`, không cần vào lại `Shop`.

### P1.3 — Popup Thông Báo Mở Khóa Thành Tích (`Achievement Unlocked Toast`) & Âm Thanh Thưởng
- **Tệp liên quan**:
  - `Assets/StickFighter/Presentation/OfflineGameController.cs`
  - `Assets/StickFighter/Presentation/GameFeedback.cs`
- **Giải pháp kỹ thuật**:
  1. Đăng ký `achievementManager.AchievementUnlocked += feat => Notify($"Achievement Unlocked: {feat.title}!");` trong `OfflineGameController.Start()`.
  2. Kiểm tra và bổ sung âm thanh riêng cho cue `"reward"` (tiếng leng keng nhận thưởng/mua đồ) và `"error"` (âm trầm báo thiếu tiền) trong `GameFeedback.cs`.
- **Tiêu chí nghiệm thu**: Khi vừa đạt mốc thành tích hoặc bấm `CLAIM` / `BUY`, có toast thông báo ở góc trên giữa kèm âm thanh phản hồi rõ ràng.

---

## 3. Mức Ưu Tiên P2 — Hệ Thống Đa Người Dùng (Multiplayer)

### P2.1 — Giai Đoạn 2A: Chế Độ Local 1v1 (2 Người Chơi Trên Cùng Thiết Bị)
- **Mục tiêu**: Biến ô `LOCAL 1V1` trong `FightModesScreen` từ `COMING SOON` thành chế độ chơi thật.
- **Tệp liên quan**:
  - `Assets/UIReview/Editor/FightModesScreen.cs`
  - `Assets/StickFighter/Presentation/OfflineGameController.cs`
  - `Assets/StickFighter/Presentation/PrototypeFighter.cs`
- **Giải pháp kỹ thuật**:
  1. **Điều khiển Player 2**:
     - Trên Desktop/Keyboard: Player 1 dùng `A/D + Space + J/K/L/I/Shift`; Player 2 dùng `Left/Right Arrow + Up Arrow + Numpad 1/2/3/4/0` (hoặc Gamepad thứ 2 qua `UnityEngine.InputSystem`).
     - Trên Mobile (nếu chơi 2 người chung màn hình): tùy chọn chia nửa trái/phải hoặc hỗ trợ 2 tay cầm Bluetooth.
  2. **Match Flow**:
     - Tắt AI cho `opponent` (`opponent.IsTrainingDummy = false; opponent.PlayerInput = true;`).
     - Cập nhật HUD `Battle`: Hiển thị `PLAYER 1` vs `PLAYER 2`, màn hình `Results` hiện `"PLAYER 1 WINS!"` hoặc `"PLAYER 2 WINS!"`.
     - Lưu kết quả vào `MatchHistoryDatabase` với `mode = "LOCAL 1V1"`.
- **Tiêu chí nghiệm thu**: Hai người có thể điều khiển 2 võ sĩ độc lập đánh đối kháng, đỡ đòn và phân định thắng thua trên cùng 1 màn hình.

### P2.2 — Giai Đoạn 2B: Online Multiplayer (LAN / Internet)
- **Thách thức kỹ thuật**: Võ sĩ Stick Fighter sử dụng mô phỏng vật lý 2D (`Rigidbody2D`, `CapsuleCollider2D`, khớp xương động). Đồng bộ toàn bộ vị trí từng khớp xương qua mạng sẽ tốn băng thông và dễ giật.
- **Kiến trúc đề xuất**:
  1. **Cài đặt tầng mạng**: Tích hợp `Unity Netcode for GameObjects` (NGO) hoặc `Unity Transport` (`com.unity.transport`).
  2. **Đồng bộ hóa Input & State**:
     - Truyền gói tin **Input State** (`moveAxis`, `jumpPressed`, `skillSlot`, `gesture`, `guardHeld`, `guardDirection`) kèm `tick` từ Client lên Host/Server.
     - Đồng bộ định kỳ vị trí gốc (`body.position`, `velocity`, `health`, `stamina`) để hiệu chỉnh sai lệch vật lý.
  3. **Giao diện Online**:
     - Thêm màn hình `LobbyScreen`: Tạo phòng (`Host Game` → sinh mã phòng 6 ký tự), Tham gia phòng (`Join by Code`), Chọn Skin/Loadout sẵn sàng (`Ready`).
     - Đồng bộ `EquippedSkinId` và `EquippedAccessoryId` của đối thủ khi bắt đầu trận đấu.

---

## 4. Mức Ưu Tiên P3 — Mở Rộng Dài Hạn & Tối Ưu Phát Hành Android

### P3.1 — Hệ Thống Đa Ngôn Ngữ (`LocalizationManager`)
- **Mục tiêu**: Giữ mặc định Tiếng Anh chuẩn như hiện tại, cho phép người chơi chuyển đổi Tiếng Anh / Tiếng Việt trong `SettingsScreen`.
- **Chi tiết**:
  - Tạo file từ điển JSON (`Resources/Localization/en.json`, `vi.json`) và component `LocalizedText` gắn kèm các nhãn UI tĩnh.
  - Lưu lựa chọn ngôn ngữ vào `settings-v1.json` / `PlayerPrefs`.

### P3.2 — Tối Ưu & Kiểm Định Thiết Bị Android Thật
- **Chi tiết**:
  - Chạy `Tools > Stick Fighter > Build > Android Candidate` (`AndroidCandidateBuilder.cs`).
  - Kiểm tra trên thiết bị Android thật:
    1. Tốc độ khung hình ổn định **60 FPS** trong `Battle` và `Shop` (không bị tụt FPS do `UiSpriteAnimator` / `RenderTexture`).
    2. Cảm ứng đa điểm (Multitouch): Giữ nút di chuyển bên trái đồng thời giữ `Guard` hoặc vuốt chiêu `A–C` bên phải không bị mất chạm.
    3. Safe Area trên các màn hình có tai thỏ / đục lỗ (`19.5:9`, `20:9`).
    4. Quyền đọc/ghi lưu trữ `Application.persistentDataPath` cho 4 file database (`moves-v1`, `economy-v1.json`, `match-history-v1.json`, `achievements-v1.json`, `inventory-v1.json`).

---

## 5. Thứ Tự Triển Khai Đề Xuất

| Đợt | Phạm Vi | Mục Tiêu Đầu Ra |
| :--- | :--- | :--- |
| **Đợt 1 (Hiện tại)** | **P0.1 → P0.4** | Đếm Combo/Guard thật, căn chuẩn phụ kiện trên rig, qua 100% playtest 1 trận hoàn chỉnh và script QA. |
| **Đợt 2** | **P1.1 → P1.3** | 3 Move Packs có chiêu thức riêng, tab Skins/Accessories trong `CUSTOMIZE FIGHTER`, Toast & SFX mở khóa thành tích. |
| **Đợt 3** | **P2.1** | Hoàn thiện chế độ **Local 1v1** (2 người chơi trên cùng thiết bị). |
| **Đợt 4** | **P2.2** | Xây dựng **Online Multiplayer** (Lobby, Room Code, đồng bộ Input/State). |
| **Đợt 5** | **P3.1 → P3.2** | Đa ngôn ngữ Settings + Kiểm định hiệu năng & đóng gói `.apk` Android chính thức. |
