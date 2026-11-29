# Lộ trình F7 + F8 — Late Join & Checkpoint

Tài liệu này đi sâu vào 2 tính năng mới, bổ sung cho `LO-TRINH-6-TINH-NANG.md`.
Toàn bộ tên class / method dưới đây **đã đối chiếu trực tiếp** với metadata
`Assembly-CSharp.dll` (gói `R.E.P.O.GameLibs.Steam`), không phải tên phỏng đoán.

---

## 0. Bức tranh tổng thể — 8 tính năng

| Mã | Tính năng | Mod | Độ khó | Trạng thái |
|---|---|---|---|---|
| F1 | Giảm hao năng lượng | InfoKit | ★☆☆☆☆ | ✅ code |
| F2 | Buff cấp 1 khi vào lobby | InfoKit | ★★☆☆☆ | ✅ code (LogOnly) |
| F3 | Thông báo spawn/chết/hồi sinh | InfoKit | ★★☆☆☆ | ✅ code |
| F4 | Bar kỹ năng quái | InfoKit | ★★★☆☆ | ✅ khung + dữ liệu mẫu |
| F5 | Mini map | InfoKit | ★★★★☆ | ⬜ 3 phương án |
| F6 | Súng lục màn 1 | GameTweaks | ★★★★★ | ⬜ 3 cách |
| **F7** | **Late join (vào giữa ván)** | **SessionKit** | **★★★★☆** | **✅ khung, cần test mạng** |
| **F8** | **Checkpoint / chơi lại màn thất bại** | **SessionKit** | **★★★☆☆** | **✅ khung, cần test save** |

**Tách 3 mod** vì mức rủi ro khác nhau:

| Mod | Loại | Ai cần cài | Lệch version thì sao |
|---|---|---|---|
| InfoKit | Client-side | Người muốn | Không sao |
| SessionKit | Host-side | Host (+ nên cả nhóm) | Có thể kick/desync |
| GameTweaks | Gameplay | **Tất cả** | **Kick ngay** |

---

## 1. F7 — Late Join

### 1.1 Vì sao mặc định không vào được

R.E.P.O. dùng Photon PUN2. Vào giữa ván thất bại vì **4 rào cản xếp tầng**, không phải 1:

| # | Rào cản | Bằng chứng trong assembly | Cách xử lý |
|---|---|---|---|
| 1 | Lobby bị khoá khi vào màn | `SteamManager.LockLobby()`, `UnlockLobby(bool _open)`, `HostLobby(bool _open)` | Chặn `LockLobby` khi đang chạy |
| 2 | Người mới không có trong bảng người chơi của save | `StatsManager.PlayerAdd(string steamID, string playerName)`, `PlayersAddAll()`, `statsSynced` | Master gọi `PlayersAddAll()` |
| 3 | Người mới không biết đang ở màn nào | `RunManager.UpdateLevel(string levelName, int levelsCompleted, bool gameOver)`, `RunManagerPUN.UpdateLevelRPC(...)` | Master gọi `UpdateLevel(levelCurrent.name, ...)` |
| 4 | Level generator chờ "mọi người ready" | `LevelGenerator.AllPlayersReady`, `ModulesReadyPlayerList`, `EnemyReadyPlayers`, `SpawnedReadyPlayerList` | **Chưa giải quyết** — xem 1.4 |

Nếu chỉ xử lý (1) mà bỏ (2)+(3): người mới vào được nhưng **mất toàn bộ tiền/nâng cấp**,
thấy màn trống, và có thể bị đá ra khi hết màn.

### 1.2 Thiết kế 3 lớp

