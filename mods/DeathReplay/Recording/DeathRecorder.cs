using System.Collections.Generic;
using System.Linq;
using DeathReplay.Config;
using DeathReplay.Core;
using UnityEngine;

namespace DeathReplay.Recording;

/// <summary>Films the local player all the time, remembers the last seconds and cuts a clip out of them on a death.</summary>
internal sealed class DeathRecorder
{
    // Room for pictures and sound that arrive a little late.
    private const float Spare = 3f;
    private const float WindowSeconds = ModConfig.MaxSecondsBefore + ModConfig.MaxSecondsAfter + Spare;

    private readonly FrameHistory<Picture> _pictures = new(WindowSeconds);
    private readonly ClipTrigger _trigger = new();
    private readonly ChaseCamera _camera = new();
    private readonly SoundTrack _heard;
    private readonly SoundTrack _spoken;
    private readonly OwnVoice _voice;

    private ListenerTap? _tap;
    private bool _running;
    private bool _wasDead;
    private double _lastPicture;
    private string _name = string.Empty;

    public DeathRecorder()
    {
        int rate = AudioSettings.outputSampleRate;
        _heard = new SoundTrack(rate, WindowSeconds);
        _spoken = new SoundTrack(rate, WindowSeconds);
        _voice = new OwnVoice(_spoken);
    }

    /// <summary>Call once per frame. <paramref name="player"/> is null when there is nothing to film. Returns a finished clip.</summary>
    public Clip? Update(PlayerAvatar? player, bool testRequested)
    {
        double now = Clock.Now;
        bool canRecord = player;
        if (canRecord)
        {
            bool dead = GameFields.IsDead(player!);
            if (!_running)
            {
                _running = true;
                _wasDead = dead; // already dead when we begin: not a death of this level
            }

            if ((dead && !_wasDead) || (testRequested && !dead))
            {
                _name = GameFields.NameOf(player!);
                _trigger.Fire(now, Plugin.Settings.SecondsBefore.Value, Plugin.Settings.SecondsAfter.Value);
            }

            _wasDead = dead;
            RecordSound();

            // Nobody needs pictures of a spectator.
            if (!dead || _trigger.Pending)
            {
                RecordPicture(player!, dead, now);
            }
        }

        Clip? clip = _trigger.TryFinish(now, canRecord) ? Cut(now) : null;
        if (!canRecord && _running)
        {
            Stop();
        }

        return clip;
    }

    public void Stop()
    {
        _running = false;
        _wasDead = false;
        _voice.Dispose();
        _camera.Release();
        _pictures.Clear();
        if (_tap)
        {
            Object.Destroy(_tap);
        }

        _tap = null;
        _heard.Clear();
        _spoken.Clear();
    }

    private void RecordSound()
    {
        if (!_tap)
        {
            _tap = ListenerTap.Attach(_heard);
        }

        if (Plugin.Settings.RecordOwnVoice.Value)
        {
            _voice.Update();
        }
        else
        {
            _voice.Dispose();
        }
    }

    private void RecordPicture(PlayerAvatar player, bool dead, double now)
    {
        double since = now - _lastPicture;
        if (since < 1.0 / Plugin.Settings.FramesPerSecond.Value)
        {
            return;
        }

        _lastPicture = now;
        Picture? picture = _camera.Capture(player, dead, Plugin.Settings.Resolution.Value, Mathf.Min((float)since, 0.2f));
        if (picture != null)
        {
            _pictures.Add(now, picture);
        }
    }

    private Clip? Cut(double now)
    {
        double end = System.Math.Min(now, _trigger.End);
        List<(double Time, Picture Frame)> frames = _pictures.Between(_trigger.Start, end);
        if (frames.Count == 0)
        {
            return null;
        }

        // Shorter than asked when the player died right after the level began.
        double start = frames[0].Time;
        float[] sound = SoundMixer.Mix(_heard.Read(start, end), _spoken.Read(start, end), Plugin.Settings.OwnVoiceVolume.Value);
        long bytes = frames.Sum(f => (long)(f.Frame.Jpeg?.Length ?? 0));
        Plugin.Log.LogInfo($"Clip of {end - start:0.0} s: {frames.Count} pictures, {bytes / 1024} KB, " +
                           $"{_camera.AverageMilliseconds:0.0} ms of game time per picture.");
        return new Clip(_name, frames.Select(f => f.Time - start).ToArray(), frames.Select(f => f.Frame).ToArray(),
            sound, _heard.SampleRate, end - start);
    }
}
