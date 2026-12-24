using System;
using DeathReplay.Core;
using DeathReplay.Playback;
using DeathReplay.Recording;
using UnityEngine;

namespace DeathReplay;

/// <summary>Drives the mod: records in levels, puts a monitor into the shop, and forgets the clips when the shop is over.</summary>
internal sealed class ReplayRunner : MonoBehaviour
{
    private enum Place
    {
        Elsewhere,
        Level,
        Shop,
    }

    private readonly ClipShelf<Clip> _shelf = new();
    private DeathRecorder _recorder = null!;
    private ReplayMonitor? _monitor;
    private LevelGenerator? _level;
    private Place _place;
    private bool _broken;

    private void Awake()
    {
        _recorder = new DeathRecorder();
    }

    // After the game has moved the player and the camera.
    private void LateUpdate()
    {
        if (_broken)
        {
            return;
        }

        try
        {
            Tick();
        }
        catch (Exception e)
        {
            _broken = true;
            Plugin.Log.LogError($"DeathReplay stopped until the next start of the game: {e}");
            _recorder.Stop();
        }
    }

    private void OnDestroy() => _recorder?.Stop();

    private void Tick()
    {
        bool ready = Plugin.Settings.Enabled.Value && RunManager.instance && LevelGenerator.Instance && LevelGenerator.Instance.Generated;
        if (ready && _level != LevelGenerator.Instance)
        {
            // Look only once per scene: the game already names the next level while the old scene is still there.
            _level = LevelGenerator.Instance;
            Enter(SemiFunc.RunIsShop() ? Place.Shop : SemiFunc.RunIsLevel() ? Place.Level : Place.Elsewhere);
        }

        PlayerAvatar? player = ready && _place == Place.Level ? PlayerAvatar.instance : null;
        Clip? clip = _recorder.Update(player, player && Hotkey.WentDown(Plugin.Settings.TestClipKey.Value));
        if (clip != null)
        {
            _shelf.Add(clip.Player, clip, Plugin.Settings.MaxClips.Value);
            Say($"Clip saved ({_shelf.Clips.Count})");
        }

        if (ready && Hotkey.WentDown(Plugin.Settings.WatchKey.Value))
        {
            MoveMonitor();
        }
    }

    private void Enter(Place place)
    {
        if (_place == Place.Shop)
        {
            _shelf.Clear();
        }

        _place = place;
        if (place != Place.Shop)
        {
            return;
        }

        if (StationFinder.TryFindInShop(out Pose spot))
        {
            _monitor = ReplayMonitor.Create(spot, _shelf);
            Plugin.Log.LogInfo($"Replay station placed in the shop at {spot.position}, turned {spot.rotation.eulerAngles.y:0}.");
        }
        else
        {
            Say($"No room for the replay station: look where you want it and press {Plugin.Settings.WatchKey.Value}");
        }
    }

    private void MoveMonitor()
    {
        bool open = _monitor;
        if (open)
        {
            _monitor!.gameObject.SetActive(false); // it must not be in the way of the new place
            Destroy(_monitor.gameObject);
            _monitor = null;
        }

        Camera? view = Camera.main;
        if (view && (!open || _place == Place.Shop))
        {
            _monitor = ReplayMonitor.Create(StationFinder.InFrontOf(view!.transform), _shelf);
        }
    }

    private static void Say(string text)
    {
        Plugin.Log.LogInfo(text);
        if (MissionUI.instance)
        {
            SemiFunc.UIFocusText(text, Color.white, Color.yellow);
        }
    }
}
