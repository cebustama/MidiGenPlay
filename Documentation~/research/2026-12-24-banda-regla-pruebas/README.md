# BANDA-REGLA-0 · La banda en la misma regla (página de oído)

Sale de REGLA-VOZ-1 («dónde más podemos llevar esto?», Claudio, 2026-12-24). Página: https://claude.ai/artifact/ML6r9nkGZHa8gLbMN5bsnk

Siete casos: ráfagas (A), C2 marca la cuenta (B), Conito en canon (C), Sibi en espejo (D), entran de uno en uno (E), la banda contesta en la pausa (F) y el encuentro (G). Cada uno dice qué cartas, de quién y en qué orden.

**El encuentro (G).** Ziggy cambia cada 3 semicorcheas, Conito cada 4 y Sibi cada 5: coinciden cada 60, quince tiempos. En B, las cuentas se colocan hacia atrás desde el compás 8 para que caigan ahí. En el juego haría falta que la cuenta siguiera de un loop al siguiente (sin comprobar).

**Comprobado:** `check.js`, 7 casos y 0 avisos (registros, solapes, pausas de la voz, encuentro en el tiempo 28); `smoke.js`, los siete casos cantados y tocados con audio simulado; vista en Chrome. Contestada el 2026-12-24: `resultados-2026-12-24.md`.

`node check.js && python build.py`, y luego `for c in A B CD EF G; do node smoke.js $c & done; wait`. La página reutiliza la de `../2026-12-24-regla-pruebas/`.
