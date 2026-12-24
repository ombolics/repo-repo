using System;
using System.Collections.Generic;
using System.Linq;
using DeathReplay.Core;
using DeathReplay.Recording;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeathReplay.Playback;

/// <summary>
/// A monitor in the world with a menu of the clips. The player looks at a button and presses the game's interact key; the clip
/// plays with sound coming from the monitor, and the same key goes back to the menu.
/// </summary>
internal sealed class ReplayMonitor : MonoBehaviour
{
    private const float TitleSeconds = 1.2f;
    private const float UseDistance = 6f;
    private const float PixelsWide = 1600f;
    private const float PixelsHigh = 900f;
    private const float SharpHeight = 900f;

    private static readonly Color _background = new(0.012f, 0.016f, 0.024f);

    private readonly List<TextMeshProUGUI> _buttons = new();
    private StationModel _model = null!;
    private TextMeshProUGUI _strip = null!;
    private RawImage _scanlines = null!;
    private Texture2D _scanline = null!;
    private Image _selection = null!;
    private RectTransform _menuLayer = null!;
    private RectTransform _glassLayer = null!;
    private ClipShelf<Clip> _shelf = null!;
    private RectTransform _canvas = null!;
    private GameObject? _menu;
    private MenuLayout _layout = null!;
    private List<List<ShelvedClip<Clip>>> _players = new();
    private int _menuVersion = -1;
    private int _hovered = -1;

    private Texture2D _texture = null!;
    private RawImage _image = null!;
    private TextMeshProUGUI _title = null!;
    private AudioSource _audio = null!;
    private AudioClip? _sound;

    private List<ShelvedClip<Clip>>? _playing;
    private Screening _screening = null!;
    private double _started;
    private int _clip;
    private int _picture;
    private bool _soundStarted;

    /// <param name="place">Floor under the station; forward points away from the viewer.</param>
    public static ReplayMonitor Create(Pose place, ClipShelf<Clip> shelf)
    {
        var root = new GameObject("DeathReplay Station");
        root.transform.SetPositionAndRotation(place.position, place.rotation);
        ReplayMonitor monitor = root.AddComponent<ReplayMonitor>();
        monitor._shelf = shelf;
        monitor.Build(Plugin.Settings.StationSize.Value);
        return monitor;
    }

    private void Build(float width)
    {
        _model = new StationModel(transform, width);
        NeonSign.Build(_model, transform, width);

        // Three layers in front of each other, all between the glass and the rim (0.05 m).
        float pixel = width / PixelsWide;
        _canvas = Layer("Picture", 0, pixel);
        _menuLayer = Layer("Menu Layer", 1, pixel);
        _glassLayer = Layer("Glass", 2, pixel);

        Ui.Add<Image>(_canvas, 0f, 0f, PixelsWide, PixelsHigh).color = _background;
        _texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
        _image = Ui.Add<RawImage>(_canvas, 0f, 0f, PixelsWide, PixelsHigh);
        _image.texture = _texture;
        _image.enabled = false;
        _title = Ui.Text(_canvas, string.Empty, 0f, 0f, PixelsWide, PixelsHigh, 190f);
        _title.enabled = false;

        float stripY = -_model.StripOffset / pixel;
        float stripHigh = _model.StripHeight / pixel;
        Ui.Add<Image>(_canvas, 0f, stripY, PixelsWide, stripHigh).color = _background;
        _strip = Ui.Text(_menuLayer, string.Empty, 0f, stripY, PixelsWide * 0.94f, stripHigh, stripHigh * 0.62f);
        _strip.color = GameLook.Yellow;

        // The faint lines of an old tube, over everything on the big screen.
        _scanline = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        _scanline.SetPixels(new[] { Color.clear, new Color(0f, 0f, 0f, 0.28f), new Color(0f, 0f, 0f, 0.28f), Color.clear });
        _scanline.Apply();
        _scanlines = Ui.Add<RawImage>(_glassLayer, 0f, 0f, PixelsWide, PixelsHigh);
        _scanlines.texture = _scanline;

        var glow = new GameObject("Screen Glow").AddComponent<Light>();
        glow.transform.SetParent(_model.Screen, false);
        glow.transform.localPosition = new Vector3(0f, 0f, -0.7f);
        glow.type = LightType.Point;
        glow.range = 2.6f;
        glow.intensity = 0.55f;
        glow.color = new Color(0.45f, 0.65f, 1f);
        glow.shadows = LightShadows.None;

        _audio = _model.Screen.gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 1f;
        _audio.minDistance = 4f;
        _audio.maxDistance = 25f;
        _audio.volume = Plugin.Settings.ScreenVolume.Value;
    }