```
Người mới bấm Join
      │
      ▼
[Lớp 1] Lobby còn mở?          ← KeepLobbyOpen chặn LockLobby()
      │
      ▼
[Lớp 2] Photon room join OK    ← do game lo (NetworkConnect.TryJoiningRoom)
      │
      ▼
[Lớp 3] Master nhận OnPlayerEnteredRoom
      │
      ├─ PlayersAddAll()                  → có tên trong save, có slot
      ├─ UpdateLevel(levelCurrent.name)   → biết đang ở màn nào
      └─ (tùy chọn) FetchPlayerUpgrades() → copy nâng cấp của host
```

### 1.3 API dùng cho F7

| Thành phần | Chữ ký thật | Ghi chú |
|---|---|---|
| `SteamManager` | `static instance`, `LockLobby()`, `UnlockLobby(bool _open)`, `HostLobby(bool _open)` | `cachedMaxMembers`, `lobbyIdToAutoJoin` |
| `NetworkManager` | `static instance`, `OnPlayerEnteredRoom(Player newPlayer)`, `PlayerSpawnedRPC(PhotonMessageInfo)` | Patch theo tên, không cần khai báo kiểu `Player` |
| `StatsManager` | `PlayerAdd(string, string)`, `PlayersAddAll()`, `FetchPlayerUpgrades(string steamID)`, `statsSynced` | `steamID` là **string**, không phải ulong |
| `RunManager` | `levelCurrent` (`Level : ScriptableObject`), `levelsCompleted` (int), `gameOver` (bool), `levelIsShop` (bool), `lobbyJoin` (bool), `UpdateLevel(string, int, bool)` | `levelCurrent.name` = tên màn |
| `RunManager.ChangeLevelType` | `Normal, RunLevel, Tutorial, LobbyMenu, MainMenu, Shop, Recording` | **enum lồng trong `RunManager`** |

### 1.4 Rủi ro và cách xử lý

| Rủi ro | Mức | Cách xử lý |
|---|---|---|
| Người mới kẹt ở màn hình loading vì `LevelGenerator` chờ ready | **Cao** | Đọc `LevelGenerator.State`; nếu đã `Generated`, thêm người mới vào `ModulesReadyPlayerList` / `EnemyReadyPlayerList` thay vì regenerate |
| Lobby public bị người lạ vào giữa ván | Trung bình | `KeepLobbyOpen = false` mặc định; chỉ bật cho lobby bạn bè |
| Người mới vào với 0 nâng cấp → yếu, dễ chết | Trung bình | `FetchPlayerUpgrades(hostSteamID)` hoặc cộng tiền bù |
| Người mới thấy khác map (layout không khớp) | **Cao** | `LevelGenerator` là `PhotonView` nên về lý thuyết có sync; **phải test thật** mới biết |
| Quái đã spawn trước đó không hiện với người mới | Trung bình | `RunManager.enemiesSpawned` / `enemiesSpawnedToDelete` là list master giữ; kiểm tra có replay không |
| Host đổi máy (master switch) giữa ván | Thấp | `NetworkManager.OnMasterClientSwitched`, `RunManager.masterSwitched` — chỉ log, không xử lý ở v0.1 |
| Người mới vào đúng lúc chuyển màn | Trung bình | Hoãn sync 2s (đã làm), và bỏ qua nếu `levelIsShop` chưa ổn định |

### 1.5 Thứ tự làm (đề xuất)

1. Bật `KeepLobbyOpen = true`, `SyncMode = LogOnly`. Vào 1 ván, nhờ người thứ 2 join.
   → Xác nhận họ **vào được room** nhưng thấy sai màn.
2. Đổi `SyncMode = Full`. Join lại. → Xác nhận họ thấy đúng màn.
3. Kiểm tra tiền/nâng cấp của người mới so với host.
4. Nếu kẹt loading → làm mục 1.4 dòng 1.
5. Test full matrix (mục 3).

---

## 2. F8 — Checkpoint & chơi lại màn thất bại

### 2.1 Tin tốt: game đã có sẵn toàn bộ hệ thống save

Không cần tự serialize. `StatsManager` đã giữ đúng những gì cần cho một checkpoint:

