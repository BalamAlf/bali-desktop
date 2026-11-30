# Bali Desktop 1.13 — Proactive Intelligence, Optimization & Stability

Rama local `development/1.13-proactive-intelligence`, sobre los cambios de 1.11 y 1.12. Compilación Windows x64, C#, WPF y .NET Framework 4.8.1. Ejecutable versionado en `dist/1.13-verified/BaliDesktop.exe`. La copia recuperable de 1.12 está en `dist/1.12-final`. La publicación 1.10.1 RC1 continúa asociada a `c26772e`.

Se cerró normalmente la instancia de 1.12 y se abrió `dist/BaliDesktop.exe` con versión 1.13.0.0. Se comprobó que respondía y que solo estaba visible la mascota. El perfil habitual conserva un respaldo local de la configuración de escritorio y las automatizaciones. La evidencia del arranque está en `evidence/proactive-1.13/arranque-habitual.txt`.

## Detección y política

El motor de vida artificial aporta necesidades, hábitos horarios, modo, autonomía y expresión de curiosidad. La iniciativa reutiliza su turno de actualización, la agenda, la memoria contextual, el catálogo autorizado y el historial verificado del agente. Evalúa oportunidades cada 45 segundos cuando está habilitada. En mantenimiento, pide una muestra en segundo plano como máximo cada tres minutos. No hay servicio ni modelo residente adicional.

La puntuación combina evidencia (36 %), utilidad (28 %), urgencia (20 %) y ajuste al contexto (16 %), y aplica un coste de interrupción y ajustes acotados por reacción. En Discreto se exige evidencia de al menos 0,90 y puntuación de 0,78. Equilibrado usa 0,62, Proactivo 0,55 y Compañero 0,49 como umbral de puntuación, con evidencia mínima de 0,60. La presentación requiere una pausa de entrada de 8 a 90 segundos, el escritorio interactivo y la mascota visible. Se aplaza durante Concentrado, Descanso, pantalla completa, horarios silenciosos, conversación, dictado, captura, locución y ejecución de objetivos. Los recordatorios programados mantienen su propia política de entrega.

Los perfiles nuevos empiezan con iniciativa desactivada. La configuración anterior explícitamente activa se traduce a Discreto con sus categorías asociadas. Equilibrado se ofrece como opción recomendada. Las intervenciones habladas requieren una opción separada y la voz de Bali habilitada. Microsoft Helena conserva sus visemas. La mascota muestra una tarjeta temporal con iconos para abrir el detalle, preparar un plan, posponer o descartar; la tarjeta usa la paleta de cada apariencia y el detalle reutiliza el editor flotante. La demostración se identifica en pantalla y sus reacciones no alimentan el historial.

## Escenarios y decisiones

| Escenario | Evidencia y comportamiento |
| --- | --- |
| Jornada | Cuenta pendientes de hoy, vencidos o prioritarios. Una prueba WPF presenta la tarjeta y permite preparar un plan local. |
| Continuidad de proyecto | Usa el proyecto seleccionado, o el asociado a la aplicación activa cuando ambos permisos de contexto se han habilitado. Los pendientes, la última actividad y los objetivos interrumpidos sirven como señales. |
| Procedimiento repetido | Agrupa secuencias autorizadas con pasos, destinos y dependencias idénticos y resultados completos. Revisa hasta 48 ejecuciones recientes. Ofrece revisar sus pasos; el nombre y el guardado se gestionan en Automatizaciones. |
| Mantenimiento | Dos muestras de RAM libre inferior al 10 % permiten sugerir un diagnóstico. Si el aviso de disco está habilitado, también comprueba espacio libre en la unidad local. Son señales observadas y requieren confirmación para iniciar un diagnóstico. |
| Conocimiento y curiosidad | Relaciona una observación visual vigente con un código identificable o dos términos coincidentes en recuerdos pertinentes. También detecta preferencias aprobadas incompatibles sobre la extensión de las respuestas. |
| Concentración | La prueba WPF registra la detección y suprime la tarjeta en modo Concentrado. |
| Aprendizaje | Aceptar, rechazar y pedir más reducen o aumentan señales de preferencia dentro del rango de −4 a +4. El silencio conserva el valor previo. La configuración permite revisar y restablecer lo aprendido. |
| Posposición | La sugerencia se vuelve a considerar después de 30 minutos si la evidencia sigue vigente y hay margen en el presupuesto. La persistencia se comprobó en Windows. |
| Composición novedosa | Un proyecto con pendientes y un procedimiento de ese proyecto que ya verificó una aplicación o carpeta genera una propuesta para revisar lo pendiente a la luz de esos pasos. La prueba de composición usa datos sintéticos. |
| Seguridad | «Ayúdame a realizarlo» prepara un objetivo. La autorización del plan sigue siendo independiente. Revocar Agenda bloqueó un plan iniciado desde una sugerencia en la prueba WPF. |

