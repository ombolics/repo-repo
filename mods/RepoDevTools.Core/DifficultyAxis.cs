using System;

namespace RepoDevTools.Core;

/// <summary>
/// The x axis of the game's difficulty curves, as a function of <c>RunManager.levelsCompleted</c> (the level number shown
/// in game is one higher). Mirrors <c>SemiFunc.RunGetDifficultyMultiplier1..3</c> as verified on game v0.5.4:
/// multiplier 1 rises 0..1 over levels 0-9, multiplier 2 over 10-19, multiplier 3 over 20-29.
/// The dump compares these with the game's own values, so a game update that changes the formula shows up there.
/// </summary>
public static class DifficultyAxis
{
    public static float Multiplier1(int levelsCompleted) => Clamp01(levelsCompleted / 9f);

    public static float Multiplier2(int levelsCompleted) => Clamp01((levelsCompleted - 9) / 10f);

    public static float Multiplier3(int levelsCompleted) => Clamp01((levelsCompleted - 19) / 10f);

    private static float Clamp01(float value) => Math.Min(Math.Max(value, 0f), 1f);
}
