using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VoiceSwap.Audio;
using VoiceSwap.Core;

namespace VoiceSwap.Voices;

/// <summary>A rule of an active pack with its clips already resolved to loaded audio.</summary>
internal sealed class ResolvedRule
{
    public ResolvedRule(string pack, PackRule rule, AudioClip[] clips)
    {
        Pack = pack;
        Rule = rule;
        Clips = clips;
    }

    public string Pack { get; }

    public PackRule Rule { get; }

    public AudioClip[] Clips { get; }
}

/// <summary>
/// Finds the packs on disk, loads their clips, and answers "which rules apply to a component of type X".
/// Packs are processed in alphabetical order; the first pack to claim a slot owns it.
/// </summary>
internal static class VoicePacks
{
    private static readonly Dictionary<string, List<ResolvedRule>> ByComponentType = new(StringComparer.Ordinal);

    /// <summary>False until every pack has finished loading; enemies spawned earlier keep vanilla sounds.</summary>
    public static bool Ready { get; private set; }

    public static IReadOnlyList<ResolvedRule> RulesFor(string componentTypeName) =>
        ByComponentType.TryGetValue(componentTypeName, out var rules) ? rules : Array.Empty<ResolvedRule>();

    public static IEnumerator LoadAll(string root, HashSet<string> disabled)
    {
        Ready = false;
        ByComponentType.Clear();

        if (!Directory.Exists(root))
        {
            Plugin.Log.LogWarning($"Packs folder not found: {root}");
            Ready = true;
            yield break;
        }

        var folders = Directory.GetDirectories(root);
        Array.Sort(folders, StringComparer.OrdinalIgnoreCase);

        var claims = new SlotClaims();
        foreach (var folder in folders)
        {
            var name = Path.GetFileName(folder);
            var packFile = Path.Combine(folder, "pack.txt");
            if (!File.Exists(packFile))
            {
                continue;
            }

            if (disabled.Contains(name))
            {
                Plugin.Log.LogInfo($"Pack '{name}' is disabled in the config.");
                continue;
            }

            var parsed = PackParser.Parse(File.ReadAllText(packFile));
            foreach (var error in parsed.Errors)
            {
                Plugin.Log.LogWarning($"Pack '{name}' pack.txt {error}");
            }

            var bank = new ClipBank();
            yield return bank.Load(folder);

            var accepted = 0;
            foreach (var rule in parsed.Rules)
            {
                if (!claims.TryClaim(rule, name, out var owner))
                {
                    Plugin.Log.LogWarning($"Pack '{name}' line {rule.Line}: {rule.SlotKey} is already used by pack '{owner}', skipped.");
                    continue;
                }

                var missing = new List<string>();
                var clips = bank.Get(rule.Clips, missing);
                foreach (var m in missing)
                {
                    Plugin.Log.LogWarning($"Pack '{name}' line {rule.Line}: clip '{m}.ogg' not found or not loadable.");
                }

                if (clips.Length == 0)
                {
                    continue;
                }

                if (!ByComponentType.TryGetValue(rule.ComponentType, out var list))
                {
                    list = new List<ResolvedRule>();
                    ByComponentType[rule.ComponentType] = list;
                }

                list.Add(new ResolvedRule(name, rule, clips));
                accepted++;
            }

            Plugin.Log.LogInfo($"Pack '{name}': {bank.Count} clip(s) loaded, {accepted} rule(s) active.");
        }

        Ready = true;
    }
}
