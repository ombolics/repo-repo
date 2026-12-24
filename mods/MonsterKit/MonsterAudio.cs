using System;
using System.Collections.Generic;
using MonsterKit.Core;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Plays the monster's sounds. The director in Core decides when, the sound library says which file, and the game's own
/// <c>Sound</c> class plays it, so the noise goes through the game's mixer, distance falloff and wall muffling like any
/// monster's. Local only: just this player hears it.
/// </summary>
internal sealed class MonsterAudio
{
    private static readonly SoundCue[] Single =
    {
        SoundCue.Idle, SoundCue.Alert, SoundCue.Footstep, SoundCue.AttackSwing,
        SoundCue.PunchHit, SoundCue.ThrowStart, SoundCue.ThrowRelease, SoundCue.Death,
    };

    private readonly SoundLibrary _library;
    private readonly MonsterContext _monster;
    private readonly MonsterConfig _config;
    private readonly MonsterSoundDirector _director;
    private readonly Dictionary<string, Sound> _sounds = new Dictionary<string, Sound>();
    private bool _failed;

    public MonsterAudio(SoundLibrary library, MonsterContext monster)
    {
        MonsterConfig config = monster.Config;
        _library = library;
        _monster = monster;
        _config = config;
        _director = new MonsterSoundDirector(
            new MonsterSoundSettings
            {
                IdleSoundMin = config.IdleSoundMin.Value,
                IdleSoundMax = config.IdleSoundMax.Value,
                StepLength = config.StepLength.Value,
                RunStepLength = config.RunStepLength.Value,
            },
            new SystemRandomSource());
    }

    public void Update(MonsterTick tick, bool moving, float deltaTime, Transform where)
    {
        // The director keeps its clocks running even before the files are loaded, so nothing bursts out at once afterwards.
        SoundCue cues = _director.Update(tick, deltaTime, moving);
        if (_failed || cues == SoundCue.None || !_config.SoundsEnabled.Value || _library.Bank == null)
        {
            return;
        }

        try
        {
            foreach (SoundCue cue in Single)
            {
                if ((cues & cue) != 0)
                {
                    Play(cue, where);
                }
            }
        }
        catch (Exception e)
        {
            // A sound problem must not stop the monster: switch the sounds off instead.
            _failed = true;
            _monster.Log.LogError($"Monster sounds stopped after an error: {e}");
        }
    }

    private void Play(SoundCue cue, Transform where)
    {
        string? name = _library.Bank!.Pick(cue);
        if (name == null || !_library.TryGet(name, out AudioClip clip))
        {
            return;
        }

        string key = cue + "/" + name;
        if (!_sounds.TryGetValue(key, out Sound? sound))
        {
            sound = new Sound
            {
                Sounds = new[] { clip },
                Type = TypeFor(cue),
                Volume = 0.8f,
                VolumeRandom = 0.05f,
                PitchRandom = cue == SoundCue.Footstep ? 0.12f : 0.06f,
            };
            _sounds[key] = sound;
        }

        sound.Play(where, _config.SoundVolume.Value);
    }

    // Which of the game's audio presets (mixer group and distance falloff) fits the sound.
    private static AudioManager.AudioType TypeFor(SoundCue cue)
    {
        switch (cue)
        {
            case SoundCue.Footstep:
                return AudioManager.AudioType.Footstep;
            case SoundCue.Alert:
            case SoundCue.Death:
                return AudioManager.AudioType.HighFalloff;
            case SoundCue.AttackSwing:
            case SoundCue.PunchHit:
                return AudioManager.AudioType.Attack;
            default:
                return AudioManager.AudioType.Default;
        }
    }
}
