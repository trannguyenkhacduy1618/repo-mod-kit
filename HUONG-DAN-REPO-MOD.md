# Làm mod cho R.E.P.O. — Quy trình A→Z (bản 11/2026)

Tài liệu này trả lời 3 câu hỏi: **mod R.E.P.O. hoạt động thế nào**, **làm từ đầu tới lúc phát hành ra sao**,
và **làm sao để bạn bè bấm 1 lần là cài xong, chơi được qua Steam**.

---

## 1. TL;DR — nếu chỉ đọc 10 dòng

| Việc | Công cụ | Ghi chú |
| --- | --- | --- |
| Nạp code vào game | **BepInEx 5.4.23.5** (Mono) | `BepInEx-BepInExPack-5.4.2305` trên Thunderstore |
| Can thiệp hàm game | **HarmonyX** | `[HarmonyPatch]`, Prefix/Postfix/Transpiler |
| Thêm item/quái/level | **REPOLib 4.5.1** | `Zehs-REPOLib-4.5.1`, hoặc REPOLib-Sdk trong Unity Editor |
| Viết code | **.NET SDK 9+**, C#, `netstandard2.1` | Template `dotnet new repoharmony` |
| Chợ phát hành | **Thunderstore** (`thunderstore.io/c/repo`) | R.E.P.O. **không có Steam Workshop** |
| Cài cho người chơi | **r2modman / Gale** | Upload xong là cài 1 click, tự kéo dependency |
| Chơi với Steam | Không có anti-cheat | Ai cũng phải cài **cùng phiên bản** nếu mod ảnh hưởng gameplay |

> Điểm quan trọng nhất: **Steam chỉ để mua & chạy game. Mod đi qua Thunderstore.**
> "Chơi với Steam" = bạn và bạn bè cùng chạy game qua Steam, cùng cài đúng bộ mod.

---

## 2. Kiến trúc mod R.E.P.O.

```
REPO.exe
 ├─ winhttp.dll            ← doorstop (do BepInEx cài)  → nạp BepInEx trước cả game
 └─ BepInEx/
     ├─ core/               ← BepInEx.Preloader, Runtime
     ├─ plugins/            ← .dll mod của bạn nằm ở đây
     │   ├─ ExampleMod/ExampleMod.dll
     │   └─ REPOLib/REPOLib.dll
     ├─ config/             ← file .cfg sinh ra từ Config.Bind()
     └─ LogOutput.log       ← log để debug (quan trọng nhất khi mod "không chạy")
```

Chuỗi khởi động: `REPO.exe` → `winhttp.dll` (doorstop) → `BepInEx.Preloader` → nạp mọi `.dll` trong
`plugins/` → gọi `Awake()` của class gắn `[BepInPlugin]` → Harmony thay hàm game bằng bản đã patch.

**Hai loại mod — quyết định ngay từ đầu:**

| Loại | Ảnh hưởng | Ai phải cài |
| --- | --- | --- |
| **Client-side** (HUD, FOV, tiếng, tốc độ của riêng bạn) | Chỉ máy bạn | Chỉ bạn |
| **Content / server-side** (item mới, quái, level, luật chơi) | Cả lobby | **Mọi người + host, cùng version** |

Mod content bắt buộc dùng REPOLib vì phải **đăng ký prefab mạng** (network prefab) — Photon cần mọi client
biết cùng một bảng ID prefab, lệch là lỗi/kick.

---

## 3. Môi trường phát triển (cài 1 lần)

