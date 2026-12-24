using System;
using BetterUtilities.Core.Structures;
using BetterUtilities.Decoy;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace BetterUtilities.Structures;

/// <summary>Carries <see cref="StructureMessage"/>s, and lets the host tell the room that it has the mod and which cooldown it plays with.</summary>
internal sealed class StructureNetwork : IOnEventCallback, IDisposable
{
    // Free range for mods is 1 to 199; this repo's other features use 173 to 175.
    private const byte EventCode = 176;

    private const string HostKey = "ombolics.BetterUtilities.Structures";
    private const float AnnounceInterval = 2f;

    private readonly Action<StructureMessage, int, bool> _received;
    private bool _registered;
    private float _sinceAnnounce = AnnounceInterval;

    /// <param name="received">Gets the message, the actor number of its sender, and whether that is the host.</param>
    public StructureNetwork(Action<StructureMessage, int, bool> received)
    {
        _received = received;
    }

    /// <summary>The cooldown the host plays with. False if the host does not have the mod or has switched the structures off.</summary>
    public static bool TryGetHostCooldown(out float seconds)
    {
        if (DecoyNetwork.IsHost)
        {
            seconds = Plugin.Settings.StructureCooldownSeconds.Value;
            return true;
        }

        seconds = 0f;
        if (PhotonNetwork.MasterClient?.CustomProperties[HostKey] is float announced && announced >= 0f)
        {
            seconds = announced;
            return true;
        }

        return false;
    }

    /// <summary>Registers late: touching Photon while plugins load would start it before the game does.</summary>
    public void Tick(float deltaTime)
    {
        if (!DecoyNetwork.InMultiplayer)
        {
            _sinceAnnounce = AnnounceInterval;
            return;
        }

        if (!_registered)
        {
            PhotonNetwork.AddCallbackTarget(this);
            _registered = true;
        }

        _sinceAnnounce += deltaTime;
        if (_sinceAnnounce >= AnnounceInterval && PhotonNetwork.IsMasterClient)
        {
            _sinceAnnounce = 0f;
            float cooldown = Plugin.Settings.StructureCooldownSeconds.Value;
            if (!(PhotonNetwork.LocalPlayer.CustomProperties[HostKey] is float known && Mathf.Approximately(known, cooldown)))
            {
                PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { HostKey, cooldown } });
            }
        }
    }

    /// <summary>The structures were switched off while running.</summary>
    public void Withdraw()
    {
        if (DecoyNetwork.InMultiplayer && PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(HostKey))
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { HostKey, null } });
        }
    }

    /// <summary>To the other players; does nothing in singleplayer.</summary>
    public static void Send(StructureMessage message)
    {
        if (DecoyNetwork.InMultiplayer)
        {
            PhotonNetwork.RaiseEvent(
                EventCode, message.Encode(), new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != EventCode || !StructureMessage.TryDecode(photonEvent.CustomData as byte[], out StructureMessage message))
        {
            return;
        }

        try
        {
            bool fromHost = PhotonNetwork.MasterClient != null && photonEvent.Sender == PhotonNetwork.MasterClient.ActorNumber;
            _received(message, photonEvent.Sender, fromHost);
        }
        catch (Exception e)
        {
            // Must not escape into Photon's dispatch loop, which the game shares.
            Plugin.Log.LogError($"A structure message could not be handled: {e}");
        }
    }

    public void Dispose()
    {
        if (_registered)
        {
            PhotonNetwork.RemoveCallbackTarget(this);
            _registered = false;
        }
    }
}
