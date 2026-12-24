using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// All settings of one monster. The defaults written here are the kit's medium monster; a <see cref="MonsterDefinition"/>
/// replaces the ones that make its monster different.
/// </summary>
internal sealed class MonsterConfig
{
    private readonly ConfigFile _file;
    private readonly MonsterDefinition _definition;
    private readonly HashSet<string> _known = new HashSet<string>();

    public MonsterConfig(ConfigFile file, MonsterDefinition definition)
    {
        _file = file;
        _definition = definition;

        Enabled = Bind("General", "Enabled", true, "Turns this monster on or off.");
        BundleFile = Bind("Model", "BundleFile", definition.Name.ToLowerInvariant(),
            "File name of the AssetBundle, looked up in the monster's folder.");
        PrefabName = Bind("Model", "PrefabName", "",
            "Name of the GameObject asset to spawn. Empty = the first one in the bundle (names are logged on load).");
        Scale = Bind("Model", "Scale", 1f, "Uniform scale applied to the spawned model.");
        YawOffset = Bind("Model", "YawOffset", 0f,
            "Extra rotation in degrees around the up axis, if the model faces the wrong way.");
        WalkClipSpeed = Range("Model", "WalkClipSpeed", 0f, 0f, 20f,
            "Speed (m/s, at the model's scale) for which the walk clip was made. The clip is then played as fast as the monster really " +
            "moves, so that its feet do not slide. 0 = unknown.");
        RunClipSpeed = Range("Model", "RunClipSpeed", 0f, 0f, 20f, "The same for the run clip.");
        UseStandardShader = Bind("Model", "UseStandardShader", true,
            "Replaces the model's materials with the engine's Standard shader (same texture). The importer's own unlit shader " +
            "left a dark hole in the model near doorways. Read when the model is spawned.");
        Distance = Bind("Spawn", "Distance", 3f, "How far in front of the camera the model appears, in metres.");
        SpawnKey = Bind("Keys", "SpawnKey", KeyCode.F10, "Spawns the model (replaces the previous one).");
        NextClipKey = Bind("Keys", "NextClipKey", KeyCode.F11,
            "Plays the next animation clip of the model. Only works while AiEnabled is off.");
        KillKey = Bind("Keys", "KillKey", KeyCode.F7, "Kills the monster, so that its death animation can be checked.");

        AiEnabled = Bind("Monster", "AiEnabled", true,
            "The spawned model behaves like a monster (wanders, chases, punches). Off: it only stands there and " +
            "the next-clip key cycles through its animations. Read when the model is spawned.");
        SightRange = Bind("Monster", "SightRange", 12f,
            new ConfigDescription("A player closer than this (metres) can be noticed (see also the Vision section).",
                new AcceptableValueRange<float>(1f, 100f)));
        LoseSightRange = Bind("Monster", "LoseSightRange", 18f,
            new ConfigDescription("A chased player is only lost beyond this distance (metres). Keep it larger than SightRange.",
                new AcceptableValueRange<float>(1f, 150f)));
        Reach = Bind("Monster", "Reach", 2f,
            new ConfigDescription("Distance (metres) at which the monster punches, and within which the punch still hits.",
                new AcceptableValueRange<float>(0.5f, 10f)));
        VisionEnabled = Bind("Vision", "VisionEnabled", true,
            "The monster needs line of sight: walls block it, it sees in a cone, and it loses you when you break contact. " +
            "Off: it always knows where you are within range, even through walls (the old behaviour).");
        ViewCone = Bind("Vision", "ViewCone", 130f,
            new ConfigDescription("Full opening angle (degrees) of its view cone. The game's own monsters see roughly 130.",
                new AcceptableValueRange<float>(10f, 360f)));
        CloseSightRange = Bind("Vision", "CloseSightRange", 3f,
            new ConfigDescription("Within this distance (metres) it notices you from any direction, if nothing blocks the view.",
                new AcceptableValueRange<float>(0f, 20f)));
        CrouchSightFactor = Bind("Vision", "CrouchSightFactor", 0.6f,
            new ConfigDescription("Sight ranges are multiplied by this while you crouch.", new AcceptableValueRange<float>(0f, 1f)));
        CrawlSightFactor = Bind("Vision", "CrawlSightFactor", 0.3f,
            new ConfigDescription("Sight ranges are multiplied by this while you crawl.", new AcceptableValueRange<float>(0f, 1f)));
        ChaseMemory = Bind("Vision", "ChaseMemory", 4f,
            new ConfigDescription("After losing sight of you, the chase goes on towards where it last saw you for this many seconds.",
                new AcceptableValueRange<float>(0f, 60f)));
        SearchSpeed = Bind("Vision", "SearchSpeed", 2.5f,
            new ConfigDescription("Speed (m/s) while checking the last place it saw you, after the chase was lost.",
                new AcceptableValueRange<float>(0.1f, 20f)));
        SearchDuration = Bind("Vision", "SearchDuration", 8f,
            new ConfigDescription("A search gives up after this many seconds even if it never got there.",
                new AcceptableValueRange<float>(0.5f, 120f)));
        WanderSpeed = Bind("Monster", "WanderSpeed", 1.5f,
            new ConfigDescription("Speed while strolling, in metres per second.", new AcceptableValueRange<float>(0.1f, 20f)));
        ChaseSpeed = Bind("Monster", "ChaseSpeed", 3.5f,
            new ConfigDescription("Speed while chasing, in metres per second.", new AcceptableValueRange<float>(0.1f, 20f)));
        WanderRadius = Bind("Monster", "WanderRadius", 8f,
            new ConfigDescription("How far from itself (metres) a stroll destination is picked.", new AcceptableValueRange<float>(1f, 50f)));
        TurnSpeed = Bind("Monster", "TurnSpeed", 240f,
            new ConfigDescription("How fast the monster turns, in degrees per second.", new AcceptableValueRange<float>(10f, 1440f)));
        AttackCooldown = Bind("Monster", "AttackCooldown", 1.5f,
            new ConfigDescription("Pause (seconds) between the end of one punch and the start of the next.",
                new AcceptableValueRange<float>(0f, 30f)));
        PunchMoment = Bind("Monster", "PunchMoment", 0.5f,
            new ConfigDescription("Where in the attack animation the punch lands: 0 = at the start, 1 = at the end.",
                new AcceptableValueRange<float>(0f, 1f)));
        PunchDamage = Bind("Monster", "PunchDamage", 10,
            new ConfigDescription("Health a landed punch takes from the local player (a player has 100 by default).",
                new AcceptableValueRange<int>(1, 1000)));
        ThrowEnabled = Bind("Throw", "ThrowEnabled", true,
            "The monster hurls an exploding barrel at a chased player who is too far away to punch.");
        ThrowMinRange = Bind("Throw", "ThrowMinRange", 4f,
            new ConfigDescription("Only throws when the player is at least this far away (metres).", new AcceptableValueRange<float>(0.5f, 50f)));
        ThrowMaxRange = Bind("Throw", "ThrowMaxRange", 10f,
            new ConfigDescription("Only throws when the player is at most this far away (metres).", new AcceptableValueRange<float>(1f, 100f)));
        ThrowCooldown = Bind("Throw", "ThrowCooldown", 6f,
            new ConfigDescription("Seconds between the end of one throw and the next.", new AcceptableValueRange<float>(0f, 120f)));
        ThrowMoment = Bind("Throw", "ThrowMoment", 0.5f,
            new ConfigDescription("Where in the throw animation the barrel leaves the hand: 0 = start, 1 = end.",
                new AcceptableValueRange<float>(0f, 1f)));
        ThrowClip = Bind("Throw", "ThrowClip", "",
            "Exact name of the animation clip used for the throw. Empty = pick automatically (a clip named throw/toss, " +
            "else the first spell/cast clip). The clip names are written to the log when the model is first spawned.");
        ThrowFlightTime = Bind("Throw", "ThrowFlightTime", 0.9f,
            new ConfigDescription("How long the barrel flies, in seconds. Shorter = faster and flatter.", new AcceptableValueRange<float>(0.2f, 5f)));
        ThrowHeight = Bind("Throw", "ThrowHeight", 1.4f,
            new ConfigDescription("Height above the monster's feet where the barrel leaves its hand, in metres.", new AcceptableValueRange<float>(0.2f, 5f)));
        ExplosionSize = Bind("Throw", "ExplosionSize", 1.0f,
            new ConfigDescription("Size of the explosion (the game's grenade uses 1.2). Bigger = wider reach.", new AcceptableValueRange<float>(0.2f, 5f)));
        ExplosionDamage = Bind("Throw", "ExplosionDamage", 30,
            new ConfigDescription("Health the explosion takes from a player at its centre (the game's grenade does 75).",
                new AcceptableValueRange<int>(0, 1000)));
        ExplosionForce = Bind("Throw", "ExplosionForce", 4f,
            new ConfigDescription("Knockback multiplier of the explosion (the game's grenade uses 4). 0 = no knockback.",
                new AcceptableValueRange<float>(0f, 20f)));
        PunchForce = Range("Monster", "PunchForce", 6f, 0f, 50f, "How hard a punch pushes the player.");
        PunchTumbleTime = Range("Monster", "PunchTumbleTime", 1f, 0f, 10f,
            "Seconds a punched player lies on the ground. 0 = the punch only pushes. Every player's own setting applies to them.");
        DetectionTime = Range("Vision", "DetectionTime", 1f, 0f, 30f,
            "Seconds you have to stay in its view before it notices you (0 = at once). Right next to it you are always noticed at once.");
        CrouchDetectionTime = Range("Vision", "CrouchDetectionTime", 2.5f, 0f, 30f, "The same while you crouch.");
        CrawlDetectionTime = Range("Vision", "CrawlDetectionTime", 5f, 0f, 30f, "The same while you crawl.");
        NoticeDuration = Range("Behaviour", "NoticeDuration", 0.8f, 0f, 10f,
            "Seconds it stands and threatens you before it starts running. 0 = it runs at once.");
        NoticeClip = Bind("Behaviour", "NoticeClip", "", "Exact name of the animation clip for that moment. Empty = pick automatically.");
        HearingEnabled = Bind("Behaviour", "HearingEnabled", true,
            "It goes to look at noises, the same ones the game's monsters react to (impacts, gunshots, doors, explosions).");
        HearingFactor = Range("Behaviour", "HearingFactor", 1f, 0f, 10f, "How far it hears, compared with the game's monsters.");
        BackAwayChance = Range("Behaviour", "BackAwayChance", 0.5f, 0f, 1f,
            "Chance that it backs off after a punch to throw a barrel at you, if a throw is ready. 0 = never.");
        BackAwaySpeed = Range("Behaviour", "BackAwaySpeed", 3.5f, 0.1f, 20f, "Speed (m/s) while backing off.");
        DemandEnabled = Bind("Demand", "DemandEnabled", false,
            "Only for monsters that want something from you: it asks first and attacks if it does not get it. Off: it just attacks.");
        DemandRange = Range("Demand", "DemandRange", 3f, 0.5f, 20f, "How close (metres) it comes to make its demand.");
        DemandEscapeRange = Range("Demand", "DemandEscapeRange", 8f, 1f, 100f,
            "Getting further away than this (metres) for 2 seconds counts as refusing.");
        DemandContentTime = Range("Demand", "DemandContentTime", 45f, 0f, 3600f,
            "Seconds it leaves everybody alone after it got what it wanted.");
        RoamLevelPoints = Bind("Behaviour", "RoamLevelPoints", true,
            "It patrols the same points of the level as the game's monsters. Off: it strolls to random spots within WanderRadius.");
        RoamDistance = Range("Behaviour", "RoamDistance", 18f, 5f, 100f, "How far away (metres) the next patrol point can be.");
        PushObstacles = Bind("Behaviour", "PushObstacles", true, "It pushes doors open and loose objects aside.");
        MaxHealth = Bind("Health", "MaxHealth", 150,
            new ConfigDescription("Its health. 0 = it cannot be killed (except by the kill key).", new AcceptableValueRange<int>(0, 100000)));
        BodyRadius = Range("Health", "BodyRadius", 0.6f, 0.1f, 5f, "Radius (metres) of the body that can be hit.");
        BodyHeight = Range("Health", "BodyHeight", 2f, 0.3f, 10f, "Height (metres) of the body that can be hit.");
        HurtByObjects = Bind("Health", "HurtByObjects", true, "Objects thrown at it hurt it, more when heavy and fast.");
        ObjectStunMass = Range("Health", "ObjectStunMass", 1.5f, 0f, 100f, "A fast object at least this heavy knocks it out.");
        ObjectStunTime = Range("Health", "ObjectStunTime", 2f, 0f, 30f, "Seconds it is knocked out by such an object.");
        StunClip = Bind("Health", "StunClip", "", "Exact name of the animation clip while it is knocked out. Empty = pick automatically.");
        CorpseTime = Range("Health", "CorpseTime", 6f, 0f, 600f, "Seconds the body stays after it was killed (not by the kill key).");
        DropValuable = Bind("Health", "DropValuable", true,
            "A killed monster leaves the same valuable as the game's medium monsters, at most 3 per level.");
        AutoSpawn = Bind("Lifecycle", "AutoSpawn", false,
            "It shows up by itself in every level, leaves after a while and comes back, instead of only on the spawn key. Host only.");
        if (definition.GameEnemy != null)
        {
            InRotation = Bind("Lifecycle", "InRotation", true,
                "The game picks it at random for levels, as often as its own monsters of danger level 2 (at most one per level). " +
                "Only when every player has the mod. Off: it only comes on the spawn key. Host only.");
        }

        FirstSpawnMin = Range("Lifecycle", "FirstSpawnMin", 60f, 0f, 3600f, "Earliest first visit, seconds after the level starts.");
        FirstSpawnMax = Range("Lifecycle", "FirstSpawnMax", 180f, 0f, 3600f, "Latest first visit.");
        StayMin = Range("Lifecycle", "StayMin", 90f, 5f, 3600f, "Shortest stay in seconds.");
        StayMax = Range("Lifecycle", "StayMax", 180f, 5f, 3600f, "Longest stay in seconds.");
        RespawnMin = Range("Lifecycle", "RespawnMin", 60f, 0f, 3600f, "Shortest break between visits (three times as long after it was killed).");
        RespawnMax = Range("Lifecycle", "RespawnMax", 150f, 0f, 3600f, "Longest break between visits.");
        NetworkEnabled = Bind("Network", "NetworkEnabled", true,
            "Multiplayer: the host's monster is shown to, and can hurt, every player who has this mod and the same model file.");
        SoundsEnabled = Bind("Sound", "SoundsEnabled", true,
            "The monster makes the noises it finds files for (see SoundFolder). Off: silent.");
        SoundFolder = Bind("Sound", "SoundFolder", "sounds",
            "Folder with the monster's .wav/.ogg/.mp3 files, in the monster's folder. Names decide when a file plays: " +
            "growl (idle), roar (notices you), step, swing, hit, throw, release (barrel leaves the hand), death.");
        SoundVolume = Bind("Sound", "SoundVolume", 1f,
            new ConfigDescription("Volume multiplier for all the monster's sounds.", new AcceptableValueRange<float>(0f, 3f)));
        IdleSoundMin = Bind("Sound", "IdleSoundMin", 6f,
            new ConfigDescription("Shortest time (seconds) between idle growls.", new AcceptableValueRange<float>(0.5f, 120f)));
        IdleSoundMax = Bind("Sound", "IdleSoundMax", 14f,
            new ConfigDescription("Longest time (seconds) between idle growls.", new AcceptableValueRange<float>(0.5f, 120f)));
        StepLength = Bind("Sound", "StepLength", 1.1f,
            new ConfigDescription("Distance (metres) covered per footstep sound. Smaller = more steps.", new AcceptableValueRange<float>(0.2f, 5f)));
        RunStepLength = Range("Sound", "RunStepLength", 0f, 0f, 5f, "The same while it runs. 0 = as StepLength.");
        DamageEnabled = Bind("Monster", "DamageEnabled", true,
            "Off: punches are played but never hurt anyone (useful for looking at the animations in peace).");
    }

