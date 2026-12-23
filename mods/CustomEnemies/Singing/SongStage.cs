using System;
using System.Collections.Generic;
using MonsterKit;
using CustomEnemies.Core.Singing;
using UnityEngine;

namespace CustomEnemies.Singing;

/// <summary>
/// The one song that can be going on: for practice (hotkey, only this machine) or for the monster (the whole room). Every
/// machine shows it and judges it from the same data; only the singer's machine listens, and only to its own microphone, so
/// nobody else's voice can help or spoil it. The host's result is what the monster acts on.
/// </summary>
internal sealed class SongStage : MonoBehaviour
{
    private const double PracticeCountdown = 3;

    // Longer: nobody asked for this song, and the monster has just arrived.
    private const double MonsterCountdown = 5;
    private const double BatchInterval = 0.1;
    private const double ResultTime = 5;

    // A host that vanished cannot end the song any more.
    private const double OrphanTime = 12;

    private readonly List<PitchFrame> _heard = new();
    private readonly SongPicker _picker = new(max => UnityEngine.Random.Range(0, max));
    private StageNetwork _network = null!;
    private SongPanel? _panel;
    private Performance? _performance;
    private bool _isPractice;
    private bool _isSinger;
    private string? _singerName;
    private double _startedAt;
    private double _lastNews;
    private double _nextBatch;
    private double _closeAt = double.PositiveInfinity;
    private double _level;
    private float[] _samples = Array.Empty<float>();
    private MicrophoneTap? _microphone;
    private PitchTracker? _tracker;
    private int _trackerRate;
    private bool _hostFailed;
    private bool _failed;

    /// <summary>What came of the song the host started for its monster, null while it is undecided.</summary>
    public StageEnd? HostOutcome
    {
        get
        {
            if (_failed || _hostFailed)
            {
                return StageEnd.Cancelled;
            }

            return _performance == null || _isPractice ? StageEnd.Cancelled : _performance.Outcome(Now);
        }
    }

    private static double Now => Time.realtimeSinceStartupAsDouble;

    private double SongTime => Now - _startedAt;

    /// <summary>Host or singleplayer: the monster wants a song from this player.</summary>
    public void HostBegin(PlayerAvatar player)
    {
        _hostFailed = false;
        Melody? song = _picker.Next(SongLibrary.All, Plugin.Settings.IsSongEnabled);
        if (_failed || song == null)
        {
            _hostFailed = true;
            Plugin.Log.LogWarning("The monster wanted a song, but there is none to sing (all turned off, or an earlier error).");
            return;
        }

        var start = new StageStart(
            UnityEngine.Random.Range(1, int.MaxValue), StageNetwork.ActorOf(player), song.Id,
            Plugin.Settings.Tempo.Value, Plugin.Settings.Threshold.Value, Plugin.Settings.Patience.Value);
        _network.Send(start);
        Begin(start, practice: false);
    }

    /// <summary>Host or singleplayer: the monster stopped waiting.</summary>
    public void HostEnd(bool attacks)
    {
        if (_performance == null || _isPractice)
        {
            return;
        }

        StageEnd reason = attacks
            ? StageEnd.Attack
            : _performance.Outcome(Now) == StageEnd.Spared ? StageEnd.Spared : StageEnd.Cancelled;
        var over = new StageOver(_performance.Start.Session, reason);
        _network.Send(over);
        End(over);
    }

    private void Awake()
    {
        _network = new StageNetwork(Receive);
    }

