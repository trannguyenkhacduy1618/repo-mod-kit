using System.Collections.Generic;
using InfoKit.Data;
using UnityEngine;

namespace InfoKit.UI;

/// <summary>
/// HUD tối giản bằng IMGUI: không cần Canvas, không cần font asset, không sợ lệch UI của game.
///
/// Gồm:
///   - Toast (thông báo spawn / chết / hồi sinh) ở góc dưới trái
///   - Bar kỹ năng quái ở góc trên phải: mỗi ô = icon màu + tên quái, rê chuột để xem cách tấn công
///
/// Khi làm bản "đẹp" (giai đoạn sau) thì thay bằng Canvas + sprite thật, giữ nguyên API Toast()/MarkSeen().
/// </summary>
public class HudRoot : MonoBehaviour
{
    private struct ToastItem
    {
        public string Text;
        public Color Color;
        public float ExpireAt;
    }

    private static readonly List<ToastItem> Toasts = new List<ToastItem>();
    private static HudRoot _instance;

    private GUIStyle _cardStyle;
    private GUIStyle _cardNameStyle;
    private GUIStyle _toastStyle;
    private GUIStyle _tipStyle;

    public static void Ensure()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject("InfoKit_HUD");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<HudRoot>();
    }

    public static void Toast(string text, Color color, float seconds)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        Toasts.Add(new ToastItem { Text = text, Color = color, ExpireAt = Time.time + Mathf.Max(1f, seconds) });

        // giữ tối đa 6 thông báo để không che màn hình
        while (Toasts.Count > 6)
        {
            Toasts.RemoveAt(0);
        }
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        EnsureStyles();
        DrawToasts();

        if (Plugin.EnemyBarEnabled.Value)
        {
            DrawEnemyBar();
        }
    }

    private void EnsureStyles()
    {
        if (_cardStyle != null)
        {
            return;
        }

        _cardStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperCenter,
            padding = new RectOffset(4, 4, 4, 4),
            fontSize = 10
        };

        _cardNameStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 10,
            wordWrap = true,
            clipping = TextClipping.Clip
        };
        _cardNameStyle.normal.textColor = Color.white;

        _toastStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 13,
            padding = new RectOffset(10, 10, 6, 6)
        };
        _toastStyle.normal.textColor = Color.white;

        _tipStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 11,
            wordWrap = true,
            padding = new RectOffset(8, 8, 6, 6)
        };
        _tipStyle.normal.textColor = Color.white;
    }

    private void DrawToasts()
    {
        float now = Time.time;
        Toasts.RemoveAll(t => t.ExpireAt <= now);

        float y = Screen.height - 40f;
        for (int i = Toasts.Count - 1; i >= 0; i--)
        {
            ToastItem toast = Toasts[i];
            var rect = new Rect(16f, y, 380f, 30f);

            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.Box(rect, GUIContent.none, _toastStyle);
            GUI.color = previous;

            Color textColor = _toastStyle.normal.textColor;
            _toastStyle.normal.textColor = toast.Color;
            GUI.Label(new Rect(rect.x + 8f, rect.y, rect.width - 12f, rect.height), toast.Text, _toastStyle);
            _toastStyle.normal.textColor = textColor;

            y -= 34f;
        }
    }

    private void DrawEnemyBar()
    {
        IReadOnlyList<EnemyInfo> seen = EnemyInfoRegistry.Seen;
        if (seen.Count == 0)
        {
            return;
        }

        int max = Mathf.Clamp(Plugin.EnemyBarMaxCards.Value, 2, 12);
        int count = Mathf.Min(seen.Count, max);

        const float cardW = 78f;
        const float cardH = 84f;
        const float gap = 6f;
        const float margin = 14f;

        float startX = Screen.width - margin - cardW;
        float startY = margin;

        EnemyInfo hovered = null;

        for (int i = 0; i < count; i++)
        {
            EnemyInfo info = seen[i];
            var rect = new Rect(startX - i * (cardW + gap), startY, cardW, cardH);

            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.Box(rect, GUIContent.none, _cardStyle);
            GUI.color = previous;

            // "icon": ô màu + chữ cái đầu (thay bằng sprite thật ở giai đoạn sau)
            var iconRect = new Rect(rect.x + 6f, rect.y + 6f, cardW - 12f, 42f);
            GUI.color = info.Tint;
            GUI.DrawTexture(iconRect, Texture2D.whiteTexture);
            GUI.color = Color.black;

            string initial = string.IsNullOrEmpty(info.Display) ? "?" : info.Display.Substring(0, 1).ToUpperInvariant();
            GUI.Label(iconRect, initial, _cardStyle);

            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 50f, cardW - 4f, 32f), info.Display, _cardNameStyle);

            if (rect.Contains(Event.current.mousePosition))
            {
                hovered = info;
            }
        }

        if (hovered != null)
        {
            var tipRect = new Rect(startX - (count - 1) * (cardW + gap) - 6f - 230f, startY, 230f, 84f);
            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);
            GUI.Box(tipRect, GUIContent.none, _tipStyle);
            GUI.color = previous;

            GUI.Label(new Rect(tipRect.x + 8f, tipRect.y + 4f, tipRect.width - 16f, tipRect.height - 8f),
                $"{hovered.Display}\n{hovered.Attack}", _tipStyle);
        }
    }
}
