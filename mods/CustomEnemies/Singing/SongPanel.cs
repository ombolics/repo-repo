using System;
using System.Text;
using CustomEnemies.Core.Singing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CustomEnemies.Singing;

/// <summary>
/// The song on the game's HUD: lyrics, note lane, score meter and verdict at the top centre, in the game's own font and motion.
/// Lives on the HUD canvas, or on a canvas of its own where the HUD is missing or hidden (main menu). It is rebuilt when the
/// canvas goes away with its scene. Laid out for a 1080 unit high screen and scaled to the canvas.
/// </summary>
internal sealed class SongPanel
{
    private const float Width = 1000f;
    private const float Height = 440f;
    private const float MeterWidth = 620f;
    private const float MeterLeft = (Width - MeterWidth) / 2f;

    // The game's own HUD parts slide in and out in a quarter of a second.
    private const float SlideSpeed = 4f;
    private const float FlashTime = 0.2f;
    private const float PopTime = 0.3f;

    private readonly Transform _owner;
    private readonly StringBuilder _builder = new();
    private Transform? _host;
    private GameObject? _ownCanvas;
    private RectTransform? _root;
    private HudStyle? _style;
    private TextMeshProUGUI _title = null!;
    private TextMeshProUGUI _hint = null!;
    private TextMeshProUGUI _lyrics = null!;
    private TextMeshProUGUI _percent = null!;
    private TextMeshProUGUI _verdict = null!;
    private TextMeshProUGUI _detail = null!;
    private LaneGraphic _lane = null!;
    private Image _fill = null!;
    private Image _voice = null!;

    private SingingJudge? _shownJudge;
    private int _shownNote;
    private int _shownPercent;
    private string _shownVerdict = "";
    private string _shownDetail = "";
    private Color _verdictColor;
    private float _slide;
    private float _sinceChange;
    private float _shake;
    private bool _closing = true;

    /// <param name="owner">Object that outlives the scenes; carries the fallback canvas.</param>
    public SongPanel(Transform owner)
    {
        _owner = owner;
    }

    /// <summary>Shows the current state. Call once per frame while a song or its result is up.</summary>
    /// <param name="problem">What is wrong with the singer's microphone, empty if nothing.</param>
    /// <param name="singer">Name of the player who has to sing, null if it is the one looking at the panel.</param>
    /// <param name="stopKey">Key that ends the song, null if it cannot be ended.</param>
    public void Show(Melody song, SingingJudge judge, double time, double level, string problem, string? singer, string? stopKey)
    {
        if (_closing)
        {
            _closing = false;
            _slide = 0;
        }

        EnsureBuilt();
        if (!ReferenceEquals(judge, _shownJudge))
        {
            Begin(song, judge, singer, stopKey);
        }

        ShowLyrics(song, judge, time);
        _lane.Show(song, judge, time);
        ShowMeter(judge, level);
        ShowVerdict(judge, time);
        ShowDetail(judge, problem, stopKey);
        Animate();
    }

    /// <summary>Slides the panel out and then removes it. Call once per frame while there is nothing to show.</summary>
    public void Hide()
    {
        if (_root == null)
        {
            // Never built, or gone with its scene.
            if (_style != null)
            {
                Destroy();
            }

            return;
        }

        if (!_closing)
        {
            _closing = true;
            _slide = 0;
        }

        Animate();
        if (_slide >= 1)
        {
            Destroy();
        }
    }

    public void Destroy()
    {
        if (_root != null)
        {
            UnityEngine.Object.Destroy(_root.gameObject);
        }

        if (_ownCanvas != null)
        {
            UnityEngine.Object.Destroy(_ownCanvas);
        }

        _style?.Dispose();
        _style = null;
        _root = null;
        _ownCanvas = null;
        _host = null;
        _shownJudge = null;
    }

    private static Transform? GameHud()
    {
        HUDCanvas? hud = HUDCanvas.instance;
        return hud && hud.isActiveAndEnabled && !(HUD.instance && HUD.instance.hidden) ? hud.transform : null;
    }

