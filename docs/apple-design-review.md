# Revisión de diseño Apple — Veqlo Quick 1.2 / 1.3

Revisión de las versiones 1.2 (publicada, `main` 6de9918) y 1.3
(`design/1.3-native-sheet`, 0f6ad70) contra las 17 secciones de la skill
**apple-design** de **Emil Kowalski** (licencia MIT):
<https://aiforui.dev/skills/apple-design>

> Crédito: el marco de esta revisión —springs con damping/response,
> interrumpibilidad, velocity handoff, materiales, tipografía óptica— viene de
> esa skill, que a su vez destila las charlas de diseño de Apple (sobre todo
> *Designing Fluid Interfaces*, WWDC 2018). Aquí solo se aplica a Quick.

## Veredicto en una frase

La 1.2 y la 1.3 copiaron la **foto** de Apple (paleta agrupada, píldoras,
switch verde, radios concéntricos) pero no el **comportamiento**: en todo el
código de la 1.3 no hay ni una sola animación. Cada cambio de estado es un
setter instantáneo de un `Trigger` de WPF, así que la interfaz no responde, no
se mueve y no se puede interrumpir — justo lo contrario de la idea central de
la skill: *el movimiento empieza desde el valor actual en pantalla, hereda la
velocidad del usuario y se puede agarrar y revertir en cualquier instante*.
Por eso se veía "tipo Apple" en captura y se sentía muerta en la mano, y por
eso tres rondas de mockups estáticos no arreglaron nada (§17).

Lo que sí está bien y hay que conservar: fuente del sistema con tamaños
ópticos (Segoe UI Variable Display/Text/Small), un solo acento violeta,
estimación de tamaño honesta con feedback inmediato ("Estimating size…"),
cancelación real entre archivos, original intacto, foco de teclado visible,
nombres de accesibilidad, y la barra de acciones flotante como única capa que
flota sobre el contenido.

---

## Las 17 secciones, una a una

### 1. Response — matar la latencia ❌ (parcial)

- ✅ El botón primario cambia de color en `IsPressed`, es decir, en el
  pointer-down, no al soltar.
- ❌ Pero no hay `scale(0.97)`: el feedback es solo un cambio de color plano,
  sin la compresión física que la skill pone como ejemplo canónico.
- ❌ El segmented y el switch no dan **ningún** feedback al presionar: todo
  ocurre en `Click` (al soltar). Entre el down y el up la UI está muerta.
- ❌ La estimación espera 350 ms de debounce antes de calcular; el texto
  "Estimating size…" salva el feedback, pero el número llega tarde y entra de
  golpe (ver §11/§12).
- **Arreglo:** press feedback con spring en pointer-down en todo lo tocable
  (scale 0.97, damping 1.0, response 0.25), y que segmented/switch empiecen a
  moverse en el down, no en el click.

### 2. Direct manipulation — tracking 1:1 ⚠️

- ✅ El slider sigue al puntero 1:1 con captura de ratón
  (`ModernSliderControl`, `CaptureMouse`).
- ❌ Pero ignora el offset de agarre: `UpdateFromMouse` centra el thumb en el
  puntero (`mouseX - 12`) aunque lo hayas agarrado por el borde. La skill lo
  marca como lo que "rompe la ilusión inmediatamente".
- ❌ No se guarda historial de velocidad: al soltar no hay nada que entregar
  al spring (§5), porque no hay spring.
- ❌ La rueda y el teclado cambian el valor a saltos secos, sin suavizar.
- **Arreglo:** respetar el grab offset, registrar velocidad, thumb que crece
  al agarrar (scale ~1.15 con spring) para telegrafiar el agarre (§8).

### 3. Interruptibility ❌ — el incumplimiento mayor

Nada es interrumpible porque nada se mueve: el knob del switch salta de
izquierda a derecha cambiando `HorizontalAlignment`, el segmento seleccionado
cambia de fondo en un frame, los estados de la ventana
(opciones → procesando → completado) se sustituyen con
`_contentStack.Children.Clear()` y reconstrucción total. No existe el
concepto de "valor actual en pantalla" desde el que redirigir.
**Arreglo:** un motor de springs propio (WPF no trae springs con
damping/response) que anime desde el valor de presentación y conserve la
velocidad al re-objetivar. Todo lo demás cuelga de esto.

### 4. Behavior over animation — springs ❌

Cero springs, cero `Storyboard`, cero `DoubleAnimation` en 1.2 y 1.3. La
skill es explícita: una animación pre-guionizada con duración fija no puede
responder a input nuevo; un spring sí. Valores de partida para Quick:

| Interacción | Damping | Response |
| --- | --- | --- |
| Press / release de botón | 1.0 | 0.25 |
| Indicador del segmented | 0.85 | 0.35 |
| Knob del switch | 0.8 | 0.3 |
| Thumb del slider (escala) | 0.8 | 0.3 |
| Entrada de ventana (materialize) | 1.0 | 0.4 |
| Barra de progreso | 1.0 | 0.4 |
| Éxito / check | 0.7 | 0.45 (único rebote permitido: hay "momentum" emocional) |

