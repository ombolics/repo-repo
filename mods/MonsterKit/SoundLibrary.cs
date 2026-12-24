using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using MonsterKit.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace MonsterKit;

/// <summary>
/// Loads the monster's sound files (.wav, .ogg, .mp3) from a folder next to the plugin, once, in the background. The files are
/// private test material and are never part of the repository. Until loading has finished <see cref="Bank"/> is null.
/// </summary>
internal sealed class SoundLibrary
{
    private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

    private readonly ManualLogSource _log;

    public SoundLibrary(ManualLogSource log)
    {
        _log = log;
    }

    public SoundBank? Bank { get; private set; }

    public bool TryGet(string name, out AudioClip clip) => _clips.TryGetValue(name, out clip);

    public IEnumerator Load(string folder)
    {
        string[] files = Array.Empty<string>();
        try
        {
            Directory.CreateDirectory(folder);
            files = Directory.GetFiles(folder)
                .Where(f => AudioTypeOf(f) != null)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception e)
        {
            _log.LogWarning($"Could not read the sound folder {folder}: {e.Message}");
        }

        foreach (string file in files)
        {
            UnityEngine.AudioType type = AudioTypeOf(file)!.Value;
            using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new Uri(file).AbsoluteUri, type);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                _log.LogWarning($"Could not load sound {Path.GetFileName(file)}: {request.error}");
                continue;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
            clip.name = Path.GetFileNameWithoutExtension(file);
            _clips[clip.name] = clip;
        }

        Bank = new SoundBank(_clips.Keys, new SystemRandomSource());
        if (_clips.Count == 0)
        {
            _log.LogInfo($"No sounds found: the monster is silent. Put .wav/.ogg/.mp3 files in {folder} " +
                               "(names with growl, roar, step, swing, hit, throw, release, death).");
            yield break;
        }

        _log.LogInfo($"Loaded {_clips.Count} sound(s): {string.Join(", ", _clips.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))}");
        if (Bank.Missing.Count > 0)
        {
            _log.LogInfo($"No sound file matches: {string.Join(", ", Bank.Missing)} (those moments stay silent).");
        }
    }

    private static UnityEngine.AudioType? AudioTypeOf(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".wav":
                return UnityEngine.AudioType.WAV;
            case ".ogg":
                return UnityEngine.AudioType.OGGVORBIS;
            case ".mp3":
                return UnityEngine.AudioType.MPEG;
            default:
                return null;
        }
    }
}
