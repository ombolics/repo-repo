using System;
using System.Collections.Generic;
using BetterUtilities.Core.Decoy;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>
/// Drives the ability every frame: aiming and throwing for the local player, all decoys in the level, and on the host their
/// life and the monsters. The thrower tells everyone about the throw; from the landing on the host decides.
/// </summary>
internal sealed class DecoyRunner : MonoBehaviour
{
    // The toy's head. Letters: see AbilityHud.
    private static readonly string[] Icon =
    {
        ".........ll.....",
        "........llll....",
        ".........ll.....",
        ".........s......",
        "....rrrrrsrr....",
        "...rrrrrrrrrr...",
        "..rrwwwrrwwwrr..",
        "..rwwkwrwwkwwr..",
        "..rwwwwrwwwwwr..",
        "..drwwrrrwwwrd..",
        "..ssssssssssss..",
        "...kkkkkkkkkk...",
        "..ssssssssssss..",
        ".crrrrrrrrrrrrc.",
        "ccrccccccccccrcc",
        "..drrrrrrrrrrd..",
        "...dddddddddd...",
        "....kkkkkkkk....",
    };

    private const float LureInterval = 0.25f;
    private const float FollowInterval = 0.1f;

    // Below the level: nothing lands there.
    private const float PitDepth = 40f;

    private readonly DecoyCharge _charge = new();
    private readonly ThrowGate _gate = new();
    private readonly MonsterLure _lure = new();
    private readonly DecoyAudio _audio = new();
    private readonly AbilityHud _hud = new("Decoy ability", 0, Icon);
    private readonly AimArc _arc = new();
    private readonly List<Active> _decoys = new();
    private readonly List<MonsterLure.Source> _sources = new();
    private readonly List<Active> _luring = new();
    private DecoyNetwork _network = null!;
    private DecoyModel? _inHand;
    private Collider[] _ownColliders = Array.Empty<Collider>();
    private bool _aiming;
    private bool _inLevel;
    private int _thrown;
    private int _spawned;
    private float _sinceLure;
    private float _sinceFollow;
    private float _quietErrorsUntil;

