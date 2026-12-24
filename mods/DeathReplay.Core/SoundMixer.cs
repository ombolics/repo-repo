using System;

namespace DeathReplay.Core;

public static class SoundMixer
{
    /// <summary>Adds the player's own voice to what the player heard, without going over full volume.</summary>
    public static float[] Mix(float[] heard, float[] voice, float voiceVolume)
    {
        var result = new float[Math.Max(heard.Length, voice.Length)];
        for (int i = 0; i < result.Length; i++)
        {
            float sum = (i < heard.Length ? heard[i] : 0f) + (i < voice.Length ? voice[i] * voiceVolume : 0f);
            result[i] = Math.Min(Math.Max(sum, -1f), 1f);
        }

        return result;
    }
}
