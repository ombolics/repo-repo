using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace VoiceSwap.Audio;

/// <summary>The decoded clips of one pack folder, by file name without extension.</summary>
internal sealed class ClipBank
{
    private readonly Dictionary<string, AudioClip> _clips = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _clips.Count;

    /// <summary>Loads every .ogg in <paramref name="folder"/>. Asynchronous, finishes long before a level exists.</summary>
    public IEnumerator Load(string folder)
    {
        foreach (var path in Directory.GetFiles(folder, "*.ogg"))
        {
            // Uri escapes spaces and non-ASCII characters; plain "file://" + path would not.
            using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.OGGVORBIS);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Plugin.Log.LogWarning($"Could not load {path}: {request.error}");
                continue;
            }

            var clip = DownloadHandlerAudioClip.GetContent(request);
            var name = Path.GetFileNameWithoutExtension(path);
            clip.name = "VoiceSwap_" + name;
            _clips[name] = clip;
        }
    }

    /// <summary>The loaded clips among <paramref name="names"/>; missing names are reported through <paramref name="missing"/>.</summary>
    public AudioClip[] Get(IReadOnlyList<string> names, List<string> missing)
    {
        var found = new List<AudioClip>(names.Count);
        foreach (var name in names)
        {
            if (_clips.TryGetValue(name, out var clip))
            {
                found.Add(clip);
            }
            else
            {
                missing.Add(name);
            }
        }

        return found.ToArray();
    }
}
