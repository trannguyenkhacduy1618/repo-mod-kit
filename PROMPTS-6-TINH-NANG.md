# Prompt cho 6 tính năng — R.E.P.O. InfoKit

Mỗi prompt dưới đây là **một việc**, copy nguyên khối và dán vào AI agent đang mở repo `repo-mod-kit`.
Trước khi dùng, dán **Khối ngữ cảnh** ở mục 1 một lần.

Thứ tự khuyến nghị: P0 → P1 → P2 → P3 → P4 → P5 → P6 → P7 → P8. (Khớp với `LO-TRINH-6-TINH-NANG.md`.)

---

## 1. KHỐI NGỮ CẢNH (dán đầu phiên)

```text
BỐI CẢNH — MOD R.E.P.O. "InfoKit"

Game: R.E.P.O. (semiwork), Unity Mono, Early Access, Steam. Không có anti-cheat.
Loader: BepInEx 5.4.23.5 (BepInExPack 5.4.2305). Patch: HarmonyX. C# netstandard2.1.
Repo: repo-mod-kit/infokit/ (project InfoKit, đã build sạch).
Tham chiếu game: gói NuGet R.E.P.O.GameLibs.Steam (Publicize=true → truy cập được cả private).

API ĐÃ XÁC MINH (dùng đúng tên này, không thay bằng tên tự nghĩ):
- PlayerController: EnergyStart, EnergyCurrent, EnergySprintDrain, sprintRechargeTime,
  sprintRechargeAmount, SprintSpeed, SprintSpeedCurrent, playerAvatarScript, Update(), Start()
- PlayerAvatar: isLocal, playerName, deadSet, PlayerDeath(int enemyIndex), Revive(bool revivedByTruck)
- StatsManager: instance, PlayerAdd(string _steamID, string _playerName), RunStartStats(),
  playerUpgradeHealth / playerUpgradeStamina / playerUpgradeSpeed / playerUpgradeRange /
  playerUpgradeStrength / playerUpgradeThrow / playerUpgradeExtraJump / playerUpgradeLaunch /
  playerUpgradeTumbleClimb / playerUpgradeTumbleWings / playerUpgradeCrouchRest /
  playerUpgradeDeathHeadBattery / playerUpgradeMapPlayerCount
- PunManager: instance, UpgradePlayerHealth/Energy/SprintSpeed/ExtraJump/GrabStrength/GrabRange/
  ThrowStrength/TumbleLaunch/TumbleClimb/TumbleWings/CrouchRest/DeathHeadBattery/MapPlayerCount
  (mỗi hàm nhận (string steamID, int value)), SpawnItem(item, volume)
- EnemyParent: enemyName, enemyNameLocalized, difficulty, currentRooms, Spawn(), Despawn(), Enemy
- Enemy: Type (enum EnemyType: VeryLight/Light/Medium/Heavy/VeryHeavy)
- EnemyDirector: instance, enemiesDifficulty1/2/3, enemyList, enemiesSpawned
- Map: Instance, ActiveSet(bool), AddEnemy(...), AddValuable(...), Layers, PlayerLayer
- ItemGun, ItemManager, ShopManager, ItemVolume, ItemAttributes

QUY ƯỚC CODE:
- Config qua Config.Bind, có mô tả; mọi tính năng có công tắc bật/tắt riêng.
- Patch đặt trong Features/, mỗi tính năng 1 file; UI trong UI/; dữ liệu trong Data/.
- Không log trong hàm chạy mỗi frame. Không LINQ/FindObjectsOfType trong Update.
- Không bịa API. Nếu không chắc tên/kiểu: dừng, in ra nghi vấn, và đề nghị tôi kiểm tra trong dnSpy.
  Nếu build lỗi CS1061/CS0117 → báo tôi, không tự đổi sang tên khác.
- Sau mỗi thay đổi phải chạy `dotnet build -c Release` và báo kết quả thật.

MULTIPLAYER:
- Client-side (HUD, minimap, thông báo, energy): chỉ máy local, không gửi RPC.
- Gameplay (buff, súng): host-authoritative; guard PhotonNetwork.IsMasterClient; không cộng dồn.
```

---

## 2. P0 — Kiểm tra khung trước khi thêm gì

