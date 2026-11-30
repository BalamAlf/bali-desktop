# Bali Desktop 1.12 — Personal Agent & Adaptive Intelligence

Rama local `development/1.12-personal-agent`, sobre el estado de desarrollo de 1.11. Compilación Windows x64 con WPF y .NET Framework 4.8.1. El ejecutable versionado está en `dist/1.12-final/BaliDesktop.exe`. Se verificó la versión 1.12.0.0 del ejecutable habitual `dist/BaliDesktop.exe`, abierto con el perfil de Windows y solo la mascota visible tras el cierre normal de 1.11. La copia recuperable de 1.11 está en `dist/1.11-contextual` y el registro de activación está en `evidence/personal-agent-1.12/final/arranque-habitual.txt`. El tag `v1.10.1-rc.1` continúa en `c26772e`.

## Objetivos y ejecución

La conversación flotante envía los objetivos al coordinador existente. `PersonalAgent` reconoce familias de objetivos acotadas y compone pasos tipados sobre el registro de herramientas, la agenda, los proyectos, la memoria y el catálogo autorizado. `WorkflowPlan` y su historial guardan la identidad del objetivo, el contexto, los límites, los pasos y sus dependencias. Una aclaración breve sobre un proyecto queda en memoria durante 60 segundos. Los resultados de observación tienen validez mientras siga seleccionado su origen. Los fragmentos visuales y documentales quedan fuera del archivo de automatizaciones.

El plan se muestra en el mismo panel flotante. La confirmación pertenece al canal y al plan exactos. Se comprueban los permisos al aprobar y antes de cada paso. En el historial de Automatizaciones aparecen los permisos, tiempos, criterios y resultados de los pasos. La apertura de una aplicación necesita observar una ventana del ejecutable identificado. El Explorador comprueba el destino de la carpeta y las lecturas necesitan datos utilizables. Cuando un destino falta, el plan anuncia el bloqueo y puede recuperar el contexto y los pendientes; el resultado se marca parcial.

Una lectura transitoriamente fallida se puede reintentar una vez. Los pasos independientes pueden continuar tras un fallo, mientras que los dependientes necesitan una verificación previa. Una apertura incierta requiere revisión humana. La pausa ocurre entre pasos y el tiempo total sigue transcurriendo. Tras recuperar un objetivo interrumpido se prepara un plan reducido con una confirmación nueva y se saltan pasos verificados. Si hubo una acción con efectos inciertos o el origen visual/documental caducó, Bali solicita revisión o una selección nueva.

### Escenarios

| Escenario | Resultado y alcance |
| --- | --- |
| Entorno de desarrollo | Usa el proyecto activo o pide su nombre exacto. Recupera decisiones y pendientes, resuelve aplicaciones y carpetas contra el catálogo. La detección de una aplicación inexistente se comprobó en WPF. Queda pendiente un recorrido con un editor y una carpeta reales del usuario. Una app empaquetada sin ejecutable identificable puede quedar «sin verificar». |
| Diagnóstico de Windows | Se comprobó un recorrido WPF de seis pasos con CPU, RAM, disco, procesos, tiempo de actividad y candidatos temporales. Los resultados son una muestra del sistema. El plan indica cómo repetir la observación durante una lentitud y no realiza cambios. |
| Error anterior | Cruza una observación autorizada y vigente con recuerdos de error pertinentes. Identifica la fuente del recuerdo y propone revisarlo. Se probaron el OCR y la accesibilidad de un error sintético, y por separado la recuperación de recuerdos. Falta una prueba integrada del recorrido completo. |
| Jornada | Consulta agenda, pendientes y vencidos. Sugiere un orden por vencimiento, prioridad y fecha. Si hay proyecto activo y permiso de memoria, añade sus datos asociados. WPF comprobó el orden con pendientes sintéticos. |
| Objetivo interrumpido | Las pruebas unitarias comprobaron la reconstrucción y el bloqueo de acciones inciertas. WPF comprobó la pausa, la reanudación, la persistencia de resultados y el aislamiento por canal. Queda por validar la recuperación tras reiniciar durante un objetivo real. |
| Procedimientos | Tras el éxito, «Recuerda este procedimiento» abre una autorización separada. WPF comprobó que la rutina se guarda para reutilización sin conceder un permiso recurrente. |
| Adaptación | Las pruebas unitarias cubrieron permisos retirados, dependencias bloqueadas, reintento de lectura y ausencia de repetición de operaciones con efectos inciertos. La sustitución automática por otra aplicación queda pendiente. |

### Autonomía, presupuestos y DeepSeek

Se conservan los cuatro niveles configurables de Automatizaciones. Los nuevos objetivos funcionan con aprobación por plan desde Asistido. Las rutinas previas conservan sus controles de programación y revocación. Los nuevos procedimientos requieren confirmación en cada uso; la reanudación contextual desatendida de estos objetivos queda pendiente. La pausa, la cancelación y los límites se gestionan con el motor y los permisos locales.

El presupuesto por objetivo local está limitado a 12 pasos, 75 segundos, 1 reintento por lectura y hasta una continuación. Los límites más bajos de Automatizaciones tienen precedencia. La acción explícita «Pedir propuesta de diagnóstico a DeepSeek» conserva la confirmación de consumo y el límite diario, utiliza el medidor existente y envía únicamente el objetivo escrito. Valida una lista cerrada de operaciones de lectura y presenta el resultado para aprobación local. Se comprobó el esquema con respuestas JSON de prueba y el transporte simulado en las regresiones del chat. El recorrido de propuesta remota real y el razonamiento híbrido libre desde voz quedan pendientes. Las pruebas generaron cero solicitudes facturables.

## Memoria contextual

