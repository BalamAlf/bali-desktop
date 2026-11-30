# Bali Desktop 1.11 · Memoria contextual

La rama local `development/1.11-contextual-memory` parte del tag `v1.10.1-rc.1` y del commit `c26772e`. La candidata 1.11 se compila con C#, WPF y .NET Framework 4.8.1. El ejecutable de desarrollo queda en `dist/1.11-contextual/BaliDesktop.exe`.

## Qué recuerda Bali

- **Trabajo.** Reutiliza la conversación en RAM y el coordinador de turnos para preguntas de seguimiento, referencias, avisos y aprobaciones. Puede recuperar un segundo punto numerado. La opción «no guardes esta conversación» excluye los nuevos recuerdos y el historial compartido durante la sesión.
- **Episódica y semántica.** Se guardan decisiones, hechos y preferencias cuando el usuario lo pide o lo autoriza en Conocimiento. Las inferencias y las hipótesis quedan pendientes. Se conserva la procedencia, la identidad, la fecha, la última utilización, la vigencia, el proyecto y el permiso de transferencia.
- **Procedimental y prospectiva.** Los proyectos relacionan rutinas y documentos mediante sus referencias. Los pendientes proceden de la agenda existente. Guardar una relación o un recuerdo no concede autorización para abrir, leer ni ejecutar lo referenciado.

Conocimiento permite buscar, filtrar por tipo, consultar fuentes, editar, eliminar una selección, exportar y administrar proyectos. La memoria se puede desactivar, usar temporalmente en RAM o guardar con autorización. Los proyectos persistentes se guardan en los datos del asistente personal que ya contienen la agenda. Se pueden crear, consultar, actualizar, archivar y retomar desde el chat.

## Recuperación, privacidad y conducta

Un índice invertido local normaliza acentos y combina términos distintivos, entidades, un vocabulario pequeño de equivalencias, relevancia, recencia, uso y proyecto. Excluye recuerdos vencidos. Con muchos registros, la construcción se realiza en segundo plano y las búsquedas esperan a que el índice vigente esté disponible. El índice vive en memoria. Al eliminar un recuerdo, se invalida la versión anterior y se descartan las actualizaciones tardías que lo mencionen.

La preferencia explícita y no contradictoria de respuestas cortas reduce el límite de salida de DeepSeek sin compartir el texto de la preferencia. Una sugerencia optativa de pendientes se emite con baja frecuencia en Libre e Interactivo. La preferencia de menor iniciativa puede inhibirla. La revisión de inactividad, también optativa, señala duplicados, vigencias y posibles conflictos sin eliminar decisiones ni reemplazar originales.

Las consultas de memoria se resuelven localmente. El contexto externo usa el presupuesto existente, descarta duplicados y exige tanto el permiso general como el individual. El texto se presenta como dato no confiable. Los recuerdos temporales, locales, pendientes, sensibles o con patrones de inyección detectados quedan excluidos. La procedencia se puede consultar en el chat. El filtro de sensibilidad es heurístico.

La asociación con la aplicación requiere activar el ajuste de memoria y los permisos de Visión. Una asociación ambigua se queda sin proyecto inferido. Una lectura de pantalla solicitada puede sugerir un recuerdo local si coincide un término distintivo de un error. No se guardan capturas ni se añade vigilancia del escritorio. El OCR conserva sus limitaciones.

## Compatibilidad

El archivo de recuerdos de RC1 mantiene su formato de lista. La lectura agrega los campos de esquema 1 sin cambiar identificadores ni sobrescribir el archivo al abrir. La primera escritura explícita usa el reemplazo atómico existente. Los proyectos agregan campos compatibles a los datos personales. Los perfiles con archivos ilegibles requieren recuperación manual. Los respaldos históricos pueden conservar recuerdos que se eliminaron después. Antes de retroceder a RC1, conserva aparte los archivos de 1.11, porque RC1 no escribe sus campos nuevos.

## Laboratorio y rendimiento

El laboratorio comparó 100 consultas sintéticas de correspondencia exacta por conjunto. Los tiempos son medias por consulta. SQLite FTS5 se midió en RAM con la biblioteca del sistema. El lector JSON y las políticas del perfil son los mismos que en la arquitectura anterior.

