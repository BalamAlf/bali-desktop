# Limitaciones de 1.10.1 RC1

- Primera candidata sin firma Authenticode. Se probó en un equipo Windows 11 x64. Quedan pendientes otros equipos, traslados físicos entre monitores con distintos DPI y sesiones prolongadas.
- Windows Speech y Whisper pueden confundir siglas, nombres y frases con ruido. La prueba local con voz sintética no mide precisión con voz humana de México.
- La visión usa UI Automation y OCR. Las ventanas protegidas o con accesibilidad limitada pueden exponer menos información.
- Outlook/Graph está pendiente de autenticación. GitHub/REST y MCP se probaron con transporte simulado. OneDrive opera sobre carpetas locales sincronizadas.
- Si fallan ambos almacenes de revocación, Bali bloquea el proveedor durante la sesión y comunica que la revocación persistente quedó sin confirmar.