```
StatsManager
├── folderPath          (string)   thư mục save
├── saveFileCurrent     (string)   file đang dùng
├── saveFileReady       (bool)     đã load xong chưa
├── saveVersion         (int)      version format save
├── latestSaveVersion   (int)
├── backupIndex         (int)
├── runStats            (Dictionary<string,int>)   tiền, lives, level, total haul
├── playerUpgrade*      (int)  ×13                 Health, Energy, Speed, Strength, Range,
│                                                   ExtraJump, Throw, Launch, TumbleClimb,
│                                                   TumbleWings, CrouchRest, DeathHeadBattery,
│                                                   MapPlayerCount
├── playerHealth        (Dictionary)
├── playerInventorySpot1/2/3 + ...Taken (Dictionary)
├── itemsPurchased      (Dictionary)
├── itemBatteryUpgrades (Dictionary)
├── playerNames         (Dictionary)
├── teamName            (string)
└── timePlayed          (float)
```

Hàm có sẵn:

| Hàm | Chữ ký | Dùng để |
|---|---|---|
| `SaveGame` | `void SaveGame(string fileName)` | Ghi state hiện tại ra file |
| `LoadGame` | `void LoadGame(string fileName, List<string> backupList)` | Nạp lại state |
| `SaveFileCreate` | `void SaveFileCreate(string saveFileName = "", bool saveIsDebug = false)` | Tạo file/folder save mới |
| `SaveFileSave` | `void SaveFileSave()` | Ghi file đang mở |
| `SaveFileGetRunLevel` | `string SaveFileGetRunLevel(string folderName, string fileName = null)` | Đọc level của save |
| `GetRunStatLevel` | `int GetRunStatLevel()` | Level hiện tại |
| `GetRunStatSaveLevel` | `int GetRunStatSaveLevel()` | `SaveLevel` của save (RunLevel/Shop/Lobby) |
| `SaveFileDelete` | `void SaveFileDelete(string saveFileName)` | Xoá (dùng cho ring buffer, cẩn thận) |

Điều khiển luồng màn:

| Hàm | Chữ ký | Dùng để |
|---|---|---|
| `RunManager.ChangeLevel` | `void ChangeLevel(bool _completedLevel, bool _levelFailed, ChangeLevelType _changeLevelType = Normal)` | Đổi màn / game over / về menu |
| `RunManager.RestartScene` | `void RestartScene()` | Restart scene hiện tại |
| `RunManager.levelFailed` | `bool` | Màn đã thất bại |
| `RunManager.restarting` / `restartingDone` | `bool` | Đang restart |
| `RunManager.AllPlayersDeadSet` | `void AllPlayersDeadSet(bool _set)` | Bật/tắt cờ cả đội chết |
| `SaveLevel` | `enum { RunLevel, Shop, Lobby }` | Loại save |

### 2.2 Thiết kế

```
Vào màn mới (ChangeLevel, type = RunLevel/Shop)
        │
        ├─ chỉ master client
        └─ chờ 6s (stats sync xong)
                └─ SaveGame("CKPT_L<level>")     ← checkpoint

Cả đội chết (ChangeLevel, _levelFailed = true)
        │
        ├─ OnFail = LogOnly   → để game over như bình thường (mặc định)
        └─ OnFail = RetryLevel
                ├─ chặn game over (prefix trả false)
                ├─ LoadGame("CKPT_L<level>")
                └─ ChangeLevel(false, false, RunLevel)   → vào lại đúng màn
```

### 2.3 Rủi ro và cách xử lý

