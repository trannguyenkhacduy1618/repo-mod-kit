using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace InfoKit;

/// <summary>
/// Khung chung cho mod "InfoKit": gom 3 tính năng client/server nhẹ.
/// Mini map và súng màn 1 là giai đoạn sau — xem LO-TRINH trong repo.
/// </summary>
[BepInPlugin(Guid, ModName, ModVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "trann.infokit";
    public const string ModName = "REPO InfoKit";
    public const string ModVersion = "0.1.0";

    internal static Plugin Instance { get; private set; }
    internal static ManualLogSource Log { get; private set; }

    // ---- F1: giảm hao năng lượng ----
    internal static ConfigEntry<bool> EnergyEnabled;
    internal static ConfigEntry<float> EnergyDrainMultiplier;

    // ---- F2: mọi người khởi đầu với buff cấp 1 ----
    internal static ConfigEntry<bool> StartUpgradesEnabled;
    internal static ConfigEntry<int> StartUpgradeLevel;
    internal static ConfigEntry<bool> StartUpgradesLogOnly;

    // ---- F3: thông báo spawn / chết / hồi sinh ----
    internal static ConfigEntry<bool> NotifyEnabled;
    internal static ConfigEntry<bool> NotifySpawn;
    internal static ConfigEntry<bool> NotifyDeath;
    internal static ConfigEntry<bool> NotifyRespawn;
    internal static ConfigEntry<float> NotifySeconds;

    // ---- F4: bar kỹ năng quái ----
    internal static ConfigEntry<bool> EnemyBarEnabled;
    internal static ConfigEntry<int> EnemyBarMaxCards;

    private Harmony _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        EnergyEnabled = Config.Bind("1. Energy", "Enabled", true, "Giảm tốc độ hao năng lượng khi chạy.");
        EnergyDrainMultiplier = Config.Bind("1. Energy", "DrainMultiplier", 0.5f,
            new ConfigDescription("Hệ số hao năng lượng. 0.5 = hao một nửa, 0 = không hao.",
                new AcceptableValueRange<float>(0f, 2f)));

        StartUpgradesEnabled = Config.Bind("2. StartUpgrades", "Enabled", true,
            "Trao toàn bộ nâng cấp cấp 1 cho mọi người khi vào lobby.");
        StartUpgradeLevel = Config.Bind("2. StartUpgrades", "Level", 1,
            new ConfigDescription("Cấp trao cho mỗi loại nâng cấp.", new AcceptableValueRange<int>(1, 5)));
        StartUpgradesLogOnly = Config.Bind("2. StartUpgrades", "LogOnly", true,
            "true = chỉ ghi log, KHÔNG trao thật. Bật false sau khi đã test kỹ.");

        NotifyEnabled = Config.Bind("3. Notify", "Enabled", true, "Bật thông báo trên HUD.");
        NotifySpawn = Config.Bind("3. Notify", "ShowSpawn", true, "Thông báo khi quái spawn.");
        NotifyDeath = Config.Bind("3. Notify", "ShowDeath", true, "Thông báo khi có người chết.");
        NotifyRespawn = Config.Bind("3. Notify", "ShowRespawn", true, "Thông báo khi có người hồi sinh.");
        NotifySeconds = Config.Bind("3. Notify", "Seconds", 4f,
            new ConfigDescription("Thời gian hiện mỗi thông báo (giây).",
                new AcceptableValueRange<float>(1f, 10f)));

        EnemyBarEnabled = Config.Bind("4. EnemyBar", "Enabled", true, "Hiện bar kỹ năng quái ở góc màn hình.");
        EnemyBarMaxCards = Config.Bind("4. EnemyBar", "MaxCards", 6,
            new ConfigDescription("Số ô tối đa hiển thị.", new AcceptableValueRange<int>(2, 12)));

        _harmony = new Harmony(Guid);
        _harmony.PatchAll(typeof(Plugin).Assembly);

        UI.HudRoot.Ensure();
        Log.LogInfo($"{ModName} v{ModVersion} loaded.");
    }

    private void OnDestroy() => _harmony?.UnpatchSelf();
}
