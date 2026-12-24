using System;

namespace DeathReplay.Core;

/// <summary>
/// The last few seconds of one mono sound source, placed on the clock. A source that pauses (a muted microphone) leaves silence,
/// so what comes later stays in sync. Written from the audio thread and read from the main thread.
/// </summary>
public sealed class SoundTrack
{
    // Chunks arrive a little early or late; only a bigger jump is a real pause.
    private const double JitterSeconds = 0.1;

    private readonly object _sync = new();
    private readonly float[] _ring;
    private long _end;
    private bool _started;
    private int _inputRate;
    private double _phase;
    private float _previous;

    public SoundTrack(int sampleRate, double seconds)
    {
        if (sampleRate <= 0 || !(seconds > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        }

        SampleRate = sampleRate;
        _ring = new float[(int)Math.Ceiling(sampleRate * seconds)];
    }

    public int SampleRate { get; }

    /// <summary>Adds samples whose last one was heard at <paramref name="endTime"/>, converting their rate if needed.</summary>
    public void Write(float[] samples, int count, int inputRate, double endTime)
    {
        if (count <= 0 || inputRate <= 0)
        {
            return;
        }

        lock (_sync)
        {
            long expected = (long)Math.Round((endTime - ((double)count / inputRate)) * SampleRate);
            if (!_started || inputRate != _inputRate || Math.Abs(expected - _end) > JitterSeconds * SampleRate)
            {
                MoveTo(expected);
                _inputRate = inputRate;
                _phase = 0;
                _previous = samples[0];
            }

            // Linear interpolation; position 0 is the last sample of the previous chunk.
            double step = (double)inputRate / SampleRate;
            while (_phase < count)
            {
                int index = (int)_phase;
                float from = index == 0 ? _previous : samples[index - 1];
                Append(from + ((samples[index] - from) * (float)(_phase - index)));
                _phase += step;
            }

            _phase -= count;
            _previous = samples[count - 1];
        }
    }

    /// <summary>The sound between two times. Whatever was not recorded is silent.</summary>
    public float[] Read(double start, double end)
    {
        lock (_sync)
        {
            long first = (long)Math.Round(start * SampleRate);
            var result = new float[Math.Max(0, (long)Math.Round(end * SampleRate) - first)];
            if (!_started)
            {
                return result;
            }

            for (int i = 0; i < result.Length; i++)
            {
                long at = first + i;
                if (at < _end && at >= _end - _ring.Length)
                {
                    result[i] = _ring[Slot(at)];
                }
            }

            return result;
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            Array.Clear(_ring, 0, _ring.Length);
            _started = false;
        }
    }

    private void MoveTo(long position)
    {
        if (!_started || Math.Abs(position - _end) >= _ring.Length)
        {
            Array.Clear(_ring, 0, _ring.Length);
            _end = position;
            _started = true;
            return;
        }

        // After a hitch the chunks come in a burst, earlier than the clock says: go back and overwrite, keep what is older.
        _end = Math.Min(_end, position);
        while (_end < position)
        {
            Append(0f);
        }
    }

    private void Append(float sample)
    {
        _ring[Slot(_end)] = sample;
        _end++;
    }

    private int Slot(long position)
    {
        long slot = position % _ring.Length;
        return (int)(slot < 0 ? slot + _ring.Length : slot);
    }
}
