# Limitaciones de 1.13.0 RC1

- Candidata sin firma Authenticode. SmartScreen puede mostrar una advertencia. Se probó en un equipo Windows 11 x64. Quedan pendientes otros equipos, traslados físicos entre monitores con distintos DPI y una jornada completa.
- Windows Speech y Whisper pueden confundir siglas, nombres y frases con ruido. La prueba local con voz sintética no mide precisión con voz humana de México.
- La visión usa UI Automation y OCR. Las ventanas protegidas o con accesibilidad limitada pueden exponer menos información.
- Outlook/Graph está pendiente de autenticación. GitHub/REST y MCP se probaron con transporte simulado. OneDrive opera sobre carpetas locales sincronizadas.
- La planificación por DeepSeek de esta candidata se verificó con transporte simulado. La planificación real y la apertura del entorno de desarrollo habitual requieren validación humana.
- Si fallan ambos almacenes de revocación, Bali bloquea el proveedor durante la sesión y comunica que la revocación persistente quedó sin confirmar.
