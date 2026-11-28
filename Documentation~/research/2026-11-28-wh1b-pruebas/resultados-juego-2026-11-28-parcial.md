# WH-1b · Pruebas en el juego: resultados parciales (2026-11-28)

Claudio hizo las pruebas 1–5 de `juego.html` en el Banco de cartas. La prueba 6 no se pudo hacer porque faltaba `WH1b_01`: el script *ALWTTT ▸ Sesiones ▸ WH-1b* no se había ejecutado. No existe la carpeta `Assets/Dev/TestCards/WH1b` y el log no tiene la línea «[WH-1b] Listo».

El paquete compila y el plan funciona en el juego. El Editor.log muestra `WH-1b harmonic rhythm … pushed=7/8` en los acordes y `follows the harmonic rhythm: pushed=7/8` en el bajo.

```
1 ~ Semitono — Me refería a con batería QUE COMPLEMENTE la entrada sincopada. Actualmente la batería en B sigue el ritmo normal. No suena mal, pero no es lo que me refería.
2 ~ Tercera menor — Lo mismo
3 ~ Pop — Mismo, suena muy bien B y se distingue de A, pero no es lo que me refería de la batería.
4 ✓ ii–V–I — muy bien.
5 ✓ Core Minor (progresión real) — Bien. Se me ocurre otra opción para destacar la síncopa: el bajo podría tocar una nota muerta el beat anterior a la entrada y luego la nota acompañando la entrada "temprana" del acorde, que sería lo mismo que se podría hacer con el kick de la batería por ejemplo.
```

## Lectura

- **1–3 (~):** el empuje suena bien y se distingue de A. Lo que falta es que la batería lo acompañe: que el bombo o el crash caigan con el acorde adelantado. Eso es **WH-1d** (la batería lee el plan), que ya estaba previsto. No hay que cambiar nada en WH-1b. Con «con batería» se quería decir esto, no solo que sonara la batería.
- **4–5 (✓).**
- **Idea nueva de Claudio (prueba 5):** antes del empuje, el bajo toca una nota muerta (ghost) en el tiempo anterior y luego la nota con el acorde adelantado. Lo mismo vale para el bombo. Va a WH-1d como opción del plan, compartida por el bajo (ghost) y la batería (kick). Propuesta: un campo `pickupGhost` en `Entry`, o un `HarmonicRhythmSettings.lead = Off|Ghost`, que coloca la nota muerta en `at − 1` con velocidad baja.
- **Banco de cartas:** Claudio pide la interfaz solo en inglés (ya lo había pedido antes) y las filas agrupadas en categorías que se pliegan. Se hace en ALWTTT.

## Pendiente

- Ejecutar el script de WH-1b y seguir desde la prueba 6.
