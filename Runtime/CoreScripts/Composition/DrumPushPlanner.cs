using System;
using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// WH-1d — the drums mark the harmonic-rhythm plan. Pure planning
    /// primitive over the drum variation surface (<see cref="DrumFillPlanner.Hit"/>):
    /// for every PUSHED change (the first chord stays on the ground) it places
    /// the kick (move or add), the crash, the optional details (hat muted on
    /// the 1, snare unison, open-hat or snare set-up) and the ghost-kick
    /// lead-in. D4: fill hits between the push and the beat are dropped (the
    /// fill flows into the push) and a crash on the beat moves to the push.
    /// The result feeds both the MIDI (ComposeFromSurface) and the published
    /// onsets/accents, so the bass Pocket and the V4 chords hear the push.
    ///
    /// Determinism: pure; no rng. Port of drMark in
    /// Documentation~/research/2026-11-28-wh1d-pruebas/drumplan.js (approved by
    /// ear, 24 ✓ / 30). No UnityEngine dependency.
    /// </summary>
    public static class DrumPushPlanner
    {
        private const double Eps = 1e-6;
        public const int CrashVelocity = DrumFillPlanner.CrashVelocity; // 110
        public const int KickVelocity = 110;
        public const int SnareUnisonVelocity = 105;
        public const int OpenHatVelocity = 95;
        public const int SetupVelocity = 80;
        public const int GhostVelocity = 45;

        /// <summary>
        /// Applies the plan to <paramref name="surface"/> (not mutated). Hits at
        /// or after <paramref name="partEndBeat"/> are never added.
        /// <paramref name="fills"/> may be null.
        /// </summary>
        public static List<DrumFillPlanner.Hit> Apply(
            IReadOnlyList<DrumFillPlanner.Hit> surface,
            IReadOnlyList<HarmonicRhythmPlanner.Entry> plan,
            HarmonicRhythmMarkSettings s,
            IReadOnlyList<DrumFillPlanner.FillChoice> fills,
            int beatsPerBar,
            double partEndBeat)
        {
            var h = surface?.ToList() ?? new List<DrumFillPlanner.Hit>();
            if (plan == null || s == null || !s.Marks) return h;
            int bpb = Math.Max(1, beatsPerBar);
            int gridSpb = h.Count > 0 ? h[0].stepsPerBeat : 4;

            var kickIns = h.Where(x => DrumFillPlanner.IsKick(x.instrument))
                           .Select(x => (GeneralMidiPercussion?)x.instrument).FirstOrDefault()
                          ?? GeneralMidiPercussion.BassDrum1;
            var snareIns = h.Where(x => IsSnare(x.instrument))
                            .Select(x => (GeneralMidiPercussion?)x.instrument).FirstOrDefault()
                           ?? GeneralMidiPercussion.AcousticSnare;

            bool InFill(double beat)
            {
                if (fills == null) return false;
                foreach (var c in fills)
                {
                    double a = c.measure * (double)bpb + c.startBeat, b = (c.measure + 1) * (double)bpb;
                    if (beat >= a - Eps && beat < b - Eps) return true;
                }
                return false;
            }
            bool Near(double a, double b) => Math.Abs(a - b) < Eps;
            void Put(GeneralMidiPercussion ins, double beat, int vel, bool keepStronger)
            {
                if (beat < -Eps || beat >= partEndBeat - Eps) return;
                int k = h.FindIndex(x => x.instrument == ins && Near(x.Beat, beat));
                if (k >= 0)
                {
                    if (!keepStronger) return;
                    var x = h[k];
                    x.velocity = Math.Max(x.velocity, vel);
                    h[k] = x;
                    return;
                }
                h.Add(MakeHit(ins, beat, vel, gridSpb));
            }

            foreach (var p in plan)
            {
                if (!(p.ant > 0)) continue;
                double at = p.at, nom = p.nominal;

                // D4: the fill flows into the push.
                h.RemoveAll(x => x.Beat >= at - Eps && x.Beat < nom - Eps && InFill(x.Beat));

                // D2: kick.
                var nomKicks = h.Where(x => DrumFillPlanner.IsKick(x.instrument) && Near(x.Beat, nom)).ToList();
                int kv = nomKicks.Count > 0 ? nomKicks.Max(x => x.velocity) : KickVelocity;
                if (s.kick == HarmonicRhythmMarkSettings.Kick.Move)
                    h.RemoveAll(x => DrumFillPlanner.IsKick(x.instrument) && Near(x.Beat, nom));
                if (s.kick != HarmonicRhythmMarkSettings.Kick.Off) Put(kickIns, at, kv, true);

                // D2: crash — one on the beat always moves; a new one per setting.
                var nomCrash = h.Where(x => DrumFillPlanner.IsCrash(x.instrument) && Near(x.Beat, nom)).ToList();
                bool want = s.crash == HarmonicRhythmMarkSettings.Crash.EveryChange
                         || (s.crash == HarmonicRhythmMarkSettings.Crash.AlternateChanges && p.pushIndex % 2 == 0)
                         || (s.crash == HarmonicRhythmMarkSettings.Crash.PhraseStart && p.barInPhrase == 0);
                if (nomCrash.Count > 0 || want)
                {
                    var ins = nomCrash.Count > 0 ? nomCrash[0].instrument : GeneralMidiPercussion.CrashCymbal1;
                    int cv = nomCrash.Count > 0 ? nomCrash.Max(x => x.velocity) : CrashVelocity;
                    h.RemoveAll(x => DrumFillPlanner.IsCrash(x.instrument) && Near(x.Beat, nom));
                    Put(ins, at, cv, true);
                }

                // D3: details.
                if (s.snareUnison) Put(snareIns, at, SnareUnisonVelocity, true);
                if (s.hatOnOne == HarmonicRhythmMarkSettings.HatOnOne.Mute)
                    h.RemoveAll(x => DrumFillPlanner.IsTimeKeeper(x.instrument) && Near(x.Beat, nom));
                if (s.openHatPrep)
                {
                    h.RemoveAll(x => (x.instrument == GeneralMidiPercussion.ClosedHiHat ||
                                      x.instrument == GeneralMidiPercussion.PedalHiHat) && Near(x.Beat, at - 1));
                    Put(GeneralMidiPercussion.OpenHiHat, at - 1, OpenHatVelocity, true);
                }
                if (s.setupSnare)
                {
                    Put(snareIns, at - 1, SetupVelocity, true);
                    Put(snareIns, HarmonicRhythmPlanner.LeadBeat(at, HarmonicRhythmSettings.Lead.OnBeat),
                        SetupVelocity, true);
                }

                // D5: ghost-kick lead-in (never over a real kick).
                if (s.leadIn && p.HasLead &&
                    !h.Any(x => DrumFillPlanner.IsKick(x.instrument) && Near(x.Beat, p.leadAt) &&
                                x.velocity >= GhostVelocity))
                {
                    h.RemoveAll(x => DrumFillPlanner.IsKick(x.instrument) && Near(x.Beat, p.leadAt));
                    Put(kickIns, p.leadAt, GhostVelocity, false);
                }
            }

            return h.Select((x, i) => (x, i)).OrderBy(t => t.x.Beat).ThenBy(t => t.i)
                    .Select(t => t.x).ToList();
        }

        /// <summary>A hit on <paramref name="beat"/> with the coarsest step
        /// resolution that lands exactly on it (the grid's first).</summary>
        public static DrumFillPlanner.Hit MakeHit(GeneralMidiPercussion ins, double beat, int vel, int gridSpb)
        {
            foreach (int spb in new[] { Math.Max(1, gridSpb), 2, 3, 4, 6, 8, 12, 24, 960 })
            {
                double st = beat * spb;
                if (Math.Abs(st - Math.Round(st)) < 1e-6)
                    return new DrumFillPlanner.Hit
                    {
                        instrument = ins, absStep = (int)Math.Round(st),
                        stepsPerBeat = spb, velocity = Math.Max(1, Math.Min(127, vel)),
                    };
            }
            return new DrumFillPlanner.Hit
            {
                instrument = ins, absStep = (int)Math.Round(beat * 960), stepsPerBeat = 960,
                velocity = Math.Max(1, Math.Min(127, vel)),
            };
        }

        private static bool IsSnare(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.AcousticSnare || p == GeneralMidiPercussion.ElectricSnare;
    }
}
