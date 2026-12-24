using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace RepoDevTools.Config;

/// <summary>
/// All settings in one place (<c>BepInEx/config/ombolics.RepoDevTools.cfg</c>). Keys stay stable so a developer's
/// local config survives updates of the tool.
/// </summary>
internal sealed class ModConfig
{
    private const string GeneralSection = "General";
    private const string BalanceDumpSection = "BalanceDump";
    private const string DebugConsoleSection = "DebugConsole";
    private const string ControlsSection = "Controls";

    public ModConfig(ConfigFile file)
    {
        Enabled = file.Bind(
            GeneralSection,
            "Enabled",
            true,
            "Master switch. Set to false to disable everything this plugin does.");

        DumpOnLevelStart = file.Bind(
            BalanceDumpSection,
            "DumpOnLevelStart",
            true,
            "Write the balance data dump (JSON + Markdown) to BepInEx/RepoDevTools/ each time a level has finished generating.");

        UnlockDebugConsole = file.Bind(
            DebugConsoleSection,
            "UnlockDebugConsole",
            false,
            "LOCAL TESTING ONLY. Switches on the game's developer debug console (default key: backquote `) so its developer " +
            "commands (spawn, cash, upgrade, godmode, level, noenemies, ...) can be used to test mods. Commands such as cash " +
            "and upgrade change the current save: use a throwaway save. Never use it in public lobbies.");

        NextLevelKey = file.Bind(
            ControlsSection,
            "NextLevelKey",
            Key.F2,
            "Completes the current level at once and goes on (level -> shop -> truck -> level). Host and singleplayer only. " +
            "It counts as a completed level in the save. None turns it off.");
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<bool> DumpOnLevelStart { get; }

    public ConfigEntry<bool> UnlockDebugConsole { get; }

    public ConfigEntry<Key> NextLevelKey { get; }
}
