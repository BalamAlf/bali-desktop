# Bali Life Preview 4 — Customization & Living World

En **Bali Life**, abre **Personalización** para probar materiales, luces y accesorios en el cuerpo articulado. Abre **Decoración** para cambiar los muebles, retirar el cuadro o las plantas y comparar la habitación de día y de noche. Los cambios se ven al instante en el cuarto. Usa **Guardar** para conservarlos o **Cancelar** para recuperar la selección anterior. Las plantas también se pueden trasladar del aparador a la estantería. Las huellas de los muebles grandes permanecen fijas para mantener los pasillos despejados.

El **Inventario** agrupa alimentos, juguetes, accesorios, muebles, decoraciones y coleccionables. Los alimentos se descuentan al usarlos y se reponen gratis. Los juguetes disparan actividades dentro del taller. Desde el inventario también se pueden probar los accesorios y la decoración desbloqueados. La progresión aprovecha los XP de la versión anterior. El nivel se deriva de la experiencia guardada y los objetos disponibles se calculan a partir de sus umbrales.

Bali lee, dibuja, escucha su radio, juega con una pelota, cuida plantas y ordena objetos mediante posturas y objetos animados. La elección parte de sus necesidades, personalidad, curiosidad, hora y actividades anteriores. **Estado** muestra su nivel y las aficiones del personaje. **Diario** conserva hasta 24 hitos recientes. Las aficiones y el diario viven dentro del progreso virtual y se guardan con la configuración local. El modo conserva el valor de activación que ya tuviera el perfil.

La escena sigue siendo vectorial en WPF y conserva su estilo retrofuturista. El reloj analógico del mueble es decorativo. El render de la habitación se almacena por período del día y se vuelve a preparar solo al cambiar sus variantes. El cuerpo usa los cuatro rostros existentes y sus accesorios se mueven con las extremidades o la cabeza. La animación gráfica se suspende al cerrar la habitación.

## Capturas de Preview 4

Las pruebas usaron la aplicación WPF de Windows con progreso sintético. Las capturas nocturnas seleccionan deliberadamente esa luz desde el editor. Las capturas están en `docs/images/bali-life-preview`.

- [Taller decorado](images/bali-life-preview/preview4-habitacion.png) y [cuerpo completo](images/bali-life-preview/preview4-cuerpo.png).
- [Personalización](images/bali-life-preview/preview4-personalizacion.png) e [inventario](images/bali-life-preview/preview4-inventario.png).
- [Decoración con luz nocturna](images/bali-life-preview/preview4-decoracion-noche.png) y [actividad autónoma](images/bali-life-preview/preview4-autonomia.png).
- [Diario](images/bali-life-preview/preview4-diario.png) y [tema claro](images/bali-life-preview/preview4-tema-claro.png).

## Validación de Preview 4

La compilación de Windows x64 está en `dist/bali-life-preview-4/BaliDesktop.exe`. Se inició con el perfil habitual y quedó visible únicamente Bali flotante. El perfil ya tenía Bali Life activado y mantuvo esa preferencia.

Pasaron 26 comprobaciones de reglas y 28 de la aplicación WPF, incluida la recuperación de la partida y de los nuevos datos tras reiniciar. Se comprobó la marcha, el cuerpo de pie, sentado y acostado, el movimiento del rostro y las cuatro apariencias. En la sesión sostenida, Bali eligió cuidar las plantas, caminó hasta la estantería, completó la actividad y registró su afición en Estado y el hito en Diario. El asistente respondió por la ruta local en Concentrado y el contador de solicitudes a DeepSeek permaneció en cero. Después de compactar las filas de Personalización se repitió ese recorrido en la compilación entregada y se comprobó que los botones Guardar y Cancelar quedan visibles sin desplazar el cuarto en la pantalla de prueba. También se verificó que Cancelar restaura el acabado guardado.

| Escenario WPF | Duración | CPU del equipo | RAM residente | RAM privada |
| --- | ---: | ---: | ---: | ---: |
| Bali Life desactivado durante el arranque | 8,0 s | 1,79 % | 150,6 MiB | 120,5 MiB |
| Bali Life activo con habitación cerrada | 8,1 s | 0,29 % | 164,7 MiB | 137,1 MiB |
| Habitación abierta, robot de pie | 5,0 s | 1,01 % | 216,4 MiB | 181,2 MiB |
| Marcha hacia la estación, con captura | 1,7 s | 1,00 % | 230,6 MiB | 192,0 MiB |
| Transición nocturna y minijuego | 3,1 s | 3,08 % | 341,5 MiB | 303,5 MiB |
| Vista previa de Decoración | 8,0 s | 0,84 % | 300,2 MiB | 261,4 MiB |
| Inventario abierto | 8,0 s | 0,75 % | 259,8 MiB | 222,9 MiB |

