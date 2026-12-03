# Bali Desktop 1.17.1 · Experiencia manos libres

Rama de desarrollo `development/1.17-voice-first-accessibility`. La versión 1.17 sigue siendo recuperable en `7f757dc`. [Comandos y ejemplos](VOICE_COMMANDS.md)

## Preparar instrucciones para Codex

1. En el menú contextual de la mascota abre **Accesibilidad por voz → Dictado y permisos**. Activa el dictado y el permiso específico del editor vacío de Codex. Si Bali debe traer una ventana al frente, autoriza también la administración de ventanas.
2. Con la escucha voluntaria ya habilitada, di «Bali», espera la respuesta y di «Inicia dictado en Codex». Con varias ventanas de Codex abiertas, enfoca la deseada antes de empezar.
3. Dicta el mensaje en frases. Puedes decir «Cambia lunes por martes», «Léelo» o «Añade un párrafo».
4. Di «Inserta el texto» y responde «sí» a la pregunta sobre **esa** inserción. Bali vuelve a comprobar la identidad del campo y el borrador original. El texto queda en el compositor para que decidas el siguiente paso.
5. Si cambia el foco, Bali conserva el borrador en memoria. «Reanuda el dictado» requiere el mismo destino. «Recupera el borrador» permite revisarlo dentro de Bali. «Descarta el borrador» lo elimina de la sesión.

![Accesibilidad por voz en el menú contextual](images/hands-free-1.17.1/acceso-manos-libres.png)

## Compatibilidad en el equipo

| Aplicación | Destino y resultado |
| --- | --- |
| Codex | El paquete instalado se llama OpenAI.Codex y su proceso ChatGPT.exe. La prueba identificó el compositor ProseMirror único, enfocó el campo vacío, escribió texto sintético, verificó la actualización y retiró ese texto. Se probaron los estados de clase normal y enfocada. El adaptador bloquea editores ocupados para preservar el formato y el borrador previo. |
| ChatGPT | La entrada «ChatGPT» del menú Inicio corresponde al mismo paquete OpenAI.Codex. No se identificó otro cliente instalable por separado. «Inicia dictado en ChatGPT» permite preparar un borrador local. |
| Microsoft Word | Inserción de dos líneas comprobada en una instancia real de Word de escritorio con un documento nuevo y vacío. El adaptador verifica la ruta de Office, ventana, foco nativo del cuerpo, identidad del documento, ausencia de ruta guardada y protección. Usa el modelo de objetos de la ventana de Word. No guarda archivos. |
| Microsoft Edge | Escritura comprobada en la página de borrador local incluida, con un perfil temporal de Edge. La apertura de pestaña y vuelta a la anterior utilizaron controles nativos del navegador. El campo de la página se valida mediante UI Automation, la URL local y la integridad de su contenido. |
| Google Chrome | No detectado en el inventario de Inicio, la línea de comandos ni las rutas de instalación comprobadas. El adaptador contempla la página local en instalaciones estándar. Compatibilidad real pendiente. |
| Outlook | Instalado el nuevo Outlook para Windows. Bali permite preparar, corregir y copiar el borrador local. La inserción directa en mensajes queda fuera del alcance validado porque el propio cliente puede sincronizar borradores. Las pruebas no abrieron correo personal. |
| Visual Studio y Visual Studio Code | No detectados en Inicio, PATH, rutas habituales o registro de aplicaciones. Pueden usarse los comandos de borrador local. La escritura directa en sus editores sigue pendiente, en particular la distinción verificable entre editor y consola integrada. |
| Bloc de notas | Se conserva el adaptador nativo de 1.17. Requiere el mismo campo editable y contenido original al confirmar. |

Para Edge o Chrome, «Abre el borrador de Edge» o «Abre el borrador de Chrome» requiere autorización previa del ejecutable en Aplicaciones. Si no hay una entrada de catálogo con ruta y huella verificables, se puede abrir el archivo **Borrador.html** de la carpeta del ejecutable en el navegador. La página carece de formularios y scripts. La compatibilidad de escritura se limita a esa página.

## Controles numerados y lectura

«Muestra números» requiere los permisos de Visión, identificación, lectura accesible y control semántico. Bali enumera pestañas seleccionables y menús o árboles expandibles. Los controles con riesgo detectado, los botones de acción y los campos de contraseña se excluyen. La superposición transparente se cierra al caducar, perder la ventana o detectar cambios. Antes de actuar se vuelven a comprobar los permisos, el foco y la identidad UI Automation. Cada etiqueta representa una operación tipada de selección o expansión. El teclado y el ratón siguen disponibles. El control por coordenadas permanece sin implementar.

![Etiquetas superpuestas a una ventana real de prueba](images/hands-free-1.17.1/navegacion-numerada.png)

«Qué opciones tengo» y «qué botones puedo utilizar» describen controles identificados por Windows. «Lee el texto seleccionado» requiere un campo que exponga una sola selección de hasta 1200 caracteres y pasa por los filtros locales de sensibilidad. La lectura del contenido de Codex depende de lo que su interfaz haga accesible y de los permisos visuales del usuario.

## Dictado técnico y permisos

«Modo técnico» activa símbolos hablados y unión de partes de rutas y versiones. «Término» seguido de una sigla o una entrada única del vocabulario autorizado aplica una sustitución explícita. Un identificador ambiguo se conserva. «Modo literal» cambia el tratamiento de los fragmentos posteriores. La configuración no aprende identificadores del trabajo automáticamente.

