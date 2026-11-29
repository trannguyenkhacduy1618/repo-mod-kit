using System;
using HarmonyLib;

namespace InfoKit.Features;

/// <summary>
/// F2 — Mọi người khởi đầu với toàn bộ buff cấp 1.
///
/// API thật (đã đối chiếu Assembly-CSharp):
///   StatsManager.PlayerAdd(string _steamID, string _playerName)   - chạy khi 1 người vào lobby
///   StatsManager.playerUpgradeHealth / playerUpgradeStamina / playerUpgradeSpeed ...
///   PunManager.instance.UpgradePlayerHealth(string _steamID, int value)   + 12 hàm tương tự
///
/// 13 loại nâng cấp trong game:
///   Health, Energy(stamina), SprintSpeed, ExtraJump, GrabStrength, GrabRange, ThrowStrength,
///   TumbleLaunch, TumbleClimb, TumbleWings, CrouchRest, DeathHeadBattery, MapPlayerCount
///
/// LƯU Ý: đây là mod ảnh hưởng gameplay -> host bật, và mọi người nên cài cùng bản.
/// </summary>
[HarmonyPatch(typeof(StatsManager), nameof(StatsManager.PlayerAdd))]
internal static class StartUpgradesPatch
{
    [HarmonyPostfix]
    private static void Postfix(string _steamID)
    {
        if (!Plugin.StartUpgradesEnabled.Value)
        {
            return;
        }

        PunManager pun = PunManager.instance;
        if (pun == null || string.IsNullOrEmpty(_steamID))
        {
            return;
        }

        int level = Plugin.StartUpgradeLevel.Value;

        if (Plugin.StartUpgradesLogOnly.Value)
        {
            Plugin.Log.LogInfo($"[Upgrades] (LogOnly) sẽ trao {level} cấp cho 13 loại nâng cấp của player {_steamID}");
            return;
        }

        try
        {
            pun.UpgradePlayerHealth(_steamID, level);
            pun.UpgradePlayerEnergy(_steamID, level);
            pun.UpgradePlayerSprintSpeed(_steamID, level);
            pun.UpgradePlayerExtraJump(_steamID, level);
            pun.UpgradePlayerGrabStrength(_steamID, level);
            pun.UpgradePlayerGrabRange(_steamID, level);
            pun.UpgradePlayerThrowStrength(_steamID, level);
            pun.UpgradePlayerTumbleLaunch(_steamID, level);
            pun.UpgradePlayerTumbleClimb(_steamID, level);
            pun.UpgradePlayerTumbleWings(_steamID, level);
            pun.UpgradePlayerCrouchRest(_steamID, level);
            pun.UpgradeDeathHeadBattery(_steamID, level);
            pun.UpgradeMapPlayerCount(_steamID, level);

            Plugin.Log.LogInfo($"[Upgrades] đã trao cấp {level} cho {_steamID}");
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"[Upgrades] lỗi khi trao nâng cấp: {e.Message}");
        }
    }
}
