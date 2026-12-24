using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeathReplay.Playback;

/// <summary>Creates picture and text elements in the game's font on a canvas.</summary>
internal static class Ui
{
    // The HUD font's lines are about 1.45 times as high as its size.
    private const float LineHeight = 1.6f;

    /// <summary>
    /// Text centred on a point and cut off at <paramref name="width"/>. A line higher than its box would not be drawn at all
    /// (TextMeshPro's ellipsis mode), so the box is never lower than one line.
    /// </summary>
    public static TextMeshProUGUI Text(Transform parent, string content, float x, float y, float width, float height, float size)
    {
        TextMeshProUGUI text = Add<TextMeshProUGUI>(parent, x, y, width, Mathf.Max(height, size * LineHeight));
        GameLook.ApplyFont(text);
        text.text = content;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.fontSize = size;
        return text;
    }

    public static T Add<T>(Transform parent, float x, float y, float width, float height)
        where T : Graphic
    {
        var child = new GameObject(typeof(T).Name, typeof(RectTransform));
        var area = (RectTransform)child.transform;
        area.SetParent(parent, false);
        area.anchoredPosition = new Vector2(x, y);
        area.sizeDelta = new Vector2(width, height);
        T graphic = child.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }
}
