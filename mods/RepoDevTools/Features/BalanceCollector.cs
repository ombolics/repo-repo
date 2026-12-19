using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using RepoDevTools.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RepoDevTools.Features;

/// <summary>
/// Reads the running game into a <see cref="BalanceDump"/>: game access only, the rules (which curve at which level)
/// live in <see cref="PerLevelPlan"/>. Typed access is limited to long-standing singletons; everything else goes through
/// <see cref="UnityObjectReader"/> so newer or renamed fields do not break the build.
/// </summary>
internal static class BalanceCollector
{
    private static readonly string[] _itemFieldsToSkip = { "description" };

    public static BalanceDump Collect(out string fileBaseName)
    {
        var run = RunManager.instance;
        bool hasRun = UnityObjectReader.Exists(run);
        int levelsCompleted = hasRun ? run.levelsCompleted : 0;
        Level? level = hasRun ? run.levelCurrent : null;
        string levelName = UnityObjectReader.Exists(level) ? level.name : "none";
        string version = GameVersion();

        var dump = new BalanceDump($"R.E.P.O. {version} balance dump, levelsCompleted {levelsCompleted}, {levelName}");
        AddContext(dump, version, levelsCompleted, level);
        dump.Tables.Add(PerLevelPlan.BuildTable(PerLevelPlan.DefaultLastLevel, EvaluateCurve));
        AddEnemySetups(dump);
        AddLevelValuables(dump, level);
        AddItems(dump);
        AddComponents(dump, level);

        fileBaseName = DumpFileName.Build(version, levelsCompleted, levelName);
        return dump;
    }

    private static string GameVersion()
    {
        // BuildManager.version is the "Version - RELEASE" asset; read by name so a renamed field means "unknown", not a build error.
        object? versionAsset = UnityObjectReader.ReadRaw(BuildManager.instance, "version");
        return UnityObjectReader.ReadRaw(versionAsset, "title") is string title && title.Length > 0 ? title : "unknown";
    }

    private static void AddContext(BalanceDump dump, string version, int levelsCompleted, Level? level)
    {
        List<DumpField> context = dump.Context;
        context.Add(new DumpField("tool", $"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION}"));
        context.Add(new DumpField("gameVersion", version));
        context.Add(new DumpField("capturedAtUtc", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)));
        context.Add(new DumpField("levelsCompleted", levelsCompleted));
        context.Add(new DumpField("levelShown", levelsCompleted + 1));
        context.Add(new DumpField("level", UnityObjectReader.Exists(level) ? level.name : null));
        context.Add(new DumpField("levelNarrativeName", UnityObjectReader.Exists(level) ? level.NarrativeName : null));
        context.Add(new DumpField("levelKind", LevelKind()));
        context.Add(new DumpField("multiplayer", SemiFunc.IsMultiplayer()));
        context.Add(new DumpField("hostOrSingleplayer", SemiFunc.IsMasterClientOrSingleplayer()));
        var director = GameDirector.instance;
        context.Add(new DumpField("playerCount", UnityObjectReader.Exists(director) && director.PlayerList != null ? (object)director.PlayerList.Count : null));

        // The x axis of every curve: our mirror (used for the per-level table) next to the game's own value right now.
        float[] mirror =
        {
            DifficultyAxis.Multiplier1(levelsCompleted),
            DifficultyAxis.Multiplier2(levelsCompleted),
            DifficultyAxis.Multiplier3(levelsCompleted),
        };
        float?[] game = { GameMultiplier(1), GameMultiplier(2), GameMultiplier(3) };
        for (int i = 0; i < mirror.Length; i++)
        {
            context.Add(new DumpField($"m{i + 1}", mirror[i]));
            context.Add(new DumpField($"m{i + 1} (game)", game[i]));
        }

        context.Add(new DumpField("axisCheck", AxisCheck(mirror, game)));

