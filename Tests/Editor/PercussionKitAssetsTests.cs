#if UNITY_EDITOR
// D-KIT-1 (BATERÍA-SOLO-1, 2026-11-17) — the shipped percussion kit assets.
//
// Before D-KIT-1, every kit mapped LowTom (45) to key 57 and HighTom (50) to
// key 59: on the ALWTTT soundfont those keys are a crash and a ride, so every
// tom in a fill or a drum solo played as a cymbal. D-KIT-1 = B also maps the
// members the fills and the solo ask for (side stick, clap, floor/mid toms,
// ride bell) at their GM key; the soundfont has them in every drum preset.
//
// Rule pinned here: a kit plays each GM member on the GM key of that member,
// except AcousticBassDrum, which plays key 36 (the preset's main kick: a sine
// kick on Electronic/TR-808). Orchestra is the exception kit: the soundfont's
// GM-orchestra layout puts the hats at 27/29, the ride at 30 and the crash at
// 57, and 36/41–53 are timpani (its toms are timpani on purpose).

using System.Linq;
using NUnit.Framework;
using Melanchall.DryWetMidi.Standards;
using UnityEngine;

namespace MidiGenPlay.Tests.Editor
{
    public class PercussionKitAssetsTests
    {
        private const string Folder = "ScriptableObjects/MIDI Instruments/Percussion";

        private static readonly GeneralMidiPercussion[] Members =
        {
            GeneralMidiPercussion.AcousticBassDrum, GeneralMidiPercussion.AcousticSnare,
            GeneralMidiPercussion.ClosedHiHat, GeneralMidiPercussion.OpenHiHat,
            GeneralMidiPercussion.CrashCymbal1, GeneralMidiPercussion.RideCymbal1,
            GeneralMidiPercussion.LowTom, GeneralMidiPercussion.HighTom,
            GeneralMidiPercussion.SideStick, GeneralMidiPercussion.HandClap,
            GeneralMidiPercussion.LowFloorTom, GeneralMidiPercussion.HighFloorTom,
            GeneralMidiPercussion.LowMidTom, GeneralMidiPercussion.HiMidTom,
            GeneralMidiPercussion.RideBell,
        };

        private static MIDIPercussionInstrumentSO[] Kits()
            => Resources.LoadAll<MIDIPercussionInstrumentSO>(Folder);

        private static int Key(MIDIPercussionInstrumentSO kit, GeneralMidiPercussion p)
        {
            Assert.IsTrue(kit.TryGetMappedNote(p, out var n), $"{kit.name} does not map {p}");
            return n.NoteNumber;
        }

        [Test]
        public void AllNineKits_AreFound()
        {
            Assert.That(Kits().Length, Is.GreaterThanOrEqualTo(9));
        }

        [Test]
        public void EveryKit_MapsTheFifteenMembers()
        {
            foreach (var kit in Kits())
                foreach (var m in Members)
                    Key(kit, m);
        }

        [Test]
        public void DrumKits_PlayEachMemberOnItsGmKey_KickOn36()
        {
            foreach (var kit in Kits().Where(k => !k.name.Contains("Orchestra")))
                foreach (var m in Members)
                {
                    int expected = m == GeneralMidiPercussion.AcousticBassDrum ? 36 : (int)m;
                    Assert.AreEqual(expected, Key(kit, m), $"{kit.name}: {m}");
                }
        }

        [Test]
        public void Toms_AreNotOnTheCymbalKeys()
        {
            foreach (var kit in Kits())
            {
                Assert.AreEqual(45, Key(kit, GeneralMidiPercussion.LowTom), kit.name);
                Assert.AreEqual(50, Key(kit, GeneralMidiPercussion.HighTom), kit.name);
            }
        }

        [Test]
        public void Orchestra_UsesTheGmOrchestraLayout()
        {
            var kit = Kits().Single(k => k.name.Contains("Orchestra"));
            Assert.AreEqual(35, Key(kit, GeneralMidiPercussion.AcousticBassDrum));
            Assert.AreEqual(27, Key(kit, GeneralMidiPercussion.ClosedHiHat));
            Assert.AreEqual(29, Key(kit, GeneralMidiPercussion.OpenHiHat));
            Assert.AreEqual(57, Key(kit, GeneralMidiPercussion.CrashCymbal1));
            Assert.AreEqual(30, Key(kit, GeneralMidiPercussion.RideCymbal1));
        }
    }
}
#endif