    /// <summary>Names in the definition's defaults that are not settings (typing mistakes).</summary>
    public IEnumerable<string> UnknownDefaults => _definition.Defaults.Keys.Where(k => !_known.Contains(k));

    private ConfigEntry<float> Range(string section, string key, float value, float min, float max, string text)
    {
        return Bind(section, key, value, new ConfigDescription(text, new AcceptableValueRange<float>(min, max)));
    }

    private ConfigEntry<T> Bind<T>(string section, string key, T value, string text) => Bind(section, key, value, new ConfigDescription(text));

    private ConfigEntry<T> Bind<T>(string section, string key, T value, ConfigDescription description)
    {
        _known.Add(key);
        if (_definition.Defaults.TryGetValue(key, out object special))
        {
            // Lets a definition say 3 where the setting is a float.
            value = special is T exact ? exact : (T)Convert.ChangeType(special, typeof(T), CultureInfo.InvariantCulture);
        }

        return _file.Bind(section, key, value, description);
    }

    public ConfigEntry<bool> Enabled { get; }

    /// <summary>Only there for monsters with <see cref="MonsterDefinition.GameEnemy"/>.</summary>
    public ConfigEntry<bool>? InRotation { get; }

    public ConfigEntry<string> BundleFile { get; }

    public ConfigEntry<string> PrefabName { get; }

