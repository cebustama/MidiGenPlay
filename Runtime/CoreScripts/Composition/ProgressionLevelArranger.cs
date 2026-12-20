using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-HARM-LEVEL-1 (V3) — the harmonic LEVELS of a progression: level 1 plays it as
    /// written, level 2 colours it and adds one ornament per lap, level 3 adds richer ones.
    ///
    /// A 1:1 port of <c>arrange(base, level, nV, beats, perillas, seed)</c> from the Taller de
    /// armonía (ALWTTT25/Docs/reference/taller-armonia/template.html), pinned by the parity
    /// harness in Documentation~/research/2026-12-20-niveles-armonicos/paridad against the
    /// workshop's golden files (oro-v6.json and oro-v6-semillas.json: the factory knobs; oro-v4.json and
    /// oro-v5.json: the knobs before v6, <see cref="Legacy"/>). Pure: no Unity,
    /// no System.Random — one integer hash per decision, h(seed, lap, step, k), exactly as
    /// the page. Change one side, change the other, and rerun the parity.
    ///
    /// Rules (Music Lab reviews, 2026-11-02 … 2026-11-12): original chords are never removed
    /// (an ornament only takes the second part of a chord); lap 1 as written unless the knob
    /// desdeVuelta says otherwise; ninths only if the 9th is in the scale; modal approach
    /// chords instead of V7 outside Ionian/Aeolian. The "why" strings are the workshop's own
    /// (Spanish): they are part of the golden output and double as a render log.
    /// </summary>
    public static class ProgressionLevelArranger
    {
        /// <summary>Chord qualities. Same order as MusicTheory.ChordQuality (pinned by a test), so the two cast.</summary>
        public enum Q
        {
            Maj, Min, Dim, Aug, Maj7, M7, Dom7, HDim7, Dim7, Sus2, Sus4, Maj6, M6, Dom7Sus4, Dom9, Maj9, M9,
            M11, // not in the workshop: passes through untouched, counts as minor
        }

        /// <summary>Same order as MusicTheory.Tonality.</summary>
        public enum Mode { Ionian, Dorian, Phrygian, Lydian, Mixolydian, Aeolian, Locrian }

        public enum Color { Triadas, Septimas, Novenas }
        public enum Remate { No, Simple, Rico, Deslizado, IiV, Azar }
        public enum Paso { No, Clasico, Cromatico, IiV }

        /// <summary>Everything a level may do (the workshop's PERILLAS). Field names are the workshop's.</summary>
        [Serializable]
        public class Knobs
        {
            public int presupuesto = 1;      // ornaments per lap, 0–8
            public int desdeVuelta = 2;      // first lap with ornaments, 1–4
            public Color color = Color.Septimas;
            public Remate remate = Remate.Simple;
            public bool sus4 = true;
            public Paso paso = Paso.Clasico;
            public bool ivPrestado;
            public bool bVI;
            public bool remateFiel;
            public bool preferirAcordeNuevo;
            public bool cadenaDominantes;
            public bool disminuido;
            public bool bVI7Menor = true;
            public bool iiDelDestino = true;
            // v6 (2026-12-20, heard in the game): no new chord inside a stepwise descent that ends
            // in a half step (the Andalusian cadence, the Phrygian descent). Same-root ornaments stay.
            public bool protegeDescenso = true;

            public Knobs Clone() => (Knobs)MemberwiseClone();
        }

        /// <summary>Factory knobs of level 2 (PERILLAS_V3[2], defaults v6).</summary>
        public static Knobs Level2() => new Knobs();

        /// <summary>
        /// The factory knobs before v6 (protegeDescenso off, no sus4 at level 3): what the workshop's
        /// golden files oro-v4.json and oro-v5.json were written with.
        /// </summary>
        public static Knobs Legacy(int level)
        {
            var k = level == 2 ? Level2() : Level3();
            k.protegeDescenso = false; if (level == 3) k.sus4 = false;
            return k;
        }

        /// <summary>Factory knobs of level 3 (PERILLAS_V3[3]).</summary>
        public static Knobs Level3() => new Knobs
        {
            presupuesto = 2, desdeVuelta = 2, color = Color.Novenas, remate = Remate.Azar, sus4 = true, paso = Paso.IiV,
            ivPrestado = true, bVI = true, cadenaDominantes = true, disminuido = true, bVI7Menor = true, iiDelDestino = true,
        };

        public const int MaxIntensity = 6;

        /// <summary>
        /// The workshop's INTENSIDAD ladder (D14 = A): one number 0–6 picks a level and a factory
        /// profile. 0 = as written (returns null, level 1) · 1 = colour only · 2 = level 2 ·
        /// 3 = level 3 · 4 = level 3 from lap 1 · 5 = maximum (3 ornaments per lap) ·
        /// 6 = exaggerated (one in every slot that fits). In the game, levelling up = one step up.
        /// </summary>
        public static Knobs KnobsForIntensity(int intensity, Knobs level2, Knobs level3, out int level)
        {
            intensity = Math.Max(0, Math.Min(MaxIntensity, intensity));
            if (intensity == 0) { level = 1; return null; }
            level = intensity <= 2 ? 2 : 3;
            var k = (level == 2 ? (level2 ?? Level2()) : (level3 ?? Level3())).Clone();
            if (intensity == 1) k.presupuesto = 0;
            if (intensity >= 4) k.desdeVuelta = 1;
            if (intensity == 5) { k.presupuesto = 3; k.preferirAcordeNuevo = true; }
            if (intensity == 6) { k.presupuesto = 8; k.preferirAcordeNuevo = true; }
            return k;
        }

        /// <summary>One chord (or rest) of a lap. <c>dur</c> in bars.</summary>
        public struct Chord
        {
            public bool rest;
            public int pc;          // root, semitones above the tonic (0–11)
            public Q q;
            public double dur;
            public bool orig;       // a chord of the written progression
            public bool add;        // an ornament the level added
            public bool col;        // its quality was coloured
            public string why;
            public int src;         // index of the written chord it comes from / is hosted by

            public static Chord Of(int pc, Q q, double dur) => new Chord { pc = Mod12(pc), q = q, dur = dur };
            public static Chord Rest(double dur) => new Chord { rest = true, dur = dur };
        }

        // ---------------------------------------------------------------- theory

        static readonly int[] Ionian = { 0, 2, 4, 5, 7, 9, 11 };

        /// <summary>The seven steps of a mode, in semitones above its tonic.</summary>
        public static int[] StepsOf(Mode mode)
        {
            int i = (int)mode; var s = new int[7];
            for (int k = 0; k < 7; k++) s[k] = (Ionian[(i + k) % 7] - Ionian[i] + 12) % 12;
            return s;
        }

        static readonly string[] Num = { "I", "II", "III", "IV", "V", "VI", "VII" };

        // intervals, import suffix, lower-case numeral
        static readonly (int[] iv, string suf, bool lo)[] QInfo =
        {
            (new[] { 0, 4, 7 }, "maj", false), (new[] { 0, 3, 7 }, "m", true), (new[] { 0, 3, 6 }, "dim", true),
            (new[] { 0, 4, 8 }, "aug", false), (new[] { 0, 4, 7, 11 }, "maj7", false), (new[] { 0, 3, 7, 10 }, "m7", true),
            (new[] { 0, 4, 7, 10 }, "7", false), (new[] { 0, 3, 6, 10 }, "ø7", true), (new[] { 0, 3, 6, 9 }, "dim7", true),
            (new[] { 0, 2, 7 }, "sus2", false), (new[] { 0, 5, 7 }, "sus4", false), (new[] { 0, 4, 7, 9 }, "6", false),
            (new[] { 0, 3, 7, 9 }, "m6", true), (new[] { 0, 5, 7, 10 }, "7sus4", false), (new[] { 0, 4, 7, 10, 14 }, "9", false),
            (new[] { 0, 4, 7, 11, 14 }, "maj9", false), (new[] { 0, 3, 7, 10, 14 }, "m9", true),
            (new[] { 0, 3, 7, 10, 14, 17 }, "m11", true),
        };

        public static int[] IntervalsOf(Q q) => QInfo[(int)q].iv;

        static bool Minorish(Q q) =>
            q == Q.Min || q == Q.M7 || q == Q.M6 || q == Q.M9 || q == Q.Dim || q == Q.HDim7 || q == Q.Dim7 || q == Q.M11;

        static bool IsDim(Q q) => q == Q.Dim || q == Q.HDim7 || q == Q.Dim7;

        public static int Mod12(int x) => ((x % 12) + 12) % 12;

        sealed class Th
        {
            public Mode mode; public int[] st;
            public bool InScale(int pc) => Array.IndexOf(st, Mod12(pc)) >= 0;
            public bool Majorish => Mod12(st[2]) == 4;
            public Q DiatonicQ(int deg)
            {
                int t = Mod12(st[(deg + 2) % 7] - st[deg]), f = Mod12(st[(deg + 4) % 7] - st[deg]);
                if (t == 4 && f == 7) return Q.Maj; if (t == 3 && f == 7) return Q.Min;
                if (t == 3 && f == 6) return Q.Dim; if (t == 4 && f == 8) return Q.Aug;
                return Q.Maj;
            }
        }

        /// <summary>
        /// Root → (scale degree, accidental) in the mode, as the workshop spells it: the scale's
        /// own degree, else the flat of the degree above (never a flat tonic), else the sharp of
        /// the degree below.
        /// </summary>
        public static void DegreeOf(int[] st, int pc, out int degree, out int accidental)
        {
            pc = Mod12(pc);
            degree = Array.IndexOf(st, pc); accidental = 0;
            if (degree < 0 && Array.IndexOf(st, Mod12(pc + 1)) > 0) { degree = Array.IndexOf(st, Mod12(pc + 1)); accidental = -1; }
            if (degree < 0) { degree = Array.IndexOf(st, Mod12(pc - 1)); accidental = 1; }
            if (degree < 0) { degree = 0; accidental = 0; } // cannot happen in the seven modes
        }

        public static string RomanOf(int[] st, int pc, Q q)
        {
            DegreeOf(st, pc, out int d, out int acc);
            var info = QInfo[(int)q];
            return (acc < 0 ? "b" : acc > 0 ? "#" : "") + (info.lo ? Num[d].ToLowerInvariant() : Num[d]) + info.suf;
        }

        public static string FmtDur(double d) => Math.Round(d, 3).ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>The workshop's golden-file line for a set of laps (scripts/oro.js, <c>show</c>).</summary>
        public static string Show(List<List<Chord>> laps, Mode mode)
        {
            var st = StepsOf(mode);
            return string.Join(" || ", laps.Select(seq => string.Join(" ", seq.Select(c => c.rest
                ? "S(" + FmtDur(c.dur) + ")"
                : RomanOf(st, c.pc, c.q) + "(" + FmtDur(c.dur) + ")" + (c.add ? "+" : "") + (c.col ? "*" : "") +
                  (string.IsNullOrEmpty(c.why) ? "" : "[" + c.why + "]")))));
        }

        // ---------------------------------------------------------------- seed

        static uint Mix32(uint z)
        {
            unchecked
            {
                z += 0x9E3779B9u;
                z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                return z ^ (z >> 16);
            }
        }

        /// <summary>splitmix32 finaliser, one hash per decision: h(seed, lap, step, k).</summary>
        public static uint Hash32(int seed, int a, int b, int c)
        {
            unchecked
            {
                uint h = Mix32((uint)seed);
                h = Mix32(h ^ (uint)a); h = Mix32(h ^ (uint)b); h = Mix32(h ^ (uint)c);
                return h;
            }
        }

        // ---------------------------------------------------------------- levels

        static Q ColorOf(Th th, Chord c, Chord next, Knobs P)
        {
            Q q = c.q; int r = c.pc, nextPc = next.pc;
            if (P.color != Color.Triadas)
            {
                if (q == Q.Maj)
                {
                    if (Mod12(r) != 0 && Mod12(nextPc - c.pc) == 5) q = Q.Dom7;
                    else if (th.InScale(r + 11)) q = Q.Maj7;
                    else if (th.InScale(r + 10)) q = Q.Dom7;
                    else q = Q.Maj7;
                }
                else if (q == Q.Min) q = Q.M7;
                else if (q == Q.Dim) q = th.InScale(r + 10) ? Q.HDim7 : Q.Dim7;
            }
            // P2: Ionian, every chord a fifth above the next one becomes a dominant, except the tonic,
            // diminished chords and the ii that goes to V.
            bool nDim = next.rest || IsDim(next.q);
            if (P.cadenaDominantes && th.mode == Mode.Ionian && Mod12(r) != 0 && !IsDim(c.q) && !nDim &&
                Mod12(nextPc - r) == 5 && !(Mod12(r) == 2 && Mod12(nextPc) == 7)) q = Q.Dom7;
            // P4: Aeolian, the VI that goes to V/v or to iv becomes VI7.
            if (P.bVI7Menor && th.mode == Mode.Aeolian && Mod12(r) == 8 && !Minorish(c.q) &&
                (Mod12(nextPc) == 7 || Mod12(nextPc) == 5)) q = Q.Dom7;
            if (P.color == Color.Novenas && th.InScale(r + 2))
                q = q == Q.Maj7 ? Q.Maj9 : q == Q.M7 ? Q.M9 : q == Q.Dom7 ? Q.Dom9 : q;
            return q;
        }

        struct Ap { public int d; public Q q; public string why; public Ap(int d, Q q, string why) { this.d = d; this.q = q; this.why = why; } }

        // Chord that leads into the tonic in each mode. null = no approach (Locrian).
        static Ap[] TonicApproach(Th th, bool rica)
        {
            switch (th.mode)
            {
                case Mode.Ionian: return !rica ? new[] { new Ap(7, Q.Dom7, "V7") } : new[] { new Ap(5, Q.M7, "backdoor iv7"), new Ap(10, Q.Dom9, "♭VII9") };
                case Mode.Aeolian: return !rica ? new[] { new Ap(7, Q.Dom7, "V7") } : new[] { new Ap(2, Q.HDim7, "iiø7"), new Ap(1, Q.Dom7, "sustituto tritonal ♭II7") };
                case Mode.Phrygian: return new[] { new Ap(1, Q.Maj7, "♭IImaj7, el acorde frigio") };
                case Mode.Dorian: return new[] { new Ap(5, Q.Dom7, "IV7, el acorde dórico") };
                case Mode.Lydian: return new[] { new Ap(2, Q.Dom7, "II7, el acorde lidio") };
                case Mode.Mixolydian: return new[] { new Ap(10, rica ? Q.Maj7 : Q.Maj, "♭VII, el acorde mixolidio") };
                default: return null;
            }
        }

        // Quality of the ii before a dominant (P1 / remate iiV).
        static Q IiQ(Th th, int tPc, Q tQ, Knobs P)
        {
            int pc = Mod12(tPc + 2); bool tMin = Minorish(tQ) || (P.iiDelDestino && !th.Majorish);
            if (!P.iiDelDestino && th.InScale(pc))
            {
                var d = th.DiatonicQ(Array.IndexOf(th.st, pc));
                if (d == Q.Min) return Q.M7; if (d == Q.Dim) return Q.HDim7;
            }
            return tMin ? Q.HDim7 : Q.M7;
        }

        static int NextNonRest(List<Chord> seq, int i)
        {
            for (int k = 1; k <= seq.Count; k++) { int j = (i + k) % seq.Count; if (!seq[j].rest) return j; }
            return i;
        }

        static bool Cadence(int m) => m == 5 || m == 7 || m == 2 || m == 11; // V→I, IV→I, ♭VII→I, ♭II→i

        static readonly Remate[] AzarMayor = { Remate.Rico, Remate.Simple, Remate.IiV };
        static readonly Remate[] AzarMenor = { Remate.Rico, Remate.Deslizado, Remate.IiV };

        static Remate RemateDe(Th th, Knobs P, int? seed)
        {
            if (P.remate != Remate.Azar) return P.remate;
            if (!seed.HasValue) return Remate.Rico;
            var g = th.Majorish ? AzarMayor : AzarMenor;
            return g[(int)(Hash32(seed.Value, 0, 1, 0) % (uint)g.Length)];
        }

        // P6 identity rule: no root-changing ornament in the second part of X when X → Y falls a
        // semitone and W → X falls a semitone or a tone (protects the closing half step of a descent).
        static bool ProtegeBajada(List<Chord> seq, int i)
        {
            int n = seq.Count; if (i < 0 || i >= n) return false;
            var X = seq[i]; if (X.rest) return false;
            Chord? Find(int dir)
            {
                for (int k = 1; k < n; k++)
                {
                    var c = seq[((i + dir * k) % n + n) % n];
                    if (c.rest) return null;
                    if (Mod12(c.pc) != Mod12(X.pc)) return c;
                }
                return null;
            }
            var Y = Find(1); var W = Find(-1);
            if (!Y.HasValue || !W.HasValue) return false;
            int up = Mod12(W.Value.pc - X.pc);
            return Mod12(X.pc - Y.Value.pc) == 1 && (up == 1 || up == 2);
        }

        // v6: the whole stepwise descent that ends in a half step (i – ♭VII – ♭VI – V). X is protected when
        // X → Y falls a semitone or a tone and, walking on through consecutive such falls, one is a semitone.
        static bool ProtegeDescenso(List<Chord> seq, int i)
        {
            int n = seq.Count; if (i < 0 || i >= n) return false;
            var cur = seq[i]; if (cur.rest) return false;
            int j = i;
            for (int step = 0; step < n; step++)
            {
                int jy = -1;
                for (int k = 1; k < n; k++)
                {
                    int idx = (j + k) % n; var c = seq[idx];
                    if (c.rest) return false;
                    if (Mod12(c.pc) != Mod12(cur.pc)) { jy = idx; break; }
                }
                if (jy < 0) return false;
                int fall = Mod12(cur.pc - seq[jy].pc);
                if (fall == 1) return true;
                if (fall != 2) return false;
                cur = seq[jy]; j = jy;
            }
            return false;
        }

        static bool Protege(List<Chord> seq, int i, Knobs P) => ProtegeBajada(seq, i) || (P.protegeDescenso && ProtegeDescenso(seq, i));

        enum Kind { Dom, IiV, Sus4, Iv, Dim, BVI }

        // P6 weights (D2 = B): with a seed, the ornament of each slot is drawn among the candidates that fit.
        static int Weight(int level, Kind k)
        {
            if (level == 2) switch (k) { case Kind.Dom: return 3; case Kind.IiV: return 1; case Kind.Sus4: return 2; case Kind.Iv: return 2; case Kind.Dim: return 1; default: return 1; }
            switch (k) { case Kind.Dom: return 2; case Kind.IiV: return 3; case Kind.Sus4: return 1; case Kind.Iv: return 1; case Kind.Dim: return 2; default: return 2; }
        }

        sealed class PlanItem { public int i; public List<Chord> tail; public bool hasHead; public Chord head; }

        static Chord Added(int pc, Q q, double dur, string why, int src) =>
            new Chord { pc = Mod12(pc), q = q, dur = dur, add = true, why = why, src = src };

        /// <summary>
        /// The laps of a progression at a level.
        /// </summary>
        /// <param name="baseChords">The written progression (one lap), durations in bars.</param>
        /// <param name="level">1 = as written; 2 or 3 use <paramref name="knobs"/> (null = factory).</param>
        /// <param name="laps">How many laps to write (the turnaround goes on the last one).</param>
        /// <param name="beats">Beats per bar: 3 splits chords by whole bars, anything else by half bars.</param>
        /// <param name="seed">null = the fixed order (golden v4); a value = shuffled order and weighted draws.</param>
        /// <param name="lapOffset">
        /// Not in the workshop: the number of laps already played before this call. A host that renders one lap
        /// at a time (a loop of the song per render) passes its loop index here, so "from lap 2" and the per-lap
        /// seed still mean the lap of the SONG. 0 = the workshop exactly.
        /// </param>
        /// <param name="turnaround">False = the last lap written here is not the last of the song: no turnaround.</param>
        public static List<List<Chord>> Arrange(IReadOnlyList<Chord> baseChords, Mode mode, int level, int laps,
            int beats = 4, Knobs knobs = null, int? seed = null, int lapOffset = 0, bool turnaround = true)
        {
            if (lapOffset < 0) lapOffset = 0;
            var th = new Th { mode = mode, st = StepsOf(mode) };
            int B = beats <= 0 ? 4 : beats; double h = B == 3 ? 1 : 0.5;
            var vs = new List<List<Chord>>();
            int distinct = baseChords.Where(c => !c.rest).Select(c => (c.pc, c.q)).Distinct().Count();
            bool chromatic = baseChords.Any(c => !c.rest && !th.InScale(c.pc));
            int n = baseChords.Count(c => !c.rest);
            Knobs P = level >= 2 ? (knobs ?? (level == 2 ? Level2() : Level3())) : null;
            bool seeded = seed.HasValue;

            for (int w = 0; w < laps; w++)
            {
                int v = lapOffset + w; // the lap of the song
                var seq = new List<Chord>(baseChords.Count);
                for (int i = 0; i < baseChords.Count; i++)
                {
                    var c = baseChords[i]; c.src = i; c.add = false; c.col = false; c.why = null; c.orig = !c.rest;
                    if (!c.rest) c.pc = Mod12(c.pc);
                    seq.Add(c);
                }
                if (seq.Count == 0 || n == 0) { vs.Add(seq); continue; }

                // D3 = B: with a seed, every rule walks the chords in a shuffled order (its own per lap).
                var ord = Enumerable.Range(0, seq.Count).ToArray();
                if (seeded)
                {
                    var kk = ord.Select(i => Hash32(seed.Value, v, 2, i)).ToArray();
                    Array.Sort(ord, (x, y) => kk[x] != kk[y] ? kk[x].CompareTo(kk[y]) : x.CompareTo(y));
                }

                if (P != null)
                {
                    var colored = new List<Chord>(seq.Count);
                    for (int i = 0; i < seq.Count; i++)
                    {
                        var c = seq[i];
                        if (!c.rest) { var q = ColorOf(th, c, seq[NextNonRest(seq, i)], P); if (q != c.q) { c.q = q; c.col = true; } }
                        colored.Add(c);
                    }
                    seq = colored;
                }

                if (P != null && v >= P.desdeVuelta - 1)
                {
                    int budget = Math.Min(P.presupuesto, distinct <= 2 ? 1 : n - 1);
                    var used = new HashSet<int>(); var plan = new List<PlanItem>();
                    var cands = new List<(PlanItem p, Kind kind)>();
                    var s = seq; // the lap the rules read (ornaments are applied at the end)

                    bool Can(int i, int parts) { if (i < 0 || i >= s.Count) return false; var c = s[i]; return !c.rest && !used.Contains(i) && c.dur >= h * (parts + 1) - 1e-9; }
                    bool Take(PlanItem p) { if (plan.Count < budget && !used.Contains(p.i)) { used.Add(p.i); plan.Add(p); return true; } return false; }
                    void Offer(PlanItem p, Kind kind) { if (seeded) cands.Add((p, kind)); else Take(p); }
                    PlanItem Tail(int i, params Chord[] tail) => new PlanItem { i = i, tail = tail.ToList() };

                    int li = s.Count - 1; var first = s.First(c => !c.rest);

                    // 1) turnaround on the last lap: second part of the last chord, unless the loop already closes by cadence
                    var R = RemateDe(th, P, seed);
                    if (R != Remate.No && turnaround && w == laps - 1 && !Protege(s, li, P) && !s[li].rest && distinct > 2 &&
                        !Cadence(Mod12(first.pc - s[li].pc)))
                    {
                        string tR = RomanOf(th.st, first.pc, first.q); bool toTonic = Mod12(first.pc) == 0;
                        bool nuevo = R == Remate.Deslizado || R == Remate.IiV;
                        Ap[] ap;
                        if (nuevo)
                            ap = toTonic && th.mode != Mode.Ionian && th.mode != Mode.Aeolian ? TonicApproach(th, true)
                                : R == Remate.Deslizado ? new[] { new Ap(8, Q.Dom7, "♭VI7"), new Ap(7, Q.Dom7, "V7 (deslizamiento)") }
                                : new[] { new Ap(2, IiQ(th, first.pc, first.q, P), "ii"), new Ap(7, Q.Dom7, "V7") };
                        else
                        {
                            ap = toTonic ? TonicApproach(th, R == Remate.Rico) : new[] { new Ap(7, Q.Dom7, "V7 de " + tR) };
                            if (ap != null && !toTonic && P.paso == Paso.Cromatico && (!P.remateFiel || chromatic))
                                ap = new[] { new Ap(1, Q.Dom7, "sustituto tritonal hacia " + tR) };
                        }
                        if (nuevo && ap != null && ap.Length == 2 && Mod12(first.pc + ap[0].d) == Mod12(s[li].pc)) ap = new[] { ap[1] };
                        if (ap != null && ap.Length == 2 && !Can(li, 2)) ap = new[] { ap[1] };
                        if (ap != null && Mod12(first.pc + ap[0].d) == Mod12(s[li].pc)) ap = null;
                        if (ap != null && Can(li, ap.Length))
                        {
                            string why = "turnaround hacia " + tR + ": " + string.Join("–", ap.Select(x => x.why));
                            Take(new PlanItem { i = li, tail = ap.Select((a, k) => Added(first.pc + a.d, a.q, h, k == 0 ? why : null, li)).ToList() });
                        }
                    }

                    // 2) sus4 on the functional dominant (resolves a fifth down)
                    void Sus4()
                    {
                        if (!P.sus4) return;
                        foreach (int i in ord)
                        {
                            var c = s[i]; if (plan.Count >= budget || !c.orig || c.rest) continue;
                            var t = s[NextNonRest(s, i)];
                            if (c.q == Q.Dom7 && Mod12(t.pc - c.pc) == 5 && Can(i, 1))
                            {
                                var head = c; head.q = Q.Dom7Sus4; head.dur = h; head.add = true;
                                head.why = "sus4 que se resuelve en " + RomanOf(th.st, c.pc, Q.Dom7);
                                Offer(new PlanItem { i = i, hasHead = true, head = head }, Kind.Sus4);
                            }
                        }
                    }
                    if (!P.preferirAcordeNuevo) Sus4();

                    // 3) one borrowed colour after IV (iv6 in major modes, IV7 in Aeolian)
                    if (P.ivPrestado)
                    {
                        bool majMode = th.mode == Mode.Ionian || th.mode == Mode.Lydian || th.mode == Mode.Mixolydian;
                        var bis = ord.Where(i => { var c = s[i]; return !c.rest && Mod12(c.pc) == 5 && Can(i, 1) &&
                            ((majMode && !Minorish(c.q)) || (th.mode == Mode.Aeolian && Minorish(c.q))); }).ToList();
                        foreach (int bi in seeded ? bis : bis.Take(1).ToList())
                        {
                            var c = s[bi]; bool maj = th.mode != Mode.Aeolian;
                            Offer(Tail(bi, Added(c.pc, maj ? Q.M6 : Q.Dom7, h,
                                maj ? "iv menor prestado (iv6) después del IV" : "IV7 dórico prestado después del iv", bi)), Kind.Iv);
                        }
                    }

                    // 3b) P3: passing °7 in the second part (ascending, neighbour IV–♯IV°7–I, descending)
                    if (P.disminuido)
                        foreach (int i in ord)
                        {
                            var c = s[i]; if (plan.Count >= budget || c.rest) continue;
                            int ti = NextNonRest(s, i); var t = s[ti];
                            if (ti == i || t.pc == c.pc || !th.InScale(t.pc) || IsDim(t.q) || !Can(i, 1)) continue;
                            int m = Mod12(t.pc - c.pc); string tR = RomanOf(th.st, t.pc, t.q); bool toT = Mod12(t.pc) == 0;
                            int pc; string why;
                            if (m == 2 && !toT) { pc = t.pc - 1; why = "disminuido de paso, sube hacia " + tR; }
                            else if (Mod12(c.pc) == 5 && toT) { pc = 6; why = "disminuido de vecino entre el IV y el I"; }
                            else if (m == 7 && !toT) { pc = t.pc + 1; why = "disminuido de paso, baja hacia " + tR; }
                            else continue;
                            Offer(Tail(i, Added(pc, Q.Dim7, h, why, i)), Kind.Dim);
                        }

                    // 4) acorde de paso into a diatonic non-tonic chord: its V7 (clasico), the tritone
                    //    substitute ♭II7 (cromatico) or ii + V7 (iiV: needs room for two parts)
                    if (P.paso == Paso.IiV)
                    {
                        foreach (int i in ord)
                        {
                            var c = s[i]; if (plan.Count >= budget || c.rest || i == li) continue;
                            var t = s[NextNonRest(s, i)];
                            if (Mod12(t.pc) == 0 || t.pc == c.pc || !th.InScale(t.pc) || IsDim(t.q) || !Can(i, 1) || Protege(s, i, P)) continue;
                            bool fifth = Mod12(t.pc - c.pc) == 5; string tR = RomanOf(th.st, t.pc, t.q);
                            if (fifth && Minorish(c.q)) continue;                       // the host already is the ii of a ii–V
                            var ii = Added(t.pc + 2, IiQ(th, t.pc, t.q, P), h, "ii–V hacia " + tR, i);
                            var V = Added(t.pc + 7, Q.Dom7, h, "dominante secundaria: V7 de " + tR, i);
                            if (ii.pc == Mod12(c.pc))
                            {
                                if (!fifth) { var V2 = V; V2.why = "ii–V hacia " + tR + " (el ii es el propio acorde)"; Offer(Tail(i, V2), Kind.Dom); }
                            }
                            else if (Can(i, 2)) Offer(Tail(i, ii, V), Kind.IiV);
                            else if (!fifth) Offer(Tail(i, V), Kind.Dom);
                        }
                    }
                    else if (P.paso != Paso.No)
                    {
                        foreach (int i in ord)
                        {
                            var c = s[i]; if (plan.Count >= budget || c.rest || i == li) continue;
                            var t = s[NextNonRest(s, i)];
                            if (Mod12(t.pc) == 0 || t.pc == c.pc || !th.InScale(t.pc) || t.q == Q.Dim || t.q == Q.HDim7 ||
                                Mod12(t.pc - c.pc) == 5 || !Can(i, 1) || Protege(s, i, P)) continue;
                            string tR = RomanOf(th.st, t.pc, t.q);
                            Offer(Tail(i, P.paso == Paso.Clasico
                                ? Added(t.pc + 7, Q.Dom7, h, "dominante secundaria: V7 de " + tR, i)
                                : Added(t.pc + 1, Q.Dom7, h, "sustituto tritonal de la dominante de " + tR, i)), Kind.Dom);
                        }
                    }
                    if (P.preferirAcordeNuevo) Sus4();

                    // 5) ♭VImaj7 inserted before the return to I (Ionian, Mixolydian)
                    if (P.bVI && (th.mode == Mode.Ionian || th.mode == Mode.Mixolydian))
                        foreach (int i in ord)
                        {
                            var c = s[i]; if (plan.Count >= budget || c.rest) continue;
                            var t = s[NextNonRest(s, i)];
                            if (Mod12(t.pc) == 0 && Mod12(c.pc) != 0 && Mod12(c.pc) != 8 && !Cadence(Mod12(t.pc - c.pc)) && Can(i, 1) && !Protege(s, i, P))
                                Offer(Tail(i, Added(8, Q.Maj7, h, "♭VImaj7 prestado antes de volver a I", i)), Kind.BVI);
                        }

                    if (seeded)
                    {
                        int k = 0;
                        for (;;)
                        {
                            var live = cands.Where(c => !used.Contains(c.p.i)).ToList();
                            if (plan.Count >= budget || live.Count == 0) break;
                            uint tot = (uint)live.Sum(c => Weight(level, c.kind));
                            long r = Hash32(seed.Value, v, 3, k++) % tot;
                            foreach (var c in live) { r -= Weight(level, c.kind); if (r < 0) { Take(c.p); break; } }
                        }
                    }

                    // apply: the original keeps the first part
                    var res = new List<Chord>(seq.Count + plan.Count * 2);
                    for (int i = 0; i < seq.Count; i++)
                    {
                        var c = seq[i]; var p = plan.Find(x => x.i == i);
                        if (p == null) { res.Add(c); continue; }
                        if (p.hasHead) { res.Add(p.head); c.dur -= h; res.Add(c); continue; }
                        c.dur -= h * p.tail.Count; res.Add(c); res.AddRange(p.tail);
                    }
                    seq = res;
                }
                vs.Add(seq);
            }
            return vs;
        }

        // ---------------------------------------------------------------- events (the engine's grid)

        /// <summary>A chord event on the engine's step grid (a Unity-free mirror of ChordProgressionData.ChordEvent).</summary>
        public struct Ev
        {
            public int startStep, lengthSteps;
            public int degree;       // 0–6
            public int accidental;   // -1, 0, +1
            public Q quality;
            public int velocity;
            public bool isDiatonic;
            public bool added;       // out: an ornament of the level
            public bool colored;     // out: quality changed by the level
            public string why;       // out
        }

        /// <summary>
        /// Ornaments take half a bar, or a whole bar in 3. The grid must be able to hold that:
        /// 3 beats, or an even number of beats (4/4, 2/4, 6/8, 12/8). 5, 7 and 9 are left as written.
        /// </summary>
        public static bool CanArrangeGrid(int stepsPerMeasure, int beats) =>
            stepsPerMeasure > 0 && (beats == 3 || (beats > 0 && beats % 2 == 0 && stepsPerMeasure % 2 == 0));

        /// <summary>
        /// Arranges a progression given as grid events and writes the laps one after another
        /// (<paramref name="outMeasures"/> = measures × laps). Gaps between events are rests.
        /// Returns null when there is nothing to do (level 1, no events, a grid it cannot split).
        /// Untouched chords keep their authored spelling, velocity and diatonic flag.
        /// </summary>
        public static List<Ev> ArrangeEvents(IReadOnlyList<Ev> events, int measures, int stepsPerMeasure, int beats,
            Mode mode, int level, int laps, Knobs knobs, int? seed, out int outMeasures, int lapOffset = 0, bool turnaround = true)
        {
            outMeasures = measures;
            if (level < 2 || events == null || events.Count == 0 || measures < 1 || laps < 1) return null;
            if (!CanArrangeGrid(stepsPerMeasure, beats)) return null;
            var st = StepsOf(mode);
            int total = measures * stepsPerMeasure;
            var evs = events.Where(e => e.lengthSteps > 0 && e.startStep >= 0 && e.startStep < total).OrderBy(e => e.startStep).ToList();
            if (evs.Count == 0) return null;

            var chords = new List<Chord>(); var srcEv = new List<int>(); int cursor = 0;
            for (int i = 0; i < evs.Count; i++)
            {
                var e = evs[i];
                if (e.startStep < cursor) return null;                              // overlapping events: leave as written
                if (e.startStep > cursor) { chords.Add(Chord.Rest((e.startStep - cursor) / (double)stepsPerMeasure)); srcEv.Add(-1); }
                int len = Math.Min(e.lengthSteps, total - e.startStep);
                chords.Add(Chord.Of(st[Mod12Deg(e.degree)] + e.accidental, e.quality, len / (double)stepsPerMeasure)); srcEv.Add(i);
                cursor = e.startStep + len;
            }
            if (cursor < total) { chords.Add(Chord.Rest((total - cursor) / (double)stepsPerMeasure)); srcEv.Add(-1); }

            // The workshop splits by half bars in 4/4 and whole bars in 3/4; any other even grid splits by half bars.
            var vs = Arrange(chords, mode, level, laps, beats == 3 ? 3 : 4, knobs, seed, lapOffset, turnaround);

            var res = new List<Ev>();
            for (int v = 0; v < vs.Count; v++)
            {
                double t = 0;
                foreach (var c in vs[v])
                {
                    int start = (int)Math.Round(t * stepsPerMeasure), end = (int)Math.Round((t + c.dur) * stepsPerMeasure);
                    t += c.dur;
                    if (c.rest || end <= start) continue;
                    var host = srcEv[c.src] >= 0 ? evs[srcEv[c.src]] : default(Ev);
                    var o = new Ev { startStep = v * total + start, lengthSteps = end - start, velocity = host.velocity, quality = c.q, added = c.add, colored = c.col, why = c.why };
                    bool sameRoot = c.pc == Mod12(st[Mod12Deg(host.degree)] + host.accidental);
                    if (sameRoot) { o.degree = host.degree; o.accidental = host.accidental; }   // keep the authored spelling
                    else { DegreeOf(st, c.pc, out o.degree, out o.accidental); }
                    o.isDiatonic = !c.add && !c.col ? host.isDiatonic : AllInScale(st, c.pc, c.q);
                    res.Add(o);
                }
            }
            outMeasures = measures * vs.Count;
            return res;
        }

        static int Mod12Deg(int d) => ((d % 7) + 7) % 7;

        static bool AllInScale(int[] st, int pc, Q q)
        {
            foreach (int iv in IntervalsOf(q)) if (Array.IndexOf(st, Mod12(pc + iv)) < 0) return false;
            return true;
        }
    }
}
