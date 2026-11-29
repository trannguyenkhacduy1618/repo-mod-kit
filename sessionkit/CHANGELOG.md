# Changelog

## 0.1.0

- Khung mod `SessionKit` với 2 module tách biệt: LateJoin (F7) và Checkpoint (F8).
- F7: chặn `SteamManager.LockLobby()`, đồng bộ người mới qua `StatsManager.PlayersAddAll()`
  và `RunManager.UpdateLevel()` — mặc định `SyncMode = LogOnly`.
- F8: tự lưu checkpoint đầu mỗi màn (`StatsManager.SaveGame`), chặn game over và nạp lại
  checkpoint khi thất bại — mặc định `OnFail = LogOnly`.
- Hotkey test: `F5` lưu tay, `F9` nạp lại.
- Build sạch với `R.E.P.O.GameLibs.Steam`, không warning.