        // What this level actually got, to check the curves against.
        context.Add(new DumpField("enemies picked (totalAmount)", UnityObjectReader.ReadValue(EnemyDirector.instance, "totalAmount")));
        context.Add(new DumpField("extractionPoints", UnityObjectReader.ReadValue(RoundDirector.instance, "extractionPoints")));
        context.Add(new DumpField("haulGoalMax (value of all valuables)", UnityObjectReader.ReadValue(RoundDirector.instance, "haulGoalMax")));
        context.Add(new DumpField("haulGoal (quota)", UnityObjectReader.ReadValue(RoundDirector.instance, "haulGoal")));
    }

    private static string LevelKind()
    {
        if (!UnityObjectReader.Exists(RunManager.instance))
        {
            return "unknown";
        }

        if (SemiFunc.RunIsArena())
        {
            return "arena";
        }

        if (SemiFunc.RunIsShop())
        {
            return "shop";
        }

        if (SemiFunc.RunIsLobby())
        {
            return "lobby (truck)";
        }

        return SemiFunc.RunIsLevel() ? "run level" : "menu or other";
    }

    /// <summary>The game's <c>SemiFunc.RunGetDifficultyMultiplierN()</c>, or null if this game version has no such method.</summary>
    private static float? GameMultiplier(int n)
    {
        MethodInfo? method = typeof(SemiFunc).GetMethod(
            "RunGetDifficultyMultiplier" + n.ToString(CultureInfo.InvariantCulture),
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
            null,
            Type.EmptyTypes,
            null);
        return method?.Invoke(null, null) is float value ? value : null;
    }

    private static string AxisCheck(float[] mirror, float?[] game)
    {
        for (int i = 0; i < mirror.Length; i++)
        {
            if (game[i] is null)
            {
                return $"not checked: SemiFunc.RunGetDifficultyMultiplier{i + 1} not found in this game version";
            }

            if (game[i] != mirror[i])
            {
                return $"MISMATCH on m{i + 1}: the game changed its difficulty formula; update RepoDevTools.Core.DifficultyAxis " +
                       "and PerLevelPlan before trusting the per-level table";
            }
        }

        return "ok";
    }

    private static float? EvaluateCurve(string component, string curveField, float x) =>
        UnityObjectReader.ReadRaw(Director(component), curveField) is AnimationCurve curve ? curve.Evaluate(x) : null;

    private static Object? Director(string component) => component switch
    {
        PerLevelPlan.EnemyDirector => EnemyDirector.instance,
        PerLevelPlan.RoundDirector => RoundDirector.instance,
        PerLevelPlan.ValuableDirector => ValuableDirector.instance,
        PerLevelPlan.LevelGenerator => LevelGenerator.Instance,
        _ => null,
    };

    private static void AddEnemySetups(BalanceDump dump)
    {
        var director = EnemyDirector.instance;
        if (!UnityObjectReader.Exists(director))
        {
            return;
        }

        AddSetupTable(dump, 1, director.enemiesDifficulty1);
        AddSetupTable(dump, 2, director.enemiesDifficulty2);
        AddSetupTable(dump, 3, director.enemiesDifficulty3);
    }

    private static void AddSetupTable(BalanceDump dump, int danger, List<EnemySetup>? setups)
    {
        if (setups == null)
        {
            return;
        }

        var records = new List<IReadOnlyList<DumpField>>();
        foreach (EnemySetup setup in setups)
        {
            if (UnityObjectReader.Exists(setup))
            {
                records.Add(UnityObjectReader.Flatten(setup, nestedDepth: 1));
            }
        }

        dump.Tables.Add(DumpTable.FromRecords(
            $"enemiesDifficulty{danger}",
            records,
            $"Danger-{danger} pool, {records.Count} setups. Pick weight and eligibility (levelsCompleted range, runsPlayed): " +
            "see docs/game/enemies.md."));
    }

    private static void AddLevelValuables(BalanceDump dump, Level? level)
    {
        if (!UnityObjectReader.Exists(level) || level.ValuablePresets == null)
        {
            return;
        }

        var table = new DumpTable(
            "valuables (current level presets)",
            new[] { "preset", "list", "valuable", "volumeType", "valueMin", "valueMax", "fragility", "durability" },
            "Valuables this level can spawn, from Level.ValuablePresets. Value = Random(valueMin, valueMax) rounded to $100, " +
            "not scaled by level; fragility/durability decide value loss (docs/game/valuables-and-extraction.md).");
        foreach (LevelValuables preset in level.ValuablePresets)
        {
            if (!UnityObjectReader.Exists(preset))
            {
                continue;
            }

            foreach (FieldInfo field in UnityObjectReader.InstanceFields(preset.GetType()))
            {
                if (!(UnityObjectReader.ReadRaw(preset, field.Name) is IList entries))
                {
                    continue;
                }

                foreach (object? entry in entries)
                {
                    GameObject? prefab = UnityObjectReader.ResolvePrefab(entry);
                    ValuableObject? valuable = UnityObjectReader.Exists(prefab) ? prefab.GetComponent<ValuableObject>() : null;
                    bool hasValue = UnityObjectReader.Exists(valuable) && UnityObjectReader.Exists(valuable.valuePreset);
                    bool hasDurability = UnityObjectReader.Exists(valuable) && UnityObjectReader.Exists(valuable.durabilityPreset);
                    table.AddRow(
                        preset.name,
                        field.Name,
                        UnityObjectReader.EntryText(entry),
                        UnityObjectReader.Exists(valuable) ? valuable.volumeType.ToString() : null,
                        hasValue ? (object)valuable!.valuePreset.valueMin : null,
                        hasValue ? (object)valuable!.valuePreset.valueMax : null,
                        hasDurability ? (object)valuable!.durabilityPreset.fragility : null,
                        hasDurability ? (object)valuable!.durabilityPreset.durability : null);
                }
            }
        }

        dump.Tables.Add(table);
    }

    private static void AddItems(BalanceDump dump)
    {
        var stats = StatsManager.instance;
        if (!UnityObjectReader.Exists(stats) || stats.itemDictionary == null)
        {
            return;
        }

        var records = new List<IReadOnlyList<DumpField>>();
        foreach (KeyValuePair<string, Item> pair in stats.itemDictionary.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (UnityObjectReader.Exists(pair.Value))
            {
                records.Add(UnityObjectReader.Flatten(pair.Value, nestedDepth: 1, _itemFieldsToSkip));
            }
        }

        dump.Tables.Add(DumpTable.FromRecords(
            "items (StatsManager.itemDictionary)",
            records,
            "Shop price in $K = Random(value.valueMin, value.valueMax) x ShopManager.itemValueMultiplier / 1000, rounded up, " +
            "then per-type adjustments (docs/game/items-and-shop.md)."));
    }

    private static void AddComponents(BalanceDump dump, Level? level)
    {
        dump.Components.Add(UnityObjectReader.ReadComponent(nameof(EnemyDirector), EnemyDirector.instance));
        dump.Components.Add(UnityObjectReader.ReadComponent(nameof(RoundDirector), RoundDirector.instance));
        dump.Components.Add(UnityObjectReader.ReadComponent(nameof(ValuableDirector), ValuableDirector.instance));
        dump.Components.Add(UnityObjectReader.ReadComponent(nameof(LevelGenerator), LevelGenerator.Instance));
        dump.Components.Add(UnityObjectReader.ReadComponent(
            nameof(ShopManager),
            ShopManager.instance,
            "Price tuning (itemValueMultiplier, upgradeValueIncrease, healthPackValueIncrease, crystalValueIncrease) is in the fields."));
        if (UnityObjectReader.Exists(level))
        {
            dump.Components.Add(UnityObjectReader.ReadComponent("Level " + level.name, level));
        }
    }
}
