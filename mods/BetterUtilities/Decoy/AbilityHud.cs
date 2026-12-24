using System.Collections.Generic;
using System.Linq;
using BetterUtilities.Core.Decoy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterUtilities.Decoy;

/// <summary>
/// An ability on the HUD: a small icon to the right of the inventory slots, in their font, that fills up while the ability
/// recharges. It hangs on the inventory's own object, so it hides and moves with it.
/// </summary>
internal sealed class AbilityHud
{
    private const float PopSeconds = 0.35f;

    private static readonly Dictionary<string[], Sprite> _sprites = new();

    private readonly string _name;
    private readonly int _place;
    private string[] _icon;

    private InventorySpot[] _spots = new InventorySpot[0];
    private RectTransform? _root;
    private Image _full = null!;
    private TextMeshProUGUI _key = null!;
    private TextMeshProUGUI _seconds = null!;
    private int _shownSeconds = -1;
    private KeyCode _shownKey;
    private float _pop;

    /// <param name="name">Name of the object, for debugging.</param>
    /// <param name="place">0 is next to the inventory, 1 the one after that.</param>
    /// <param name="icon">Rows of pixels, see <see cref="ColorOf"/> for the letters.</param>
    public AbilityHud(string name, int place, string[] icon)
    {
        _name = name;
        _place = place;
        _icon = icon;
    }

    /// <summary>Shows another picture from now on.</summary>
    public void SetIcon(string[] icon)
    {
        if (_icon != icon)
        {
            _icon = icon;
            Hide(); // built again with the next Show
        }
    }

    /// <summary>Call once per frame while the ability is usable.</summary>
    public void Show(DecoyCharge charge, KeyCode key)
    {
        if (!EnsureBuilt())
        {
            return;
        }

        Place();
        _full.fillAmount = charge.Progress;
        int seconds = Mathf.CeilToInt(charge.Remaining);
        if (seconds != _shownSeconds)
        {
            _shownSeconds = seconds;
            _seconds.text = seconds > 0 ? seconds.ToString() : string.Empty;
        }

        if (key != _shownKey)
        {
            _shownKey = key;
            _key.text = key == KeyCode.None ? string.Empty : key.ToString().Replace("Alpha", string.Empty).ToUpperInvariant();
        }

        _key.enabled = charge.Ready;
        _pop = Mathf.Max(0f, _pop - (Time.deltaTime / PopSeconds));
        _root!.localScale = Vector3.one * (1f + (0.35f * _pop * Mathf.Abs(Mathf.Sin(_pop * Mathf.PI * 2f))));
    }

    /// <summary>A small jump that draws the eye.</summary>
    public void Pop() => _pop = 1f;

    public void Hide()
    {
        if (_root != null)
        {
            Object.Destroy(_root.gameObject);
            _root = null;
        }
    }

    private bool EnsureBuilt()
    {
        if (_root != null)
        {
            return true;
        }

        InventoryUI? inventory = InventoryUI.instance;
        if (!inventory)
        {
            return false;
        }

        _spots = inventory!.GetComponentsInChildren<InventorySpot>(true).OrderBy(s => s.inventorySpotIndex).ToArray();
        if (_spots.Length == 0 || !_spots[0].noItem)
        {
            return false;
        }

        Transform row = _spots[0].transform.parent;
        _root = Child(_name, row);
        float size = Spacing() * 0.62f;
        _root.sizeDelta = new Vector2(size, size);

        Image dim = Picture("Empty", size);
        dim.color = new Color(0.22f, 0.22f, 0.22f, 0.75f);
        _full = Picture("Charged", size);
        _full.type = Image.Type.Filled;
        _full.fillMethod = Image.FillMethod.Vertical;
        _full.fillOrigin = (int)Image.OriginVertical.Bottom;

        TextMeshProUGUI donor = _spots[0].noItem;
        _seconds = Text("Seconds", donor, new Vector2(0f, 0f), size);
        _key = Text("Key", donor, new Vector2(0f, -size * 0.72f), size);
        _shownSeconds = -1;
        _shownKey = KeyCode.None;
        return true;
    }

    // The game spreads the slots when their key names are long, so the place is looked up every frame.
    private void Place()
    {
        Vector3 last = _spots[_spots.Length - 1].transform.localPosition;
        _root!.localPosition = last + new Vector3(Spacing() * (1.1f + (0.9f * _place)), 0f, 0f);
    }

    private float Spacing()
    {
        float spacing = _spots.Length > 1
            ? Mathf.Abs(_spots[1].transform.localPosition.x - _spots[0].transform.localPosition.x)
            : 0f;
        return spacing > 1f ? spacing : 40f;
    }

    private Image Picture(string name, float size)
    {
        RectTransform holder = Child(name, _root!);
        holder.sizeDelta = new Vector2(size, size);
        var image = holder.gameObject.AddComponent<Image>();
        image.sprite = Sprite(_icon);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI Text(string name, TextMeshProUGUI donor, Vector2 position, float size)
    {
        RectTransform holder = Child(name, _root!);
        holder.sizeDelta = new Vector2(size * 2f, size);
        holder.localPosition = position;
        var text = holder.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = donor.font;
        text.fontSharedMaterial = donor.fontSharedMaterial;
        text.fontStyle = donor.fontStyle;
        text.fontSize = size * 0.55f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform Child(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        child.transform.SetParent(parent, false);
        return (RectTransform)child.transform;
    }

    private static Sprite Sprite(string[] icon)
    {
        if (_sprites.TryGetValue(icon, out Sprite known) && known)
        {
            return known;
        }

        int width = icon[0].Length;
        int height = icon.Length;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                texture.SetPixel(x, height - 1 - y, ColorOf(icon[y][x]));
            }
        }

        texture.Apply();
        Sprite sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 16f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        _sprites[icon] = sprite;
        return sprite;
    }

    private static Color ColorOf(char pixel) => pixel switch
    {
        'r' => new Color(0.86f, 0.33f, 0.16f),
        'd' => new Color(0.52f, 0.17f, 0.09f),
        'c' => new Color(0.84f, 0.78f, 0.62f),
        'w' => new Color(0.96f, 0.95f, 0.88f),
        'k' => new Color(0.07f, 0.07f, 0.08f),
        's' => new Color(0.55f, 0.56f, 0.60f),
        'p' => new Color(0.62f, 0.45f, 0.27f),
        'l' => new Color(1f, 0.22f, 0.12f),
        _ => Color.clear,
    };
}
