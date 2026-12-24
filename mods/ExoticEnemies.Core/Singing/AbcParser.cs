using System;
using System.Collections.Generic;
using System.Globalization;

namespace ExoticEnemies.Core.Singing;

/// <summary>
/// Reads the small part of ABC notation that a sung tune needs: notes, octave marks, accidentals, lengths, rests, bar lines
/// and <c>w:</c> lyrics, in C major. Anything else throws, so that a wrong tune is noticed at once.
/// </summary>
public static class AbcParser
{
    // _semitones above C for the letters A to G.
    private static readonly int[] _semitones = { 9, 11, 0, 2, 4, 5, 7 };

    public static Melody Parse(string text, string id = "")
    {
        string title = "";
        double bpm = 120;
        double beat = 0;
        int line = -1;
        int lineStart = 0;
        var notes = new List<MelodyNote>();

        foreach (string raw in text.Split('\n'))
        {
            string row = raw.Trim();
            if (row.Length == 0 || row[0] == '%')
            {
                continue;
            }

            if (row.Length > 1 && row[1] == ':' && char.IsLetter(row[0]))
            {
                string value = row.Substring(2).Trim();
                switch (row[0])
                {
                    case 'T':
                        title = value;
                        break;
                    case 'Q':
                        bpm = double.Parse(value, CultureInfo.InvariantCulture);
                        break;
                    case 'L' when value != "1/4":
                    case 'K' when value != "C":
                        throw new FormatException($"Unsupported ABC header '{row}'.");
                    case 'w':
                        AttachLyrics(notes, lineStart, value);
                        break;
                }

                continue;
            }

            line++;
            lineStart = notes.Count;
            beat = ParseNotes(row, line, beat, notes);
        }

        return new Melody(id, title, bpm, notes, beat);
    }

    private static double ParseNotes(string row, int line, double beat, List<MelodyNote> notes)
    {
        int i = 0;
        while (i < row.Length)
        {
            char c = row[i];
            if (c is ' ' or '|' or ']')
            {
                i++;
                continue;
            }

            int accidental = 0;
            if (c is '^' or '_')
            {
                accidental = c == '^' ? 1 : -1;
                c = ++i < row.Length ? row[i] : ' ';
            }

            char upper = char.ToUpperInvariant(c);
            bool rest = c == 'z';
            if (!rest && (upper < 'A' || upper > 'G'))
            {
                throw new FormatException($"Unexpected '{c}' in ABC line '{row}'.");
            }

            i++;
            int midi = 0;
            if (!rest)
            {
                // ABC: "C" is middle C (MIDI 60), "c" the octave above.
                midi = 60 + _semitones[upper - 'A'] + accidental + (c == upper ? 0 : 12);
                for (; i < row.Length && row[i] is ',' or '\''; i++)
                {
                    midi += row[i] == ',' ? -12 : 12;
                }
            }

            double beats = ParseLength(row, ref i);
            if (!rest)
            {
                notes.Add(new MelodyNote(midi, beat, beats, "", line));
            }

            beat += beats;
        }

        return beat;
    }

    private static double ParseLength(string row, ref int i)
    {
        double numerator = ReadInt(row, ref i) ?? 1;
        if (i >= row.Length || row[i] != '/')
        {
            return numerator;
        }

        i++;
        return numerator / (ReadInt(row, ref i) ?? 2);
    }

    private static int? ReadInt(string row, ref int i)
    {
        int start = i;
        while (i < row.Length && char.IsDigit(row[i]))
        {
            i++;
        }

        return i == start ? null : int.Parse(row.Substring(start, i - start), CultureInfo.InvariantCulture);
    }

    private static void AttachLyrics(List<MelodyNote> notes, int first, string lyrics)
    {
        int index = first;
        foreach (string word in lyrics.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] syllables = word.Split('-');
            for (int s = 0; s < syllables.Length; s++, index++)
            {
                if (index >= notes.Count)
                {
                    throw new FormatException($"More syllables than notes in '{lyrics}'.");
                }

                // A trailing space ends a word, so that syllables can be joined for display.
                string text = s == syllables.Length - 1 ? syllables[s] + " " : syllables[s];
                notes[index] = notes[index] with { Syllable = text };
            }
        }
    }
}