1. **.NET SDK 9.0+** — kiểm tra: `dotnet --list-sdks`
2. **IDE**: Rider, Visual Studio 2022, hoặc VS Code + C# Dev Kit
3. **Git** (khuyến nghị, để rollback khi thử nghiệm)
4. **Mod manager** — cài sẵn và tạo một profile riêng tên `Mod Dev`:
   - [r2modman](https://thunderstore.io/c/repo/p/ebkr/r2modman/) (nhẹ, không quảng cáo) ← khuyến nghị
   - [Gale](https://thunderstore.io/c/repo/p/Kesomannen/Gale/) (giao diện mới, nhanh)
   - Thunderstore Mod Manager (Overwolf)
5. Trong profile `Mod Dev`, cài: **BepInExPack** + **REPOLib** (nếu định làm mod nội dung)
6. **dnSpyEx** hoặc **ILSpy** — để đọc code game, tìm hàm cần patch (bước 5)

---

## 4. Quy trình 9 bước

### Bước 1 — Chốt ý tưởng & xác định loại mod

Viết ra 3 dòng: *mod làm gì*, *ai cần cài*, *thành công nghĩa là gì*. Ví dụ:

```
Mod: hiển thị tổng giá trị hàng đang có trong xe
Loại: client-side (đọc dữ liệu đã có sẵn, không gửi RPC)
Xong khi: HUD hiện số tiền, cập nhật realtime, tắt được trong config
```

Tránh ý tưởng cần asset 3D/âm thanh mới ở dự án đầu tiên — nó cần Unity Editor + REPOLib-Sdk.

### Bước 2 — Tạo project từ template chính thức

```bash
dotnet new install Linkoid.Repo.Plugin.Templates
dotnet new repoharmony -n MyRepoMod -A TenCuaBan
```

Template sinh ra: `.csproj` đã trỏ sẵn BepInEx + GameLibs, một `Plugin.cs` mẫu, và cấu hình build tự copy
`.dll` vào `BepInEx/plugins`.

Nếu muốn tự dựng (hoặc thêm vào project có sẵn), `.csproj` cần đúng 3 gói sau:

```xml
<ItemGroup>
  <PackageReference Include="BepInEx.Core" Version="5.*" PrivateAssets="all" />
  <PackageReference Include="Linkoid.Repo.Plugin.Build" Version="*" PrivateAssets="all" />
  <PackageReference Include="R.E.P.O.GameLibs.Steam" Version="*-*" PrivateAssets="all" Publicize="true" />
</ItemGroup>
```

- `R.E.P.O.GameLibs.Steam`: **assembly game đã strip** → build được mà không cần cài game.
- `Publicize="true"`: biến field/method `private` thành truy cập được → patch được mọi thứ.
- Cần thêm NuGet source (template làm sẵn): `nuget.bepinex.dev` và `nuget.windows10ce.com` (feed Thunderstore).

> Muốn dùng thư viện mod khác (MenuLib, REPOLib…) thì tham chiếu như NuGet bình thường:
> `<PackageReference Include="REPOModding-MenuLib" Version="2.*" />`

### Bước 3 — Cấu hình đường dẫn máy bạn

Tạo `Directory.Repo.props` ở thư mục **cha** của các project (không commit — chứa username Windows):

```xml
<Project>
  <PropertyGroup>
    <GameDirectory>C:\Program Files (x86)\Steam\steamapps\common\REPO\</GameDirectory>
    <ProfileName>Mod Dev</ProfileName>
    <BepInExDirectory>$(AppData)\r2modmanPlus-local\REPO\profiles\$(ProfileName)\BepInEx</BepInExDirectory>
    <StartArguments>--doorstop-enable true --doorstop-target "$(BepInExDirectory)\core\BepInEx.Preloader.dll"</StartArguments>
  </PropertyGroup>
</Project>
```

Có file này thì `dotnet build` tự đẩy `.dll` sang profile và IDE bấm F5 là game bật kèm mod.

### Bước 4 — Tìm "chỗ can thiệp" trong code game

Đây là bước quyết định 80% thành bại. Mở `Assembly-CSharp.dll`
(`REPO\REPO_Data\Managed\Assembly-CSharp.dll`) bằng dnSpyEx/ILSpy, tìm class liên quan:

| Bạn muốn sửa | Class nên xem |
| --- | --- |
| Di chuyển, chạy, nhảy, stamina | `PlayerController` (`SprintSpeed`, `SprintSpeedCurrent`, `EnergyCurrent`, `EnergySprintDrain`) |
| Máu, chết, hồi sinh | `PlayerHealth`, `PlayerAvatar` |
| Nhặt/ngắm đồ | `PhysGrabber`, `PhysGrabObject` |
| Giá trị món hàng | `ItemAttributes` (`value`, `GetValue()`) |
| Tiến trình màn, quota | `RoundDirector`, `StatsManager` |
| Tiền, nâng cấp | `PunManager`, `StatsManager` |

Mẹo: bật `BepInEx/config/BepInEx.cfg` → `[Logging.Disk] Enabled = true`, rồi log `__instance.name` trong
patch để chắc chắn bạn đang patch đúng object. Hoặc dùng **UnityExplorer** (mod có sẵn trên Thunderstore)
để soi object sống trong game.

### Bước 5 — Viết patch

Ba kiểu patch, dùng đúng chỗ:

```csharp
// 1) Postfix: chạy SAU hàm gốc — sửa kết quả
[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.Update))]
static class SprintPatch
{
    [HarmonyPostfix]
    static void Postfix(PlayerController __instance)
    {
        if (__instance.playerAvatarScript is { isLocal: true })
            __instance.SprintSpeedCurrent *= 1.35f;
    }
}

// 2) Prefix: chạy TRƯỚC hàm gốc — chặn hoặc đổi tham số (return false = không chạy hàm gốc)
[HarmonyPatch(typeof(ItemAttributes), nameof(ItemAttributes.GetValue))]
static class ValuePatch
{
    [HarmonyPrefix]
    static bool Prefix(ref int __result)
    {
        __result = 999;   // tự đặt kết quả, bỏ qua phần tính toán gốc
        return false;     // kiểu của __result phải khớp kiểu trả về thật (xem trong dnSpy)
    }
}

// 3) Transpiler: sửa IL — chỉ dùng khi 1 & 2 không đủ (nâng cao)
```

Quy ước đọc hiểu tham số đặc biệt của Harmony:

| Tham số | Nghĩa |
| --- | --- |
| `__instance` | object đang chạy hàm |
| `__result` | giá trị trả về (sửa được trong Postfix) |
| `___fieldName` | field private của object (ba dấu gạch dưới) |
| `__args` | mảng object tham số |
| `ref`/`out` tham số gốc | sửa trực tiếp tham số |

### Bước 6 — Config & keybind (bắt buộc nếu muốn người khác dùng)

```csharp
SprintMultiplier = Config.Bind("Movement", "SprintMultiplier", 1.35f,
    new ConfigDescription("Hệ số tốc độ chạy", new AcceptableValueRange<float>(1f, 3f)));
```

Người dùng chỉnh trong `BepInEx/config/<guid>.cfg`, hoặc trong tab **Config editor** của r2modman.
Đừng hard-code số — mod "không tuỳ chỉnh được" bị đánh giá thấp trên Thunderstore.

### Bước 7 — Test

1. **Test đơn**: bật game, xem console BepInEx có dòng `... đã nạp thành công`, thử tính năng.
2. **Test log**: mở `BepInEx/LogOutput.log`, tìm `Exception`/`NullReferenceException`.
3. **Test multiplayer** (nếu mod ảnh hưởng gameplay): 2 tài khoản Steam, host + join, kiểm tra:
   - không bị kick khi vào lobby
   - item/vị trí không "nhảy" ở máy người khác
   - host thoát → client không crash
4. **Test sạch**: gỡ mod, xác nhận game vẫn chạy bình thường (không để lại config rác gây lỗi).

### Bước 8 — Đóng gói Thunderstore

Cấu trúc file `.zip` (nội dung nằm ở **gốc** zip, không có thư mục bao):

```
manifest.json      ← bắt buộc
icon.png           ← bắt buộc, PNG 256×256
README.md          ← bắt buộc (hiển thị trên trang mod)
CHANGELOG.md       ← bắt buộc
MyRepoMod.dll      ← file mod
```

`manifest.json`:

```json
{
  "name": "MyRepoMod",
  "version_number": "0.1.0",
  "website_url": "https://github.com/ban/MyRepoMod",
  "description": "Mô tả ngắn dưới 250 ký tự, không xuống dòng.",
  "dependencies": ["BepInEx-BepInExPack-5.4.2305", "Zehs-REPOLib-4.5.1"]
}
```

Quy tắc cứng của Thunderstore:

- `name`: chỉ chữ/số/gạch dưới, **không dấu cách**, không bắt đầu bằng số.
- `version_number`: semver `MAJOR.MINOR.PATCH`.
- `dependencies`: đúng format `Author-Package-Version`, **chỉ khai báo cái bạn thực sự cần**.
- `icon.png` đúng 256×256, `README.md` không được rỗng.

Script đóng gói có sẵn trong repo này: `tools/pack-thunderstore.ps1` (build Release → zip chuẩn → `dist/`).

### Bước 9 — Phát hành & bảo trì

1. Vào https://thunderstore.io/c/repo/create/ → tạo **Team** (namespace, ví dụ `TenCuaBan`).
2. Upload zip → điền category (Mods / Quality Of Life / Items…), chọn **client-side** hay **server-side**.
3. Chờ kiểm duyệt (thường vài giờ).
4. Từ đây người chơi cài bằng **1 click**: trang mod → *Install with Mod Manager*.
5. Khi game update: cập nhật `R.E.P.O.GameLibs.Steam`, build lại, tăng version, thêm mục CHANGELOG.

---

## 5. "Dễ cài đặt" — 3 mức, chọn theo mục tiêu

### Mức 1 (tốt nhất): phát hành trên Thunderstore
Người chơi: mở r2modman → chọn R.E.P.O. → tìm tên mod → Install → Start modded. Dependency tự kéo theo.
Không cần hướng dẫn gì thêm.

### Mức 2: gửi file `.zip` + hướng dẫn 3 dòng
Trong r2modman: **Settings → Import local mod** → chọn zip. Hoặc kéo thả zip vào cửa sổ manager.
Viết README theo đúng thứ tự: *cài BepInEx trước → import zip → bấm Start modded*.

### Mức 3: share profile (cả bộ mod, kể cả mod của người khác)
Trong r2modman: **Share profile** → nhận mã code → bạn bè **Import profile bằng code**.
Dùng khi bạn chơi theo nhóm 4 người và muốn cả nhóm giống hệt nhau. Không cần upload gì.

### Bẫy thường gặp khi "cài mà không chạy"
| Triệu chứng | Nguyên nhân |
| --- | --- |
| Bấm Play trên Steam, không có mod | Mod nằm trong profile của manager, không nằm trong thư mục game → phải bấm **Start modded** trong manager |
| Console BepInEx không hiện | Chưa cài BepInEx, hoặc `winhttp.dll` bị antivirus xoá |
| Mod load nhưng không có tác dụng | Patch sai class/method (game update đổi tên), hoặc config `Enabled=false` |
| Vào lobby bị kick | Mod content mà người khác không cài / lệch version |
| Game crash khi khởi động | Thiếu dependency (REPOLib), hoặc build nhắm sai phiên bản game |

---

## 6. Multiplayer qua Steam — những điều phải biết

- R.E.P.O. dùng **Photon PUN2** cho multiplayer, **không có anti-cheat** → mod không bị chặn.
- **Không có "modded lobby" riêng**: lobby nào cũng là lobby thường; người chơi tự thoả thuận cài mod.
- Nguyên tắc vàng: **mod content thì host + tất cả client phải cùng version**; mod client-side thì ai cài người đó hưởng.
- Đừng patch hàm có `[PunRPC]` để "gửi thêm dữ liệu" nếu không dùng `PhotonView.RPC` đúng cách — sẽ desync.
- Khi test: dùng 2 máy/2 account thật. Test bằng cách "host có mod, client không có" để xem mod của bạn
  có làm hỏng lobby người khác không. Mod tốt là mod **không phá người không cài**.

---

## 7. Lộ trình học 1 tuần (nếu mới)

| Ngày | Việc |
| --- | --- |
| 1 | Cài BepInEx + r2modman, chạy được 1 mod có sẵn, đọc `LogOutput.log` |
| 2 | Build template `repoharmony`, sửa 1 con số trong patch, thấy khác biệt trong game |
| 3 | Học dnSpyEx: tìm `PlayerController`, đọc `Update()` |
| 4 | Viết mod client-side đầu tiên có config |
| 5 | Thêm keybind + HUD đơn giản |
| 6 | Test multiplayer 2 máy, sửa lỗi desync |
| 7 | Đóng gói + upload Thunderstore |

---

## 8. Tài liệu tham khảo

| Nguồn | Dùng để |
| --- | --- |
| https://repomods.com/ | Wiki modding R.E.P.O. chính thức của cộng đồng |
| https://repomods.com/harmonyx.html | Setup project HarmonyX (chi tiết nhất) |
| https://repomods.com/apis/repolib/overview.html | REPOLib: thêm item/quái/level |
| https://thunderstore.io/c/repo/ | Chợ mod + package mẫu để học cách đóng gói |
| https://thunderstore.io/c/repo/p/Zehs/REPOLib/ | REPOLib (API + link GitHub) |
| https://docs.bepinex.dev/articles/dev_guide/plugin_tutorial/ | BepInEx plugin cơ bản |
| https://harmony.pardeike.net/articles/intro.html | Harmony: Prefix/Postfix/Transpiler |
| https://github.com/linkoid/Repo.Sdks | Template + SDK build (Linkoid) |
| https://discord.gg/vPJtKhYAFe | Discord modding R.E.P.O. (hỏi đáp nhanh nhất) |

---

## 9. Ghi chú về phiên bản (quan trọng)

- Game đang **Early Access**, cập nhật liên tục (đầu 2025 ra mắt, tới 11/2026 đã qua nhiều bản 0.4.x → 0.5.x).
  Mỗi lần game update, tên class/method có thể đổi → mod cũ hỏng.
- `R.E.P.O.GameLibs.Steam` là bản assembly **theo phiên bản game**. Nếu build với GameLibs cũ mà chạy game mới
  → `TypeLoadException` / `MissingMethodException` lúc vào game.
- Kiểm tra phiên bản game: Steam → chuột phải R.E.P.O. → Properties → Updates, hoặc xem góc màn hình chính trong game.
- Trước khi phát hành, luôn build lại với GameLibs mới nhất và ghi rõ trong README: *"Yêu cầu R.E.P.O. phiên bản X.Y.Z"*.
