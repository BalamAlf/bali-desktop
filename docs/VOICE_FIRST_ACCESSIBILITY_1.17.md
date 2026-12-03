# Bali Desktop 1.17 · Accesibilidad por voz

[Comandos y prueba breve](VOICE_COMMANDS.md) · [Evaluación de motores](SPEECH_ENGINE_EVALUATION.md)

![Ajustes de accesibilidad por voz en la aplicación WPF](images/voice-1.17/accesibilidad-voz.png)

## Funcionamiento

La escucha de la palabra «Bali» requiere activación explícita en Ajustes → Voz. El detector de Windows usa una gramática española local y la entrada predeterminada. Mientras está activo presenta un indicador con parada junto a la mascota. Cuando reconoce la palabra, libera el dispositivo, dice «Te escucho» e inicia un turno a través de la captura habitual. Se suspende para escuchar el turno, durante la síntesis y cuando la mascota está oculta. El modo continuo reutiliza los tiempos de silencio, espera, permisos, confirmaciones y contexto configurados. Un turno sin voz termina localmente. Los datos de audio del detector no se escriben en disco. Activar el detector o la conversación continua no concede permisos a aplicaciones, conectores ni a DeepSeek.

El control del escritorio sigue utilizando acciones semánticas y verificación de resultados. El dictado trabaja primero en memoria. Para escribir, se vuelve a comprobar ventana, identidad del campo, foco, sensibilidad y contenido original inmediatamente antes de la operación. Se puede revisar o editar el borrador y pedir su lectura. La inserción automática está admitida en Bloc de notas de Microsoft. La compatibilidad de Word, Outlook, navegadores, Visual Studio y editores de asistentes requiere validación individual de campos y aplicaciones. El borrador y la copia explícita siguen disponibles en el panel de control de escritorio. Las etiquetas numeradas sobre aplicaciones quedan pendientes; se conserva la selección ordinal de controles identificados con UI Automation. La parada hablada funciona durante una fase de escucha; durante la reproducción utiliza la parada manual.

## Verificación en Windows

| Tipo | Resultado observado |
| --- | --- |
| Comprobaciones automatizadas | 335 aprobadas. Incluyen eliminación de palabras y frases en el borrador, párrafos, permisos y campos protegidos. |
| Audio generado por Helena | Dos detecciones de «Bali» y dos rechazos esperados. En la gramática de autorización Windows reconoció «sí» y «sí, autorizo» y rechazó las negativas como aprobación. |
| Transcripciones inyectadas en WPF | Turnos consecutivos sin clic, voces de respuesta, reinicio de captura tras el audio, cancelación y transporte de conversación simulado. |
| Aplicaciones reales | Explorador abrió una carpeta de prueba. Bloc de notas recibió el dictado sintético en su documento de prueba sin guardar cambios en disco. Una aplicación WPF de prueba permitió verificar desplazamiento, selección de pestaña, cambios de ventana y bloqueo por pérdida de foco. |
| Conectores y skills | Lectura de documentos locales, skill supervisada y consulta pública de Wikipedia correctas. GitHub público devolvió HTTP 403 por cuota anónima agotada. También afectó al ejemplo de API personalizada que usa GitHub. |
| Bali Life | Desplazamiento y descanso sobre la cama verificados. |
| Voz humana | Pendiente. El ensayo breve figura en la guía de comandos. |

Los registros están en las carpetas locales de evidencia `evidence/voice117`, `evidence/voice117-final` y `evidence/voice117-release`. El ejecutable acepta un directorio de evidencia después de cada opción, por ejemplo `--wake-audio`, `--computer-check`, `--floating-check` y `--stt-compare`. El banco de audio escribe resultados de reconocimiento de frases sintéticas.

## Rendimiento y límites

En 16 segundos de reposo durante la prueba WPF, la aplicación registró 1,31 % de CPU total del equipo y 213 MiB residentes. Durante el tramo de conversación por texto registró 1,66 % y 219 MiB. Un turno hablado local de 4,6 s registró 1,98 % y 151 MiB. En Bali Life, recorrer la habitación y acostarse registró 1,63 % y 226 MiB durante cinco segundos. Son muestras breves del equipo de prueba. Quedan pendientes la medición prolongada del detector con micrófono real y del dictado continuo, la precisión en ruido doméstico y la validación de pronunciación humana. Las pruebas se realizaron sin servicios de voz de pago.