# Changelog

## 0.1.0

- F1: giảm hao năng lượng (`PlayerController.EnergySprintDrain`), có config hệ số.
- F2: trao 13 loại nâng cấp cấp 1 khi người chơi vào lobby (`StatsManager.PlayerAdd` + `PunManager.UpgradePlayer*`),
  mặc định chỉ log (`LogOnly = true`).
- F3: thông báo spawn quái (`EnemyParent.Spawn`), người chết (`PlayerAvatar.PlayerDeath`),
  hồi sinh (`PlayerAvatar.Revive`).
- F4: bar kỹ năng quái (IMGUI), dữ liệu mẫu 12 quái, tự tạo card cho quái chưa có mô tả.
- Chưa có: mini map, súng từ màn 1.
