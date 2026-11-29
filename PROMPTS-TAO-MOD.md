# Bộ prompt tạo mod R.E.P.O. (copy & dán)

Bộ prompt này dùng với AI agent có quyền đọc/ghi file trong repo (WorkBuddy, Cursor, Claude Code, Codex…).
Mỗi prompt đã có sẵn ngữ cảnh kỹ thuật đúng của R.E.P.O. nên AI không cần "đoán" nữa.

---

## 0. Cách dùng

1. Dán **KHỐI NGỮ CẢNH** (mục 1) một lần vào đầu cuộc trò chuyện, hoặc lưu thành `AGENTS.md` trong repo.
2. Chạy lần lượt prompt 01 → 10. Mỗi prompt là một việc nhỏ, có tiêu chí nghiệm thu rõ ràng.
3. Sau mỗi prompt: **build lại** (`dotnet build`) rồi mới đi tiếp. Đừng để AI viết 5 file rồi mới build.

Nguyên tắc vàng khi prompt AI làm mod:

| Nên | Không nên |
| --- | --- |
| Đưa tên class/method **thật** (copy từ dnSpy) | Để AI tự bịa tên hàm game |
| Yêu cầu build + sửa lỗi ngay trong prompt | Nhận code rồi tự sửa bằng tay |
| Chia nhỏ: patch → config → UI → đóng gói | Một prompt "làm hết mọi thứ" |
| Nêu rõ "client-side hay server-side" | Bỏ qua yếu tố multiplayer |

---

## 1. KHỐI NGỮ CẢNH (dán đầu phiên)

```text
BỐI CẢNH KỸ THUẬT — MOD R.E.P.O. (bắt buộc tuân thủ)

Game: R.E.P.O. (semiwork), Unity, Mono, Early Access, build PC/Steam.
Mod loader: BepInEx 5.4.23.5 (BepInExPack 5.4.2305). KHÔNG dùng BepInEx 6/IL2CPP.
Patch: HarmonyX ([HarmonyPatch], Prefix/Postfix/Transpiler), có thể truy cập private nhờ Publicize.
Thư viện nội dung: REPOLib 4.5.1 ("Zehs-REPOLib-4.5.1") khi cần item/quái/level/upgrade mới.
Ngôn ngữ: C#, TargetFramework netstandard2.1, LangVersion latest.
Build: dotnet build; gói NuGet R.E.P.O.GameLibs.Steam cung cấp assembly game (không cần cài game).
Phát hành: Thunderstore (thunderstore.io/c/repo). KHÔNG có Steam Workshop.
Cài đặt cho người chơi: r2modman / Gale (1 click sau khi upload).

Quy ước code trong repo này:
- Một class Plugin duy nhất gắn [BepInPlugin(guid, name, version)].
- Mọi thứ người dùng chỉnh được đặt trong Config.Bind(...), có mô tả tiếng Việt hoặc tiếng Anh rõ ràng.
- Patch đặt trong thư mục Patches/, mỗi file một nhóm logic, có comment giải thích.
- Không hard-code đường dẫn tuyệt đối, không dùng Thread.Sleep, không log mỗi frame.
- Không bịa API: nếu không chắc một field/method tồn tại, phải kiểm tra bằng cách build thử
  hoặc yêu cầu tôi xác nhận từ dnSpy. Nếu build lỗi CS1061/CS0117 → dừng lại và báo tôi.

Ràng buộc multiplayer:
- Mod client-side: chỉ ảnh hưởng máy local, phải kiểm tra isLocal trước khi sửa người chơi.
- Mod content: mọi client phải cài cùng version; mọi thay đổi mạng phải qua REPOLib/PhotonView.RPC.
```

---

## 2. Prompt 01 — Chốt ý tưởng & phạm vi