    private void Awake() => _network = new DecoyNetwork(Receive);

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
                Plugin.Log.LogError($"Decoy error: {e}");
            }

            StopAiming();
        }
    }

    private void Tick(float deltaTime)
    {
        if (!Plugin.Settings.IsDecoyOn)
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

        _inLevel = true;
        TickAbility(deltaTime);
        TickDecoys(deltaTime);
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
        foreach (Active decoy in _decoys)
        {
            if (decoy.Body)
            {
                decoy.Body.Vanish();
            }
        }

        _decoys.Clear();
        _hud.Hide();
        _lure.Clear();
        _gate.Reset();
        _charge.Reset();
    }

    // ---- The local player's ability ----

    private void TickAbility(float deltaTime)
    {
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

        KeyCode key = Plugin.Settings.DecoyThrowKey.Value;
        bool hostHasMod = DecoyNetwork.TryGetHostCooldown(out float cooldown);
        if (hostHasMod)
        {
            _hud.Show(_charge, key);
        }
        else
        {
            _hud.Hide();
        }

        // The game frees the mouse for its menus; typing in the chat must not throw anything either.
        if (Cursor.lockState != CursorLockMode.Locked || !SemiFunc.NoTextInputsActive())
        {
            StopAiming();
            return;
        }

        if (Hotkey.WentDown(key))
        {
            StartAiming(hostHasMod);
        }

        if (!_aiming)
        {
            return;
        }

        if (Hotkey.CancelPressed || !hostHasMod)
        {
            StopAiming();
            return;
        }

        Transform view = GameDirector.instance.MainCamera.transform;
        Vector3 origin = HandPosition(view);
        Vector3 velocity = LaunchVelocity(view);
        if (Hotkey.IsHeld(key))
        {
            Aim(view, origin, velocity);
        }
        else
        {
            StopAiming();
            if (_charge.TryUse(cooldown))
            {
                Throw(origin, velocity);
            }
        }
    }

    private void StartAiming(bool hostHasMod)
    {
        if (!hostHasMod)
        {
            SemiFunc.UIFocusText("The host does not have the Decoy mod", Color.white, Color.red, 3f);
        }
        else if (!_charge.Ready)
        {
            _audio.Refuse();
            _hud.Pop();
        }
        else
        {
            _aiming = true;
        }
    }

    private void Aim(Transform view, Vector3 origin, Vector3 velocity)
    {
        _ownColliders = PlayersNear(origin);
        if (_inHand == null || !_inHand.Root)
        {
            _inHand = DecoyModel.Create(view);
            _inHand.Root.localScale = Vector3.one * 0.45f;
            _inHand.Root.localRotation = Quaternion.Euler(-8f, 160f, 6f);
            _inHand.Glow(0.35f);
            _inHand.CastNoShadow();
        }

        float sway = Time.time * 5f;
        _inHand.Root.localPosition = new Vector3(0.36f, -0.36f + (Mathf.Sin(sway) * 0.006f), 0.62f);
        _inHand.Key.localRotation = Quaternion.Euler(0f, 0f, Time.time * 160f);

        PhysGrabber? grabber = PhysGrabber.instance;
        Material? beam = grabber && grabber!.physGrabBeamMaterial ? grabber.physGrabBeamMaterial : null;
        Vector3 toHand = view.TransformVector(new Vector3(0.16f, -0.05f, 0.25f));
        _arc.Show(origin, velocity, toHand, _ownColliders, beam);
    }

    private void StopAiming()
    {
        _aiming = false;
        _arc.Hide();
        if (_inHand != null)
        {
            if (_inHand.Root)
            {
                Destroy(_inHand.Root.gameObject);
            }

            _inHand = null;
        }
    }

    private static Vector3 HandPosition(Transform view)
    {
        Vector3 hand = view.TransformPoint(new Vector3(0.12f, -0.1f, 0.45f));
        Vector3 way = hand - view.position;

        // Standing at a wall, the hand would be on its other side.
        return Physics.SphereCast(view.position, DecoyModel.Radius, way.normalized, out RaycastHit wall, way.magnitude,
            LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore)
            ? view.position + (way.normalized * Mathf.Max(0f, wall.distance - 0.02f))
            : hand;
    }

    private static Vector3 LaunchVelocity(Transform view)
    {
        // Looking (almost) straight up already, there is nothing to lift.
        float room = Vector3.Angle(view.forward, Vector3.up);
        float lift = Mathf.Min(Plugin.Settings.DecoyThrowLift.Value, room);
        return Quaternion.AngleAxis(-lift, view.right) * view.forward * Plugin.Settings.DecoyThrowSpeed.Value;
    }

    /// <summary>Whoever stands right at the start must not be hit by the throw, above all the thrower.</summary>
    private static Collider[] PlayersNear(Vector3 position) =>
        Physics.OverlapSphere(position, 2.5f, LayerMask.GetMask("Player"), QueryTriggerInteraction.Ignore);

    private void Throw(Vector3 origin, Vector3 velocity)
    {
        int actor = DecoyNetwork.LocalActor;
        int number = ++_thrown;
        Spawn(actor, number, origin, velocity);
        DecoyNetwork.Send(new DecoyMessage(DecoyMessageKind.Throw, actor, number, origin.ToPoint(), velocity.ToPoint()));
    }

    // ---- All decoys ----

    private void Spawn(int actor, int number, Vector3 origin, Vector3 velocity)
    {
        DecoyBody body = DecoyBody.Launch(origin, velocity, _audio, PlayersNear(origin));
        var life = new DecoyLife(Plugin.Settings.DecoyLureSeconds.Value, Plugin.Settings.DecoySmashSeconds.Value);
        _decoys.Add(new Active(++_spawned, actor, number, body, life, origin.y));
    }

    private void TickDecoys(float deltaTime)
    {
        // The game may have cleaned up an object of the level under us.
        _decoys.RemoveAll(d => !d.Body);
        if (!DecoyNetwork.IsHost)
        {
            return;
        }

        _sinceLure += deltaTime;
        if (_sinceLure >= LureInterval)
        {
            _sinceLure = 0f;
            LureMonsters();
        }

        _sinceFollow += deltaTime;
        bool sendPositions = _sinceFollow >= FollowInterval;
        if (sendPositions)
        {
            _sinceFollow = 0f;
        }

        for (int i = _decoys.Count - 1; i >= 0; i--)
        {
            TickOnHost(_decoys[i], deltaTime, sendPositions);
        }
    }

    private void LureMonsters()
    {
        _sources.Clear();
        _luring.Clear();
        foreach (Active decoy in _decoys)
        {
            if (decoy.Life.Phase == DecoyPhase.Luring)
            {
                _luring.Add(decoy);
                _sources.Add(new MonsterLure.Source(decoy.Id, decoy.Body.Position));
            }
        }

        int[] atIt = _lure.Tick(_sources, Plugin.Settings.DecoyLureRadius.Value);
        for (int i = 0; i < _luring.Count; i++)
        {
            _luring[i].MonstersAtIt = atIt[i];
        }
    }

    private void TickOnHost(Active decoy, float deltaTime, bool sendPositions)
    {
        Vector3 position = decoy.Body.Position;
        if (decoy.Body.Landed)
        {
            decoy.Life.Land();
        }
        else if (position.y < decoy.StartHeight - PitDepth)
        {
            decoy.Life.Lose();
        }

        bool changed = decoy.Life.Tick(deltaTime, decoy.MonstersAtIt);
        if (decoy.Life.Phase == DecoyPhase.Gone)
        {
            DecoyNetwork.Send(Message(DecoyMessageKind.Gone, decoy, position));
            _lure.Release(decoy.Id);
            Finish(decoy);
        }
        else if (changed)
        {
            decoy.Body.Wake();
            DecoyNetwork.Send(Message(DecoyMessageKind.Wake, decoy, position));

            // Anything else that listens to the game's noises, for example monsters of other mods.
            if (EnemyDirector.instance != null)
            {
                LureMonsters();
                EnemyDirector.instance.SetInvestigate(position, Plugin.Settings.DecoyLureRadius.Value);
            }
        }
        else if (sendPositions && decoy.Body.Landed && Vector3.Distance(position, decoy.LastSent) > 0.03f)
        {
            decoy.LastSent = position;
            DecoyNetwork.Send(Message(DecoyMessageKind.Follow, decoy, position), reliable: false);
        }
    }

    private static DecoyMessage Message(DecoyMessageKind kind, Active decoy, Vector3 position) =>
        new(kind, decoy.Actor, decoy.Number, position.ToPoint(), default, decoy.Life.End);

    private void Finish(Active decoy)
    {
        _decoys.Remove(decoy);
        End(decoy.Body, decoy.Life.End);
    }

    private static void End(DecoyBody body, DecoyEnd end)
    {
        if (end == DecoyEnd.Lost)
        {
            body.Vanish();
            return;
        }

        if (end == DecoyEnd.Smashed)
        {
            SemiFunc.CameraShakeImpactDistance(body.Position, 3f, 0.1f, 2f, 8f);
        }

        body.Break();
    }

    // ---- Messages from the other players ----

    private void Receive(DecoyMessage message, int sender, bool fromHost)
    {
        if (!Plugin.Settings.IsDecoyOn || !InLevel())
        {
            return;
        }

        if (message.Kind == DecoyMessageKind.Throw)
        {
            ReceiveThrow(message, sender);
            return;
        }

        Active? decoy = _decoys.Find(d => d.Actor == message.Actor && d.Number == message.Number);
        if (!fromHost || DecoyNetwork.IsHost || decoy == null || !decoy.Body)
        {
            return;
        }

        switch (message.Kind)
        {
            case DecoyMessageKind.Follow:
                decoy.Body.Follow(message.A.ToVector());
                break;
            case DecoyMessageKind.Wake:
                decoy.Body.Follow(message.A.ToVector());
                decoy.Body.Wake();
                break;
            case DecoyMessageKind.Gone:
                _decoys.Remove(decoy);
                End(decoy.Body, message.End);
                break;
        }
    }

    private void ReceiveThrow(DecoyMessage message, int sender)
    {
        // Nobody throws in somebody else's name.
        if (message.Actor != sender || _decoys.Exists(d => d.Actor == message.Actor && d.Number == message.Number))
        {
            return;
        }

        Vector3 origin = message.A.ToVector();
        if (DecoyNetwork.IsHost)
        {
            PlayerAvatar? thrower = GameDirector.instance.PlayerList.Find(
                p => p && p.photonView != null && p.photonView.OwnerActorNr == sender);
            float distance = thrower ? Vector3.Distance(thrower!.transform.position, origin) : float.MaxValue;
            if (!_gate.Accept(sender, Time.time, Plugin.Settings.DecoyCooldownSeconds.Value, distance, message.B.Length))
            {
                DecoyNetwork.Send(new DecoyMessage(
                    DecoyMessageKind.Gone, message.Actor, message.Number, message.A, default, DecoyEnd.Lost));
                return;
            }
        }

        Spawn(message.Actor, message.Number, origin, Vector3.ClampMagnitude(message.B.ToVector(), ThrowGate.MaxSpeed));
    }

    /// <summary>One decoy in the level. Its life is only run on the host.</summary>
    private sealed class Active
    {
        public Active(int id, int actor, int number, DecoyBody body, DecoyLife life, float startHeight)
        {
            Id = id;
            Actor = actor;
            Number = number;
            Body = body;
            Life = life;
            StartHeight = startHeight;
        }

        public int Id { get; }

        public int Actor { get; }

        public int Number { get; }

        public DecoyBody Body { get; }

        public DecoyLife Life { get; }

        public float StartHeight { get; }

        public int MonstersAtIt { get; set; }

        public Vector3 LastSent { get; set; }
    }
}