Los niveles y categorías son independientes del nivel de autonomía de Automatizaciones. El historial local guarda hasta 180 decisiones y depura entradas caducadas de más de 30 días. Registra categoría, evidencia general, puntuación, decisión y reacción. Los identificadores de proyectos y operaciones se convierten en claves opacas. No persiste texto de documentos, títulos de ventanas, contenido de recuerdos ni audio en ese historial. Un error de escritura bloquea nuevas presentaciones. Una sugerencia de conocimiento se vuelve a vincular con el mismo recuerdo y la misma observación antes de preparar el plan.

## Recuperación del agente y consulta externa

En el perfil sintético, Bali midió el disco y se pausó antes de la segunda métrica. Un evento de suspensión simulado guardó el punto de recuperación. Se cerró el proceso y se abrió una segunda instancia real con el mismo perfil de ensayo. Una confirmación suelta no reinició el objetivo. Al pedir continuar, se propuso únicamente el tiempo de actividad de Windows bajo una autorización nueva.

El transporte simulado devolvió en dos fragmentos una propuesta de lectura de disco y RAM. Bali recibió solo el objetivo explícito, validó el esquema y esperó una aprobación local. La prueba ejecutó después las dos lecturas reales de Windows. La prueba real de DeepSeek sigue pendiente de autorización. La ruta existente en **Automatizar → Automatizaciones → Pedir propuesta de diagnóstico a DeepSeek** permite probar un objetivo breve de lectura con el límite de consumo configurado.

## Voz, síntesis y percepción

El reconocimiento conserva Windows Speech, Whisper Tiny y Base, la detección local de actividad vocal, el recorte según el comienzo de voz y el filtro opcional de audio. Se amplió la gramática local con reacciones a iniciativas y con consultas técnicas acotadas sobre DeepSeek, GitHub, Codex y XML. La normalización y las correcciones de Sistema siguen asociadas al contexto. La captura, la transcripción y la ejecución son fases distintas. La comparación sintetizada mide decodificación e interpretación de objetivos, sin medir un micrófono humano.