```text
Bạn là kỹ sư mod Unity có kinh nghiệm mod R.E.P.O. và Lethal Company.

Ý tưởng thô của tôi: "{{ví dụ: mod giúp nhìn thấy tổng giá trị hàng đang có trong xe, cập nhật realtime}}".

Hãy giúp tôi biến nó thành spec kỹ thuật trước khi viết code:

1. Xác định mod này là CLIENT-SIDE hay CONTENT/SERVER-SIDE, và giải thích ngắn gọn vì sao.
   Nếu content-side, nêu rõ cần REPOLib hay không.
2. Liệt kê 3–5 class/hệ thống trong game nhiều khả năng phải can thiệp (tên class thật của R.E.P.O.,
   ví dụ PlayerController, PhysGrabber, ItemAttributes, RoundDirector, StatsManager, PunManager).
   Ghi rõ "cần xác minh trong dnSpy" ở chỗ bạn không chắc.
3. Chỉ ra rủi ro multiplayer của ý tưởng này (desync, kick, ảnh hưởng người không cài mod).
4. Đề xuất phạm vi MVP: tính năng tối thiểu chạy được trong 1 buổi, và danh sách "để sau".
5. Đặt tên mod + GUID đề xuất (dạng author.modname) + 3 ý cho icon 256x256.

Xuất ra bảng Markdown gọn, không viết code ở bước này.
```

---

## 3. Prompt 02 — Khởi tạo project chuẩn

```text
Tạo cho tôi một project mod R.E.P.O. hoàn chỉnh trong thư mục hiện tại, tên mod "{{MyRepoMod}}",
tác giả "{{TenCuaBan}}".

Yêu cầu:
- Dùng template chính thức nếu có: `dotnet new install Linkoid.Repo.Plugin.Templates` rồi
  `dotnet new repoharmony -n {{MyRepoMod}} -A {{TenCuaBan}}`.
  Nếu template không cài được, tự tạo .csproj thủ công với:
  TargetFramework netstandard2.1, BepInEx.Core 5.*, Linkoid.Repo.Plugin.Build *, R.E.P.O.GameLibs.Steam *-* (Publicize=true),
  và 3 NuGet source: api.nuget.org, nuget.bepinex.dev, nuget.windows10ce.com.
- Tắt tự động copy sang BepInEx/plugins khi build (CopyFilesToPluginOutputDirectoryOnBuild=false)
  để project chạy được trên máy chưa cài game.
- Tạo sẵn: Plugin.cs (có Config.Bind mẫu), thư mục Patches/, manifest.json, README.md, CHANGELOG.md,
  icon.png 256x256 (tạo bằng script, nền tối, chữ trắng).
- manifest.json theo đúng chuẩn Thunderstore: name chỉ chữ/số/gạch dưới, version semver,
  dependencies ["BepInEx-BepInExPack-5.4.2305"].

Sau khi tạo xong: chạy `dotnet build` và báo kết quả. Nếu có lỗi, sửa cho tới khi build sạch.
Cuối cùng in ra cây thư mục và giải thích 1 dòng cho mỗi file.
```

---

## 4. Prompt 03 — Tìm điểm can thiệp (quan trọng nhất)

```text
Tôi cần tìm đúng hàm để patch cho tính năng: "{{mô tả tính năng}}".

Cách làm việc:
1. Nếu trong repo có Assembly-CSharp.dll (hoặc GameLibs), hãy liệt kê các class liên quan
   và các method/field khả nghi. Nếu có `ilspycmd` (dotnet tool install -g ilspycmd),
   dùng nó để decompile class cần xem: `ilspycmd -t PlayerController <Assembly-CSharp.dll>`.
2. Với mỗi ứng viên, nói rõ: patch vào đâu (class.method), kiểu patch (Prefix/Postfix/Transpiler),
   lý do, và rủi ro (gọi mỗi frame? chạy trên mọi player? có [PunRPC]?).
3. Chấm điểm 3 phương án theo: độ đơn giản, độ an toàn multiplayer, khả năng sống sót qua game update.
4. Đề xuất phương án chính + phương án dự phòng.

Tuyệt đối không viết code patch ở bước này. Chỉ báo cáo.
Nếu không tìm được thông tin, nói thẳng "cần bạn mở dnSpyEx và dán code của class X" thay vì đoán.
```

---

## 5. Prompt 04 — Viết patch chính

