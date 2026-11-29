# Prompt cho F7 + F8 — copy-paste

Mỗi prompt dưới đây **tự chứa** (self-contained): dán nguyên khối, chỉ thay phần `{{...}}`.

---

## Khối ngữ cảnh chung — dán trước mọi prompt

```text
Bối cảnh kỹ thuật (đã xác minh, không cần kiểm tra lại):

- Game: R.E.P.O. (Unity, Mono), mod loader BepInEx 5.4.23xx, patch bằng HarmonyX.
- Thư viện tham chiếu: NuGet `R.E.P.O.GameLibs.Steam` (reference assembly, thân hàm rỗng).
  Vì vậy KHÔNG thể decompile để đọc logic — chỉ đọc được chữ ký. Muốn xem logic phải
  dùng dnSpy/ILSpy trên `Assembly-CSharp.dll` trong thư mục cài game.
- Networking: Photon PUN2. Master client giữ state.
- Project hiện tại: `sessionkit/` (mod REPOSessionKit), build bằng:
      cd sessionkit && dotnet build -c Release
  Build phải sạch, 0 warning.

API đã xác nhận (dùng đúng tên, đừng đoán biến thể):

  StatsManager.instance
    string folderPath
    string saveFileCurrent
    bool   saveFileReady
    int    saveVersion, latestSaveVersion, backupIndex
    bool   statsSynced
    Dictionary<string,int> runStats
    void SaveGame(string fileName)
    void LoadGame(string fileName, List<string> backupList)
    void SaveFileCreate(string saveFileName = "", bool saveIsDebug = false)
    void SaveFileSave()
    void SaveFileDelete(string saveFileName)
    string SaveFileGetRunLevel(string folderName, string fileName = null)
    List<string> SaveFileGetBackups(string folderName, string rootPath)
    int GetRunStatLevel()
    int GetRunStatSaveLevel()
    void PlayerAdd(string _steamID, string _playerName)   // steamID là STRING
    void PlayersAddAll()
    void FetchPlayerUpgrades(string _steamID)

  RunManager.instance
    Level levelCurrent            // ScriptableObject -> .name là tên màn
    int   levelsCompleted
    bool  levelFailed, gameOver, levelIsShop, lobbyJoin
    bool  restarting, restartingDone
    int   runLives
    List<EnemySetup> enemiesSpawned, enemiesSpawnedToDelete
    RunManagerPUN runManagerPUN
    void ChangeLevel(bool _completedLevel, bool _levelFailed,
                     RunManager.ChangeLevelType _changeLevelType = Normal)
    void UpdateLevel(string _levelName, int _levelsCompleted, bool _gameOver)
    void RestartScene()
    void AllPlayersDeadSet(bool _set)

  RunManager.ChangeLevelType  (enum LỒNG trong RunManager)
    Normal, RunLevel, Tutorial, LobbyMenu, MainMenu, Shop, Recording

  SteamManager.instance
    void LockLobby(), UnlockLobby(bool _open), HostLobby(bool _open)
    void JoinLobby(string _lobbyID), LeaveLobby(), SetLobbyData(string _roomName)

  NetworkManager.instance
    void OnPlayerEnteredRoom(Player newPlayer)
    void OnPlayerLeftRoom(Player otherPlayer)
    void OnMasterClientSwitched(Player _newMasterClient)
    void PlayerSpawnedRPC(PhotonMessageInfo _info)
    void KickPlayer(PlayerAvatar), BanPlayer(PlayerAvatar)

  LevelGenerator (PhotonView, master-driven)
    AllPlayersReady, Generated, ModulesSpawned
    ModulesReadyPlayerList, ModulesReadyPlayers
    EnemyReadyPlayers, EnemyReadyPlayerList, EnemyReady
    SpawnedReadyPlayerList, playerSpawned
```

---

## P1 — Xác minh hệ thống save lúc runtime (làm trước tiên)

```text
Tôi cần hiểu chính xác hệ thống save của R.E.P.O. hoạt động thế nào trước khi viết logic
checkpoint. Đừng sửa code sẵn có, chỉ thêm một lớp quan sát.

[KHỐI NGỮ CẢNH CHUNG]

Việc cần làm: thêm file `sessionkit/Features/SaveProbe.cs` — một Harmony patch chỉ ĐỌC
(không ghi state) để log ra:

1. Trong `StatsManager.Start()` (postfix): giá trị `folderPath`, `saveFileCurrent`,
   `saveVersion`, `latestSaveVersion`.
2. Trong `StatsManager.SaveGame(string fileName)` (postfix): tên file được lưu, và
   `saveFileCurrent` trước/sau khi gọi.
3. Trong `StatsManager.LoadGame(string, List<string>)` (postfix): file được load,
   `saveFileReady`, `GetRunStatLevel()`, `GetRunStatSaveLevel()`.
4. Trong `RunManager.ChangeLevel` (postfix): 3 tham số, cộng `levelCurrent?.name`,
   `levelsCompleted`, `levelFailed`, `gameOver`.

Yêu cầu:
- Mọi log dùng prefix `[Probe]` và `Plugin.Log.LogInfo`.
- Bọc mọi truy cập trong try/catch, không được throw.
- Không đổi bất kỳ state nào. Nếu cần đọc dictionary, chỉ đọc Count.
- Code phải build sạch với `dotnet build -c Release`.

Sau đó cho tôi biết chính xác tôi phải làm gì trong game để thu được 4 nhóm log trên
(1 ván ngắn: vào lobby, vào màn 1, chết, về menu).
```

