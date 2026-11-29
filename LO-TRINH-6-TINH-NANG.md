# Lộ trình 6 tính năng — R.E.P.O. InfoKit

Mục tiêu: một bộ mod "thông tin + tiện ích" gồm **mini map**, **giảm hao năng lượng**, **buff cấp 1 đầu game**,
**súng từ màn 1**, **thông báo spawn/hồi sinh kèm hình minh họa**, và **bar kỹ năng quái** gọn ở góc màn hình.

---

## 0. Tổng quan & thứ tự làm

| # | Tính năng | Loại | Độ khó | Thời lượng | Phụ thuộc | Trạng thái trong repo |
| --- | --- | --- | --- | --- | --- | --- |
| F1 | Giảm độ hao năng lượng | client | ★☆☆☆☆ | 30 phút | — | ✅ có code |
| F2 | Buff cấp 1 khi vào lobby | gameplay (host) | ★★☆☆☆ | 2–3 h | — | ✅ có code (mặc định LogOnly) |
| F3 | Thông báo spawn / chết / hồi sinh | client | ★★☆☆☆ | 2 h | — | ✅ có code (dạng chữ) |
| F4 | Bar kỹ năng quái | client | ★★★☆☆ | 4–6 h | F3 (dùng chung dữ liệu) | ✅ khung + dữ liệu mẫu |
| F4b | Hình minh họa cho thông báo & bar | client | ★★☆☆☆ | 2–3 h | F3, F4 | ⬜ chưa làm |
| F5 | Mini map | client | ★★★★☆ | 1–2 ngày | — | ⬜ chưa làm |
| F6 | Súng lục từ màn 1 | gameplay | ★★★★★ | 1–2 ngày | F2 (cùng cơ chế host) | ⬜ chưa làm |

**Nguyên tắc thứ tự:** làm từ dễ → khó, và làm những cái **không phụ thuộc API nội bộ** trước.
F5 và F6 là hai cái dễ vỡ nhất khi game update, nên để cuối và thiết kế có "đường lui".

---

## 1. Bảng API thật của game (đã đối chiếu `Assembly-CSharp.dll`)

Đây là phần đáng giá nhất — dùng đúng tên này thì không phải mò trong dnSpy nữa.

### Năng lượng / di chuyển — `PlayerController`
| Thành viên | Kiểu | Dùng để |
| --- | --- | --- |
| `EnergyStart` | float | năng lượng tối đa |
| `EnergyCurrent` | float | năng lượng hiện tại |
| `EnergySprintDrain` | float | lượng hao mỗi nhịp chạy ← **sửa cái này** |
| `sprintRechargeTime` / `sprintRechargeAmount` | float | tốc độ hồi |
| `SprintSpeed`, `SprintSpeedCurrent`, `SprintSpeedUpgrades` | float | tốc độ chạy |
| `playerAvatarScript` | `PlayerAvatar` | để kiểm tra `isLocal` |
| `Update()` / `Start()` | — | điểm patch (Start = 1 lần, Update = mỗi frame) |

### Nâng cấp — `StatsManager` + `PunManager`
`StatsManager.instance.playerUpgradeHealth / playerUpgradeStamina / playerUpgradeSpeed / playerUpgradeRange /
playerUpgradeStrength / playerUpgradeThrow / playerUpgradeExtraJump / playerUpgradeLaunch / playerUpgradeTumbleClimb /
playerUpgradeTumbleWings / playerUpgradeCrouchRest / playerUpgradeDeathHeadBattery / playerUpgradeMapPlayerCount`

Áp dụng (RPC, nên gọi từ host):

```
PunManager.instance.UpgradePlayerHealth(steamID, level)
                        .UpgradePlayerEnergy(...)        // stamina
                        .UpgradePlayerSprintSpeed(...)
                        .UpgradePlayerExtraJump(...)
                        .UpgradePlayerGrabStrength(...)
                        .UpgradePlayerGrabRange(...)
                        .UpgradePlayerThrowStrength(...)
                        .UpgradePlayerTumbleLaunch(...)
                        .UpgradePlayerTumbleClimb(...)
                        .UpgradePlayerTumbleWings(...)
                        .UpgradePlayerCrouchRest(...)
                        .UpgradeDeathHeadBattery(...)
                        .UpgradeMapPlayerCount(...)
```

Điểm vào: `StatsManager.PlayerAdd(string _steamID, string _playerName)` — chạy khi một người vào lobby.

