using System;
using CustomEnemies.Core.Singing;
using UnityEngine;
using UnityEngine.UI;

namespace CustomEnemies.Singing;

/// <summary>
/// The note lane: the tune as bars that scroll past the "now" line, and the player's voice as a trail over it. One mesh, drawn
/// without any box behind it.
/// </summary>
internal sealed class LaneGraphic : MaskableGraphic
{
    private const float SecondsShown = 7f;
    private const float TrailWidth = 7f;
    private const float Shadow = 3f;

    private static readonly Color32 ShadowColor = new(0, 0, 0, 130);
    private static readonly Color32 Ahead = new(255, 255, 255, 200);
    private static readonly Color32 Passed = new(150, 150, 150, 110);
    private static readonly Color32 OffNote = new(200, 200, 200, 140);
    private static readonly Color32 Hit = HudStyle.Good;
    private static readonly Color32 Miss = HudStyle.Bad;

    private Melody? _song;
    private SingingJudge? _judge;
    private SingingJudge? _drawnFinished;
    private double _time;
    private int _low;
    private int _high;

    public void Show(Melody song, SingingJudge judge, double time)
    {
        if (!ReferenceEquals(song, _song))
        {
            _low = int.MaxValue;
            _high = int.MinValue;
            foreach (MelodyNote note in song.Notes)
            {
                _low = Math.Min(_low, note.Midi);
                _high = Math.Max(_high, note.Midi);
            }

            _low -= 3;
            _high += 3;
        }

        // The finished picture stands still: no need to build it again every frame.
        bool still = judge.IsFinished && ReferenceEquals(judge, _drawnFinished);
        _drawnFinished = judge.IsFinished ? judge : null;
        _song = song;
        _judge = judge;
        _time = time;
        if (!still)
        {
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_song == null || _judge == null)
        {
            return;
        }

        Rect rect = rectTransform.rect;
        double beat = _judge.Scorer.SecondsPerBeat;
        bool finished = _judge.IsFinished;

        // Afterwards the whole song is shown; while singing, a window with the current moment at one third.
        double span = finished ? _judge.Scorer.Duration : SecondsShown;
        double left = finished ? 0 : _time - (SecondsShown / 3);
        float perSecond = (float)(rect.width / span);
        float step = rect.height / (_high - _low);
        float half = Mathf.Min(step * 0.9f, 9f);
        float now = finished ? rect.xMax : rect.xMin + (float)((_time - left) * perSecond);

        foreach (MelodyNote note in _song.Notes)
        {
            float from = Mathf.Max(rect.xMin, rect.xMin + (float)(((note.StartBeat * beat) - left) * perSecond) + 1.5f);
            float to = Mathf.Min(rect.xMax, rect.xMin + (float)(((note.EndBeat * beat) - left) * perSecond) - 1.5f);
            if (to <= from)
            {
                continue;
            }

            float y = rect.yMin + ((note.Midi - _low) * step);
            Quad(vh, from + Shadow, y - half - Shadow, to + Shadow, y + half - Shadow, ShadowColor);
            float split = Mathf.Clamp(now, from, to);
            Quad(vh, from, y - half, split, y + half, Passed);
            Quad(vh, split, y - half, to, y + half, Ahead);
        }

        DrawVoice(vh, rect, left, perSecond, step, beat);
        if (!finished)
        {
            Quad(vh, now - 1.5f, rect.yMin, now + 1.5f, rect.yMax, HudStyle.Warn);
        }
    }

    private void DrawVoice(VertexHelper vh, Rect rect, double left, float perSecond, float step, double beat)
    {
        // Drawn in the tune's key: any key is accepted, so the player should not see a difference.
        SongScore score = _judge!.IsFinished ? _judge.Final : _judge.Live;
        if (score.Score <= 0)
        {
            return;
        }

        float length = Mathf.Max(3f, (float)(PitchTracker.Hop * perSecond) + 0.5f);
        for (int i = _judge.Frames.Count - 1; i >= 0; i--)
        {
            PitchFrame frame = _judge.Frames[i];
            double heardAt = frame.Time - score.Lag;
            float x = rect.xMin + (float)((heardAt - left) * perSecond);
            if (x < rect.xMin)
            {
                break;
            }

            if (!frame.IsVoiced || x + length > rect.xMax)
            {
                continue;
            }

            double midi = frame.Midi - score.KeyOffset;
            int target = TargetAt(heardAt / beat);
            Color32 tint = target < 0 ? OffNote : Math.Abs(midi - target) <= 1.5 ? Hit : Miss;
            float y = Mathf.Clamp(rect.yMin + ((float)(midi - _low) * step), rect.yMin + TrailWidth, rect.yMax - TrailWidth);
            Quad(vh, x, y - (TrailWidth / 2), x + length, y + (TrailWidth / 2), tint);
        }
    }

    private int TargetAt(double beat)
    {
        for (int i = 0; i < _song!.Notes.Count; i++)
        {
            if (beat >= _song.Notes[i].StartBeat && beat < _song.Notes[i].EndBeat)
            {
                return _song.Notes[i].Midi;
            }
        }

        return -1;
    }

    private static void Quad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 tint)
    {
        // A UI mesh holds at most 65000 vertices; more than enough, but going over it throws.
        int first = vh.currentVertCount;
        if (x1 <= x0 || first > 64000)
        {
            return;
        }

        vh.AddVert(new Vector3(x0, y0), tint, Vector2.zero);
        vh.AddVert(new Vector3(x0, y1), tint, Vector2.zero);
        vh.AddVert(new Vector3(x1, y1), tint, Vector2.zero);
        vh.AddVert(new Vector3(x1, y0), tint, Vector2.zero);
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first + 2, first + 3, first);
    }
}
