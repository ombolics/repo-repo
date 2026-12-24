using BepInEx.Configuration;
using UnityEngine;

namespace DeathReplay.Config;

/// <summary>
/// All user-facing settings in one place. Every entry is bound once at startup; the mod reads
/// <c>Plugin.Settings.X.Value</c>. Keep keys stable between releases: renaming one resets the player's setting.
/// </summary>
internal sealed class ModConfig
{
    /// <summary>Upper limits of the clip length; the recording buffers are sized for them.</summary>
    public const float MaxSecondsBefore = 20f;
    public const float MaxSecondsAfter = 5f;

    private const string GeneralSection = "General";
    private const string ControlsSection = "Controls";
    private const string RecordingSection = "Recording";
    private const string ScreenSection = "Screen";

    public ModConfig(ConfigFile file)
    {
        Enabled = file.Bind(GeneralSection, "Enabled", true,
            "Master switch. Set to false to disable all behaviour of this mod.");

        WatchKey = file.Bind(ControlsSection, "WatchKey", KeyCode.F4,
            "In the shop: moves the monitor to where you look. Elsewhere: opens or closes one there.");
        TestClipKey = file.Bind(ControlsSection, "TestClipKey", KeyCode.F3,
            "Saves a clip of this moment as if you had died, for trying the mod out. None turns it off.");

        SecondsBefore = file.Bind(RecordingSection, "SecondsBefore", 8f, new ConfigDescription(
            "Seconds kept from before the death.", new AcceptableValueRange<float>(2f, MaxSecondsBefore)));
        SecondsAfter = file.Bind(RecordingSection, "SecondsAfter", 2f, new ConfigDescription(
            "Seconds recorded after the death.", new AcceptableValueRange<float>(0.5f, MaxSecondsAfter)));
        FramesPerSecond = file.Bind(RecordingSection, "FramesPerSecond", 15, new ConfigDescription(
            "Pictures per second. Lower is lighter on the graphics card.", new AcceptableValueRange<int>(5, 30)));
        Resolution = file.Bind(RecordingSection, "Resolution", 540, new ConfigDescription(
            "Height of the picture in pixels (16:9). Lower is lighter on the graphics card.", new AcceptableValueRange<int>(144, 1080)));
        Brightness = file.Bind(RecordingSection, "Brightness", 1.8f, new ConfigDescription(
            "How much the camera brightens dark places. 1 is as dark as the level is.", new AcceptableValueRange<float>(1f, 4f)));
        CameraHeight = file.Bind(RecordingSection, "CameraHeight", 1.7f, new ConfigDescription(
            "How far above the player the camera is, in metres.", new AcceptableValueRange<float>(0f, 4f)));
        CameraDistance = file.Bind(RecordingSection, "CameraDistance", 3.8f, new ConfigDescription(
            "How far behind the player the camera is, in metres.", new AcceptableValueRange<float>(1.5f, 8f)));
        MaxClips = file.Bind(RecordingSection, "MaxClips", 12, new ConfigDescription(
            "How many clips are kept; the oldest is dropped.", new AcceptableValueRange<int>(1, 20)));
        RecordOwnVoice = file.Bind(RecordingSection, "RecordOwnVoice", true,
            "Also records your own microphone. Clips stay in memory on your computer and are gone when you quit.");
        OwnVoiceVolume = file.Bind(RecordingSection, "OwnVoiceVolume", 1f, new ConfigDescription(
            "Loudness of your own voice in the clip.", new AcceptableValueRange<float>(0f, 3f)));

        StationSize = file.Bind(ScreenSection, "StationSize", 1.7f, new ConfigDescription(
            "Width of the picture on the replay station in metres.", new AcceptableValueRange<float>(1f, 1.8f)));
        ScreenVolume = file.Bind(ScreenSection, "Volume", 0.9f, new ConfigDescription(
            "Loudness of the screen.", new AcceptableValueRange<float>(0f, 1f)));
        SharpView = file.Bind(ScreenSection, "SharpView", true,
            "Raises the game's own low picture resolution while you look at the monitor, so it is not pixelated.");
    }

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<KeyCode> WatchKey { get; }

    public ConfigEntry<KeyCode> TestClipKey { get; }

    public ConfigEntry<float> SecondsBefore { get; }

    public ConfigEntry<float> SecondsAfter { get; }

    public ConfigEntry<int> FramesPerSecond { get; }

    public ConfigEntry<int> Resolution { get; }

    public ConfigEntry<float> Brightness { get; }

    public ConfigEntry<float> CameraHeight { get; }

    public ConfigEntry<float> CameraDistance { get; }

    public ConfigEntry<int> MaxClips { get; }

    public ConfigEntry<bool> RecordOwnVoice { get; }

    public ConfigEntry<float> OwnVoiceVolume { get; }

    public ConfigEntry<float> StationSize { get; }

    public ConfigEntry<float> ScreenVolume { get; }

    public ConfigEntry<bool> SharpView { get; }
}