    private void Update()
    {
        if (_failed)
        {
            return;
        }

        try
        {
            _network.Tick();
            if (Plugin.Settings.SingingEnabled.Value && Hotkey.WasPressedThisFrame(Plugin.Settings.SingKey.Value))
            {
                TogglePractice();
            }

            Listen();
            CloseWhenDone();
            Show();
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    private void OnDestroy()
    {
        _network.Dispose();
        _microphone?.Dispose();
        _panel?.Destroy();
    }

    // ---- start and end ------------------------------------------------------------------------------------------------

    private void TogglePractice()
    {
        if (_performance != null)
        {
            // The monster's song is not the player's to stop, but its result may be put away.
            if (_isPractice || !double.IsPositiveInfinity(_closeAt))
            {
                Close();
            }

            return;
        }

        Melody? song = _picker.Next(SongLibrary.All, Plugin.Settings.IsSongEnabled);
        if (song == null)
        {
            Plugin.Log.LogWarning("Every song is turned off in the config, so there is nothing to sing.");
            return;
        }

        Begin(
            new StageStart(0, StageNetwork.LocalActor, song.Id, Plugin.Settings.Tempo.Value, Plugin.Settings.Threshold.Value,
                Plugin.Settings.Patience.Value),
            practice: true);
    }

    private void Begin(StageStart start, bool practice)
    {
        Close();
        double countdown = practice ? PracticeCountdown : MonsterCountdown;
        _performance = Performance.Begin(start, Now);
        if (_performance == null)
        {
            Plugin.Log.LogWarning($"The host wants the song '{start.SongId}', which this version of the mod does not have.");
            return;
        }

        _isPractice = practice;
        _isSinger = start.Singer == StageNetwork.LocalActor;
        _singerName = _isSinger ? null : StageNetwork.NameOf(start.Singer);
        _startedAt = Now + countdown;
        _lastNews = Now;
        _nextBatch = 0;
        _level = 0;
        _heard.Clear();
        if (_isSinger)
        {
            _microphone = new MicrophoneTap();
        }

        Plugin.Log.LogInfo($"Song {start.SongId}, {(practice ? "practice" : _isSinger ? "for the monster, sung here" : "for the monster, sung by another player")}.");
    }

    private void End(StageOver over)
    {
        if (_performance == null)
        {
            return;
        }

        StopListening();
        LogResult();
        if (over.Reason == StageEnd.Cancelled)
        {
            Close();
            return;
        }

        _performance.Judge.Conclude(over.Reason == StageEnd.Attack ? Verdict.Attack : Verdict.Spared, SongTime);
        _closeAt = Now + ResultTime;
    }

    private void Close()
    {
        StopListening();
        _performance = null;
        _closeAt = double.PositiveInfinity;
    }

    private void CloseWhenDone()
    {
        if (_performance == null || _isPractice)
        {
            return;
        }

        bool orphaned = double.IsPositiveInfinity(_closeAt) && Now - _lastNews > OrphanTime;
        if (Now >= _closeAt || orphaned)
        {
            Close();
        }
    }

    // Runs inside Photon's dispatch: an exception must not get out.
    private void Receive(StageMessage message, int sender, bool fromHost)
    {
        if (_failed || !Plugin.Settings.SingingEnabled.Value)
        {
            return;
        }

        try
        {
            switch (message)
            {
                case StageStart start when fromHost:
                    Begin(start, practice: false);
                    break;
                case VoiceBatch batch when IsCurrent(batch) && sender == _performance!.Start.Singer:
                    Hear(batch);
                    break;
                case StageOver over when fromHost && IsCurrent(over):
                    End(over);
                    break;
            }
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    private bool IsCurrent(StageMessage message)
    {
        return _performance != null && !_isPractice && message.Session == _performance.Start.Session;
    }

    // ---- listening (only on the singer's machine) ---------------------------------------------------------------------

    private void Listen()
    {
        _level *= Math.Exp(-6 * Time.unscaledDeltaTime);
        if (_performance == null || _microphone == null)
        {
            return;
        }

        _microphone.Refresh();
        int count = _microphone.Read(ref _samples);
        if (count > 0 && _microphone.SampleRate > 0)
        {
            if (_tracker == null || _trackerRate != _microphone.SampleRate)
            {
                _trackerRate = _microphone.SampleRate;
                _tracker = new PitchTracker(_trackerRate, Plugin.Settings.Silence.Value);
            }

            _tracker.Push(_samples, count, SongTime, _heard);
        }

        if (Now < _nextBatch)
        {
            return;
        }

        _nextBatch = Now + BatchInterval;
        VoiceBatch batch = VoiceBatch.Of(_performance.Start.Session, SongTime, _microphone.State, _heard);
        _heard.Clear();
        if (!_isPractice)
        {
            _network.Send(batch);
        }

        Hear(batch);
        if (_performance.Judge.IsFinished)
        {
            StopListening();
            if (_isPractice)
            {
                LogResult();
            }
        }
    }

    private void Hear(VoiceBatch batch)
    {
        _lastNews = Now;
        foreach (PitchFrame frame in batch.Frames)
        {
            _level = Math.Max(_level, frame.Level);
        }

        if (!_isSinger)
        {
            // Follow the singer's clock, so that the picture fits the voice in the voice chat. Small jitter is smoothed out.
            double startedAt = Now - batch.Time;
            _startedAt = Math.Abs(startedAt - _startedAt) > 0.4 ? startedAt : _startedAt + ((startedAt - _startedAt) * 0.1);
        }

        _performance!.Hear(batch, Now);
    }

    private void StopListening()
    {
        _microphone?.Dispose();
        _microphone = null;
        _tracker = null;
        _trackerRate = 0;
    }

    // ---- output -------------------------------------------------------------------------------------------------------

    private void Show()
    {
        if (_performance == null)
        {
            _panel?.Hide();
            return;
        }

        string problem = _performance.Judge.IsFinished ? string.Empty : _performance.Microphone switch
        {
            MicrophoneState.Muted => "MICROPHONE MUTED",
            MicrophoneState.Missing => "NO MICROPHONE",
            _ => string.Empty,
        };
        _panel ??= new SongPanel(transform);
        _panel.Show(
            _performance.Song, _performance.Judge, SongTime, _level, problem, _singerName,
            _isPractice ? Plugin.Settings.SingKey.Value.ToString() : null);
    }

    private void LogResult()
    {
        SingingJudge judge = _performance!.Judge;
        SongScore s = judge.IsFinished ? judge.Final : judge.Live;
        Plugin.Log.LogInfo(FormattableString.Invariant(
            $"Result of {_performance.Song.Id}: {judge.Verdict}{(judge.IsFinished ? string.Empty : " (not finished)")}, score {s.Score:0.00}, coverage {s.Coverage:0.00}, accuracy {s.Accuracy:0.00}, melody {s.Contour:0.00}, key {s.KeyOffset:0.0}, lag {s.Lag:0.00} s, attack at {judge.AttackTime:0.0} s, microphone {_performance.Microphone}."));
    }

    private void Fail(Exception e)
    {
        _failed = true;
        Plugin.Log.LogError($"Singing stopped after an error: {e}");
        try
        {
            Close();
            _panel?.Destroy();
        }
        catch (Exception inner)
        {
            Plugin.Log.LogWarning($"Cleaning up failed too: {inner.Message}");
        }
    }
}
