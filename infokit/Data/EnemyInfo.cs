using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfoKit.Data;

/// <summary>
/// Thông tin hiển thị cho 1 loại quái: tên, mô tả cách tấn công, màu nhận diện.
/// </summary>
public sealed class EnemyInfo
{
    public string Key;
    public string Display;
    public string Attack;
    public Color Tint = Color.white;

    public EnemyInfo(string key, string display, string attack, Color tint)
    {
        Key = key;
        Display = display;
        Attack = attack;
        Tint = tint;
    }
}

/// <summary>
/// Bảng tra cứu quái -> mô tả kỹ năng.
///
/// CÁCH LÀM ĐÚNG: bật log (xem README), vào game một ván, đọc LogOutput.log để lấy đúng chuỗi
/// EnemyParent.enemyName của từng con, rồi thêm vào bảng dưới đây.
/// Key KHÔNG khớp thì mod vẫn chạy: nó tạo card mặc định với tên lấy từ game và mô tả "(chưa có mô tả)".
/// </summary>
public static class EnemyInfoRegistry
{
    private static readonly Dictionary<string, EnemyInfo> ByKey =
        new Dictionary<string, EnemyInfo>(StringComparer.OrdinalIgnoreCase);

    private static readonly List<EnemyInfo> SeenOrder = new List<EnemyInfo>();

    public static IReadOnlyList<EnemyInfo> Seen => SeenOrder;

    static EnemyInfoRegistry()
    {
        // --- Bảng mẫu. Thay key bằng enemyName thật lấy từ log. ---
        Seed("Bowtie", "Bowtie", "Bám theo, lao tới quật ngã khi lại gần.", new Color(0.85f, 0.45f, 0.9f));
        Seed("Gnome", "Gnome", "Núp trong phòng, nhảy ra cắn và bám lên người.", new Color(0.95f, 0.55f, 0.3f));
        Seed("Duck", "Duck", "Bơi/lượn quanh, húc văng đồ và người chơi.", new Color(0.95f, 0.85f, 0.35f));
        Seed("Headman", "Headman", "Đầu bay lơ lửng, hút người chơi lên trần rồi thả.", new Color(0.9f, 0.3f, 0.35f));
        Seed("Hunter", "Hunter", "Tuần tra theo phòng, đuổi rất nhanh khi phát hiện.", new Color(0.75f, 0.2f, 0.2f));
        Seed("Hidden", "Hidden", "Ẩn mình trong đồ vật, chỉ lộ ra khi bạn lại gần.", new Color(0.5f, 0.6f, 0.7f));
        Seed("Beamer", "Beamer", "Bắn tia sáng từ xa, gây choáng nếu đứng trong tầm.", new Color(0.4f, 0.8f, 1f));
        Seed("Ceiling Eye", "Ceiling Eye", "Treo trên trần, chiếu tia và gọi đồng bọn.", new Color(0.6f, 0.9f, 0.9f));
        Seed("Bomb Thrower", "Bomb Thrower", "Ném bom nổ diện rộng, phải né khỏi vùng rơi.", new Color(0.9f, 0.5f, 0.2f));
        Seed("Heart Hugger", "Heart Hugger", "Ôm chặt và hút máu, cần đồng đội gỡ ra.", new Color(0.95f, 0.4f, 0.6f));
        Seed("Floater", "Floater", "Bay lơ lửng, bám theo và gây sát thương khi chạm.", new Color(0.7f, 0.9f, 0.5f));
        Seed("Birthday Boy", "Birthday Boy", "Phát nổ khi bị kích hoạt, sát thương lan.", new Color(0.9f, 0.7f, 0.3f));
    }

    private static void Seed(string key, string display, string attack, Color tint)
        => ByKey[key] = new EnemyInfo(key, display, attack, tint);

    public static EnemyInfo Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            key = "Unknown";
        }

        if (ByKey.TryGetValue(key, out EnemyInfo found))
        {
            return found;
        }

        var created = new EnemyInfo(key, key, "(chưa có mô tả — thêm vào EnemyInfoRegistry)", new Color(0.65f, 0.65f, 0.65f));
        ByKey[key] = created;
        Plugin.Log.LogWarning($"[EnemyInfo] chưa có mô tả cho quái '{key}' — đã tạo card mặc định.");
        return created;
    }

    public static void MarkSeen(EnemyInfo info)
    {
        if (info == null || SeenOrder.Contains(info))
        {
            return;
        }

        SeenOrder.Add(info);
    }

    /// <summary>Gọi khi vào màn mới để bar chỉ hiện quái của màn hiện tại.</summary>
    public static void ResetForNewLevel() => SeenOrder.Clear();
}