### Quái — `EnemyParent`, `Enemy`, `EnemyDirector`
| Thành viên | Dùng để |
| --- | --- |
| `EnemyParent.Spawn()` / `Despawn()` | hook thông báo xuất hiện / rời đi |
| `EnemyParent.enemyName`, `enemyNameLocalized` | tên quái để tra bảng mô tả |
| `EnemyParent.difficulty`, `currentRooms` | phân loại, biết quái ở phòng nào |
| `Enemy.Type` (`EnemyType`: VeryLight…VeryHeavy) | hạng cân, dùng để tô màu ô |
| `EnemyDirector.instance.enemiesDifficulty1/2/3`, `enemyList` | danh sách quái của màn |
| `EnemyDirector.instance.enemiesSpawned` | số quái đang có |

### Người chơi — `PlayerAvatar`
`PlayerDeath(int enemyIndex)`, `Revive(bool revivedByTruck)`, `playerName`, `isLocal`, `deadSet`

### Bản đồ — game **đã có sẵn** hệ thống map
`Map.Instance` với `AddEnemy(...)`, `AddValuable(...)`, `AddFloor/AddWall/AddRoomVolume/AddDoor`,
`Layers`, `PlayerLayer`, `ActiveSet(bool)`; và `MapToolController` (map cầm tay trong game).
→ Nghĩa là không cần tự dựng bản đồ từ đầu; xem mục F5.

### Vật phẩm / súng
`ItemGun`, `ItemManager` (`ItemsInitialize`, `GetAllItemVolumesInScene`, `AddSpawnedItem`),
`PunManager.SpawnItem(item, volume)`, `ShopManager`, `ItemVolume`, `ItemAttributes`

---

## 2. Quyết định kiến trúc: tách 2 mod

| Gói | Chứa | Ai cần cài |
| --- | --- | --- |
| **InfoKit** (client) | F1, F3, F4, F4b, F5 | Ai muốn thấy thông tin — **không bắt buộc cả nhóm** |
| **GameTweaks** (gameplay) | F2, F6 | **Host bắt buộc**, cả nhóm nên cài cùng version |

Lý do: mod gameplay mà lệch version giữa các máy sẽ gây kick/desync; mod thông tin thì vô hại.
Gộp chung sẽ khiến người chỉ muốn cái minimap phải kéo theo rủi ro của phần buff.

> Trong repo hiện tại F2 nằm tạm trong `infokit/` cho tiện thử, và mặc định `LogOnly = true` để không
> vô tình phá lobby. Trước khi phát hành: tách sang project `gametweaks/`.

---

## 3. Phase 0 — Khung (đã xong)

`repo-mod-kit/infokit/` build sạch, có config riêng cho từng tính năng, HUD IMGUI, bảng dữ liệu quái,
`manifest.json` + icon + README. Đây là nơi các phase sau đổ code vào.

**Nghiệm thu:** `dotnet build -c Release` không lỗi; vào game thấy dòng `REPO InfoKit v0.1.0 loaded` trong log.

---

## 4. Phase 1 — F1: giảm hao năng lượng (đã có)

Cách làm: patch `PlayerController.Start` (Postfix), nhân `EnergySprintDrain` với hệ số config,
chỉ áp dụng khi `playerAvatarScript.isLocal`.

**Vì sao không patch `Update`:** `Start` chạy 1 lần/người chơi → không tốn CPU, không rung giật khi
giá trị bị ghi đè mỗi frame.

**Nghiệm thu:**
- Đặt `DrainMultiplier = 0` → chạy không bao giờ hết năng lượng.
- Đặt `0.5` → chạy được khoảng gấp đôi quãng đường so với mặc định.
- Người chơi khác trong lobby **không** bị ảnh hưởng.

**Mở rộng (tuỳ chọn):** thêm `RechargeMultiplier` tác động `sprintRechargeTime`; thêm keybind bật/tắt nhanh.

---

## 5. Phase 2 — F2: buff cấp 1 cho mọi người (đã có, cần test)

Cách làm: Postfix `StatsManager.PlayerAdd` → gọi 13 hàm `PunManager.UpgradePlayer*` với `level`.

**Ba điều bắt buộc kiểm tra khi test:**

1. **Chỉ host nên chạy.** `PunManager.UpgradePlayer*` là RPC; nếu client cũng gọi sẽ nhân đôi hoặc lỗi.
   Thêm guard `PhotonNetwork.IsMasterClient` (hoặc kiểm tra `PunManager.instance.photonView.IsMine`).
2. **Trao lúc nào.** `PlayerAdd` chạy khi người chơi vào lobby; nếu trao ở đây thì người vào giữa ván
   cũng được. Nếu muốn "chỉ đầu run", hook `StatsManager.RunStartStats()` thay vào đó.
