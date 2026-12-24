using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ExoticEnemies.Singing;

/// <summary>
/// The game's text look, borrowed at runtime from a live text so that no game asset has to be shipped. The mission text is the
/// first choice, because the game itself recolours it from code.
/// </summary>
internal sealed class HudStyle
{
    public static readonly Color Good = new(0.25f, 0.9f, 0.3f);
    public static readonly Color Bad = new(1f, 0.2f, 0.12f);
    public static readonly Color Warn = new(1f, 0.65f, 0f);
    public static readonly Color Dim = new(0.62f, 0.62f, 0.62f);

    private readonly TMP_FontAsset? _font;
    private readonly Material? _material;
    private readonly FontStyles _fontStyle = FontStyles.Normal;
    private readonly List<Material> _ownMaterials = new();

    public HudStyle()
    {
        TextMeshProUGUI? donor = Donor();
        if (donor != null)
        {
            _font = donor.font;
            _material = donor.fontSharedMaterial;
            _fontStyle = donor.fontStyle;
            DonorName = donor.name;
        }
        else
        {
            _font = TMP_Settings.defaultFontAsset;
        }
    }

    public string DonorName { get; } = "TextMeshPro default";

    /// <summary>The font asset, for checking whether it can show a song's letters.</summary>
    public TMP_FontAsset? Font => _font;

    public void Apply(TextMeshProUGUI text)
    {
        if (_font != null)
        {
            text.font = _font;
        }

        if (_material != null)
        {
            // A copy: colours set on the shared one would show up on the game's own texts.
            var own = new Material(_material);
            _ownMaterials.Add(own);
            text.fontSharedMaterial = own;
        }

        text.fontStyle = _fontStyle;
    }

    /// <summary>Colours a text like the game does: the letters by vertex colour, the glow in the same tint.</summary>
    public static void Tint(TextMeshProUGUI text, Color color)
    {
        text.color = color;
        Material material = text.fontSharedMaterial;
        if (material != null && material.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            float strength = material.GetColor(ShaderUtilities.ID_GlowColor).a;
            material.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            material.SetColor(ShaderUtilities.ID_GlowColor, new Color(color.r, color.g, color.b, strength));
        }
    }

    public void Dispose()
    {
        foreach (Material material in _ownMaterials)
        {
            Object.Destroy(material);
        }

        _ownMaterials.Clear();
    }

    private static TextMeshProUGUI? Donor()
    {
        if (MissionUI.instance && MissionUI.instance.uiText)
        {
            return MissionUI.instance.uiText;
        }

        if (BigMessageUI.instance && BigMessageUI.instance.uiText)
        {
            return BigMessageUI.instance.uiText;
        }

        // Main menu: any text on screen carries the game's font.
        TextMeshProUGUI? any = Object.FindFirstObjectByType<TextMeshProUGUI>();
        return any ? any : null;
    }
}
