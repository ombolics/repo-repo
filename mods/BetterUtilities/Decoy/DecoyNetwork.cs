using System;
using BetterUtilities.Core.Decoy;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace BetterUtilities.Decoy;

/// <summary>
/// Carries <see cref="DecoyMessage"/>s between the players' machines, and lets the host tell the room that it has the mod: the
/// monsters live on the host, so without the mod there a decoy would do nothing.
/// </summary>
internal sealed class DecoyNetwork : IOnEventCallback, IDisposable
{
    // Free range for mods is 1 to 199; this repo's other mods use 173 and 174.
    private const byte EventCode = 175;

    private const string HostKey = "ombolics.BetterUtilities.Decoy";
    private const float AnnounceInterval = 2f;

    private readonly Action<DecoyMessage, int, bool> _received;
    private bool _registered;
    private float _sinceAnnounce = AnnounceInterval;

    /// <param name="received">Gets the message, the actor number of its sender, and whether that is the host.</param>
    public DecoyNetwork(Action<DecoyMessage, int, bool> received)
    {
        _received = received;
    }

    /// <summary>In a multiplayer room (false in singleplayer and in the menu).</summary>
    public static bool InMultiplayer => GameManager.instance != null && SemiFunc.IsMultiplayer() && PhotonNetwork.InRoom;

    /// <summary>This machine decides what the monsters do.</summary>
    public static bool IsHost => !InMultiplayer || PhotonNetwork.IsMasterClient;

    /// <summary>Our number in the room; 0 in singleplayer (Photon's numbers start at 1).</summary>
    public static int LocalActor => InMultiplayer ? PhotonNetwork.LocalPlayer.ActorNumber : 0;

    /// <summary>The cooldown the host plays with. False if the host does not have the mod or has switched it off.</summary>
    public static bool TryGetHostCooldown(out float seconds)
    {
        if (IsHost)
        {
            seconds = Plugin.Settings.DecoyCooldownSeconds.Value;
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
        if (!InMultiplayer)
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
            float cooldown = Plugin.Settings.DecoyCooldownSeconds.Value;
            if (!(PhotonNetwork.LocalPlayer.CustomProperties[HostKey] is float known && Mathf.Approximately(known, cooldown)))
            {
                PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { HostKey, cooldown } });
            }
        }
    }

    /// <summary>The mod was switched off while running.</summary>
    public void Withdraw()
    {
        if (InMultiplayer && PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(HostKey))
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { HostKey, null } });
        }
    }

    /// <summary>To the other players; does nothing in singleplayer.</summary>
    public static void Send(DecoyMessage message, bool reliable = true)
    {
        if (InMultiplayer)
        {
            PhotonNetwork.RaiseEvent(
                EventCode, message.Encode(), new RaiseEventOptions { Receivers = ReceiverGroup.Others },
                reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable);
        }
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != EventCode || !DecoyMessage.TryDecode(photonEvent.CustomData as byte[], out DecoyMessage message))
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
            Plugin.Log.LogError($"A decoy message could not be handled: {e}");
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