```text
Viết patch cho tính năng "{{mô tả}}", dùng đúng điểm can thiệp đã chốt:
- Class: {{PlayerController}}
- Method: {{Update}}
- Kiểu patch: {{Postfix}}

Ràng buộc:
- Chỉ sửa người chơi local: kiểm tra `__instance.playerAvatarScript is { isLocal: true }` (hoặc tương đương).
- Đọc giá trị từ Config, không hard-code; có guard `if (!Plugin.ModEnabled.Value) return;`.
- Không log trong hàm chạy mỗi frame (nếu cần debug, log 1 lần trong Awake).
- Không dùng reflection thủ công nếu Publicize đã cho truy cập trực tiếp.
- Bọc try/catch nếu thao tác có thể null, và log lỗi bằng Logger.LogWarning, không throw.
- Comment tiếng Việt cho từng bước, ngắn gọn.

Sau khi viết: chạy `dotnet build`. Nếu lỗi CS1061/CS0117 (sai tên field/method), KHÔNG tự bịa tên khác —
hãy in ra danh sách thành viên thật mà compiler gợi ý và hỏi tôi chọn.
Cuối cùng giải thích luồng chạy của patch trong 5 dòng.
```

---

## 6. Prompt 05 — Config, keybind, HUD

```text
Bổ sung cho mod hiện tại:

1. Config đầy đủ trong Plugin.Awake():
   - "General/Enabled" (bool)
   - các tham số số của tính năng, có AcceptableValueRange hợp lý
   - "Controls/ToggleKey" kiểu KeyboardShortcut (mặc định {{F8}}), cho phép người dùng đổi phím
2. Xử lý phím bằng KeyboardShortcut.IsDown() trong Update của Plugin (không patch thêm hàm game).
3. Nếu mod cần HUD: dùng OnGUI hoặc một GameObject riêng, KHÔNG sửa UI gốc của game.
   - HUD phải: bật/tắt được, không chiếm focus chuột, không hiện khi đang ở menu chính.
4. Cập nhật README.md: bảng config (key | mặc định | ý nghĩa) + cách đổi phím.

Build lại và xác nhận không có warning mới.
```

---

## 7. Prompt 06 — Mod nội dung với REPOLib

```text
Tôi muốn thêm nội dung mới: "{{ví dụ: một món hàng giá trị cao xuất hiện ngẫu nhiên}}".

Dùng REPOLib 4.5.1 (API C#), tham chiếu qua NuGet `Zehs.REPOLib` và khai báo
[BepInDependency("REPOLib", BepInDependency.DependencyFlags.HardDependency)].

Yêu cầu:
1. Giải thích trước khi code: cần đăng ký những gì (network prefab / item / valuable / upgrade),
   thứ tự đăng ký, và thời điểm đăng ký (Awake hay Start) để không lỗi khi join lobby.
2. Code đăng ký tối thiểu, có comment, không copy nguyên ví dụ của wiki nếu không khớp phiên bản.
3. Nêu rõ: mod này là CONTENT-SIDE → mọi người trong lobby phải cài cùng version.
   Thêm cảnh báo trong README và trong log lúc load.
4. Nếu cần asset (model, icon, sound), nói rõ asset nào phải tạo trong Unity Editor
   và cách đóng gói bundle — đừng giả vờ làm được bằng C# thuần.

Nếu bạn không chắc API của REPOLib 4.x, hãy nói rõ và yêu cầu tôi dán lại trang docs tương ứng,
thay vì viết code dựa trên phỏng đoán.
```

---

## 8. Prompt 07 — Debug từ log

~~~~text
Mod của tôi {{không chạy / crash / bị kick khi vào lobby}}.

Đây là log (BepInEx/LogOutput.log, phần cuối):

```
{{dán 30–80 dòng log quanh chỗ lỗi}}
```

Và đây là code liên quan:

```
{{dán file patch/plugin}}
```

Hãy:
1. Chỉ ra dòng log nào là nguyên nhân gốc (không liệt kê mọi dòng).
2. Giải thích lỗi bằng ngôn ngữ dễ hiểu, kèm tên exception.
3. Đưa ra 2 giả thuyết khả dĩ nhất, xếp theo xác suất, và cách kiểm chứng từng cái (1 lệnh hoặc 1 thay đổi nhỏ).
4. Đề xuất bản sửa tối thiểu, kèm diff.
5. Nếu lỗi do game update đổi API, chỉ ra cách tìm tên mới trong dnSpy.
~~~~

---

## 9. Prompt 08 — Review an toàn multiplayer

