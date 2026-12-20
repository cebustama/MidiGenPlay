# JAZZ-ESTILOS-1 · página de oído (2026-12-20)

Material de apoyo, no autoridad. Nueve casos: blues (A–C), rhythm changes (D–E), balada (F–G) y soul jazz (H–I). **Oída el 20-dic: 7 ✓, 2 ~** (`resultados-2026-12-20.md`). Página: https://claude.ai/artifact/Kw3b92ZRS81SEQ6k1AES1p

- **Acordes:** de las fichas de `Music Lab/Biblioteca/jazz/` (*Billie's Bounce*, *Footprints* en 4/4, *Oleo*, *Misty*, *Blue in Green*, *Cantaloupe Island*), con los colores reducidos a la familia. Son propuesta ✦ IA el blues de 8 compases (`bebop8`) y el vamp de soul (`soul`).
- **Motor:** usa `cuartas.js` de `2026-12-18-cuartas-pruebas` (A «hoy» y cuartas de 4 notas). El patrón de pasos de H lleva los valores de `ChordStepPattern`.
- **Piden código:** E (Charleston: `StepPattern` solo atresilla semicorcheas, no corcheas) e I (que bajo y batería respondan al deslizamiento, JE-4).
- **12 y 10 compases:** la parte del juego dura 8 por defecto (`SongConfigBuilder`, `musica.compases`) y la progresión se corta ahí. Lo deciden B y G.

Construir: `node check.js && python build.py && node smoke.js`.
