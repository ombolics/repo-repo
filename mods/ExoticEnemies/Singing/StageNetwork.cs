using System;
using ExitGames.Client.Photon;
using MonsterKit;
using Photon.Pun;
using Photon.Realtime;
using ExoticEnemies.Core.Singing;

namespace ExoticEnemies.Singing;

/// <summary>
/// Carries <see cref="StageMessage"/>s between the players' machines. Only pitches travel here; the voice itself goes through the
/// game's voice chat as always.
/// </summary>
internal sealed class StageNetwork : IOnEventCallback, IDisposable
{
    // Free range for mods is 1 to 199; the monster kit uses 173.
    private const byte EventCode = 174;

    // What a player without a room is called. Photon numbers start at 1.
    private const int Nobody = -1;

    private readonly Action<StageMessage, int, bool> _received;
    private bool _registered;

    /// <param name="received">Gets the message, the actor number of its sender, and whether that is the host.</param>
    public StageNetwork(Action<StageMessage, int, bool> received)
    {
        _received = received;
    }

    public static int LocalActor => MonsterNetwork.InMultiplayer ? PhotonNetwork.LocalPlayer.ActorNumber : Nobody;

    public static int ActorOf(PlayerAvatar player)
    {
        Player? owner = MonsterNetwork.InMultiplayer && player.photonView != null ? player.photonView.Owner : null;
        return owner?.ActorNumber ?? Nobody;
    }

    /// <summary>The player's name, without anything the text renderer would take for a tag.</summary>
    public static string NameOf(int actor)
    {
        Player? player = MonsterNetwork.InMultiplayer ? PhotonNetwork.CurrentRoom.GetPlayer(actor) : null;
        string name = (player?.NickName ?? string.Empty).Replace("<", string.Empty).Replace(">", string.Empty).Trim();
        return name.Length == 0 ? "SOMEBODY" : name.Length > 20 ? name.Substring(0, 20) : name;
    }

    /// <summary>Registers late: touching Photon while plugins load would start it before the game does.</summary>
    public void Tick()
    {
        if (!_registered && MonsterNetwork.InMultiplayer)
        {
            PhotonNetwork.AddCallbackTarget(this);
            _registered = true;
        }
    }

    /// <summary>To the other players. Reliable, because every machine has to judge exactly the same pitches in the same order.</summary>
    public void Send(StageMessage message)
    {
        if (MonsterNetwork.InMultiplayer)
        {
            PhotonNetwork.RaiseEvent(
                EventCode, message.Encode(), new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code == EventCode && StageMessage.Decode(photonEvent.CustomData as byte[]) is { } message)
        {
            bool fromHost = PhotonNetwork.MasterClient != null && photonEvent.Sender == PhotonNetwork.MasterClient.ActorNumber;
            _received(message, photonEvent.Sender, fromHost);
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
