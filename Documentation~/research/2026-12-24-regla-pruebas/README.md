# REGLA-VOZ-0 · Ziggy canta con regla (página de oído)

Página: https://claude.ai/artifact/Y5hipzpw5XSUFf9RMUv9DA (slug `fbb35e6c-e137-4232-84e3-3cc76985b759`, privada). Sale de los casos J y K de ESPEJO-0: «Me da curiosidad saber cómo sonarían este tipo de melodías con la voz de Ziggy. Incluso podríamos aprovechar Doble Armonía para cartas a dos voces matemáticas» (Claudio, 2026-12-24).

Ocho casos, cada uno con su camino a las cartas (propuesta). Una voz: terceras o cuartas (A), cuartas con pausa (B), motivo con sorpresa (C, la lista de `../2026-12-24-temas-y-giros.md`, punto 4) y ejercicio de voz (D). Dos voces: paralelo (E), canon (F), espejo (G) y tres contra cuatro (H).

- Voz: motor del Taller de melodías con el perfil «clara» de Scat Cat y dicción 0,6 (`../2026-12-23-scat-pruebas/parche.py`). Segunda voz con las sílabas de cada nota y estéreo ±0,6, como Doble Armonía.
- `node check.js && python build.py`, y luego `for c in AB CD EF GH; do node smoke.js $c & done; wait` (canta de verdad cada pista y mide si suena y afina).
- Medido: 8 casos, 0 avisos. El canon a un compás da cuartas y quintas (14 % de tritono); el espejo dentro de la escala da un 27 % de segundas.