Regla: damping 1.0 por defecto; rebote solo cuando el gesto traía momentum.

### 5. Velocity handoff ❌

No hay gestos con velocidad que entregar: el switch no se puede arrastrar, el
segmented no se puede deslizar, el slider se suelta en seco. La costura entre
arrastrar y animar ni siquiera existe.
**Arreglo:** switch arrastrable 1:1; al soltar, el spring del knob arranca con
la velocidad exacta del dedo/ratón.

### 6. Momentum projection ❌

Sin flicks no hay proyección. Aplica al switch arrastrable: el estado final se
decide por el punto proyectado `actual + (v/1000)·d/(1−d)` con d≈0.998, no
por el punto de suelta. Un flick corto debe completar el toggle aunque no
cruce la mitad.

### 7. Spatial consistency ❌

- La ventana aparece centrada en pantalla (`CenterScreen`), sin relación
  espacial con el archivo ni con el menú contextual de Explorer que la invocó.
- El estado "completado" sustituye todo el contenido: no emerge del botón
  primario que lo causó ni sale por donde entró.
- La miniatura aparece de golpe cuando termina de cargar en segundo plano.
**Arreglo:** entrada materialize desde escala 0.96 + blur (anclada al centro
de la ventana, que es su origen real), crossfade con leve desplazamiento
entre estados en la misma dirección, miniatura que se materializa al cargar.

### 8. Hint in the direction of the gesture ❌

Ningún estado intermedio telegrafía el resultado: el switch no se estira al
presionarlo (el gesto iOS clásico), el thumb no crece, el segmento no se
desplaza hacia el destino. **Arreglo:** stretch del knob al presionar, thumb
que crece, indicador que viaja (no que teletransporta).

### 9. Rubber-banding ❌

El slider se detiene en seco en los extremos (`Math.Max/Min`). No hay
resistencia progresiva en ningún borde. Es menor en una ventana de escritorio,
pero el slider y el switch arrastrable deberían resistir con la fórmula de la
skill en vez de chocar contra una pared.

### 10. Gesture design details ⚠️

- ❌ Objetivos por debajo de 44 pt: segmentos de 34 de alto, botones de 40,
  switch 51×31, botón fantasma de 36. En ratón se perdona; en pantalla táctil
  de Windows, no.
- ⚠️ Cancelar arrastrando fuera funciona (lo da WPF), pero sin feedback visual
  de retorno — el scale debería recuperarse con spring al salir.
- ✅ Sin delays de desambiguación: no hay doble-tap que pagar.

### 11. Frame-level smoothness ⚠️

- ❌ `DropShadowEffect` en knob, thumb, foco y barra flotante: en WPF los
  efectos fuerzan render por software de la subárbol y son la causa clásica de
  tirones. Si se anima algo con sombra, se anima mal.
- ❌ La barra de progreso cambia `Width` (propiedad de layout) a saltos por
  archivo; debería animar un transform con spring y no provocar relayout.
- **Arreglo:** animar solo `RenderTransform` y `Opacity`; sombras estáticas y
  mínimas, nunca sobre elementos que se mueven cada frame.

### 12. Materials & depth ❌

- La barra flotante es **opaca** (`BrushFloating` sólido). Es una cápsula con
  sombra, no un material: no hay translucidez, no hay blur de lo que pasa por
  debajo, no hay borde superior luminoso que simule la luz rozando el cristal.
- La cabecera no es material: es el fondo plano con un título de 21 pt y la
  miniatura metida en una tarjeta agrupada más.
- Las tarjetas agrupadas de la 1.3 (y las seis tarjetas de formato de la 1.2)
  aplanan la jerarquía: todo es superficie, nada es contenido. La dirección
  v3 lo corrige: superficie plana, secciones separadas por hairlines a todo
  ancho, y el único material de verdad es la cabecera (miniatura desenfocada
  detrás) + la barra flotante translúcida.
- Nada "se materializa": ni blur+escala al entrar, ni scroll-edge fade.
**Arreglo:** en WPF el backdrop-blur real exige Acrylic/DWM o fingirlo con la
miniatura desenfocada pre-renderizada (barato y honesto); borde superior
luminoso de 1 px; sombra profunda solo en la capa flotante.

### 13. Multimodal feedback ⚠️

En escritorio no hay háptica y el sonido sobra, pero la regla de causalidad
sí aplica: el éxito debería confirmarse en el mismo frame en que termina el
trabajo y en el sitio donde el usuario actuó (el botón primario / la barra),
no con un reemplazo total de la ventana un instante después. Hoy la
confirmación es un cambio de pantalla, no una respuesta.

### 14. Reduced motion & accessibility ❌

- No se consulta `SystemParameters.ClientAreaAnimation` (el equivalente
  Windows de `prefers-reduced-motion`), ni transparencia reducida, ni contraste
  alto.
- El cambio claro/oscuro en caliente muta los pinceles de golpe: salto de
  brillo abrupto, justo lo que la skill pide suavizar.
- ✅ A favor: foco visible, nombres de automatización, teclado en slider y
  segmented.
