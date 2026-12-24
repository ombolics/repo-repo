using System;
using System.Linq;
using BetterUtilities.Core.Decoy;
using BetterUtilities.Core.Structures;

namespace BetterUtilities.Core.Tests.Structures;

public sealed class StructureTests
{
    private static readonly StructurePose _bridge = new(StructureKind.Bridge, new Point3(1f, 2f, 3f), 90f, -12f, 0f);
    private static readonly StructurePose _tower = new(StructureKind.Tower, new Point3(1f, 2f, 3f), 45f, 0f, 3.2f);

    [Fact]
    public void A_structure_unfolds_stands_warns_and_ends()
    {
        var life = new StructureLife(20f);

        Assert.Equal(StructurePhase.Unfolding, life.Phase);
        Assert.True(life.Tick(1f));
        Assert.Equal(StructurePhase.Standing, life.Phase);
        Assert.False(life.Tick(13.9f));
        Assert.Equal(0f, life.Danger);
        Assert.True(life.Tick(0.2f));
        Assert.Equal(StructurePhase.Creaking, life.Phase);
        Assert.True(life.Tick(5f));
        Assert.Equal(StructurePhase.Over, life.Phase);
        Assert.Equal(1f, life.Danger);
        Assert.InRange(life.Overdue, 0.05f, 0.15f);
    }

    [Fact]
    public void A_short_lived_structure_still_stands_calmly_before_it_warns()
    {
        var life = new StructureLife(5f);

        life.Tick(2f);
        Assert.Equal(StructurePhase.Standing, life.Phase);
        life.Tick(1.5f);
        Assert.Equal(StructurePhase.Creaking, life.Phase);
    }

    [Theory]
    [InlineData(10f, 3.2f)]
    [InlineData(3.5f, 1.8f)]
    [InlineData(2.8f, 0f)]
    [InlineData(float.MaxValue, 3.2f)]
    public void The_tower_leaves_head_room_under_the_ceiling(float ceiling, float expected) =>
        Assert.Equal(expected, StructurePose.TowerHeightUnder(ceiling), 3);

    [Fact]
    public void A_bridge_slopes_up_and_down_but_not_too_steeply()
    {
        Assert.Equal(0f, StructurePose.SlopeFor(0f));
        Assert.True(StructurePose.SlopeFor(1f) > 13f);
        Assert.True(StructurePose.SlopeFor(-1f) < -13f);
        Assert.Null(StructurePose.SlopeFor(1.9f));
        Assert.Null(StructurePose.SlopeFor(9f));
        Assert.Null(StructurePose.SlopeFor(float.NaN));
    }