```text
Mở repo repo-mod-kit/infokit. Chạy `dotnet build -c Release` và báo kết quả.

Sau đó đọc 4 file sau và tóm tắt cho tôi bằng tiếng Việt, mỗi file 3 dòng:
Plugin.cs, Features/EnergyFeature.cs, Features/StartUpgradesFeature.cs, Features/EnemyNotifyFeature.cs.

Cuối cùng liệt kê: (a) config key nào đang có, (b) chỗ nào chưa có guard master client,
(c) chỗ nào có thể gây spam log. Chưa sửa gì ở bước này.
```

---

## 3. P1 — F1: giảm hao năng lượng (tinh chỉnh)

```text
Tính năng F1 trong Features/EnergyFeature.cs đang nhân EnergySprintDrain khi PlayerController.Start.

Nâng cấp thành bản hoàn chỉnh:
1. Thêm config `RechargeMultiplier` (0.5–5, mặc định 1) tác động `sprintRechargeTime`
   theo hướng: hệ số > 1 = hồi nhanh hơn (thời gian chia cho hệ số, tối thiểu 0.05s).
2. Thêm config `InfiniteSprint` (bool): khi bật, mỗi khi `EnergyCurrent` xuống dưới 1 thì nạp lại
   bằng `EnergyStart`. Làm bằng Postfix trên `PlayerController.Update`, có guard isLocal,
   và KHÔNG log gì trong hàm này.
3. Đảm bảo thay đổi chỉ áp dụng cho người chơi local; người khác trong lobby không bị ảnh hưởng.
4. Viết lại comment đầu file: giải thích vì sao patch Start thay vì Update, và giới hạn của cách làm.

Nghiệm thu: build sạch; DrainMultiplier=0 thì chạy vô hạn; InfiniteSprint bật/tắt ăn ngay không cần
khởi động lại game (đọc config trong Update bằng .Value, không cache).
```

---

## 4. P2 — F2: buff cấp 1 (làm cho đúng)

```text
Tính năng F2 hiện trao 13 nâng cấp trong Postfix của StatsManager.PlayerAdd, chưa có guard master client,
và có thể cộng dồn khi vào lại lobby.

Yêu cầu sửa:
1. Guard: chỉ chạy khi là master client. Dùng `Photon.Pun.PhotonNetwork.IsMasterClient`.
   Nếu assembly Photon không tham chiếu được, dùng cách khác và nói rõ cách đó là gì.
2. Chống cộng dồn: trước khi trao, đọc giá trị hiện tại từ StatsManager
   (ví dụ `StatsManager.instance.playerUpgradeHealth[_steamID]`), nếu đã >= level thì bỏ qua.
   Nếu dictionary không có key thì coi như 0. Bọc try/catch vì key có thể chưa tồn tại.
3. Tách danh sách 13 nâng cấp thành một mảng `(string ten, Action<string,int> apDung)` để dễ đọc,
   dễ thêm/bớt, thay vì 13 dòng gọi liên tiếp.
4. Thêm config `OnlyHost` (bool, mặc định true) và `ApplyOn` (enum: PlayerAdd | RunStart) —
   `RunStart` thì hook `StatsManager.RunStartStats()` thay vì `PlayerAdd`.
5. Giữ `LogOnly` mặc định true. Khi LogOnly, chỉ log danh sách sẽ trao, không gọi RPC.

Nghiệm thu: build sạch; LogOnly=true không đổi gameplay; LogOnly=false + host → cả lobby có buff cấp 1;
thoát vào lại lobby không bị cấp 2; client không phải host không gọi RPC.
```

---

## 5. P3 — F3: thông báo (chống spam + ưu tiên)