---

## P2 — Hoàn thiện Checkpoint: chơi lại màn thất bại

```text
Tôi đã có khung checkpoint trong `sessionkit/Features/CheckpointFeature.cs` (đọc file trước).
Hiện tại nó lưu checkpoint đầu mỗi màn và có thể chặn game over, nhưng tôi chưa chắc
thứ tự gọi hàm là đúng.

[KHỐI NGỮ CẢNH CHUNG]

Đây là những gì tôi quan sát được khi test (log `[Probe]`):
{{dán 30–60 dòng log quanh lúc vào màn và lúc thất bại}}

Hãy:
1. Xác định `LoadGame` có tự đổi scene hay không (dựa trên log). Nếu có, bỏ lệnh
   `ChangeLevel` trong `RestoreRoutine` và giải thích vì sao.
2. Kiểm tra checkpoint có bị game ghi đè/xoá khi thất bại. Nếu có, đề xuất cách tách file
   (dùng `SaveFileCreate` với tên riêng, hoặc ghi vào subfolder).
3. Sửa `OnFail = RetryLevel` để không bao giờ kẹt UI: nếu sau 3 giây không vào lại được màn,
   tự động gọi `ChangeLevel(false, true, Normal)` để trả về luồng game over gốc.
4. Thêm kiểm tra `saveVersion` vs `latestSaveVersion` — lệch thì không load, chỉ log cảnh báo.
5. Giữ nguyên mặc định an toàn (`LogOnly`).

Ràng buộc: chỉ sửa trong `sessionkit/`. Không đổi tên config key đã có. Build phải sạch.
Đưa diff, không đưa lại toàn bộ file.
```

---

## P3 — Late Join: lobby + đồng bộ người mới

```text
Tôi cần hoàn thiện tính năng late join cho R.E.P.O. Khung đã có trong
`sessionkit/Features/LateJoinFeature.cs` (đọc file trước).

[KHỐI NGỮ CẢNH CHUNG]

Hiện trạng: đã chặn `SteamManager.LockLobby()` và gọi `PlayersAddAll()` +
`UpdateLevel(levelCurrent.name, ...)` sau 2 giây. Đây là log khi test 2 máy:
{{dán log host + log client quanh lúc join}}

Hãy:
1. Chỉ ra chính xác người mới dừng ở bước nào (vào room / load scene / spawn avatar / sync stats).
2. Nếu người mới kẹt ở loading: kiểm tra `LevelGenerator` có đang chờ họ trong
   `ModulesReadyPlayerList` / `EnemyReadyPlayerList` / `SpawnedReadyPlayerList` không,
   và đề xuất cách thêm họ vào đúng list mà KHÔNG regenerate map.
3. Đảm bảo thứ tự gọi đúng: `PlayersAddAll()` trước, chờ 0.5s, rồi `UpdateLevel()`.
   Nếu sai, sửa và giải thích.
4. Thêm xử lý trường hợp người mới vào đúng lúc đang chuyển màn: hoãn sync, thử lại 1 lần.
5. Thêm log rõ ràng ở mỗi bước để lần test sau đọc log là biết ngay hỏng ở đâu.

Ràng buộc: mọi hành vi đụng state thật phải nằm sau `SyncMode = Full`.
Mặc định vẫn là `LogOnly`. Build phải sạch.
```

---

## P4 — Xử lý LevelGenerator khi có người vào trễ (việc khó nhất)

```text
Đây là phần khó nhất của late join trong R.E.P.O.: `LevelGenerator` là PhotonView và có
cổng chờ nhiều bước (ready modules, ready enemies, spawned players). Người vào sau khi
generate xong có thể làm cả lobby kẹt, hoặc thấy map khác.

[KHỐI NGỮ CẢNH CHUNG]

Nhiệm vụ: khảo sát và đề xuất phương án, CHƯA cần code.

1. Từ danh sách field/method của `LevelGenerator` ở trên, suy ra state machine của nó
   (các trạng thái và điều kiện chuyển). Ghi rõ chỗ nào là suy luận, chỗ nào là chắc chắn.
2. Đề xuất 3 phương án cho người vào trễ, xếp theo mức rủi ro tăng dần:
   a) Đánh dấu người mới là ready ngay (rủi ro thấp nhất).
   b) Không cho join khi `LevelGenerator` đang ở giữa quá trình generate (chỉ cho join khi
      `Generated == true`) — đơn giản và an toàn nhất.
   c) Regenerate map cho cả lobby khi có người mới (rủi ro cao nhất, nêu rõ vì sao).
3. Với mỗi phương án: chỉ ra hàm/field cần đụng, rủi ro desync, và cách test.
4. Nói rõ phương án nào bạn khuyên dùng cho v0.2 và vì sao.
5. Liệt kê những gì cần kiểm tra bằng dnSpy mà không thể suy ra từ chữ ký hàm.
```

