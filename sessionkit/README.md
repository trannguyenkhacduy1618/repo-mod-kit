# REPO SessionKit

Mod quản lý phiên chơi cho R.E.P.O. Gồm 2 tính năng độc lập, mỗi tính năng có công tắc riêng.

| Mã | Tính năng | Ai cần cài |
|---|---|---|
| F7 | **Late Join** — người chơi vào được giữa ván đang chạy | Host (khuyến nghị cả nhóm) |
| F8 | **Checkpoint** — lưu state đầu mỗi màn, thất bại thì chơi lại màn đó | Host |

> **Trạng thái: 0.1.0 — khung chạy được, chưa test in-game.** Code build sạch, API đã đối chiếu
> `Assembly-CSharp` (GameLibs 0.4.4), nhưng phần hành vi mạng **phải test theo
> `TEST-PLAN` trong `../LO-TRINH-PHIEN-CHOI.md`** trước khi phát hành.

---

## Cài đặt

1. Cài **BepInEx 5.4.23xx** (gói `BepInEx-BepInExPack` trên Thunderstore, hoặc r2modman).
2. Chép `REPOSessionKit.dll` vào `R.E.P.O/BepInEx/plugins/`.
3. Chạy game một lần để sinh file config:
   `BepInEx/config/trann.sessionkit.cfg`

Nếu dùng bản zip Thunderstore: import trực tiếp vào r2modman / Gale, dependency tự kéo theo.

---

## Config

### `1. LateJoin`

| Key | Mặc định | Ý nghĩa |
|---|---|---|
| `Enabled` | `true` | Bật module late join |
| `KeepLobbyOpen` | `false` | Chặn `SteamManager.LockLobby()` để lobby vẫn join được khi đang chạy |
| `SyncMode` | `LogOnly` | `LogOnly` = chỉ ghi log state sẽ đồng bộ. `Full` = gọi thật `PlayersAddAll()` + `UpdateLevel()` |

`KeepLobbyOpen = true` chỉ nên dùng với **lobby bạn bè**. Lobby public sẽ có người lạ nhảy vào giữa ván.

### `2. Checkpoint`

| Key | Mặc định | Ý nghĩa |
|---|---|---|
| `Enabled` | `true` | Bật module checkpoint |
| `SaveDelaySeconds` | `6` | Chờ sau khi vào màn mới rồi mới lưu (để stats sync xong) |
| `KeepCheckpoints` | `3` | Số checkpoint giữ trong phiên (ring buffer) |
| `OnFail` | `LogOnly` | `LogOnly` = chỉ log khi thất bại. `RetryLevel` = chặn game over, nạp lại checkpoint |
| `CreateNewSlot` | `false` | `true` = gọi `SaveFileCreate()` trước `SaveGame()` để tạo file save riêng |

### `3. Hotkeys`

| Key | Mặc định | Ý nghĩa |
|---|---|---|
| `ManualSave` | `F5` | Lưu checkpoint thủ công (để test nhanh) |
| `ManualRetry` | `F9` | Nạp lại checkpoint gần nhất (để test nhanh) |

---

## Cách hoạt động (tóm tắt kỹ thuật)

### F7 — Late Join

Ba rào cản, xử lý theo thứ tự:

1. **Lobby bị khoá khi vào màn** → chặn `SteamManager.LockLobby()` (prefix trả `false`).
2. **Người mới không có trong `StatsManager`** → master gọi `StatsManager.PlayersAddAll()`.
3. **Người mới không biết đang ở màn nào** → master gọi
   `RunManager.UpdateLevel(levelCurrent.name, levelsCompleted, gameOver)`.

Rào cản thứ 4 **chưa xử lý được**: `LevelGenerator` là `PhotonView` và có cổng chờ
(`AllPlayersReady`, `ModulesReadyPlayerList`, `EnemyReadyPlayers`, `SpawnedReadyPlayerList`).
Người vào sau khi generate xong có thể kẹt ở trạng thái chờ. Xem mục "Việc còn lại".

### F8 — Checkpoint

Game đã có sẵn hệ thống save đầy đủ trong `StatsManager` (`SaveGame`, `LoadGame`,
`SaveFileCreate`, `SaveFileSave`). Save chứa toàn bộ state của ván:
`playerUpgrade*`, `playerHealth`, `playerInventorySpot*`, `itemsPurchased`, `runStats`,
`timePlayed`, `playerNames`, `saveVersion`.

Vì vậy checkpoint **không cần tự serialize** — chỉ cần:

- Postfix `RunManager.ChangeLevel` khi `_changeLevelType ∈ {RunLevel, Shop}` → chờ 6s → `SaveGame("CKPT_L<level>")`.
- Prefix `RunManager.ChangeLevel` khi `_levelFailed == true` → chặn, gọi `LoadGame(slot)` rồi
  `ChangeLevel(false, false, RunLevel)` để vào lại đúng màn.

---

## Việc còn lại (cho người/AI tiếp theo)

1. **Xác minh `folderPath` và layout file save lúc runtime.** Log `StatsManager.instance.folderPath`
   để biết checkpoint ghi vào đâu; kiểm tra nó có lẫn vào danh sách save ở menu không.
2. **Xác minh `LoadGame` có tự đổi scene không.** Nếu có, bỏ lệnh `ChangeLevel` trong `RestoreRoutine`
   để tránh load 2 lần.
3. **Xử lý `LevelGenerator` cho late join** — đọc `LevelGenerator.State` và các list ready,
   tìm cách đánh dấu người mới là "ready" mà không regenerate map.
4. **Đồng bộ upgrade cho người vào trễ** (tùy chọn): hiện người mới vào với 0 nâng cấp.
   `StatsManager.FetchPlayerUpgrades(string steamID)` là điểm bắt đầu.
5. **Test matrix** trong `../LO-TRINH-PHIEN-CHOI.md` — 8 kịch bản, phải pass hết mới phát hành.

---

## Giới hạn đã biết

- Checkpoint chỉ phía host. Client không có file save riêng.
- Vật phẩm đang nằm trên sàn **không** nằm trong save → chơi lại màn sẽ mất đồ đã tha được
  trong màn đó (tiền và nâng cấp đã mua thì vẫn còn).
- `OnFail = RetryLevel` chặn đường game over của game gốc. Nếu state UI bị kẹt, đổi về `LogOnly`
  rồi báo lỗi kèm `LogOutput.log`.
- Mọi máy trong lobby nên cài **cùng version** mod này. Lệch version = kick/desync.
