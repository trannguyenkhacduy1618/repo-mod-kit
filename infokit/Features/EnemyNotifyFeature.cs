using HarmonyLib;
using InfoKit.Data;
using InfoKit.UI;
using UnityEngine;

namespace InfoKit.Features;

/// <summary>
/// F3 — Thông báo khi quái spawn, khi có người chết, khi có người hồi sinh.
///
/// API thật (đã đối chiếu Assembly-CSharp):
///   EnemyParent.Spawn()                     - quái xuất hiện (Postfix)
///   EnemyParent.Despawn()                   - quái rời đi
///   EnemyParent.enemyName (string)          - tên quái dùng để tra bảng mô tả
///   PlayerAvatar.PlayerDeath(int enemyIndex)
///   PlayerAvatar.Revive(bool revivedByTruck)
///
/// Đây là mod client-side: chỉ hiện thông báo trên máy bạn, không gửi RPC.
/// </summary>
[HarmonyPatch(typeof(EnemyParent), nameof(EnemyParent.Spawn))]
internal static class EnemySpawnNotifyPatch
{
    [HarmonyPostfix]
    private static void Postfix(EnemyParent __instance)
    {
        if (!Plugin.NotifyEnabled.Value || !Plugin.NotifySpawn.Value)
        {
            return;
        }

        string name = SafeName(__instance);
        EnemyInfo info = EnemyInfoRegistry.Get(name);
        EnemyInfoRegistry.MarkSeen(info);

        HudRoot.Toast($"⚠ {info.Display} xuất hiện", new Color(1f, 0.72f, 0.2f), Plugin.NotifySeconds.Value);
        Plugin.Log.LogInfo($"[Spawn] {name}");
    }

    internal static string SafeName(EnemyParent parent)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(parent.enemyName))
            {
                return parent.enemyName.Trim();
            }
        }
        catch
        {
            // bỏ qua - một số prefab chưa Setup() xong
        }

        return parent.name.Replace("(Clone)", string.Empty).Trim();
    }
}

[HarmonyPatch(typeof(PlayerAvatar), nameof(PlayerAvatar.PlayerDeath))]
internal static class PlayerDeathNotifyPatch
{
    [HarmonyPostfix]
    private static void Postfix(PlayerAvatar __instance)
    {
        if (!Plugin.NotifyEnabled.Value || !Plugin.NotifyDeath.Value)
        {
            return;
        }

        string who = SafePlayerName(__instance);
        HudRoot.Toast($"☠ {who} đã gục ngã", new Color(1f, 0.35f, 0.35f), Plugin.NotifySeconds.Value);
    }

    internal static string SafePlayerName(PlayerAvatar avatar)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(avatar.playerName))
            {
                return avatar.playerName;
            }
        }
        catch
        {
        }

        return "Một người chơi";
    }
}

[HarmonyPatch(typeof(PlayerAvatar), nameof(PlayerAvatar.Revive))]
internal static class PlayerReviveNotifyPatch
{
    [HarmonyPostfix]
    private static void Postfix(PlayerAvatar __instance)
    {
        if (!Plugin.NotifyEnabled.Value || !Plugin.NotifyRespawn.Value)
        {
            return;
        }

        HudRoot.Toast($"✚ {PlayerDeathNotifyPatch.SafePlayerName(__instance)} đã hồi sinh",
            new Color(0.4f, 1f, 0.6f), Plugin.NotifySeconds.Value);
    }
}