    public ConfigEntry<float> Scale { get; }

    public ConfigEntry<float> YawOffset { get; }

    public ConfigEntry<float> WalkClipSpeed { get; }

    public ConfigEntry<float> RunClipSpeed { get; }

    public ConfigEntry<bool> UseStandardShader { get; }

    public ConfigEntry<float> Distance { get; }

    public ConfigEntry<KeyCode> SpawnKey { get; }

    public ConfigEntry<KeyCode> NextClipKey { get; }

    public ConfigEntry<KeyCode> KillKey { get; }

    public ConfigEntry<bool> AiEnabled { get; }

    public ConfigEntry<float> SightRange { get; }

    public ConfigEntry<float> LoseSightRange { get; }

    public ConfigEntry<float> Reach { get; }

    public ConfigEntry<bool> VisionEnabled { get; }

    public ConfigEntry<float> ViewCone { get; }

    public ConfigEntry<float> CloseSightRange { get; }

    public ConfigEntry<float> CrouchSightFactor { get; }

    public ConfigEntry<float> CrawlSightFactor { get; }

    public ConfigEntry<float> ChaseMemory { get; }

    public ConfigEntry<float> SearchSpeed { get; }

    public ConfigEntry<float> SearchDuration { get; }

    public ConfigEntry<float> WanderSpeed { get; }

