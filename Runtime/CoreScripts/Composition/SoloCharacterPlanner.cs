using System;
using System.Collections.Generic;
using System.Linq;
using Note = MidiGenPlay.Composition.MelodyFigurePlanner.Note;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// SOLO-3: the five soloists Claudio approved by ear on 2026-12-28 (SOLO-2). <see cref="MelodyFigurePlanner"/> fills
    /// bars from a density; a soloist is the opposite, a few rhythmic cells and the silences between them. Each character
    /// picks its cells once per song, so the solo has an idea that comes back, and its second half always goes higher.
    /// Pure: same seed, same notes. 4/4 only. A card asks for them with <c>MelodyCardConfigSO.soloCharacters</c>.
    /// </summary>
    public static class SoloCharacterPlanner
    {
        /// <summary>Figure: the card's own melody by figure (SOLO-1). Floating: few notes and air. Echo: short notes that leave room for their repeats. Funk: a syncopated
        /// riff and its answer. Monster: a low riff that ends in a long note. Gesture: held notes and one huge leap.</summary>
        public enum Character { Figure = 0, Floating = 1, Echo = 2, Funk = 3, Monster = 4, Gesture = 5 }

        private const int Loud = 104, Soft = 88;

        /// <param name="rootDegreeAt">(bar, beat of the part) → scale degree of the chord's root, as in the figure planner.</param>
        /// <returns>Notes in time order, never overlapping. Degree 0 is the tonic an octave under the middle of the solo
        /// (the Monster and the first half of the Gesture live around and below it).</returns>
        public static List<Note> Plan(Character who, int seed, int bars, IReadOnlyList<int> scale, Func<int, double, int> rootDegreeAt)
        {
            if (who == Character.Figure) throw new ArgumentException("The figure melody is MelodyFigurePlanner's.", nameof(who));
            var s = new Song(who, seed, bars, scale, rootDegreeAt);
            for (int b = 0; b < bars; b++)
                switch (who)
                {
                    case Character.Floating: Floating(s, b); break;
                    case Character.Echo: Echo(s, b); break;
                    case Character.Funk: Funk(s, b); break;
                    case Character.Monster: Monster(s, b); break;
                    default: Gesture(s, b); break;
                }
            return s.notes;
        }

        // ------------------------------------------------------------- the whole solo

        /// <summary>CC70 («sound variation») on the solo's channel says which sound plays from there on: the character + 1, or
        /// <see cref="PushedSound"/>. General MIDI synths ignore it; ALWTTT's SoloSynth reads it.</summary>
        public const int SoundController = 70;
        /// <summary>The figure melody, with its long notes starting a tone below (SOLO-2, case F).</summary>
        public const int PushedSound = 7;

        [Serializable]
        public class Options
        {
            /// <summary>One is drawn per song. Empty = off.</summary>
            public List<Character> characters = new List<Character>();
            /// <summary>The second half is played by another one of the list (SOLO-3, case G).</summary>
            public bool switches = false;
            /// <summary>Figure only: how often its long notes start a tone below (SOLO-2, F).</summary>
            public double push = .5;
            /// <summary>Figure only: how often a second voice, a third below, joins in the second half (SOLO-2, G).</summary>
            public double secondVoice = .5;

            public bool IsActive => characters != null && characters.Count > 0;
        }

        public sealed class Solo
        {
            public Character first, second;
            /// <summary>The line, monophonic. Degree 0 = the tonic nearest to middle C.</summary>
            public List<Note> line = new List<Note>();
            /// <summary>The echo's repeats and the second voice, over the line.</summary>
            public List<Note> extra = new List<Note>();
            /// <summary>(beat, value of <see cref="SoundController"/>)</summary>
            public List<(double beat, int value)> sounds = new List<(double, int)>();
        }

        /// <param name="figure">The card's figure melody for the whole part; asked for only if it was drawn.</param>
        public static Solo Compose(Options o, int seed, int bars, IReadOnlyList<int> scale, Func<int, double, int> rootDegreeAt, Func<List<Note>> figure)
        {
            var r = MelodyFigurePlanner.RngOf(seed, "solo-choose");
            int Draw(int n) => Math.Min(n - 1, (int)(r.Next() * n));
            var list = o.characters.Distinct().ToList();
            var solo = new Solo { first = list[Draw(list.Count)] };
            var others = list.Where(c => c != solo.first).ToList();
            solo.second = o.switches && others.Count > 0 && bars > 1 ? others[Draw(others.Count)] : solo.first;
            double push = r.Next(), voice = r.Next(), half = (bars + 1) / 2 * 4, end = bars * 4;
            if (solo.second == solo.first) Section(solo.first, 0, end);
            else { Section(solo.first, 0, half); Section(solo.second, half, end); }
            return solo;

            void Section(Character who, double from, double to)
            {
                bool fig = who == Character.Figure;
                var all = fig ? Centred(figure(), scale) : Plan(who, seed, bars, scale, rootDegreeAt);
                var part = new List<Note>();
                foreach (var x in all)
                {
                    if (x.beat < from - 1e-9 || x.beat >= to - 1e-9) continue;
                    var n = x; n.dur = Math.Min(n.dur, to - n.beat);
                    if (part.Count == 0) n.slur = false;
                    part.Add(n);
                }
                solo.line.AddRange(part);
                solo.sounds.Add((from, fig && push < o.push ? PushedSound : (int)who + 1));
                if (who == Character.Echo) solo.extra.AddRange(Repeats(part, to, scale, rootDegreeAt));
                if (fig && voice < o.secondVoice)
                    foreach (var x in part)
                        if (x.beat >= half - 1e-9) { var n = x; n.degree -= 2; n.alter = 0; n.velocity = (int)(n.velocity * .75); solo.extra.Add(n); }
            }
        }

        /// <summary>The echo, written in notes: every .75 beats, softer each time, and only where the note belongs to the chord
        /// that sounds then. A repeat that would meet the same note still sounding is dropped (one MIDI channel cannot hold both).</summary>
        private static List<Note> Repeats(List<Note> line, double to, IReadOnlyList<int> scale, Func<int, double, int> root)
        {
            var taken = new List<Note>(line); var repeats = new List<Note>(); int L = scale.Count;
            foreach (var (times, gain) in new[] { (1, .6), (2, .36), (3, .2) })
                foreach (var x in line)
                {
                    var n = x; n.beat += .75 * times; n.dur = Math.Min(n.dur, .6); n.velocity = Math.Max(1, (int)(n.velocity * gain)); n.slur = false;
                    if (n.beat + n.dur > to + 1e-9) continue;
                    n.bar = (int)(n.beat / 4);
                    if (!MelodyFigurePlanner.ChordInDegrees(scale, root(n.bar, n.beat)).Any(c => ((c - n.degree) % L + L) % L == 0)) continue;
                    if (taken.Any(t => t.degree == n.degree && t.beat < n.beat + n.dur + .02 && n.beat < t.beat + t.dur + .02)) continue;
                    taken.Add(n); repeats.Add(n);
                }
            return repeats;
        }

        /// <summary>The figure melody, moved by octaves so that its middle note is near the C above middle C.</summary>
        private static List<Note> Centred(List<Note> notes, IReadOnlyList<int> scale)
        {
            if (notes.Count == 0) return notes;
            var midi = notes.Select(n => MelodyFigurePlanner.DegreeToMidi(scale, 0, n.degree)).OrderBy(m => m).ToList();
            int octaves = (int)Math.Round((12 - midi[midi.Count / 2]) / 12.0);
            return notes.Select(n => { n.degree += octaves * scale.Count; return n; }).ToList();
        }

        // ---- rhythm cells: start and length, in beats
        private static readonly double[][,] FloatingCells =
        {
            new[,] { { 1, 2.9 } },
            new[,] { { 1, 1.5 }, { 2.5, 1.2 } },
            new[,] { { 1, .5 }, { 1.5, .5 }, { 2, 1.8 } },
            new[,] { { .5, .5 }, { 1, 2.7 } },
        };
        private static readonly double[][] EchoCells = { new[] { 0, .5, 1.5 }, new[] { 0, 1, 1.5 }, new[] { 0, .5, 1 }, new[] { .5, 1, 2 }, new[] { 0, .75, 1.5 }, new[] { .5, 1.5, 2 } };
        private static readonly int[][] EchoShapes = { new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 0, 2, 1 }, new[] { 1, 2, 0 } };
        // Funk, in sixteenths: start, length. Claudio on the first version: «faltan notas más largas y un ritmo un poco más
        // sincopado». So every bar holds at least one note across a beat, and few notes fall on the beat itself.
        private static readonly int[][,] FunkRiffs =
        {
            new[,] { { 0, 2 }, { 3, 4 }, { 7, 1 }, { 9, 1 }, { 10, 4 }, { 15, 1 } },
            new[,] { { 0, 1 }, { 2, 1 }, { 3, 3 }, { 7, 3 }, { 10, 1 }, { 11, 5 } },
            new[,] { { 1, 1 }, { 2, 4 }, { 6, 1 }, { 7, 4 }, { 13, 1 }, { 14, 2 } },
            new[,] { { 0, 1 }, { 3, 1 }, { 5, 1 }, { 6, 5 }, { 11, 1 }, { 13, 1 }, { 14, 2 } },
            new[,] { { 2, 1 }, { 3, 5 }, { 9, 1 }, { 10, 1 }, { 11, 3 }, { 15, 1 } },
        };
        private static readonly int[][,] FunkAnswers =
        {
            new[,] { { 0, 1 }, { 1, 2 }, { 5, 1 }, { 6, 6 }, { 13, 1 } },
            new[,] { { 2, 1 }, { 3, 3 }, { 7, 1 }, { 9, 6 } },
            new[,] { { 0, 2 }, { 3, 1 }, { 6, 1 }, { 7, 7 } },
            new[,] { { 1, 1 }, { 3, 3 }, { 7, 1 }, { 10, 5 } },
        };
        private static readonly int[,] FunkRun = { { 0, 1 }, { 1, 1 }, { 2, 1 }, { 3, 1 }, { 5, 4 }, { 10, 1 }, { 11, 2 }, { 14, 2 } };
        private static readonly int[,] FunkClose = { { 0, 1 }, { 3, 2 }, { 6, 1 }, { 7, 8 } };
        private static readonly double[][,] MonsterCells =
        {
            new[,] { { 0, .5 }, { .5, .25 }, { 1, .5 }, { 1.5, 2 } },
            new[,] { { 0, .75 }, { .75, .25 }, { 1, .5 }, { 1.5, 2.2 } },
            new[,] { { 0, .25 }, { .5, .25 }, { .75, .25 }, { 1.5, 2.2 } },
            new[,] { { 0, .5 }, { 1, .25 }, { 1.25, .25 }, { 1.5, 2.2 } },
            new[,] { { 0, .25 }, { .25, .25 }, { .75, .5 }, { 1.5, 2 } },
            new[,] { { 0, .5 }, { .75, .25 }, { 1, .75 }, { 2, 1.7 } },
        };
        private static readonly int[][] MonsterShapes = { new[] { 0, 0, 1, 2 }, new[] { 0, 0, 2, 1 }, new[] { 0, 1, 0, 2 }, new[] { 0, 0, 1, 3 }, new[] { 0, 2, 1, 0 }, new[] { 1, 0, 1, 2 } };

        // ---- where each bar of a phrase aims, in degrees; the second half goes higher
        private static readonly int[] FloatLow = { 4, 7, 6, 3 }, FloatHigh = { 5, 8, 11, 12 };
        private static readonly int[][] EchoLow = { new[] { 7, 8, 7, 8 }, new[] { 8, 7, 6, 7 }, new[] { 6, 7, 8, 7 } };
        private static readonly int[][] EchoHigh = { new[] { 8, 9, 10, 11 }, new[] { 9, 10, 9, 11 }, new[] { 10, 9, 10, 12 } };
        private static readonly int[][] GestureLow = { new[] { -7, -5, -3, -6 }, new[] { -7, -3, -5, -6 }, new[] { -5, -7, -6, -3 } };
        private static readonly int[][] GestureHigh = { new[] { 7, 10, 11, 9 }, new[] { 9, 11, 10, 7 }, new[] { 11, 10, 9, 8 } };

        private static void Floating(Song s, int b)
        {
            // Two bars in a row never breathe the same way.
            int c = s.Int(FloatingCells.Length - (s.lastCell >= 0 ? 1 : 0));
            if (s.lastCell >= 0 && c >= s.lastCell) c++;
            s.lastCell = c;
            var cell = FloatingCells[c];
            int n = cell.GetLength(0), goal = s.Chord(b, cell[n - 1, 0], s.Aim(b, FloatLow, FloatHigh) + (b == s.bars - 1 ? 0 : s.Int(3) - 1));
            bool above = s.Rnd() < (s.Late(b) ? .2 : .5);   // it comes down to the goal, or climbs to it
            for (int i = 0; i < n; i++)
            {
                int left = n - 1 - i;
                s.Add(b, cell[i, 0], cell[i, 1], left == 0 ? goal : n == 2 && c == 1 ? s.Next(b, cell[i, 0], goal, above ? 1 : -1) : goal + (above ? left : -left), i > 0);
            }
        }

        private static void Echo(Song s, int b)
        {
            var cell = EchoCells[s.idea % EchoCells.Length];
            var shape = EchoShapes[(b % 2 == 0 ? s.idea2 : s.idea2 + 1) % EchoShapes.Length];
            int low = s.Chord(b, cell[0], s.Aim(b, EchoLow[s.idea3 % 3], EchoHigh[s.idea3 / 3 % 3]) - 1);
            bool ends = b % 4 == 3;
            for (int i = 0; i < 3; i++) s.Add(b, cell[i], ends && i == 2 ? 1 : .4, s.Ladder(b, cell[i], low, shape[i]), false);
            if (!ends && s.Late(b) && s.Rnd() < .5) s.Add(b, cell[2] + .75, .4, s.Ladder(b, cell[2] + .75, low, 3), false);
        }

        private static void Funk(Song s, int b)
        {
            int i = b % 4; bool late = s.Late(b), last = b == s.bars - 1, riff = i % 2 == 0 && !last, run = late && i == 2 && !last;
            var hits = last ? FunkClose : run ? FunkRun : riff ? FunkRiffs[s.idea % FunkRiffs.Length] : FunkAnswers[(s.idea2 + (late ? 1 : 0)) % FunkAnswers.Length];
            // The riff is the same walk every time it comes back; only its chord changes.
            var walk = MelodyFigurePlanner.RngOf(s.seed, riff ? "funk-riff" : "funk-answer-" + i + late);
            int n = hits.GetLength(0), d = riff || run ? 7 : late ? 12 : 10;
            for (int k = 0; k < n; k++)
            {
                double at = hits[k, 0] / 4.0;
                if (k > 0)
                {
                    int step = last ? -1 : run ? (k < 5 ? 1 : -1) : riff ? (walk.Next() < .5 ? -1 : 1) : k == n - 1 ? 1 : -1;
                    if (riff && !run) { if (d >= 9) step = -1; else if (d <= 4) step = 1; else if (k == n - 1) step = 1; }
                    d = s.Five(d, step);
                }
                bool rests = hits[k, 1] >= 3 || hits[k, 0] % 8 == 0;   // what is held, or falls on a strong beat, belongs to the chord
                int sung = last && k == n - 1 ? s.Chord(b, at, 7) : rests ? s.Chord(b, at, d) : d;
                if (!riff) d = sung;   // the answer goes on from the note it landed on
                s.Add(b, at, hits[k, 1] / 4.0 * (hits[k, 1] > 1 ? .94 : 1), sung, false);
            }
        }

        private static void Monster(Song s, int b)
        {
            var cell = MonsterCells[s.idea % MonsterCells.Length];
            // Riff, answer, riff, close; the second time around the riff comes back changed.
            var shape = MonsterShapes[(b % 4 == 1 ? s.idea2 : s.Late(b) && b % 4 == 2 ? s.idea2 + 1 + s.idea3 % 4 : s.idea3) % MonsterShapes.Length];
            bool down = b % 4 == 3;   // the phrase closes by coming down to the root
            int L = s.L, root = s.Root(b, 0), low = (root % L + L) % L - L + (s.Late(b) ? L : 0);
            for (int i = 0; i < 4; i++)
            {
                int step = down ? 3 - i : shape[i];
                s.Add(b, cell[i, 0], cell[i, 1], s.Ladder(b, cell[i, 0], low, step), false);
            }
        }

        private static void Gesture(Song s, int b)
        {
            int aim = s.Aim(b, GestureLow[s.idea % 3], GestureHigh[s.idea2 % 3]) + (s.Late(b) && b % 4 != 0 ? s.Int(3) - 1 : 0);
            bool jump = b == s.half, two = b > 0 && !jump && s.Rnd() < (s.Late(b) ? .5 : .3);
            int first = s.Chord(b, 0, aim), end = b == s.half - 1 || b == s.bars - 1 ? 1 : 0;
            if (!two) { s.Add(b, 0, 4 - .3 * end, first, false); return; }
            s.Add(b, 0, 2, first, false);
            s.Add(b, 2, 2 - .3 * end, s.Next(b, 2, first, s.Rnd() < .5 ? 1 : -1), false);
        }

        private sealed class Song
        {
            public readonly List<Note> notes = new List<Note>();
            public readonly int seed, bars, half, idea, idea2, idea3, L;
            public int lastCell = -1;
            private readonly IReadOnlyList<int> _scale;
            private readonly Func<int, double, int> _root;
            private readonly MelodyFigurePlanner.Mulberry32 _r;
            private readonly HashSet<int> _five;

            public Song(Character who, int seed, int bars, IReadOnlyList<int> scale, Func<int, double, int> root)
            {
                this.seed = seed; this.bars = bars; half = (bars + 1) / 2; L = scale.Count; _scale = scale; _root = root;
                _r = MelodyFigurePlanner.RngOf(seed, "solo-" + who);
                idea = Int(1 << 20); idea2 = Int(1 << 20); idea3 = Int(1 << 20);
                // The five notes of a funk riff: the minor pentatonic when the third is minor, the major one otherwise.
                _five = new HashSet<int>(L != 7 ? Enumerable.Range(0, L) : scale[2] == 3 ? new[] { 0, 2, 3, 4, 6 } : new[] { 0, 1, 2, 4, 5 });
            }

            public double Rnd() => _r.Next();
            public int Int(int n) => Math.Min(n - 1, (int)(_r.Next() * n));
            public bool Late(int b) => b >= half && bars > 1;
            public int Aim(int b, int[] low, int[] high) => (Late(b) ? high : low)[b % 4];
            public int Root(int b, double beat) => _root(b, b * 4 + beat);

            private bool InChord(int b, double beat, int d) =>
                MelodyFigurePlanner.ChordInDegrees(_scale, Root(b, beat)).Any(c => ((c - d) % L + L) % L == 0);

            /// <summary>The chord note nearest to a degree (the lower one in a tie).</summary>
            public int Chord(int b, double beat, int d)
            {
                for (int k = 0; k <= L; k++) { if (InChord(b, beat, d - k)) return d - k; if (InChord(b, beat, d + k)) return d + k; }
                return d;
            }

            public int Next(int b, double beat, int d, int dir)
            {
                for (int k = 1; k <= L; k++) if (InChord(b, beat, d + dir * k)) return d + dir * k;
                return d + dir;
            }

            /// <summary>n chord notes above a chord note.</summary>
            public int Ladder(int b, double beat, int from, int n) { from = Chord(b, beat, from); while (n-- > 0) from = Next(b, beat, from, 1); return from; }

            public int Five(int d, int dir) { do d += dir; while (!_five.Contains((d % L + L) % L)); return d; }

            public void Add(int b, double at, double dur, int degree, bool slur) => notes.Add(new Note
            {
                beat = b * 4 + at, dur = dur, degree = degree, bar = b, slur = slur, phraseEnd = b % 4 == 3,
                velocity = dur >= 1 || at == 0 ? Loud : Soft,
            });
        }
    }
}
