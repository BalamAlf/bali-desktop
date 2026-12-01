# Bali Life · revisión visual de las dos habitaciones

Desde el título **Bali Life ⌄** se puede alternar entre **A · Diorama de latón**, **B · Puerto de píxeles** y **Taller personalizable**, o reducir el escenario al 90 o al 75 %. La elección de propuesta sirve para esta sesión. Decoración abre el taller editable, donde siguen disponibles los muebles, sus variantes y Guardar/Cancelar. La elección de una propuesta definitiva queda pendiente.

| A · Diorama de latón | B · Puerto de píxeles |
| --- | --- |
| ![Diorama con Bali en el suelo](images/bali-life-studies/diorama-estudio.png) | ![Puerto con Bali en el suelo](images/bali-life-studies/puerto-estudio.png) |
| [Bali descansando](images/bali-life-studies/diorama-descanso.png) | [Bali descansando](images/bali-life-studies/puerto-descanso.png) |

Capturas de la ventana WPF con el personaje, el estado y los controles reales. Los fondos y el esmalte del torso son recursos originales generados para esta revisión. A simula el volumen de una miniatura con luz ámbar, carpintería y latón. B utiliza píxeles, reflejos violetas y una silueta más frontal. Ambas propuestas usan una imagen de fondo, una capa de iluminación, el cuerpo articulado y regiones independientes para interactuar. La cámara es fija. Las lámparas, los muebles y las sombras del entorno están integrados en la ilustración. Los cambios de mobiliario siguen representándose en el taller, no en los dos fondos de estudio.

## Origen y corrección de los problemas

- **Recuadros de los objetos y azul sobre Bali.** Los objetos transparentes utilizaban la plantilla de los botones flotantes. El puntero activaba un fondo opaco rectangular y el foco dibujaba el borde del botón. La escena ahora usa contornos específicos, cursor de mano, nombre contextual y respuesta breve al activar. El foco de teclado sigue el contorno. Los objetos admiten clic derecho. El dibujo de Bali está separado de su botón y su contorno acompaña la transformación del cuerpo.
- **Elementos bajo el suelo.** Eran dos trazados decorativos explícitos en el dibujo del taller. Se retiraron esos trazados y se mantuvieron las conducciones de la pared.
- **Escala, apoyo y descanso.** El modelo anterior reutilizaba las coordenadas de suelo junto al mueble y una única transformación de descanso. Se redujo el cuerpo alrededor de su punto de apoyo, se ajustó la sombra de contacto y se definieron destinos y rutas según el escenario. La postura acostada orienta la cabeza hacia la almohada. El torso de esmalte incorpora textura y latón. Los demás acabados y los accesorios conservan su dibujo y articulación.
- **Paleta, geometría y profundidad.** El dibujo anterior apilaba caras planas y aplicaba una gama similar al mobiliario. Los nuevos recursos introducen materiales, sombras de contacto del mobiliario y una fuente de luz dominante. El cuerpo continúa animándose independientemente sobre estas capas.
- **Barra inferior y desplazamiento.** La barra anterior contenía etiquetas de texto y compartía una pila vertical sin altura reservada con el escenario. La nueva fila ofrece cinco iconos con nombres accesibles y etiquetas al pasar el puntero. La altura disponible limita la escala de la habitación. Se verificó que la vista de reposo cabe sin desplazamiento en el tamaño de prueba. Los paneles extensos conservan desplazamiento cuando lo requieren. Escape permite volver al cuarto.

## Consumo de las propuestas

Un proceso x64 con perfil de prueba por propuesta, la misma ventana, iluminación, escala y secuencia. CPU del equipo completo y memoria residente al finalizar cada muestra. La primera muestra de cinco segundos está próxima al arranque. La segunda incluye el desplazamiento y el descanso. Son mediciones cortas de un solo equipo.

| Muestra | A · CPU / RAM | B · CPU / RAM |
| --- | --- | --- |
| De pie, 5 s | 2,33 % / 201,7 MiB | 2,53 % / 204,1 MiB |
| Hacia la cama y acostado, 5 s | 1,30 % / 221,6 MiB | 0,80 % / 223,1 MiB |

La diferencia observada es pequeña en relación con la variabilidad de estas muestras. La proporción, la perspectiva y la iluminación son mejores criterios de selección entre A y B. La ventana usa caché de imágenes y no necesita dibujar la habitación mientras está cerrada.

## Elección del renderizador

Para esta cámara fija recomiendo WPF con arte prerenderizado. El diorama A aproxima mejor el volumen de la referencia. El puerto B facilita dibujar futuras animaciones por capas en una cuadrícula de píxeles. La animación actual en ambos utiliza los mismos estados, expresiones, rutas y accesorios. Una cámara móvil, iluminación dinámica por objeto o muebles recolocables exigirían nuevos recursos y otro enfoque. MonoGame sería una opción para sprites y capas en movimiento. Godot tendría más sentido si se aprueba modelar toda la habitación, iluminarla en tiempo real o girar la cámara. Ninguno se instaló ni se midió. [Evaluación previa de plataformas](BALI_EXPERIENCE_REDESIGN.md).

## Validación reproducible

La compilación incorpora los tres recursos gráficos como recursos internos. Las pruebas `--room-study-check <perfil-temporal> --diorama` y `--room-study-check <perfil-temporal> --puerto` comprueban las siluetas, el foco de teclado, el tamaño de la ventana, el reposo y la llegada a la cama, además de generar las capturas. El recorrido del taller comprueba alimentación, cuatro apariencias, animación, partida, inventario, personalización y restauración tras reiniciar. El recorrido del asistente utiliza transporte simulado, escritura y seguimiento hablado. La validación perceptual de proporciones, marcha y descanso corresponde a la revisión del usuario.
En la sesión habitual, el puntero identificó a Bali, la cama y la computadora en sus coordenadas visibles. Tab pasó de la computadora a la estación de alimentación y recarga. Los recorridos de persistencia, disposición y conversación terminaron correctamente.