```text
Tính năng F3 đang bắn toast mỗi lần EnemyParent.Spawn. Trong màn đông quái sẽ spam.

Yêu cầu:
1. Chống spam theo từng loại quái: tối đa 1 thông báo / 3 giây / enemyName. Dùng Dictionary
   <string, float> lưu mốc thời gian, dọn key cũ khi vượt 64 entry.
2. Ưu tiên theo hạng cân: đọc `Enemy.Type` (enum EnemyType). Heavy/VeryHeavy → toast màu đỏ, hiện 6s;
   Medium → cam, 4s; Light/VeryLight → xám, 2.5s. Thời gian lấy từ config, không hard-code.
3. Thông báo chết: hiện cả tên quái đã giết nếu xác định được. `PlayerAvatar.PlayerDeath(int enemyIndex)`
   — nếu không map được enemyIndex sang tên một cách chắc chắn, hãy để trống tên quái và ghi TODO,
   đừng đoán bừa.
4. Thêm config `MuteLightEnemies` (bool): bỏ qua quái VeryLight để đỡ rối.
5. Gộp logic tạo toast vào 1 helper duy nhất để 3 patch dùng chung.

Nghiệm thu: build sạch; vào màn có 5+ quái, không quá 1 toast/3s cho cùng 1 loại; quái nặng nổi bật hơn.
```

---

## 6. P4 — F4: bar kỹ năng quái

```text
Bar kỹ năng quái trong UI/HudRoot.cs hiện vẽ ở góc trên phải, dữ liệu từ Data/EnemyInfo.cs.

Yêu cầu:
1. Reset bar khi vào màn mới: tìm điểm vào phù hợp (RoundDirector / LevelGenerator / GameDirector —
   nếu không chắc, in ra 3 ứng viên và hỏi tôi, đừng patch bừa). Gọi EnemyInfoRegistry.ResetForNewLevel().
2. Thêm chế độ `Compact` (config bool, mặc định true): chỉ vẽ icon 42×42, không vẽ tên;
   rê chuột mới hiện tooltip gồm tên + mô tả. Khi Compact=false thì vẽ như hiện tại (78×84).
3. Sắp xếp ô theo hạng cân giảm dần (Heavy trước), cùng hạng thì theo lần xuất hiện.
4. Tooltip phải nằm trong màn hình: nếu sát mép trái thì bung sang phải.
5. Không vẽ gì khi đang ở menu chính hoặc khi con trỏ chuột đang mở (nếu phát hiện được).

Nghiệm thu: build sạch; bar chiếm < 25% chiều ngang; tooltip không tràn mép; đổi màn thì bar làm mới;
tắt config thì không còn vẽ gì.
```

---

## 7. P5 — F4b: nhúng icon vào DLL

```text
Tôi cần icon thật cho bar quái và toast.

1. Tạo thư mục infokit/Assets/enemies/ và infokit/Assets/events/.
2. Thêm vào InfoKit.csproj: <EmbeddedResource Include="Assets\**\*.png" />
3. Viết class `Assets/IconLibrary.cs`:
   - `Texture2D Get(string key)` — nạp lazy từ embedded resource, cache lại.
   - Key dạng "enemies.bowtie", "events.skull", "events.revive".
   - Nếu không tìm thấy resource: trả về texture 1×1 màu xám và log warning 1 lần (không spam).
   - Dùng `Assembly.GetExecutingAssembly().GetManifestResourceStream(...)` + `Texture2D.LoadImage(bytes)`.
   - Đặt `filterMode = FilterMode.Point` để icon 42px không bị mờ.
4. Sửa HudRoot để dùng IconLibrary thay cho ô màu + chữ cái.
5. Viết script Python `tools/make-icons.py` sinh 12 icon quái mẫu 128×128 (silhouette + 1 màu nhấn,
   nền trong suốt) và 2 icon sự kiện 64×64, để tôi có chỗ bắt đầu thay bằng ảnh thật.

Nghiệm thu: build sạch; DLL tăng < 300 KB; icon hiện đúng ở cả toast và bar; thiếu file thì không crash.
```

---

## 8. P6 — F5: Mini map

### 8a. Bản 1 — "la bàn mini" (làm trước)

