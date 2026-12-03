# CONEXION-1 · Resultados de oído y del gig (2026-12-02)

Material de apoyo, no autoridad. Dos baterías en el Banco de cartas (cartas reales, voz de Zig) y una prueba en un gig. Suite de EditMode en verde (Claudio, durante la sesión; los cambios posteriores al último pase están listados al final).

## 1. `CONEXION-ESCALERA` (voz y bajo, `juego-escalera.json`): 9 ✓ · 2 ~ · 1 ✗

En cada prueba A y B llevan las mismas cartas; solo cambia `bench conn=`.

| N | | Prueba | Comentario de Claudio (literal) |
| --- | --- | --- | --- |
| 1 | ~ | Blues · they start to listen | No se notan los respiros |
| 2 | ✓ | Blues · question and answer | Maravilloso. Más de esto. |
| 3 | ✓ | Blues · the bass echoes the voice | Si, creo que funciona como peldaño de conexión |
| 4 | ✓ | Funk · they start to listen | Me gusta más, pero la diferencia es sutil. Me parece importante estudiar cómo podemos mejorar la voz de Ziggy con los parámetros de Pink Trombone. |
| 5 | ✓ | Funk · question and answer | De esto se trata. Más de esto. |
| 6 | ✗ | Funk · the bass echoes the voice | En este caso no siento que suba, siento que baja, porque la melodía es plana y por lo tanto el bajo también |
| 7 | ✓ | Balada · they start to listen | 100% B |
| 8 | ✓ | Balada · question and answer | B all the way |
| 9 | ~ | Balada · the bass echoes the voice | Si funciona, pero creo que así de lento es mejor no callar para los fills, o se siente mucho el silencio |
| 10 | ✓ | RiseUp · disco · secondary dominants · the whole range | Si. Más de esto. |
| 11 | ✓ | Showtime · latin son · Andalusian · the whole range | YEAH |
| 12 | ✓ | Grito · hip-hop · Phrygian · the whole range | Suena un poco a enredo, pero no está mal. El grito no me convence, me gustaría mejorar los perfiles de Zig |

## 2. `CONEXION-BANDA` (bajo, acordes y batería a mano, `juego-banda.json`): 9 ✓ · 2 ~ · 1 ✗

Cada peldaño montado con ajustes que ya existen (tabla en `build_banda.py`). La figura de cada carta y el empuje de los acordes van iguales en A y B (D7 = A).

| N | | Prueba | Comentario de Claudio (literal) |
| --- | --- | --- | --- |
| 1 | ✗ | Funk · they start to listen | Hay diferencia pero demasiado, demasiado sutil. La noto pero porque se que existe, si no, no se nota. |
| 2 | ✓ | Funk · they share the hits | Si, aquí si se nota la diferencia y suena muy bien B. |
| 3 | ~ | Funk · as one | No se nota mucho la diferencia |
| 4 | ✓ | Rock · they follow the push | Muy muy bien. Más de esto. |
| 5 | ✓ | Rock · the drums announce it | Maravilloso. Más de esto. Esto está muy bien. Por cierto, me gusta mucho la progresión. |
| 6 | ✓ | Rock · as one | Está perfecto. La batería si suena protagonista, pero es la idea. Con más protagonismo, que destaque más. |
| 7 | ✓ | Latin son · they start to listen | B es mejor. Nada muy especial. |
| 8 | ✓ | Latin son · they share the hits | Si, se entiende. Muy bien, más de esto. Se nota conexión y protagonismo. |
| 9 | ~ | Latin son · as one | Suma, no satura, pero no se nota suficiente "avance" entre ellos. |
| 10 | ✓ | Blues · nobody listens vs everybody does | Si, excelente! Más de esto. |
| 11 | ✓ | Grito · funk · from nothing to conversation | Muy bien, me gusta mucho. |
| 12 | ✓ | RiseUp · disco · from listening to as one | Si, se siente como salto y está muy bien |

La progresión de las pruebas 4–6 que le gustó: `Prog_Modal_Mixo_SweetHome`.

## 3. En un gig (mazo fijo `conexion1-smoke`, semilla 655931081, F5 `conexion.nivel`)

Mazo: Default Mode, Root Line, Wormus Major, Rise Up (×4). Cuatro gigs.

- **1 → 2:** «genial! Se nota muchísimo la diferencia, me gusta mucho».
- **2 → 3:** el eco se entendía, pero no destacaba más que el 2: la carta Root Line calla en el fill y el eco quedaba cortado (bajo hasta el tiempo 28 de 32). Pidió pregunta y respuesta completa. **Arreglado:** el eco que pide el nivel es entero. Repetido: «Piso 3 PASS, el eco suena entero» (bajo hasta el tiempo 32).
- **Cambio de nivel a mitad de canción:** no entraba; el loop sin cartas nuevas repetía los bytes guardados. **Arreglado** en `CompositionSession` (ALWTTT): «Test del loop exitoso».
- La semilla fijada funcionó (cabecera del log de composición); en la consola no se ve porque el filtro de logs oculta `[Session]`.

## Lectura (del agente, no autoridad)