**Arreglo:** si el usuario apagó las animaciones en Windows, springs → crossfades
cortos de opacidad (feedback sí, vestibular no); tema con crossfade.

### 15. Typography ⚠️

- ✅ Fuente del sistema con variantes ópticas (Display/Text/Small): correcto.
- ❌ Título de 21 pt sin tracking negativo: demasiado pequeño y demasiado
  abierto para ser el ancla de la ventana. La dirección v3 pide 26–28 semibold
  con tracking apretado (−0.02 em aprox.).
- ❌ Etiquetas de sección de 11 pt en mayúsculas sin tracking positivo: el
  caso exacto que la skill marca como ilegible (texto pequeño quiere tracking
  *positivo*; las mayúsculas, más). En v3: labels de 13 secundarios, sin
  gritar.
- ❌ Tamaños fijos en px, sin respetar el escalado de texto de Windows.
- WPF no tiene letter-spacing directo; hay que aproximarlo (o aceptar el
  tracking de Segoe UI Variable Display, que ya viene apretado a tamaños
  grandes) — pero el tamaño y el peso sí son decisión nuestra.

### 16. Design foundations (los 8 principios) ⚠️

- **Purpose / Simplicity:** la 1.2 ponía seis tarjetas de formato compitiendo;
  la 1.3 lo cambió por listas agrupadas estilo Ajustes de iOS, que es
  minimalismo prestado, no simplicidad: todo pesa lo mismo y nada manda. La
  foto del usuario debería mandar (cabecera con miniatura grande) y los
  controles ser una superficie plana y callada.
- **Agency:** bien (original intacto, cancelar, estimación previa); falta
  deshacer tras convertir — "Show in Folder" es la única salida.
- **Familiarity:** se copió la familiaridad de *iOS* en una ventana de
  *Windows*. El switch verde y la lista agrupada son familiares para quien
  viene de un iPhone, no para quien está en Explorer. La familiaridad que
  importa aquí es la del comportamiento (responde, se mueve, se puede
  agarrar), no la del disfraz.
- **Craft:** radios concéntricos y paleta cuidados; pero craft sin movimiento
  es una captura bonita. Los detalles que faltan son todos de comportamiento.
- **Delight:** ausente; y según la skill no se añade con confeti, sale de
  hacer bien los otros siete. El rebote del check de éxito es el único adorno
  permitido.

### 17. Process ❌ → corregido ahora

Tres rondas de mockups estáticos rechazadas son la demostración empírica de la
sección: *"un prototipo interactivo vale un millón de diseños estáticos"*.
La dirección v3 se valida primero en el prototipo HTML interactivo
(`design-preview/v3/prototype.html`, springs reales, interrumpibles) y solo
después se implementa en WPF. Los PNG son referencia visual, no la prueba.

---

## Arreglos por impacto (orden de implementación)

1. **Motor de springs interrumpible** (damping/response, desde el valor
   actual, velocidad conservada al re-objetivar) — §3, §4. Sin esto, todo lo
   demás es decoración.
2. **Press feedback en pointer-down** con scale 0.97 en botones, segmentos,
   switch y filas — §1. Es el cambio que más se nota por línea de código.
3. **Segmented con indicador deslizante** (spring 0.85/0.35) en vez de fondo
   que salta — §3, §8.
4. **Switch arrastrable** con stretch al presionar, velocity handoff y
   proyección de momentum para decidir el estado — §2, §5, §6, §8, §9.
5. **Slider 1:1 de verdad**: grab offset, thumb que crece al agarrar,
   rubber-band en extremos, valor suavizado con spring al usar rueda/teclado
   — §2, §8, §9.
6. **Entrada materialize** de la ventana (escala 0.96→1 + opacidad + blur) y
   transiciones entre estados en la misma dirección espacial; miniatura que
   se materializa al cargar — §7, §12.
7. **Materiales**: cabecera sobre miniatura desenfocada con borde superior
   luminoso; barra flotante translúcida con sombra profunda; fuera tarjetas
   agrupadas, superficie plana con hairlines a todo ancho — §12, §16.
8. **Tipografía**: título 26–28 semibold tracking apretado, labels 13
   secundarios sin mayúsculas de 11 pt — §15.
9. **Reduced motion** vía `SystemParameters.ClientAreaAnimation`: crossfades
   en vez de springs; crossfade también al cambiar claro/oscuro — §14.
10. **Progreso y éxito**: barra con spring sobre transform (no `Width`),
    check de éxito con el único rebote de la app, confirmación anclada a la
    barra de acciones — §11, §13, §16.
11. **Objetivos ≥44 pt** de alto en lo tocable — §10.

## Qué probar dónde

- Comportamiento: `design-preview/v3/prototype.html` (móvil o escritorio).
  Agarra el switch a mitad de animación y revierte; flick corto en el switch;
  cambia de formato varias veces seguidas sin esperar a que el indicador
  llegue; presiona y arrastra fuera de un botón.
- Aspecto: `design-preview/v3/*.png` (convert claro/oscuro, compress,
  inspect, installer).
