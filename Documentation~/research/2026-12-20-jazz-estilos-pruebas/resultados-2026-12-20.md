# JAZZ-ESTILOS-1 · resultados de la página de oído (2026-12-20)

```
JAZZ-ESTILOS-PRUEBAS
A ✓ Blues mayor · tres acordes o bebop — A funciona muy bien como base de blues básica, B funciona excelente como un nivel superior
B ~ Blues de bebop · 12 compases o comprimido en 8 — más o menos, suena mucho más a jazz. creo que blues debería generar en 12 measures
C ✓ Blues menor · final clásico o final de «Footprints» — El clásico funciona bien, el B también, pero no suena clásico, puede ser una variación perfectamente
D ✓ Rhythm changes · hoy o cuartas — Se entienden y suenan genial. Ambos deberían existir como opciones de bebop
E ✓ Rhythm changes · un golpe por tiempo o charleston — Pffffff B es maravilloso. Por favor, agreguémoslo. A está bien. B perfectamente puede ser un nivel superior o una variación
F ~ Balada tipo Misty · hoy o cuartas — Ambos funcionan muy bien
G ✓ Balada tipo Blue in Green · hoy o cuartas — Si, me gusta como para pedir partes de 10. Hay que tener las posibilidades siempre.Cuartas SI. También me gusta mucho A
H ✓ Vamp de soul jazz ✦ · patrón de un compás o riff de dos — A genial, B aún mejor, debería ser un nivel superior
I ✓ tipo Cantaloupe · sube solo el piano o bajo y batería responden — A está genial, B también y puede se run nivel superior de conexión
```

## Lectura ✦ IA

- **Entran los cuatro estilos.** El blues va en 12 compases (la versión de 8 se descarta) y la balada puede pedir 10.
- **Niveles o variaciones:** blues de tres acordes → bebop (A) · un golpe por tiempo → Charleston (E) · patrón de un compás → riff de dos (H) · sube el piano → responde la banda (I, conexión). Variación sin nivel: final de Footprints (C). Cuartas y terceras siguen siendo posibilidades (D, F, G).
- **Los dos ~:** en B, el formato de 8 compases; F dice «ambos funcionan muy bien», así que se lee como que valen las dos.

## En el juego (2026-12-20)

Suite EditMode en verde (dicho por Claudio). Batería `jazz-estilos-1`: 6 ✓ 1 ~; notas completas en `ALWTTT25/Docs/planning/active/modos-relativos/jazz-estilos-1.results.json`.

- **Charleston a 200:** «Maravilloso… de las cosas favoritas que ha generado el motor».
- **Sospecha de tempo (prueba 2):** los acentos caen exactos en la rejilla (medido en ticks). En esa prueba el bombo marcaba cada cambio adelantado y el bajo podía seguirlo, cosa que la página no hacía. Hipótesis sin oír: prueba 1 de la batería 2.
- **Ziggy en el blues (1 y 3) y en los 10 compases (6):** no resuelve. Causas: la batería usaba Rise Up, que sube hasta el final; y el blues acaba en V7, así que el motor no podía cerrar en la tónica.
- **Soul (7):** gustan los dos, pero no se distingue bien la diferencia: A repite un compás; B, una frase de dos.

## Batería 2 (2026-12-20): 5 ✓, suite en verde

```
JAZZ-ESTILOS-2
1 ✓ Charleston, who moves early — Todo OK
2 ✓ Three-chord blues — Prefiero B en este caso, mucho mejor.
3 ✓ Bebop blues — Muy bien B! A también funciona. Nota: Esta voz no le pega a blues, hay que cambiar el profile
4 ✓ Minor blues, Footprints ending — B gusta más, A tmb funciona
5 ✓ Ten bars that close — A me gusta mucho, pero no el cierre. B es mucho mejor en eso.
```

- Entran el cierre en casa y el fraseo en tres líneas para el blues, y dos frases de cinco compases para los 10.
- Con Charleston, bajo y bombo en el tiempo (B de la prueba 1; la nota no detalla la preferencia).
- Pendiente: `VoiceProfile_Swing_rasposa` no le pega al blues; buscar otra voz.

## Batería 3 (2026-12-20): 3 ✓, suite en verde

- **After Hours a 100 BPM funciona.** Claudio: 100 es el límite inferior normal; por debajo, solo con cartas específicas.
- **Soul Riff:** valen las dos figuras, y el riff de dos compases «está genial».
- **Voz del blues:** mejor Crooner que Rasposa, pero ninguna convence del todo. Pendiente: armar un perfil propio.

## Gigs de prueba (2026-12-20)

```
6 PASS
7 PASS, aunque puede que esté demasiado rápido
8 PASS, genial
Recetas: A y C están bien. Dejémoslas como opciones por ahora
```

- **Tempo en el gig (consola):** blues 130 BPM, soul 170, balada 120. El soul se había aprobado a 108.
