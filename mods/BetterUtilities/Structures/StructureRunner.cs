using System;
using System.Collections.Generic;
using System.Linq;
using BetterUtilities.Core.Decoy;
using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using UnityEngine;

namespace BetterUtilities.Structures;

/// <summary>
/// Drives the ability every frame: choosing and aiming for the local player, and all structures in the level. A player asks, the
/// host decides whether it is built and when it falls.
/// </summary>
internal sealed class StructureRunner : MonoBehaviour
{
    // A press shorter than this switches between bridge and tower, a longer one aims.
    private const float TapSeconds = 0.22f;

    // An answer that takes longer than this is not coming.
    private const float AnswerSeconds = 3f;

    // How long a client waits for the host's word after a structure's time is up.
    private const float HostSilence = 3f;

    private static readonly string[] BridgeIcon =
    {
        "................",
        "................",
        "................",
        "..l..........l..",
        "..s..........s..",
        ".rrrrrccccrrrrr.",
        ".pppkpppkpppkpp.",
        ".pppkpppkpppkpp.",
        ".ssssssssssssss.",
        "..s..s.ss.s..s..",
        "...ss..ss..ss...",
        "...ssssssssss...",
        "................",
        "kkk..........kkk",
        "kkk..........kkk",
        "kkk..........kkk",
        "................",
        "................",
    };

    private static readonly string[] TowerIcon =
    {
        ".............l..",
        ".............s..",
        "..pppkpppkpppp..",
        "..pppkpppkpppp..",
        "..crrrrrrrrrrc..",
        "....r......s....",
        ".....r....s.....",
        ".......kk.......",
        ".....s....r.....",
        "....s......r....",
        "....r......s....",
        ".....r....s.....",
        ".......kk.......",
        ".....s....r.....",
        "....s......r....",
        "..rrrrrrrrrrrr..",
        "..kkk......kkk..",
        "................",
    };

    private readonly DecoyCharge _charge = new();
    private readonly BuildGate _gate = new();
    private readonly StructureAudio _audio = new();
    private readonly AbilityHud _hud = new("Structure ability", 1, BridgeIcon);
    private readonly StructurePreview _preview = new();
    private readonly List<Active> _standing = new();
    private StructureNetwork _network = null!;
    private StructureKind _kind;
    private bool _pressed;
    private float _pressedFor;
    private bool _inLevel;
    private int _built;
    private float _waiting;
    private float _quietErrorsUntil;

    private void Awake() => _network = new StructureNetwork(Receive);

    private void OnDestroy()
    {
        _network.Dispose();
        LeaveLevel();
    }

    private void Update()
    {
        try
        {
            Tick(Time.deltaTime);
        }
        catch (Exception e)
        {
            // Never into the game loop; and not sixty lines a second into the log.
            if (Time.unscaledTime >= _quietErrorsUntil)
            {
                _quietErrorsUntil = Time.unscaledTime + 10f;
                Plugin.Log.LogError($"Structure error: {e}");
            }

            StopAiming();
        }
    }

    private void Tick(float deltaTime)
    {
        if (!Plugin.Settings.AreStructuresOn)
        {
            _network.Withdraw();
            LeaveLevel();
            return;
        }

        _network.Tick(deltaTime);
        if (!InLevel())
        {
            LeaveLevel();
            return;
        }

        if (!_inLevel)
        {
            _inLevel = true;
            StructureParts.Prepare(); // now, not in the middle of an escape
            _audio.Prepare();
        }

        TickAbility(deltaTime);
        TickStructures(deltaTime);
    }

    private static bool InLevel() =>
        RunManager.instance != null && GameDirector.instance != null && LevelGenerator.Instance != null
        && LevelGenerator.Instance.Generated && GameDirector.instance.currentState == GameDirector.gameState.Main
        && SemiFunc.RunIsLevel();

    private void LeaveLevel()
    {
        StopAiming();
        if (!_inLevel)
        {
            return;
        }

        _inLevel = false;
        foreach (Active structure in _standing)
        {
            if (structure.Body)
            {
                structure.Body.Vanish();
            }
        }

        _standing.Clear();
        _hud.Hide();
        _gate.Reset();
        _charge.Reset();
        _waiting = 0f;
    }

