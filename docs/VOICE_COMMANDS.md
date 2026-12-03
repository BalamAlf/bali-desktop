# Hablar con Bali 1.17

En Ajustes → Voz → Accesibilidad por voz, activa **Escuchar la palabra Bali en este equipo**. La primera activación requiere consentimiento manual. Con la mascota visible, di **Bali** y espera a que termine «Te escucho». El detector utiliza la entrada predeterminada de Windows. El turno usa el micrófono elegido en Bali.

| Intención | Ejemplo |
| --- | --- |
| Continuar después de la respuesta | Activa la conversación continua |
| Terminar el diálogo | Termina la conversación |
| Apagar el detector y terminar | Deja de escuchar |
| Cambiar la locución | Habla más despacio · Habla más rápido · Sube el volumen · Baja el volumen |
| Repetir la última respuesta disponible | Repite |
| Ajustar la mascota | Activa el modo concentrado · Cambia al estilo minimalista |
| Abrir una sección | Abre mis conexiones · Muéstrame las skills · Abre Bali Life · Abre el manual |
| Consultar una fuente autorizada | Consulta mi API autorizada · Busca en Wikipedia Sistema Solar |
| Controlar Windows | Maximiza esta ventana · Regresa a la ventana anterior · Abre la segunda pestaña · Desplázate hacia abajo |
| Preparar texto | Inicia dictado |
| Editar el borrador | Nueva línea · Nuevo párrafo · Coma · Punto · Borra la última palabra · Borra la última frase |
| Corregir y revisar | Cambia lunes por martes · Lee lo que escribí · Selecciona la última palabra |
| Terminar el dictado | Confirma el texto · Cancela el dictado |

Para insertar, autoriza el control de escritorio y el dictado, enfoca el editor de Bloc de notas y conserva ese foco. «Confirma el texto» abre la confirmación final. Bali verifica nuevamente el campo y su contenido. «Cambia lunes por martes» requiere que «lunes» aparezca una sola vez.

**Prueba humana breve.** Tras la activación voluntaria, di «Bali». Espera «Te escucho». Di «Activa la conversación continua», espera la respuesta, pregunta «¿Cuánta energía tienes?» y termina con «Deja de escuchar». La prueba es local. Durante la locución puedes usar la parada manual.
## Manos libres desde 1.17.1

El menú contextual de la mascota incluye **Accesibilidad por voz**. Desde allí puedes cambiar la palabra de activación y la conversación continua, iniciar dictado, mostrar los números, abrir los permisos de control y detener escucha y acciones. En **Dictado y permisos**, autoriza una vez los destinos que deseas usar.

| Objetivo | Qué decir |
| --- | --- |
| Preparar instrucciones en el editor vacío de Codex | «Inicia dictado en Codex». Dicta tu texto. «Cambia lunes por martes». «Léelo». «Inserta el texto». Responde a la pregunta de confirmación. |
| Usar Word | Con el cuerpo de un documento nuevo, vacío y sin guardar enfocado, di «Inicia dictado». |
| Usar el borrador de Edge | «Abre el borrador de Edge». Tras la apertura de la página local, «Inicia dictado». Requiere que el navegador esté autorizado en Aplicaciones y en los permisos de dictado. |
| Preparar texto para Outlook o un editor sin adaptador | «Prepara un borrador local» o «Inicia dictado en Outlook». Al terminar, «Copia el borrador». La copia va al portapapeles de Windows. |
| Corregir o recuperar | «Añade un párrafo», «Selecciona todo el borrador», «Borra la última frase», «Termina el borrador», «Recupera el borrador». «Reanuda el dictado» vuelve a comprobar la identidad del destino. |
| Dictar una ruta, versión o sigla | «Modo técnico», «carpeta», «barra inversa», «v1», «punto», «2» produce `carpeta\v1.2`. «Término ese cu ele» produce `SQL`. «Modo literal» restaura el tratamiento normal del texto. |
| Identificar opciones en una ventana | «Qué opciones tengo», «qué botones puedo utilizar», «lee el texto seleccionado». Para Codex, «qué está mostrando Codex». |
| Usar etiquetas | «Muestra números», luego «selecciona el número tres». «Actualiza los números» vuelve a identificar los controles. «Oculta los números» descarta la lista. |
| Navegar | «Cambia de pestaña», «regresa a la pestaña anterior», «abre una pestaña nueva» en Edge, «ve al principio», «desplázate hacia abajo». |
| Documentos | «Busca un archivo» seguido de su nombre busca en la fuente documental autorizada. «Abre el documento seleccionado» muestra la sección de Documentos de Bali. «Abre mi carpeta de proyectos» requiere una carpeta autorizada llamada Proyectos. |

El editor de Codex conserva el texto para que decidas cuándo enviarlo. La inserción se cancela si cambia la ventana, el campo o el contenido que Bali observó al empezar. La configuración de privacidad de Windows determina si las copias explícitas van al historial o a la sincronización de su portapapeles. [Compatibilidad, pruebas y límites de la versión](HANDS_FREE_EXPERIENCE_1.17.1.md)
