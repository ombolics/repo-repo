using DeathReplay.Core;
using DeathReplay.Recording;
using TMPro;
using UnityEngine;

namespace DeathReplay.Playback;

/// <summary>The flickering sign on top of the station. Its loose letter turns "your end" into "our end".</summary>
internal sealed class NeonSign : MonoBehaviour
{
    private const float Height = 0.52f;
    private const float Pixels = 1000f;
    private const int Arrows = 3;

    private static readonly Color _pink = new(1f, 0.08f, 0.42f);
    private static readonly Color _orange = new(1f, 0.42f, 0.03f);

    private static readonly string[] _jokes =
    {
        "NOW SHOWING: SKILL ISSUE",
        "RERUNS OF REGRET",
        "NO REFUNDS. NO REVIVES.",
        "THE TAXMAN LAUGHED AT THESE",
        "IT WAS NOT LAG",
        "BEST SEEN WITH FRIENDS WHO LEFT YOU",
    };

    private readonly Material[] _arrowTubes = new Material[Arrows];
    private Material _frameTube = null!;
    private Material? _letters;
    private TextMeshProUGUI _title = null!;
    private TextMeshProUGUI _joke = null!;
    private Light _light = null!;
    private bool? _looseLit;

    public static void Build(StationModel model, Transform root, float width)
    {
        var sign = new GameObject("Neon Sign").AddComponent<NeonSign>();
        sign.transform.SetParent(root, false);
        sign.transform.localPosition = new Vector3(0f, 2.54f, 0.1f);
        sign.Create(model, width);
    }

    private void Create(StationModel model, float width)
    {
        Material board = model.Paint(new Color(0.03f, 0.03f, 0.035f), 0.3f, 0.2f);
        model.Box(transform, board, new Vector3(0f, 0f, 0.03f), new Vector3(width * 1.12f, Height, 0.05f));

        _frameTube = model.Tube();
        float x = (width * 1.12f / 2f) - 0.03f;
        float y = (Height / 2f) - 0.03f;
        const float front = -0.02f;
        const float thin = 0.011f;
        model.Bar(transform, _frameTube, new Vector3(-x, y, front), new Vector3(x, y, front), thin);
        model.Bar(transform, _frameTube, new Vector3(-x, -y, front), new Vector3(x, -y, front), thin);
        model.Bar(transform, _frameTube, new Vector3(-x, -y, front), new Vector3(-x, y, front), thin);
        model.Bar(transform, _frameTube, new Vector3(x, -y, front), new Vector3(x, y, front), thin);

        // Arrows on both sides that run down towards the screen.
        for (int i = 0; i < Arrows; i++)
        {
            _arrowTubes[i] = model.Tube();
            float top = 0.17f - (i * 0.12f);
            for (int s = -1; s <= 1; s += 2)
            {
                float middle = s * (x - 0.12f);
                var tip = new Vector3(middle, top - 0.07f, front);
                model.Bar(transform, _arrowTubes[i], new Vector3(middle - 0.06f, top, front), tip, thin);
                model.Bar(transform, _arrowTubes[i], new Vector3(middle + 0.06f, top, front), tip, thin);
            }
        }

        var canvas = new GameObject("Letters", typeof(RectTransform)).AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var area = (RectTransform)canvas.transform;
        area.SetParent(transform, false);
        area.localPosition = new Vector3(0f, 0f, front);
        area.sizeDelta = new Vector2(Pixels, Pixels * Height / width);
        area.localScale = Vector3.one * (width / Pixels);

        _letters = GameLook.GlowingLetters();
        _title = Ui.Text(area, string.Empty, 0f, 40f, 760f, 190f, 118f);
        _joke = Ui.Text(area, _jokes[Random.Range(0, _jokes.Length)], 0f, -92f, 760f, 70f, 43f);
        _title.enableAutoSizing = true;
        _title.fontSizeMax = 185f;
        _joke.enableAutoSizing = true;
        _joke.fontSizeMax = 62f;
        if (_letters)
        {
            _title.fontSharedMaterial = _letters;
        }

        _light = new GameObject("Glow").AddComponent<Light>();
        _light.transform.SetParent(transform, false);
        _light.transform.localPosition = new Vector3(0f, 0.05f, -0.45f);
        _light.type = LightType.Point;
        _light.range = 4.5f;
        _light.color = Color.Lerp(_pink, _orange, 0.35f);
        _light.shadows = LightShadows.None;
    }

    private void Update()
    {
        double now = Clock.Now;
        float title = NeonFlicker.Brightness(now, 1);
        float frame = NeonFlicker.Brightness(now + 1.7, 2);

        StationModel.Shine(_frameTube, _orange, 0.15f + (2.4f * frame));
        int lit = NeonFlicker.LitArrow(now, Arrows);
        for (int i = 0; i < Arrows; i++)
        {
            StationModel.Shine(_arrowTubes[i], _pink, i == lit ? 2.8f : 0.12f);
        }

        if (_letters)
        {
            // Brighter than white is what makes the game's bloom pick it up.
            Color shine = _pink * (0.25f + (1.9f * title));
            shine.a = 1f;
            _letters!.SetColor(ShaderUtilities.ID_FaceColor, shine);
            _letters.SetColor(ShaderUtilities.ID_GlowColor, _pink);
            _title.color = Color.white;
        }
        else
        {
            _title.color = _pink * (0.3f + (0.7f * title)) + new Color(0f, 0f, 0f, 1f);
        }

        _joke.color = Color.Lerp(_orange * 0.3f, _orange, frame) + new Color(0f, 0f, 0f, 1f);
        _light.intensity = 0.4f + (1.3f * title);

        bool loose = NeonFlicker.LooseLetterLit(now);
        if (_looseLit != loose)
        {
            _looseLit = loose;
            _title.text = loose ? "WATCH YOUR END" : "WATCH <alpha=#18>Y<alpha=#FF>OUR END";
        }
    }

    private void OnDestroy()
    {
        if (_letters)
        {
            Destroy(_letters);
        }
    }
}
