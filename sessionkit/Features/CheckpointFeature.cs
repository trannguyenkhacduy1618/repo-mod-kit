using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace SessionKit.Features;

/// <summary>
/// F8 — Checkpoint: lưu state đầu mỗi màn, thất bại thì nạp lại để chơi lại màn đó.
///
/// API thật (đã đối chiếu Assembly-CSharp, GameLibs 0.4.4):
///   StatsManager.instance.SaveGame(string fileName)
///   StatsManager.instance.LoadGame(string fileName, List&lt;string&gt; backupList)
///   StatsManager.instance.SaveFileCreate(string saveFileName = "", bool saveIsDebug = false)
///   StatsManager.instance.GetRunStatLevel() -> int
///   RunManager.instance.ChangeLevel(bool _completedLevel, bool _levelFailed, RunManager.ChangeLevelType _changeLevelType)
///   RunManager.instance.levelCurrent  (Level : ScriptableObject)  -> .name là tên màn
///   RunManager.ChangeLevelType { Normal, RunLevel, Tutorial, LobbyMenu, MainMenu, Shop, Recording }
///
/// Save của game nằm trong StatsManager: playerUpgrade*, playerHealth, playerInventorySpot*,
/// itemsPurchased, runStats, timePlayed, playerNames, saveVersion. Vì vậy checkpoint =
/// chụp lại đúng bộ dictionary đó, không cần tự serialize.
/// </summary>
internal static class CheckpointFeature
{
    /// <summary>Tên các checkpoint trong phiên hiện tại (ring buffer).</summary>
    internal static readonly List<string> Slots = new List<string>();

    internal static string LastSlot => Slots.Count > 0 ? Slots[Slots.Count - 1] : null;

    // ---------------------------------------------------------------- public

    internal static void ManualSave(string source) => SaveNow(source);

    internal static void ManualRetry(string source)
    {
        if (!Plugin.CheckpointEnabled.Value)
        {
            Plugin.Log.LogWarning("[Checkpoint] module disabled in config.");
            return;
        }

        string slot = LastSlot;
        if (slot == null)
        {
            Plugin.Log.LogWarning("[Checkpoint] no checkpoint in this session yet.");
            return;
        }

        Plugin.Instance.StartCoroutine(RestoreRoutine(slot, source));
    }

    // ----------------------------------------------------------------- core

    internal static void SaveNow(string source)
    {
        StatsManager sm = StatsManager.instance;
        if (sm == null)
        {
            Plugin.Log.LogWarning("[Checkpoint] StatsManager.instance is null - not in a run.");
            return;
        }

        int level = sm.GetRunStatLevel();
        string name = $"CKPT_L{level}";

        try
        {
            // SaveFileCreate tạo file/folder save riêng. Chỉ bật khi SaveGame ghi đè lung tung.
            if (Plugin.CreateNewSlot.Value)
            {
                sm.SaveFileCreate(name, true);
            }

            sm.SaveGame(name);

            Slots.Add(name);
            while (Slots.Count > Plugin.KeepCheckpoints.Value)
            {
                Slots.RemoveAt(0);
            }

            Plugin.Log.LogInfo($"[Checkpoint] saved '{name}' (level={level}, source={source}, slots={Slots.Count})");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[Checkpoint] SaveGame('{name}') failed: {e.GetType().Name}: {e.Message}");
        }
    }

    private static IEnumerator SaveAfterDelay()
    {
        yield return new WaitForSeconds(Plugin.SaveDelaySeconds.Value);
        SaveNow("level-start");
    }

    private static IEnumerator RestoreRoutine(string slot, string source)
    {
        Plugin.Log.LogWarning($"[Checkpoint] restoring '{slot}' (source={source})");

        StatsManager sm = StatsManager.instance;
        if (sm == null)
        {
            yield break;
        }

        try
        {
            sm.LoadGame(slot, new List<string>());
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[Checkpoint] LoadGame('{slot}') failed: {e.GetType().Name}: {e.Message}");
            yield break;
        }

        // Chờ StatsManager dựng lại dictionary trước khi đổi scene.
        yield return new WaitForSeconds(1.5f);

        RunManager rm = RunManager.instance;
        if (rm == null)
        {
            yield break;
        }

        try
        {
            rm.ChangeLevel(false, false, RunManager.ChangeLevelType.RunLevel);
            Plugin.Log.LogInfo("[Checkpoint] reloading level from checkpoint.");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[Checkpoint] ChangeLevel failed: {e.GetType().Name}: {e.Message}");
        }
    }
}

/// <summary>
/// Chặn đường "thất bại -> game over" và thay bằng "nạp lại checkpoint".
/// Đồng thời chụp checkpoint mỗi khi vào màn mới (chỉ master client, chỉ 1 lần / màn).
/// </summary>
[HarmonyPatch(typeof(RunManager), nameof(RunManager.ChangeLevel))]
internal static class ChangeLevelPatch
{
    [HarmonyPrefix]
    private static bool Prefix(bool _levelFailed)
    {
        if (!_levelFailed || !Plugin.CheckpointEnabled.Value)
        {
            return true;
        }

        if (Plugin.OnFail.Value == FailAction.LogOnly)
        {
            Plugin.Log.LogWarning(
                $"[Checkpoint] level failed -> game over (OnFail=LogOnly). last slot = {CheckpointFeature.LastSlot ?? "<none>"}");
            return true;
        }

        string slot = CheckpointFeature.LastSlot;
        if (slot == null)
        {
            Plugin.Log.LogWarning("[Checkpoint] level failed but no checkpoint -> let game over happen.");
            return true;
        }

        Plugin.Instance.StartCoroutine(RetryFromFail(slot));
        return false; // chặn game over
    }

    [HarmonyPostfix]
    private static void Postfix(bool _levelFailed, RunManager.ChangeLevelType _changeLevelType)
    {
        if (_levelFailed || !Plugin.CheckpointEnabled.Value)
        {
            return;
        }

        if (_changeLevelType != RunManager.ChangeLevelType.RunLevel && _changeLevelType != RunManager.ChangeLevelType.Shop)
        {
            return;
        }

        if (!PhotonNetwork.IsMasterClient)
        {
            return;
        }

        Plugin.Instance.StartCoroutine(SaveAfterFailSafe());
    }

    private static IEnumerator SaveAfterFailSafe()
    {
        yield return new WaitForSeconds(Plugin.SaveDelaySeconds.Value);
        CheckpointFeature.SaveNow("level-start");
    }

    private static IEnumerator RetryFromFail(string slot)
    {
        // Đợi 1 frame cho UI game over kịp đóng trước khi nạp lại.
        yield return null;
        Plugin.Log.LogWarning($"[Checkpoint] blocking game over, retrying '{slot}'.");

        StatsManager sm = StatsManager.instance;
        if (sm != null)
        {
            try
            {
                sm.LoadGame(slot, new List<string>());
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[Checkpoint] LoadGame failed: {e.GetType().Name}: {e.Message}");
            }
        }

        yield return new WaitForSeconds(1.5f);

        RunManager rm = RunManager.instance;
        if (rm == null)
        {
            yield break;
        }

        try
        {
            rm.ChangeLevel(false, false, RunManager.ChangeLevelType.RunLevel);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[Checkpoint] ChangeLevel failed: {e.GetType().Name}: {e.Message}");
        }
    }
}