    private RectTransform Layer(string label, int order, float pixel)
    {
        var canvas = new GameObject(label, typeof(RectTransform)).AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = order;
        var area = (RectTransform)canvas.transform;
        area.SetParent(_model.Screen, false);
        area.localPosition = new Vector3(0f, 0f, -0.008f * (order + 1));
        area.sizeDelta = new Vector2(PixelsWide, PixelsHigh);
        area.localScale = Vector3.one * pixel;
        return area;
    }

    private void Update()
    {
        try
        {
            Tick();
        }
        catch (Exception e)
        {
            enabled = false;
            Plugin.Log.LogError($"The death monitor stopped: {e}");
        }
    }

    private void Tick()
    {
        _scanlines.uvRect = new Rect(0f, Time.time * 1.5f % 1f, 1f, 110f);
        bool looking = TryAim(out Vector2 aim);
        if (looking && Plugin.Settings.SharpView.Value)
        {
            Sharpen();
        }

        bool pressed = looking && SemiFunc.InputDown(InputKey.Interact);
        if (_playing != null)
        {
            if (pressed || !Play(_playing))
            {
                StopPlaying();
            }

            return;
        }

        if (_menu == null || _menuVersion != _shelf.Version)
        {
            BuildMenu();
        }

        GlideSelection();
        Hover(looking ? _layout.ButtonAt(aim.x, aim.y) : -1);
        if (pressed && _hovered >= 0)
        {
            Choose(_layout.Buttons[_hovered]);
        }
    }

    /// <summary>Where on the monitor the player looks, in canvas pixels from the middle.</summary>
    private bool TryAim(out Vector2 aim)
    {
        aim = default;
        Camera? view = Camera.main;
        if (!view)
        {
            return false;
        }

        Transform eye = view!.transform;
        var screen = new Plane(-_canvas.forward, _canvas.position);
        if (Vector3.Dot(eye.forward, _canvas.forward) <= 0f
            || !screen.Raycast(new Ray(eye.position, eye.forward), out float distance) || distance > UseDistance)
        {
            return false;
        }

        aim = _canvas.InverseTransformPoint(eye.position + (eye.forward * distance));
        return Mathf.Abs(aim.x) <= PixelsWide / 2f && Mathf.Abs(aim.y) <= PixelsHigh / 2f;
    }

    // The game draws the world into a small texture on purpose. It resets the size by itself when the time runs out.
    private static void Sharpen()
    {
        RenderTextureMain main = RenderTextureMain.instance;
        if (main && main.renderTexture && main.renderTexture.height > 0)
        {
            float aspect = (float)main.renderTexture.width / main.renderTexture.height;
            if (main.renderTexture.height <= SharpHeight)
            {
                main.ChangeResolution(Mathf.Round(SharpHeight * aspect), SharpHeight, 0.3f);
            }
        }
    }

    private void BuildMenu()
    {
        if (_menu)
        {
            Destroy(_menu);
        }

        _menuVersion = _shelf.Version;
        _players = _shelf.ByPlayer();
        _layout = new MenuLayout(_players.Select(p => p.Count).ToArray(), PixelsWide, PixelsHigh);
        _buttons.Clear();
        _hovered = -1;

        _menu = new GameObject("Menu", typeof(RectTransform));
        var area = (RectTransform)_menu.transform;
        area.SetParent(_menuLayer, false);
        _strip.text = $"LOOK AT A DEATH AND PRESS {GameLook.InteractKey()}";
        if (_layout.Buttons.Count == 0)
        {
            Ui.Text(area, "NOBODY DIED\n<size=55%><color=#808080>suspicious</color></size>", 0f, 0f, PixelsWide, PixelsHigh, 220f);
            _strip.text = "COME BACK AFTER YOUR NEXT MISTAKE";
            return;
        }

        _selection = Ui.Add<Image>(area, 0f, 0f, 0f, 0f);
        _selection.color = Color.clear;
        Ui.Text(area, "<b>WHOSE DEATH?</b>", 0f, PixelsHigh * 0.41f, PixelsWide, 150f, 135f).color = GameLook.Yellow;
        foreach (MenuBox box in _layout.Labels)
        {
            TextMeshProUGUI name = Ui.Text(area, _players[box.Player][0].Player.ToUpperInvariant(), box.X, box.Y, box.Width, box.Height, box.Height * 0.85f);
            name.alignment = TextAlignmentOptions.MidlineLeft;
        }

        foreach (MenuBox box in _layout.Buttons)
        {
            string label = box.Player < 0 ? "PLAY ALL" : _players[box.Player][box.Death].Number.ToString();
            TextMeshProUGUI button = Ui.Text(area, label, box.X, box.Y, box.Width, box.Height, box.Height * 0.9f);
            button.color = GameLook.Idle;
            _buttons.Add(button);
        }
    }