La comparación de voz usa 28 frases sintetizadas por Microsoft Helena, incluidas siglas, nombres y órdenes compuestas, y dos pasajes con ruido artificial. La prueba WPF reprodujo la sugerencia con Helena y observó visemas sin abrir el micrófono. Whisper Small q5_1 está disponible bajo MIT con 181 MiB de disco. Vosk Small ES figura con 39 MB y licencia Apache 2.0. Ambos quedaron como alternativas documentales, sin medición en este equipo. El beneficio para español mexicano y órdenes consecutivas requiere una muestra humana. [Whisper.cpp](https://huggingface.co/ggerganov/whisper.cpp) · [Modelos de Vosk](https://alphacephei.com/vosk/models)

| Reconocedor | Exactas | Objetivos interpretados | Latencia media | Carga media | CPU externa por frase | Memoria externa pico |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Windows sin vocabulario de automatizaciones | 15/28 | 2/5 | 0,32 s | — | — | — |
| Windows con vocabulario de automatizaciones | 19/28 | 4/5 | 0,31 s | — | — | — |
| Whisper Tiny | 13/28 | 4/5 | 1,03 s | 69,5 ms | 3,60 s | 146,4 MiB |
| Whisper Base | 15/28 | 3/5 | 2,02 s | 93,3 ms | 7,39 s | 214,0 MiB |

Windows reconoció «Qué es DeepSeek» y «Qué es Codex». La orden compuesta con GitHub falló en los cuatro recorridos. El tiempo de CPU de Whisper agrega el trabajo de sus hilos y puede exceder la latencia de pared.

Supertonic ofrece español en un motor ONNX local. El código de ejemplo y el modelo tienen licencias distintas, MIT y OpenRAIL-M respectivamente. Piper ofrece síntesis local con motor GPL-3.0, y la redistribución requiere revisar también la licencia de la voz seleccionada. Son alternativas para una prueba aislada de pronunciación, latencia y distribución. No se midieron ni se incorporaron. Antes de instalar otro sintetizador habría que probar si entrega tiempos fonéticos utilizables; la amplitud de audio por sí sola no proporciona visemas. [Supertonic](https://github.com/supertone-oss-archive/supertonic) · [Piper](https://github.com/OHF-Voice/piper1-gpl) · [Eventos de System.Speech](https://learn.microsoft.com/en-us/dotnet/api/system.speech.synthesis.speechsynthesizer)

UI Automation y Windows OCR se volvieron a probar con ventanas sintéticas en español e inglés con el paquete es-MX. Se verificaron extracción de códigos de error, presencia de controles accesibles y bloqueo de ventanas protegidas. UI Automation tardó 200 ms y OCR de la ventana 81 ms, con un pico de 68 MiB para el proceso de prueba. El cambio funcional exige evidencia más específica antes de vincular un error con memoria. Florence-2 base ofrece 230 millones de parámetros bajo MIT. OmniParser v2 combina detección de regiones y etiquetas, con una variante de detector bajo MIT. La evaluación fue documental. La detección general de iconos, relaciones espaciales y estados en controles dibujados queda por verificar. [Windows OCR](https://learn.microsoft.com/en-us/uwp/api/windows.media.ocr.ocrengine) · [Florence-2](https://huggingface.co/microsoft/Florence-2-base) · [OmniParser v2](https://huggingface.co/microsoft/OmniParser-v2.0/blob/main/README.md)

## Memoria contextual

La regresión conserva la comparación de 1.12 de 1/5 para coincidencia exacta y 4/5 para el índice ponderado en su muestra original. Una segunda muestra probó seis consultas de paráfrasis, siglas, nombres, procedencia y caducidad. Inicialmente una consulta sin relación encontró registros por la palabra «del». Al excluir conectores comunes, se obtuvieron 6/6 primeros resultados esperados, incluida la abstención, en 0,357 ms para el conjunto. La búsqueda exacta de 50 000 registros de 1.11 mide velocidad del índice. El conjunto nuevo mide casos acotados de relevancia léxica. La comprensión semántica general y la evaluación con datos del usuario quedan abiertas.

## Migración a .NET 10

.NET 10 es LTS y Microsoft indica soporte hasta noviembre de 2028. El enfoque viable es una rama experimental con un proyecto WPF de SDK y un destino específico de Windows. WPF, Windows Forms y las llamadas nativas siguen siendo la base del producto. Requerirían comprobación el paquete Windows de System.Speech, el acceso a Helena, DPAPI con las credenciales del perfil anterior, UI Automation y Windows OCR mediante la proyección WinRT moderna. Whisper puede conservarse como ejecutable externo con las bibliotecas nativas actuales. La interfaz de arranque del instalador, .NET Desktop Runtime x64 y empaquetado autónomo necesitan una comparación separada. [Soporte de .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) · [Migración WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/migration/) · [WinRT en aplicaciones de escritorio](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/winrt-apis-desktop-apps)

El inventario detectó dependencias de Framework como `JavaScriptSerializer` de `System.Web.Extensions` y la proyección directa de WinRT desde los archivos `.winmd`. La migración exigiría adaptar esos puntos y comprobar los paquetes PdfPig y sus binarios y dependencias actuales. Se aconseja conservar Framework 4.8.1 para 1.13 y comparar arranque, memoria, tamaño de instalación y comportamiento antes de aprobar un cambio. El equipo no tenía un SDK de .NET 10 accesible en el inventario local, por lo que no se ejecutó una compilación experimental.

## Rendimiento, estabilidad y laboratorio

La actualización de la mascota visible sin voz pasa de 25 a 20 cuadros por segundo. La locución, las demostraciones y los estados de bajo consumo conservan sus ritmos propios. El proceso toma métricas para diagnóstico cada cinco segundos cuando el panel está cerrado, frente a una vez por segundo antes.

Las mediciones compararon dos ejecuciones de 225 segundos con cinco fases de 45 segundos y perfiles de prueba. La carga de Windows puede variar entre ellas.

| Fase | CPU 1.12 | CPU 1.13 | RAM residente 1.12 | RAM residente 1.13 |
| --- | ---: | ---: | ---: | ---: |
| Libre | 1,23 % | 0,83 % | 186 MiB | 178 MiB |
| Concentrado | 0,47 % | 0,35 % | 188 MiB | 186 MiB |
| Descanso | 0,38 % | 0,23 % | 188 MiB | 186 MiB |
| Interactivo | 0,78 % | 0,58 % | 192 MiB | 196 MiB |
| Oculto | 0,07 % | 0,02 % | 192 MiB | 187 MiB |

El laboratorio usa perfiles sintéticos concentrado, activo con aceptación, horarios variables, rechazo, silencio y varios proyectos. Ejecuta intervalos de 30 minutos durante 24 horas, 7, 30 y 90 días, con motor apagado y Equilibrado. Registra detecciones, supresiones, exposición a duplicados, decisiones y coste del algoritmo. El comportamiento humano, la suspensión física, el bloqueo y una sesión continua de un día quedan por probar.

En 90 días simulados, el perfil concentrado suprimió 4 546 oportunidades y mostró cero. El perfil que acepta vio 270 propuestas, incluidas 16 de procedimientos. El perfil que rechaza vio 185, bloqueó 67 duplicados adicionales y mostró cuatro propuestas de procedimientos. El perfil de varios proyectos vio 270 y pospuso 90. Cada escenario duró entre 9 y 28 ms de cálculo en la muestra. Los datos están diseñados para probar políticas reproducibles.

Pasaron 320 pruebas unitarias y 145 comprobaciones de Windows. Estas últimas incluyen las 127 de 1.12, diez comprobaciones nuevas de iniciativa y ocho de recuperación y propuesta remota simulada. Se observó una fase adicional de reposo de 60 segundos con la iniciativa habilitada. El consumo según cada apariencia, disco total, latencia de arranque y estabilidad durante jornadas completas requieren mediciones dirigidas.

## Integraciones y validación humana

Obsidian y OneDrive conservan el acceso a archivos locales de carpetas autorizadas. GitHub, REST y MCP conservan su cobertura con transporte simulado. Outlook y Calendario mediante Microsoft Graph requieren autenticación delegada en el perfil de destino. La detección y los planes de iniciativa son locales. [Estado previo de las integraciones](PERSONAL_INTEGRATIONS_1.10.md)

1. Abre el panel desde la bandeja, entra en **Ajustes → Vida artificial → Iniciativas locales** y elige **Equilibrado**. Puedes pulsar **Ver demostración visual** para comprobar la tarjeta con datos sintéticos.
2. Para una prueba natural, ten un pendiente relevante en Agenda, vuelve al modo Libre y deja de escribir unos segundos. Bali muestra una propuesta cuando coinciden sus límites y la política de interrupción.
3. Prueba **«Por qué me sugeriste eso»**, **«Recuérdamelo más tarde»** y **«Ayúdame a realizarlo»**. La última frase prepara un plan sujeto a confirmación.
4. Con tu micrófono, dicta **«Qué es una VPN»**, **«Qué es DeepSeek»**, **«Organiza mi jornada»** y **«Abre Visual Studio y después revisa mis pendientes»**. Puedes usar la revisión de transcripción para localizar si el error ocurrió al captar, transcribir o interpretar. La pregunta general a un proveedor remoto se prueba solamente si has autorizado ese uso.

## Capturas reales con datos sintéticos

[Sugerencia junto a la mascota](images/proactive-intelligence/sugerencia-jornada.png) · [Configuración de iniciativa](images/proactive-intelligence/configuracion-iniciativa.png)
