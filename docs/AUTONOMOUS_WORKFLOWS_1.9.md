# Bali Desktop 1.9 — Autonomous Workflows

## Uso

Bali sigue siendo un programa local para Windows x64 con WPF, C# y .NET Framework 4.8.1. Abre **Automatizaciones** desde la bandeja y selecciona **Asistido**. Haz clic en Bali flotante y prueba estas frases.

- «Revisa el estado de mi computadora». Escucha el plan y di «sí» para autorizarlo. Puedes preguntar «¿cuáles?» después del resumen.
- «Prepara mi entorno de trabajo». Primero crea en **Sistema → Rutinas** una rutina llamada **Desarrollo** con el editor y la carpeta que autorizaste. Puedes duplicar la secuencia en **Automatizaciones**.
- «Abre Visual Studio, revisa mis pendientes y después ponte en modo Concentrado». Registra un editor o alias exacto en **Aplicaciones**. Los pasos dependientes se detienen si falla el anterior.
- «¿Qué estás haciendo?», «¿cuánto te falta?», «¿qué salió mal?», «pausa la tarea», «continúa la tarea» o «cancela la tarea». Para hablar durante una tarea, haz clic en Bali. La pausa se aplica entre pasos. **Detener todo** también pausa los horarios.
- «Guarda esto como una rutina». Bali pide confirmar el guardado del último plan verificado. En **Automatizaciones** puedes cambiar su nombre y alias, duplicarlo, reemplazar sus pasos, desactivarlo o eliminarlo.
- «¿Qué rutinas conoces?» y «repite lo que hicimos ayer». La segunda frase vuelve a proponer el último plan verificado de ayer, sujeto a los permisos actuales.
- «Todos los viernes revisa el espacio disponible». Guarda primero la plantilla **Espacio disponible** con ese nombre y autorízala en el nivel **Rutinas autorizadas**. Bali propone las 9:00 locales y pide confirmar. Puedes indicar otra hora numérica o ajustar fecha, hora y recurrencia en el panel.

Las otras plantillas son **Inicio del día** (agenda, pendientes y vencidos) y **Finalizar jornada** (pendientes, aplicaciones abiertas y modo Descanso). Para solicitar un cierre, indica por separado la aplicación. El cierre normal conserva la confirmación vigente de Windows y Bali.

## Motor y permisos

- **Workflow.cs** contiene los pasos tipados, dependencias, validación, estados, programación y ejecución. Las dependencias apuntan a pasos anteriores y requieren verificación. Las esperas duran hasta 20 segundos. El panel permite ajustar los límites de pasos, duración y reintentos de lectura.
- **WorkflowIntegration.cs** conecta voz y texto con las herramientas de **Sistema**, **Aplicaciones** y **Agenda**. Conserva el flujo flotante con Microsoft Helena y visemas. Para las carpetas exige que el Explorador informe la ubicación. En una aplicación comprueba que Windows acepte la activación o inicie su proceso. La respuesta de Windows no verifica por sí sola el estado de sus documentos.
- **Manual** conserva los comandos individuales. **Asistido** pide aprobación por plan. **Rutinas autorizadas** habilita la reutilización del plan exacto previamente aprobado. **Proactivo supervisado** habilita la condición local de poco espacio para rutinas autorizadas de lectura. Las programaciones y la ejecución proactiva requieren activación explícita.
- Bali comprueba las herramientas y los destinos al preparar el plan y antes de cada paso. Cambiar una rutina revoca su autorización. Las aperturas conservan la comprobación de ruta o huella del catálogo. Bali registra un efecto incierto y evita repetirlo.
- El botón de propuestas de DeepSeek pide confirmar el envío del objetivo escrito. El esquema admite exclusivamente consultas registradas y dependencias acotadas. Una propuesta inválida se descarta completa. Un plan válido aún necesita autorización local. La cuota diaria de propuestas se suma al presupuesto existente en **Inteligencia**.
- La voz conserva Windows Speech y Whisper Tiny/Base locales. Se añadieron frases de automatización, nombres y alias de rutinas, pronunciaciones de siglas y correcciones para límites de cláusula omitidos. Whisper conserva su diagnóstico sin puntuación de confianza. Una afirmación requiere evidencia suficiente de Windows o coincidencia con Whisper en el caso acotado de una afirmación débil de Windows.
- La visión de 1.8 empleaba UI Automation, Windows OCR y geometría de controles. En 1.9 el resumen identifica cuadros modales cuando el proveedor accesible expone ese estado. Los textos de pantalla y documentos se tratan como datos y no forman pasos ejecutables. [Documentación de UI Automation](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-uiautomationoverview)

