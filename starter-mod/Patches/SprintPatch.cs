using HarmonyLib;

namespace ExampleMod.Patches;

/// <summary>
/// Ví dụ patch tối giản: nhân tốc độ chạy của người chơi local.
///
/// - [HarmonyPatch(typeof(X), nameof(X.Method))] chọn class + method cần can thiệp.
/// - [HarmonyPostfix] chạy SAU khi method gốc kết thúc (dùng khi muốn sửa kết quả).
/// - [HarmonyPrefix] chạy TRƯỚC method gốc (dùng khi muốn chặn/đổi tham số).
///
/// __instance = object đang gọi method, __result = giá trị trả về, ___fieldName = field private.
/// </summary>
[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.Update))]
internal static class SprintPatch
{
    [HarmonyPostfix]
    private static void Postfix(PlayerController __instance)
    {
        if (!Plugin.ModEnabled.Value)
        {
            return;
        }

        // Chỉ áp dụng cho người chơi đang ngồi máy này, tránh làm lệch vị trí
        // của người chơi khác trong phiên multiplayer.
        PlayerAvatar avatar = __instance.playerAvatarScript;
        if (avatar == null || !avatar.isLocal)
        {
            return;
        }

        __instance.SprintSpeedCurrent *= Plugin.SprintMultiplier.Value;
    }
}