Las fases fueron consecutivas en el mismo proceso y precedieron al ajuste final de disposición de Personalización. El intervalo continuo de 137,5 segundos incluyó Decoración, Inventario, capturas y una actividad autónoma completa. El promedio fue 1,01 % de CPU del equipo y la memoria residente pasó de 386,3 a 261,6 MiB. La memoria de inicio de ese intervalo incluye preparación y capturas de escenas. Estas mediciones describen una sesión corta en un solo equipo. El uso durante varias horas, la navegación manual con una mano y el encuadre en pantallas pequeñas o varios monitores quedan pendientes.

En `evidence/bali-life-preview-4-final` se guardaron `rules/reglas.txt`, `wpf/sesion.txt`, `wpf/runtime.txt`, `layout/runtime.txt` y `arranque-habitual.txt`.

## Historial de Preview 3 — Embodied Life & Visual Quality

## Variante retrofuturista

La habitación usa madera oscura, paredes en tonos oliva, tubería de cobre, librero, alfombra geométrica y una computadora de tubo con brillo verdoso. El robot tiene proporciones más compactas, esmalte verde azulado, una visera integrada y juntas en tonos de latón. Las expresiones y apariencias vienen del mismo rostro de Bali. La habitación conserva sus objetos interactivos, rutas, partida y ciclo horario.

Ejecutable para Windows x64 en `dist/bali-life-retrofuturista/BaliDesktop.exe`.

Se comprobó el arranque flotante con el perfil habitual. Pasaron 18 comprobaciones de reglas y 19 de WPF sobre perfiles sintéticos, incluida la recuperación de una partida. La escena de pie registró 1,19 % de CPU del equipo y 201 MiB residentes durante cinco segundos. El tramo de transición nocturna y minijuego alcanzó 312,4 MiB residentes y requiere una medición más larga para caracterizar su consumo.

[Habitación de día](images/bali-life-preview/retrofuturista-dia.png) · [Habitación nocturna](images/bali-life-preview/retrofuturista-noche.png)

Rama local `experimental/bali-life-preview`. Base de la habitación en `7f98d88`. Ejecutable Windows x64 en `dist/bali-life-preview-3/BaliDesktop.exe`. La compilación de Preview 2 sigue disponible en `dist/bali-life-preview-2/BaliDesktop.exe`.

La versión quedó abierta con el perfil habitual y la mascota flotante como única ventana visible. Se conservó la preferencia activa de Bali Life. La habitación se abre desde el menú contextual de la mascota. El registro quedó en `evidence/bali-life-preview-3/arranque-habitual.txt`.

## Cuerpo y habitación

Bali tiene torso, articulaciones, manos, piernas, pies y un indicador luminoso en el pecho dentro de la habitación. El rostro sigue leyendo el motor de expresiones, la locución y las cuatro apariencias de la mascota flotante. El cuerpo, original y vectorial, se dibuja en WPF y comparte un sistema de poses para las cuatro apariencias.

La marcha alterna los apoyos y coordina brazos y piernas. La orientación cambia según el tramo que recorre. Bali llega al escritorio antes de sentarse, mueve las manos al usarlo y se acuesta al llegar a la cama. Hay poses para comer, jugar, recibir cariño, recargar y despertar. Las rutas usan puntos fijos y un corredor para mantener los pies fuera de las huellas de los muebles. La habitación usa sombras de contacto, luz cálida nocturna, reflejos de pantalla y una estación iluminada.

El motor de Bali Life conserva los indicadores, el progreso y las decisiones locales. Las actividades autónomas alternan con pausas y duran distinto según la actividad, la personalidad y el momento. El cuerpo y la interpolación de luz se actualizan únicamente con la habitación visible. En reducción de movimiento se aplica la pose de destino.

## Capturas de Preview 3

Capturas reales de la aplicación WPF con un perfil sintético. La prueba seleccionó mañana y noche para reproducir ambas iluminaciones.

[De pie](images/bali-life-preview/bali-cuerpo-de-pie.png) · [Caminando](images/bali-life-preview/bali-caminando.png) · [Durmiendo](images/bali-life-preview/bali-durmiendo.png) · [En el escritorio](images/bali-life-preview/bali-escritorio.png) · [Habitación nocturna](images/bali-life-preview/bali-habitacion-nocturna.png)

## Verificación y rendimiento de Preview 3

Pasaron 18 comprobaciones de reglas y 19 de WPF con perfiles sintéticos. Las pruebas comprobaron las rutas entre zonas y el estado corporal en marcha, en el escritorio y en la cama. Se verificaron las cuatro apariencias, la transición de luz, los objetos, la recuperación de zona y partida, y una respuesta del asistente en Concentrado con necesidades lúdicas bajas. Las pruebas generaron cero solicitudes a DeepSeek. Los registros están en `evidence/bali-life-preview-3`.

