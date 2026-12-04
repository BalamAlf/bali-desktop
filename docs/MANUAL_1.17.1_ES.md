# Bali Desktop

**Manual de usuario · 1.17.1 RC1 · Windows x64**

Conversación en el escritorio, asistencia personal y un mundo virtual que puedes cuidar a tu ritmo.

![Bali en el Diorama de latón](images/release-1.17.1/diorama.png)

Edición en español de la cuarta distribución pública candidata.

<!-- pagina -->

## Índice

- [1. Instalar y empezar](#1-instalar-y-empezar)
- [2. Menú, apariencias y modos](#2-menú-apariencias-y-modos)
- [3. Conversar por texto y voz](#3-conversar-por-texto-y-voz)
- [4. Configurar DeepSeek](#4-configurar-deepseek)
- [5. Mi día y Memoria](#5-mi-día-y-memoria)
- [6. Herramientas y control del escritorio](#6-herramientas-y-control-del-escritorio)
- [7. Objetivos, automatizaciones e iniciativas](#7-objetivos-automatizaciones-e-iniciativas)
- [8. Conexiones y documentos](#8-conexiones-y-documentos)
- [9. Bali Life](#9-bali-life)
- [10. Inventario, decoración y juego](#10-inventario-decoración-y-juego)
- [11. Privacidad y permisos](#11-privacidad-y-permisos)
- [12. Solución de problemas y preguntas frecuentes](#12-solución-de-problemas-y-preguntas-frecuentes)

- [13. Inicio rápido con movilidad limitada](#13-inicio-rápido-con-movilidad-limitada)
- [14. Fuentes públicas y API de lectura](#14-fuentes-públicas-y-api-de-lectura)
- [15. Instalar y usar una skill](#15-instalar-y-usar-una-skill)
- [16. Dictado técnico y Codex](#16-dictado-técnico-y-codex)

Abre esta edición sin conexión desde **Ajustes → Manual sin conexión (PDF)**. También está junto a `BaliDesktop.exe`.

<!-- pagina -->

## 1. Instalar y empezar

1. Descarga el instalador o el ZIP Windows x64. Guarda también **SHA256SUMS.txt** en la misma carpeta.
2. En PowerShell, ejecuta `Get-FileHash .\BaliDesktop-1.17.1-RC1-Setup-x64.exe -Algorithm SHA256`. Compara el valor completo con la línea del instalador. Para el ZIP usa su nombre en el mismo comando. Las letras mayúsculas y minúsculas equivalen.
3. Ejecuta el instalador. Si usas el ZIP, extráelo por completo y abre `BaliDesktop.exe` en la carpeta extraída. Bali aparecerá sobre el escritorio y su icono quedará en la bandeja de Windows.
4. Haz clic derecho sobre Bali. Abre **Ajustes** para elegir el tema, el tamaño y el micrófono. Para salir, abre **Ajustes → Salir** desde el menú de la mascota o de la bandeja.

**Requisitos.** Windows x64 y .NET Framework 4.8.1. Micrófono, salida de audio e Internet se usan según la función. Reserva espacio para el archivo descargado y su copia extraída. Los ejecutables de esta candidata se distribuyen sin firma de código. Windows SmartScreen puede mostrar un aviso de editor desconocido. Verifica su origen y la suma SHA-256.

**Actualizar.** Cierra Bali antes de instalar otra versión. Haz una copia de `%LOCALAPPDATA%\BaliDesktop` con Bali cerrado. La versión portátil utiliza el mismo perfil del usuario de Windows. Trátalo como privado.

![Pantalla inicial de Bali](images/release-1.17.1/inicio.png)

<!-- pagina -->

## 2. Menú, apariencias y modos

Desde el menú puedes abrir **Conversar**, **Mi día**, **Asistente**, **Memoria**, **Bali Life** y **Ajustes**. El acceso **Accesibilidad por voz** reúne las opciones de manos libres. También puedes abrir el menú con el botón de opciones que aparece al acercar el cursor. Si Bali está oculto o ignora los clics, abre el menú de la bandeja de Windows.

1. Abre **Ajustes** y escribe `apariencia` o `movimiento reducido` en el buscador.
2. Elige Classic, Minimal, Orb o Retro Pixel. Puedes cambiar el tema, la posición de las acciones y el editor, el tamaño y la intensidad visual.
3. Abre **Ajustes → Modo** en el menú flotante para cambiar el comportamiento. Usa Libre para más iniciativa, Interactivo para una presencia más discreta, Concentrado durante el trabajo y Descanso cuando quieras reducir interacciones. Revisa en Agenda si deseas que Bali lea recordatorios explícitos en Concentrado o Descanso.

Los menús admiten teclado. Usa Tab para pasar entre controles, las flechas para recorrer un menú y Enter para elegir. Escape cierra menús.

![Los cuatro estilos de Bali](images/release-1.17.1/apariencias.png)

<!-- pagina -->

## 3. Conversar por texto y voz

1. Haz clic derecho y elige **Conversar → Escribir a Bali**. Escribe `¿Qué pendientes tengo hoy?`. Pulsa Enter o la flecha. Usa Mayús + Enter para agregar un salto de línea.
2. La respuesta y el historial aparecen en el mismo panel flotante. Puedes copiar o reproducir respuestas desde sus acciones, minimizar el panel y volver al borrador. Cancela el turno activo si deseas interrumpir una respuesta.
3. Para hablar, usa el micrófono del panel o **Conversar → Hablar con Bali**. Espera la indicación de escucha. Bali intenta resolver los comandos locales primero y puede pedir confirmación si la frase es dudosa.

En **Ajustes**, busca `micrófono`. Selecciona el dispositivo y prueba una frase local. Windows Speech depende de los idiomas de reconocimiento instalados. Si prefieres Whisper local, prueba Tiny para menor uso de recursos o Base para una segunda opción. En **Voz de Windows**, elige una voz disponible, como Helena cuando esté instalada, y configura volumen y lectura automática. La boca acompaña la reproducción. Bali evita escuchar mientras habla.

![Editor flotante con transporte DeepSeek simulado](images/release-1.17.1/conversacion.png)

<!-- pagina -->

## 4. Configurar DeepSeek

1. En la plataforma oficial crea una API key. Comprueba el saldo y las tarifas vigentes.
2. En **Ajustes**, busca `DeepSeek`. Abre **DeepSeek y modelo**, pega la clave en el campo protegido y guárdala. Habilita el proveedor según los controles mostrados.
3. Selecciona un modelo disponible en el proveedor. Configura peticiones diarias, presupuesto mensual y longitud de respuesta. Una salida más larga puede consumir más tokens. El presupuesto de Bali es una estimación y no cubre consumos realizados fuera de la aplicación.
4. Revisa las opciones de contexto. Puedes permitir que se incluyan mensajes de la sesión, recuerdos autorizados, hábitos o estados relevantes. Activa el envío directo por voz solo si lo deseas.
5. Lee el aviso de la **prueba controlada**. Si aceptas el posible cargo, inicia una prueba. Una respuesta HTTP válida confirma la conexión. Pregunta `¿Qué es una VPN?` desde el editor flotante para comprobar el uso normal.

Puedes desactivar el proveedor o eliminar la credencial desde la misma sección. Bali guarda la clave cifrada con DPAPI para tu usuario de Windows. Los límites y permisos siguen aplicándose a cada consulta. Las propuestas de ejecución conservan su confirmación propia.

Documentación y tarifas vigentes en [DeepSeek API Docs](https://api-docs.deepseek.com/).

![Ajustes simplificados y categorías](images/release-1.17.1/ajustes.png)

<!-- pagina -->

## 5. Mi día y Memoria

**Agenda y pendientes.** Abre **Mi día → Agenda**. Completa el texto y la fecha del elemento, decide si quieres un recordatorio único o repetido y guárdalo. Desde su lista puedes marcar un pendiente, editarlo o quitarlo con confirmación. Pregunta `¿Qué tengo hoy?` para consultar tus elementos locales.

**Proyectos y conocimiento.** En **Memoria**, abre **Conocimiento** para registrar un proyecto, una nota, una decisión o contexto útil. Usa términos del proyecto para encontrar información. Revisa los resultados antes de reutilizar un dato.

**Recuerdos.** En **Ajustes**, busca `memoria` o `exportar recuerdos`. Revisa y edita lo que Bali puede recordar. Puedes quitar recuerdos, exportar copias locales y elegir qué recuerdos pueden acompañar consultas en línea. El historial visible de una conversación pertenece a su sesión. Para retener información de forma explícita usa una nota o un recuerdo.

**Ejemplo.** Crea el pendiente «Revisar borrador» para mañana. Añade una nota al proyecto «Viaje». Al día siguiente pregunta por tu jornada y abre Conocimiento para recuperar la nota.

![Vista de los recuerdos del perfil de demostración](images/release-1.17.1/memoria.png)

<!-- pagina -->

## 6. Herramientas y control del escritorio

1. En **Asistente**, abre **Aplicaciones** o **Control de escritorio**. Revisa primero los permisos y habilita únicamente los destinos o acciones necesarios.
2. Pide `Abre la calculadora`. Si Bali solicita confirmación, acepta solo cuando reconozcas la aplicación y el nombre de la acción. Puedes revocar autorizaciones en **Ajustes → Privacidad y seguridad**.
3. Para leer una ventana, ponla en primer plano y usa la opción de lectura o pide `Lee la ventana`. Bali puede usar la estructura accesible de Windows y OCR. El contenido disponible depende del programa y del idioma de OCR.
4. Para acciones más delicadas, revisa el alcance de la propuesta y confirma cada paso según la política mostrada. Cancela si cambió la ventana de destino. Los controles protegidos o contenidos que Windows no expone pueden quedar fuera de alcance.

Puedes consultar información local, abrir destinos permitidos y preparar acciones desde texto o voz. Una respuesta informativa de DeepSeek no autoriza ejecutar herramientas. Los permisos de una aplicación no conceden acceso general a las demás.

![Etiquetas sobre los controles de una ventana de prueba](images/release-1.17.1/numeros.png)

<!-- pagina -->

## 7. Objetivos, automatizaciones e iniciativas

**Objetivos.** Pide un resultado concreto, por ejemplo `Prepara una revisión de mis pendientes`. Lee el plan y su alcance. Confirma los pasos solicitados, comprueba el resultado y retoma los pasos pendientes desde el objetivo. Detén el plan si cambia tu intención.

**Rutinas.** En **Asistente → Herramientas y automatizaciones**, revisa los pasos, las condiciones y el destino de la rutina. Usa un nombre descriptivo. Pruébala con acciones reversibles, verifica su resultado y revisa el historial. Desde la bandeja puedes **Detener automatizaciones**.

**Iniciativas.** En **Ajustes → Vida artificial**, busca `nivel de iniciativa`. Consulta el motivo de una sugerencia, posponla o descártala. Baja el nivel o cambia de modo si hay más avisos de los que deseas. Un aviso no aprueba un plan ni concede permisos.

**Personalidad.** Ajusta la expresividad y las preferencias de vida artificial desde Ajustes. Si buscas una sesión tranquila, combina Concentrado o Descanso con movimiento reducido. El laboratorio de diagnóstico queda en Avanzado.

![Propuesta de objetivo en el panel flotante](images/release-1.17.1/objetivo.png)

<!-- pagina -->

## 8. Conexiones y documentos

1. En **Memoria → Documentos**, agrega un archivo o una ubicación que quieras consultar. Abre solo archivos que reconozcas. Busca una expresión concreta y verifica el fragmento con su documento de origen.
2. Usa Obsidian con ubicación local autorizada. Las carpetas de OneDrive que Bali puede leer deben estar sincronizadas y disponibles localmente. Si un archivo está en línea únicamente, descárgalo desde Windows primero.
3. Abre **Ajustes → Conexiones**. Selecciona el servicio y revisa el destino, su alcance, las operaciones permitidas y sus límites. Revoca el acceso cuando dejes de usarlo.
4. Las conexiones de GitHub, REST o MCP dependen de los permisos y la configuración del servicio. Outlook y Microsoft Graph requieren su propia autenticación. El estado de una conexión local no verifica automáticamente una cuenta remota.

Cuando una tarea mezcla datos locales y un proveedor externo, revisa qué contexto autorizas. Para una búsqueda privada usa Documentos o Conocimiento en el equipo.

![Configuración de conexiones](images/release-1.17.1/conexiones.png)

<!-- pagina -->

## 9. Bali Life

1. Abre **Bali Life** en el menú de la mascota. Si es la primera vez, activa el modo desde la configuración. Vuelve a abrir la habitación.
2. Pulsa **selector Bali Life** para elegir **Diorama de latón**, **Puerto de píxeles** o **Taller personalizable**, o ajustar la escala. Tu elección se conserva al reiniciar.
3. Acerca el puntero a Bali o a un objeto para ver su silueta. Pulsa sobre Bali para acariciarlo. Con el botón derecho puedes consultar su estado. Pulsa la cama para descansar, la computadora para sentarse y usarla, la ventana para observar o las plantas para cuidarlas. Los menús de cama y escritorio ofrecen lectura, despertar o dibujo cuando corresponde.
4. Abre la estación para escoger comida o **Recargar energía**. Bali se desplaza antes de empezar la actividad. Puedes cancelarla desde el control de actividad.
5. Abre **Cuidados** para ver alimentación, energía, diversión, descanso y curiosidad. Entra al diario o al estado desde ahí. Puedes pausar la evolución o desactivar el modo y conservar su progreso.

Bali Life utiliza el estado local de la mascota. Las acciones del cuarto no consultan a DeepSeek.

![Bali de cuerpo completo en el Diorama de latón](images/release-1.17.1/diorama.png)

<!-- pagina -->

## 10. Inventario, decoración y juego

- **Inventario.** Abre el icono de la caja. Revisa alimentos, accesorios y objetos desbloqueados. Elige un alimento disponible y espera a que Bali llegue a la estación. Usa **Reponer despensa** desde la sección de alimentos cuando corresponda.
- **Personalización.** Elige material de carcasa, luz, acabado y accesorios para cabeza, rostro, espalda, pecho o muñeca. Usa **Guardar** para conservar la selección o **Cancelar** para salir de la vista previa.
- **Decoración.** Elige la cama, escritorio, alfombra, plantas, lámpara u otro objeto. La edición se muestra en Taller personalizable. Puedes probar iluminación y volver a tu habitación elegida al cerrar.
- **Juegos.** Abre el icono del mando o pulsa la zona de juego. Observa el orden de los símbolos y repítelo cuando se habiliten los botones. Completar una partida aumenta la diversión y concede experiencia. Usa **Ver** para repetir la demostración o **Cancelar** para terminar.

![Inventario de Bali Life](images/release-1.17.1/inventario.png)

<!-- pagina -->

## 11. Privacidad y permisos

El perfil local incluye preferencias, recuerdos, permisos y progreso. Queda en `%LOCALAPPDATA%\BaliDesktop`. Usa el mismo usuario de Windows para restaurar datos protegidos con DPAPI. Evita copiar el perfil a un repositorio o carpeta pública.

1. En **Ajustes → Privacidad y seguridad**, revisa permisos de aplicaciones, escritorio y servicios conectados.
2. Revoca la autorización que ya no necesitas y comprueba el estado del servicio. Para retirar una clave de DeepSeek, usa **Eliminar clave**. En la plataforma del proveedor puedes revocar la clave original.
3. Antes de una exportación o eliminación, revisa el elemento seleccionado. Las notas locales exportadas pueden contener tus propios datos. Guarda la copia en una carpeta de confianza.
4. Deshabilita las funciones de contexto externo si solo quieres procesamiento local. Los conectores y DeepSeek son independientes. Comprueba ambos desde Ajustes.

La captura de voz se inicia con una acción de escucha configurada. El diagnóstico de reconocimiento puede comparar proveedores con audio de prueba local. Las operaciones de escritorio y las automatizaciones están sujetas a sus autorizaciones y al contexto activo de Windows.

<!-- pagina -->

## 12. Solución de problemas y preguntas frecuentes

- **Bali no aparece.** Busca el icono en la bandeja y elige mostrarlo. Comprueba si activaste «Ignorar clics» o si el modo actual oculta temporalmente la mascota. Usa **Restaurar posición** desde Ajustes.
- **Detecta voz sin transcripción.** Revisa el micrófono predeterminado, abre el diagnóstico y graba una frase completa. Confirma el idioma de Windows Speech o compara con Whisper local. Desconecta temporalmente un dispositivo que Windows esté usando por error.
- **DeepSeek devuelve un error.** Si ves 401, valida la clave. Para 402, comprueba saldo. Para 403 o 404, revisa permisos o modelo. Para 429, espera y revisa límites. Para 5xx o tiempo agotado, comprueba el estado del proveedor y tu conexión. Si Bali agotó su límite diario, espera al reinicio del periodo o modifica tu límite deliberadamente.
- **Respuesta incompleta.** Revisa el aviso de límite de salida. Ajusta la longitud de respuesta dentro de tu presupuesto o pide una contestación más corta.
- **No puedo interactuar en Bali Life.** Comprueba que la evolución esté activa y que no haya una partida o edición abierta. Termina o cancela esa actividad. Si el objeto queda pequeño, vuelve al 100 % de escala.
- **¿Necesito una cuenta?** Las funciones locales y Bali Life funcionan sin cuenta en línea. DeepSeek y algunos conectores necesitan sus propias credenciales.
- **¿Puedo leer este manual sin Internet?** Sí. Abre el manual desde Ajustes. El PDF se incluye con el instalador y en el ZIP. Los enlaces a sitios externos requieren conexión.

Más ayuda en [el repositorio de Bali Desktop](https://github.com/BalamAlf/bali-desktop) y en [su galería](https://github.com/BalamAlf/bali-desktop/blob/v1.17.1-rc.1/docs/GALERIA_1.17.1.md).

<!-- pagina -->

## 13. Inicio rápido con movilidad limitada

1. Abre el menú de la mascota y elige **Accesibilidad por voz**. Activa «Escuchar la palabra Bali en este equipo» si quieres iniciar turnos sin tocar el ratón. En una instalación nueva empieza desactivado. El primer consentimiento se da en pantalla.
2. Di «Bali». Espera a que termine «Te escucho» antes de hablar. Prueba «¿Cuánta energía tienes?». Para seguir después de la respuesta, di «Activa la conversación continua».
3. Abre **Dictado y permisos** y autoriza solo el destino que vas a utilizar. Para practicar dentro de Bali, di «Prepara un borrador local». Dicta «La reunión es el lunes», di «Cambia lunes por martes» y después «Léelo».
4. Para trabajar en un editor autorizado, enfócalo e inicia un nuevo dictado. Di «Inserta el texto», escucha qué inserción propone Bali y responde «sí» si coincide. «Cancela el dictado» descarta el turno. «Recupera el borrador» recupera el texto que todavía esté disponible en la sesión.
5. Di «Muestra números» y luego «Selecciona el número tres» si esa etiqueta identifica el control deseado. Cuando cambie la ventana, pide «Actualiza los números».
6. «Termina la conversación» termina los turnos consecutivos. «Deja de escuchar» apaga también el detector. Puedes detener la escucha y las acciones desde el acceso de la mascota.

![Opciones de accesibilidad en el menú de Bali](images/release-1.17.1/accesibilidad.png)

<!-- pagina -->

## 14. Fuentes públicas y API de lectura

1. Abre **Conexiones** en Ajustes o di «Abre mis conexiones». Selecciona Wikipedia o GitHub público. Revisa el servicio, el alcance y los límites antes de autorizar la lectura.
2. Desde la conversación flotante pide «Busca en Wikipedia Sistema Solar». En GitHub elige un repositorio público permitido. Comprueba la fuente que acompaña la respuesta. Para seguir publicaciones, revisa el repositorio y el permiso de la automatización antes de activarla.
3. Para consultar tu propia API, configura un nombre, un destino HTTPS público fijo y los campos JSON permitidos. Por ejemplo, en un servicio que devuelva información de un proyecto, selecciona `name,description`. Guarda un token en el campo protegido solo si tu servicio lo necesita. Autoriza la lectura y pide «Consulta mi API autorizada».
4. Revisa los campos devueltos. Una dirección privada, una redirección o una operación de escritura queda fuera del alcance de este conector. Puedes retirar el permiso desde Conexiones.
5. Si GitHub devuelve 403, revisa la cuota antes de intentarlo de nuevo. Para fuentes locales, selecciona la bóveda de Obsidian o los documentos concretos que quieras leer.

**Según el servicio.** Brave Search necesita credenciales propias. Microsoft Graph, Outlook y Calendar requieren una aplicación Entra, autenticación y consentimiento. GitHub MCP requiere autenticación y validación con el servidor. OneDrive remoto está pendiente. Para consultar una API financiera personal hacen falta un destino y campos autorizados.

![Centro de conexiones de Bali](images/release-1.17.1/conexiones.png)

<!-- pagina -->

## 15. Instalar y usar una skill

Una skill describe pasos que Bali puede proponer. Los ejemplos están en la carpeta `skills\examples` de la distribución. Para practicar, usa la que busca documentos.

1. Prepara una carpeta de prueba con un documento que puedas consultar y autorízala como fuente local. Abre el centro de skills desde Conexiones o di «Muéstrame las skills».
2. Elige la importación desde carpeta o ZIP. En carpeta, selecciona la que contiene `bali-skill.json`. Revisa el nombre, los pasos y los permisos. Activa la skill que quieras usar.
3. En el editor flotante escribe «Usa skill document-finder Horizonte», sustituyendo Horizonte por una palabra de tu documento. Comprueba el origen y el destino que aparecen en la propuesta.
4. Confirma el paso si corresponde. Revisa el resultado y la fuente antes de usarlo. Si el plan requiere un servicio sin permiso, abre Conexiones y decide si quieres autorizarlo. También puedes cancelar el plan.
5. Al terminar, puedes desactivar la skill y revocar por separado el permiso de la fuente. Los ejemplos de finanzas necesitan una API propia configurada.

![Centro de skills declarativas](images/release-1.17.1/skills.png)

<!-- pagina -->

## 16. Dictado técnico y Codex

1. Abre un compositor vacío de Codex. Desde **Accesibilidad por voz → Dictado y permisos**, autoriza el dictado y ese destino. Autoriza control de ventanas si Bali debe traer el editor al frente.
2. Di «Inicia dictado en Codex» y dicta en frases cortas. Prueba «Revisa los cambios del lunes», «Cambia lunes por martes» y «Léelo». Para escribir símbolos, di «Modo técnico», «término ese cu ele», «abre paréntesis», «datos» y «cierra paréntesis». Obtendrás `SQL(datos)`. «Modo literal» restablece el dictado normal.
3. Di «Inserta el texto». Comprueba el destino y responde a la confirmación. El texto queda en el compositor. Enviar el mensaje y aprobar operaciones de Codex son decisiones independientes.
4. Si cambiaste de ventana, vuelve al mismo campo y di «Reanuda el dictado». Si el contenido del campo ha cambiado, recupera el borrador dentro de Bali para revisarlo.

**Compatibilidad comprobada.** Codex recibió texto en un compositor real vacío con transcripciones inyectadas. Bloc de notas recibió texto real. Edge se verificó en la página local Borrador.html. En Word se comprobó la inserción en un documento nuevo y vacío; el recorrido conversacional completo sigue pendiente.

**Otras aplicaciones.** En Outlook, Visual Studio y VS Code usa el borrador local y «Copia el borrador». La inserción directa está pendiente. Chrome sigue pendiente de verificación. Para desplazarte en ventanas compatibles prueba «Ve al principio» o «Desplázate hacia abajo». El destino debe seguir siendo el autorizado.

[Guía de comandos por voz](https://github.com/BalamAlf/bali-desktop/blob/v1.17.1-rc.1/docs/VOICE_COMMANDS.md)
