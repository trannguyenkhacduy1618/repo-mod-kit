# R.E.P.O. Mod Kit

Bộ khung để làm mod cho **R.E.P.O.** (Steam), từ ý tưởng → code → đóng gói → phát hành Thunderstore →
bạn bè cài bằng 1 click và chơi cùng bạn qua Steam.

## Trong thư mục này có gì

| File | Dùng để |
| --- | --- |
| `HANDOFF.md` | **Đọc trước tiên nếu bạn là người/AI tiếp nhận repo.** Repo map, trạng thái thật, việc còn lại |
| `HUONG-DAN-REPO-MOD.md` | Tài liệu chính: kiến trúc mod, quy trình 9 bước, multiplayer, lỗi thường gặp |
| `PROMPTS-TAO-MOD.md` | 10 prompt copy-paste để AI viết mod cho bạn (kèm khối ngữ cảnh kỹ thuật) |
| `LO-TRINH-6-TINH-NANG.md` | **Lộ trình F1–F6** (năng lượng, buff cấp 1, thông báo, bar quái, minimap, súng màn 1) + bảng API thật |
| `PROMPTS-6-TINH-NANG.md` | Prompt cho F1–F6, đã gắn đúng tên API |
| `LO-TRINH-PHIEN-CHOI.md` | **Lộ trình F7–F8** (late join, checkpoint) + 8 kịch bản test multiplayer |
| `PROMPTS-PHIEN-CHOI.md` | Prompt cho F7–F8, gồm cả prompt khảo sát và review an toàn |
| `starter-mod/` | Project mod mẫu tối giản (1 tính năng), build thành công |
| `infokit/` | Project **REPO InfoKit**: F1–F4 (client-side) — build thành công |
| `sessionkit/` | Project **REPO SessionKit**: F7 late join + F8 checkpoint (host-side) — build thành công |
| `tools/pack-thunderstore.ps1` | Build Release + đóng gói `.zip` chuẩn Thunderstore |
| `tools/install-local.ps1` | Chép mod vào `BepInEx/plugins` để test nhanh |
| `tools/toggle-mods.ps1` | **Bật/tắt toàn bộ mod** bằng 1 lệnh (để chơi vanilla với người khác) |
| `TAT-MOD-CHOI-VANILLA.md` | Cách gỡ mod để chơi với nhóm không mod — 3 cách, và cái gì thật sự gây kick |
| `Directory.Repo.props.example` | Cấu hình đường dẫn game / profile mod manager cho từng máy |

## Bắt đầu trong 5 phút

```bash
# 1. Kiểm tra môi trường (cần .NET SDK 9+)
dotnet --list-sdks

# 2. Build mod mẫu
cd starter-mod
dotnet build -c Release

# 3. Đóng gói thành file cài đặt
powershell -ExecutionPolicy Bypass -File ../tools/pack-thunderstore.ps1
# -> starter-mod/dist/trann-ExampleMod-0.1.0.zip
```

Cài để chơi: mở **r2modman** → chọn R.E.P.O. → tạo profile → cài `BepInExPack` → kéo file zip vào cửa sổ
manager → bấm **Start modded**.

## InfoKit — 4 tính năng đã có code

```bash
cd infokit
dotnet build -c Release
powershell -ExecutionPolicy Bypass -File ../tools/pack-thunderstore.ps1 -ProjectDir . -Namespace trann
# -> infokit/dist/trann-REPOInfoKit-0.1.0.zip
```

| Tính năng | Trạng thái |
| --- | --- |
| Giảm hao năng lượng (`EnergySprintDrain`) | chạy được, có config hệ số |
| Buff cấp 1 cho mọi người khi vào lobby (13 loại nâng cấp) | chạy được, **mặc định chỉ log** |
| Thông báo quái spawn / người chết / hồi sinh | chạy được (dạng chữ) |
| Bar kỹ năng quái ở góc màn hình | khung + 12 mô tả mẫu, tự tạo card cho quái lạ |

Mini map và súng màn 1 **chưa code** — đó là F5, F6 trong `LO-TRINH-6-TINH-NANG.md`, kèm 3 phương án
và prompt tương ứng trong `PROMPTS-6-TINH-NANG.md`.

## SessionKit — late join + checkpoint

```bash
cd sessionkit
dotnet build -c Release
powershell -ExecutionPolicy Bypass -File ../tools/pack-thunderstore.ps1 -ProjectDir . -Namespace trann
# -> sessionkit/dist/trann-REPOSessionKit-0.1.0.zip
```