    // ---- The local player's ability ----

    private void TickAbility(float deltaTime)
    {
        _waiting = Mathf.Max(0f, _waiting - deltaTime);
        if (_charge.Tick(deltaTime))
        {
            _audio.Ready();
            _hud.Pop();
        }

        PlayerAvatar? player = PlayerAvatar.instance;
        if (!player || GameFields.IsDisabled(player!) || SemiFunc.IsSpectating())
        {
            StopAiming();
            _hud.Hide();
            return;
        }

        KeyCode key = Plugin.Settings.StructureBuildKey.Value;
        bool hostHasMod = StructureNetwork.TryGetHostCooldown(out _);
        if (hostHasMod)
        {
            _hud.SetIcon(_kind == StructureKind.Bridge ? BridgeIcon : TowerIcon);
            _hud.Show(_charge, key);
        }
        else
        {
            _hud.Hide();
        }

        // The game frees the mouse for its menus; typing in the chat must not build anything either.
        if (Cursor.lockState != CursorLockMode.Locked || !SemiFunc.NoTextInputsActive())
        {
            StopAiming();
            return;
        }

        if (Hotkey.WentDown(key))
        {
            _pressed = true;
            _pressedFor = 0f;
            if (!hostHasMod)
            {
                StopAiming();
                Say("The host does not have the structures of Better Utilities");
            }
        }

        if (!_pressed)
        {
            return;
        }

        if (Hotkey.CancelPressed || !hostHasMod)
        {
            StopAiming();
            return;
        }

        bool aiming = _pressedFor >= TapSeconds;
        _pressedFor += deltaTime;
        if (Hotkey.IsHeld(key))
        {
            if (aiming)
            {
                Aim(player!);
            }

            return;
        }

        StopAiming();
        if (aiming)
        {
            Build(player!);
        }
        else
        {
            _kind = _kind == StructureKind.Bridge ? StructureKind.Tower : StructureKind.Bridge;
            _hud.Pop();
        }
    }

    private void Aim(PlayerAvatar player)
    {
        if (!_charge.Ready || _waiting > 0f)
        {
            _audio.Refuse();
            _hud.Pop();
            StopAiming();
            return;
        }

        StructurePlacement.Result place = Place(player);
        PhysGrabber? grabber = PhysGrabber.instance;
        Material? beam = grabber && grabber!.physGrabBeamMaterial ? grabber.physGrabBeamMaterial : null;
        _preview.Show(place.Pose, place.Problem == null, beam);
    }

    private void StopAiming()
    {
        _pressed = false;
        _preview.Hide();
    }

    private StructurePlacement.Result Place(PlayerAvatar player) =>
        StructurePlacement.Find(_kind, player.transform.position, GameDirector.instance.MainCamera.transform.eulerAngles.y);

    private void Build(PlayerAvatar player)
    {
        if (!_charge.Ready || _waiting > 0f)
        {
            return;
        }

        StructurePlacement.Result place = Place(player);
        if (place.Problem != null)
        {
            _audio.Refuse();
            Say(place.Problem);
            return;
        }

        var request = new StructureMessage(StructureMessageKind.Request, DecoyNetwork.LocalActor, ++_built, place.Pose);
        if (DecoyNetwork.IsHost)
        {
            if (!Decide(request, player.transform.position))
            {
                Refused();
            }
        }
        else
        {
            _waiting = AnswerSeconds;
            StructureNetwork.Send(request);
        }
    }

    private void Refused()
    {
        _waiting = 0f;
        _audio.Refuse();
        Say("Too many structures are standing already");
    }

    private static void Say(string text) => SemiFunc.UIFocusText(text, Color.white, Color.red, 2f);

    // ---- All structures ----

