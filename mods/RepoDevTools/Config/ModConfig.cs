using BepInEx.Configuration;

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
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<bool> DumpOnLevelStart { get; }

    public ConfigEntry<bool> UnlockDebugConsole { get; }
}
