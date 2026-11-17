# ARRANQUE — BATERÍA-SOLO-2: el solo de batería en el Taller de batería

Modo: AUTHORING TOOLS (ALWTTT `Docs/reference/taller-bateria/` y la copia en la web
privada). Después de la demo; no es necesario para ella (Claudio, 2026-11-17).

## Qué

Paridad JS = C# del solo de BATERÍA-SOLO-1 en la vista «Parte con fills» del Taller:
casilla «Solo», forma (Semilla / Groove + fills / Encadenados / Trading), carácter
(Semilla / cinco), medio tiempo sobre N BPM. Mismo hash (`Fmix32`, claves `solo|…`)
para que la misma semilla dé el mismo solo en el taller y en el juego.

## Ojo

- El README del taller avisa: hay **tres copias del motor de fills** (artefacto,
  web y la del taller). Las tres a la vez, o decidir antes cuál es la fuente.
- Los mapeos de kit cambiaron (D-KIT-1): toms en 45/50, más aro, palmas, floor toms,
  toms medios y campana; Orchestra con disposición de orquesta.

## Fuente de verdad

`Runtime/CoreScripts/Composition/DrumFillPlanner.cs` (PlanSolo, SoloPhrase, SoloCadence,
ResolveSoloShape/Variant, HalfTimeResolution) y SSoT de ritmo §3ter.1.

## DoD

Paridad en N casos (semilla × forma × carácter × medio tiempo) contra un volcado del C#;
Claudio oye el solo en el taller.
