using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using MonsterKit.Core;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// The kit's front door. A mod calls <see cref="Start"/> once at the end of its plugin's <c>Awake</c>, with a definition for
/// each of its monsters. A monster that fails to start is logged and left out; the mod and the other monsters go on.
/// </summary>
internal static class MonsterHost
{
    /// <summary>For the parts that all monsters of the mod share.</summary>
    public static ManualLogSource Log { get; private set; } = null!;

    public static IReadOnlyList<MonsterRunner> Start(BaseUnityPlugin plugin, params MonsterDefinition[] definitions)
    {
        BepInPlugin mod = plugin.Info.Metadata;
        Log = BepInEx.Logging.Logger.CreateLogSource($"{mod.Name} monsters");

        try
        {
            EnemyDirectorPatch.Apply(mod.GUID + ".monsters");
        }
        catch (Exception e)
        {
            Log.LogError($"The monsters are deaf, because the game's noise method could not be patched: {e}");
        }

        if (definitions.Any(d => d.GameEnemy != null))
        {
            try
            {
                GameEnemyPatch.Apply(mod.GUID + ".enemies");
            }
            catch (Exception e)
            {
                Log.LogError($"The monsters will not appear, because the game's level start or monster choice could not be patched: {e}");
            }
        }

        var started = new List<MonsterRunner>();
        foreach (MonsterDefinition definition in definitions)
        {
            try
            {
                started.Add(Start(plugin, mod, definition));
            }
            catch (Exception e)
            {
                Log.LogError($"Monster '{definition.Name}' could not be set up: {e}");
            }
        }

        return started;
    }

    private static MonsterRunner Start(BaseUnityPlugin plugin, BepInPlugin mod, MonsterDefinition definition)
    {
        ConfigFile file = definition.IsWholeMod
            ? plugin.Config
            : new ConfigFile(Path.Combine(Paths.ConfigPath, $"{mod.GUID}.{definition.Name}.cfg"), true, mod);
        var config = new MonsterConfig(file, definition);

        string folder = Path.GetDirectoryName(plugin.Info.Location) ?? string.Empty;
        var monster = new MonsterContext(
            definition,
            config,
            BepInEx.Logging.Logger.CreateLogSource(definition.Title),
            definition.IsWholeMod ? folder : Path.Combine(folder, "monsters", definition.Name.ToLowerInvariant()),
            MonsterMessage.ChannelOf($"{mod.GUID}/{definition.Name}"));

        string[] unknown = config.UnknownDefaults.ToArray();
        if (unknown.Length > 0)
        {
            monster.Log.LogError($"The definition sets something that does not exist: {string.Join(", ", unknown)}.");
        }

        // An object of its own, so that it does not depend on how the mod treats its plugin object.
        var home = new GameObject($"{mod.GUID} {definition.Name}") { hideFlags = HideFlags.HideAndDontSave };
        UnityEngine.Object.DontDestroyOnLoad(home);
        MonsterRunner runner = home.AddComponent<MonsterRunner>();
        runner.Initialize(monster);
        home.AddComponent<MonsterNetwork>().Initialize(runner, monster);
        if (definition.GameEnemy != null)
        {
            runner.Kind = GameEnemyKind.Add(monster, runner);
        }
        else
        {
            home.AddComponent<MonsterLifecycle>().Initialize(runner, monster);
        }

        monster.Log.LogInfo($"Ready ({(config.Enabled.Value ? "enabled" : "disabled")}): {config.SpawnKey.Value} spawns it, {config.KillKey.Value} kills it. " +
                            $"Files: {monster.Directory}");
        return runner;
    }
}
