using System;
using System.Collections.Generic;
using System.Linq;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-BASS-PHRASE-1 (queue 2a bis) — bass PHRASES anchored on the kick and
    /// the crash (<c>accentFollow = Phrases</c>).
    ///
    /// A 1:1 port of the Taller de bajo engine <c>PHR</c>
    /// (ALWTTT25/Docs/reference/taller-bajo/template.html, block /*ENGINE*/),
    /// pinned by the parity harness in taller-bajo/paridad. Pure: no Unity,
    /// no ctx, no System.Random — integer hashes (murmur3 finalizer) only.
    /// Change one side, change the other, and rerun the parity.
    ///
    /// Rules (Music Lab, research/2026-11-12_bajo_frases_music_lab.md):
    /// <list type="bullet">
    /// <item>Anchors: chord starts, and instants where the kick or the crash
    /// (and the snare, if asked) sound with <c>(vel/127)² ≥ threshold</c>.</item>
    /// <item>An off-beat drum anchor that anticipates a chord change within a
    /// beat plays the NEXT chord and replaces that change's anchor
    /// (anticipation); any other off-beat one is skipped with p = 0.4 unless it
    /// is the first of its bar. Drum anchors per bar are capped by style.</item>
    /// <item>Gap mode: nothing from a bar's first fill accent to the bar end.</item>
    /// <item>Each anchor plays the longest of the 12 phrases that fits the gap
    /// and the style (hash pick among ties), times the style gate, leaving a
    /// tail before the next anchor.</item>
    /// <item>Velocity: first note B + round(16·w) (+6 on the last anchor of bars
    /// 4 and 8), approach B−12, funk octave B−4, others B−6, ±4 hash, 40..120.</item>
    /// <item>Optional dead notes on strong snare hits in the bass's silences.</item>
    /// </list>
    /// </summary>
    public static class BassPhrasePlanner
    {
        public const double Eps = 1e-6;
        public const double Match = 1e-4;
        public const int DefaultFloorMidi = 28;

        // GM drum notes, as the taller groups them.
        static bool IsKick(int gm) => gm == 35 || gm == 36;
        static bool IsCrash(int gm) => gm == 49 || gm == 57;
        static bool IsSnare(int gm) => gm == 38 || gm == 40;

        // ChordQuality ordinals (append-only enum): the taller's MINOR / DOMINANT sets.
        static bool IsMinorQ(int q) => q == 1 || q == 5 || q == 7 || q == 8 || q == 12 || q == 16;
        static bool IsDominantQ(int q) => q == 6 || q == 13 || q == 14;

        public struct StyleInfo
        {
            public double gate;   // multiplier on the template durations
            public int cap;       // drum anchors per bar
            public double tail;   // silence before the next anchor
            public bool alternateApproach; // funk: approach from below / above alternately
        }

        public static StyleInfo Style(PhraseStyle s)
        {
            switch (s)
            {
                case PhraseStyle.Pop: return new StyleInfo { gate = .90, cap = 3, tail = .125 };
                case PhraseStyle.Funk: return new StyleInfo { gate = .60, cap = 4, tail = .25, alternateApproach = true };
                case PhraseStyle.Ballad: return new StyleInfo { gate = 1.08, cap = 2, tail = .125 };
                default: return new StyleInfo { gate = 1.00, cap = 3, tail = .125 };
            }
        }

        public enum Degree { Root, Fifth, Octave, Sixth, Flat7, Approach }

        public sealed class Template
        {
            public string id;
            public double len;
            public PhraseStyle[] tags;
            public (double start, double dur, Degree deg)[] notes;
        }

        const PhraseStyle R = PhraseStyle.Rock, P = PhraseStyle.Pop, F = PhraseStyle.Funk, B = PhraseStyle.Ballad;
        const Degree Rt = Degree.Root, D5 = Degree.Fifth, D8 = Degree.Octave, D6 = Degree.Sixth, B7 = Degree.Flat7, A = Degree.Approach;

        /// <summary>Music Lab's 12 phrases (D3=A: in code). len = the gap each
        /// is written for; notes = (start, dur, degree) in beats.</summary>
        public static readonly IReadOnlyList<Template> Library = new[]
        {
            T("F1", .5, new[] { R, P, F, B }, (0, .4, Rt)),
            T("F2", 1, new[] { R, P, B }, (0, .9, Rt)),
            T("F3", 1, new[] { R, P, F }, (0, .5, Rt), (.5, .4, A)),
            T("F4", 1.5, new[] { R, P, B }, (0, 1, Rt)),
            T("F5", 2, new[] { R, P }, (0, .5, Rt), (.5, .5, Rt), (1, .5, Rt), (1.5, .4, A)),
            T("F6", 2, new[] { R, P }, (0, 1.5, Rt), (1.5, .4, D5)),
            T("F7", 2, new[] { F }, (0, .25, Rt), (.75, .25, D8), (1.5, .4, B7)),
            T("F8", 3, new[] { P, F }, (0, 1, Rt), (1, .5, D5), (2, .5, D6), (2.5, .4, A)),
            T("F9", 3, new[] { B, P }, (0, 2, Rt)),
            T("F10", 4, new[] { R, P }, (0, 1, Rt), (1, 1, D5), (2, 1, D8), (3, .5, D5), (3.5, .4, A)),
            T("F11", 4, new[] { F }, (0, .5, Rt), (.75, .25, Rt), (1.5, .5, D5), (2.5, .25, B7), (3, .5, D8), (3.5, .4, A)),
            T("F12", 4, new[] { B, R }, (0, 3, Rt), (3, .5, D5), (3.5, .4, A)),
        };

        static Template T(string id, double len, PhraseStyle[] tags, params (double, double, Degree)[] n) =>
            new Template { id = id, len = len, tags = tags, notes = n };

        public struct Settings
        {
            public PhraseStyle style;
            public uint seed;
            public double threshold;
            public AccentFillMode fillMode;
            public bool followSnare;
            public bool deadNotes;
            public bool anticipation;
            /// <summary>Lowest pitch an approach note may take (taller: 28).</summary>
            public int floorMidi;
        }

        /// <summary>One chord event of the part, already resolved to pitches.
        /// Must be passed sorted by <see cref="start"/>.</summary>
        public struct ChordEv
        {
            public double start;
            public int velocity;  // B, the velocity base
            public int rootMidi;  // the root, already placed in its octave
            public int quality;   // ChordQuality ordinal
            public int[] scale;   // absolute pitch classes of the part scale
            /// <summary>WH-1b (D2=A): the harmonic-rhythm plan already pushed
            /// this change (<see cref="start"/> is then the push point), so the
            /// kick does not anticipate it again. Default false = unchanged.</summary>
            public bool planned;
            /// <summary>BAJO-LINEA-1: the line passes through this chord, so the phrase
            /// is one held note (no fifth, no approach). Default false = unchanged.</summary>
            public bool hold;
        }

        public struct DrumOnset { public double beat; public int gm; public int velocity; }

        public struct Note
        {
            public double start, dur;
            public int velocity, midi;
            public Degree degree;
            public string template;   // "x" for a dead note
            public bool dead, approach, first;
            public int eventIndex;    // index into the events list
            public string anchor;     // chord / kick / crash / snare
        }

        public sealed class Anchor
        {
            public double b, w, end;
            public string cls;
            public bool sync;
            public int ant = -1;     // event index of an anticipated chord, or -1
            public int ev;           // event this anchor plays
            public Anchor next;
        }

        public struct FillZone { public int m; public double s, e; }

        // ---------- hashes (bit-identical to the JS) ----------
        public static uint Fmix(uint x)
        {
            unchecked
            {
                x ^= x >> 16; x *= 0x85ebca6b; x ^= x >> 13; x *= 0xc2b2ae35; x ^= x >> 16; return x;
            }
        }

        public static uint H3(uint seed, int a, int salt)
        {
            unchecked
            {
                return Fmix(Fmix(seed ^ ((uint)(a + 1) * 0x9E3779B1u)) ^ ((uint)(salt + 1) * 0x85EBCA77u));
            }
        }

        /// <summary>D11=A: the planner seed in the game = the track's bass phrase
        /// substream mixed with the card's <c>phraseSeed</c> (0 = track alone).</summary>
        public static uint ResolveSeed(int trackSeed, int phraseSeed) =>
            H3((uint)SongOrchestrator.ResolveBassPhraseSeed(trackSeed), phraseSeed, 7);

        static double Unit(uint seed, int a, int salt) => H3(seed, a, salt) / 4294967296.0;
        static int Tick(double b) => (int)Math.Floor(b * 96 + 0.5);   // JS Math.round for b >= 0
        static int BarOf(double b, int bpb) => (int)Math.Floor(b / bpb + 1e-9);
        static bool OnBeat(double b) => Math.Abs(b - Math.Round(b)) < Match;
        static int JsRound(double x) => (int)Math.Floor(x + 0.5);

        static int ChordAt(IReadOnlyList<ChordEv> events, double b)
        {
            int e = -1;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].start <= b + Eps) e = i; else break;
            }
            return e < 0 ? 0 : e;
        }

        public static List<Anchor> AnchorsOf(
            IReadOnlyList<DrumOnset> onsets, IReadOnlyList<MidiGenerator.AccentPoint> accents,
            IReadOnlyList<ChordEv> events, Settings s, int bpb, double end, out List<FillZone> fillZones)
        {
            var st = Style(s.style);
            var zones = new List<FillZone>();
            if (s.fillMode == AccentFillMode.Gap && accents != null)
                foreach (var a in accents)
                    if (a.isFill)
                    {
                        int m = BarOf(a.beat, bpb);
                        if (!zones.Any(z => z.m == m)) zones.Add(new FillZone { m = m, s = a.beat, e = (m + 1) * (double)bpb });
                    }
            fillZones = zones;
            bool InFill(double b) => zones.Any(z => b >= z.s - Eps && b < z.e - Eps);

            // Group the drum onsets per instant (insertion order kept, then sorted by beat).
            var keys = new List<int>();
            var inst = new Dictionary<int, (double b, double kick, double crash, double snare)>();
            if (onsets != null)
                foreach (var o in onsets)
                {
                    if (o.beat >= end - Eps) continue;
                    int k = Tick(o.beat);
                    if (!inst.TryGetValue(k, out var x)) { x = (o.beat, 0, 0, 0); keys.Add(k); }
                    double q = o.velocity / 127.0, p = q * q;
                    if (IsKick(o.gm)) x.kick = Math.Max(x.kick, p);
                    else if (IsCrash(o.gm)) x.crash = Math.Max(x.crash, p);
                    else if (IsSnare(o.gm)) x.snare = Math.Max(x.snare, p);
                    inst[k] = x;
                }
            double thr = s.threshold - 1e-6;
            var drum = new List<Anchor>();
            foreach (var x in keys.Select(k => inst[k]).OrderBy(x => x.b))
            {
                double w = 0; string cls = "";
                if (x.kick >= thr) { w = 1; cls = "kick"; }
                else if (x.crash >= thr) { w = .8; cls = "crash"; }
                else if (s.followSnare && x.snare >= thr) { w = .3; cls = "snare"; }
                if (w == 0 || InFill(x.b)) continue;
                drum.Add(new Anchor { b = x.b, w = w, cls = cls });
            }

            // Syncopation and anticipation.
            var starts = events.Select(e => e.start).ToList();
            var anticip = new HashSet<int>();
            var drumKept = new List<Anchor>();
            foreach (var a in drum)
            {
                if (OnBeat(a.b)) { drumKept.Add(a); continue; }
                int bar = BarOf(a.b, bpb);
                bool first = !drumKept.Any(k => BarOf(k.b, bpb) == bar);
                double? nextStart = null;
                foreach (var c in starts) if (c > a.b + Eps && c <= a.b + 1 + Eps) { nextStart = c; break; }
                bool changes = nextStart.HasValue && ChordAt(events, nextStart.Value) != ChordAt(events, a.b);
                // WH-1b (D2=A): a change the plan already pushed is not re-anticipated.
                if (changes && events[ChordAt(events, nextStart.Value)].planned) changes = false;
                if (s.anticipation && changes)
                {
                    drumKept.Add(new Anchor { b = a.b, w = .625, cls = a.cls, sync = true, ant = ChordAt(events, nextStart.Value) });
                    anticip.Add(Tick(nextStart.Value));
                    continue;
                }
                if (first || Unit(s.seed, Tick(a.b), 2) >= .4)
                    drumKept.Add(new Anchor { b = a.b, w = .625, cls = a.cls, sync = true });
            }

            // Per-bar cap: heaviest first, then earliest.
            var barOrder = new List<int>();
            var byBar = new Dictionary<int, List<Anchor>>();
            foreach (var a in drumKept)
            {
                int m = BarOf(a.b, bpb);
                if (!byBar.TryGetValue(m, out var l)) { l = new List<Anchor>(); byBar[m] = l; barOrder.Add(m); }
                l.Add(a);
            }
            var capped = new List<Anchor>();
            foreach (var m in barOrder)
                capped.AddRange(byBar[m].OrderByDescending(a => a.w).ThenBy(a => a.b).Take(st.cap));

            // Chord starts are anchors too, unless anticipated or inside a fill zone.
            var all = new Dictionary<int, Anchor>();
            foreach (var c in starts)
            {
                if (c >= end - Eps || InFill(c) || anticip.Contains(Tick(c))) continue;
                all[Tick(c)] = new Anchor { b = c, w = 0, cls = "chord" };
            }
            foreach (var a in capped)
            {
                int k = Tick(a.b);
                if (all.TryGetValue(k, out var prev))
                    all[k] = new Anchor { b = a.b, w = Math.Max(a.w, prev.w), cls = a.cls, sync = a.sync, ant = a.ant };
                else all[k] = a;
            }
            var list = all.Values.OrderBy(a => a.b).ToList();
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                double e = i + 1 < list.Count ? list[i + 1].b : end;
                foreach (var z in zones) if (z.s > a.b + Eps && z.s < e) e = z.s;
                a.end = e;
                a.next = i + 1 < list.Count && Math.Abs(list[i + 1].b - e) < Eps ? list[i + 1] : null;
                a.ev = a.ant >= 0 ? a.ant : ChordAt(events, a.b);
            }
            return list;
        }

        public static int PitchOf(Degree deg, ChordEv ev, int evIndex, ChordEv? nextEv, int nextIndex, int idx, Settings s)
        {
            int r = ev.rootMidi;
            bool minor = IsMinorQ(ev.quality), dom = IsDominantQ(ev.quality);
            switch (deg)
            {
                case Degree.Root: return r;
                case Degree.Fifth: return r + 7;
                case Degree.Octave: return r + 12;
                case Degree.Sixth: return minor ? r + 7 : r + 9;
                case Degree.Flat7: return (minor || dom) ? r + 10 : r + 9;
            }
            // Approach: half step to the next root if the chord changes, scale step if not.
            int t = (nextEv ?? ev).rootMidi;
            if (nextEv.HasValue && nextIndex != evIndex &&
                (Pc(nextEv.Value.rootMidi) != Pc(ev.rootMidi) || nextEv.Value.quality != ev.quality))
            {
                bool below = !Style(s.style).alternateApproach || idx % 2 == 0;
                int p = below ? t - 1 : t + 1;
                return p < s.floorMidi ? t + 1 : p;
            }
            var sc = ev.scale ?? new[] { 0, 2, 4, 5, 7, 9, 11 };
            int pc = Pc(t);
            int down = 1; while (down < 12 && Array.IndexOf(sc, Pc(pc - down)) < 0) down++;
            int up = 1; while (up < 12 && Array.IndexOf(sc, Pc(pc + up)) < 0) up++;
            return t - down < s.floorMidi ? t + up : t - down;
        }

        static int Pc(int m) => ((m % 12) + 12) % 12;

        /// <summary>Plans the whole part. <paramref name="events"/> sorted by start;
        /// <paramref name="end"/> = the part end in beats.</summary>
        public static List<Note> Render(
            IReadOnlyList<DrumOnset> onsets, IReadOnlyList<MidiGenerator.AccentPoint> accents,
            IReadOnlyList<ChordEv> events, Settings s, int bpb, double end,
            out List<Anchor> anchors)
        {
            var notes = new List<Note>();
            anchors = new List<Anchor>();
            if (events == null || events.Count == 0) return notes;
            if (s.floorMidi <= 0) s.floorMidi = DefaultFloorMidi;
            var st = Style(s.style);
            var list = AnchorsOf(onsets, accents, events, s, bpb, end, out var fillZones);
            anchors = list;

            for (int ai = 0; ai < list.Count; ai++)
            {
                var a = list[ai];
                double gap = a.end - a.b;
                if (gap < .125 - Eps) continue;
                var pool0 = Library.Where(p => p.tags.Contains(s.style) && p.len <= gap + Eps).ToList();
                double lmax = pool0.Count > 0 ? pool0.Max(p => p.len) : 0;
                var pool = pool0.Where(p => p.len == lmax).ToList();
                var tpl = pool.Count > 0
                    ? pool[(int)Math.Floor(Unit(s.seed, Tick(a.b), 1) * pool.Count)]
                    : new Template { id = "F0", len = gap, notes = new[] { (0.0, Math.Max(gap * .5, gap - st.tail), Degree.Root) } };
                double limit = a.end - (a.next != null ? st.tail : 0);
                var ev = events[a.ev];
                if (ev.hold)   // BAJO-LINEA-1; the hash pick above is a pure function, nothing shifts
                    tpl = new Template { id = "L0", len = gap, notes = new[] { (0.0, gap, Degree.Root) } };
                int B = ev.velocity;
                bool phraseEndBar = (BarOf(a.b, bpb) + 1) % 4 == 0;
                int myBar = BarOf(a.b, bpb);
                bool lastInBar = true;
                for (int j = ai + 1; j < list.Count; j++) if (BarOf(list[j].b, bpb) == myBar) { lastInBar = false; break; }

                for (int ni = 0; ni < tpl.notes.Length; ni++)
                {
                    var (s0, d0, deg) = tpl.notes[ni];
                    double start = a.b + s0;
                    if (start >= limit - Eps) continue;
                    double slot = (ni + 1 < tpl.notes.Length ? tpl.notes[ni + 1].start : tpl.len) - s0;
                    double d = d0 * st.gate;
                    if (ni == tpl.notes.Length - 1 && !ev.hold) d = Math.Min(d, slot * .7);
                    d = Math.Min(Math.Min(d, slot), limit - start);
                    if (d < .05) continue;
                    int v = ni == 0 ? B + JsRound(16 * a.w) + (phraseEndBar && lastInBar ? 6 : 0)
                          : deg == Degree.Approach ? B - 12
                          : (deg == Degree.Octave && s.style == PhraseStyle.Funk) ? B - 4 : B - 6;
                    v = Clamp(v + (int)(H3(s.seed, Tick(a.b) * 16 + ni, 3) % 9) - 4, 40, 120);
                    ChordEv? nextEv = a.next != null ? events[a.next.ev] : (ChordEv?)null;
                    int nextIdx = a.next != null ? a.next.ev : -1;
                    notes.Add(new Note
                    {
                        start = start, dur = d, velocity = v,
                        midi = PitchOf(deg, ev, a.ev, nextEv, nextIdx, ai, s),
                        degree = deg, template = tpl.id, first = ni == 0, approach = deg == Degree.Approach,
                        eventIndex = a.ev, anchor = a.cls,
                    });
                }
            }

            // Dead notes on the snare, only in the bass's silences.
            if (s.deadNotes && onsets != null)
            {
                var snKeys = new List<int>();
                var sn = new Dictionary<int, double>();
                foreach (var o in onsets)
                    if (IsSnare(o.gm) && o.velocity >= 70 && o.beat < end - Eps)
                    {
                        int k = Tick(o.beat);
                        if (!sn.ContainsKey(k)) snKeys.Add(k);
                        sn[k] = o.beat;
                    }
                var live = notes.ToList();   // non-dead notes, in creation order
                foreach (var b in snKeys.Select(k => sn[k]).OrderBy(x => x))
                {
                    if (fillZones.Any(z => b >= z.s - Eps && b < z.e - Eps)) continue;
                    if (live.Any(n => b >= n.start - Eps && b < n.start + n.dur + Eps)) continue;
                    if (live.Any(n => n.start > b + Eps && n.start < b + .125 - Eps)) continue;
                    if (Unit(s.seed, Tick(b), 4) >= .7) continue;
                    int prevIdx = -1;
                    for (int i = 0; i < live.Count; i++) if (live[i].start <= b + Eps) prevIdx = i;
                    int evi = prevIdx >= 0 ? live[prevIdx].eventIndex : ChordAt(events, b);
                    notes.Add(new Note
                    {
                        start = b, dur = .0625,
                        velocity = Clamp(32 + (int)(H3(s.seed, Tick(b), 5) % 9) - 4, 1, 127),
                        midi = prevIdx >= 0 ? live[prevIdx].midi : events[evi].rootMidi,
                        degree = Degree.Root, template = "x", dead = true, eventIndex = evi, anchor = "snare",
                    });
                }
                notes = notes.OrderBy(n => n.start).ToList();   // stable, like JS sort
            }
            return notes;
        }

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
