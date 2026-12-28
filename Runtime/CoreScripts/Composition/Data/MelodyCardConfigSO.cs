using MidiGenPlay.Composition.Phrases;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// ALWTTT card-level authoring bundle for melody tracks.
    /// Lets a card override the default melodic leading config, swap the phrase palette,
    /// provide a MelodicStyleSO (base strategy + per-phrase directives), and optionally
    /// carry an authored MelodyPatternData that the composer plays verbatim.
    /// Gameplay attaches this to TrackConfig.Parameters.Style so the composer can read it.
    /// </summary>
    [CreateAssetMenu(menuName = "MidiGenPlay/TrackConfigs/MelodyCardConfig")]
    public class MelodyCardConfigSO : TrackStyleBundleSO
    {
        [Header("Leading (optional override)")]
        public MelodicLeadingConfig leadingOverride;     // if null => use default

        [Header("Palette (optional override of leadingOverride/leading default)")]
        public PhrasePaletteSO phrasePaletteOverride;    // if set, it wins

        [Header("Melodic Style (optional)")]
        public MelodicStyleSO style;                     // base + per-phrase directives

        [Header("Pattern (optional authored override)")]
        // If set, MelodyTrackComposer plays this pattern verbatim via ComposeFromPattern,
        // bypassing the procedural pipeline (and the leading/palette/style fields above).
        // Wins over TrackParameters.Pattern, mirroring RhythmCardConfigSO.patternOverride.
        public MelodyPatternData patternOverride;

        // MGP-MEL-FIGURE-1 — melodies by figure (Taller de melodías port).
        public enum MelodyMode { Procedural = 0, Figure = 1 }

        [Header("Figure mode (MGP-MEL-FIGURE-1, opt-in)")]
        [Tooltip("Procedural: the per-note pipeline (leading / palette / style). " +
                 "Figure: MelodyFigurePlanner plans the whole part (figure + cell rhythm + rules), " +
                 "as in the Taller de melodías. Only in 4/4; other meters fall back to Procedural. " +
                 "A patternOverride still wins.")]
        public MelodyMode melodyMode = MelodyMode.Procedural;

        [Tooltip("Figure mode: the workshop's «Melodía nueva» controls.")]
        [UnityEngine.Serialization.FormerlySerializedAs("figure")]
        public MelodyFigurePlanner.Settings figureSettings = new MelodyFigurePlanner.Settings();

        [Tooltip("Figure mode: the workshop's seed. With 'vary per song' off, the same seed " +
                 "plays the same melody (in degrees) in every song, like in the workshop.")]
        public int figureSeed = 7;

        [Tooltip("Figure mode: mix the track seed into figureSeed, so each song gets its own melody.")]
        public bool figureVaryPerSong = false;

        [Header("Listen to the band (V7, MGP-MEL-LISTEN-1, opt-in)")]
        [Tooltip("Figure mode only. Off (default) = byte-identical.")]
        public MelodyListenSettings listen = new MelodyListenSettings();

        [Tooltip("SOLO-1: a soloist never listens, at any connection level of the band: turns would " +
                 "drop half of the solo. Off (default) = byte-identical.")]
        public bool soloist = false;

        [Tooltip("SOLO-3: soloists for a solo by figure; one is drawn per song. Needs 'soloist' on. " +
                 "Empty (default) = byte-identical.")]
        public SoloCharacterPlanner.Options soloCharacters = new SoloCharacterPlanner.Options();

        /// <summary>SOLO-3: this card is a solo with characters.</summary>
        public bool HasSoloCharacters => soloist && soloCharacters != null && soloCharacters.IsActive;

        [Header("Glide (MGP-MEL-GLIDE-1, opt-in)")]
        [Tooltip("Figure mode only. A note slides in from the pitch of the note before it " +
                 "(pitch bend; the notes themselves do not change). Off (default) = byte-identical.")]
        public MelodyGlideSettings glide = new MelodyGlideSettings();

        /// <summary>MGP-MEL-RULE-1: the count IS the melody, so it never listens: turns would drop
        /// half of it and the accents would move its notes. The band follows it, not the other way.</summary>
        public bool SingsByRule => melodyMode == MelodyMode.Figure && figureSettings != null &&
                                   figureSettings.figure == MelodyFigurePlanner.Figure.Rule;

        /// <summary>V7: true when this card renders by figure and listens (the
        /// orchestrator then composes it in pass 1c, after the bass).</summary>
        public bool ListensToBand => melodyMode == MelodyMode.Figure && !SingsByRule && !soloist && listen != null && listen.IsActive;

        /// <summary>MGP-BAND-CONNECTION-1: the listen block that rules at this connection
        /// level, or null when the melody does not listen. ByCards = the card's block if
        /// it is On (same object). Figure mode only, at every level.</summary>
        public MelodyListenSettings ListenAt(BandConnection level)
        {
            if (melodyMode != MelodyMode.Figure || SingsByRule || soloist) return null;
            switch (level)
            {
                case BandConnection.ByCards: return listen != null && listen.IsActive ? listen : null;
                case BandConnection.Independent: return null;
                // MGP-BAND-CONNECTION-2: floors only add. A card that already listens
                // keeps its block (same object) unless the floor asks for turns it lacks.
                case BandConnection.AtLeastListening:
                    return listen != null && listen.IsActive ? listen : (listen ?? new MelodyListenSettings()).Forced(false);
                case BandConnection.AtLeastConversation:
                case BandConnection.AtLeastEcho:
                    return listen != null && listen.IsActive && listen.turnsWithBass
                        ? listen : (listen ?? new MelodyListenSettings()).Forced(true);
                default: return (listen ?? new MelodyListenSettings()).Forced(level >= BandConnection.Conversation);
            }
        }

        [Header("Progression (optional, D-MELFIG-3b)")]
        [Tooltip("Forces this progression for the part, but only if the part has none yet " +
                 "(the melody renders before the backing). If the backing already set one, it " +
                 "wins and this is ignored with a warning. Applies to both melody modes.")]
        public ChordProgressionData progressionOverride;
    }
}