using System;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-MEL-FIGURE-1 — melodies by FIGURE (staircase, zig-zag, leaps, wave,
    /// pedal, sequence, walk) over a cell rhythm, with the workshop's rules.
    ///
    /// A 1:1 port of <c>componer(p)</c> / <c>ritmo(p, r)</c> from the Taller de
    /// melodías (ALWTTT25/Docs/reference/taller-melodia/motor-canto.js), pinned by
    /// the parity harness in taller-melodia/paridad. Pure: no Unity, no ctx, no
    /// System.Random — mulberry32 seeded with <c>seed ^ fnv1a(salt)</c>, salts
    /// "mel" and "rit", exactly as the page. Change one side, change the other,
    /// and rerun the parity. The order of every random draw matters.
    ///
    /// Output is in scale DEGREES (unbounded: 7 = the tonic an octave up in a
    /// 7-note scale) and BEATS (quarter notes, 4/4 only: the cells sum to 4).
    /// The composer turns degrees into pitches (D-MELFIG-7: one base octave).
    /// The workshop's "Rise Up (exacto)" figure is not ported: it is the
    /// authored MelodyPattern_RiseUp asset the game already plays.
    /// </summary>
    public static class MelodyFigurePlanner
    {
        public const int BeatsPerBar = 4;

        // Riff (MGP-MEL-RIFF-1, D16) appended: not in the workshop page; never drawn by randomFigure.
        // Rule (MGP-MEL-RULE-1, CANTO-1) appended the same way.
        public enum Figure { Staircase, ZigZag, Leaps, Wave, Pedal, Sequence, Walk, Riff, Rule }
        public enum Direction { Up, Down, Arch, Valley }
        public enum AtTop { Bounce, Octave }
        public enum RhythmMode { Cells, RiseUp }
        public enum PedalAnchor { Tonic, Fifth }
        /// <summary>
        /// MGP-MEL-FORM-1: the phrase form over the figure. Free = the workshop's melody
        /// (byte-identical). QuestionAnswer = AA′: the first <c>motifBars</c> bars are the
        /// motif; it repeats exactly, and only its last two notes change — the question
        /// steps up into the 5th (open), the answer steps down into the tonic (closed).
        /// AAB = the blues line: the motif twice (both questions), then a free answer that
        /// closes on the tonic. Append-only.
        /// </summary>
        public enum Form { Free = 0, QuestionAnswer = 1, AAB = 2 }

        /// <summary>
        /// MGP-MEL-OPEN-1 (Claudio, 2026-12-06, from the Ōdō shinkō IV–V–iii–vi: «conservar el
        /// no llegar»): where the part's LAST note goes. Home = the tonic when its chord holds it
        /// (MGP-MEL-RESOLVE-1, byte-identical). Open = a tone of its chord that is not the tonic,
        /// preferring the home triad's 3rd or 5th (at rest, but not home). ChordRoot = the root of
        /// the chord under it (over vi it settles on the relative minor, «another home»). Hanging =
        /// the scale's 2nd, whatever the chord (the line stops in mid-air). Only the last note
        /// changes; the other phrase ends keep their cadences. Append-only.
        /// </summary>
        /// <remarks>Door (ronda 2, C ✓): the scale's 7th, the leading tone that pulls home and
        /// stays at the door; the note before it falls into it from two steps above.</remarks>
        public enum Ending { Home = 0, Open = 1, ChordRoot = 2, Hanging = 3, Door = 4 }

        /// <summary>
        /// MGP-MEL-MODO-1 (Claudio, 2026-12-18: «lo importante es el intervalo más que la nota»):
        /// the order of the pair that tells the mode. Resolve = the mode's note, then its
        /// neighbour; Approach = the neighbour, then the mode's note; Either = whichever bends
        /// the line less (Resolve on near ties). Append-only.
        /// </summary>
        public enum ModePair { Either = 0, Resolve = 1, Approach = 2 }

        /// <summary>MGP-MEL-RUNS-1 (SCAT-1): the grid of a run. Mixed = swung 8ths with a triplet on the last
        /// beat; Any = one of the three per render, Mixed half of the time. Append-only.</summary>
        public enum RunGrid { Eighths = 0, Triplets = 1, Mixed = 2, Any = 3 }
        /// <summary>MGP-MEL-RUNS-1: how a run reaches its target. Alternate = one climbs, the next falls;
        /// Arch climbs past the target and comes back. Append-only.</summary>
        public enum RunShape { Alternate = 0, Up = 1, Down = 2, Arch = 3 }
        /// <summary>MGP-MEL-RUNS-2: where a phrase puts its run. End = into the phrase end; Open = the phrase starts
        /// running; Middle = into a note inside it, and the end is left as it was; Whole = the phrase is one run.</summary>
        public enum RunPlace { None = 0, End = 1, Open = 2, Middle = 3, Whole = 4 }

        /// <summary>The workshop's «Melodía nueva» controls (MEL_DEF defaults).</summary>
        [Serializable]
        public class Settings
        {
            public Figure figure = Figure.ZigZag;
            public int up = 2;                 // sube (grados)
            public int down = 1;               // baja (grados)
            public double range = 1.5;         // rango (octavas)
            public Direction direction = Direction.Up;
            public AtTop atTop = AtTop.Bounce;
            public RhythmMode rhythm = RhythmMode.Cells;
            public double density = 0.45;
            public double syncopation = 0.3;
            public double rests = 0.1;
            public double swing = 0;
            public double variation = 0.1;
            public bool postLeap = true;
            public bool chordOnStrong = true;
            public bool cadence = true;
            public double repeat = 0.05;
            public double crescendo = 0.5;
            public bool signature = true;
            public int phraseBars = 4;         // frase
            public int period = 8;             // periodo (Ola)
            public PedalAnchor pedal = PedalAnchor.Tonic;
            // MGP-MEL-FORM-1 (append-only, not in the workshop page: Free keeps the JS parity).
            public Form form = Form.Free;
            public int motifBars = 2;          // the motif's length in bars
            public bool climax = true;         // with a form: the last phrase climbs to the melody's peak
            // MGP-MEL-FORM-1: the figure and direction drawn from the seed (salt "fig"), so
            // each song has another motif shape. Off = the card's figure.
            public bool randomFigure = false;
            // MGP-MEL-HOLD-1 (D15): chance that a note on beat 1 or 3 is held over the notes
            // after it (up to the next strong beat), so the voice sustains (and its vibrato shows).
            public double holds = 0;
            // MGP-MEL-HOLD-1 (D15): chance that a held note ends in a slurred climb (2 notes up,
            // no new syllable: the voice slides up without cutting). Note.slur marks them.
            public double slides = 0;
            // MGP-MEL-BLUES-1 (D13): chance of each blues inflection (major-type scales only):
            // the blue third (a slurred b3 bending into the 3rd), the b7 instead of the leading
            // tone (except over V), and the b5 as a passing note between the 4th and the 5th.
            public double blueNotes = 0;
            // MGP-MEL-RISE-1 (MUSICA-1c, Rise Up must rise): degrees the line climbs across the
            // part, phrase by phrase (0 = off), and the last note is the melody's peak.
            public int rise = 0;
            // MGP-MEL-OPEN-1: where the last note lands (Home = as before).
            public Ending ending = Ending.Home;
            // MGP-MEL-OPEN-2 (ronda 2, Claudio: «Más de esto… hace que las melodías sean más
            // impredecibles»). Levers that combine with the ending; all off = byte-identical.
            public bool restless = false;      // every other phrase end on a scale tone outside its chord (an unresolved suspension)
            public bool avoidTonic = false;    // the tonic never sounds: each tonic moves to the 7th or the 2nd
            public bool questionRise = false;  // the last three notes climb by step into the ending note
            public bool anticipate = false;    // the last note jumps to the «and» of 4, on the root of the loop's first chord
            public bool cutEnd = false;        // the voice falls silent from beat 3 of the last bar
            // «mientras también tenga chance de salir A»: chance (own salt "end") that the ending and
            // the levers above apply in this render; otherwise the melody lands home as before.
            public double endingChance = 1;
            // MGP-MEL-MODO-1: the line shows the interval that tells the mode from its neighbour
            // scale (dorian 6–5, phrygian b2–1, lydian #4–5, mixolydian b7–1). Other scales and
            // Riff: no effect. Off = byte-identical.
            public bool modeColor = false;
            public int modeEvery = 2;          // one pair every N bars (0 = only the phrase ends)
            public ModePair modePair = ModePair.Either;
            public bool modeHold = true;       // the mode's note is sustained when the rhythm allows it
            public bool modeClose = true;      // phrase ends go through the pair
            // when the progression already holds the mode's note: chance (own salt "mode") that the
            // rule applies in this render. Phrygian always applies.
            public double modeChance = 0.5;
            // JAZZ-ESTILOS-1b (Claudio: «no resuelve bien… tampoco suena muy blues el fraseo»).
            public double callBeats = 0;       // with a form: each line sings only its first N beats and leaves the rest to the band (0 = all)
            public bool landHome = false;      // the last phrase lands on the tonic over the last I chord (within two bars of the end); what follows, the turnaround, is the band's
            /// <summary>For parts that are not made of 4-bar pairs: a 12-bar part is sung as a blues (three 4-bar
            /// lines, AAB, the end of each line for the band) and a 10-bar one in two 5-bar phrases; both
            /// land home instead of climbing. 8 (and 4, 16) bars: byte-identical.</summary>
            public bool fitLength = false;
            public bool bluesMinor = false;    // blueNotes also in minor scales: the b5 passing between the 4th and the 5th
            // MGP-MEL-RUNS-1 (SCAT-1, Claudio: «necesitamos carreras para que suene como scat»): chance, per
            // phrase end, that the three beats before it become a run by step into it. 0 = byte-identical.
            public double runs = 0;
            public int runEvery = 1;           // 1 = any phrase end; 2 = only every other one (the answers)
            public RunGrid runGrid = RunGrid.Mixed;
            public RunShape runShape = RunShape.Alternate;
            public bool runApproach = false;   // the last note of the run comes in by semitone (bebop)
            /// <summary>MGP-MEL-RUNS-2 (UN-LOOP-1, Claudio: «siempre arma las líneas siguiendo la misma estructura»): each
            /// phrase draws where its run goes (<see cref="RunPlace"/>), each run its grid and its length, and each render its
            /// density and rests. <c>runs</c> is still the chance per phrase; <c>runEvery</c> is not read. Off = byte-identical.</summary>
            public bool runMix = false;
            // MGP-MEL-RULE-1 (CANTO-1): only with Figure.Rule, which reads these, phraseBars and ending.
            public int ruleStep = 2;           // the jump, in degrees: 2 = thirds, 3 = fourths, 0 = the seed picks one of them
            public bool ruleTurn = true;       // every other phrase is upside down and comes back before it stops
            public int ruleBurst = 0;          // the bar before each stop runs: 2, 3 or 4 times faster in the answers, one less (never under 2) in the questions; 0 = no bursts

            /// <summary>MGP-MEL-SCALE-1 (Claudio, page BANDA-REGLA-3, G): each bar of the rule starts one step higher, and
            /// each phrase two. With five notes and a count of five, without it every bar is the same. Off = byte-identical.</summary>
            public bool ruleSpin = false;
            /// <summary>MGP-MEL-SCALE-1 (ESCALAS-1): the notes the line is made of. The composer turns it into a
            /// <see cref="MelodyPalette"/>; where the part's mode does not hold that scale, the seven notes. PartMode = byte-identical.</summary>
            public MelodyScale scale = MelodyScale.PartMode;

            /// <summary>MGP-MEL-HEAT-1 (UN-LOOP-1, Claudio: «contar cuántos scats van en la canción y ajustar la cantidad,
            /// densidad y velocidad de los runs»): 0–3, set by the composer from <c>PartConfig.MelodyHeat</c>, never by a card.
            /// With <c>runMix</c>: more phrases run, longer, with more notes and fewer rests. With Figure.Rule: a faster burst.
            /// The draws are the same at every heat, so it is the same melody, hotter. 0 = byte-identical.</summary>
            [NonSerialized] public int heat = 0;
            /// <summary>From heat 2, the end of a run may go in sixteenths (else in triplets). The composer turns it off at
            /// tempos where a voice could not say the syllables.</summary>
            [NonSerialized] public bool heatSixteenths = true;

            public Settings Clone() => (Settings)MemberwiseClone();
        }

        public struct Note
        {
            public double beat, dur;
            public int degree, velocity, bar;
            public bool phraseEnd, signature;
            // appended (MGP-MEL-CHORDFIT-1 / HOLD-1 / BLUES-1): semitones added to the degree's
            // pitch; a slurred continuation of the previous note; a deliberate blue note.
            public int alter;
            public bool slur, blue;
            public bool mode;   // MGP-MEL-MODO-1: the mode's characteristic note, placed on purpose
        }

        // ------------------------------------------------------------- azar
        /// <summary>FNV-1a over UTF-16 code units, as the page's <c>hash(s)</c> (returns int32).</summary>
        public static int Fnv1a(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char c in s) { h ^= c; h *= 16777619u; }
                return (int)h;
            }
        }

        /// <summary>mulberry32, bit-exact with motor-voz.js.</summary>
        public sealed class Mulberry32
        {
            uint a;
            public Mulberry32(int seed) { a = (uint)seed; }
            public double Next()
            {
                unchecked
                {
                    a += 0x6D2B79F5u;
                    uint t = (a ^ (a >> 15)) * (1u | a);
                    t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }

        public static Mulberry32 RngOf(int seed, string salt) => new Mulberry32(seed ^ Fnv1a(salt));

        static T Pick<T>(Mulberry32 r, IReadOnlyList<T> items, IReadOnlyList<double> weights)
        {
            double t = 0; for (int i = 0; i < weights.Count; i++) t += weights[i];
            double x = r.Next() * t;
            for (int i = 0; i < items.Count; i++) { x -= weights[i]; if (x <= 0) return items[i]; }
            return items[items.Count - 1];
        }

        static int JsRound(double x) => (int)Math.Floor(x + 0.5);

        // ------------------------------------------------------------- escala
        /// <summary>The page's <c>gradoAMidi</c>.</summary>
        public static int DegreeToMidi(IReadOnlyList<int> scale, int tonicMidi, int g)
        {
            int L = scale.Count, oct = FloorDiv(g, L), k = ((g % L) + L) % L;
            return tonicMidi + 12 * oct + scale[k];
        }

        public static int FloorDiv(int a, int b) => (int)Math.Floor(a / (double)b);

        /// <summary>The page's <c>acordeEnGrados</c>: triad by thirds in the scale; if
        /// the scale is not of 7, root and the degree closest to a perfect fifth.</summary>
        public static int[] ChordInDegrees(IReadOnlyList<int> scale, int rootDegree)
        {
            if (scale is MelodyPalette palette) return palette.ChordInDegrees(rootDegree);
            if (scale.Count == 7) return new[] { rootDegree, rootDegree + 2, rootDegree + 4 };
            int best = 0, bd = 99;
            for (int k = 1; k < scale.Count; k++) { int d = Math.Abs(scale[k] - 7); if (d < bd) { bd = d; best = k; } }
            return new[] { rootDegree, rootDegree + best };
        }

        /// <summary>The degree of the key's 5th (in a palette, wherever it is).</summary>
        static int FifthOf(IReadOnlyList<int> scale) => scale is MelodyPalette p ? p.Fifth : Math.Min(4, scale.Count - 1);

        // ------------------------------------------------------------- ritmo
        struct Cell { public double[] c; public double d; public bool s; }

        static readonly Cell[] Cells =
        {
            new Cell { c = new[] { 4.0 }, d = 0.0 },
            new Cell { c = new[] { 2.0, 2 }, d = 0.2 },
            new Cell { c = new[] { 3.0, 1 }, d = 0.25 },
            new Cell { c = new[] { 1.0, 1, 2 }, d = 0.4 },
            new Cell { c = new[] { 2.0, 1, 1 }, d = 0.4 },
            new Cell { c = new[] { 1.5, 1.5, 1 }, d = 0.45, s = true },
            new Cell { c = new[] { 1.0, 1, 1, 1 }, d = 0.55 },
            new Cell { c = new[] { 0.5, 1, 0.5, 2 }, d = 0.6, s = true },
            new Cell { c = new[] { 1.0, 0.5, 0.5, 1, 1 }, d = 0.7 },
            new Cell { c = new[] { 0.5, 1, 1, 1, 0.5 }, d = 0.72, s = true },
            new Cell { c = new[] { 0.5, 0.5, 0.5, 0.5, 1, 1 }, d = 0.8 },
            new Cell { c = new[] { 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5 }, d = 1.0 },
            new Cell { c = new[] { 0.75, 0.75, 0.5, 0.75, 0.75, 0.5 }, d = 0.85, s = true },
        };

        struct Slot { public double beat, dur, inBar; public int bar; public bool phraseEnd; }

        static List<Slot> Rhythm(Settings p, int bars, Mulberry32 r)
        {
            var output = new List<Slot>();
            var weights = new double[Cells.Length];
            for (int b = 0; b < bars; b++)
            {
                bool phraseEnd = (b % p.phraseBars) == p.phraseBars - 1;
                double[] cel;
                if (p.rhythm == RhythmMode.RiseUp) cel = new[] { 3.0, 1 };
                else if (phraseEnd && p.cadence)
                    cel = p.density > 0.6 ? new[] { 1.0, 1, 2 } : (p.density > 0.3 ? new[] { 2.0, 2 } : new[] { 4.0 });
                else
                {
                    for (int i = 0; i < Cells.Length; i++)
                    {
                        double dd = Cells[i].d - p.density;
                        weights[i] = Math.Exp(-(dd * dd) / 0.03)
                                   * (Cells[i].s ? 0.1 + 2 * p.syncopation : 1 - 0.6 * p.syncopation);
                    }
                    cel = Pick(r, Cells, weights).c;
                }
                double t = 0;
                for (int i = 0; i < cel.Length; i++)
                {
                    double dur = cel[i];
                    double beat = b * 4 + t;
                    // JS short-circuit: r() is drawn only when the first two conditions hold.
                    bool rest = i > 0 && !(phraseEnd && i == cel.Length - 1) && r.Next() < p.rests;
                    double start = beat;
                    if (p.swing > 0 && Math.Abs((t % 1) - 0.5) < 1e-6) start += p.swing / 6;
                    if (!rest)
                        output.Add(new Slot
                        {
                            beat = start,
                            dur = Math.Max(0.25, dur - (p.swing > 0 && dur == 0.5 ? p.swing / 6 : 0)),
                            bar = b, inBar = t,
                            phraseEnd = phraseEnd && i == cel.Length - 1,
                        });
                    t += dur;
                }
            }
            return output;
        }

        // ------------------------------------------------------------- figuras
        /// <summary>
        /// Plans the melody. <paramref name="chordRootDegreeAt"/> gives the 0-based
        /// scale degree of the chord root sounding at a bar/beat (the page: one chord
        /// per bar from its progression; the game: the shared Backing progression).
        /// </summary>
        /// <param name="chordPcsAt">MGP-MEL-CHORDFIT-1 (optional): the pitch classes (0..11 from
        /// the tonic) of the chord that really sounds at a bar/beat, accidentals and quality
        /// included. When given, no note ends a semitone from a tone of a chromatic chord, and
        /// strong beats over it lean on its colour tone (the one outside the scale).</param>
        public static List<Note> Plan(Settings p, int seed, int bars, IReadOnlyList<int> scale,
                                      Func<int, double, int> chordRootDegreeAt,
                                      Func<int, double, int[]> chordPcsAt = null)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (Refits(p, bars)) p = Refit(p, bars);   // JAZZ-ESTILOS-1b
            if (scale is MelodyPalette palette && chordRootDegreeAt != null)   // MGP-MEL-SCALE-1: the caller speaks in degrees of the mode
            {
                var inMode = chordRootDegreeAt;
                chordRootDegreeAt = (bar, beat) => palette.DegreeOfRoot(inMode(bar, beat));
            }
            // MGP-MEL-OPEN-2: roll once (own salt) whether this render does not arrive; when it
            // does arrive, it is exactly the Home melody.
            if (HasOpenEnding(p) && p.endingChance < 1 && !(RngOf(seed, "end").Next() < p.endingChance))
            {
                p = p.Clone(); p.ending = Ending.Home;
                p.restless = p.avoidTonic = p.questionRise = p.anticipate = p.cutEnd = false;
            }
            if (p.runMix && p.runs > 0) p = MixRhythm(p, seed);   // MGP-MEL-RUNS-2
            int L = scale.Count;
            var r = RngOf(seed, "mel");
            var rr = RngOf(seed, "rit");
            int phraseBars = Math.Max(1, p.phraseBars);
            if (phraseBars != p.phraseBars) { p = p.Clone(); p.phraseBars = phraseBars; }
            if (p.randomFigure)
            {
                // own salt: the "mel" and "rit" draws (and the JS parity) stay as they were
                var fr = RngOf(seed, "fig");
                p = p.Clone();
                p.figure = RandomFigures[(int)Math.Floor(fr.Next() * RandomFigures.Length)];
                p.direction = RandomDirections[(int)Math.Floor(fr.Next() * RandomDirections.Length)];
            }

            // MGP-MEL-RIFF-1 (D16): its own generator and salt; the other figures never reach it.
            if (p.figure == Figure.Riff)
            {
                var riff = PlanRiff(p, seed, bars, scale, chordRootDegreeAt);
                if (chordPcsAt != null)
                {
                    riff = FitToChords(riff, scale, chordPcsAt);
                    riff = ResolveEnds(riff, scale, chordPcsAt, false, p.ending, chordRootDegreeAt);
                }
                return ApplyLevers(p, riff, bars, scale, chordRootDegreeAt, chordPcsAt);   // no runs: a riff does not sing
            }

            // MGP-MEL-RULE-1 (CANTO-1): same shape as the Riff, its own generator.
            if (p.figure == Figure.Rule)
            {
                var rule = PlanRule(p, seed, bars, scale);
                if (chordPcsAt != null)
                {
                    rule = FitToChords(rule, scale, chordPcsAt);
                    rule = ResolveEnds(rule, scale, chordPcsAt, false, p.ending, chordRootDegreeAt);
                }
                return ApplyLevers(p, rule, bars, scale, chordRootDegreeAt, chordPcsAt);
            }

            var rhythm = Rhythm(p, bars, rr);
            int N = rhythm.Count;
            bool downish = p.direction == Direction.Down || p.direction == Direction.Valley;
            int top = JsRound(L * p.range);
            int bottom = downish ? -JsRound(L * p.range / 2) : 0;
            int g = p.direction == Direction.Down ? top : 0;
            int dir = downish ? -1 : 1;
            int prevMove = 0, kk = 0;

            // motivo: [0,1,-1,2].map(...) draws three r(), then three more replace them.
            var motif = new int[] { 0, 1, -1, 2 };
            for (int i = 1; i < 4; i++) motif[i] = motif[i] * (r.Next() < 0.5 ? 1 : -1);
            int[] motifPool = { 1, 2, -1, 1, -2, 0 };
            for (int i = 1; i < 4; i++) motif[i] = motifPool[(int)Math.Floor(r.Next() * 6)];

            var notes = new List<Note>(N + 8);
            int pedalAnchor = p.pedal == PedalAnchor.Fifth ? FifthOf(scale) : 0;
            int line = 0;
            int[] walkSteps = { -2, -1, 0, 1, 2 };
            var walkW = new double[5];

            for (int i = 0; i < N; i++)
            {
                var rt = rhythm[i];
                double prog01 = i / (double)Math.Max(1, N - 1);
                if (p.direction == Direction.Arch) dir = prog01 < 0.5 ? 1 : -1;
                if (p.direction == Direction.Valley) dir = prog01 < 0.5 ? -1 : 1;
                int mov = 0;
                if (i > 0)
                {
                    int k = kk - 1;
                    switch (p.figure)
                    {
                        case Figure.Staircase: mov = dir * p.up; break;
                        case Figure.ZigZag: mov = (k % 2 == 0) ? dir * p.up : -dir * p.down; break;
                        case Figure.Leaps:
                            mov = dir * (r.Next() < 0.25 ? 4 : 2);
                            if (r.Next() < 0.3) { int half = (int)(-mov / 2.0); mov = half != 0 ? half : -dir; }
                            break;
                        case Figure.Wave:
                        {
                            int per = Math.Max(4, p.period != 0 ? p.period : 8);
                            int amp = Math.Max(1, p.up + p.down);
                            int tgt = JsRound(amp * Math.Sin(2 * Math.PI * k / per) + (double)(dir * p.up * k) / per);
                            mov = tgt - g; break;
                        }
                        case Figure.Pedal:
                            if (k % 2 == 1) mov = pedalAnchor - g;
                            else
                            {
                                line += dir * p.up;
                                if (pedalAnchor + line > top || pedalAnchor + line < bottom) { dir = -dir; line += 2 * dir * p.up; }
                                mov = (pedalAnchor + line) - g;
                            }
                            break;
                        case Figure.Sequence:
                        {
                            int m = motif.Length, rep = k / m, j = k % m, off = 0;
                            for (int q = 1; q <= j; q++) off += motif[q];
                            mov = rep * dir * p.up + off - g; break;
                        }
                        default: // Walk
                            for (int s = 0; s < 5; s++)
                            {
                                int st = walkSteps[s];
                                walkW[s] = (st == 0 ? 0.4 : 1.0 / Math.Abs(st)) * (Math.Sign(st) == dir ? 1 + p.up * 0.5 : 1);
                            }
                            mov = Pick(r, walkSteps, walkW);
                            break;
                    }
                    // variación: la figura no es una regla de hierro
                    if (p.variation > 0 && r.Next() < p.variation) mov += r.Next() < 0.5 ? 1 : -1;
                    // regla post-salto (von Hippel y Huron 2000): tras un salto de 3+ grados, paso en contra
                    if (p.postLeap && Math.Abs(prevMove) >= 3 && Math.Sign(mov) == Math.Sign(prevMove)) mov = -Math.Sign(prevMove);
                    if (p.repeat > 0 && r.Next() < p.repeat) mov = 0;
                }
                int ng = g + mov;
                // rango
                if (ng > top) { if (p.atTop == AtTop.Octave) ng -= L; else { dir = -1; ng = Math.Min(top, g) - 1; } }
                if (ng < bottom - 1) { if (p.atTop == AtTop.Octave) ng += L; else { dir = 1; ng = Math.Max(bottom - 1, g) + 1; } }
                // nota del acorde en tiempos fuertes
                bool strong = Math.Abs(rt.inBar % 2) < 1e-6;
                if (p.chordOnStrong && strong)
                {
                    var ac = ChordInDegrees(scale, chordRootDegreeAt(rt.bar, rt.beat));
                    int best = ng, bd = 99;
                    for (int o = -2; o <= 2; o++)
                        foreach (int a in ac) { int cand = a + o * L; int d = Math.Abs(cand - ng); if (d < bd) { bd = d; best = cand; } }
                    if (bd <= 1) ng = best;
                }
                // cadencia al cerrar frase: última frase a la tónica, las demás a la quinta o la segunda
                if (p.cadence && rt.phraseEnd)
                {
                    bool last = rt.bar == bars - 1;
                    // MGP-MEL-OPEN-1: the last phrase aims at its ending (Home = the tonic); no draw
                    // is taken when last, so the other endings leave the random stream untouched.
                    int goal = last ? (p.ending == Ending.Open && scale is MelodyPalette own ? own.Third : EndGoal(p.ending, L, chordRootDegreeAt(rt.bar, rt.beat)))
                                    : (r.Next() < 0.6 ? FifthOf(scale) : 1);
                    int best = ng, bd = 99;
                    for (int o = -2; o <= 2; o++) { int cand = goal + o * L; int d = Math.Abs(cand - ng); if (d < bd) { bd = d; best = cand; } }
                    ng = best;
                }
                prevMove = ng - g; g = ng; kk++;
                double accent = Math.Abs(rt.inBar) < 1e-6 ? 1 : (Math.Abs(rt.inBar - 2) < 1e-6 ? 0.6 : 0.3);
                double v = 78 + 22 * accent
                         + p.crescendo * 18 * ((rt.bar % phraseBars) / (double)Math.Max(1, phraseBars - 1))
                         + (rt.phraseEnd ? 6 : 0)
                         + (r.Next() * 8 - 4);
                int vel = Math.Min(127, Math.Max(40, JsRound(v)));
                notes.Add(new Note { beat = rt.beat, dur = rt.dur, degree = g, velocity = vel, bar = rt.bar, phraseEnd = rt.phraseEnd });
            }

            // own salts: the "mel"/"rit" draws (and the JS parity) are untouched when these are 0
            if (p.holds > 0) notes = ApplyHolds(p, notes, seed);
            if (p.slides > 0) notes = ApplySlides(p, notes, seed, L);
            if (p.form != Form.Free) notes = ApplyForm(p, notes, bars, scale, chordRootDegreeAt);
            if (p.rise > 0) notes = ApplyRise(p, notes, bars, scale, chordRootDegreeAt);

            // firma de Ziggy: vecina superior rápida antes del cierre de cada frase
            // (la «caída» es de la voz y no se porta).
            if (p.signature)
            {
                var extra = new List<Note>();
                foreach (var n in notes)
                    if (n.phraseEnd && n.dur >= 1)
                        extra.Add(new Note { beat = n.beat - 0.25, dur = 0.25, degree = n.degree + 1, velocity = Math.Min(127, n.velocity + 6), bar = n.bar, signature = true });
                foreach (var e in extra)
                {
                    // D-MELFIG-12 (2026-11-14, fixed on both sides): the real previous note (never
                    // another signature) is trimmed exactly to the signature, so they never overlap.
                    int prev = -1;
                    for (int i = 0; i < notes.Count; i++) if (!notes[i].signature && notes[i].beat < e.beat) prev = i;
                    if (prev >= 0 && notes[prev].beat + notes[prev].dur > e.beat)
                    {
                        var pn = notes[prev]; pn.dur = e.beat - pn.beat; notes[prev] = pn;
                    }
                    notes.Add(e);
                }
                notes = notes.OrderBy(n => n.beat).ToList(); // stable, like Array.prototype.sort
            }
            if (p.modeColor) notes = ApplyMode(p, notes, seed, bars, scale, chordRootDegreeAt, chordPcsAt);
            if (p.blueNotes > 0) notes = ApplyBlues(p, notes, seed, scale, chordRootDegreeAt);
            if (chordPcsAt != null) notes = FitToChords(notes, scale, chordPcsAt);
            if (chordPcsAt != null) notes = ResolveEnds(notes, scale, chordPcsAt, p.climax || p.rise > 0, p.ending, chordRootDegreeAt);
            if (p.landHome && p.ending == Ending.Home && chordPcsAt != null)
                notes = LandHome(notes, bars, scale, chordRootDegreeAt, chordPcsAt);
            notes = ApplyLevers(p, notes, bars, scale, chordRootDegreeAt, chordPcsAt);
            if (p.runs <= 0) return notes;
            return p.runMix ? ApplyRunMix(p, notes, seed, scale, chordPcsAt) : ApplyRuns(p, notes, seed, scale);
        }

        // ------------------------------------------------------------- runs (SCAT-1)
        /// <summary>Beats a run takes before its phrase end.</summary>
        public const int RunBeats = 3;
        const int RunMinNotes = 4, RunMaxEntryLeap = 6, RunLowest = -3;

        /// <summary>
        /// MGP-MEL-RUNS-1. Ear page: research/2026-12-23-scat-pruebas (10 of 10 ✓); same notes as its
        /// <c>scat.js</c> (parity in …/paridad). The last pass: the phrase ends are final, and each run lands on
        /// one by scale step, replacing what sounded in the beats before it (signature included). The wanted
        /// shape is kept if it fits the register and enters within a seventh of the note before; if not, another
        /// one is tried. The voice breathes just before the run.
        /// </summary>
        static List<Note> ApplyRuns(Settings p, List<Note> notes, int seed, IReadOnlyList<int> scale)
        {
            var rng = RngOf(seed, "run");
            double g0 = rng.Next();
            var grid = p.runGrid != RunGrid.Any ? p.runGrid
                     : g0 < 0.5 ? RunGrid.Mixed : g0 < 0.75 ? RunGrid.Eighths : RunGrid.Triplets;
            double off = 0.5 + p.swing / 6;                               // the card's own swing
            double[] eighths = { 0, off }, triplets = { 0, 1 / 3.0, 2 / 3.0 };
            var ns = new List<Note>(notes);
            var ends = notes.Where(n => n.phraseEnd && !n.signature).ToList();
            int every = Math.Max(1, p.runEvery), done = 0;
            for (int i = 0; i < ends.Count; i++)
            {
                bool roll = rng.Next() < p.runs;                          // one draw per phrase end, always
                if (i % every != every - 1 || !roll) continue;
                // these endings already own the notes that lead into them
                if (i == ends.Count - 1 && (p.questionRise || p.ending == Ending.Door)) continue;
                var target = ends[i];
                double to = target.beat, from = Math.Max(Math.Floor(to) - RunBeats, to - RunBeats - 0.01);
                double floor = i > 0 ? ends[i - 1].beat + 0.5 : 0;        // never over the previous phrase end
                var at = new List<(double beat, bool triplet)>();
                for (double q = Math.Ceiling(from - 1e-6); q < to - 1e-6; q += 1)
                {
                    bool tri = grid == RunGrid.Triplets || (grid == RunGrid.Mixed && q + 1 >= to - 1e-6);
                    foreach (double x in tri ? triplets : eighths)
                        if (q + x < to - 0.2 && q + x >= floor - 1e-6) at.Add((q + x, tri));
                }
                int count = at.Count, half = (count + 1) / 2, goal = target.degree;
                if (count < RunMinNotes) continue;
                int highest = Math.Max(scale.Count + 5, goal + 2);
                // k = notes left to the target (count .. 1); shapes: 0 up, 1 down, 2 arch, 3 valley
                int Degree(int shape, int k)
                {
                    int bend = k <= half ? k : 2 * half - k;
                    return shape == 0 ? goal - k : shape == 1 ? goal + k : shape == 2 ? goal + bend : goal - bend;
                }
                bool Fits(int shape)
                {
                    for (int k = 1; k <= count; k++) { int d = Degree(shape, k); if (d > highest || d < RunLowest) return false; }
                    return true;
                }
                double start = at[0].beat;
                int before = ns.FindLastIndex(n => n.beat < start - 1e-6 && !n.signature);
                bool Close(int shape) => before < 0 || Math.Abs(Degree(shape, count) - ns[before].degree) <= RunMaxEntryLeap;
                int want = p.runShape == RunShape.Up ? 0 : p.runShape == RunShape.Down ? 1 : p.runShape == RunShape.Arch ? 2 : (i / every) % 2;
                int[] order = want == 0 ? new[] { 0, 3, 2, 1 } : want == 1 ? new[] { 1, 2, 3, 0 } : new[] { 2, 3, 1, 0 };
                int pick = Array.FindIndex(order, s => Fits(s) && Close(s));
                if (pick < 0) pick = Array.FindIndex(order, Fits);
                if (pick < 0) continue;
                int chosen = order[pick];

                ns.RemoveAll(n => n.beat >= start - 1e-6 && n.beat < to - 1e-6);
                int last = ns.FindLastIndex(n => n.beat < start);
                if (last >= 0 && ns[last].beat + ns[last].dur > start - 0.15)
                { var b = ns[last]; b.dur = Math.Max(0.2, start - 0.15 - b.beat); ns[last] = b; }
                int e = ns.FindIndex(n => n.phraseEnd && !n.signature && Math.Abs(n.beat - to) < 1e-6);
                if (e >= 0 && ns[e].slur) { var t = ns[e]; t.slur = false; ns[e] = t; }   // its head is gone
                for (int j = 0; j < count; j++)
                {
                    int k = count - j;
                    var (beat, tri) = at[j];
                    double next = j + 1 < count ? at[j + 1].beat : to;
                    bool offbeat = Math.Abs(beat % 1) > 0.01;
                    var n = new Note { beat = beat, dur = (next - beat) * 0.96, degree = Degree(chosen, k), bar = FloorDiv((int)Math.Floor(beat + 1e-9), BeatsPerBar),
                                       velocity = JsRound(82 + 20 * j / (double)count + (offbeat && !tri ? 6 : 0)) };
                    if (p.runApproach && k == 1)
                    {
                        int gap = Semis(scale, target) - Semis(scale, n);
                        if (Math.Abs(gap) == 2) n.alter = Math.Sign(gap);
                    }
                    ns.Add(n);
                }
                ns = ns.OrderBy(n => n.beat).ToList();
                done++;
            }
            return done > 0 ? ns : notes;
        }

        // ------------------------------------------------------------- run mix (UN-LOOP-1)
        static readonly double[] MixDensity = { -0.3, -0.15, 0, 0.2 }, MixRests = { 0, 0.15, 0.3 };
        static readonly RunPlace[] MixPlaces = { RunPlace.None, RunPlace.End, RunPlace.Open, RunPlace.Middle, RunPlace.Whole };
        static readonly double[] MixWeights = { 0.24, 0.24, 0.14, 0.3, 0.08 };
        const double MixAllWhole = 0.08;   // «a veces que haga un run totalmente durante toda la pista»

        static Settings MixRhythm(Settings p, int seed)
        {
            var r = RngOf(seed, "mix");
            p = p.Clone();
            p.density = Math.Min(0.85, Math.Max(0.2, p.density + MixDensity[(int)Math.Floor(r.Next() * MixDensity.Length)]));
            p.rests = MixRests[(int)Math.Floor(r.Next() * MixRests.Length)];
            int heat = HeatOf(p);
            if (heat > 0)
            {
                p.density = Math.Min(0.9, p.density + 0.08 * heat);
                p.rests *= 1 - heat / 4.0;
            }
            return p;
        }

        /// <summary>MGP-MEL-RUNS-2: the place of each phrase's run. Never the same twice in a row (but for the rare
        /// render that runs from end to end), and at least one run.</summary>
        public const int MaxHeat = 3;
        static int HeatOf(Settings p) => Math.Min(MaxHeat, Math.Max(0, p.heat));

        static RunPlace[] DrawPlaces(Mulberry32 r, int phrases, double chance, int heat = 0)
        {
            var places = new RunPlace[phrases];
            bool all = r.Next() < MixAllWhole + 0.06 * heat;
            var w = new double[MixPlaces.Length];
            for (int i = 0; i < phrases; i++)
            {
                for (int k = 0; k < w.Length; k++) w[k] = i > 0 && MixPlaces[k] == places[i - 1] ? 0
                        : MixPlaces[k] == RunPlace.None ? MixWeights[k] * (MaxHeat - heat) / MaxHeat          // heat: fewer phrases without a run…
                        : MixPlaces[k] == RunPlace.Whole ? MixWeights[k] + 0.12 * heat : MixWeights[k];       // …and more that run from end to end
                var place = Pick(r, MixPlaces, w);
                bool roll = r.Next() < chance;                            // always drawn
                places[i] = all ? RunPlace.Whole : roll ? place : RunPlace.None;
            }
            if (phrases > 0 && chance >= 1 && places.All(x => x == RunPlace.None)) places[phrases - 1] = RunPlace.Middle;
            return places;
        }

        static List<Note> ApplyRunMix(Settings p, List<Note> notes, int seed, IReadOnlyList<int> scale, Func<int, double, int[]> chordPcsAt)
        {
            var rng = RngOf(seed, "runmix");
            var ns = new List<Note>(notes);
            var ends = notes.Where(n => n.phraseEnd && !n.signature).ToList();
            int heat = HeatOf(p);
            var places = DrawPlaces(rng, ends.Count, p.runs, heat);
            for (int i = 0; i < ends.Count; i++)
            {
                double gridDraw = rng.Next(), lengthDraw = rng.Next(), targetDraw = rng.Next(), shapeDraw = rng.Next(), waveDraw = rng.Next();
                if (places[i] == RunPlace.None) continue;
                var grid = p.runGrid != RunGrid.Any ? p.runGrid
                         : gridDraw < 0.5 ? RunGrid.Mixed : gridDraw < 0.75 - 0.08 * heat ? RunGrid.Eighths : RunGrid.Triplets;
                double first = i > 0 ? (Math.Floor(ends[i - 1].beat / BeatsPerBar) + 1) * BeatsPerBar : 0;   // the phrase's first bar
                bool closing = i == ends.Count - 1 && (p.questionRise || p.ending == Ending.Door);         // that ending owns its lead-in
                var end = ends[i];
                var target = end;
                double beats = lengthDraw < 0.4 - 0.13 * heat ? 2 : RunBeats;
                bool wave = false;
                if (places[i] == RunPlace.Whole && !closing) { beats = Math.Max(RunBeats, Math.Floor(end.beat) - first); wave = beats > RunBeats; }
                else if (places[i] != RunPlace.End || closing)
                {
                    var inside = ns.Where(n => !n.signature && !n.slur && !n.phraseEnd && n.beat >= first + 2 - 1e-6 && n.beat < end.beat - 1 + 1e-6).ToList();
                    if (inside.Count == 0) { if (closing) continue; }
                    else if (places[i] == RunPlace.Open) { target = inside[targetDraw < 0.5 ? 0 : Math.Min(1, inside.Count - 1)]; beats = Math.Min(4, Math.Max(2, Math.Floor(target.beat) - first - (lengthDraw < 0.5 ? 1 : 0))); }
                    else target = inside[(int)Math.Floor(targetDraw * inside.Count)];
                }
                double floor = i > 0 ? ends[i - 1].beat + (wave ? 1 : 0.5) : 0;
                LayRun(p, ns, target, beats, floor, grid, (int)Math.Floor(shapeDraw * 3), wave ? 3 + (int)Math.Floor(waveDraw * 4) : 0, scale, chordPcsAt);
            }
            return ns;
        }

        /// <summary>One run of the mix, by scale step into <paramref name="target"/>. Same voice as
        /// <see cref="ApplyRuns"/>; <paramref name="wave"/> &gt; 0 turns every that many notes, so a long one stays in the
        /// register. Over a chromatic chord its notes are fitted to it, like the rest of the melody.</summary>
        static readonly double[] Sixteenths = { 0, 0.25, 0.5, 0.75 };

        static void LayRun(Settings p, List<Note> ns, Note target, double beats, double floor, RunGrid grid, int want, int wave,
                           IReadOnlyList<int> scale, Func<int, double, int[]> chordPcsAt)
        {
            double off = 0.5 + p.swing / 6;
            double[] eighths = { 0, off }, triplets = { 0, 1 / 3.0, 2 / 3.0 };
            double to = target.beat, from = Math.Max(0, Math.Floor(to + 1e-9) - beats);
            var at = new List<(double beat, bool triplet)>();
            int heat = HeatOf(p), fast = Math.Max(0, heat - 1);   // heat 2: the last beat goes faster; heat 3: the last two
            for (double q = from; q < to - 1e-6; q += 1)
            {
                bool hot = q + fast >= to - 1e-6;
                bool tri = hot || grid == RunGrid.Triplets || (grid == RunGrid.Mixed && q + 1 >= to - 1e-6);
                foreach (double x in hot && p.heatSixteenths ? Sixteenths : tri ? triplets : eighths)
                    if (q + x < to - 0.2 && q + x >= floor - 1e-6) at.Add((q + x, tri));
            }
            int count = at.Count, half = (count + 1) / 2, goal = target.degree, highest = Math.Max(scale.Count + 5, goal + 2);
            if (count < RunMinNotes) return;
            // shapes: 0 up, 1 down, 2 arch, 3 valley; with a wave, 0-1 = below and 2-3 = above the target
            int Degree(int shape, int k)
            {
                if (wave > 0) { int m = k % (2 * wave), tri = m <= wave ? m : 2 * wave - m; return shape < 2 ? goal - tri : goal + tri; }
                int bend = k <= half ? k : 2 * half - k;
                return shape == 0 ? goal - k : shape == 1 ? goal + k : shape == 2 ? goal + bend : goal - bend;
            }
            bool Fits(int shape) => Enumerable.Range(1, count).All(k => Degree(shape, k) <= highest && Degree(shape, k) >= RunLowest);
            if (heat > 0 && wave == 0 && !Enumerable.Range(0, 4).Any(Fits)) wave = 4;   // more notes than the register holds in a line: it waves
            double start = at[0].beat;
            int before = ns.FindLastIndex(n => n.beat < start - 1e-6 && !n.signature);
            bool Close(int shape) => before < 0 || Math.Abs(Degree(shape, count) - ns[before].degree) <= RunMaxEntryLeap;
            int[] order = want == 0 ? new[] { 0, 3, 2, 1 } : want == 1 ? new[] { 1, 2, 3, 0 } : new[] { 2, 3, 1, 0 };
            int pick = Array.FindIndex(order, s => Fits(s) && Close(s));
            if (pick < 0) pick = Array.FindIndex(order, Fits);
            if (pick < 0) return;

            ns.RemoveAll(n => n.beat >= start - 1e-6 && n.beat < to - 1e-6);
            int last = ns.FindLastIndex(n => n.beat < start);
            if (last >= 0 && ns[last].beat + ns[last].dur > start - 0.15)
            { var b = ns[last]; b.dur = Math.Max(0.1, start - 0.15 - b.beat); ns[last] = b; }
            int e = ns.FindIndex(n => !n.signature && Math.Abs(n.beat - to) < 1e-6);
            if (e >= 0 && ns[e].slur) { var t = ns[e]; t.slur = false; ns[e] = t; }
            var run = new List<Note>(count);
            for (int j = 0; j < count; j++)
            {
                int k = count - j;
                var (beat, tri) = at[j];
                double next = j + 1 < count ? at[j + 1].beat : to;
                bool offbeat = Math.Abs(beat % 1) > 0.01;
                run.Add(new Note { beat = beat, dur = (next - beat) * 0.96, degree = Degree(order[pick], k), bar = FloorDiv((int)Math.Floor(beat + 1e-9), BeatsPerBar),
                                   velocity = JsRound(82 + 20 * j / (double)count + (offbeat && !tri ? 6 : 0)) });
            }
            if (chordPcsAt != null) run = FitToChords(run, scale, chordPcsAt);
            if (p.runApproach)
            {
                var n = run[count - 1]; int gap = Semis(scale, target) - Semis(scale, n);
                if (Math.Abs(gap) == 2) { n.alter += Math.Sign(gap); run[count - 1] = n; }
            }
            ns.AddRange(run);
            var sorted = ns.OrderBy(n => n.beat).ToList();
            ns.Clear(); ns.AddRange(sorted);
        }

        // ------------------------------------------------------------- land home (JAZZ-ESTILOS-1b)
        /// <summary>True when <see cref="Settings.fitLength"/> changes a part of this length (then the singer also
        /// keeps its own turns: no <c>turnsWithBass</c>). The riff figure has its own bars.</summary>
        public static bool Refits(Settings p, int bars) =>
            p != null && p.fitLength && p.figure != Figure.Riff && bars >= 6 && (bars == 12 || (bars % 4 != 0 && bars % 2 == 0));

        static Settings Refit(Settings p, int bars)
        {
            p = p.Clone();
            p.landHome = true; p.climax = false; p.rise = 0;
            if (bars == 12)
            {
                p.form = Form.AAB; p.motifBars = 4; p.phraseBars = 4; p.bluesMinor = true;
                if (p.callBeats <= 0) p.callBeats = 10;
            }
            else { p.form = Form.Free; p.phraseBars = bars / 2; }
            return p;
        }

        /// <summary>How far back from the end the last I chord may start, in beats.</summary>
        public const double LandHomeReach = 8;

        /// <summary>
        /// A blues or a standard ends on a turnaround (… I VI7 | ii V7), so the last chord does not hold
        /// the tonic and <see cref="ResolveEnds"/> cannot go home. The singer lands on the I before it.
        /// Finds the last stretch of I chord (root and tonic) that begins within
        /// <see cref="LandHomeReach"/> beats of the end; its first note (or, with none, the last one before it,
        /// moved there) becomes the tonic nearest to the line, held up to a bar inside the stretch; the note before
        /// it comes in by step and everything after it is dropped. No such chord = the same notes.
        /// </summary>
        static List<Note> LandHome(List<Note> notes, int bars, IReadOnlyList<int> scale,
                                   Func<int, double, int> chordRootDegreeAt, Func<int, double, int[]> chordPcsAt)
        {
            int L = scale.Count;
            double end = bars * (double)BeatsPerBar;
            bool Home(double beat)
            {
                int bar = (int)Math.Floor(beat / BeatsPerBar + 1e-9);
                if (((chordRootDegreeAt(bar, beat) % L) + L) % L != 0) return false;
                var pcs = chordPcsAt(bar, beat);
                if (scale is MelodyPalette && (pcs == null || pcs.Length == 0 || pcs[0] != 0)) return false;   // there, degree 0 may stand for vi
                return pcs != null && pcs.Any(c => ((c % 12) + 12) % 12 == 0);
            }
            double to = end;
            while (to > end - LandHomeReach + 1e-9 && !Home(to - 0.5)) to -= 0.5;
            if (to <= end - LandHomeReach + 1e-9) return notes;
            double from = to;
            while (from > 0 && from > end - LandHomeReach + 1e-9 && Home(from - 0.5)) from -= 0.5;

            var kept = notes.Where(n => n.beat < to - 1e-6 && !(n.signature && n.beat >= from - 0.5)).ToList();
            int li = kept.FindIndex(n => n.beat >= from - 1e-6);
            if (li < 0) li = kept.Count - 1;
            if (li < 1) return notes;
            var last = kept[li];
            kept.RemoveRange(li + 1, kept.Count - li - 1);
            if (last.beat < from) { last.beat = from; last.bar = (int)Math.Floor(from / BeatsPerBar + 1e-9); }
            var pen = kept[li - 1];
            int tonic = Nearest(0, pen.degree, L);
            last.degree = tonic; last.alter = 0; last.blue = false; last.slur = false; last.mode = false;
            last.phraseEnd = true;
            last.dur = Math.Min(BeatsPerBar, to - last.beat);
            pen.degree = pen.degree < tonic ? tonic - 1 : tonic + 1;
            pen.alter = 0; pen.blue = false; pen.mode = false; pen.phraseEnd = false;
            pen.dur = Math.Min(pen.dur, last.beat - pen.beat);
            kept[li - 1] = pen; kept[li] = last;
            return kept;
        }

        static bool HasOpenEnding(Settings p) =>
            p.ending != Ending.Home || p.restless || p.avoidTonic || p.questionRise || p.anticipate || p.cutEnd;

        // ------------------------------------------------------------- no llegar (OPEN-2)
        static int ScalePc(IReadOnlyList<int> scale, int i) => ((scale[((i % scale.Count) + scale.Count) % scale.Count] % 12) + 12) % 12;

        /// <summary>Writes semitone <paramref name="t"/> as degree + alter, searching wide (the levers
        /// can move a note further than <see cref="SetSemis"/>'s ±3 degrees).</summary>
        static void SetSemisWide(IReadOnlyList<int> scale, ref Note n, int t)
        {
            int best = n.degree, bd = int.MaxValue;
            int L = Math.Max(1, scale.Count), around = FloorDiv(t, 12) * L;   // the octave of t, in degrees
            for (int d = around - L - 2; d <= around + 2 * L + 2; d++)
            {
                int diff = Math.Abs(t - DegreeToMidi(scale, 0, d));
                if (diff < bd || (diff == bd && Math.Abs(d - n.degree) < Math.Abs(best - n.degree))) { bd = diff; best = d; }
            }
            n.degree = best; n.alter = t - DegreeToMidi(scale, 0, best);
        }

        /// <summary>The semitone nearest to <paramref name="from"/> whose pitch class is in <paramref name="pcs"/>.</summary>
        static int NearestPc(int from, IEnumerable<int> pcs, bool preferUp = true)
        {
            var set = new HashSet<int>(pcs.Select(c => ((c % 12) + 12) % 12));
            int best = from, bd = int.MaxValue;
            for (int c = from - 12; c <= from + 12; c++)
                if (set.Contains(((c % 12) + 12) % 12))
                {
                    int d = Math.Abs(c - from);
                    if (d < bd || (d == bd && (preferUp ? c > best : c < best))) { bd = d; best = c; }
                }
            return bd == int.MaxValue ? from : best;
        }

        /// <summary>
        /// MGP-MEL-OPEN-2: the ronda-2 levers, ported from the prototypes (research/2026-12-06-no-llegar,
        /// ronda2/Ronda2.cs) and applied after the ending. Order: restless, avoidTonic, questionRise,
        /// anticipate, cutEnd. Each signature (the upper neighbour before a phrase end) follows its end.
        /// </summary>
        static List<Note> ApplyLevers(Settings p, List<Note> notes, int bars, IReadOnlyList<int> scale,
                                      Func<int, double, int> chordRootDegreeAt, Func<int, double, int[]> chordPcsAt)
        {
            if (!(p.restless || p.avoidTonic || p.questionRise || p.anticipate || p.cutEnd || p.ending == Ending.Door) || notes.Count == 0) return notes;
            int L = scale.Count;
            var scalePcs = Enumerable.Range(0, L).Select(i => ScalePc(scale, i)).ToArray();
            int lastBar = bars - 1;
            double endBeat = bars * (double)BeatsPerBar;
            int[] PcsAt(Note n) => chordPcsAt?.Invoke(n.bar, n.beat)
                ?? ChordInDegrees(scale, chordRootDegreeAt(n.bar, n.beat)).Select(a => ScalePc(scale, a)).ToArray();
            int LastReal() { for (int i = notes.Count - 1; i >= 0; i--) if (!notes[i].signature) return i; return -1; }

            if (p.ending == Ending.Door && !p.questionRise)
            {
                // En la puerta: the note before the last falls into it from two steps above (Re → Si)
                notes = notes.Where(n => !(n.signature && n.bar == lastBar)).ToList();
                int li = LastReal(), pi = -1;
                for (int i = li - 1; i >= 0; i--) if (!notes[i].signature) { pi = i; break; }
                if (li >= 0 && pi >= 0)
                {
                    var prev = notes[pi]; prev.degree = notes[li].degree + 2; prev.alter = 0; prev.blue = false; prev.slur = false; notes[pi] = prev;
                }
            }

            if (p.restless)
            {
                int li = LastReal();
                for (int i = 0; i < notes.Count; i++)
                {
                    var n = notes[i];
                    if (!n.phraseEnd || n.signature || i == li) continue;
                    var chord = PcsAt(n);
                    var outside = scalePcs.Where(c => !chord.Contains(c)).ToArray();
                    if (outside.Length == 0) continue;
                    SetSemisWide(scale, ref n, NearestPc(Semis(scale, n), outside)); n.blue = false; notes[i] = n;
                }
            }
            if (p.avoidTonic)
            {
                int seventh = ScalePc(scale, L - 1), second = ScalePc(scale, 1);
                for (int i = 0; i < notes.Count; i++)
                {
                    var n = notes[i];
                    if (n.signature) continue;
                    int s = Semis(scale, n);
                    if (((s % 12) + 12) % 12 != 0) continue;
                    SetSemisWide(scale, ref n, NearestPc(s, new[] { seventh, second })); n.blue = false; notes[i] = n;
                }
            }
            // signatures follow their (maybe moved) phrase end: one scale step above it
            for (int i = 0; i < notes.Count && (p.restless || p.avoidTonic); i++)
            {
                if (!notes[i].signature) continue;
                int j = -1; for (int k = i + 1; k < notes.Count; k++) if (!notes[k].signature) { j = k; break; }
                if (j < 0) continue;
                var sg = notes[i]; sg.degree = notes[j].degree + 1; sg.alter = 0; notes[i] = sg;
            }
            if (p.questionRise || p.anticipate)
            {
                // the closing gesture replaces the last bar's signature
                notes = notes.Where(n => !(n.signature && n.bar == lastBar)).ToList();
            }
            if (p.questionRise)
            {
                var idx = Enumerable.Range(0, notes.Count).Where(i => !notes[i].signature).ToList();
                if (idx.Count >= 3)
                {
                    int a = idx[idx.Count - 3], b = idx[idx.Count - 2], c = idx[idx.Count - 1];
                    var last = notes[c];
                    int targetPc = ((Semis(scale, last) % 12) + 12) % 12;
                    int floor = Math.Max(Semis(scale, notes[a]), Semis(scale, notes[b])) + 1;
                    int t = floor; while (((t % 12) + 12) % 12 != targetPc) t++;
                    SetSemisWide(scale, ref last, t); notes[c] = last;
                    var nb = notes[b]; nb.degree = notes[c].degree - 1; nb.alter = 0; nb.blue = false; nb.slur = false; notes[b] = nb;
                    var na = notes[a]; na.degree = notes[c].degree - 2; na.alter = 0; na.blue = false; na.slur = false; notes[a] = na;
                }
            }
            if (p.anticipate)
            {
                double at = endBeat - 0.5;
                int li = LastReal();
                if (li >= 0)
                {
                    var last = notes[li];
                    int nextRootPc = ScalePc(scale, chordRootDegreeAt(0, 0));
                    int t = NearestPc(Semis(scale, last), new[] { nextRootPc });
                    if (last.beat >= at) { last.beat = at; last.dur = 0.5; SetSemisWide(scale, ref last, t); last.phraseEnd = true; notes[li] = last; }
                    else
                    {
                        last.dur = Math.Max(0.25, at - last.beat); last.phraseEnd = false; notes[li] = last;
                        var push = new Note { beat = at, dur = 0.5, degree = last.degree, velocity = Math.Min(127, last.velocity + 8), bar = lastBar, phraseEnd = true };
                        SetSemisWide(scale, ref push, t);
                        notes.Add(push);
                    }
                    notes = notes.OrderBy(n => n.beat).ToList();
                }
            }
            if (p.cutEnd)
            {
                double silence = lastBar * (double)BeatsPerBar + 2;
                var kept = notes.Where(n => n.beat < silence).ToList();
                if (kept.Count > 0)
                {
                    int li = -1; for (int i = kept.Count - 1; i >= 0; i--) if (!kept[i].signature) { li = i; break; }
                    if (li >= 0)
                    {
                        var n = kept[li]; n.dur = Math.Min(n.dur, Math.Max(0.25, Math.Min(0.5, silence - n.beat)));
                        n.velocity = Math.Min(127, n.velocity + 12); n.phraseEnd = true; kept[li] = n;
                    }
                    kept = kept.Where((n, i) => !(n.signature && i > li)).ToList();
                    notes = kept;
                }
            }
            return notes;
        }

        /// <summary>MGP-MEL-OPEN-1: the scale degree the last phrase's cadence aims at.</summary>
        static int EndGoal(Ending e, int L, int chordRootDegree)
        {
            switch (e)
            {
                case Ending.Open: return Math.Min(2, L - 1);                    // the 3rd of the key
                case Ending.ChordRoot: return ((chordRootDegree % L) + L) % L;  // the chord's own root
                case Ending.Hanging: return Math.Min(1, L - 1);                 // the 2nd
                case Ending.Door: return -1;                                    // the 7th, just below home
                default: return 0;                                              // home
            }
        }

        // ------------------------------------------------------------- holds and slides (D15)
        static bool Strong(double beat) => Math.Abs(((beat % 2) + 2) % 2) < 1e-6;

        static bool Roll(int seed, string salt, double key, double chance) =>
            chance > 0 && RngOf(seed ^ Fnv1a(key.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)), salt).Next() < chance;

        static List<Note> ApplyHolds(Settings p, List<Note> notes, int seed)
        {
            var output = new List<Note>(notes.Count);
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (!n.phraseEnd && Strong(n.beat) && Roll(seed, "hold", n.beat, p.holds))
                {
                    double until = Math.Floor(n.beat / 2 + 1e-9) * 2 + 2;     // the next strong beat
                    int j = i + 1;
                    while (j < notes.Count && notes[j].beat < until - 1e-9 && !notes[j].phraseEnd) j++;
                    if (j > i + 1)
                    {
                        n.dur = (j < notes.Count ? Math.Min(until, notes[j].beat) : until) - n.beat;
                        output.Add(n); i = j - 1; continue;
                    }
                }
                output.Add(n);
            }
            return output;
        }

        static List<Note> ApplySlides(Settings p, List<Note> notes, int seed, int L)
        {
            var output = new List<Note>(notes.Count + 8);
            foreach (var n in notes)
            {
                if (n.dur >= 1.5 - 1e-9 && !n.phraseEnd && Roll(seed, "slide", n.beat, p.slides))
                {
                    // sustain, then climb two steps in the last beat, slurred (one syllable)
                    var head = n; head.dur = n.dur - 1; output.Add(head);
                    for (int k = 1; k <= 2; k++)
                        output.Add(new Note { beat = n.beat + n.dur - 1 + (k - 1) * 0.5, dur = 0.5, degree = n.degree + k,
                                              velocity = n.velocity, bar = n.bar, slur = true });
                    continue;
                }
                output.Add(n);
            }
            return output;
        }

        // ------------------------------------------------------------- the mode's interval
        /// <summary>The degree of the note that tells the mode from its neighbour scale, and the step
        /// to the tonic-triad tone beside it. False for every scale but the four church modes below.</summary>
        static bool ModeNote(IReadOnlyList<int> scale, out int degree, out int step)
        {
            degree = step = 0;
            bool Is(params int[] m) => scale.SequenceEqual(m);
            if (Is(0, 2, 3, 5, 7, 9, 10)) { degree = 5; step = -1; return true; }     // dorian 6–5
            if (Is(0, 1, 3, 5, 7, 8, 10)) { degree = 1; step = -1; return true; }     // phrygian b2–1
            if (Is(0, 2, 4, 6, 7, 9, 11)) { degree = 3; step = 1; return true; }      // lydian #4–5
            if (Is(0, 2, 4, 5, 7, 9, 10)) { degree = 6; step = 1; return true; }      // mixolydian b7–1
            return false;
        }

        /// <summary>
        /// MGP-MEL-MODO-1. Ear page: research/2026-12-18-mel-modo-pruebas (20 ✓, 2 ~). The unit is the
        /// INTERVAL: the mode's note on a strong beat with its neighbour right before or after it,
        /// one pair per <c>modeEvery</c> bars where the line already passes close (a window with no
        /// place within reach stays as it was). With <c>modeClose</c> the phrase ends go through the
        /// pair too. With a form, the place is chosen once, in the motif, and every repeat of the
        /// motif gets it; the question and the answer keep their ends, and the climax its run.
        /// The part's first note stays (it sets home). Over a chord other than the tonic the note
        /// is used only if it does not clash by a semitone, and never over a chromatic chord.
        /// Resolve without hold over Free = modo.js, the version heard (parity in …/paridad).
        /// </summary>
        static List<Note> ApplyMode(Settings p, List<Note> notes, int seed, int bars, IReadOnlyList<int> scale,
                                    Func<int, double, int> chordRootDegreeAt, Func<int, double, int[]> chordPcsAt)
        {
            if (notes.Count < 3 || !ModeNote(scale, out int c, out int step)) return notes;
            const int L = 7;
            int Mod(int a, int b) => ((a % b) + b) % b;
            int notePc = ScalePc(scale, c), sidePc = ScalePc(scale, c + step);
            var scalePcs = new HashSet<int>(Enumerable.Range(0, L).Select(i => ScalePc(scale, i)));
            int[] Pcs(int bar, double beat)
            {
                var real = chordPcsAt?.Invoke(bar, beat);
                return real != null && real.Length > 0
                    ? real.Select(x => Mod(x, 12)).ToArray()
                    : ChordInDegrees(scale, chordRootDegreeAt(bar, beat)).Select(a => ScalePc(scale, a)).ToArray();
            }
            bool Ok(Note n)
            {
                var pcs = Pcs(n.bar, n.beat);
                if (pcs.Any(x => !scalePcs.Contains(x))) return false;
                return Mod(chordRootDegreeAt(n.bar, n.beat), L) == 0 || pcs.Contains(notePc)
                    || !pcs.Any(x => PcDist(x, notePc) == 1);
            }
            bool HoldsSide(Note n) { var pcs = Pcs(n.bar, n.beat); return pcs.Contains(sidePc) && pcs.All(scalePcs.Contains); }   // the later passes leave it there

            // phrygian leans on the interval even when the chords tell it (V ✓); the others, by chance (U ~)
            if (c != 1 && p.modeChance < 1)
            {
                bool told = false;
                for (int b = 0; b < bars && !told; b++)
                    for (int q = 0; q < BeatsPerBar && !told; q++)
                        told = Pcs(b, b * BeatsPerBar + q).Contains(notePc);
                if (told && !(RngOf(seed, "mode").Next() < p.modeChance)) return notes;
            }

            var N = notes.ToArray();
            var used = new bool[N.Length];
            var gone = new bool[N.Length];
            int Next(int i) { for (int j = i + 1; j < N.Length; j++) if (!N[j].signature && !gone[j]) return j; return -1; }
            int Prev(int i) { for (int j = i - 1; j >= 0; j--) if (!N[j].signature && !gone[j]) return j; return -1; }
            bool Free(int i) => i >= 0 && !N[i].signature && !N[i].phraseEnd && !N[i].slur && !used[i] && !gone[i];
            // a slurred tail belongs to its head: neither may move alone
            bool Tied(int i) => i + 1 < N.Length && N[i + 1].slur;
            void Put(int i, int degree, bool isMode)
            { N[i].degree = degree; N[i].alter = 0; N[i].blue = false; N[i].mode = isMode; used[i] = true; }

            bool form = p.form != Form.Free;
            bool keepsLast = p.rise > 0 || (form && p.climax) || HasOpenEnding(p);
            var ends = Enumerable.Range(0, N.Length).Where(i => N[i].phraseEnd && !N[i].signature).ToList();
            for (int q = 0; q < ends.Count; q++)
            {
                int e = ends[q], p1 = Prev(e), p2 = p1 < 0 ? -1 : Prev(p1);
                bool last = q == ends.Count - 1;
                if (last && keepsLast)
                {
                    foreach (int i in new[] { p1, p2 }) if (i >= 0) used[i] = true;    // the climax, the rise or the open ending
                    continue;
                }
                if (p1 < 0) continue;
                if (form)
                {
                    // the question and the answer keep their note; only the way in changes
                    if (p.modeClose && Mod(N[e].degree, L) == Mod(c + step, L) && HoldsSide(N[e]) && Ok(N[p1]) && !N[p1].slur) Put(p1, N[e].degree - step, true);
                    used[p1] = true;
                    continue;
                }
                if (!p.modeClose || N[p1].slur) continue;
                if (last && Mod(c + step, L) != 0)                      // dorian 6–5–1, lydian #4–5–1
                {
                    if (p2 < 0 || !Ok(N[p2]) || N[p2].slur) continue;
                    int g = Nearest(c, N[p1].degree, L);
                    Put(p2, g, true); Put(p1, g + step, false);
                    N[e].degree = Nearest(0, g + step, L);
                }
                else
                {
                    if (!Ok(N[p1]) || !HoldsSide(N[e])) continue;
                    int g = Nearest(c, N[p1].degree, L);
                    Put(p1, g, true);
                    N[e].degree = g + step;
                }
                N[e].alter = 0; N[e].blue = false; used[e] = true;
                for (int f = 0; f < N.Length; f++)
                    if (N[f].signature && N[f].beat < N[e].beat && N[f].beat > N[e].beat - 0.5) N[f].degree = N[e].degree + 1;
            }

            if (p.modeEvery > 0)
            {
                int Jump(int x) => Math.Max(0, Math.Abs(x) - 4);       // what exceeds a fifth
                // cost of turning note i into the mode's note, with its neighbour after (resolve) or before
                int Cost(int i, bool resolve)
                {
                    if (!Free(i) || N[i].beat < 1e-6 || Tied(i) || !Strong(N[i].beat) || !Ok(N[i])) return 99;
                    int g = Nearest(c, N[i].degree, L), j = Next(i), k = Prev(i);
                    if (j < 0) return 99;
                    if (resolve)
                    {
                        if (!Free(j) || Tied(j) || !HoldsSide(N[j])) return 99;
                        int z = Next(j);
                        return Math.Abs(g - N[i].degree) + (k < 0 ? 0 : Jump(g - N[k].degree)) + (z < 0 ? 0 : Jump(N[z].degree - (g + step)));
                    }
                    if (k < 0 || Tied(k) || !HoldsSide(N[k])) return 99;
                    if (N[k].degree != g + step && (!Free(k) || N[k].beat < 1e-6)) return 99;
                    int y = Prev(k);
                    return 1 + Math.Abs(g - N[i].degree) + (y < 0 ? 0 : Jump(g + step - N[y].degree)) + Jump(N[j].degree - g);
                }
                void Pair(int i, bool resolve)
                {
                    int g = Nearest(c, N[i].degree, L), j = Next(i), k = Prev(i);
                    Put(i, g, true);
                    N[i].velocity = Math.Min(127, N[i].velocity + 6);
                    if (!resolve) { if (N[k].degree != g + step) Put(k, g + step, false); else used[k] = true; }
                    bool swallow = false;
                    if (p.modeHold && Free(j) && !Tied(j) && N[j].bar == N[i].bar && N[j].beat + N[j].dur - N[i].beat <= 2 + 1e-9)
                    {
                        if (!resolve) swallow = true;
                        else
                        {
                            int j2 = Next(j), z = j2 < 0 ? -1 : Next(j2);
                            swallow = Free(j2) && !Tied(j2) && HoldsSide(N[j2]) && N[j2].beat - N[j].beat - N[j].dur < 0.5 + 1e-9
                                && (z < 0 || Jump(N[z].degree - (g + step)) == 0);
                            if (swallow) { N[i].dur = N[j].beat + N[j].dur - N[i].beat; gone[j] = true; Put(j2, g + step, false); return; }
                        }
                    }
                    if (swallow) { N[i].dur = N[j].beat + N[j].dur - N[i].beat; gone[j] = true; }
                    if (resolve) Put(j, g + step, false);
                }
                (int i, bool resolve) Best(double from, double to)
                {
                    int best = -1, bd = 99; bool way = true;
                    for (int i = 0; i < N.Length; i++)
                    {
                        if (N[i].bar * BeatsPerBar < from || N[i].bar * BeatsPerBar >= to) continue;
                        if (p.modePair != ModePair.Approach) { int d = Cost(i, true); if (d < bd) { bd = d; best = i; way = true; } }
                        if (p.modePair != ModePair.Resolve) { int d = Cost(i, false); if (d < bd) { bd = d; best = i; way = false; } }
                    }
                    return bd > 3 ? (-1, true) : (best, way);
                }

                if (!form)
                    for (int w = 0; w < bars; w += p.modeEvery)
                    {
                        var (i, way) = Best(w * BeatsPerBar, (w + p.modeEvery) * BeatsPerBar);
                        if (i >= 0) Pair(i, way);
                    }
                else
                {
                    int mb = Math.Max(1, p.motifBars), group = p.form == Form.AAB ? 3 : 2;
                    int skip = Math.Max(1, (p.modeEvery + mb - 1) / mb);     // a pair every N bars, in motifs
                    for (int w = 0; w < mb; w += p.modeEvery)
                    {
                        var (i, way) = Best(w * BeatsPerBar, Math.Min(mb, w + p.modeEvery) * BeatsPerBar);
                        if (i < 0) continue;
                        double at = N[i].beat;
                        Pair(i, way);
                        for (int blk = skip; blk * mb < bars; blk += skip)
                        {
                            if (p.form == Form.AAB && blk % group == 2) continue;      // the answer is another line
                            double there = at + blk * mb * BeatsPerBar;
                            int k = Array.FindIndex(N, x => !x.signature && Math.Abs(x.beat - there) < 1e-6);
                            if (k >= 0 && Cost(k, way) < 99) Pair(k, way);
                        }
                    }
                    if (p.form == Form.AAB)
                        for (int blk = 2; blk * mb < bars; blk += group)
                        {
                            var (i, way) = Best(blk * mb * BeatsPerBar, (blk + 1) * mb * BeatsPerBar);
                            if (i >= 0) Pair(i, way);
                        }
                }
            }
            return N.Where((n, i) => !gone[i]).ToList();
        }

        // ------------------------------------------------------------- blues (D13)
        /// <summary>Music Lab (progression-blues-menor §3a; Goodbye Pork Pie Hat §2; Thrill §2, §7;
        /// SIBLY §7): the b3 against the chord's 3rd «es el sonido del blues», bent toward it;
        /// the b7 (mixolydian / blues scale) except over V7, where the line aims for the leading
        /// tone; the b5 as an expressive passing note. Decisions are keyed by the beat inside the
        /// motif, so a repeated motif repeats its blue notes too.</summary>
        static List<Note> ApplyBlues(Settings p, List<Note> notes, int seed, IReadOnlyList<int> scale,
                                     Func<int, double, int> chordRootDegreeAt)
        {
            bool minor = p.bluesMinor && scale.Count == 7 && scale[2] == 3 && scale[3] == 5 && scale[4] == 7;
            if (scale.Count != 7 || (scale[2] != 4 && !minor)) return notes;       // a major-type third: where blues bites
            const int L = 7;
            double span = Math.Max(1, p.motifBars) * BeatsPerBar;
            double Key(double beat) => p.form == Form.Free ? beat : beat % span;
            var output = new List<Note>(notes.Count + 8);
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (n.mode) { output.Add(n); continue; }              // MGP-MEL-MODO-1
                int k = ((n.degree % L) + L) % L;
                int chordRoot = ((chordRootDegreeAt(n.bar, n.beat) % L) + L) % L;
                // blue third: a short b3 slurred into the 3rd (the bend from below)
                if (!minor && k == 2 && n.alter == 0 && n.dur >= 0.5 && !n.signature && !n.slur && Roll(seed, "blue3", Key(n.beat), p.blueNotes))
                {
                    double g = Math.Min(0.25, n.dur / 3);
                    output.Add(new Note { beat = n.beat, dur = g, degree = n.degree, alter = -1, blue = true,
                                          velocity = n.velocity, bar = n.bar });
                    n.beat += g; n.dur -= g; n.slur = true;
                    output.Add(n); continue;
                }
                // b7 instead of the leading tone, unless the chord is V (aim for the leading tone there)
                // (only a major 7th: in mixolydian the 7th is already the b7 and used to become the 6th)
                if (!minor && scale[6] == 11 && n.alter == 0 && k == 6 && chordRoot != 4 && Roll(seed, "blue7", Key(n.beat), p.blueNotes))
                { n.alter = -1; n.blue = true; output.Add(n); continue; }
                // b5 between the 4th and the 5th, off the strong beats
                if (k == 3 && n.alter == 0 && !Strong(n.beat) && i + 1 < notes.Count
                    && ((notes[i + 1].degree % L) + L) % L == 4 && Roll(seed, "blue5", Key(n.beat), p.blueNotes))
                { n.alter = +1; n.blue = true; output.Add(n); continue; }
                output.Add(n);
            }
            return output;
        }

        // ------------------------------------------------------------- chord fit (D14)
        static int Semis(IReadOnlyList<int> scale, Note n) => DegreeToMidi(scale, 0, n.degree) + n.alter;

        /// <summary>Writes the semitone <paramref name="t"/> (from the tonic) as degree + alter,
        /// the degree whose pitch is closest (the lower one on a tie).</summary>
        static void SetSemis(IReadOnlyList<int> scale, ref Note n, int t)
        {
            int best = n.degree, bd = int.MaxValue;
            for (int d = n.degree - 3; d <= n.degree + 3; d++)
            {
                int diff = Math.Abs(t - DegreeToMidi(scale, 0, d));
                if (diff < bd) { bd = diff; best = d; }
            }
            n.degree = best; n.alter = t - DegreeToMidi(scale, 0, best);
        }

        static int PcDist(int a, int b) { int d = ((a - b) % 12 + 12) % 12; return Math.Min(d, 12 - d); }

        /// <summary>MGP-MEL-CHORDFIT-1. Only chords with a tone outside the scale are touched
        /// (diatonic chords keep the workshop's rules and parity). Over such a chord: a note a
        /// semitone from one of its tones moves to its nearest tone; a strong-beat note goes to
        /// the colour tone (the borrowed one) when it is within a major third, else to the
        /// nearest chord tone. Deliberate blue notes keep their bite.</summary>
        static List<Note> FitToChords(List<Note> notes, IReadOnlyList<int> scale, Func<int, double, int[]> chordPcsAt)
        {
            var inScale = new HashSet<int>((scale is MelodyPalette own ? own.Mode : scale).Select(x => ((x % 12) + 12) % 12));
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (n.blue) continue;
                var pcs = chordPcsAt(n.bar, n.beat);
                if (pcs == null || pcs.Length == 0) continue;
                var colour = pcs.Where(c => !inScale.Contains(((c % 12) + 12) % 12)).ToArray();
                if (colour.Length == 0) continue;
                int s = Semis(scale, n), pc = ((s % 12) + 12) % 12;
                bool clash = pcs.Any(c => PcDist(c, pc) == 1);
                bool strong = Strong(n.beat) && !n.signature && !n.slur && !n.phraseEnd;
                bool downbeat = strong && Math.Abs(((n.beat % BeatsPerBar) + BeatsPerBar) % BeatsPerBar) < 1e-6;
                int[] pool = null;
                if (downbeat && colour.Min(c => PcDist(c, pc)) <= 4) pool = colour;   // show the borrowed colour
                else if (strong && !pcs.Contains(pc)) pool = pcs;
                else if (clash) pool = pcs;
                if (pool == null || pool.Contains(pc)) continue;
                int t = s, bd = int.MaxValue;
                foreach (int c in pool)
                    for (int o = -1; o <= 1; o++)
                    {
                        int cand = s - pc + c + 12 * o, d = Math.Abs(cand - s);
                        if (d < bd || (d == bd && cand > t)) { bd = d; t = cand; }
                    }
                SetSemis(scale, ref n, t);
                notes[i] = n;
            }
            return notes;
        }

        // ------------------------------------------------------------- rise (Rise Up)
        /// <summary>MGP-MEL-RISE-1: phrase k (of <c>phraseBars</c>, or the form's motif) is lifted
        /// round(k·rise/(n−1)) degrees, strong beats re-take the nearest chord tone, and the last
        /// note becomes the peak (the lowest tonic at or above everything), reached by a run up.</summary>
        static List<Note> ApplyRise(Settings p, List<Note> notes, int bars, IReadOnlyList<int> scale,
                                    Func<int, double, int> chordRootDegreeAt)
        {
            if (notes.Count < 3) return notes;
            int L = scale.Count;
            int unit = p.form != Form.Free ? Math.Max(1, p.motifBars) : Math.Max(1, p.phraseBars);
            int phrases = Math.Max(1, (bars + unit - 1) / unit);
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                int k = Math.Min(phrases - 1, n.bar / unit);
                int lift = phrases > 1 ? JsRound((double)k * p.rise / (phrases - 1)) : 0;
                n.degree += lift;
                if (lift != 0 && p.chordOnStrong && Strong(n.beat) && !n.slur)
                {
                    int best = n.degree, bd = 99;
                    foreach (int a in ChordInDegrees(scale, chordRootDegreeAt(n.bar, n.beat)))
                    { int cand = Nearest(a, n.degree, L), d = Math.Abs(cand - n.degree); if (d < bd) { bd = d; best = cand; } }
                    if (bd <= 1) n.degree = best;
                }
                notes[i] = n;
            }
            int last = notes.Count - 1;
            int hi = notes.Take(last).Max(x => x.degree);
            int peak = -FloorDiv(-(hi + 1), L) * L;                    // the lowest tonic above everything
            var f = notes[last]; f.degree = peak; f.velocity = Math.Min(127, f.velocity + 10); f.phraseEnd = true; notes[last] = f;
            var a1 = notes[last - 1]; a1.degree = peak - 1; notes[last - 1] = a1;
            var a2 = notes[last - 2]; a2.degree = Math.Min(a2.degree, peak - 2); if (a2.degree < peak - 4) a2.degree = peak - 3; notes[last - 2] = a2;
            return notes;
        }

        // ------------------------------------------------------------- ends that resolve
        /// <summary>
        /// MGP-MEL-RESOLVE-1 (Claudio: «que cierre en una nota que resuelva… que no se aleje al
        /// final»). A phrase end is a tone of the chord that really sounds under it (stable over
        /// the bass, which plays that chord's root). The part's last note, if that chord holds
        /// the tonic, IS the tonic (the home note); otherwise the chord tone that the home triad
        /// shares, else the nearest chord tone. With <paramref name="keepPeak"/> the last note
        /// only moves up (or at most a tone down), so a climax stays the climax.
        /// </summary>
        /// <remarks>MGP-MEL-OPEN-1: <paramref name="ending"/> other than Home changes only the last
        /// note's pool (Open: a chord tone that is not the tonic, the home triad's first;
        /// ChordRoot: the chord's root; Hanging: the scale's 2nd, over any chord).</remarks>
        static List<Note> ResolveEnds(List<Note> notes, IReadOnlyList<int> scale, Func<int, double, int[]> chordPcsAt, bool keepPeak,
                                      Ending ending = Ending.Home, Func<int, double, int> chordRootDegreeAt = null)
        {
            var palette = scale as MelodyPalette;
            var home = palette != null ? new[] { 0, palette.Mode[2], palette.Mode[4] } : new[] { 0, scale.Count > 2 ? scale[2] % 12 : 4, scale.Count > 4 ? scale[4] % 12 : 7 };
            int lastIdx = -1;
            for (int i = notes.Count - 1; i >= 0; i--) if (!notes[i].signature) { lastIdx = i; break; }
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                bool final = i == lastIdx;
                if (!(n.phraseEnd || final) || n.signature || n.blue) continue;
                var pcs = chordPcsAt(n.bar, n.beat);
                if (pcs == null || pcs.Length == 0) continue;
                int s = Semis(scale, n), pc = ((s % 12) + 12) % 12;
                int[] pool;
                if (final && ending == Ending.Open)
                {
                    var away = pcs.Where(c => ((c % 12) + 12) % 12 != 0).ToArray();
                    var shared = away.Where(c => home.Contains(((c % 12) + 12) % 12)).ToArray();
                    pool = shared.Length > 0 ? shared : (away.Length > 0 ? away : pcs);
                }
                else if (final && ending == Ending.ChordRoot)
                {
                    int rootPc = -1;
                    if (chordRootDegreeAt != null && scale.Count > 0)
                    {
                        int d = chordRootDegreeAt(n.bar, n.beat), L = scale.Count;
                        rootPc = ((scale[((d % L) + L) % L] % 12) + 12) % 12;
                    }
                    // a chromatic chord's root is not the scale degree's: fall back to its first tone
                    pool = pcs.Any(c => ((c % 12) + 12) % 12 == rootPc) ? new[] { rootPc } : new[] { pcs[0] };
                }
                else if (final && ending == Ending.Hanging)
                    pool = new[] { scale.Count > 1 ? ((scale[1] % 12) + 12) % 12 : 2 };
                else if (final && ending == Ending.Door)
                    pool = new[] { ((scale[scale.Count - 1] % 12) + 12) % 12 };   // the 7th (B in C major)
                else if (final)
                {
                    if (pcs.Contains(0)) pool = new[] { 0 };
                    else { var shared = pcs.Where(c => home.Contains(((c % 12) + 12) % 12)).ToArray(); pool = shared.Length > 0 ? shared : pcs; }
                }
                else pool = pcs;
                if (palette != null) pool = palette.Singable(pool);
                if (pool.Contains(pc)) continue;
                int t = s, bd = int.MaxValue;
                foreach (int c in pool)
                    for (int o = -1; o <= 1; o++)
                    {
                        int cand = s - pc + c + 12 * o, d = Math.Abs(cand - s);
                        // MGP-MEL-OPEN-1: an open ending may fall up to a major 3rd from the peak
                        // (otherwise ChordRoot over vi leaps a 6th up); Home keeps «at most a tone»
                        if (final && keepPeak && cand < s - (ending == Ending.Home ? 2 : 4)) continue;
                        if (d < bd || (d == bd && cand > t)) { bd = d; t = cand; }
                    }
                if (bd == int.MaxValue) continue;
                SetSemis(scale, ref n, t);
                notes[i] = n;
            }
            return notes;
        }

        // ------------------------------------------------------------- riff (D16)
        /// <summary>One-bar «chug» cells as (onset, slot) pairs in beats: straight palm-mute 8ths and 8ths
        /// with holes, all on the 8th grid. The gaps are the riff's rests.</summary>
        static readonly double[][] RiffCells =
        {
            // [MUSICA-1c, Claudio: «B no sigue el tempo»] every hit on the 8th grid: a sung
            // 16th at 130 BPM (115 ms, 63 ms of vowel) smears behind its consonant and the riff
            // stops sounding on the beat. The groove comes from the holes, not from 16ths.
            new[] { 0, 0.5, 0.5, 0.5, 1, 0.5, 1.5, 0.5, 2, 0.5, 2.5, 0.5, 3, 0.5, 3.5, 0.5 },
            new[] { 0, 0.5, 0.5, 0.5, 1, 0.5, 2, 0.5, 2.5, 0.5, 3, 0.5, 3.5, 0.5 },
            new[] { 0, 0.5, 0.5, 0.5, 1.5, 0.5, 2, 0.5, 2.5, 0.5, 3.5, 0.5 },
            new[] { 0, 0.5, 1, 0.5, 1.5, 0.5, 2, 0.5, 3, 0.5, 3.5, 0.5 },
            new[] { 0, 0.5, 0.5, 0.5, 1, 0.5, 1.5, 0.5, 2.5, 0.5, 3, 0.5, 3.5, 0.5 },
            new[] { 0, 0.5, 0.5, 0.5, 1, 0.5, 2, 0.5, 3, 0.5, 3.5, 0.5 },
        };

        /// <summary>Colour endings, as semitones above the pedal: the b2 (the metal bite), the b3,
        /// the b5 (the tritone), and the two-note turns 4th→b5, 5th→b5, b3→b2.</summary>
        static readonly int[][] RiffColours = { new[] { 1 }, new[] { 3 }, new[] { 6 }, new[] { 5, 6 }, new[] { 7, 6 }, new[] { 3, 1 } };

        /// <summary>
        /// MGP-MEL-RIFF-1 (D16, Claudio: «más como el chug de la guitarra… varias notas seguidas,
        /// más cavernícola»; Anselmo, Tool, Patton). The voice doubles a riff: the chord's root as a
        /// low pedal hammered in 8ths with holes, short (staccato), accents on the strong
        /// beats, and a colour note (b2, b3 or b5) on the weak beats at the end of each bar. One
        /// cell per bar of the motif, drawn from the seed (salt "riff") and repeated in every block,
        /// so it is a riff and not a line. Each block ends on a chord tone: the 5th (question) or
        /// the root (answer, and always the last, held to the part's end). No holds, slides,
        /// signature, rise or climax: a riff does not sing.
        /// </summary>
        static List<Note> PlanRiff(Settings p, int seed, int bars, IReadOnlyList<int> scale,
                                   Func<int, double, int> chordRootDegreeAt)
        {
            int L = scale.Count, fifth = FifthOf(scale);
            var rng = RngOf(seed, "riff");
            int unit = p.form != Form.Free ? Math.Max(1, p.motifBars) : Math.Max(1, p.phraseBars);
            var cells = new double[unit][];
            var colours = new int[unit][];
            for (int j = 0; j < unit; j++)
            {
                cells[j] = RiffCells[(int)Math.Floor(rng.Next() * RiffCells.Length)];
                colours[j] = RiffColours[(int)Math.Floor(rng.Next() * RiffColours.Length)];
            }
            int group = p.form == Form.AAB ? 3 : 2;
            int pb = Math.Max(1, p.phraseBars);
            var notes = new List<Note>();
            for (int b = 0; b < bars; b++)
            {
                int j = b % unit, blk = b / unit;
                bool lastBar = b == bars - 1;
                bool blockEnd = j == unit - 1 || lastBar;
                int root = ((chordRootDegreeAt(b, 0) % L) + L) % L;
                int pedal = root <= 3 ? root : root - L;                 // low, close to the tonic
                int pedalSemis = DegreeToMidi(scale, 0, pedal);
                var cell = cells[j];
                int hits = cell.Length / 2;
                var bar = new List<Note>(hits);
                for (int h = 0; h < hits; h++)
                {
                    double on = cell[2 * h], slot = cell[2 * h + 1], beat = b * BeatsPerBar + on;
                    double accent = Strong(beat) ? 1 : 0.4;
                    int vel = Math.Min(127, Math.Max(40, JsRound(88 + 26 * accent
                              + p.crescendo * 10 * ((b % pb) / (double)Math.Max(1, pb - 1)))));
                    bar.Add(new Note { beat = beat, dur = Math.Max(0.125, slot * 0.7), degree = pedal, velocity = vel, bar = b });
                }
                // the colour ending: the last weak hits before the bar's end (or before the phrase end)
                int end = blockEnd ? hits - 2 : hits - 1;
                var col = colours[j];
                for (int c = 0; c < col.Length; c++)
                {
                    int h = end - (col.Length - 1 - c);
                    if (h < 1 || Strong(bar[h].beat)) continue;
                    var n = bar[h];
                    SetSemis(scale, ref n, pedalSemis + col[c]);
                    n.blue = true; n.velocity = Math.Min(127, n.velocity + 6);
                    bar[h] = n;
                }
                if (blockEnd)
                {
                    bool question = !lastBar && p.form != Form.Free && (blk % group) < group - 1;
                    var n = bar[hits - 1];
                    n.degree = question ? pedal + fifth : pedal;
                    // the last one goes home when its chord holds the tonic (ResolveEnds' rule)
                    // (MGP-MEL-OPEN-1: only with the Home ending; the others are placed by ResolveEnds)
                    if (lastBar && p.ending == Ending.Home && ChordInDegrees(scale, root).Any(a => ((a % L) + L) % L == 0)) n.degree = Nearest(0, pedal, L);
                    n.alter = 0; n.blue = false;
                    n.phraseEnd = true; n.velocity = Math.Min(127, n.velocity + 8);
                    if (lastBar) n.dur = bars * (double)BeatsPerBar - n.beat;   // the last shout is held
                    bar[hits - 1] = n;
                }
                notes.AddRange(bar);
            }
            return notes;
        }

        // ------------------------------------------------------------- rule (CANTO-1)
        /// <summary>MGP-MEL-RULE-1: the count, in beats: 3-3-4-3-3 sixteenths, one bar. Read-only.</summary>
        public static readonly IReadOnlyList<double> RuleCount = new[] { 0.75, 0.75, 1, 0.75, 0.75 };
        public const double RuleStopBeats = 2.5;   // the held note of the last bar; the other 1.5 beats are the breath

        /// <summary>Phrases of phraseBars bars; a loose last bar joins the phrase before it.</summary>
        static List<(int from, int len)> RulePhrases(Settings p, int bars)
        {
            int pb = Math.Max(2, p.phraseBars);
            var phrases = new List<(int from, int len)>();
            for (int b = 0; b < bars; b += pb) phrases.Add((b, Math.Min(pb, bars - b)));
            int end = phrases.Count - 1;
            if (end > 0 && phrases[end].len == 1)
            {
                phrases[end - 1] = (phrases[end - 1].from, phrases[end - 1].len + 1);
                phrases.RemoveAt(end);
            }
            return phrases;
        }

        /// <summary>MGP-DRUM-RULE-1: the bars where the rule stops and breathes (the last of each phrase),
        /// for the band that answers there.</summary>
        public static List<int> RuleStopBars(Settings p, int bars)
        {
            if (Refits(p, bars)) p = Refit(p, bars);   // as Plan does
            return RulePhrases(p, bars).Select(x => x.from + x.len - 1).ToList();
        }

        /// <summary>The jump of the rule, in scale steps: the card's, or the seed's when it is 0.</summary>
        public static int RuleStepOf(Settings p, int seed) =>
            p.ruleStep != 0 ? p.ruleStep : RngOf(seed, "rule").Next() < 0.5 ? 2 : 3;

        /// <summary>
        /// MGP-MEL-RULE-1. The mathematical singing (ear pages research/2026-12-24-*regla*): the line walks
        /// the scale always by the same jump, wrapping at the octave, over a fixed count. Claudio's three
        /// findings are the form: without a breath it drills, so the last bar of each phrase stops (on the
        /// 5th, the last one at home) and rests; the odd phrases turn upside down and come back in the bar
        /// before the stop; speed comes in bursts, only in that bar. One phrase alone turns in that bar.
        /// No draws except <c>ruleStep = 0</c>.
        /// </summary>
        static List<Note> PlanRule(Settings p, int seed, int bars, IReadOnlyList<int> scale)
        {
            int L = scale.Count;
            int step = RuleStepOf(p, seed);
            var phrases = RulePhrases(p, bars);
            int burst = HeatOf(p) == 0 ? p.ruleBurst : Math.Min(4, Math.Max(1, p.ruleBurst) + HeatOf(p));   // MGP-MEL-HEAT-1
            int end = phrases.Count - 1;
            var notes = new List<Note>();
            for (int f = 0; f <= end; f++)
            {
                var (from, len) = phrases[f];
                bool answer = f % 2 == 1 || f == end;
                int i = 0;                                              // each phrase starts the rule again
                for (int b = from; b < from + len - 1; b++)
                {
                    bool before = b == from + len - 2;                  // the bar before the stop
                    bool turned = p.ruleTurn && (end == 0 ? before && len > 2 : f % 2 == 1 && !before);
                    int speed = before && burst > 1 ? Math.Max(2, answer ? burst : HeatOf(p) >= 2 ? burst : burst - 1) : 1;
                    double t = 0;
                    for (int k = 0; k < RuleCount.Count * speed; k++, i++)
                    {
                        double slot = RuleCount[k % RuleCount.Count] / speed;
                        int g = (((i * step + (p.ruleSpin ? b - from + 2 * f : 0)) % L) + L) % L;
                        notes.Add(new Note
                        {
                            beat = b * BeatsPerBar + t, dur = slot * 0.9, degree = turned ? L - g : g, bar = b,
                            velocity = k == 0 ? 104 : speed > 1 ? 84 + 16 * k / (RuleCount.Count * speed) : 90,
                        });
                        t += slot;
                    }
                }
                int last = from + len - 1;
                notes.Add(new Note
                {
                    beat = last * BeatsPerBar, dur = RuleStopBeats * 0.92, degree = f == end ? 0 : FifthOf(scale),
                    velocity = 106, bar = last, phraseEnd = true,
                });
            }
            return notes;
        }

        // ------------------------------------------------------------- forma
        static readonly Figure[] RandomFigures =
            { Figure.Staircase, Figure.ZigZag, Figure.Leaps, Figure.Wave, Figure.Pedal, Figure.Sequence, Figure.Walk };
        static readonly Direction[] RandomDirections = { Direction.Up, Direction.Arch, Direction.Valley };

        static int Nearest(int goal, int near, int L)
        {
            int best = goal, bd = int.MaxValue;
            for (int o = -3; o <= 3; o++) { int c = goal + o * L; int d = Math.Abs(c - near); if (d < bd) { bd = d; best = c; } }
            return best;
        }

        /// <summary>MGP-MEL-FORM-1 (see <see cref="Form"/>). Deterministic: no random draws,
        /// so the figure's own draws (and the JS parity of Free) are untouched.</summary>
        static List<Note> ApplyForm(Settings p, List<Note> notes, int bars, IReadOnlyList<int> scale,
                                    Func<int, double, int> chordRootDegreeAt)
        {
            int L = scale.Count, mb = Math.Max(1, p.motifBars);
            int blocks = (bars + mb - 1) / mb;
            double span = mb * BeatsPerBar, end = bars * (double)BeatsPerBar;
            double sing = p.callBeats > 0 ? Math.Min(span, p.callBeats) : span;   // JAZZ-ESTILOS-1b
            var motif = notes.Where(n => n.beat < sing).ToList();
            if (blocks < 2 || motif.Count < 2) return notes;
            int group = p.form == Form.AAB ? 3 : 2;

            var output = new List<Note>(notes.Count + 8);
            for (int blk = 0; blk < blocks; blk++)
            {
                double off = blk * span;
                int pos = blk % group;
                bool free = p.form == Form.AAB && pos == 2;
                List<Note> src = free
                    ? notes.Where(n => n.beat >= off && n.beat < off + (p.landHome && blk == blocks - 1 ? span : sing)).ToList()
                    : motif.Select(n => { var c = n; c.beat += off; c.bar += blk * mb; return c; }).ToList();
                src = src.Where(n => n.beat < end).ToList();
                if (src.Count == 0) continue;
                for (int i = 0; i < src.Count; i++) { var c = src[i]; c.phraseEnd = false; src[i] = c; }

                // the motif over a new chord: a downbeat that is a step off the chord takes it
                // («la melodía no cambia; cambia el suelo», Georgia), the rhythm never moves.
                if (!free && blk > 0 && p.chordOnStrong)
                    for (int i = 0; i < src.Count; i++)
                    {
                        var c = src[i];
                        if (Math.Abs(c.beat % BeatsPerBar) > 1e-6) continue;
                        int best = c.degree, bd = 99;
                        foreach (int a in ChordInDegrees(scale, chordRootDegreeAt(c.bar, c.beat)))
                        { int cand = Nearest(a, c.degree, L), d = Math.Abs(cand - c.degree); if (d < bd) { bd = d; best = cand; } }
                        if (bd <= 1) { c.degree = best; src[i] = c; }
                    }

                bool closes = blk == blocks - 1 || pos == group - 1;
                int k = src.Count - 1;
                var last = src[k];
                last.degree = Nearest(closes ? 0 : FifthOf(scale), last.degree, L);
                last.alter = 0; last.blue = false;
                if (k > 0)
                {
                    var pen = src[k - 1];
                    pen.degree = last.degree + (closes ? 1 : -1);   // answer falls 2→1, question climbs 4→5
                    pen.alter = 0; pen.blue = false;
                    src[k - 1] = pen;
                }
                last.dur = sing < span ? Math.Min(last.dur, Math.Min(off + span, end) - last.beat)
                    : Math.Max(last.dur, Math.Min(off + span, end) - last.beat);   // hold the phrase's last note
                last.phraseEnd = true;
                if (p.climax && blk == blocks - 1 && k >= 2)
                {
                    // the line culminates: a run up to the tonic at (or above) the melody's peak,
                    // louder, instead of the answer's fall (Claudio: «que la línea culmine en algo»)
                    int hi = output.Concat(src).Max(n => n.degree);
                    int peak = -FloorDiv(-hi, L) * L;                     // the lowest tonic >= hi
                    var a2 = src[k - 2]; a2.degree = peak - 3; a2.velocity = Math.Min(127, a2.velocity + 6); src[k - 2] = a2;
                    var a1 = src[k - 1]; a1.degree = peak - 1; a1.velocity = Math.Min(127, a1.velocity + 8); src[k - 1] = a1;
                    last.degree = peak; last.velocity = Math.Min(127, last.velocity + 12);
                }
                src[k] = last;
                output.AddRange(src);
            }
            return output.OrderBy(n => n.beat).ToList();
        }
    }
}