---

## P5 — Đọc log, chẩn đoán desync

```text
Mod late join của tôi gây {{desync / kick / người mới thấy map khác / người mới mất tiền}}.

[KHỐI NGỮ CẢNH CHUNG]

Log host (BepInEx/LogOutput.log, phần cuối):
```
{{dán 40–80 dòng}}
```

Log client:
```
{{dán 40–80 dòng}}
```

Hãy:
1. Chỉ ra dòng log nào là nguyên nhân gốc (không liệt kê mọi dòng).
2. Nêu 2 giả thuyết xếp theo xác suất, mỗi cái kèm 1 thay đổi nhỏ để kiểm chứng.
3. Đề xuất bản sửa tối thiểu (diff), ưu tiên không đổi kiến trúc.
4. Nếu nguyên nhân là state của master không được replay cho người mới, chỉ ra hàm nào
   trong danh sách API ở trên là điểm replay đúng.
```

---

## P6 — Review an toàn multiplayer trước khi phát hành

```text
Hãy review `sessionkit/` như một reviewer khó tính, tập trung vào an toàn multiplayer.

[KHỐI NGỮ CẢNH CHUNG]

Checklist bắt buộc:
1. Có chỗ nào gọi hàm đụng state mà KHÔNG kiểm tra `PhotonNetwork.IsMasterClient`?
2. Có chỗ nào chạy trong `Update()` mà đáng lẽ chỉ nên chạy 1 lần?
3. Có chỗ nào có thể throw và làm hỏng vòng update của game? (mọi lời gọi API game phải
   nằm trong try/catch)
4. Coroutine có thể chạy chồng khi sự kiện xảy ra liên tiếp? (ví dụ join 2 người cùng lúc)
5. Nếu mod bị unpatch giữa ván (`OnDestroy`) thì state có bị treo không?
6. Mặc định config có thật sự an toàn cho người cài lần đầu? (`LogOnly` phải là mặc định)

Trả lời theo từng mục, mỗi phát hiện ghi: file:line, mức độ (Cao/Trung bình/Thấp),
và bản sửa đề xuất. Không khen, chỉ nêu vấn đề.
```

---

## P7 — Đóng gói và phát hành

```text
Tôi cần phát hành mod `REPOSessionKit` lên Thunderstore.

[KHỐI NGỮ CẢNH CHUNG]

Việc cần làm:
1. Chạy `tools/pack-thunderstore.ps1 -ProjectDir <đường dẫn sessionkit> -Namespace trann`
   và xác nhận zip có đúng 5 file ở gốc: `manifest.json`, `icon.png` (256×256), `README.md`,
   `CHANGELOG.md`, `SessionKit.dll`.
2. Kiểm tra `manifest.json`: `name` khớp `AssemblyName` trong .csproj, `version_number`
   khớp `<Version>`, dependency BepInEx đúng version.
3. Đọc lại `README.md` và chỉ ra chỗ nào mô tả tính năng như đã hoàn thành nhưng thực tế
   còn là khung — sửa lại cho đúng sự thật.
4. Viết đoạn mô tả ngắn (dưới 250 ký tự) cho trang Thunderstore, nêu rõ: mod dành cho host,
   mọi máy nên cài cùng version, và tính năng nào còn thử nghiệm.
5. Nhắc tôi những gì KHÔNG được quên trước khi bấm upload.
```

---

## P8 — Bàn giao cho AI/người khác tiếp nhận

```text
Tôi sẽ đưa repo này cho một AI khác tiếp tục. Hãy đọc toàn bộ repo và viết lại `HANDOFF.md`
sao cho người tiếp nhận hiểu đúng hiện trạng trong 5 phút đọc.

[KHỐI NGỮ CẢNH CHUNG]

`HANDOFF.md` phải có:
1. Repo map: mỗi thư mục/file dùng để làm gì.
2. Trạng thái thật của từng tính năng (đã chạy / mới là khung / chưa làm) — trung thực,
   không tô hồng.
3. Cách build và test (lệnh chính xác).
4. Những sự thật kỹ thuật đã xác minh, và những gì là suy đoán CHƯA xác minh.
5. 5 việc tiếp theo, xếp theo thứ tự ưu tiên, mỗi việc ghi rõ tiêu chí hoàn thành.
6. Quy ước code: mặc định an toàn (`LogOnly`), mọi lời gọi API game bọc try/catch,
   không bịa tên API — phải đối chiếu `Assembly-CSharp`.
7. Những câu hỏi mà chỉ test in-game mới trả lời được.
```