    [Fact]
    public void The_platform_rises_without_ever_going_back_down()
    {
        float before = 0f;
        for (float age = 0f; age <= StructureMotion.RiseSeconds + 0.2f; age += 0.02f)
        {
            float now = StructureMotion.Rise(age);
            Assert.True(now >= before);
            before = now;
        }

        Assert.Equal(0f, StructureMotion.Rise(0f));
        Assert.Equal(1f, before);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void Every_part_starts_hidden_and_ends_at_full_size(float order)
    {
        Assert.Equal(0f, StructureMotion.Pop(0f, order), 2);
        Assert.Equal(1f, StructureMotion.Pop(StructureLife.UnfoldSeconds, order), 3);
    }

    [Fact]
    public void Everybody_builds_once_per_cooldown()
    {
        var gate = new BuildGate();

        Assert.True(gate.Accept(1, 0f, 180f, 1f, Array.Empty<int>(), _bridge));
        Assert.False(gate.Accept(1, 100f, 180f, 1f, Array.Empty<int>(), _bridge));
        Assert.True(gate.Accept(2, 100f, 180f, 1f, Array.Empty<int>(), _bridge));
        Assert.True(gate.Accept(1, 180f, 180f, 1f, Array.Empty<int>(), _tower));
    }

    [Fact]
    public void A_new_level_forgets_who_built()
    {
        var gate = new BuildGate();
        gate.Accept(1, 0f, 180f, 1f, Array.Empty<int>(), _bridge);
        gate.Reset();

        Assert.True(gate.Accept(1, 1f, 180f, 1f, Array.Empty<int>(), _bridge));
    }

    [Fact]
    public void One_structure_per_player_and_two_in_the_level()
    {
        var gate = new BuildGate();

        Assert.False(gate.Accept(1, 0f, 5f, 1f, new[] { 1 }, _bridge));
        Assert.False(gate.Accept(3, 0f, 5f, 1f, new[] { 1, 2 }, _bridge));
        Assert.True(gate.Accept(3, 0f, 5f, 1f, new[] { 2 }, _bridge));
    }

    [Fact]
    public void A_refused_request_does_not_cost_the_cooldown()
    {
        var gate = new BuildGate();

        Assert.False(gate.Accept(1, 0f, 180f, 1f, new[] { 2, 3 }, _bridge));
        Assert.True(gate.Accept(1, 1f, 180f, 1f, new[] { 2 }, _bridge));
    }

    [Theory]
    [InlineData(50f)]
    [InlineData(float.NaN)]
    public void Nobody_builds_far_from_where_they_stand(float distance) =>
        Assert.False(new BuildGate().Accept(1, 0f, 180f, distance, Array.Empty<int>(), _bridge));

    [Fact]
    public void Messages_survive_the_trip()
    {
        foreach (StructurePose pose in new[] { _bridge, _tower })
        {
            var sent = new StructureMessage(StructureMessageKind.Built, 4, 7, pose, 20f);

            Assert.True(StructureMessage.TryDecode(sent.Encode(), out StructureMessage got));
            Assert.Equal((sent.Kind, sent.Actor, sent.Number, sent.Seconds), (got.Kind, got.Actor, got.Number, got.Seconds));
            Assert.Equal(sent.Pose, got.Pose);
        }
    }

    [Fact]
    public void Malformed_messages_are_refused()
    {
        byte[] good = new StructureMessage(StructureMessageKind.Built, 1, 1, _tower, 20f).Encode();

        Assert.False(StructureMessage.TryDecode(null, out _));
        Assert.False(StructureMessage.TryDecode(good.Take(good.Length - 1).ToArray(), out _));
        Assert.False(Decodes(0, 9));
        Assert.False(Decodes(1, 0));
        Assert.False(Decodes(1, 5));
        Assert.False(Decodes(10, 2)); // unknown structure
        Assert.False(Encoded(new StructurePose(StructureKind.Tower, new Point3(float.NaN, 0f, 0f), 0f, 0f, 2f), 20f));
        Assert.False(Encoded(new StructurePose(StructureKind.Tower, default, 0f, 0f, 50f), 20f));
        Assert.False(Encoded(new StructurePose(StructureKind.Bridge, default, float.NaN, 0f, 0f), 20f));
        Assert.False(Encoded(_tower, 5000f));
        Assert.False(Encoded(_tower, float.NaN));

        bool Decodes(int index, byte value)
        {
            byte[] bad = (byte[])good.Clone();
            bad[index] = value;
            return StructureMessage.TryDecode(bad, out _);
        }

        static bool Encoded(StructurePose pose, float seconds) =>
            StructureMessage.TryDecode(new StructureMessage(StructureMessageKind.Built, 1, 1, pose, seconds).Encode(), out _);
    }

    [Fact]
    public void The_platform_never_brakes_so_hard_that_its_passenger_takes_off()
    {
        const float Step = 0.02f;
        for (float age = Step; age < StructureMotion.RiseSeconds; age += Step)
        {
            float change = StructureMotion.Rise(age + Step) - (2f * StructureMotion.Rise(age)) + StructureMotion.Rise(age - Step);
            Assert.True(change * StructurePose.TowerHeight / (Step * Step) > -10.5f);
        }
    }

    [Fact]
    public void The_key_whirls_at_first_and_has_run_down_at_the_end()
    {
        float before = 0f;
        for (float age = 0.1f; age <= 20f; age += 0.1f)
        {
            float now = StructureMotion.KeyTurn(age, 20f);
            Assert.True(now > before);
            before = now;
        }

        Assert.True(StructureMotion.KeyTurn(0.5f, 20f) > 200f);
        Assert.InRange(StructureMotion.KeyTurn(20f, 20f) - StructureMotion.KeyTurn(19f, 20f), 1f, 40f);
        Assert.Equal(StructureMotion.KeyTurn(20f, 20f), StructureMotion.KeyTurn(22f, 20f), 0);
    }

    [Fact]
    public void Nothing_sticks_out_above_the_surface_people_and_carts_move_on()
    {
        // Between the painted edges; nail heads and grip strips may stand up a little.
        foreach (StructurePart part in StructureBlueprint.Bridge())
        {
            Assert.All(Points(part).Where(p => Math.Abs(p.X) < 0.8f), p => Assert.True(p.Y < StructureBlueprint.DeckTop + 0.03f, part.Name));
        }

        foreach (StructurePart part in StructureBlueprint.Platform())
        {
            Assert.All(Points(part).Where(p => Math.Abs(p.X) < 0.7f && Math.Abs(p.Z) < 0.7f), p => Assert.True(p.Y < 0.03f, part.Name));
        }
    }

    [Theory]
    [InlineData(StructureShape.Block)]
    [InlineData(StructureShape.Rod)]
    [InlineData(StructureShape.Bulb)]
    [InlineData(StructureShape.Coil)]
    [InlineData(StructureShape.Ring)]
    public void Every_shape_is_finite_fits_its_size_and_encloses_a_volume(StructureShape shape)
    {
        var size = new Point3(0.4f, shape == StructureShape.Ring ? 0.6f : 0.9f, shape == StructureShape.Ring ? 0.7f : 0.4f);
        size = shape == StructureShape.Ring ? new Point3(0.05f, 0.6f, 0.7f) : size;
        StructureMesh mesh = new StructureMesh().Add(new StructureSolid(shape, default, size, StructurePaint.Tin));

        Assert.All(mesh.Vertices, p => Assert.True(p.IsFinite && Math.Abs(p.X) <= (size.X / 2f) + 0.001f
            && Math.Abs(p.Y) <= (size.Y / 2f) + 0.02f && Math.Abs(p.Z) <= (size.Z / 2f) + 0.001f));
        Assert.Equal(mesh.Vertices.Count, mesh.Uvs.Count);

        // Positive only if the faces look outwards.
        double volume = 0;
        for (int i = 0; i < mesh.Triangles.Count; i += 3)
        {
            Point3 a = mesh.Vertices[mesh.Triangles[i]];
            Point3 b = mesh.Vertices[mesh.Triangles[i + 1]];
            Point3 c = mesh.Vertices[mesh.Triangles[i + 2]];
            volume += ((a.X * ((b.Y * c.Z) - (b.Z * c.Y))) + (a.Y * ((b.Z * c.X) - (b.X * c.Z))) + (a.Z * ((b.X * c.Y) - (b.Y * c.X)))) / 6.0;
        }

        Assert.True(volume > 0.0001, shape + " " + volume);
    }

    [Fact]
    public void Turning_follows_the_engines_order_of_axes()
    {
        Point3 p = StructureMesh.Rotate(new Point3(0f, 0f, 1f), new Point3(90f, 0f, 0f));
        Assert.Equal(-1f, p.Y, 4); // looking down
        p = StructureMesh.Rotate(new Point3(0f, 0f, 1f), new Point3(0f, 90f, 0f));
        Assert.Equal(1f, p.X, 4); // looking right
        p = StructureMesh.Rotate(new Point3(1f, 0f, 0f), new Point3(0f, 0f, 90f));
        Assert.Equal(1f, p.Y, 4);
    }

    [Fact]
    public void The_scissor_arms_reach_from_the_foot_to_the_platform()
    {
        foreach (float height in new[] { 0.03f, 1.2f, StructurePose.TowerHeight })
        {
            float top = StructureBlueprint.FootTop;
            for (int stage = 0; stage < StructureBlueprint.ArmStages; stage++)
            {
                (float middle, float angle, float length) = StructureBlueprint.Arm(height, stage);
                float half = (float)Math.Sin(angle * Math.PI / 180.0) * length / 2f;
                Assert.Equal(top, middle - half, 3);
                top = middle + half;
            }

            Assert.True(top <= Math.Max(StructureBlueprint.FootTop + 0.021f, height - StructureBlueprint.PlatformThickness + 0.001f));
        }
    }

    private static Point3[] Points(StructurePart part)
    {
        var mesh = new StructureMesh();
        foreach (StructureSolid solid in part.Solids)
        {
            mesh.Add(solid);
        }

        return mesh.Vertices.Select(p => StructureMesh.Rotate(p, part.Turn) + part.Centre).ToArray();
    }

    public static TheoryData<string, Func<float[]>> Sounds => new()
    {
        { "unfold", () => StructureSounds.Unfold(1) },
        { "creak", () => StructureSounds.Creak(40) },
        { "another creak", () => StructureSounds.Creak(43) },
        { "collapse", () => StructureSounds.Collapse(1) },
    };

    [Theory]
    [MemberData(nameof(Sounds))]
    public void Every_sound_is_audible_clean_and_short(string name, Func<float[]> make)
    {
        float[] samples = make();

        Assert.All(samples, s => Assert.True(s >= -1f && s <= 1f, name));
        Assert.True(Math.Sqrt(samples.Average(s => (double)s * s)) > 0.03, name + " is too quiet");
        Assert.InRange(samples.Length / (float)SoundLab.SampleRate, 0.3f, 2f);
        Assert.Equal(0f, samples[0]);
        Assert.Equal(0f, samples[^1]);
        Assert.InRange(samples.Average(), -0.1f, 0.1f);
    }
}