Se mantiene un plan activo a la vez. El historial local guarda hasta 100 ejecuciones con autorizaciones, marcas de tiempo y estados por paso. Los textos completos de la agenda se conservan temporalmente en memoria. Los horarios y el historial están en **automatizaciones.json**, separado de la memoria y las conversaciones. El panel permite eliminar ejecuciones finalizadas.

Los horarios se comprueban mientras Bali está abierto. Si transcurren más de tres minutos, la ocurrencia se registra como omitida y la recurrencia avanza sin acumular ejecuciones. Concentrado y Descanso omiten las ejecuciones programadas. Una suspensión solicita la cancelación cooperativa del trabajo. Después de un reinicio, Bali marca las tareas en curso como interrumpidas. Las consultas pueden volver a proponerse con confirmación y los pasos con efectos requieren un plan nuevo.

## Validación y límites

Las capacidades de la referencia 1.8 se revisaron en el código y se ejecutaron sus 220 comprobaciones y sus 20 pruebas flotantes. Con 1.9 también se verificó la maximización, minimización, restauración, selección de pestañas y desplazamiento en una aplicación de prueba. Se comprobó el bloqueo por cambio de foco y campo protegido. El Bloc de notas instalado recibió texto sintético con el editor enfocado y se verificó el texto en el control. El archivo de prueba siguió vacío en disco. Se verificaron la apertura de una carpeta sintética en el Explorador y la consulta real de almacenamiento.

**Automatizadas.** La compilación 1.9 pasó 250 comprobaciones y las 20 pruebas flotantes de regresión. El flujo nuevo arrancó con transcripciones simuladas para Whisper y Windows. El audio de Helena, los visemas, el rearme del micrófono y las cinco consultas del diagnóstico se comprobaron en Windows.

La prueba flotante ampliada pasó siete comprobaciones. En el perfil aislado se omitió un horario vencido, se ejecutó una sola consulta real de un horario vigente y se verificó su estado al volver a leer el archivo local.

| Medición puntual | 1.8 | 1.9 |
| --- | --- | --- |
| Turno local WPF | 4,5 s · 1,55 % CPU · 128,4 MiB RAM | 4,5 s · 1,38 % CPU · 130,9 MiB RAM |
| Rutina anterior, prueba de regresión | 0,205 s · 0,063 s CPU | 0,152 s · 0,063 s CPU |
| Diagnóstico nuevo, cinco pasos | — | 1,27 s local. El recorrido con síntesis midió 10,65 s y 169,2 MiB |

En la comparación de nueve frases sintéticas, Windows Speech pasó de 6/9 coincidencias exactas con la gramática sin frases nuevas a 8/9 con ellas. La latencia media de decodificación fue de 0,28 y 0,24 segundos respectivamente. Whisper Tiny y Base obtuvieron ambos 6/9, con medias de 0,95 y 1,84 segundos. La frase compuesta de Windows perdió la puntuación y la preposición «en». Una prueba del planificador verifica que esa variante mantiene el mismo destino y las mismas dependencias.

La prueba del planificador y el transporte flotante simulado se ejecutaron sin cargos de DeepSeek. El dictado de Bloc de notas verificó la inserción del borrador en la aplicación real. La captación de una voz humana, sus siglas y las expresiones de español de México quedan por validar con la voz del usuario. La comparación STT usa la misma voz sintética de Helena para todos los reconocedores y mide coincidencia normalizada. Whisper Small se consideró como alternativa. El proyecto whisper.cpp publica mayor uso de memoria para Small sin cuantizar frente a Base. Se conservaron los modelos instalados. [Modelos y memoria de whisper.cpp](https://github.com/ggml-org/whisper.cpp#memory-usage)

Si un programa no expone un resultado verificable, la tarea refleja un bloqueo o una verificación parcial. El cierre de aplicaciones, la pulsación genérica de botones, los clics por coordenadas y el dictado quedan fuera del planificador. Las acciones de escritorio ya autorizadas siguen disponibles individualmente.

## Compilar y recuperar

- Ejecuta **Build.ps1** con **-Test** y elige **dist/1.9** como directorio de salida.
- Conserva la carpeta del ejecutable con sus bibliotecas. Para volver a 1.8, usa **Salir** desde la bandeja y ejecuta la copia recuperable con el mismo perfil local.
- El código de la referencia se puede restaurar con **git clone recovery/BaliDesktop-1.8.bundle BaliDesktop-1.8-recuperado** desde la carpeta del proyecto.