```text
Review toàn bộ mod trong repo này dưới góc nhìn multiplayer của R.E.P.O. (Photon PUN2).

Checklist bắt buộc, trả lời từng mục Có/Không + bằng chứng (file:dòng):
1. Có chỗ nào sửa trạng thái của player KHÁC mà không kiểm tra isLocal không?
2. Có patch nào chạy trên mọi client nhưng chỉ host mới nên chạy không?
3. Có thay đổi dữ liệu được đồng bộ (vị trí, máu, item, tiền) mà không qua RPC/REPOLib không?
4. Nếu người chơi khác KHÔNG cài mod, lobby có bị lỗi/kick không? (mô phỏng bằng lập luận)
5. Có chỗ nào gây lag do chạy mỗi frame với LINQ/FindObjectsOfType/string concat không?
6. Config có thể làm mod vô tình phá game (giá trị âm, null) không?

Sau đó: đề xuất patch sửa cho các mục fail, ưu tiên mục 1–3.
```

---

## 10. Prompt 09 — Đóng gói & phát hành Thunderstore

```text
Chuẩn bị phát hành mod này lên Thunderstore.

1. Kiểm tra manifest.json: name hợp lệ (chữ/số/gạch dưới, không dấu cách), version semver,
   dependencies đúng format Author-Package-Version và chỉ gồm thứ thực sự cần.
2. Kiểm tra icon.png đúng 256x256, README.md và CHANGELOG.md không rỗng.
3. Viết README.md theo cấu trúc chuẩn của một trang mod:
   - 1 câu mô tả mod làm gì
   - Tính năng (gạch đầu dòng)
   - Cài đặt (1 click qua mod manager + cách thủ công)
   - Cấu hình (bảng key | mặc định | ý nghĩa)
   - Multiplayer: ai cần cài, có cần cùng version không
   - Tương thích: phiên bản R.E.P.O. đã test
   - Lỗi đã biết
4. Đóng gói bằng tools/pack-thunderstore.ps1, sau đó liệt kê nội dung file zip sinh ra
   và xác nhận cấu trúc đúng (metadata + dll ở gốc zip, không có thư mục bao).
5. In ra checklist 5 bước upload thủ công trên thunderstore.io/c/repo/create.

Viết README bằng tiếng Anh (cộng đồng quốc tế), giữ phần giải thích cho tôi bằng tiếng Việt.
```

---

## 11. Prompt 10 — Bảo trì khi game update

```text
R.E.P.O. vừa cập nhật lên phiên bản mới và mod của tôi {{crash khi load / không còn tác dụng}}.

Hãy:
1. Cập nhật R.E.P.O.GameLibs.Steam lên bản mới nhất (`dotnet restore` với version "*-*"),
   build lại và báo lỗi compile nếu có.
2. Với mỗi lỗi CS1061/CS0117, xác định field/method nào đã đổi tên hoặc bị xoá,
   đề xuất tên thay thế (nếu suy luận được) hoặc yêu cầu tôi kiểm tra trong dnSpy.
3. Kiểm tra các thay đổi hành vi (không phải lỗi compile): hàm bị gọi ở thời điểm khác,
   thêm kiểm tra null, đổi kiểu dữ liệu — những thứ build vẫn qua nhưng chạy sai.
4. Tăng version theo semver (PATCH nếu chỉ fix tương thích), thêm mục CHANGELOG,
   và ghi rõ "Yêu cầu R.E.P.O. >= X.Y.Z" trong README.
```

---

## 12. Mẫu prompt "xấu → tốt"

**Xấu**
```text
Làm mod R.E.P.O. tăng tốc độ chạy.
```

**Tốt**
```text
Trong repo mod R.E.P.O. hiện tại (BepInEx 5, HarmonyX, netstandard2.1), thêm tính năng
nhân tốc độ chạy cho người chơi local.

Điểm can thiệp đã xác minh: PlayerController.Update (Postfix), field SprintSpeedCurrent (float),
PlayerController.playerAvatarScript → PlayerAvatar.isLocal (bool).

Yêu cầu: config "Movement/SprintMultiplier" (1.0–3.0, mặc định 1.35), guard Enabled,
chỉ áp dụng khi isLocal, không log mỗi frame, comment tiếng Việt.

Nghiệm thu: `dotnet build` sạch; bật mod thì tốc độ tăng rõ; tắt mod thì về bình thường;
vào lobby 2 người, người kia không bị ảnh hưởng.
```

Khác biệt: prompt tốt **đã trả lời trước** những câu AI sẽ hỏi (patch ở đâu, kiểu gì, ràng buộc gì,
thế nào là xong), nên AI không phải đoán — và bạn không phải sửa lại 200 dòng code sai.