    public ConfigEntry<float> ChaseSpeed { get; }

    public ConfigEntry<float> WanderRadius { get; }

    public ConfigEntry<float> TurnSpeed { get; }

    public ConfigEntry<float> AttackCooldown { get; }

    public ConfigEntry<float> PunchMoment { get; }

    public ConfigEntry<int> PunchDamage { get; }

    public ConfigEntry<bool> DamageEnabled { get; }

    public ConfigEntry<bool> SoundsEnabled { get; }

    public ConfigEntry<string> SoundFolder { get; }

    public ConfigEntry<float> SoundVolume { get; }

    public ConfigEntry<float> IdleSoundMin { get; }

    public ConfigEntry<float> IdleSoundMax { get; }

    public ConfigEntry<float> StepLength { get; }

    public ConfigEntry<float> RunStepLength { get; }

    public ConfigEntry<bool> ThrowEnabled { get; }

    public ConfigEntry<float> ThrowMinRange { get; }

    public ConfigEntry<float> ThrowMaxRange { get; }

    public ConfigEntry<float> ThrowCooldown { get; }

    public ConfigEntry<float> ThrowMoment { get; }

    public ConfigEntry<string> ThrowClip { get; }

    public ConfigEntry<float> ThrowFlightTime { get; }

    public ConfigEntry<float> ThrowHeight { get; }

