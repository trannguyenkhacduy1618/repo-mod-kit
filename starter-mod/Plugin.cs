using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace ExampleMod;

/// <summary>
/// Điểm vào (entry point) của mod. BepInEx sẽ tự gọi Awake() khi game khởi động.
/// </summary>
[BepInPlugin(Guid, ModName, ModVersion)]
public class Plugin : BaseUnityPlugin
{
    // GUID phải là duy nhất trên toàn hệ sinh thái. Đổi thành tên riêng của bạn.
    public const string Guid = "trann.examplemod";
    public const string ModName = "ExampleMod";
    public const string ModVersion = "0.1.0";

    internal static Plugin Instance { get; private set; }
    internal static ManualLogSource Log { get; private set; }

    // ---- Config (người dùng chỉnh trong BepInEx/config/trann.examplemod.cfg ----
    internal static ConfigEntry<bool> ModEnabled;
    internal static ConfigEntry<float> SprintMultiplier;

    private Harmony _harmony;

    private void Awake()
    {
        Instance = this;
        Log = Logger;

        ModEnabled = Config.Bind(
            "General",
            "Enabled",
            true,
            "Bật/tắt toàn bộ mod.");

        SprintMultiplier = Config.Bind(
            "Movement",
            "SprintMultiplier",
            1.35f,
            new ConfigDescription(
                "Hệ số nhân tốc độ chạy. 1.0 = mặc định, 3.0 = rất nhanh.",
                new AcceptableValueRange<float>(1f, 3f)));

        _harmony = new Harmony(Guid);
        _harmony.PatchAll(typeof(Plugin).Assembly);

        Log.LogInfo($"{ModName} v{ModVersion} đã nạp thành công.");
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
    }
}
