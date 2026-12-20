using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-ALWTTT-ARTIC-1: composer-side selection policy for
    /// <see cref="ChordExpressionType.Random"/>. Owns the RNG POLICY that the
    /// CA-T1 articulator contract excludes (SD-3=A stands: the articulator
    /// itself remains RNG-free and never receives Random).
    ///
    /// Stream: constructed by ChordTrackComposer from a DEDICATED
    /// System.Random seeded via SongOrchestrator.ResolveArticulationSeed
    /// (FNV-1a over "{trackSeed}|artic"), fully derived from the SEED-1 base
    /// seed and independent of ctx.rng — so voicing/progression draws are
    /// never perturbed and toggling Fixed&lt;-&gt;Random changes articulation
    /// only. Same seed => identical roll sequence => bit-identical render
    /// (the ALWTTT held-loop replay guarantee).
    ///
    /// Draw discipline (deterministic, documented): first event = 1 figure
    /// draw; every subsequent event = 1 gate draw (NextDouble), plus 1 figure
    /// draw iff gate &lt; rerollChance. rerollChance (SD-1=A) collapses the
    /// granularity axis into one knob: 1 = fresh roll per chord event
    /// (default); 0 = one figure for the whole render (per-loop variety via
    /// the host's per-render seedOverride); intermediates = per-chord change
    /// probability.
    ///
    /// Pool (SD-2=A / D4=A): with no weights, uniform over the six concrete
    /// Tier-1 members (values &lt; Random; future Tier-2 members appended
    /// after Random stay out unless explicitly admitted). With weights, the
    /// entries DEFINE the pool — see <see cref="BuildWeightTable"/>. Figure
    /// picks use one NextDouble over the cumulative table (the rhythm SSoT
    /// one-draw-per-pick idiom).
    ///
    /// See runtime/SSoT_Composer_Backing_Track.md §8 (Random selection
    /// policy) and runtime/SSoT_Runtime_Generation_Orchestration.md §5.1.
    /// </summary>
    public sealed class RandomArticulationRoller
    {
        /// <summary>Concrete Tier-1 pool size: exactly the members with value
        /// below the Random sentinel.</summary>
        public const int ConcretePoolSize = (int)ChordExpressionType.Random; // 6
        /// <summary>Concrete rate pool size: exactly the members with value below
        /// the ArpeggioRate.Random sentinel (CA-V1, D-V1-RATE-POOL=A — uniform,
        /// no weight list in v1).</summary>
        public const int ConcreteRatePoolSize = (int)ArpeggioRate.Random; // 3

        private readonly System.Random _rng;
        private readonly float _rerollChance;
        private readonly ChordExpressionType[] _figures;
        private readonly double[] _cumulative;
        private readonly double _total;
        private readonly bool _usedFallback;

        // Observability only (MGP-ALWTTT-ARTIC-1 smoke): the resolved figure per
        // chord event, in emission order. Read by ChordTrackComposer's
        // logGenerator-guarded trace and by tests. Never affects the draws.
        private readonly List<ChordExpressionType> _history =
            new List<ChordExpressionType>();

        private bool _hasCurrent;
        private ChordExpressionType _current;

        // MGP-ARTIC-SCHED-1: bar-plan schedule. PerEvent (default) keeps the
        // ARTIC-1 per-event gate untouched. Under a plan, figures A and B are
        // drawn lazily on the first figure request (2 draws, fixed), and every
        // later request is a pure function of the bar index: zero draws.
        private readonly ArticulationSchedule _schedule;
        private readonly int _phraseBars;
        private readonly int _alternateEvery;
        private bool _hasPlan;
        private ChordExpressionType _planA;
        private ChordExpressionType _planB;

        // CA-V1 (D-V1-RATE-STREAM=A): the arpeggio-rate roll runs on its OWN
        // System.Random, so enabling/disabling it cannot shift a single figure
        // draw. Null when the card's rate is fixed.
        private readonly System.Random _rateRng;
        private readonly List<ArpeggioRate> _rateHistory = new List<ArpeggioRate>();
        private bool _hasCurrentRate;
        private ArpeggioRate _currentRate;

        public RandomArticulationRoller(
            System.Random rng,
            float rerollChance,
            IReadOnlyList<ChordExpressionWeight> weights,
            System.Random rateRng = null,
            ArticulationSchedule schedule = ArticulationSchedule.PerEvent,
            int phraseBars = 4,
            int alternateEvery = 1)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _rerollChance = Mathf.Clamp01(rerollChance);

            // CA-V1: optional second stream. Supplied by the composer whenever the
            // card's arpeggioRate is the Random sentinel; null keeps ARTIC-1
            // behavior and call sites compiling unchanged.
            _rateRng = rateRng;

            // MGP-ARTIC-SCHED-1: an undefined value (only reachable by a cast)
            // degrades to PerEvent. Lengths are clamped, never rejected.
            // MGP-ARTIC-SCHED-3: the Random sentinel is resolved by the composer
            // (ResolveSchedule); reaching here unresolved degrades to PerEvent.
            _schedule = Enum.IsDefined(typeof(ArticulationSchedule), schedule) &&
                        schedule != ArticulationSchedule.Random
                ? schedule : ArticulationSchedule.PerEvent;
            _phraseBars = Mathf.Max(2, phraseBars);
            _alternateEvery = Mathf.Max(1, alternateEvery);

            var (figures, cumulative, total, usedFallback, hadEntries) =
                BuildWeightTable(weights);
            _figures = figures;
            _cumulative = cumulative;
            _total = total;
            _usedFallback = usedFallback;

            // Never silent (Block-degrade spirit): a degenerate authored list
            // falls back to the uniform pool AND says so, once, at construction.
            if (usedFallback && hadEntries)
            {
                Debug.LogWarning(
                    "[RandomArticulationRoller] randomFigureWeights is " +
                    "degenerate (no concrete figure with weight > 0); falling " +
                    "back to the uniform six-figure Tier-1 pool.");
            }
        }

        /// <summary>
        /// Resolves the effective figure for the next chord event. Never
        /// returns <see cref="ChordExpressionType.Random"/>.
        /// </summary>
        public ChordExpressionType NextFigure()
        {
            if (!_hasCurrent)
            {
                _current = RollFigure();   // first event: 1 figure draw
                _hasCurrent = true;
                _history.Add(_current);
                return _current;
            }

            // Subsequent events: always exactly 1 gate draw (uniform draw
            // discipline regardless of the chance value), then a conditional
            // figure draw. NextDouble() in [0,1): chance 1 => always re-roll,
            // chance 0 => never.
            double gate = _rng.NextDouble();
            if (gate < _rerollChance)
                _current = RollFigure();

            _history.Add(_current);
            return _current;
        }

        /// <summary>
        /// MGP-ARTIC-SCHED-1: resolves the figure for a chord event that STARTS
        /// in bar <paramref name="barIndex"/> (0-based, absolute in the part,
        /// computed from the Part meter). With the PerEvent schedule this is
        /// exactly <see cref="NextFigure()"/> (the bar is ignored, same draws).
        /// Under a plan: the first call draws A then B (B from the pool minus A
        /// when the pool has two or more figures); every call then returns the
        /// plan's figure for that bar with no further draws. Never returns
        /// <see cref="ChordExpressionType.Random"/>.
        /// </summary>
        public ChordExpressionType NextFigure(int barIndex)
        {
            if (_schedule == ArticulationSchedule.PerEvent)
                return NextFigure();

            if (!_hasPlan)
            {
                _planA = RollFigure();                // draw 1
                _planB = RollFigureExcluding(_planA); // draw 2
                _hasPlan = true;
            }

            _current = PlanFigure(barIndex);
            _hasCurrent = true;
            _history.Add(_current);
            return _current;
        }

        /// <summary>Pure plan lookup (after A/B are drawn).</summary>
        private ChordExpressionType PlanFigure(int barIndex)
        {
            int bar = Mathf.Max(0, barIndex);
            switch (_schedule)
            {
                case ArticulationSchedule.HoldThenTurn:
                    return (bar % _phraseBars) == _phraseBars - 1 ? _planB : _planA;
                case ArticulationSchedule.AlternateBars:
                    return ((bar / _alternateEvery) % 2) == 0 ? _planA : _planB;
                default:
                    return _planA;
            }
        }

        /// <summary>
        /// MGP-ARTIC-SCHED-2: pure plan lookup for a bar, with NO draw and NO
        /// history entry. Valid only under a plan schedule after the first
        /// <see cref="NextFigure(int)"/> drew A and B; used by the composer to
        /// find where an event that spans bars must be split (D-SCHED-SPLIT).
        /// </summary>
        internal ChordExpressionType PeekPlanFigure(int barIndex)
            => _hasPlan ? PlanFigure(barIndex) : _current;

        /// <summary>Plan schedule in effect (observability / tests).</summary>
        internal ArticulationSchedule Schedule => _schedule;

        /// <summary>
        /// CA-V1: resolves the effective arpeggio rate for the next chord event.
        /// Never returns <see cref="ArpeggioRate.Random"/>.
        ///
        /// Draw discipline mirrors <see cref="NextFigure"/> exactly, on the rate
        /// stream: first event = 1 pick; every later event = 1 gate draw plus a
        /// conditional pick. D-V1-RATE-GRAN=A: the SAME rerollChance value drives
        /// both axes (0 = one rate for the whole render, per-pattern variety via
        /// the host's seedOverride; 1 = a fresh rate per chord event), but the
        /// draws come from separate streams, so the two knobs stay orthogonal.
        ///
        /// Defensive: with no rate stream (fixed-rate card) this returns Eighth
        /// rather than throwing — the composer never calls it in that case.
        /// </summary>
        public ArpeggioRate NextRate()
        {
            if (_rateRng == null) return ArpeggioRate.Eighth;

            if (!_hasCurrentRate)
            {
                _currentRate = RollRate();
                _hasCurrentRate = true;
                _rateHistory.Add(_currentRate);
                return _currentRate;
            }

            double gate = _rateRng.NextDouble();
            if (gate < _rerollChance)
                _currentRate = RollRate();

            _rateHistory.Add(_currentRate);
            return _currentRate;
        }

        // One draw per pick over the uniform concrete pool (the RollTempoBpm
        // idiom); no weight table in v1.
        private ArpeggioRate RollRate()
            => (ArpeggioRate)_rateRng.Next(ConcreteRatePoolSize);

        /// <summary>Resolved rates so far, in emission order (observability).</summary>
        internal IReadOnlyList<ArpeggioRate> RateHistory => _rateHistory;

        /// <summary>Resolved figures so far, in emission order (observability).</summary>
        internal IReadOnlyList<ChordExpressionType> History => _history;

        /// <summary>One-line trace of the policy + the rolls so far. Feeds the
        /// composer's logGenerator-guarded trace; has no effect on the draws.</summary>
        internal string DescribeRolls()
            => (_schedule != ArticulationSchedule.PerEvent
                   ? $"plan={_schedule}/" +
                     (_schedule == ArticulationSchedule.HoldThenTurn
                         ? _phraseBars : _alternateEvery) +
                     (_hasPlan ? $" A={_planA} B={_planB} " : " ")
                   : "") +
               $"chance={_rerollChance:0.##} " +
               $"pool=[{string.Join(",", _figures)}]" +
               (_usedFallback ? " (uniform fallback)" : "") +
               $" rolls=[{string.Join(", ", _history)}]" +
               (_rateRng != null
                   ? $" rates=[{string.Join(", ", _rateHistory)}]"
                   : "");

        // MGP-ARTIC-SCHED-1: one draw over the weight table with `exclude`
        // removed (the rest keep their relative weights). A single-figure pool
        // cannot honour B != A: it returns that figure, still after exactly
        // one draw, so the draw count never depends on the pool shape.
        private ChordExpressionType RollFigureExcluding(ChordExpressionType exclude)
        {
            double excluded = 0.0;
            double prev = 0.0;
            for (int i = 0; i < _figures.Length; i++)
            {
                if (_figures[i] == exclude) excluded = _cumulative[i] - prev;
                prev = _cumulative[i];
            }

            double rest = _total - excluded;
            double r = _rng.NextDouble();          // one draw per pick
            if (rest <= 0.0) return exclude;       // single-figure pool

            r *= rest;
            prev = 0.0;
            double run = 0.0;
            ChordExpressionType last = exclude;
            for (int i = 0; i < _figures.Length; i++)
            {
                double w = _cumulative[i] - prev;
                prev = _cumulative[i];
                if (_figures[i] == exclude) continue;
                run += w;
                last = _figures[i];
                if (r < run) return _figures[i];
            }
            return last;                           // fp edge guard
        }

        private ChordExpressionType RollFigure()
        {
            double r = _rng.NextDouble() * _total; // one draw per pick
            for (int i = 0; i < _cumulative.Length; i++)
                if (r < _cumulative[i])
                    return _figures[i];
            return _figures[_figures.Length - 1];  // fp edge guard
        }

        /// <summary>
        /// Pure table builder — the SD-2 test seam. Semantics:
        /// null/empty => uniform pool over the six concrete Tier-1 members
        /// (hadEntries=false, usedFallback=true by construction of totals).
        /// With entries: entries DEFINE the pool (unlisted figures excluded);
        /// weight &lt;= 0 excludes; duplicate figures sum; entries whose
        /// figure is Random or outside [0, ConcretePoolSize) are ignored.
        /// If nothing rollable survives, falls back to the uniform pool
        /// (usedFallback=true).
        /// </summary>
        public static (ChordExpressionType[] figures, double[] cumulative,
                         double total, bool usedFallback, bool hadEntries)
            BuildWeightTable(IReadOnlyList<ChordExpressionWeight> weights)
        {
            bool hadEntries = weights != null && weights.Count > 0;

            // JAZZ-ESTILOS-1: StepPattern joins the pool only when a card lists it;
            // the uniform fallback stays the six Tier-1 figures.
            const int size = (int)ChordExpressionType.StepPattern + 1;
            var acc = new double[size];
            double total = 0.0;

            if (hadEntries)
            {
                for (int i = 0; i < weights.Count; i++)
                {
                    var w = weights[i];
                    int v = (int)w.figure;
                    if (v < 0 || (v >= ConcretePoolSize && w.figure != ChordExpressionType.StepPattern))
                        continue; // Random / out-of-pool: ignored
                    if (w.weight <= 0f) continue;                 // 0 or negative: excluded
                    acc[v] += w.weight;                            // duplicates sum
                    total += w.weight;
                }
            }

            bool usedFallback = total <= 0.0;
            if (usedFallback)
            {
                for (int v = 0; v < ConcretePoolSize; v++) acc[v] = 1.0;
                total = ConcretePoolSize;
            }

            int n = 0;
            for (int v = 0; v < size; v++)
                if (acc[v] > 0.0) n++;

            var figures = new ChordExpressionType[n];
            var cumulative = new double[n];
            double run = 0.0;
            int k = 0;
            for (int v = 0; v < size; v++)
            {
                if (acc[v] <= 0.0) continue;
                run += acc[v];
                figures[k] = (ChordExpressionType)v;
                cumulative[k] = run;
                k++;
            }

            return (figures, cumulative, total, usedFallback, hadEntries);
        }
    }
}