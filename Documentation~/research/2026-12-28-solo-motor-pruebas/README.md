# SOLO-3 · Los personajes, compuestos por el motor (página de oído)

Material de apoyo, no autoridad. Página: https://claude.ai/artifact/WPt4BibTCcbnsMfUwvjy2f. **Contestada el 2026-12-28:** `resultados-2026-12-28.md`. Sigue a SOLO-2 (`../2026-12-28-solo-caracteres-pruebas/`).

**Decide:** si `SoloCharacterPlanner` (paquete, `Runtime/CoreScripts/Composition/`) entra en el juego así o hay que afinar sus reglas. A a E comparan la frase escrita y aprobada con las semillas 1 y 2 del motor, sin elegir; F prueba tres personajes en do mayor; G, un solo que cambia de personaje a la mitad.

**Cómo está hecho:** `cd notas && dotnet run -c Release escribir` (el planificador real; sin `escribir`, solo comprueba). El Funk ha cambiado desde esta página → `python render.py` (sonidos de SOLO-2) → `python build.py` → `node smoke.js`.

**Comprobado:** con 2.000 semillas por personaje y modo, ninguna nota se solapa ni se sale del solo, y la segunda mitad nunca queda por debajo de la primera. En Chrome suenan las 20 versiones y la vuelta del bucle casa.

**Límites:**

- Al hacer la página, el planificador no estaba conectado; se conectó después, el mismo día. Faltaba: elegir personaje en la carta, un sonido por personaje en `SoloSynthDsp` (hoy tiene uno), varias voces para el eco y la segunda voz, y el registro de cada uno (`SoloSynth` lleva todo solo a do5, y Monstruo es grave).
- Solo 4/4.
- Repertorio desigual: 427 solos distintos de Monstruo en 2.000 semillas; Flotante y Funk casi no se repiten. El riff de Funk está escrito en cinco ritmos fijos.