- **Voz y bajo:** 0→1 y 1→2 funcionan en todas las bandas, en el Banco y en el gig. El eco no es siempre un peldaño más: con una melodía plana baja (6 ✗) y con mucho movimiento se enreda (12). Pide protagonismo alto de la voz: D6.
- **El empuje es una escalera entera** (Rock 4–6): seguirlo → la batería lo anuncia → crash en cada cambio. Queda como está.
- **«Reforzar» no es un peldaño audible** (Funk 1 ✗; Son 7 «nada muy especial»). El nivel 1 de acentos debe traer golpes nuevos, pocos.
- **El nivel 3 de acentos no avanza lo bastante** (3 ~, 9 ~): entrar y cerrar el fill juntos no basta. Hace falta motor nuevo (unísono exacto, fill de batería en el turno).
- **Crash en cada cambio:** Claudio lo oye como protagonismo de la batería y le gusta. Candidato a pasar al eje de protagonismo cuando ese eje cambie la música.
- **En lento, callar en el fill deja demasiado silencio** (escalera 9): ajuste de la respuesta según el tempo, sin hacer.
- **La voz** (respiros, perfiles de Zig, el Grito): sesión de voz, `ALWTTT25/Docs/planning/active/ARRANQUE_voz_acento_respiro.md`.

## Decisiones tomadas (Claudio, 2026-12-02)

- **Alcance:** toda la banda, no solo voz y bajo («que todos se escuchen y conversen entre todos»).
- **D1** se disuelve: cada mano sube la conexión de los músicos que contiene.
- **D2** (de dónde sale el nivel): el nivel de la mano como destino, sin conectar; se decide con Matías en ECON-3b.
- **D3** piso: el nivel solo suma a lo que la carta ya hace.
- **D4** una línea en la descripción de la mano.
- **D5** ahora solo lo invisible (caché y F5).
- **D6** eco condicionado, aplazado a la rebanada 4.
- **D7** el nivel gobierna a quien sigue, no el estilo de la carta.
- **D8** cuatro peldaños (0–3).
- **Tres dimensiones de la composición:** protagonismo, conexión y estilo (`planning/active/IDEA_niveles_de_coordinacion.md`).

## Sin verificar en Unity al cerrar

- El eco entero y la recomposición del loop: oídos por Claudio en el gig, pero la suite no se corrió después de esos dos cambios (tests tocados: `Connection_ResolvesTheBlocksOfBothCards`, `Connection_EachLevelSoundsLikeTheCardsThatSayTheSame`).
- El botón «Quitar KO» (F12 ▸ Stats) y el texto flotante del nombre de la carta apagado.

---

# Rebanada 3 (2026-12-03): el nivel mueve a toda la banda

Código: `BandConnectionTable` (Orquestación §5.7). Oído sobre ALWTTT `d8559f2` con los cambios de la rebanada sin commitear; el commit del paquete y el de ALWTTT de esta rebanada son los que llevan este mismo apartado. Suite EditMode en verde (Claudio, 2026-12-03), con los 17 tests de `BandConnectionTableTests`.

## 1. Banco (`juego-r3.json`, CONEXION-R3; recetas solo con estilo y `bench conn=`)

| # | Res. | Prueba | Nota de Claudio |
| --- | --- | --- | --- |
| 1 | ✓ | Funk · 0 → 1 | |
| 2 | ✓ | Funk · 1 → 2 | |
| 3 | ✓ | Funk · 2 → 3 | |
| 4 | ✓ | Rock · 0 → 1 (el empuje) | «Me gusta más B.» |
| 5 | ✓ | Rock · 1 → 2 | «Sí se nota la preparación.» |
| 6 | ✓ | Rock · 2 → 3 | |
| 7 | ~ | Funk · nivel 1: A (uno por compás) vs B (umbral 0.9, tope 2) | «Son muy diferentes. El B es más simple, notas más planas, pero se nota que se escuchan. A también se nota, pero el bajo se luce más. ¿Podría ser misma conexión, diferente protagonismo?» |
| 8 | ~ | Funk · nivel 1: A vs C (solo en los platos) | «A para un nivel superior a C.» |

## 2. Gig (mazo fijo `conexion1-smoke`, semilla al azar 402766959, F5 Piso 1 → 2 → 3)

PASS. «Nivel 1 es "normal", nivel 2 el bajo destaca más y se nota que se escuchan, nivel 3 el bajo responde de verdad, como una conversación.» El log confirma la recomposición en cada salto (`[CONEXION-1] Parte 0: … se recompone este loop`).

## Lectura y decisiones

- **La escalera funciona para toda la banda** solo con el nivel, sin claves a mano: los seis peldaños ✓ en Funk y Rock. El «reforzar» de CONEXION-BANDA 1 (✗) queda resuelto con el nivel 1 de golpes nuevos.
- **R3 se queda en A** (la tabla no cambia). B y C no pierden: B suena como el mismo nivel con **menos protagonismo** del bajo, y C como un peldaño por debajo de A. Los dos son material para cruzar conexión y protagonismo (rebanada 4 o el eje de protagonismo), no para sustituir a A.
- El nivel 3 de acentos, que en CONEXION-BANDA 3 era ~, ahora se oye como peldaño (3 ✓; en el gig, «el bajo responde de verdad»).
