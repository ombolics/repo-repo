using System;
using System.Collections.Generic;

namespace VoiceSwap.Core;

/// <summary>
/// Several packs can be active at once, but a sound slot can only play one pack's clips. The first pack (in the
/// order given) that claims a slot wins; later claims are reported so the player can fix their packs.
/// </summary>
public sealed class SlotClaims
{
    private readonly Dictionary<string, string> _owners = new(StringComparer.Ordinal);

    /// <summary>Returns true if <paramref name="pack"/> now owns the slot; false (and the current owner) otherwise.</summary>
    public bool TryClaim(PackRule rule, string pack, out string owner)
    {
        if (_owners.TryGetValue(rule.SlotKey, out owner!))
        {
            return string.Equals(owner, pack, StringComparison.Ordinal);
        }

        _owners[rule.SlotKey] = pack;
        owner = pack;
        return true;
    }
}