El agente reutiliza los proyectos, las decisiones y los procedimientos de 1.11. Con cinco consultas sintéticas que combinaron texto exacto, paráfrasis, entidades y términos compartidos, la coincidencia exacta recuperó 1/5 primeros resultados, el índice ponderado 4/5 y las entidades 4/5. La consulta sin vocabulario compartido quedó sin coincidencia y otro proyecto con el mismo tema quedó excluido. La muestra es pequeña y no mide comprensión semántica general.

La prueba de carga separada obtuvo 100/100 búsquedas exactas con 50 000 registros, 0,0083 ms por consulta en el índice y 314,7 ms de construcción. El proceso de prueba llegó a 126,6 MiB residentes con el conjunto mayor. SQLite FTS5, medido como alternativa sin instalarlo como almacenamiento del producto, tardó 0,0183 ms por consulta en ese conjunto. Se conserva el índice de 1.11.

## Voz y visión

Se añadieron al vocabulario local de Windows Speech los objetivos y controles de pausa, confirmación y cancelación. Las transcripciones de Whisper sin puntuación de confianza pueden preparar objetivos locales de vocabulario reconocido, y el inicio de una acción requiere la confirmación separada existente. Se mantienen Microsoft Helena, sus visemas y la exclusión de captura durante la locución.

Se compararon 28 frases de Helena sintetizadas en memoria, con dos casos de ruido artificial y términos técnicos. Las cifras son de una compilación de validación con el nuevo vocabulario; la variante «Oye Bali» aún no estaba normalizada al contar los cuatro objetivos.

| Reconocedor | Transcripciones exactas | Objetivos interpretados | Tiempo medio | Carga del modelo | CPU externa media | Memoria externa pico |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Windows, sin vocabulario de automatizaciones | 13/28 | 2/4 | 0,28 s | — | — | — |
| Windows, con vocabulario de automatizaciones | 17/28 | 4/4 | 0,28 s | — | — | — |
| Whisper Tiny | 13/28 | 3/4 | 0,98 s | 64,2 ms | 3,42 s | 146,6 MiB |
| Whisper Base | 15/28 | 3/4 | 1,90 s | 88,2 ms | 6,92 s | 213,2 MiB |

GitHub y DeepSeek fueron difíciles de reconocer. Estas pruebas de decodificación no incluyen el micrófono ni voz humana mexicana. Se conservaron Tiny y Base. Small q5_1 figura en el catálogo oficial con 181 MiB y quedó sin instalar ni medir. Se mantienen las correcciones explícitas de vocabulario de Sistema y el procesamiento local del audio. [Modelos oficiales de whisper.cpp](https://huggingface.co/ggerganov/whisper.cpp)

El recorrido sintético de visión comprobó seis casos con OCR es-MX, UI Automation, controles accesibles, captura autorizada en RAM y bloqueo de campos protegidos. OCR de la ventana tardó 86 ms, UI Automation 207 ms y el proceso de prueba alcanzó 68,6 MiB. La mejora aplicada vincula el texto de un error observado con la memoria local y permite revisar su fuente.

Se evaluaron documentalmente Florence-2 base, de 230 millones de parámetros y licencia MIT, y OmniParser v2 con el detector `icon_detect_v3` y el modelo de etiquetas bajo MIT. Sus rutas publicadas añaden un entorno de inferencia y pesos al proceso de Windows. Sin una medición local, la precisión al identificar iconos, relaciones espaciales o el estado de controles y el consumo de ambos modelos quedan sin verificar. DeepSeek documenta entradas de imagen para `deepseek-flash`. La integración de Bali conserva sus solicitudes de texto y no envía capturas. [Florence-2](https://huggingface.co/microsoft/Florence-2-base) · [OmniParser v2](https://huggingface.co/microsoft/OmniParser-v2.0/blob/main/README.md) · [DeepSeek Vision](https://api-docs.deepseek.com/guides/vision/)

## Integraciones

Obsidian y OneDrive conservan búsquedas en carpetas autorizadas y disponibles localmente. GitHub y REST conservan lectura por rutas permitidas y cobertura con transporte simulado. MCP conserva descubrimiento con transporte simulado. Outlook y Calendario conservan el adaptador de Graph con alcance delegado de lectura; la autenticación real requiere una configuración independiente y queda pendiente. Los nuevos objetivos no solicitan credenciales ni activan conectores automáticamente. [Estado de las integraciones](PERSONAL_INTEGRATIONS_1.10.md)

## Pruebas, rendimiento y validación humana

- 304 comprobaciones unitarias, incluidas las 292 existentes y 12 nuevas.
- 108 comprobaciones WPF previas, 13 nuevas del agente y 6 de visión sobre ventanas sintéticas.
- En un recorrido de regresión de automatización, las cinco lecturas reales de Windows tomaron 1,24 s. La misma prueba, incluida la locución de Helena, tomó 10,07 s de pared, 1,47 s de CPU y terminó con 173,6 MiB residentes. Estas son observaciones puntuales de los recorridos, sin medición independiente de consumo prolongado.

Para probarlo, abre **Automatizar → Automatizaciones** y selecciona **Asistido** si el perfil está en Manual. Desde **Escribir a Bali**, envía «Organiza mi jornada», pide «Explícame primero qué vas a hacer» y confirma. Repite con el micrófono y con «Revisa por qué mi computadora está lenta». Para preparar el entorno de desarrollo, configura un proyecto en **Conocimiento** y asocia nombres exactos del catálogo autorizado. La aceptación de voz humana y la prueba del entorno habitual quedan pendientes.

## Capturas reales con datos sintéticos

[Plan pendiente de confirmación](images/personal-agent/objetivo-flotante.png) · [Jornada verificada en el panel flotante](images/personal-agent/jornada-verificada.png) · [Laboratorio en Automatizaciones](images/personal-agent/laboratorio-agente.png)