3. **Không cộng dồn.** Vào lại lobby sẽ trao thêm 1 cấp nữa → phải kiểm tra
   `StatsManager.instance.playerUpgradeHealth[steamID]` trước khi trao, hoặc chỉ trao khi giá trị < level.

**Nghiệm thu:** vào lobby mới, cả 4 người đều thấy icon nâng cấp ở mức 1 trong menu; mua thêm 1 lần trong
shop thì lên 2 (không nhảy cóc); thoát vào lại không bị cộng dồn.

---

## 6. Phase 3 — F3: thông báo spawn / chết / hồi sinh (đã có, dạng chữ)

Hook:
- `EnemyParent.Spawn()` → "⚠ {tên quái} xuất hiện"
- `PlayerAvatar.PlayerDeath(int enemyIndex)` → "☠ {tên} đã gục ngã"
- `PlayerAvatar.Revive(bool)` → "✚ {tên} đã hồi sinh"

Hiện là toast chữ ở góc dưới trái, tự hết sau N giây, xếp chồng tối đa 6 cái.

**Nâng cấp nên làm ngay (rẻ, hiệu quả cao):**
- Lọc spam: quái spawn/despawn liên tục trong màn → gộp theo tên, tối đa 1 thông báo / 3 giây / loại quái.
- Ưu tiên: quái nặng (`Enemy.Type == Heavy/VeryHeavy`) hiện lâu hơn, màu đỏ hơn.
- Hiện tên quái đã giết mình: `PlayerDeath(enemyIndex)` — cần map `enemyIndex` → tên (xem "cần xác minh").

**Nghiệm thu:** vào màn 1, thấy thông báo khi quái xuất hiện; bị quái giết thấy thông báo; được đồng đội
hồi sinh thấy thông báo; không có thông báo trùng lặp dày đặc.

---

## 7. Phase 4 — F4: bar kỹ năng quái (khung đã có)

Thiết kế theo yêu cầu: **một hàng ô nhỏ ở góc trên phải**, mỗi ô gồm:

```
┌──────────┐
│  [icon]  │  ← ảnh quái (42px), viền màu theo hạng cân
│  Bowtie  │  ← tên, 10px
└──────────┘
   rê chuột → tooltip: "Bám theo, lao tới quật ngã khi lại gần."
```

- Kích thước mỗi ô 78×84, cách nhau 6px, tối đa 6 ô (config `MaxCards`).
- Chỉ hiện quái **đã xuất hiện trong màn hiện tại** (`EnemyInfoRegistry.Seen`), reset khi vào màn mới.
- Nếu quái chưa có trong bảng → tự tạo ô mặc định + ghi warning vào log để bạn bổ sung sau.

**Việc còn lại:**
1. Reset bar khi chuyển màn (hook `RoundDirector` hoặc `LevelGenerator`, cần xác minh điểm vào).
2. Thay ô màu + chữ cái bằng ảnh thật (F4b).
3. Cân nhắc chế độ "thu gọn": chỉ hiện icon, hover mới bung tên + mô tả (nếu thấy vẫn chiếm chỗ).

**Nghiệm thu:** bar không che quá ~25% chiều ngang màn hình; rê chuột hiện đúng mô tả; vào màn khác
thì bar làm mới.

---

## 8. Phase 4b — Hình minh họa (icon quái + icon sự kiện)

Kỹ thuật: **nhúng PNG vào DLL** rồi nạp bằng `Assembly.GetManifestResourceStream`.

```
infokit/
  Assets/
    enemies/bowtie.png      (128×128, nền trong suốt)
    events/skull.png        (64×64)
    events/revive.png
  InfoKit.csproj  →  <EmbeddedResource Include="Assets\**\*.png" />
```

```csharp
using var stream = Assembly.GetExecutingAssembly()
    .GetManifestResourceStream("InfoKit.Assets.enemies.bowtie.png");
var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
tex.LoadImage(ReadAllBytes(stream));   // LoadImage có sẵn trong UnityEngine.ImageConversion
```

Nguồn ảnh, chọn 1:
- **Vẽ/generate icon cách điệu** (khuyến nghị): 128×128, phong cách silhouette + 1 màu nhấn. Không bản quyền,
  đồng bộ thẩm mỹ, nhẹ (~8–15 KB/ảnh).
- Chụp trong game rồi crop: nhanh nhưng lẫn nền, khó đọc ở 42px.

**Nghiệm thu:** icon hiện đúng ở cả toast và bar; DLL tăng < 300 KB; không có ảnh nào bị méo (giữ tỉ lệ 1:1).

---