Los permisos nuevos para Codex, Word y la página del navegador nacen desactivados, incluso al migrar un perfil que ya permitía el Bloc de notas. La confirmación aplica a una inserción con destino y contenido concretos. Cambios de foco, de texto o de permiso bloquean la operación. Las credenciales y la configuración ordinaria se mantienen en el perfil habitual. Las pruebas usaron perfiles, páginas y documentos de prueba. No se llamó a DeepSeek ni se enviaron mensajes.

## Pruebas reproducibles

| Opción del ejecutable | Qué comprueba |
| --- | --- |
| `--handsfree-audio` | Nueve frases generadas por Helena. Windows Speech reconoce los comandos con las gramáticas del producto. |
| `--handsfree-flow` | Transcripciones inyectadas en el coordinador WPF, salida hablada de prueba, edición y confirmación, borrador local y recuperación. Requiere que Windows permita enfocar el documento temporal de Word. |
| `--codex-editor-check`, `--word-editor-check`, `--edge-editor-check` | Inserción mediante el adaptador sobre aplicaciones instaladas con verificación del resultado. Codex exige que el compositor esté vacío. |
| `--numbers-check`, `--computer-check` | Superposición, conservación de foco, navegación y protección de campos sobre ventanas WPF de prueba reales. |
| `--experience-check`, `--floating-check`, `--room-study-check`, `--connected-check` | Interfaz flotante, conversación con transporte simulado, Bali Life, skills y conectores. |

Cada opción recibe a continuación un directorio de evidencia separado. Los ensayos reales que encuentran otra ventana en primer plano registran un bloqueo. En esta sesión se observaron tanto inserciones verificadas como repeticiones bloqueadas por foco o por identificación de la ventana. Se conserva el resultado de cada intento. La confirmación humana aportada en 1.17 corresponde al motor de voz de partida.

## Resultados de esta compilación

- 338 comprobaciones automatizadas aprobadas. Los ensayos de audio generado reconocieron las nueve frases nuevas, incluida «Inicia dictado en Codex», con Windows Speech es-ES. El motor de reconocimiento y su selección habitual se conservaron.
- En el recorrido WPF **--handsfree-codex**, las transcripciones inyectadas prepararon una frase en memoria, corrigieron «lunes» por «martes», solicitaron su lectura, abrieron una propuesta de inserción y la confirmaron. La escritura se verificó en el compositor real. La prueba retiró su texto y verificó el campo vacío. En este recorrido se simuló la salida hablada. Los ensayos con Helena y el recorrido de conversación flotante verificaron el audio por separado.
- En ese mismo recorrido se probó el borrador técnico «SQL(datos)», su recuperación y la cancelación. La suspensión y reanudación inyectadas conservaron el consentimiento. Tres interrupciones de audio inyectadas detuvieron los reintentos. No se suspendió físicamente el equipo.
- Se verificó por separado la inserción de dos líneas en Word, el dictado en Bloc de notas y la escritura en el borrador de Edge. Se probaron cambio de pestaña, nueva pestaña, desplazamiento, lectura de selección y bloqueo del campo protegido en sus respectivos escenarios. Hubo reintentos en los que Windows cambió el foco o no permitió identificar una ventana de prueba.
- La regresión de conectores comprobó la API pública, GitHub, Wikipedia, la búsqueda local y la skill de documentos. Los recorridos de Bali Life y conversación flotante finalizaron correctamente. El reposo de la aplicación en la prueba de conexiones registró 0,47 % de CPU total y 158 MiB residentes durante seis segundos.
- Las evidencias locales se encuentran en `evidence/handsfree`. Los archivos relevantes incluyen `codex-consecutivo/runtime.txt`, `verificacion/word-editor-check/editor-word.txt`, `verificacion/edge-editor-check/editor-edge.txt`, `verificacion/workflow-real`, `entrega/handsfree-audio/audio-manos-libres.txt` y `cierre/connected-check/runtime.txt`.

## Estabilidad durante 30 minutos

El banco **VoiceSoak.ps1** mantuvo una instancia del reconocedor local durante **1801 segundos**. Alternó «Bali», silencio digital y dos frases de control de Helena, con liberación del flujo de entrada en cada ciclo. Completó **358 ciclos con cero discrepancias**. Se utilizaron 12 procesadores lógicos. Entre las muestras inicial y final el proceso de medición consumió unos 9 segundos de CPU, aproximadamente 0,04 % de la capacidad total. Pasado el primer minuto, la memoria residente osciló entre 132 y 138 MiB y terminó en 137 MiB. Estas cifras incluyen el anfitrión PowerShell y el reconocedor. La prueba empleó audio generado, sin micrófono, grabaciones personales ni transmisión. El resultado no mide falsos despertares en una habitación, suspensión física del equipo ni estabilidad de varias horas.

Registro reproducible: `evidence/handsfree/soak-cycles.csv`. Un ensayo exploratorio previo con silencio transmitido no avanzó el contador de muestras y se excluyó de estas cifras.

Ejecutable validado: `dist/BaliDesktop-1.17.1-Windows-x64/BaliDesktop.exe`. SHA-256: `CA702E0D063FBE274A6489C19BFABA57A0B5CE413B24AB115DFDFEA21C2C0686`.