    public ConfigEntry<float> ExplosionSize { get; }

    public ConfigEntry<int> ExplosionDamage { get; }

    public ConfigEntry<float> ExplosionForce { get; }

    public ConfigEntry<float> PunchForce { get; }

    public ConfigEntry<float> PunchTumbleTime { get; }

    public ConfigEntry<float> DetectionTime { get; }

    public ConfigEntry<float> CrouchDetectionTime { get; }

    public ConfigEntry<float> CrawlDetectionTime { get; }

    public ConfigEntry<float> NoticeDuration { get; }

    public ConfigEntry<string> NoticeClip { get; }

    public ConfigEntry<bool> HearingEnabled { get; }

    public ConfigEntry<float> HearingFactor { get; }

    public ConfigEntry<float> BackAwayChance { get; }

    public ConfigEntry<float> BackAwaySpeed { get; }

    public ConfigEntry<bool> DemandEnabled { get; }

    public ConfigEntry<float> DemandRange { get; }

    public ConfigEntry<float> DemandEscapeRange { get; }

    public ConfigEntry<float> DemandContentTime { get; }

    public ConfigEntry<bool> RoamLevelPoints { get; }

    public ConfigEntry<float> RoamDistance { get; }

    public ConfigEntry<bool> PushObstacles { get; }

    public ConfigEntry<int> MaxHealth { get; }

    public ConfigEntry<float> BodyRadius { get; }

    public ConfigEntry<float> BodyHeight { get; }

    public ConfigEntry<bool> HurtByObjects { get; }

    public ConfigEntry<float> ObjectStunMass { get; }

    public ConfigEntry<float> ObjectStunTime { get; }

    public ConfigEntry<string> StunClip { get; }

    public ConfigEntry<float> CorpseTime { get; }

    public ConfigEntry<bool> DropValuable { get; }

    public ConfigEntry<bool> AutoSpawn { get; }

    public ConfigEntry<float> FirstSpawnMin { get; }

    public ConfigEntry<float> FirstSpawnMax { get; }

    public ConfigEntry<float> StayMin { get; }

    public ConfigEntry<float> StayMax { get; }

    public ConfigEntry<float> RespawnMin { get; }

    public ConfigEntry<float> RespawnMax { get; }

    public ConfigEntry<bool> NetworkEnabled { get; }
}
