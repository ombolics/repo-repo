using System;
using ExitGames.Client.Photon;
using MonsterKit.Core;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Carries <see cref="MonsterMessage"/>s from the host to the other players as Photon events. Players without this mod receive
/// them too and ignore them: they neither see the monster nor get hurt by it.
/// </summary>
internal sealed class MonsterNetwork : MonoBehaviour, IOnEventCallback
{
    // Free range for mods is 1 to 199. Every monster of every mod uses this one; the channel in the message tells them apart.
    private const byte EventCode = 173;

    private MonsterContext _monster = null!;
    private MonsterRunner _runner = null!;
    private MonsterPuppet? _puppet;
    private int _puppetId;
    private int _goneId;
    private bool _registered;
    private bool _failed;
    private bool? _toldAs; // sent, not yet confirmed by the server

    public void Initialize(MonsterRunner runner, MonsterContext monster)
    {
        _runner = runner;
        _monster = monster;
    }

    /// <summary>In a multiplayer room (false in singleplayer and in the menu).</summary>
    public static bool InMultiplayer => GameManager.instance != null && SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom;

    /// <summary>Host only; does nothing in singleplayer or when networking is switched off.</summary>
    public static void Send(MonsterContext monster, MonsterMessage message, bool reliable)
    {
        if (!monster.Config.NetworkEnabled.Value || !InMultiplayer || !PhotonNetwork.IsMasterClient)
        {
            return;
        }

        PhotonNetwork.RaiseEvent(
            EventCode, message.Encode(monster.Channel),
            new RaiseEventOptions { Receivers = ReceiverGroup.Others },
            reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable);
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != EventCode || _failed || !_monster.Config.Enabled.Value || !_monster.Config.NetworkEnabled.Value)
        {
            return;
        }

        try
        {
            // Only the host decides what the monster does; anybody else sending these is ignored.
            if (!PhotonNetwork.IsMasterClient
                && PhotonNetwork.MasterClient != null
                && photonEvent.Sender == PhotonNetwork.MasterClient.ActorNumber
                && MonsterMessage.TryDecode(photonEvent.CustomData as byte[], _monster.Channel, out MonsterMessage message))
            {
                Receive(message);
            }
        }
        catch (Exception e)
        {
            _failed = true;
            _monster.Log.LogError($"Receiving the host's monster stopped after an error: {e}");
        }
    }

    // Registered late: touching Photon while plugins load would start it before the game does.
    private void Update()
    {
        if (_runner.Kind != null && InMultiplayer)
        {
            TellTheOthers(_runner.Kind);
        }

        if (!_registered && InMultiplayer)
        {
            PhotonNetwork.AddCallbackTarget(this);
            _registered = true;
        }
    }

    // The host asks for this before the monster may appear, see GameEnemyKind.EverybodyHasIt.
    private void TellTheOthers(GameEnemyKind kind)
    {
        bool able = kind.IsReady && _monster.Config.Enabled.Value && _monster.Config.NetworkEnabled.Value;
        bool told = PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(kind.PlayerProperty);
        if (able != told && _toldAs != able)
        {
            _toldAs = able;
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [kind.PlayerProperty] = able ? (object)true : null });
        }
        else if (able == told)
        {
            _toldAs = null;
        }
    }

    private void OnDestroy()
    {
        if (_registered)
        {
            PhotonNetwork.RemoveCallbackTarget(this);
        }
    }

    private void Receive(MonsterMessage message)
    {
        if (LevelGenerator.Instance == null || !LevelGenerator.Instance.Generated)
        {
            return;
        }

        GameEnemyBody? body = _runner.Kind?.Bodies.Find(b => b.Id == message.MonsterId);
        switch (message.Kind)
        {
            case MessageKind.Snapshot when _runner.Kind != null:
            case MessageKind.Despawn when _runner.Kind != null:
                break; // the game creates and removes it
            case MessageKind.Despawn:
                _goneId = message.MonsterId;
                if (_puppet != null && _puppetId == message.MonsterId)
                {
                    Destroy(_puppet.gameObject);
                    _puppet = null;
                }

                return;
            case MessageKind.Explosion:
                GameExplosion.TrySpawn(message.Position.ToVector(), Mathf.Min(message.Amount, 5f), message.Damage, Mathf.Min(message.Force, 20f));
                return;
            case MessageKind.Barrel:
                ThrownBarrel.Launch(message.Position.ToVector(), message.Target.ToVector(), message.Amount, null);
                break;
            case MessageKind.Punch:
                MonsterFist.Strike(message.Position.ToVector(), Quaternion.Euler(0f, message.Yaw, 0f) * Vector3.forward,
                    Mathf.Min(message.Amount, 10f), message.Damage, message.Force, _monster.Config.PunchTumbleTime.Value,
                    body != null ? body.Enemy : null);
                break;
            case MessageKind.Snapshot:
                // Snapshots are unreliable: one may still arrive after the monster is gone.
                if ((_puppet == null || _puppetId != message.MonsterId) && message.MonsterId != _goneId)
                {
                    if (_puppet != null)
                    {
                        Destroy(_puppet.gameObject);
                    }

                    _puppet = _runner.SpawnPuppet(message.Position.ToVector(), Quaternion.Euler(0f, message.Yaw, 0f));
                    _puppetId = message.MonsterId;
                    if (_puppet == null)
                    {
                        _failed = true; // the reason has been logged; do not try again ten times a second
                    }
                }

                break;
        }

        if (body != null)
        {
            body.Apply(message);
        }
        else if (_puppet != null && _puppetId == message.MonsterId)
        {
            _puppet.Apply(message);
        }
    }
}

/// <summary>Conversions between Unity vectors and the plain points of the network messages.</summary>
internal static class PointExtensions
{
    public static Point3 ToPoint(this Vector3 vector) => new Point3(vector.x, vector.y, vector.z);

    public static Vector3 ToVector(this Point3 point) => new Vector3(point.X, point.Y, point.Z);
}
