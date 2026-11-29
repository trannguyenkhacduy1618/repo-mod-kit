using System;
using System.Collections;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace SessionKit.Features;

/// <summary>
/// F7 — Late Join: cho người chơi vào giữa ván đang chạy.
///
/// Vì sao mặc định KHÔNG vào được, và cách xử lý từng nguyên nhân:
///
/// 1) Lobby bị khoá khi vào màn
///    SteamManager.LockLobby() / UnlockLobby(bool _open) / HostLobby(bool _open)
///    -> chặn LockLobby khi đang trong run (config KeepLobbyOpen).
///
/// 2) Người mới không có trong StatsManager
///    StatsManager.PlayerAdd(string steamID, string playerName) / PlayersAddAll()
///    -> gọi PlayersAddAll() phía master sau khi người mới vào room.
///
/// 3) Người mới không được đồng bộ level
///    RunManager.UpdateLevel(string _levelName, int _levelsCompleted, bool _gameOver)
///    RunManagerPUN.UpdateLevelRPC(string _levelName, int _levelsCompleted, bool _gameOver, PhotonMessageInfo _info)
///    -> gọi UpdateLevel(levelCurrent.name, levelsCompleted, gameOver).
///
/// 4) LevelGenerator là PhotonView và có cổng "chờ mọi người ready"
///    (AllPlayersReady, ModulesReadyPlayerList, EnemyReadyPlayers, SpawnedReadyPlayerList)
///    -> nếu người mới đến SAU khi generate xong, họ có thể kẹt ở trạng thái chờ.
///    Đây là rủi ro lớn nhất, chưa xử lý được nếu chưa đọc code thật (xem ghi chú trong README).
///
/// Toàn bộ phần "gọi thật" nằm sau config SyncMode = Full. Mặc định LogOnly.
/// </summary>
internal static class LateJoinFeature
{
    internal static IEnumerator SyncNewcomer()
    {
        yield return new WaitForSeconds(2f);

        RunManager rm = RunManager.instance;
        StatsManager sm = StatsManager.instance;

        if (rm == null || sm == null)
        {
            Plugin.Log.LogWarning("[LateJoin] RunManager/StatsManager null - newcomer joined outside a run.");
            yield break;
        }

        string levelName = rm.levelCurrent != null ? rm.levelCurrent.name : "<null>";
        Plugin.Log.LogInfo(
            $"[LateJoin] host state: level={levelName} completed={rm.levelsCompleted} " +
            $"gameOver={rm.gameOver} shop={rm.levelIsShop} lobbyJoin={rm.lobbyJoin} lives={rm.runLives}");

        if (Plugin.LateJoinSync.Value == SyncMode.LogOnly)
        {
            Plugin.Log.LogInfo("[LateJoin] SyncMode=LogOnly -> state not modified. " +
                               "Đặt SyncMode=Full sau khi test xong.");
            yield break;
        }

        // (2) đưa người mới vào bảng người chơi của save hiện tại
        try
        {
            sm.PlayersAddAll();
            Plugin.Log.LogInfo("[LateJoin] StatsManager.PlayersAddAll() ok.");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[LateJoin] PlayersAddAll failed: {e.GetType().Name}: {e.Message}");
        }

        yield return new WaitForSeconds(0.5f);

        // (3) đồng bộ level cho người mới
        try
        {
            if (rm.levelCurrent == null)
            {
                Plugin.Log.LogWarning("[LateJoin] levelCurrent is null -> cannot sync level name.");
                yield break;
            }

            rm.UpdateLevel(rm.levelCurrent.name, rm.levelsCompleted, rm.gameOver);
            Plugin.Log.LogInfo($"[LateJoin] RunManager.UpdateLevel('{rm.levelCurrent.name}') sent.");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[LateJoin] UpdateLevel failed: {e.GetType().Name}: {e.Message}");
        }
    }
}

/// <summary>
/// (1) Giữ lobby join được trong lúc chạy.
/// Chỉ chặn khi người dùng bật KeepLobbyOpen — mặc định vẫn khoá như game gốc.
/// </summary>
[HarmonyPatch(typeof(SteamManager), nameof(SteamManager.LockLobby))]
internal static class KeepLobbyOpenPatch
{
    [HarmonyPrefix]
    private static bool Prefix()
    {
        if (!Plugin.LateJoinEnabled.Value || !Plugin.KeepLobbyOpen.Value)
        {
            return true;
        }

        Plugin.Log.LogInfo("[LateJoin] LockLobby() blocked -> lobby stays joinable during run.");
        return false;
    }
}

/// <summary>
/// (2)+(3) Khi có người vào room, master client đồng bộ state cho họ.
/// Patch theo tên method, không khai báo tham số -> không phụ thuộc kiểu Photon.Realtime.Player.
/// </summary>
[HarmonyPatch(typeof(NetworkManager), "OnPlayerEnteredRoom")]
internal static class PlayerEnteredRoomPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        if (!Plugin.LateJoinEnabled.Value)
        {
            return;
        }

        Plugin.Log.LogInfo(
            $"[LateJoin] OnPlayerEnteredRoom (master={PhotonNetwork.IsMasterClient}, inRoom={PhotonNetwork.InRoom}).");

        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        Plugin.Instance.StartCoroutine(LateJoinFeature.SyncNewcomer());
    }
}