| Fase WPF | Duración | CPU del equipo | RAM residente |
| --- | ---: | ---: | ---: |
| Bali Life desactivado | 8,0 s | 2,03 % | 147,5 MiB |
| Activado con la habitación cerrada | 8,0 s | 0,49 % | 161,4 MiB |
| Habitación abierta, de pie | 5,0 s | 0,80 % | 197,4 MiB |
| Caminando hacia la estación | 1,7 s | 1,16 % | 210,1 MiB |
| Descansando en la cama | 2,5 s | 0,67 % | 209,1 MiB |
| Transición nocturna y minijuego | 3,1 s | 2,94 % | 245,5 MiB |

Los tramos son consecutivos y la muestra de marcha incluye la captura. Quedan pendientes las mediciones prolongadas y la validación manual del encuadre en otros monitores. Las pruebas de navegación verifican las huellas de los muebles sobre el piso, y las poses de interacción usan puntos fijos.

## Referencia de Preview 2 — Living Room

Rama local `experimental/bali-life-preview`. La habitación continúa desde la primera Preview, commit `8186a70`. El ejecutable nuevo está en `dist/bali-life-preview-2/BaliDesktop.exe`. El ejecutable de la primera Preview sigue en `dist/bali-life-preview/BaliDesktop.exe`.

Se verificó el arranque de Preview 2 con el perfil habitual y la mascota flotante como única ventana visible. El perfil ya tenía Bali Life activado y conservó esa preferencia. La habitación se abre desde su menú. El registro está en `evidence/bali-life-preview-2/arranque-habitual.txt`.

## La habitación

Desde **Ajustes → Vida artificial → Bali Life**, activa el modo y elige **Consultar Bali Life**. También puedes abrir la habitación con clic derecho sobre la mascota. La cama inicia el descanso, la computadora y la ventana ofrecen actividades virtuales, la estación abre los alimentos y la alfombra abre el minijuego de memoria. Puedes acariciar a Bali al pulsar su figura. Los iconos inferiores conservan el acceso mediante teclado.

La escena isométrica está dibujada con vectores originales en WPF. El rostro de la habitación usa el motor de expresiones y la apariencia de Bali flotante. La mascota recorre un corredor central entre destinos fijos. Los indicadores son secundarios y se mantienen debajo de la escena.

El motor selecciona alimentación, recarga, descanso, juego, escritorio, ventana o exploración según necesidades lúdicas, personalidad, curiosidad y hora. La mañana empieza a las 06:00, la tarde a las 12:00 y la noche a las 19:00, según la hora local. La iluminación cambia de forma gradual. La opción de reducción de movimiento aplica los cambios de inmediato. La zona se guarda con la actividad y el progreso, y se deduce de la actividad en perfiles de la primera Preview que todavía carecen de zona. La animación gráfica solo se actualiza con la habitación visible.

## Validación de Preview 2

Pasaron 17 pruebas de reglas y 17 comprobaciones WPF en dos arranques con un perfil sintético. Se verificaron los objetos interactivos, las posiciones intermedias y la llegada a la estación, las cuatro apariencias, la transición a noche, el minijuego y la recuperación de zona y partida. El asistente respondió en Concentrado con necesidades lúdicas bajas. Las pruebas generaron cero solicitudes a DeepSeek.

Las capturas son de la aplicación WPF. La prueba seleccionó las horas de mañana y noche para reproducir ambas condiciones en la misma ejecución.

[Habitación de día](images/bali-life-preview/living-room-dia.png) · [Habitación de noche](images/bali-life-preview/living-room-noche.png)

| Fase de Preview 2 | Duración | CPU del equipo | RAM residente |
| --- | ---: | ---: | ---: |
| Modo desactivado | 8,0 s | 2,21 % | 147,3 MiB |
| Modo activado con la habitación cerrada | 8,1 s | 0,16 % | 161,1 MiB |
| Habitación visible con desplazamiento | 1,7 s | 1,24 % | 195,4 MiB |
| Transición de luz y presentación del minijuego | 3,2 s | 1,68 % | 232,7 MiB |

Son tramos consecutivos de la prueba WPF. El primer tramo incluye trabajo de arranque, y los últimos incluyen la carga de la escena y el contexto de captura. Quedan pendientes el rendimiento sostenido y las pruebas con otros tamaños de pantalla.

## Referencia de la primera Preview

Rama local `experimental/bali-life-preview`. Base recuperable `v1.13.0-rc.1` en `c31298decf263482a85d0b126c0a98c3c1d2ae2b`. El ejecutable experimental está en `dist/bali-life-preview/BaliDesktop.exe` y la compilación habitual de 1.13 está disponible en `dist/BaliDesktop.exe`.

