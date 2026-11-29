# HANDOFF — bàn giao repo

> Đọc file này trước. Mục tiêu: hiểu đúng hiện trạng trong 5 phút, không cần đọc hết tài liệu.

## 1. Repo này là gì

Bộ kit modding cho **R.E.P.O.** (game co-op Unity/Mono trên Steam). Không có Steam Workshop —
mod phát hành qua **Thunderstore**, người chơi cài bằng **r2modman** hoặc **Gale**.

Repo gồm 2 phần:
- **Tài liệu** (tiếng Việt): quy trình, lộ trình 8 tính năng, prompt copy-paste.
- **Code thật**: 2 project mod build được, 1 project mẫu.

## 2. Repo map

```
repo-mod-kit/
├── README.md                      mục lục + tóm tắt trạng thái
├── HANDOFF.md                     file này
├── HUONG-DAN-REPO-MOD.md          kiến trúc mod, quy trình 9 bước, lỗi thường gặp
├── PROMPTS-TAO-MOD.md             10 prompt nền tảng (tạo mod, tìm điểm patch, debug)
├── LO-TRINH-6-TINH-NANG.md        lộ trình F1–F6 (năng lượng, buff, thông báo, bar quái, minimap, súng)
├── PROMPTS-6-TINH-NANG.md         prompt cho F1–F6
├── LO-TRINH-PHIEN-CHOI.md         lộ trình F7–F8 (late join, checkpoint) + test matrix
├── PROMPTS-PHIEN-CHOI.md          prompt cho F7–F8
├── Directory.Repo.props.example   cấu hình đường dẫn game / profile mod manager
├── starter-mod/                   mod mẫu tối giản (ExampleMod) — nhân tốc độ chạy
├── infokit/                       REPOInfoKit — F1..F4 (client-side)
├── sessionkit/                    REPOSessionKit — F7, F8 (host-side)  ← trọng tâm
└── tools/
    ├── pack-thunderstore.ps1      build Release + zip chuẩn Thunderstore
    └── install-local.ps1          chép mod vào BepInEx/plugins để test
```

## 3. Trạng thái thật của từng tính năng

| Mã | Tính năng | Code | Đã test in-game? | Ghi chú |
|---|---|---|---|---|
| F1 | Giảm hao năng lượng | ✅ | ❌ | Patch `PlayerController.Start`, guard `isLocal` |
| F2 | Buff cấp 1 khi vào lobby | ✅ | ❌ | Mặc định `LogOnly = true`, phải bật tay |
| F3 | Thông báo spawn/chết/hồi sinh | ✅ | ❌ | Toast IMGUI |
| F4 | Bar kỹ năng quái | ✅ khung | ❌ | 12 mô tả mẫu, hover để xem |
| F4b | Icon minh họa nhúng DLL | ⬜ | — | Chỉ có prompt |
| F5 | Mini map | ⬜ | — | 3 phương án trong lộ trình |
| F6 | Súng lục màn 1 | ⬜ | — | 3 cách, chưa chọn |
| F7 | Late join | ✅ khung | ❌ | **Cần 2 máy để test** |
| F8 | Checkpoint / chơi lại màn | ✅ khung | ❌ | Test được 1 máy |

**Không có tính năng nào đã được xác nhận chạy trong game.** Máy dùng để viết code này
không có thư viện Steam, nên chỉ build được chứ không chạy được.

## 4. Build & test

```bash
# build 1 mod
cd sessionkit && dotnet build -c Release

# đóng gói zip Thunderstore
pwsh -File tools/pack-thunderstore.ps1 -ProjectDir <abs path tới sessionkit> -Namespace trann

# cài vào game để test
pwsh -File tools/install-local.ps1 -ProjectDir <abs path> -GamePath "D:\Steam\steamapps\common\REPO"
```

Yêu cầu: .NET SDK 8+, PowerShell 7 (`pwsh`) hoặc Windows PowerShell 5.1.

NuGet feed cần thiết (đã khai trong .csproj):
`api.nuget.org`, `nuget.bepinex.dev`, `nuget.windows10ce.com` (feed Thunderstore).

## 5. Sự thật kỹ thuật đã xác minh

Đối chiếu trực tiếp metadata `Assembly-CSharp.dll` từ `R.E.P.O.GameLibs.Steam` 0.4.4:

- Stack: BepInEx 5.4.23xx (Mono) → HarmonyX → Photon PUN2.
- 13 loại nâng cấp có hàm RPC sẵn trong `PunManager` (`UpgradePlayerHealth`, `UpgradePlayerEnergy`,
  `UpgradePlayerSprintSpeed`, `UpgradePlayerExtraJump`, `UpgradePlayerGrabStrength`,
  `UpgradePlayerGrabRange`, `UpgradePlayerThrowStrength`, `UpgradePlayerTumbleLaunch`,
  `UpgradePlayerTumbleClimb`, `UpgradePlayerTumbleWings`, `UpgradePlayerCrouchRest`,
  `UpgradePlayerDeathHeadBattery`, `UpgradePlayerMapPlayerCount`).
