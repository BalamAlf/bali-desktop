# Bali Life · recuperación de interacciones

La habitación conserva los fondos de Diorama, Puerto y Taller. La elección explícita se guarda en el perfil. Al abrir Decoración se utiliza temporalmente el Taller editable y al cerrar vuelve la propuesta anterior.

## Diagnóstico

La reproducción usó la ventana WPF a la escala real del monitor y envió pulsación y liberación del ratón a la posición física de los controles. En la versión anterior funcionaron caricia, cama y computadora en algunas pulsaciones. En otra ejecución el indicador de accesibilidad identificó la cama pero no se inició ninguna acción al pulsarla. La plantilla empleaba una sola ruta tanto para detectar el ratón como para animar el relleno. Esas dos responsabilidades ahora tienen capas distintas. El control captura la pulsación izquierda y comprueba que la liberación esté dentro de la silueta en coordenadas locales. El estilo de foco y el teclado permanecen disponibles. El fondo y la sombra son decorativos y no interceptan el ratón.

La estación no exponía una acción de recarga manual y el motor la rechazaba como acción explícita. El juego, las estadísticas de alimentación y otras acciones se iniciaban antes de terminar la marcha. Ahora la solicitud explícita tiene prioridad dentro de la simulación virtual. La actividad se confirma en el motor al llegar y el estado muestra el trayecto. La recarga conserva la tasa y duración que ya usaba el motor. Cancelar descarta una acción pendiente o detiene una actividad activa. Si Bali ya iba en camino, finaliza el segmento y vuelve al punto registrado sin aplicar la acción cancelada.

## Evidencia

- Clics OS en los tres escenarios. Caricia, marcha a la cama, sueño, despertar, caminata a la computadora, postura sentada, ventana, alimentos, recarga, cancelación, cinco iconos y una partida completada por escenario. Los registros locales conservan el estado posterior a cada clic.
- La compilación final también recorrió la cancelación antes de llegar al escritorio, las plantas y la elección de Puerto mediante el menú. El nuevo proceso abrió Puerto en el perfil de prueba tras reiniciar.
- El diagnóstico `--room-mouse-check` usa un perfil explícito y registra el origen de la pulsación WPF, el estado del motor, las poses y los resultados. Los registros de la sesión QA están en `evidence/room-click-*`.

- El botón derecho sobre cama y computadora recorrió las opciones Leer y Dibujar. El registro mostró las posturas de lectura y dibujo.
- En la prueba de Puerto la recarga elevó la energía de 49 a aproximadamente 50,26 antes de cancelarla. Completar la partida sumó 6 XP en los tres escenarios.
- La suite general y el recorrido de conversación flotante con transporte simulado terminaron correctamente. La prueba WPF de habitación abierta en Taller registró 1,19 % de CPU del equipo y 234,5 MiB residentes en 5 s. La medida corresponde a una muestra breve, durante el arranque del banco de pruebas.
- En Puerto, cama y computadora respondieron a clics tras reducir la escala del escenario al 75 % mediante el selector.
- Tab y espacio permitieron pasar de la cama al escritorio y activar ambos desde el teclado. Pasaron también la continuidad, la restauración de partida e inventario y el ajuste de los controles de personalización.
