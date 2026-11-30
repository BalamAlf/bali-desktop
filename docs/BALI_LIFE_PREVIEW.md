# Bali Life Preview 2 — Living Room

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