| Rủi ro | Mức | Cách xử lý |
|---|---|---|
| `LoadGame` tự đổi scene → load 2 lần | **Cao** | Log sau khi gọi; nếu scene đã đổi thì bỏ `ChangeLevel` |
| Game xoá/ghi đè save khi chết | **Cao** | Checkpoint ghi tên riêng (`CKPT_L*`), không đụng `saveFileCurrent`. Nếu vẫn bị xoá → `CreateNewSlot = true` |
| `saveVersion` lệch sau khi game update | Trung bình | So `saveVersion` với `latestSaveVersion`, log cảnh báo, không load nếu lệch |
| Mất vật phẩm đang nằm trên sàn | Chấp nhận | Save không chứa đồ trên sàn. Ghi rõ trong README |
| Chặn game over làm kẹt UI | **Cao** | Mặc định `LogOnly`. Nếu kẹt, `F9` để thoát, hoặc `ChangeLevel(false, true, Normal)` để trả về luồng gốc |
| Client không có checkpoint (chỉ host lưu) | Thấp | Client nhận state qua RPC khi host load; nếu desync → cho client rejoin |
| Checkpoint lẫn vào danh sách save ở menu | Thấp | Kiểm tra `folderPath`; nếu lẫn, ghi vào subfolder riêng |

### 2.4 Câu hỏi phải trả lời bằng test thật

1. `StatsManager.instance.folderPath` trỏ vào đâu? (log ra)
2. `SaveGame("CKPT_L1")` tạo file mới hay ghi đè save hiện tại?
3. `LoadGame` có tự `ChangeLevel` không?
4. Sau `LoadGame`, tiền/nâng cấp/túi đồ có đúng như lúc lưu?
5. Game có xoá file `CKPT_*` khi thất bại không?

---

## 3. Test matrix — 8 kịch bản

Phải pass hết trước khi phát hành. Ghi lại `LogOutput.log` của host cho từng case.

| # | Kịch bản | Kỳ vọng |
|---|---|---|
| T1 | Host vào màn 1, không ai join | Không lỗi, không có checkpoint lạ |
| T2 | Người 2 join lúc host đang ở màn 1 | Vào được, thấy đúng màn, có tiền như host |
| T3 | Người 2 join lúc host đang ở shop | Vào được, ở đúng shop |
| T4 | Người 2 join lúc host đang ở màn 4 | Vào được, `levelsCompleted` đúng |
| T5 | Người 2 join rồi cả đội thắng màn | Người 2 nhận tiền cuối màn, không bị kick |
| T6 | Cả đội chết ở màn 2 (`OnFail = LogOnly`) | Game over bình thường, log ghi đúng slot |
| T7 | Cả đội chết ở màn 2 (`OnFail = RetryLevel`) | Vào lại màn 2, tiền/nâng cấp như đầu màn |
| T8 | Host thoát giữa ván, người khác thành master | Không crash; mod chỉ log |

**Bắt buộc:** test với 2 máy thật (không test 2 instance trên 1 máy — Photon sẽ hành xử khác).

---

## 4. Ai cần cài gì

| Mod | Host | Client | Người vào trễ |
|---|---|---|---|
| BepInEx | ✅ | ✅ | ✅ |
| SessionKit | ✅ | nên có | ✅ |
| InfoKit | tùy | tùy | tùy |

SessionKit chạy logic ở master. Client không cài vẫn vào được nhưng **không thấy thông báo**
và có thể lệch state nếu sau này thêm RPC riêng.

---

## 5. Ước lượng

| Việc | Buổi | Ghi chú |
|---|---|---|
| Chạy thử F8 với `F5`/`F9`, trả lời 5 câu hỏi mục 2.4 | 1 | Không cần code thêm |
| Sửa F8 theo kết quả test | 1 | Thường chỉ sửa thứ tự gọi |
| Chạy thử F7 với `LogOnly`, xác định rào cản thật | 1 | Cần 2 máy |
| Xử lý `LevelGenerator` cho người vào trễ | 1–2 | Việc khó nhất |
| Test matrix 8 case | 1 | |
| Đóng gói + phát hành | 0.5 | `tools/pack-thunderstore.ps1` |

Tổng: **5–6 buổi**, trong đó 2 buổi đầu gần như chỉ để quan sát và trả lời câu hỏi.
