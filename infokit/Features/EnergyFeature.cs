using HarmonyLib;
using UnityEngine;

namespace InfoKit.Features;

/// <summary>
/// F1 — Giảm độ hao năng lượng khi chạy.
///
/// API thật (đã đối chiếu Assembly-CSharp):
///   PlayerController.EnergySprintDrain  (float)  - lượng năng lượng tiêu mỗi nhịp chạy
///   PlayerController.EnergyStart        (float)  - năng lượng tối đa
///   PlayerController.EnergyCurrent      (float)
///   PlayerController.sprintRechargeTime (float)  - thời gian hồi
///
/// Patch vào Start (chạy 1 lần / người chơi) thay vì Update (chạy mỗi frame) để không tốn CPU.
/// </summary>
[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.Start))]
internal static class EnergyDrainPatch
{
    [HarmonyPostfix]
    private static void Postfix(PlayerController __instance)
    {
        if (!Plugin.EnergyEnabled.Value)
        {
            return;
        }

        PlayerAvatar avatar = __instance.playerAvatarScript;
        if (avatar == null || !avatar.isLocal)
        {
            return;
        }

        float multiplier = Plugin.EnergyDrainMultiplier.Value;
        float original = __instance.EnergySprintDrain;
        __instance.EnergySprintDrain = original * multiplier;

        Plugin.Log.LogInfo($"[Energy] drain {original:0.###} -> {__instance.EnergySprintDrain:0.###} (x{multiplier:0.##})");
    }
}
