using System;
using System.Collections.Generic;
using System.Linq;
using BetterUtilities.Core.Decoy;

namespace BetterUtilities.Core.Tests.Decoy;

public sealed class AbilityTests
{
    [Fact]
    public void A_fresh_charge_is_ready_and_can_be_used_once()
    {
        var charge = new DecoyCharge();

        Assert.True(charge.Ready);
        Assert.True(charge.TryUse(120f));
        Assert.False(charge.TryUse(120f));
        Assert.Equal(120f, charge.Remaining);
        Assert.Equal(0f, charge.Progress);
    }

    [Fact]
    public void The_charge_comes_back_after_the_cooldown_and_says_so_exactly_once()
    {
        var charge = new DecoyCharge();
        charge.TryUse(120f);

        Assert.False(charge.Tick(60f));
        Assert.Equal(0.5f, charge.Progress, 3);
        Assert.False(charge.Tick(59f));
        Assert.True(charge.Tick(1.5f));
        Assert.False(charge.Tick(1f));
        Assert.True(charge.TryUse(120f));
    }

    [Fact]
    public void A_new_level_makes_the_charge_ready()
    {
        var charge = new DecoyCharge();
        charge.TryUse(120f);

        charge.Reset();

        Assert.True(charge.Ready);
        Assert.Equal(1f, charge.Progress);
    }

    [Fact]
    public void The_arc_starts_in_the_hand_rises_and_comes_down()
    {
        var points = new List<Point3>();

        ThrowArc.Trace(points, new Point3(1f, 2f, 3f), new Point3(0f, 5f, 8f), -10f, 0.02f, 2, 2f);

        Assert.Equal(1f, points[0].X);
        Assert.Equal(2f, points[0].Y);
        Assert.Equal(51, points.Count);
        Assert.InRange(points.Max(p => p.Y), 3.1f, 3.3f); // 2 + 5^2 / (2 * 10), a little less because of the steps
        Assert.True(points[^1].Y < 2f);
        Assert.Equal(3f + (8f * 2f), points[^1].Z, 2);
    }

    [Fact]
    public void Tracing_again_replaces_the_old_arc()
    {
        var points = new List<Point3>();
        ThrowArc.Trace(points, default, new Point3(0f, 0f, 1f), -10f, 0.02f, 1, 1f);
        int count = points.Count;

        ThrowArc.Trace(points, default, new Point3(0f, 0f, 1f), -10f, 0.02f, 1, 1f);

        Assert.Equal(count, points.Count);
    }

    [Fact]
    public void The_host_accepts_one_throw_per_player_and_cooldown()
    {
        var gate = new ThrowGate();

        Assert.True(gate.Accept(1, 10f, 120f, 1f, 10f));
        Assert.False(gate.Accept(1, 60f, 120f, 1f, 10f));
        Assert.True(gate.Accept(2, 60f, 120f, 1f, 10f));
        Assert.True(gate.Accept(1, 129f, 120f, 1f, 10f)); // a second early: the machines' clocks and the network differ
    }

    [Fact]
    public void The_host_refuses_throws_from_far_away_or_at_an_impossible_speed()
    {
        var gate = new ThrowGate();

        Assert.False(gate.Accept(1, 0f, 120f, 30f, 10f));
        Assert.False(gate.Accept(1, 0f, 120f, 1f, 200f));
        Assert.True(gate.Accept(1, 0f, 120f, 1f, 10f)); // a refused throw does not use up the charge
    }

    [Fact]
    public void After_a_reset_everybody_may_throw_again()
    {
        var gate = new ThrowGate();
        gate.Accept(1, 0f, 120f, 1f, 10f);

        gate.Reset();

        Assert.True(gate.Accept(1, 1f, 120f, 1f, 10f));
    }

    [Theory]
    [InlineData(DecoyMessageKind.Throw)]
    [InlineData(DecoyMessageKind.Follow)]
    [InlineData(DecoyMessageKind.Wake)]
    [InlineData(DecoyMessageKind.Gone)]
    public void A_message_survives_the_network(DecoyMessageKind kind)
    {
        var sent = new DecoyMessage(kind, 3, 7, new Point3(1f, 2f, 3f), new Point3(-4f, 5f, 6f), DecoyEnd.Smashed);

        Assert.True(DecoyMessage.TryDecode(sent.Encode(), out DecoyMessage got));
        Assert.Equal(sent, got);
    }

    [Fact]
    public void Broken_messages_are_refused()
    {
        byte[] good = new DecoyMessage(DecoyMessageKind.Throw, 1, 1, default).Encode();
        byte[] otherVersion = (byte[])good.Clone();
        otherVersion[0]++;
        byte[] unknownKind = (byte[])good.Clone();
        unknownKind[1] = 99;
        byte[] unknownEnd = (byte[])good.Clone();
        unknownEnd[^1] = 99;

        Assert.False(DecoyMessage.TryDecode(null, out _));
        Assert.False(DecoyMessage.TryDecode(Array.Empty<byte>(), out _));
        Assert.False(DecoyMessage.TryDecode(good.Take(good.Length - 1).ToArray(), out _));
        Assert.False(DecoyMessage.TryDecode(otherVersion, out _));
        Assert.False(DecoyMessage.TryDecode(unknownKind, out _));
        Assert.False(DecoyMessage.TryDecode(unknownEnd, out _));
        Assert.False(DecoyMessage.TryDecode(
            new DecoyMessage(DecoyMessageKind.Throw, 1, 1, new Point3(float.NaN, 0f, 0f)).Encode(), out _));
    }
}
