# REPO InfoKit

Mod thông tin & tiện ích cho R.E.P.O. Gồm 4 phần, bật/tắt độc lập trong config:

| # | Tính năng | Loại | Trạng thái |
| --- | --- | --- | --- |
| 1 | Giảm độ hao năng lượng khi chạy | client-side | chạy được |
| 2 | Mọi người vào lobby có sẵn buff cấp 1 | gameplay (host) | chạy được, mặc định **LogOnly** |
| 3 | Thông báo quái spawn / người chết / hồi sinh | client-side | chạy được |
| 4 | Bar kỹ năng quái ở góc màn hình | client-side | khung + dữ liệu mẫu |

Mini map và súng từ màn 1 **chưa có** trong bản này — xem `LO-TRINH-6-TINH-NANG.md`.

## Cài đặt

1. Cài [BepInExPack](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/) (hoặc dùng r2modman).
2. Chép `InfoKit.dll` vào `BepInEx/plugins/` (hoặc import file zip bằng mod manager).
3. Chạy game, xem `BepInEx/LogOutput.log` có dòng `REPO InfoKit v0.1.0 loaded`.

## Cấu hình

File: `BepInEx/config/trann.infokit.cfg`

| Key | Mặc định | Ý nghĩa |
| --- | --- | --- |
| `1. Energy / Enabled` | `true` | Bật giảm hao năng lượng |
| `1. Energy / DrainMultiplier` | `0.5` | 0.5 = hao một nửa, 0 = không hao |
| `2. StartUpgrades / Enabled` | `true` | Trao buff cấp 1 khi vào lobby |
| `2. StartUpgrades / Level` | `1` | Số cấp trao cho mỗi loại |
| `2. StartUpgrades / LogOnly` | `true` | **Chỉ log, không trao thật** — đổi `false` sau khi test |
| `3. Notify / ShowSpawn` | `true` | Thông báo quái xuất hiện |
| `3. Notify / ShowDeath` | `true` | Thông báo có người chết |
| `3. Notify / ShowRespawn` | `true` | Thông báo có người hồi sinh |
| `3. Notify / Seconds` | `4` | Thời gian hiện thông báo |
| `4. EnemyBar / Enabled` | `true` | Hiện bar kỹ năng quái |
| `4. EnemyBar / MaxCards` | `6` | Số ô tối đa |

## Thêm mô tả cho quái mới

Bar đọc tên quái từ `EnemyParent.enemyName`. Nếu tên chưa có trong bảng, mod tạo ô mặc định và
ghi cảnh báo vào log:

```
[EnemyInfo] chưa có mô tả cho quái 'XXX' — đã tạo card mặc định.
```

Lấy chuỗi `XXX` đó, thêm một dòng vào `Data/EnemyInfo.cs`:

```csharp
Seed("XXX", "Tên hiển thị", "Cách nó tấn công bạn.", new Color(0.9f, 0.4f, 0.4f));
```

## Multiplayer

- Phần 1, 3, 4 là client-side: ai cài người đó thấy, không ảnh hưởng người khác.
- Phần 2 ảnh hưởng gameplay: **host nên là người bật**, và cả nhóm nên cài cùng phiên bản.
  Nếu host không cài, buff vẫn được trao bởi máy host nếu host có mod — ngược lại thì không có tác dụng.

## Build

```bash
dotnet build -c Release
powershell -ExecutionPolicy Bypass -File ..\tools\pack-thunderstore.ps1 -ProjectDir . -Namespace trann
```
