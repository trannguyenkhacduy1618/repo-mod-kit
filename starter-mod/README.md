# ExampleMod (R.E.P.O.)

Mod mẫu tối giản nhưng **chạy được thật**: nhân tốc độ chạy của bạn lên theo hệ số cấu hình,
có file config, có patch Harmony, đóng gói được lên Thunderstore.

Dùng làm bộ khung: đổi tên, đổi `Guid`, rồi thay phần patch bằng logic của bạn.

## Tính năng

- Nhân tốc độ chạy (mặc định 1.35x), chỉnh trong `BepInEx/config/trann.examplemod.cfg`.
- Bật/tắt mod bằng config, không cần gỡ file.
- Chỉ áp dụng cho người chơi local → không làm lệch vị trí người khác trong lobby.

## Cài đặt

**Cách 1 — Mod manager (khuyến nghị)**

1. Cài [r2modman](https://thunderstore.io/c/repo/p/ebkr/r2modman/) hoặc Gale.
2. Chọn game **R.E.P.O.**, tạo profile.
3. Kéo file `.zip` vừa build vào cửa sổ mod manager (hoặc *Settings → Import local mod*).
4. Bấm **Start modded**.

**Cách 2 — Thủ công**

1. Cài [BepInExPack 5.4.23.5](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/) vào thư mục game.
2. Chạy game một lần, thoát ra.
3. Chép `ExampleMod.dll` vào `R.E.P.O/BepInEx/plugins/`.

## Cấu hình

| Key | Mặc định | Ý nghĩa |
| --- | --- | --- |
| `General.Enabled` | `true` | Bật/tắt mod |
| `Movement.SprintMultiplier` | `1.35` | Hệ số tốc độ chạy (1.0 – 3.0) |

## Multiplayer

- Mod này là **client-side**: ai cài thì người đó chạy nhanh hơn, người khác không cần cài.
- Nếu bạn sửa thành mod ảnh hưởng gameplay chung (item, quái, level), **mọi người trong lobby phải cài cùng phiên bản**.
- Host và client lệch phiên bản mod → dễ bị kick/disconnect hoặc lỗi lạ.

## Build từ source

```bash
dotnet build -c Release
# hoặc đóng gói zip để phát hành:
powershell -ExecutionPolicy Bypass -File ..\tools\pack-thunderstore.ps1
```