La primera Preview se validó en modo flotante, con el perfil habitual y el modo mascota desactivado. Su comprobación de arranque está en `evidence/bali-life-preview/arranque-habitual.txt`.

## Cómo probarlo

1. Abre **Ajustes → Vida artificial → Bali Life** y marca **Activar Bali Life**. El perfil de 1.13 abre con el modo desactivado.
2. Pulsa **Consultar Bali Life** o elige **Bali Life** en el menú contextual de la mascota. El panel compacto muestra actividad, estado de ánimo, edad digital, experiencia y cinco indicadores.
3. Prueba un alimento, envía a Bali a descansar o acarícialo. El icono de mando abre **Memoria visual**. Mira la secuencia de símbolos y repítela en orden. Puedes volver a verla o cancelar.
4. Usa **Pausar la evolución virtual** para guardar los indicadores y la partida hasta que decidas continuar.

## Implementación

Bali Life amplía el motor existente. Conserva la edad digital, la personalidad, el ánimo, el cálculo de curiosidad, los temas y los cuatro estilos. Los indicadores lúdicos de alimentación, energía, diversión y descanso se guardan por separado de las necesidades que gobiernan al asistente. Alimentar, descansar, despertar, jugar y acariciar usan expresiones y transiciones existentes. La animación de comer utiliza el mismo trazado de boca y da prioridad a los visemas de habla. Respeta la reducción de movimiento.

Los indicadores evolucionan en intervalos de 20 segundos usando el ciclo existente. El descanso, la exploración y el entretenimiento se eligen según energía, descanso, diversión y curiosidad. La simulación solo recupera energía y descanso durante un máximo de 15 minutos de ausencia cuando Bali estaba durmiendo. Pausar o desactivar congela el progreso. Cerrar el panel oculta la partida y conserva el punto de entrada. La secuencia usa cuatro símbolos diferenciables sin depender del color, escala de tres a ocho pasos y concede experiencia virtual al completarse.

La propuesta de jugar usa la política de iniciativas existente, incluida la categoría Compañía, el presupuesto, el horario silencioso y la preferencia de voz. Abrir el panel y empezar una partida son acciones independientes. Bali Life solo usa datos locales.

## Verificación

- 13 comprobaciones enfocadas de reglas, alimentación, autonomía, pausa, dificultad y recuperación lúdica.
- 11 comprobaciones WPF en dos arranques reales con perfil sintético. Incluyen los controles de alimentación, descanso y juego, la animación de comer, las cuatro apariencias, la persistencia de una partida empezada y una respuesta local en Concentrado con las necesidades bajas. El recorrido generó cero solicitudes a DeepSeek.
- Los registros quedan en `evidence/bali-life-preview`. Las capturas se tomaron en la aplicación WPF con datos de prueba.

[Panel de Bali Life](images/bali-life-preview/bali-life.png) · [Memoria visual](images/bali-life-preview/bali-life-memoria-visual.png)

## Rendimiento observado

La comparación directa en WPF usó perfiles sintéticos y la misma secuencia de cinco fases de ocho segundos. En modo Libre, 1.13 registró 2,24 % de CPU del equipo y 154 MiB residentes. Preview desactivada registró 2,22 % y 149 MiB. Los intervalos comienzan durante el arranque y su lectura incluye ese trabajo.

| Escenario en Preview | Duración | CPU del equipo | RAM residente | Memoria privada |
| --- | ---: | ---: | ---: | ---: |
| Modo desactivado en la prueba enfocada | 8,0 s | 2,22 % | 147,2 MiB | 120,2 MiB |
| Modo activado con panel cerrado | 8,0 s | 0,49 % | 161,0 MiB | 137,0 MiB |
| Animación de comer | 1,5 s | 1,10 % | 174,8 MiB | 144,7 MiB |
| Presentación de la secuencia | 3,1 s | 0,72 % | 181,2 MiB | 151,0 MiB |

Las fases de la prueba enfocada son consecutivas. El arranque, la carga del catálogo y la posición del cursor pueden afectar su comparación. El consumo prolongado y la variabilidad entre equipos siguen pendientes de medición.

## Continuidad

Quedan pendientes una sesión prolongada y pruebas con usuarios sobre la dificultad, la frecuencia de iniciativas y el acceso con una mano. Hogar virtual, accesorios, coleccionables y otros minijuegos quedan fuera de esta preview. Antes de regresar al ejecutable de 1.13 tras jugar en Preview, guarda una copia de `%LOCALAPPDATA%\BaliDesktop\estado.json` con Bali cerrado para conservar el progreso experimental.
