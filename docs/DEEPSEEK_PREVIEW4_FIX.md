# Corrección de conversación DeepSeek en Bali Desktop

## Causa reproducida

En la rama experimental, la flecha y Enter invocaban `SendCompact(false)`. Una pregunta general llegaba a `SubmitTyped` después de pasar por las rutas locales, pero el indicador de envío local impedía crear el turno online. WPF reprodujo el bloqueo con «¿Qué es una VPN?» y un proveedor simulado antes de aplicar la corrección. El botón explícito DeepSeek seguía disponible.

El ejecutable habitual `dist/BaliDesktop.exe` y Preview 4 son compilaciones distintas, pero abren el mismo perfil normal de Windows. El historial de Git entre 1.13 RC1 y Preview 4 conserva el proveedor HTTP, la credencial protegida, el flujo de streaming y el enrutamiento de voz. El único cambio de Bali Life dentro de la conversación flotante en ese intervalo fue añadir un acceso a la habitación en el menú. La rama ya heredaba el comportamiento local de la flecha. El último consumo anterior a esta corrección constaba como completado y registraba 88 tokens de entrada y 220 de salida. La base también superó el recorrido de voz con transcripciones simuladas, por lo que no se observó una caída común del proveedor ni se pudo atribuir el síntoma de voz a Bali Life.

## Corrección

- Los comandos, la memoria y las herramientas locales conservan la prioridad. En la ventana flotante, la flecha y Enter pueden enviar una pregunta informativa si DeepSeek está habilitado y ya fue verificado. Las preguntas con una intención indefinida siguen disponibles mediante el botón DeepSeek.
- La ruta hablada mantiene el reconocimiento local, sus preferencias de envío y sus confirmaciones. Si el envío no puede comenzar, Bali distingue el proveedor deshabilitado, la ausencia de credencial y la verificación pendiente.
- El estado de conexión conserva la causa conocida. El transporte distingue autenticación, saldo, permisos, modelo o recurso, parámetros, límite, red, tiempo de espera, error de servidor y cancelación. El procesamiento SSE registra el consumo informado incluso si el servidor marca el flujo como interrumpido. Los mensajes técnicos usan categorías seguras y los reintentos automáticos siguen deshabilitados.
- Se conservaron el proveedor, el modelo, el perfil habitual, la credencial DPAPI, los límites configurados y los datos de Bali Life.

## Comprobaciones

- **Cuenta y red.** DPAPI recuperó la credencial con el usuario habitual de Windows. DNS y TCP 443 respondieron. La negociación directa fue TLS 1.3 y la solicitud HTTPS sin credencial devolvió HTTP 401. El diagnóstico autenticado de cuenta devolvió HTTP 200 con saldo disponible, sin registrar el importe ni ejecutar inferencia. El endpoint de chat y el identificador `deepseek-flash` coinciden con la documentación vigente.
- **Simuladas.** Las pruebas locales comprobaron la solicitud HTTP, los límites, la cancelación, el tiempo de espera y el procesamiento SSE. En WPF se comprobó la conversación por flecha y Enter, recuperación después de un error y una cancelación, continuación en la misma ventana, herramientas locales y Bali Life activado y desactivado. El recorrido de voz usó transcripciones controladas, apertura real del micrófono y locución local con Helena.
- **Real y autorizada.** Un solo POST con «¿Qué es una VPN?» y el mensaje genérico del sistema, con historial, recuerdos, estado y hábitos excluidos. HTTP 200 en 2.005 ms. Llegaron 64 fragmentos SSE con contenido, se observó streaming en la conversación flotante y Microsoft Helena Desktop terminó la locución. El límite intencional de 64 tokens dejó el texto cortado al final. El registro del perfil habitual guardó 91 tokens de entrada y 64 de salida, 155 en total y USD 0,0001041 de coste pico estimado por Bali.
- **Pendientes.** Queda repetir el recorrido con una frase pronunciada por el usuario. La cancelación en curso y el siguiente turno se probaron con el transporte simulado para respetar la autorización de una sola solicitud real.

Referencias oficiales de DeepSeek. [Chat Completions](https://api-docs.deepseek.com/api/create-chat-completion/) · [Modelos y precios](https://api-docs.deepseek.com/quick_start/pricing/) · [Saldo](https://api-docs.deepseek.com/api/get-user-balance/) · [Errores](https://api-docs.deepseek.com/quick_start/error_codes/).

## Entrega

Ejecutable en `dist/bali-life-deepseek-fix/BaliDesktop.exe`. Se verificó su arranque con el perfil habitual y únicamente Bali flotante visible. Bali Life conserva la activación del usuario. El diagnóstico aislado y el registro de arranque se encuentran en `evidence/deepseek-regression`.

Las rutas de conversación y diagnóstico se ajustaron en `ConversationPanel.cs`, `CompactChat.cs`, `FloatingVoice.cs`, `DeepSeek.cs` y `DeepSeekDiagnostics.cs`. Las comprobaciones enfocadas se encuentran en `CompactSendEvidence.cs`, `VoiceTests.cs` y `DeepSeekLiveEvidence.cs`, con sus puntos de entrada en `App.cs` y `Tests.cs`.