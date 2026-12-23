// Las tres voces de Paleta_Swing (Scat Cat), con los nombres del taller. Copiadas de los .asset el 2026-12-23.
// tr = octava en la que canta (transposeSemitones; el juego además recoloca por tesitura).
const VOCES = {
  clara:   { looseness: .12, vibratoDepth: .5, vibratoSpeedHz: 5.8, vibratoDelay: .25, vibratoRamp: .4, brightness: .55, tensLo: .45, tensHi: .66, minLoudness: .15, tracto: 44, aire: 1, growl: 0, aspereza: 0, saturacion: 0, scoop: .6, scoopMs: 70, caida: .5, glideMs: 0, ataque: 0, legato: .45, pitchLead: .06, vocalBase: "a", transpose: 0, gain: .92, tes: [57, 72] },
  crooner: { looseness: .18, vibratoDepth: 1.4, vibratoSpeedHz: 4.8, vibratoDelay: .4, vibratoRamp: .4, brightness: .35, tensLo: .35, tensHi: .55, minLoudness: .15, tracto: 48, aire: 1.4, growl: 0, aspereza: 0, saturacion: 0, scoop: 1, scoopMs: 120, caida: 0, glideMs: 140, ataque: 0, legato: .8, pitchLead: .06, vocalBase: "a", transpose: 0, gain: .9751, tes: [55, 70] },
  rasposa: { looseness: .15, vibratoDepth: .6, vibratoSpeedHz: 6, vibratoDelay: .35, vibratoRamp: .4, brightness: .32, tensLo: .78, tensHi: .95, minLoudness: .55, tracto: 52, aire: 2, growl: 1, aspereza: .6, saturacion: .3, scoop: 0, scoopMs: 90, caida: 1.5, glideMs: 0, ataque: .15, legato: .7, pitchLead: .06, vocalBase: "u", transpose: 0, gain: 1.2145, tes: [43, 57] },
};
if (typeof module !== "undefined") module.exports = { VOCES };
