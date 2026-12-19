using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace VoiceSwap.Voices;

/// <summary>
/// Applies the active rules to one freshly spawned enemy. The rules name a component type and a public <c>Sound</c>
/// field (as in the game's own code), so a new enemy needs only a line in a pack.txt, not a new patch. The price is
/// that a field renamed by a game update is found only at runtime: it is logged once as a warning, nothing else breaks.
/// </summary>
internal static class SoundApplier
{
    private const BindingFlags AnyInstanceField = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Dictionary<(Type, string), FieldInfo?> FieldCache = new();
    private static readonly HashSet<string> Reported = new(StringComparer.Ordinal);

    public static void ApplyTo(GameObject enemyRoot)
    {
        if (!VoicePacks.Ready)
        {
            Plugin.Log.LogWarning("An enemy spawned before the voice packs finished loading: it keeps vanilla sounds.");
            return;
        }

        var settings = Plugin.Settings;
        var volume = settings.VoiceVolume.Value;

        foreach (var behaviour in enemyRoot.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null)
            {
                continue;
            }

            var type = behaviour.GetType();
            var rules = VoicePacks.RulesFor(type.Name);
            foreach (var resolved in rules)
            {
                var field = GetSoundField(type, resolved.Rule.Field);
                if (field == null)
                {
                    ReportOnce($"missing:{resolved.Rule.SlotKey}",
                        $"{resolved.Rule.SlotKey} (pack '{resolved.Pack}' line {resolved.Rule.Line}): " +
                        "no public/private field of type Sound with that name. The game may have renamed it.");
                    continue;
                }

                if (field.GetValue(behaviour) is not Sound sound)
                {
                    continue;
                }

                sound.Sounds = resolved.Clips;
                sound.Volume = Mathf.Clamp01(sound.Volume * volume);

                if (behaviour is EnemyHunterAnim hunterAnim && resolved.Rule.Field == nameof(EnemyHunterAnim.soundAimStart))
                {
                    HunterAimFix.Apply(hunterAnim, resolved.Clips, settings.AimGlobal.Value, volume);
                }

                ReportOnce($"applied:{resolved.Rule.SlotKey}",
                    $"Applied pack '{resolved.Pack}': {resolved.Rule.SlotKey} -> {resolved.Clips.Length} clip(s).");
            }
        }
    }

    private static FieldInfo? GetSoundField(Type type, string name)
    {
        if (!FieldCache.TryGetValue((type, name), out var field))
        {
            field = type.GetField(name, AnyInstanceField);
            if (field != null && field.FieldType != typeof(Sound))
            {
                field = null;
            }

            FieldCache[(type, name)] = field;
        }

        return field;
    }

    private static void ReportOnce(string key, string message)
    {
        if (Reported.Add(key))
        {
            Plugin.Log.LogInfo(message);
        }
    }
}