    private void Hover(int button)
    {
        if (button == _hovered)
        {
            return;
        }

        if (_hovered >= 0)
        {
            _buttons[_hovered].color = GameLook.Idle;
        }

        if (button >= 0)
        {
            _buttons[button].color = GameLook.Hover;
            GameLook.PlayHover();
            if (_hovered < 0)
            {
                // Appears in place; only between two buttons does it slide, as in the game's menus.
                MenuBox box = _layout.Buttons[button];
                _selection.rectTransform.anchoredPosition = new Vector2(box.X, box.Y);
                _selection.rectTransform.sizeDelta = Vector2.zero;
            }
        }

        _hovered = button;
    }

    private void GlideSelection()
    {
        if (_layout.Buttons.Count == 0)
        {
            return;
        }

        float blend = 1f - Mathf.Exp(-18f * Time.deltaTime);
        if (_hovered < 0)
        {
            _selection.color = Color.Lerp(_selection.color, Color.clear, blend);
            return;
        }

        MenuBox box = _layout.Buttons[_hovered];
        RectTransform area = _selection.rectTransform;
        var target = new Vector2(box.X, box.Y);
        float distance = Vector2.Distance(area.anchoredPosition, target);
        area.anchoredPosition = Vector2.Lerp(area.anchoredPosition, target, blend);
        area.sizeDelta = Vector2.Lerp(area.sizeDelta, new Vector2(box.Width, box.Height), blend);
        _selection.color = Color.Lerp(GameLook.SelectionIdle, GameLook.SelectionMoving, distance / 80f);
    }

    private void Choose(MenuBox box)
    {
        GameLook.PlayClick();
        _playing = box.Player < 0
            ? _shelf.Clips.ToList()
            : new List<ShelvedClip<Clip>> { _players[box.Player][box.Death] };
        _screening = new Screening(_playing.Select(c => c.Clip.Length).ToArray(), TitleSeconds);
        _started = Clock.Now;
        _clip = -1;
        _menu!.SetActive(false);
    }

    /// <summary>Shows what is due now. Returns false when everything has been played.</summary>
    private bool Play(List<ShelvedClip<Clip>> clips)
    {
        if (!_screening.TryGet(Clock.Now - _started, out int index, out double position))
        {
            return false;
        }

        ShelvedClip<Clip> shelved = clips[index];
        if (index != _clip)
        {
            _clip = index;
            Prepare(shelved);
        }

        if (position >= 0)
        {
            if (!_soundStarted)
            {
                _soundStarted = true;
                _title.enabled = false;
                _audio.Play();
            }

            ShowPicture(shelved.Clip, Screening.FrameAt(shelved.Clip.Times, position));
        }

        return true;
    }

    private void StopPlaying()
    {
        _playing = null;
        _strip.text = $"LOOK AT A DEATH AND PRESS {GameLook.InteractKey()}";
        _audio.Stop();
        DropSound();
        _image.enabled = false;
        _title.enabled = false;
        _menu!.SetActive(true);
    }

    private void Prepare(ShelvedClip<Clip> shelved)
    {
        _picture = -1;
        _image.enabled = false;
        _title.enabled = true;
        string player = shelved.Player.ToUpperInvariant();
        _title.text = $"<b>{player}</b>\n<size=55%><color=#FF8C00>DEATH {shelved.Number}</color></size>";
        _strip.text = $"{player}  #{shelved.Number}   -   {GameLook.InteractKey()}  BACK";

        _audio.Stop();
        DropSound();
        _soundStarted = false;
        Clip clip = shelved.Clip;
        if (clip.Sound.Length > 0)
        {
            _sound = AudioClip.Create("DeathReplay", clip.Sound.Length, 1, clip.SampleRate, false);
            _sound.SetData(clip.Sound, 0);
            _audio.clip = _sound;
        }
    }

    private void ShowPicture(Clip clip, int picture)
    {
        if (picture < 0 || picture == _picture)
        {
            return;
        }

        _picture = picture;
        if (clip.Pictures[picture].Jpeg is { } jpeg && _texture.LoadImage(jpeg))
        {
            _image.enabled = true;
        }
    }

    private void DropSound()
    {
        if (_sound)
        {
            Destroy(_sound);
        }

        _sound = null;
    }

    private void OnDestroy()
    {
        DropSound();
        if (_texture)
        {
            Destroy(_texture);
            Destroy(_scanline);
        }

        _model?.Release();
    }
}
