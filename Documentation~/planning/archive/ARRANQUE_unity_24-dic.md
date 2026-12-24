# Arranque · Probar en Unity lo del 24 de diciembre

Planning, no autoridad. Es la guía para Claudio y el punto de partida de la próxima sesión. Las fichas están en «Pendientes por probar».

**Cerrada el 2026-12-24:** todos los pasos hechos y el gig aprobado. Antes, a las 14 h: pasos 1 a 5 hechos: suite 1316 de 1316, 56/56, batería nueva 10 ✓ y 2 ~, batería del bajo 6 ✓ y 2 ~. Tras un arreglo del bajo quedan la suite otra vez, `bajo-linea-2.json` (4 pruebas) y el 6, el gig.

## Orden

1. **Abrir ALWTTT y esperar a que compile.** Un error rojo se copia y se para ahí.
2. **Suite:** Test Runner ▸ EditMode ▸ Run All. Nuevos: `BassLinePlannerTests` y `Resolve_Accidental_MovesOneSemitone_AndMarksTheNote`.
3. **Crear los borradores:** `ALWTTT ▸ Borradores ▸ 1`. La consola dice `[BORRADORES] Hecho: 56/56` (27 del 22-dic y 29 nuevos).
4. **Batería nueva, 12 pruebas:** Card Bench ▸ Test battery ▸ `ALWTTT25/Docs/planning/active/borradores/bateria-conocidas-y-regla.json`, con «▶ with voice». Después, `ALWTTT ▸ Borradores ▸ 2`.
5. **El bajo que canta, 8 pruebas:** `ALWTTT25/Docs/planning/active/bajo-linea/bajo-linea.json`.
6. **Gig del bajo:** `ALWTTT ▸ Sesiones ▸ BAJO-LINEA-1 ▸ 1`, y cargar `bajo-linea-gig.prueba.json`. Al acabar, quitar la prueba.

Con poco tiempo: 1, 2, 3 y las pruebas 1, 3, 6, 8 y 9 de la batería nueva.

## Qué se puede oír y qué no

| Aprobado el 24-dic | En Unity |
| --- | --- |
| Folía, quintas, lamento, himno, Grieg | Sí, como progresión y melodía escritas. Las cartas «Tema» no existen |
| Espejo suave y extraño | Sí, escritos de antemano. Reflejar la canción que suena, no (ESPEJO-1) |
| Funk al revés, Invert() | Sí, como patrones. La carta que lo hace sobre lo que suena, no |
| Canto en terceras y cuartas, al doble, con vuelta | Sí, a una voz |
| Canon, voz en espejo, tres contra cuatro | **No.** La segunda voz del juego canta con las sílabas y el momento de la primera |
| Conito roba el tema de Grieg | **No.** El bajo no admite melodías escritas |
| Ráfagas y la banda en la misma regla | **No**, aprobado el 24-dic; se programa en CANTO-1 |
| Giros automáticos, mando del Tema sobre los acordes, Agotar | **No**, falta programarlo (GIROS-1, TEMA-1) |

## Verificado fuera de Unity

Compilan los cinco ensamblados con el compilador de Unity. Los analizadores del juego leen los 14 juegos de acordes, las 12 melodías (en tres tonalidades) y los tres ritmos igual que en las páginas. **Sin comprobar:** que el menú 1 cree los assets (nunca se ha ejecutado), los tests que piden Unity y cómo suena.

## Después

«continuemos» lee los resultados de Unity y abre **CANTO-1** (`ARRANQUE_canto.md`).