```text
Làm mini map phiên bản 1: la bàn nhỏ ở góc dưới phải, KHÔNG vẽ hình bản đồ.

Nội dung:
- Vòng tròn bán kính 70px, viền mảnh, nền bán trong suốt.
- Mũi tên ở giữa = hướng người chơi đang nhìn (dùng camera hoặc player rotation).
- Chấm màu cho: đồng đội (xanh), hàng giá trị gần nhất (vàng), quái gần nhất (đỏ).
  Mỗi chấm có khoảng cách (mét) khi rê chuột, hoặc luôn hiện nếu bật config.
- Bán kính biểu diễn: config `RangeMeters` (10–60, mặc định 30). Ngoài phạm vi thì kẹp ở mép vòng tròn
  và vẽ nhỏ hơn + mờ hơn.

Kỹ thuật:
- Tính vector trong không gian local của người chơi:
  `Vector3 local = Quaternion.Inverse(player.rotation) * (target.position - player.position);`
  rồi dùng (local.x, local.z) chiếu lên vòng tròn.
- Tìm đồng đội/quái: cache danh sách mỗi 1 giây, KHÔNG FindObjectsOfType mỗi frame.
- Vẽ bằng IMGUI (khớp HudRoot hiện tại), có config bật/tắt và đổi vị trí 4 góc.

Nghiệm thu: xoay chuột thì mũi tên xoay đúng chiều; chấm đồng đội nằm đúng hướng; FPS không đổi;
tắt config thì không vẽ.
```

### 8b. Bản 2 — camera top-down (nếu vẫn muốn "bản đồ thật")

```text
Nâng mini map lên bản có hình bản đồ thật bằng camera orthographic.

Yêu cầu:
1. Tạo một GameObject "InfoKit_MapCam" chứa Camera:
   orthographic = true, orthographicSize = 25, transform.position = player + Vector3.up * 30,
   transform.rotation = Quaternion.Euler(90, playerYaw, 0) (xoay theo người chơi nếu config `RotateWithPlayer`).
2. targetTexture = RenderTexture(512, 512, 16). Hiển thị ở góc màn hình (IMGUI DrawTexture hoặc Canvas RawImage).
3. Vấn đề trần nhà: thử lần lượt và báo cáo cái nào hiệu quả:
   a) cullingMask chỉ gồm layer sàn/tường (in ra danh sách layer thật của scene để tôi chọn);
   b) Camera.SetReplacementShader với 1 shader phẳng;
   c) nearClipPlane lớn + đặt camera sát trần.
   Không được tự chọn shader có sẵn trong game nếu chưa kiểm tra.
4. Marker đồng đội/quái/hàng vẽ đè bằng phép chiếu world → toạ độ minimap, có viền để nổi bật trên nền tối.
5. Hiệu năng: config `UpdateEveryNFrames` (1–5, mặc định 2); tự tắt camera khi mở menu.

Nghiệm thu: thấy được hình phòng/hành lang; marker khớp vị trí thật (kiểm tra bằng cách đi vòng quanh);
FPS giảm < 5%; không có lỗi render khi alt-tab.
```

### 8c. Bản 3 — tái dùng `Map.Instance` (chỉ khi 8b không đủ)

```text
Tôi muốn thử dùng hệ thống map có sẵn của game thay vì camera tự tạo.

TRƯỚC KHI VIẾT CODE, hãy trả lời:
1. `Map.Instance` được bật/tắt ở đâu trong game (tìm method gọi `ActiveSet`)?
2. `Map.Instance.Layers` / `PlayerLayer` chứa gì, kiểu dữ liệu gì?
3. `MapToolController` có tự bật/tắt map khi người chơi cầm tool không? Nếu tôi bật map liên tục
   thì có xung đột gì?
4. `AddEnemy(Enemy)` / `AddValuable(...)` được gọi tự động hay phải gọi tay?

Nếu câu trả lời cho thấy rủi ro cao (dễ vỡ khi update, xung đột với tool), hãy khuyên tôi dừng lại
và giữ bản 8b. Chỉ viết code khi tôi xác nhận.
```

---

## 9. P7 — F6: súng lục từ màn 1

```text
Tính năng F6: người chơi có súng lục ngay từ màn 1.

BƯỚC 1 — điều tra, chưa viết code. Trả lời:
1. Prefab súng lấy từ đâu? (Resources.Load / danh sách prefab trong ItemManager / REPOLib)
2. `PunManager.SpawnItem(item, volume)` nhận kiểu tham số gì? Ai được phép gọi?
3. `ItemVolume` dùng để làm gì khi spawn? Có thể truyền null không?
4. Shop populate item ở đâu (`ShopManager` hay `ItemManager.ItemsInitialize`)?
5. Cách nào ít rủi ro nhất để "có súng từ màn 1": thêm vào pool shop, hay spawn cạnh người chơi,
   hay ghi thẳng vào inventory spot?

BƯỚC 2 — sau khi tôi chọn cách, implement đúng cách đó, kèm:
- config bật/tắt + số lượng đạn ban đầu (nếu can thiệp được),
- guard master client,
- log rõ ràng khi spawn thất bại,
- mục "Đã biết" trong README: tính năng này cần host cài mod.

Nghiệm thu: màn 1 có súng dùng được; người chơi khác thấy bạn cầm súng (không desync);
vào màn 2 súng vẫn còn hoặc mất đúng như thiết kế; không crash khi host thoát.
```

