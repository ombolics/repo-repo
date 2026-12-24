using System.Linq;
using MonsterKit.Core;

namespace MonsterKit.Core.Tests;

public class SoundBankTests
{
    private static SoundBank BankFor(float random, params string[] names) => new SoundBank(names, new ScriptedRandom(random));

    [Fact]
    public void Each_cue_finds_the_file_named_after_it()
    {
        SoundBank bank = BankFor(0f, "growl_01", "roar", "step_a", "swing", "hit_flesh", "throw_grunt", "release", "death");

        Assert.Equal("growl_01", bank.Pick(SoundCue.Idle));
        Assert.Equal("roar", bank.Pick(SoundCue.Alert));
        Assert.Equal("step_a", bank.Pick(SoundCue.Footstep));
        Assert.Equal("swing", bank.Pick(SoundCue.AttackSwing));
        Assert.Equal("hit_flesh", bank.Pick(SoundCue.PunchHit));
        Assert.Equal("throw_grunt", bank.Pick(SoundCue.ThrowStart));
        Assert.Equal("release", bank.Pick(SoundCue.ThrowRelease));
        Assert.Equal("death", bank.Pick(SoundCue.Death));
    }

    [Fact]
    public void Matching_ignores_letter_case()
    {
        SoundBank bank = BankFor(0f, "ROAR_LOUD", "Footstep1");

        Assert.Equal("ROAR_LOUD", bank.Pick(SoundCue.Alert));
        Assert.Equal("Footstep1", bank.Pick(SoundCue.Footstep));
    }

    [Fact]
    public void The_swing_and_the_hit_of_a_punch_do_not_take_each_others_files()
    {
        SoundBank bank = BankFor(0f, "punch_swing", "punch_hit");

        Assert.Equal("punch_swing", bank.Pick(SoundCue.AttackSwing));
        Assert.Equal("punch_hit", bank.Pick(SoundCue.PunchHit));
    }

    [Fact]
    public void A_throw_wind_up_does_not_take_the_release_file()
    {
        SoundBank bank = BankFor(0f, "throw_release", "throw_grunt");

        Assert.Equal("throw_grunt", bank.Pick(SoundCue.ThrowStart));
        Assert.Equal("throw_release", bank.Pick(SoundCue.ThrowRelease));
    }

    [Fact]
    public void Fallback_fragments_are_used_when_the_obvious_name_is_missing()
    {
        SoundBank bank = BankFor(0f, "monster_scream", "walk_heavy", "pain_long");

        Assert.Equal("monster_scream", bank.Pick(SoundCue.Alert));
        Assert.Equal("walk_heavy", bank.Pick(SoundCue.Footstep));
        Assert.Equal("pain_long", bank.Pick(SoundCue.Death));
    }

    [Fact]
    public void Several_matching_files_are_chosen_from_at_random()
    {
        string[] names = { "step1", "step2", "step3" };

        Assert.Equal("step1", BankFor(0f, names).Pick(SoundCue.Footstep));
        Assert.Equal("step3", BankFor(0.99f, names).Pick(SoundCue.Footstep));
    }

    [Fact]
    public void The_same_file_is_never_picked_twice_in_a_row()
    {
        SoundBank bank = BankFor(0f, "step1", "step2");

        string?[] picks = Enumerable.Range(0, 6).Select(_ => bank.Pick(SoundCue.Footstep)).ToArray();

        for (int i = 1; i < picks.Length; i++)
        {
            Assert.NotEqual(picks[i - 1], picks[i]);
        }
    }

    [Fact]
    public void A_single_matching_file_is_simply_repeated()
    {
        SoundBank bank = BankFor(0f, "roar");

        Assert.Equal("roar", bank.Pick(SoundCue.Alert));
        Assert.Equal("roar", bank.Pick(SoundCue.Alert));
    }

    [Fact]
    public void A_cue_without_a_file_gives_none_and_is_listed_as_missing()
    {
        SoundBank bank = BankFor(0f, "roar");

        Assert.Null(bank.Pick(SoundCue.Death));
        Assert.Contains(SoundCue.Death, bank.Missing);
        Assert.DoesNotContain(SoundCue.Alert, bank.Missing);
    }

    [Fact]
    public void No_files_at_all_never_throws_and_everything_is_missing()
    {
        Assert.Null(new SoundBank(null, new ScriptedRandom(0f)).Pick(SoundCue.Idle));
        Assert.Equal(9, new SoundBank(System.Array.Empty<string>(), new ScriptedRandom(0f)).Missing.Count);
    }

    [Fact]
    public void Combined_or_empty_cues_give_none()
    {
        SoundBank bank = BankFor(0f, "roar", "step");

        Assert.Null(bank.Pick(SoundCue.Alert | SoundCue.Footstep));
        Assert.Null(bank.Pick(SoundCue.None));
    }

    [Fact]
    public void Blank_names_are_ignored()
    {
        SoundBank bank = BankFor(0f, "", "  ");

        Assert.Equal(9, bank.Missing.Count);
    }
}