    private void EnsureBuilt()
    {
        Transform? hud = GameHud();
        bool onRightHost = hud != null ? _host == hud : _ownCanvas != null;
        if (_root != null && onRightHost)
        {
            return;
        }

        Destroy();
        _host = hud != null ? hud : CreateCanvas();
        _style = new HudStyle();
        Build(_host);
        Plugin.Log.LogInfo($"Song panel built on {(hud != null ? "the game's HUD" : "its own canvas")}, text style from '{_style.DonorName}'.");
    }

    private Transform CreateCanvas()
    {
        _ownCanvas = new GameObject("CustomEnemies Canvas", typeof(RectTransform)) { hideFlags = HideFlags.HideAndDontSave };
        _ownCanvas.transform.SetParent(_owner, false);
        var canvas = _ownCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        return _ownCanvas.transform;
    }

    private void Build(Transform host)
    {
        _root = Child("CustomEnemies Song", host);
        _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 1f);
        _root.sizeDelta = new Vector2(Width, Height);

        _title = Text("Title", 0f, 18f, Width, 40f, 34f, TextAlignmentOptions.Center);
        _lyrics = Text("Lyrics", 0f, 58f, Width, 76f, 62f, TextAlignmentOptions.Center);
        _lyrics.enableAutoSizing = true;
        _lyrics.fontSizeMin = 30f;
        _lyrics.fontSizeMax = 62f;

        RectTransform lane = Child("Lane", _root);
        Place(lane, 50f, 146f, Width - 100f, 120f);
        _lane = lane.gameObject.AddComponent<LaneGraphic>();
        _lane.raycastTarget = false;

        // The black frame keeps the meter readable in front of bright walls.
        Bar("Meter Frame", MeterLeft - 3f, 287f, MeterWidth + 6f, 20f, new Color(0f, 0f, 0f, 0.6f));
        _fill = Bar("Meter Fill", MeterLeft, 290f, 0f, 14f, Color.white);
        _voice = Bar("Voice Level", MeterLeft, 311f, 0f, 4f, HudStyle.Dim);
        _percent = Text("Percent", MeterLeft + MeterWidth + 16f, 272f, 140f, 50f, 46f, TextAlignmentOptions.Left);
        _verdict = Text("Verdict", 0f, 324f, Width, 58f, 52f, TextAlignmentOptions.Center);
        _detail = Text("Detail", 0f, 384f, Width, 34f, 28f, TextAlignmentOptions.Center);
        _hint = Text("Hint", 0f, 414f, Width, 28f, 24f, TextAlignmentOptions.Center);
        HudStyle.Tint(_title, Color.white);
        HudStyle.Tint(_lyrics, Color.white);
        HudStyle.Tint(_hint, HudStyle.Dim);
    }

    private void Begin(Melody song, SingingJudge judge, string? singer, string? stopKey)
    {
        _shownJudge = judge;
        _shownNote = -2;
        _shownPercent = -2;
        _shownVerdict = "";
        _shownDetail = "";
        _detail.text = "";

        // Written like the game's own "FOCUS > ..." line.
        _title.text = singer == null ? $"<b>SING > </b>{song.Title}" : $"<b>{singer} SINGS > </b>{song.Title}";
        _hint.text = stopKey == null ? "" : $"[{stopKey}] stop";
        Transform? old = _root!.Find("Threshold");
        if (old != null)
        {
            UnityEngine.Object.Destroy(old.gameObject);
        }

        Bar("Threshold", MeterLeft + (MeterWidth * (float)judge.Threshold) - 2f, 281f, 4f, 32f, Color.white);

        _builder.Clear();
        foreach (MelodyNote note in song.Notes)
        {
            _builder.Append(note.Syllable);
        }

        if (_style?.Font != null && !_style.Font.HasCharacters(_builder.ToString(), out uint[] missing, true, true))
        {
            Plugin.Log.LogWarning($"The game's font lacks {missing.Length} letter(s) of the lyrics of '{song.Title}'.");
        }
    }