## 9. Phase 5 — F5: Mini map (khó nhất, làm sau cùng)

### Ba phương án, chọn theo mục tiêu

**Phương án C — "la bàn mini" (1–2 giờ, khuyên làm trước)**
Không vẽ hình bản đồ. Chỉ hiện một vòng tròn nhỏ ở góc: mũi tên hướng bạn đang nhìn + chấm màu cho
đồng đội / hàng giá trị gần nhất / quái gần nhất, kèm khoảng cách.
- Công thức: `local = Quaternion.Inverse(player.rotation) * (target.position - player.position)`,
  rồi chiếu `(local.x, local.z)` lên mặt phẳng 2D, kẹp trong bán kính R.
- Ưu: không cần camera, không phụ thuộc API game → gần như không vỡ khi update. Nhẹ, không giảm FPS.

**Phương án A — camera top-down + RenderTexture (nửa ngày)**
- Tạo `Camera` orthographic (size ~25, height ~30), follow người chơi, `targetTexture` = RenderTexture 512×512.
- Hiển thị bằng `RawImage` trong Canvas (hoặc `GUI.DrawTexture` nếu giữ IMGUI).
- Marker (đồng đội/quái/hàng) vẽ đè bằng phép chiếu world → toạ độ minimap:
  `x = (world.x - center.x) / (orthoSize * aspect) * width / 2 + width / 2` (tương tự cho y).
- **Vấn đề lớn:** camera nhìn xuống sẽ thấy **trần nhà**. Cách xử lý theo thứ tự ưu tiên:
  1. `cullingMask` chỉ gồm layer sàn/tường (nếu game tách layer — cần kiểm tra trong Unity Explorer).
  2. `Camera.SetReplacementShader` để vẽ mọi thứ bằng 1 shader phẳng (mất chi tiết nhưng đọc được).
  3. Cắt trần bằng `nearClipPlane` + đặt camera ngay dưới trần — chỉ hiệu quả với phòng thấp.
- Rủi ro: tốn 1 lần render/frame; nếu FPS tụt thì hạ resolution hoặc update mỗi 2–3 frame.

**Phương án B — tái dùng `Map.Instance` (khó, chính xác nhất)**
Game đã có hệ thống map 3D thu nhỏ (`Map.Instance` + `MapToolController`). Có thể:
- Bật `Map.Instance.ActiveSet(true)` và tự render map đó bằng một camera riêng; hoặc
- Đọc `Map.Instance.Layers`, `PlayerLayer`, các `AddFloor/AddWall/AddRoomVolume` để vẽ lại 2D bằng sprite.
- Ưu: khớp 100% hình dạng màn, có sẵn đánh dấu quái (`AddEnemy`) và hàng giá trị (`AddValuable`).
- Nhược: phụ thuộc nội bộ, dễ vỡ khi update; cần đọc kỹ code game trước.

### Lộ trình đề xuất cho F5
1. Làm **C** (la bàn) → có sản phẩm dùng được trong ngày.
2. Nếu vẫn muốn "bản đồ thật": làm **A**, chấp nhận giới hạn về trần nhà.
3. Chỉ làm **B** nếu A không đủ và bạn sẵn sàng bảo trì theo từng bản game.

**Nghiệm thu (C):** mũi tên xoay đúng khi bạn xoay chuột; chấm đồng đội nằm đúng hướng; không tụt FPS.

---

## 10. Phase 6 — F6: súng lục từ màn 1 (rủi ro cao)

Ba cách, tăng dần độ "đúng ý" và độ khó:

| Cách | Mô tả | Độ khó | Nhận xét |
| --- | --- | --- | --- |
| 1. Shop bán từ màn 1 | Patch `ShopManager` / `ItemManager.ItemsInitialize` để súng có trong pool ngay màn 1, giá thấp | ★★☆ | Dễ nhất, ít rủi ro mạng; nhưng vẫn phải mua |
| 2. Spawn khi vào màn | `PunManager.instance.SpawnItem(itemGunPrefab, vị trí)` khi bắt đầu level, đặt cạnh người chơi | ★★★★ | Đúng ý "có sẵn", nhưng cần prefab reference + đồng bộ |
| 3. Vào thẳng túi đồ | Ghi vào `StatsManager.playerInventorySpot1` + spawn item tương ứng | ★★★★★ | Đúng nhất, dễ desync nhất; chỉ làm khi 1–2 đã chạy ổn |

