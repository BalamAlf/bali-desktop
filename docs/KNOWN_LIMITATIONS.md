# Compatibilidad y limitaciones

## 1.17.1 RC1

Codex recibió texto en un compositor vacío mediante transcripciones inyectadas. Word admite un documento nuevo y vacío en la prueba de inserción directa. La prueba conversacional esperó el foco hasta agotar el tiempo. Edge se verificó con Borrador.html. Outlook, Visual Studio y VS Code ofrecen borradores locales. Chrome sigue pendiente. [Compatibilidad de dictado](HANDS_FREE_EXPERIENCE_1.17.1.md)

La cuenta, los permisos y las cuotas condicionan las fuentes externas. GitHub público puede devolver 403. Graph, Outlook, Calendar, OneDrive remoto y GitHub MCP requieren validación con cuentas autorizadas. Brave necesita una clave propia. La API financiera necesita un endpoint de lectura con campos autorizados. [Estado de los conectores](CONNECTED_INTELLIGENCE_1.16.1.md)

El instalador carece de firma digital. La palabra de activación empieza deshabilitada y el reconocimiento depende del micrófono y del idioma disponible en Windows.

## Limitaciones documentadas en 1.13.0 RC1

- Candidata sin firma Authenticode. SmartScreen puede mostrar una advertencia. Se probó en un equipo Windows 11 x64. Quedan pendientes otros equipos, traslados físicos entre monitores con distintos DPI y una jornada completa.
- Windows Speech y Whisper pueden confundir siglas, nombres y frases con ruido. La prueba local con voz sintética no mide precisión con voz humana de México.
- La visión usa UI Automation y OCR. Las ventanas protegidas o con accesibilidad limitada pueden exponer menos información.
- Outlook/Graph está pendiente de autenticación. GitHub/REST y MCP se probaron con transporte simulado. OneDrive opera sobre carpetas locales sincronizadas.
- La planificación por DeepSeek de esta candidata se verificó con transporte simulado. La planificación real y la apertura del entorno de desarrollo habitual requieren validación humana.
- Si fallan ambos almacenes de revocación, Bali bloquea el proveedor durante la sesión y comunica que la revocación persistente quedó sin confirmar.