    private void ShowLyrics(Melody song, SingingJudge judge, double time)
    {
        double beat = time / judge.Scorer.SecondsPerBeat;
        int current = -1;
        int line = 0;
        for (int i = 0; i < song.Notes.Count; i++)
        {
            MelodyNote note = song.Notes[i];
            if (note.StartBeat <= beat)
            {
                current = i;
            }

            // The next line appears a beat early, so that there is time to read it.
            if (note.StartBeat <= beat + 1)
            {
                line = note.Line;
            }
        }

        // Rebuilt only when another syllable or line is due. The song has far fewer than 1000 lines.
        int key = judge.IsFinished ? -1 : ((current + 1) * 1000) + line;
        if (key == _shownNote)
        {
            return;
        }

        _shownNote = key;
        _builder.Clear();
        for (int i = 0; i < song.Notes.Count && !judge.IsFinished; i++)
        {
            if (song.Notes[i].Line == line)
            {
                _builder.Append(i < current ? "<color=#8A8A8A>" : i == current ? "<color=#FFA600>" : "<color=#FFFFFF>");
                _builder.Append(song.Notes[i].Syllable).Append("</color>");
            }
        }

        _lyrics.text = _builder.ToString();
    }

    private void ShowMeter(SingingJudge judge, double level)
    {
        SongScore score = judge.IsFinished ? judge.Final : judge.Live;
        bool known = judge.IsFinished || judge.HasLiveScore;
        float value = known ? Mathf.Clamp01((float)score.Score) : 0f;
        Color color = value >= judge.Threshold ? HudStyle.Good : HudStyle.Bad;

        // Glides to the new value: the score itself only changes four times a second.
        float width = Mathf.Lerp(_fill.rectTransform.sizeDelta.x, value * MeterWidth, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        _fill.rectTransform.sizeDelta = new Vector2(width, 14f);
        _fill.color = color;
        _voice.rectTransform.sizeDelta = new Vector2(
            judge.IsFinished ? 0f : MeterWidth * Mathf.Clamp01(Mathf.Sqrt((float)level) * 1.5f), 4f);

        int percent = known ? Mathf.RoundToInt(value * 100f) : -1;
        if (percent != _shownPercent)
        {
            _shownPercent = percent;
            _percent.text = known ? $"{percent}<size=60%>%</size>" : "";
            HudStyle.Tint(_percent, color);
        }
    }

    private void ShowVerdict(SingingJudge judge, double time)
    {
        string text;
        Color color;
        bool pop = true;
        if (judge.Verdict == Verdict.Attack)
        {
            (text, color) = ("ATTACK!", HudStyle.Bad);
        }
        else if (judge.Verdict == Verdict.Spared)
        {
            (text, color) = ("SPARED", HudStyle.Good);
        }
        else if (time < 0)
        {
            (text, color) = (CountText(Math.Ceiling(-time)), Color.white);
        }
        else if (!judge.HasLiveScore)
        {
            (text, color) = ("SING!", Color.white);
        }
        else if (judge.Live.Score < judge.Threshold)
        {
            // Quarter second steps, like the score, so that the text does not change every frame.
            (text, color) = (WarningText(judge.PatienceLeft), HudStyle.Warn);
            pop = !_shownVerdict.StartsWith("WRONG", StringComparison.Ordinal);
        }
        else
        {
            (text, color) = ("KEEP SINGING", HudStyle.Good);
        }

        if (string.Equals(text, _shownVerdict, StringComparison.Ordinal))
        {
            return;
        }

        _shownVerdict = text;
        _verdict.text = text;
        _verdictColor = color;
        HudStyle.Tint(_verdict, color);
        if (pop)
        {
            _sinceChange = 0;
            _shake = judge.Verdict == Verdict.Attack ? 30f : 0f;
        }
    }

    private static string CountText(double seconds) => seconds switch
    {
        <= 1 => "1",
        <= 2 => "2",
        <= 3 => "3",
        _ => "GET READY",
    };

    private static string WarningText(double left) => left switch
    {
        > 2 => "WRONG SONG! 3",
        > 1 => "WRONG SONG! 2",
        _ => "WRONG SONG! 1",
    };

    private void ShowDetail(SingingJudge judge, string problem, string? stopKey)
    {
        if (judge.IsFinished)
        {
            if (_shownDetail != "result")
            {
                _shownDetail = "result";
                SongScore s = judge.Final;
                _detail.text = $"voice {s.Coverage * 100:0}%   notes {s.Accuracy * 100:0}%   melody {s.Contour * 100:0}%";
                _hint.text = stopKey == null ? "" : $"[{stopKey}] close";
                HudStyle.Tint(_detail, HudStyle.Dim);
            }

            return;
        }

        // A working microphone needs no words: the thin line under the meter moves.
        if (!string.Equals(problem, _shownDetail, StringComparison.Ordinal))
        {
            _shownDetail = problem;
            _detail.text = problem;
            HudStyle.Tint(_detail, HudStyle.Bad);
        }
    }

    private void Animate()
    {
        // The canvas can change size with the resolution, so this is not only done once.
        Rect canvas = ((RectTransform)_host!).rect;
        float scale = Mathf.Min(canvas.height / 1080f, canvas.width / (Width + 40f));
        _root!.localScale = new Vector3(scale, scale, 1f);

        _slide = Mathf.Clamp01(_slide + (SlideSpeed * Time.unscaledDeltaTime));
        AssetManager? assets = AssetManager.instance;
        AnimationCurve? curve = !assets ? null : _closing ? assets.animationCurveWooshAway : assets.animationCurveWooshIn;
        float eased = _slide >= 1f ? 1f : curve != null ? curve.Evaluate(_slide) : Mathf.SmoothStep(0f, 1f, _slide);
        float hidden = _closing ? eased : 1f - eased;
        _root.anchoredPosition = new Vector2(0f, hidden * Height * scale);

        // Same idea as the game's messages: a springy pop and a short white flash on every new text.
        _sinceChange += Time.unscaledDeltaTime;
        float pop = Spring(_sinceChange, PopTime, 2.5f);
        float size = 1f + (0.3f * pop);
        _verdict.rectTransform.localScale = new Vector3(size, size, 1f);
        _verdict.rectTransform.anchoredPosition = new Vector2(Width / 2f, -353f + (_shake * Spring(_sinceChange, PopTime, 3f)));
        _verdict.color = _sinceChange < FlashTime ? Color.white : _verdictColor;
    }

    /// <summary>A wave that starts at full height and dies away.</summary>
    private static float Spring(float time, float duration, float waves)
    {
        return time >= duration ? 0f : (1f - (time / duration)) * Mathf.Cos(time / duration * waves * 2f * Mathf.PI);
    }

    private TextMeshProUGUI Text(string name, float x, float y, float width, float height, float size, TextAlignmentOptions alignment)
    {
        RectTransform rect = Child(name, _root!);
        Place(rect, x, y, width, height);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        _style!.Apply(text);
        text.fontSize = size;
        text.alignment = alignment;
        text.richText = true;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Overflow;
#pragma warning disable CS0618 // Renamed in the TextMeshPro of Unity 6; the old name works in both.
        text.enableWordWrapping = false;
#pragma warning restore CS0618
        return text;
    }

    private Image Bar(string name, float x, float y, float width, float height, Color color)
    {
        RectTransform rect = Child(name, _root!);
        Place(rect, x, y, width, height);

        // Grows to the right.
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -y - (height / 2f));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Child(string name, Transform parent)
    {
        var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        child.transform.SetParent(parent, false);
        return (RectTransform)child.transform;
    }

    /// <summary>Places by the top left corner, y pointing down.</summary>
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x + (width / 2f), -y - (height / 2f));
    }
}