---

## 10. P8 — Review + test trước khi phát hành

```text
Review toàn bộ infokit/ trước khi phát hành, dưới góc nhìn multiplayer + hiệu năng.

Trả lời từng mục Có/Không kèm file:dòng:
1. Có patch nào chạy mỗi frame mà gọi LINQ / FindObjectsOfType / string concat / GetComponent không?
2. Có RPC nào được gọi từ client không phải master không?
3. Có chỗ nào có thể null (playerAvatarScript, PunManager.instance, enemyName) mà chưa guard?
4. Có tính năng nào làm người KHÔNG cài mod bị ảnh hưởng không?
5. Config có thể nhận giá trị gây hỏng game (âm, 0, quá lớn) không?
6. Có log nào có thể spam mỗi frame không?

Sau đó viết file TEST-CHECKLIST.md gồm 6 bài test trong LO-TRINH mục 11, mỗi bài ghi rõ:
cách làm, kỳ vọng, và cách phát hiện lỗi (dòng log nào cần xem).
```

---

## 11. P9 — Đóng gói 2 package

```text
Chuẩn bị phát hành, tách thành 2 package:

A. `InfoKit` (client): F1, F3, F4, F4b, F5 — ai cũng cài được, không bắt buộc cả nhóm.
B. `GameTweaks` (gameplay): F2, F6 — host bắt buộc, cả nhóm nên giống version.

Việc cần làm:
1. Tách code F2 (và F6 nếu có) sang project `gametweaks/` dùng cùng .csproj template;
   InfoKit không được reference sang GameTweaks.
2. Mỗi package có manifest.json riêng: name khác nhau, dependencies chỉ gồm
   `BepInEx-BepInExPack-5.4.2305` (và REPOLib nếu thực sự dùng).
3. README mỗi package ghi rõ: tính năng, config, multiplayer (ai cần cài), phiên bản game đã test.
4. Chạy tools/pack-thunderstore.ps1 cho từng project, in ra nội dung 2 file zip để tôi kiểm tra.
5. In checklist upload: tạo 2 Team/package trên thunderstore.io/c/repo/create, category gợi ý
   (Mods, Quality Of Life, Tools), và nhắc bật/tắt "client-side"/"server-side" cho đúng.
```

---

## 12. Prompt debug dùng chung (khi có lỗi)

~~~~text
Mod lỗi: {{mô tả ngắn}}.

Log cuối (BepInEx/LogOutput.log):

```
{{dán 30–80 dòng quanh chỗ lỗi}}
```

Hãy:
1. Chỉ ra dòng log là nguyên nhân gốc.
2. Nêu 2 giả thuyết xếp theo xác suất + cách kiểm chứng từng cái (1 thay đổi nhỏ).
3. Đề xuất bản sửa tối thiểu (diff), ưu tiên không đổi kiến trúc.
4. Nếu do game update đổi API: chỉ ra tên cũ → cách tìm tên mới trong dnSpy, và nhắc tôi build lại
   với R.E.P.O.GameLibs.Steam mới nhất.
~~~~

---

## 13. Mẹo để AI không "sáng tác" API

| Dấu hiệu | Xử lý |
| --- | --- |
| AI viết `player.stamina` / `EnemyManager.SpawnEnemy` | Sai — dừng, dán lại bảng API ở mục 1 |
| AI đề xuất "dùng reflection cho chắc" | Chỉ chấp nhận khi đã thử cách trực tiếp và thất bại |
| AI nói "tôi nghĩ method này tồn tại" | Yêu cầu build thử ngay; lỗi CS1061 là bằng chứng |
| AI viết 5 file cùng lúc | Chia nhỏ lại: mỗi lần 1 tính năng, build, rồi mới sang cái tiếp |