**Điều cần xác minh trước khi code (đừng đoán):**
- Prefab súng lấy ở đâu: `Resources.Load`, `ItemManager` có danh sách prefab, hay REPOLib có API spawn?
- `PunManager.SpawnItem(item, volume)` nhận kiểu gì (`Item` ScriptableObject? `GameObject`?) — xem trong dnSpy.
- Ai được gọi: chỉ master client, hay mỗi client tự spawn?

**Khuyến nghị:** làm cách 1 cho MVP (1 buổi), công bố là "súng mở bán từ màn 1". Nếu vẫn muốn cầm sẵn
trong tay, làm cách 2 sau khi F2 đã ổn định (vì cùng cơ chế host-authoritative).

---

## 11. Kế hoạch test multiplayer (bắt buộc trước khi phát hành)

| Bài test | Cách làm | Kỳ vọng |
| --- | --- | --- |
| Host có mod, client không | Host bật InfoKit, client vanilla | Client không bị kick, không thấy lỗi lạ |
| Client có mod, host không | Ngược lại | Chỉ client thấy HUD; gameplay không đổi |
| Lệch version F2 | Host `Level=1`, client `Level=2` | Không crash; ghi rõ trong README là phải giống nhau |
| Vào giữa ván | 1 người join khi đang chơi | Buff/HUD hoạt động, không lỗi null |
| Chuyển màn 5 lần | Chơi liên tục | Không rò rỉ object, FPS ổn định, bar reset đúng |
| Bị giết / hồi sinh | Để quái giết, đồng đội hồi sinh | Thông báo đúng tên, đúng thứ tự |

Cách nhanh: dùng 2 tài khoản Steam (1 chính + 1 family/acc phụ) trên 2 máy, hoặc 1 máy + 1 laptop.

---

## 12. Rủi ro & đường lui

| Rủi ro | Khả năng | Đường lui |
| --- | --- | --- |
| Game update đổi tên field/method | Cao (Early Access) | Build với GameLibs mới, sửa theo lỗi compile; mỗi tính năng nằm 1 file riêng để dễ vô hiệu hoá |
| Camera minimap thấy trần nhà | Cao | Dùng phương án C (la bàn) hoặc replacement shader |
| `enemyName` rỗng ở một số prefab | Trung bình | Fallback `parent.name` (đã có trong code) |
| Trao buff bị cộng dồn | Trung bình | Kiểm tra giá trị hiện tại trước khi trao; mặc định `LogOnly` |
| F2 làm hỏng lobby người không cài | Trung bình | Guard master client + test bài "host có mod, client không" |
| HUD IMGUI đè lên UI game | Thấp | Đặt ở 4 góc, tránh vùng chat/inventory; hoặc chuyển sang Canvas có sort order thấp |
| Tụt FPS do minimap | Trung bình | RenderTexture 256, update mỗi 2–3 frame, tắt khi mở menu |

---

## 13. Mốc thời gian đề xuất (7 buổi, mỗi buổi 2–3 h)

| Buổi | Việc | Kết quả |
| --- | --- | --- |
| 1 | Chạy InfoKit, test F1 + F3, đọc log | Xác nhận khung chạy, biết tên quái thật |
| 2 | Test F2 (bật LogOnly → trao thật), thêm guard master + chống cộng dồn | Buff cấp 1 hoạt động đúng |
| 3 | F4: reset theo màn, lọc spam, tooltip | Bar kỹ năng quái dùng được |
| 4 | F4b: làm/bổ sung 12 icon quái + 2 icon sự kiện, nhúng vào DLL | Thông báo có hình minh họa |
| 5 | F5 phương án C (la bàn) | Mini map phiên bản 1 |
| 6 | F6 cách 1 (shop màn 1) + test multiplayer đầy đủ | Bộ tính năng hoàn chỉnh |
| 7 | Đóng gói 2 package (InfoKit / GameTweaks), viết trang Thunderstore | Phát hành |

Nếu chỉ có 1 buổi: làm F1 + F3 + F4 (đã có code) → đã là một mod đáng cài.

---

## 14. Việc cần xác minh trong dnSpy (đừng đoán)

1. `PlayerDeath(int enemyIndex)` — `enemyIndex` ánh xạ thế nào sang tên quái?
2. Điểm vào "bắt đầu màn mới" để reset bar: `RoundDirector`, `LevelGenerator`, hay `GameDirector`?
3. Kiểu tham số thật của `PunManager.SpawnItem(item, volume)`.
4. Prefab súng lấy từ đâu (Resources / ItemManager / REPOLib).
5. `Map.Instance` có bật/tắt được an toàn không, và `MapToolController` có tự tắt khi không cầm tool.
6. Có layer riêng cho sàn/tường không (phục vụ `cullingMask` của minimap).