    /// <summary>Host only: builds what was asked for, or not.</summary>
    private bool Decide(StructureMessage request, Vector3 player)
    {
        float distance = Vector3.Distance(player, request.Pose.Position.ToVector());
        int[] builders = _standing.Where(s => s.Body).Select(s => s.Actor).ToArray();
        if (!_gate.Accept(request.Actor, Time.time, Plugin.Settings.StructureCooldownSeconds.Value, distance, builders, request.Pose))
        {
            return false;
        }

        var answer = new StructureMessage(
            StructureMessageKind.Built, request.Actor, request.Number, request.Pose, Plugin.Settings.StructureStandSeconds.Value);
        StructureNetwork.Send(answer);
        Spawn(answer);
        return true;
    }

    private void Spawn(StructureMessage message)
    {
        if (message.Actor == DecoyNetwork.LocalActor && StructureNetwork.TryGetHostCooldown(out float cooldown))
        {
            _waiting = 0f;
            _charge.TryUse(cooldown);
        }

        StructureBody body = StructureBody.Build(message.Pose, message.Seconds, _audio);
        _standing.Add(new Active(message, body));
        MakeNoise(body.Centre);
    }

    private void TickStructures(float deltaTime)
    {
        // The game may have cleaned up an object of the level under us.
        _standing.RemoveAll(s => !s.Body);
        for (int i = _standing.Count - 1; i >= 0; i--)
        {
            Active structure = _standing[i];
            StructureLife life = structure.Body.Life;
            life.Tick(deltaTime);
            if (life.Phase == StructurePhase.Over && (DecoyNetwork.IsHost || life.Overdue > HostSilence))
            {
                if (DecoyNetwork.IsHost)
                {
                    StructureNetwork.Send(new StructureMessage(
                        StructureMessageKind.Collapse, structure.Actor, structure.Number, structure.Pose));
                }

                Finish(structure);
            }
        }
    }

    private void Finish(Active structure)
    {
        _standing.Remove(structure);
        MakeNoise(structure.Body.Centre);
        structure.Body.Collapse();
    }

    /// <summary>Building and collapsing are heard by the monsters around.</summary>
    private static void MakeNoise(Vector3 position)
    {
        float radius = Plugin.Settings.StructureNoiseRadius.Value;
        if (radius > 0f && DecoyNetwork.IsHost && EnemyDirector.instance != null)
        {
            EnemyDirector.instance.SetInvestigate(position, radius);
        }
    }

    // ---- Messages from the other players ----

    private void Receive(StructureMessage message, int sender, bool fromHost)
    {
        if (!Plugin.Settings.AreStructuresOn || !InLevel())
        {
            return;
        }

        if (message.Kind == StructureMessageKind.Request)
        {
            // Nobody builds in somebody else's name.
            if (DecoyNetwork.IsHost && message.Actor == sender)
            {
                Answer(message, sender);
            }

            return;
        }

        if (!fromHost || DecoyNetwork.IsHost)
        {
            return;
        }

        Active? known = _standing.Find(s => s.Actor == message.Actor && s.Number == message.Number);
        switch (message.Kind)
        {
            case StructureMessageKind.Built when known == null:
                Spawn(message);
                break;
            case StructureMessageKind.Collapse when known != null && known.Body:
                Finish(known);
                break;
            case StructureMessageKind.Refused when message.Actor == DecoyNetwork.LocalActor:
                Refused();
                break;
        }
    }

    private void Answer(StructureMessage request, int sender)
    {
        PlayerAvatar? builder = GameDirector.instance.PlayerList.Find(
            p => p && p.photonView != null && p.photonView.OwnerActorNr == sender);
        if (!builder || GameFields.IsDisabled(builder!) || !Decide(request, builder!.transform.position))
        {
            StructureNetwork.Send(new StructureMessage(StructureMessageKind.Refused, request.Actor, request.Number, request.Pose));
        }
    }

    private sealed class Active
    {
        public Active(StructureMessage message, StructureBody body)
        {
            Actor = message.Actor;
            Number = message.Number;
            Pose = message.Pose;
            Body = body;
        }

        public int Actor { get; }

        public int Number { get; }

        public StructurePose Pose { get; }

        public StructureBody Body { get; }
    }
}
