using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SessionKit;

public enum SyncMode
{
    /// <summary>Chỉ ghi log những gì SẼ gửi cho người vào trễ. Không đụng state thật.</summary>
    LogOnly = 0,

    /// <summary>Gọi thật PlayersAddAll + UpdateLevel để đồng bộ người vào trễ.</summary>
    Full = 1,
}

public enum FailAction
{
    /// <summary>Chỉ ghi log khi màn thất bại, để game over diễn ra bình thường.</summary>
    LogOnly = 0,

    /// <summary>Chặn game over và nạp lại checkpoint của màn vừa thất bại.</summary>
    RetryLevel = 1,
}

/// <summary>
/// SessionKit — 2 tính năng quản lý phiên chơi:
///   F7  Late Join   : cho người chơi vào giữa ván đang chạy.
///   F8  Checkpoint  : lưu state đầu mỗi màn, thất bại thì chơi lại màn đó.
///
/// Nguyên tắc an toàn: mọi hành vi "đụng state thật" đều mặc định TẮT (LogOnly).
/// Bật sau khi đã test theo TEST-PLAN trong LO-TRINH-PHIEN-CHOI.md.
/// </summary>
[BepInPlugin(Guid, ModName, ModVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "trann.sessionkit";
    public const string ModName = "REPO SessionKit";
    public const string ModVersion = "0.1.0";

    internal static Plugin Instance { get; private set; }
    internal static ManualLogSource Log { get; private set; }

    // ---- F7: late join ----
    internal static ConfigEntry<bool> LateJoinEnabled;
    internal static ConfigEntry<bool> KeepLobbyOpen;
    internal static ConfigEntry<SyncMode> LateJoinSync;

    // ---- F8: checkpoint ----
    internal static ConfigEntry<bool> CheckpointEnabled;
    internal static ConfigEntry<float> SaveDelaySeconds;
    internal static ConfigEntry<int> KeepCheckpoints;
    internal static ConfigEntry<FailAction> OnFail;
    internal static ConfigEntry<bool> CreateNewSlot;

    // ---- hotkey test ----
    internal static ConfigEntry<KeyCode> ManualSaveKey;
    internal static ConfigEntry<KeyCode> ManualRetryKey;

    private Harmony _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        LateJoinEnabled = Config.Bind("1. LateJoin", "Enabled", true,
            "Bật module late join (cho người vào giữa ván).");
        KeepLobbyOpen = Config.Bind("1. LateJoin", "KeepLobbyOpen", false,
            "true = chặn SteamManager.LockLobby() để lobby vẫn join được khi đang chạy. " +
            "CẢNH BÁO: lobby public sẽ có người lạ vào giữa ván. Chỉ bật khi chơi nhóm kín.");
        LateJoinSync = Config.Bind("1. LateJoin", "SyncMode", SyncMode.LogOnly,
            "LogOnly = chỉ log state sẽ đồng bộ. Full = gọi thật PlayersAddAll + UpdateLevel.");

        CheckpointEnabled = Config.Bind("2. Checkpoint", "Enabled", true,
            "Bật module checkpoint.");
        SaveDelaySeconds = Config.Bind("2. Checkpoint", "SaveDelaySeconds", 6f,
            new ConfigDescription("Chờ bao lâu sau khi vào màn mới lưu (để stats sync xong).",
                new AcceptableValueRange<float>(1f, 30f)));
        KeepCheckpoints = Config.Bind("2. Checkpoint", "KeepCheckpoints", 3,
            new ConfigDescription("Số checkpoint giữ lại trong phiên (ring buffer).",
                new AcceptableValueRange<int>(1, 10)));
        OnFail = Config.Bind("2. Checkpoint", "OnFail", FailAction.LogOnly,
            "LogOnly = chỉ log khi màn thất bại. RetryLevel = chặn game over, nạp lại checkpoint.");
        CreateNewSlot = Config.Bind("2. Checkpoint", "CreateNewSlot", false,
            "true = gọi SaveFileCreate trước khi SaveGame (tạo file save riêng). " +
            "false = ghi đè lên save hiện tại. Thử false trước, đổi nếu file bị lẫn.");

        ManualSaveKey = Config.Bind("3. Hotkeys", "ManualSave", KeyCode.F5,
            "Phím lưu checkpoint thủ công (để test nhanh). None = tắt.");
        ManualRetryKey = Config.Bind("3. Hotkeys", "ManualRetry", KeyCode.F9,
            "Phím nạp lại checkpoint gần nhất (để test nhanh). None = tắt.");

        _harmony = new Harmony(Guid);
        _harmony.PatchAll(typeof(Plugin).Assembly);

        Log.LogInfo($"{ModName} v{ModVersion} loaded.");
        Log.LogInfo($"[LateJoin] enabled={LateJoinEnabled.Value} keepLobbyOpen={KeepLobbyOpen.Value} sync={LateJoinSync.Value}");
        Log.LogInfo($"[Checkpoint] enabled={CheckpointEnabled.Value} delay={SaveDelaySeconds.Value}s onFail={OnFail.Value}");
    }

    private void Update()
    {
        if (ManualSaveKey.Value != KeyCode.None && Input.GetKeyDown(ManualSaveKey.Value))
        {
            Features.CheckpointFeature.ManualSave("hotkey");
        }

        if (ManualRetryKey.Value != KeyCode.None && Input.GetKeyDown(ManualRetryKey.Value))
        {
            Features.CheckpointFeature.ManualRetry("hotkey");
        }
    }

    private void OnDestroy() => _harmony?.UnpatchSelf();
}