- Hệ thống save nằm trong `StatsManager` (`SaveGame`, `LoadGame`, `SaveFileCreate`, `SaveFileSave`,
  `SaveFileDelete`, `GetRunStatLevel`), không phải một class `SaveManager` riêng.
- `RunManager.ChangeLevelType` là **enum lồng trong `RunManager`**, không phải top-level.
- `RunManager.levelCurrent` là `Level` (ScriptableObject) → lấy tên màn bằng `.name`,
  không phải `levelCurrent` là string.
- `StatsManager.PlayerAdd(string, string)` — `steamID` là **string**, không phải `ulong`.
- `LevelGenerator` là `PhotonView` và có cổng chờ nhiều bước — đây là rào cản chính của late join.

## 6. Những gì là suy đoán, CHƯA xác minh

Đừng coi những điều này là đúng:

1. `StatsManager.LoadGame` có tự đổi scene hay không.
2. `StatsManager.SaveGame(name)` tạo file mới hay ghi đè save hiện tại.
3. Checkpoint `CKPT_L*` có bị game xoá khi thất bại không.
4. Thứ tự gọi `PlayersAddAll()` → `UpdateLevel()` đã tối ưu chưa.
5. Người vào trễ có thấy đúng layout map không (lý thuyết là có, vì `LevelGenerator` là PhotonView).
6. `SteamManager.UnlockLobby(bool _open)` tham số `_open` nghĩa là gì (mở lobby / mở cho public).

## 7. Năm việc tiếp theo, theo thứ tự

| # | Việc | Tiêu chí hoàn thành |
|---|---|---|
| 1 | Thêm `SaveProbe.cs` (prompt P1) | Có log `[Probe]` về `folderPath`, `saveFileCurrent`, `saveVersion`, và đường đi của `SaveGame`/`LoadGame` |
| 2 | Trả lời 5 câu hỏi mục 6 bằng log thật | Mỗi câu có bằng chứng log, ghi vào `LO-TRINH-PHIEN-CHOI.md` mục 2.4 |
| 3 | Sửa `CheckpointFeature` theo kết quả | `F5` lưu, `F9` nạp lại đúng tiền/nâng cấp/túi đồ |
| 4 | Test late join 2 máy với `SyncMode = LogOnly` | Biết chính xác người mới kẹt ở bước nào |
| 5 | Xử lý `LevelGenerator` cho người vào trễ (prompt P4) | Người mới vào giữa ván thấy đúng map, không làm kẹt lobby |

## 8. Quy ước code (bắt buộc)

1. **Không bịa tên API.** Mọi tên class/method phải đối chiếu `Assembly-CSharp.dll`.
   Cách kiểm tra nhanh:
   ```bash
   # liệt kê type khớp regex
   python -c "import dnfile,re,sys; ..."   # xem tools/ trong lịch sử, hoặc dùng ilspycmd
   ilspycmd -t RunManager <path>/Assembly-CSharp.dll
   ```
2. **Mặc định an toàn.** Hành vi đụng state thật phải nằm sau config, mặc định `LogOnly`.
3. **Mọi lời gọi API game bọc `try/catch`** — một exception trong patch có thể làm hỏng
   vòng update của game.
4. **Patch 1 lần thay vì mỗi frame** khi có thể (patch `Start`, `ChangeLevel`... thay vì `Update`).
5. **Không sửa UI gốc của game** nếu chưa cần — dùng IMGUI overlay.
6. Code comment tiếng Việt, tên định danh tiếng Anh.

## 9. Câu hỏi chỉ test in-game mới trả lời được

- Người vào trễ có bị kick khi hết màn không?
- `UpdateLevel` có đủ để người mới thấy đúng enemy đã spawn không?
- Chặn game over có làm kẹt màn hình chờ của các client khác không?
- Save có chứa vị trí vật phẩm đang nằm trên sàn không? (dự đoán: không)

## 10. Cảnh báo

- Mod **gameplay/network** (SessionKit, GameTweaks) phải **cùng version** ở mọi máy, nếu không
  sẽ kick hoặc desync. Mod client-side (InfoKit) thì không cần.
- Trước khi phát hành: chạy `dotnet restore` lại để lấy `R.E.P.O.GameLibs.Steam` mới nhất,
  vì game đang ở nhánh 0.5.x còn GameLibs resolve ra 0.4.4.
