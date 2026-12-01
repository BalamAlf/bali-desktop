# Bali Experience · mundo retro y navegación

Implementado sobre `c4028aa`, en `experimental/bali-life-preview`. La inspección de la habitación anterior mostró que la cama y el escritorio se confundían con bloques de tamaño parecido, que la mascota dominaba el espacio central y que los indicadores competían con el cuarto. En navegación, los accesos técnicos compartían el primer nivel con acciones cotidianas. [Habitación anterior](images/bali-life-preview/preview4-habitacion.png).

## Cómo probarlo

Desde el menú de la mascota se llega a Conversar, Mi día, Asistente, Memoria, Bali Life y Ajustes. Con Bali Life activo, su destino abre la habitación. Con el modo desactivado lleva al control de activación. Cuidados despliega los indicadores y el acceso al diario. Los muebles permiten actuar directamente. La barra inferior conserva alternativas a la interacción con los muebles.

Ajustes agrupa los destinos en General, Apariencia, Voz e IA, Vida artificial, Conexiones y Privacidad y seguridad. Avanzado reúne los diagnósticos y laboratorios. El buscador local reconoce nombres y sinónimos y desplaza la página al ajuste seleccionado, con un contorno temporal. Las páginas reutilizan los controles y preferencias anteriores. El ajuste de idioma disponible corresponde a la lectura de pantalla. La interfaz sigue en español.

[Menú contextual](images/retro-world/menu-contextual.png) · [Ajustes](images/retro-world/ajustes.png) · [Búsqueda de micrófono](images/retro-world/buscar-microfono.png) · [Tema claro](images/retro-world/inicio-claro.png).

## Habitación

El suelo de madera y las paredes de mampostería se proyectan mediante una cámara ortográfica sobre geometría 3D WPF. Las texturas originales, generadas con semillas fijas, conservan juntas, grano y cambios de tono. La escena combina esa base con objetos isométricos en capas. La colcha, los postes, las cajoneras y el monitor de tubo distinguen las estaciones incluso a la escala de la ventana. La ventana urbana, el cursor animado y los cambios de iluminación dan señales de actividad. El cuerpo conserva el rostro correspondiente al estilo elegido y utiliza una escala menor y giros interpolados. El espacio de la habitación ocupa aproximadamente cuatro quintas partes de la ventana inicial.

El decorado estático se reutiliza. El reloj visible actualiza el personaje y el cursor, y el movimiento reducido fija este último. El motor de Bali conserva necesidades, progresión, inventario y permisos. El prototipo tiene cámara fija, mobiliario dibujado en perspectiva y un personaje articulado en 2,5D. Las acciones continúan utilizando las rutas y posturas existentes. No se implementaron simulación física ni modelos independientes para cada mueble.

[Día](images/retro-world/bali-cuerpo-de-pie.png) · [Noche](images/retro-world/bali-habitacion-nocturna.png) · [Marcha](images/retro-world/bali-caminando.png).

## Elección tecnológica

| Opción | Integración y distribución | Evaluación |
| --- | --- | --- |
| WPF 3D y dibujo por capas | Mismo ejecutable x64 y .NET Framework 4.8.1. Recursos originales y bibliotecas ya distribuidas. | Prototipo compilado y medido. Permite superponer el rostro y reutilizar las preferencias, los controles de teclado y el ciclo visible. |
| MonoGame | WindowsDX ofrece un renderizador para Windows. Una integración separada exigiría otro ejecutable, su ciclo de dibujo, recursos distribuidos y un canal local limitado al estado del juego. Licencia principal Microsoft Public License, con excepciones. | Atractivo para animación por sprites y control de fotogramas. No había herramienta mgcb en PATH. Coste y memoria sin medir en este equipo. [Plataformas](https://docs.monogame.net/articles/getting_started/platforms.html) · [Proyecto y licencia](https://monogame.net/) |
| Godot | Exportación para Windows x64. Un proceso separado requeriría distribuir su runtime, avisos de licencia y mantener el protocolo local de interacciones. Motor bajo licencia MIT. | Editor de escenas y animaciones aprovechable para un mundo de cámara móvil. Sin ejecutable Godot en PATH ni medición práctica. [Exportación](https://docs.godotengine.org/en/stable/tutorials/export/exporting_for_windows.html) · [Licencia](https://godotengine.org/license/) |

Se revisó la oferta de herramientas de diseño disponible en la sesión. Las de sitios y mascotas están orientadas a otros productos. Una imagen generada tampoco comprobaría las posturas, la iluminación o el acceso a los muebles. Se utilizaron recursos dibujados en el proyecto y capturas del ejecutable. No se incorporó código ni arte de terceros para el cuarto.

## Rendimiento en este equipo

CPU como porcentaje del equipo y memoria residente del proceso, con perfiles sintéticos y el mismo recorrido WPF. La referencia proviene de [las mediciones de Preview 4](BALI_LIFE_PREVIEW.md). Las fases son consecutivas, incluyen arranque o captura cuando corresponde y su duración es corta.

| Estado | Intervalo | CPU anterior → actual | RAM anterior → actual |
| --- | ---: | ---: | ---: |
| Modo desactivado | 8 s | 1,79 → 1,53 % | 150,6 → 148,1 MiB |
| Activado, cuarto cerrado | 8 s | 0,29 → 0,58 % | 164,7 → 161,3 MiB |
| Abierto, de pie | 5 s | 1,01 → 0,73 % | 216,4 → 205,1 MiB |
| Marcha con captura | 1,7 s | 1,00 → 1,62 % | 230,6 → 228,7 MiB |

Primera apertura hasta completar la disposición WPF: 459 ms. Durante el corto trayecto con captura se midieron 8,9 actualizaciones de escena/s, incluyendo el final del recorrido. Esta cifra mide actualizaciones de la lógica visible y no la frecuencia de presentación del monitor. La transición lumínica con juego alcanzó 337,4 MiB y 3,29 % de CPU. En la secuencia de continuidad de 117,2 s, la RAM pasó de 388,2 a 278,2 MiB y la CPU media fue 1,57 %. Apertura y frecuencia carecen de una medición comparable anterior. Quedan por evaluar el uso durante horas, la fluidez percibida y el uso con una mano.

## Conversación y pruebas

El límite de 64 tokens estaba fijado por la utilidad de prueba real. En esta revisión se comprobó que el perfil habitual tenía 288. El control de longitud muestra la unidad y mantiene el presupuesto existente. El transporte detecta el motivo de finalización por longitud y marca la respuesta parcial. Una propuesta de herramienta incompleta se descarta. La comprobación nueva utiliza transporte simulado.

El ejecutable x64 superó la suite general y la de DeepSeek local. Las pruebas WPF registraron 7 comprobaciones de experiencia, 28 de habitación y reinicio, 7 de disposición y 27 del editor flotante. El recorrido de conversación incluyó Enter, flecha, prioridad local, streaming simulado, error, cancelación, texto extenso y regreso desde voz a la misma ventana. La recuperación tras reinicio conservó partida, equipamiento, inventario y diario. Las pruebas de disposición incluyen controles visibles y las de posición calculan bordes con diferentes escalas. No se realizó una prueba física en varios monitores, con lector de pantalla o con todas las escalas de Windows.

Las capturas enlazadas proceden de WPF y usan perfiles de prueba. Los registros locales están bajo `evidence/retro-final`. La compilación de uso habitual está en `dist/bali-retro-world`. La verificación de este cambio generó cero consultas facturables.