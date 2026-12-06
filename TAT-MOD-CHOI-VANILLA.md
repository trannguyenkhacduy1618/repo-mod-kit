# Tắt hết mod để chơi vanilla với người khác

Mục tiêu: vào lobby của người **không cài mod** mà không bị kick, không desync, và **không mất**
công sức mod đã cài.

---

## Nguyên tắc: chỉ cần tắt 1 file, không cần xoá gì

R.E.P.O. không có Steam Workshop. Toàn bộ mod được nạp qua **BepInEx**, và BepInEx được kích hoạt
bằng một file proxy đặt ở thư mục gốc game:

```
REPO\
├── winhttp.dll          ← công tắc tổng. Không có file này = không mod nào chạy
├── doorstop_config.ini
├── REPO.exe
└── BepInEx\
    ├── plugins\         ← các mod .dll nằm ở đây
    ├── config\          ← config của mod
    └── LogOutput.log
```

Đổi tên `winhttp.dll` → `winhttp.dll.disabled` là **tắt sạch toàn bộ mod**, kể cả mod bạn tự build.
Đổi lại tên là mod hoạt động lại. Không cần xoá `BepInEx\plugins`, không mất config.

---

## Cách 1 — Bạn dùng r2modman / Gale (khuyên dùng)

Không đụng gì vào file game. Mỗi profile là một bộ mod riêng.

1. Mở r2modman → chọn game **R.E.P.O.**
2. Tạo một profile mới tên `Vanilla`, **không cài mod nào** (chỉ có `BepInExPack` là dependency bắt buộc).
3. Khi cần chơi với nhóm không mod: chọn profile `Vanilla` → bấm **Start vanilla**
   (nút này bỏ qua cả BepInEx, sạch tuyệt đối).
4. Khi cần test mod: chuyển lại profile `Mod Dev` → **Start modded**.

Đây là cách duy nhất **không có rủi ro làm hỏng thư mục game**.

---

## Cách 2 — Bạn cài BepInEx trực tiếp vào thư mục game

Dùng script có sẵn trong repo:

```bash
# xem đang bật hay tắt, và có những mod gì
powershell -ExecutionPolicy Bypass -File tools/toggle-mods.ps1 -Action Status

# tắt hết mod (đổi tên winhttp.dll -> winhttp.dll.disabled)
powershell -ExecutionPolicy Bypass -File tools/toggle-mods.ps1 -Action Off

# bật lại
powershell -ExecutionPolicy Bypass -File tools/toggle-mods.ps1 -Action On
```

Script tự tìm thư mục game qua registry Steam + `libraryfolders.vdf`. Nếu không tìm thấy, truyền tay:

```bash
powershell -ExecutionPolicy Bypass -File tools/toggle-mods.ps1 -Action Off -GamePath "D:\Steam\steamapps\common\REPO"
```

Sau khi `-Action Off`: vào Steam bấm **Play** là chơi vanilla. Không cần verify, không cần cài lại.

---

## Cách 3 — Làm tay (không cần script)

1. Mở thư mục game: Steam → chuột phải R.E.P.O. → **Manage** → **Browse local files**.
2. Đổi tên `winhttp.dll` thành `winhttp.dll.disabled`.
   Nếu không có `winhttp.dll` mà có `version.dll` thì đổi tên file đó.
3. Xong. Bật lại bằng cách đổi tên ngược lại.

---

## Những điều **đừng** làm

| Đừng | Vì sao |
|---|---|
| Xoá cả thư mục `BepInEx\` | Mất config, mất luôn `LogOutput.log` để debug. Đổi tên `winhttp.dll` là đủ |
| Dùng "Verify integrity of game files" để gỡ mod | Steam chỉ khôi phục file gốc bị thiếu/hỏng, **không xoá** file lạ như `winhttp.dll`. Verify xong mod vẫn còn |
| Cài lại game để "sạch mod" | Không cần thiết, và mất thời gian tải lại |
| Xoá `BepInEx\plugins` | Không cần. Mod không nạp khi thiếu `winhttp.dll` |

---

## Chơi chung thì cái gì thật sự gây kick?

R.E.P.O. không có cơ chế chặn client mod. Nhưng thực tế:

| Tình huống | Kết quả |
|---|---|
| Bạn vanilla, host vanilla | ✅ Bình thường |
| Bạn có mod **client-side** (InfoKit: minimap, thông báo, bar quái), host vanilla | ⚠️ Thường vào được, nhưng có thể lệch hiển thị. Không nên |
| Bạn có mod **đụng gameplay** (buff, súng, checkpoint), host vanilla | ❌ Dễ desync / bị kick khi chuyển màn |
| Bạn có mod **thêm nội dung** (item, quái, level), host không có | ❌ Kick hoặc lỗi ngay khi vào |
| Cả hai bên có mod **cùng version** | ✅ Bình thường |
| Cả hai bên có mod **lệch version** | ❌ Kick |

Quy tắc thực dụng: **lobby vanilla thì client cũng phải vanilla.** Đừng cố "chỉ bật mod nhẹ" —
tiết kiệm 30 giây mà mất cả ván.

---

## Nếu vẫn bị kick sau khi đã tắt mod

Kiểm tra theo thứ tự:

1. `-Action Status` xem còn file proxy nào không (có thể bạn có cả `winhttp.dll` và `version.dll`).
2. Kiểm tra bạn đang chạy game qua **mod manager** chứ không phải Steam — nếu qua r2modman thì phải
   bấm **Start vanilla**, tắt file trong thư mục game không có tác dụng.
3. Xem `BepInEx\LogOutput.log` có ghi mod nào vẫn nạp không (dòng `Loading [...]`).
4. Nếu bạn đang dùng **bản game lệch version** với host (Steam chưa update) → đó là nguyên nhân,
   không phải mod. `NetworkConnect` có nhánh xử lý `disconnectedCauseVersionLocalized`.
