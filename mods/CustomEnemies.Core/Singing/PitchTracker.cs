using System;
using System.Collections.Generic;

namespace CustomEnemies.Core.Singing;

/// <summary>Pitch heard at a moment. <see cref="Midi"/> is NaN when nothing with a clear pitch was heard.</summary>
public readonly record struct PitchFrame(double Time, double Midi, double Level)
{
    public bool IsVoiced => !double.IsNaN(Midi);
}

/// <summary>
/// Turns a stream of mono samples into pitch frames with the YIN algorithm (de Cheveigne and Kawahara, 2002).
/// </summary>
public sealed class PitchTracker
{
    /// <summary>Seconds between two frames.</summary>
    public const double Hop = 0.025;

    private const double MinHz = 75;
    private const double MaxHz = 900;
    private const double AperiodicityLimit = 0.2;
    private const double MaxChunkGap = 0.2;

    private readonly int _decimation;
    private readonly double _rate;
    private readonly int _window;
    private readonly int _maxLag;
    private readonly int _minLag;
    private readonly double[] _difference;
    private readonly List<float> _buffer = new();

    // Plain array copy of the stretch under analysis: the inner loop runs millions of times per second.
    private readonly float[] _frame;
    private readonly double _silence;
    private double _lastPush = double.NegativeInfinity;
    private double _sum;
    private int _summed;

    /// <param name="sampleRate">Rate of the incoming samples.</param>
    /// <param name="silence">RMS level (0 to 1) under which a frame counts as silent.</param>
    public PitchTracker(int sampleRate, double silence = 0.004)
    {
        // Voice pitch needs no high frequencies: averaging down to about 16 kHz keeps the lag search cheap.
        _decimation = Math.Max(1, sampleRate / 16000);
        _rate = (double)sampleRate / _decimation;
        _maxLag = (int)(_rate / MinHz);
        _minLag = (int)(_rate / MaxHz);
        _window = (int)(_rate * 0.035);
        _difference = new double[_maxLag + 1];
        _frame = new float[_window + _maxLag];
        _silence = silence;
    }

    /// <summary>Adds samples whose last one was heard at <paramref name="endTime"/>, and appends the finished frames.</summary>
    public void Push(float[] samples, int count, double endTime, List<PitchFrame> output)
    {
        // The game's voice pipeline may skip silent stretches: never glue samples from both sides of a hole together.
        if (endTime - _lastPush > MaxChunkGap + (count / (_rate * _decimation)))
        {
            _buffer.Clear();
        }

        _lastPush = endTime;
        for (int i = 0; i < count; i++)
        {
            _sum += samples[i];
            if (++_summed == _decimation)
            {
                _buffer.Add((float)(_sum / _decimation));
                _sum = 0;
                _summed = 0;
            }
        }

        int needed = _window + _maxLag;
        int hop = (int)(_rate * Hop);
        int start = 0;
        for (; start + needed <= _buffer.Count; start += hop)
        {
            double middle = endTime - ((_buffer.Count - start - (needed / 2.0)) / _rate);
            output.Add(Analyse(start, middle));
        }

        _buffer.RemoveRange(0, Math.Min(start, _buffer.Count));
    }

    private PitchFrame Analyse(int start, double time)
    {
        _buffer.CopyTo(start, _frame, 0, _frame.Length);
        double energy = 0;
        for (int i = 0; i < _window; i++)
        {
            energy += _frame[i] * _frame[i];
        }

        double level = Math.Sqrt(energy / _window);
        if (level < _silence)
        {
            return new PitchFrame(time, double.NaN, level);
        }

        // Cumulative mean normalised difference: near 0 at the period of a periodic sound, near 1 for noise.
        double running = 0;
        _difference[0] = 1;
        for (int lag = 1; lag <= _maxLag; lag++)
        {
            double sum = 0;
            for (int i = 0; i < _window; i++)
            {
                double d = _frame[i] - _frame[i + lag];
                sum += d * d;
            }

            running += sum;
            _difference[lag] = running > 0 ? sum * lag / running : 1;
        }

        for (int lag = Math.Max(2, _minLag); lag < _maxLag; lag++)
        {
            if (_difference[lag] >= AperiodicityLimit)
            {
                continue;
            }

            while (lag + 1 < _maxLag && _difference[lag + 1] < _difference[lag])
            {
                lag++;
            }

            double before = _difference[lag - 1];
            double after = _difference[lag + 1];
            double curve = before + after - (2 * _difference[lag]);
            double exact = curve > 1e-12 ? lag + (0.5 * (before - after) / curve) : lag;
            return new PitchFrame(time, 69 + (12 * Math.Log(_rate / exact / 440, 2)), level);
        }

        return new PitchFrame(time, double.NaN, level);
    }
}