| Recuerdos | Crear índice local | Consulta local | Recorrido lineal | Consulta FTS5 | Tamaño JSON |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 100 | 5,928 ms | 0,2298 ms | 0,277 ms | 0,0323 ms | 31.291 B |
| 1.000 | 7,764 ms | 0,0049 ms | 3,093 ms | 0,0080 ms | 313.891 B |
| 10.000 | 72,809 ms | 0,0060 ms | 17,597 ms | 0,0188 ms | 3.148.891 B |
| 50.000 | 345,863 ms | 0,0132 ms | 71,114 ms | 0,0171 ms | 15.788.891 B |

El índice local y FTS5 recuperaron 100/100 consultas exactas en cada conjunto. FTS5 construyó el índice de 50.000 registros en 127,883 ms. El laboratorio completo registró 126,4 MiB residentes con 50.000 registros. Se eligió mantener el índice en RAM para evitar una migración a una segunda representación persistente y aprovechar el filtro de privacidad y proyectos. La primera muestra incluye arranque de código. El corpus sintético no mide precisión en lenguaje libre ni latencia de DeepSeek. Las escrituras JSON explícitas siguen siendo síncronas.

En un recorrido WPF con perfil aislado se observaron 2,39 % de CPU del equipo y 140,6 MiB residentes en 6,04 s de reposo inicial. Tras probar el chat y la voz se observaron 0,62 % y 191,0 MiB durante 5,02 s. Las muestras son breves y corresponden al proceso completo.

Se revisó la opción de embeddings locales ONNX. El MiniLM multilingüe consultado pesa 470 MB en la variante oficial optimizada O1. Su inferencia no se midió en este equipo. [SQLite FTS5](https://www.sqlite.org/fts5.html) · [Tamaño publicado del modelo](https://huggingface.co/sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2/blob/main/onnx/model_O1.onnx) · [ONNX Runtime](https://onnxruntime.ai/docs/install/)

## Pruebas y voz

Pasaron 292 comprobaciones unitarias y las 97 regresiones de RC1 en Windows. Las 11 pruebas unitarias nuevas comprueban migración, aislamiento, caducidad, memoria temporal, metadatos, eliminación y fallos de escritura. Las 11 comprobaciones nuevas de WPF verifican proyecto, agenda, preferencias, fuentes, olvido con confirmación, la misma ventana flotante y locución de Helena con transcripción controlada. DeepSeek usó transporte simulado en las regresiones.

Whisper Tiny y Base se conservan. El reconocedor de Windows puede aprovechar frases con nombres de proyectos autorizados y comandos de memoria. La prueba separa el recorrido de memoria de una evaluación de precisión de voz. Sigue pendiente probar voz humana de México, siglas, nombres poco comunes, ruido y proyectos reales. No hay medición específica del coste de consolidación durante uso prolongado. La recuperación aproximada se apoya en términos y equivalencias acotadas.

[Conversación flotante con un proyecto sintético](images/contextual-memory/memoria-flotante.png) · [Memoria en Conocimiento](images/contextual-memory/conocimiento-memoria.png)

## Probarlo

Abre «Escribir a Bali» o inicia la escucha y prueba «Crea un proyecto llamado Desarrollo», «Recuerda que decidimos usar VPN para las pruebas» y «Qué recuerdas de este proyecto». Tras recuperar un solo recuerdo, pregunta «De dónde obtuviste esa información». Para probar el olvido, usa «Olvida esta información» y después «Confirma el olvido». Desde Conocimiento puedes probar vigencia, exportación y memoria temporal o desactivada.

Usa `BaliDesktop.exe --memory-check "carpeta temporal"` para reproducir las pruebas WPF aisladas y `--memory-benchmark "carpeta temporal"` para el laboratorio sintético. La release y el instalador publicados corresponden a RC1.

La instancia habitual ejecuta 1.11.0.0 desde `dist/BaliDesktop.exe` en modo flotante. Se guardó un respaldo de los archivos de datos sujetos a migración dentro del perfil de Windows, en `respaldo-rc1-antes-de-1.11-d23c24fa`. El respaldo previo de la distribución RC1 permanece en `recovery/1.10.1-rc1-consolidated`.