| Tính năng | Trạng thái | Mặc định |
| --- | --- | --- |
| **F7 Late join** — người chơi vào giữa ván | khung: chặn khoá lobby, `PlayersAddAll()`, `UpdateLevel()` | `SyncMode = LogOnly` |
| **F8 Checkpoint** — lưu đầu mỗi màn, thất bại thì chơi lại | khung: `SaveGame` / `LoadGame` + chặn game over | `OnFail = LogOnly` |

Khác biệt quan trọng: SessionKit chạy logic ở **host** và đụng state mạng, nên **mọi máy phải
cài cùng version**. InfoKit thì client-side, ai cài người đó hưởng.

Phần chưa xong (rào cản `LevelGenerator`, layout file save) được liệt kê rõ trong
`LO-TRINH-PHIEN-CHOI.md` mục 1.4 / 2.4 và `HANDOFF.md` mục 7.

## Mod mẫu làm gì

`starter-mod/` là mod "ExampleMod": nhân tốc độ chạy của người chơi local theo config
(`BepInEx/config/trann.examplemod.cfg`), có sẵn:

- `[BepInPlugin]` + `Config.Bind` có mô tả và giới hạn giá trị
- một `[HarmonyPostfix]` patch thật vào `PlayerController.Update` (đã build qua với `R.E.P.O.GameLibs.Steam`)
- guard `PlayerAvatar.isLocal` để không phá lobby người khác
- `manifest.json` / `icon.png` 256×256 / `README.md` / `CHANGELOG.md` đúng chuẩn Thunderstore

Đổi tên: sửa `AssemblyName` trong `.csproj`, `manifest.json`, hằng `Guid`/`ModName` trong `Plugin.cs`.

## Ba điều cần nhớ

1. **R.E.P.O. không có Steam Workshop.** Chợ mod là Thunderstore (`thunderstore.io/c/repo`), người chơi cài
   qua r2modman/Gale. Steam chỉ để mua và chạy game.
2. **Mod content thì mọi người phải cài cùng version**, nếu không sẽ bị kick/lỗi. Mod client-side thì
   ai cài người đó hưởng.
3. **Game đang Early Access**, mỗi bản update có thể đổi tên class/method → build lại với
   `R.E.P.O.GameLibs.Steam` mới và tăng version trước khi phát hành.

## Đã kiểm chứng trong bộ này

- `dotnet build` của `starter-mod` chạy sạch (netstandard2.1, BepInEx.Core 5.*, R.E.P.O.GameLibs.Steam).
- API dùng trong patch (`PlayerController.Update`, `SprintSpeedCurrent`, `playerAvatarScript`,
  `PlayerAvatar.isLocal`) được đối chiếu trực tiếp với metadata của `Assembly-CSharp.dll` (GameLibs).
- Script đóng gói đã chạy thật, tạo `dist/trann-ExampleMod-0.1.0.zip` gồm `manifest.json`, `icon.png`,
  `README.md`, `CHANGELOG.md`, `ExampleMod.dll` ở gốc zip.
- `infokit` build sạch và đóng gói được (`trann-REPOInfoKit-0.1.0.zip`, 23.8 KB). API dùng trong đó
  (`PlayerController.EnergySprintDrain`, `StatsManager.PlayerAdd`, 13 hàm `PunManager.UpgradePlayer*`,
  `EnemyParent.Spawn`, `PlayerAvatar.PlayerDeath/Revive`) đều đối chiếu từ metadata `Assembly-CSharp.dll`.
- `sessionkit` build sạch và đóng gói được (`trann-REPOSessionKit-0.1.0.zip`, 24.4 KB). API dùng trong đó
  (`StatsManager.SaveGame/LoadGame/SaveFileCreate/PlayersAddAll`, `RunManager.ChangeLevel/UpdateLevel`,
  `RunManager.ChangeLevelType`, `SteamManager.LockLobby`, `NetworkManager.OnPlayerEnteredRoom`,
  `LevelGenerator.*`) đều đối chiếu từ metadata.
- Chưa test trong game (máy build không có thư viện Steam) — phần runtime cần bạn xác nhận.

## Nguồn

- Wiki modding R.E.P.O.: https://repomods.com/
- Setup HarmonyX: https://repomods.com/harmonyx.html
- REPOLib: https://thunderstore.io/c/repo/p/Zehs/REPOLib/
- BepInExPack: https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/
- Thunderstore R.E.P.O.: https://thunderstore.io/c/repo/
