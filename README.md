# Bali Desktop

Bali Desktop es un compañero digital para Windows. Conversa por voz o texto, organiza tu día y cuida a Bali en una habitación retrofuturista.

![Bali Desktop con las cuatro apariencias y el Diorama de latón](docs/images/release-1.17.1/presentacion.png)

**1.17.1 RC1 · Cuarta distribución pública candidata para Windows x64.** Requiere .NET Framework 4.8.1.

| Descargas | Documentación |
| --- | --- |
| [Instalador x64](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/BaliDesktop-1.17.1-RC1-Setup-x64.exe) | [Manual PDF en español](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/BaliDesktop-1.17.1-RC1-Manual-ES.pdf) |
| [ZIP portátil x64](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/BaliDesktop-1.17.1-RC1-Portable-x64.zip) | [Manual Markdown](docs/MANUAL_1.17.1_ES.md) |
| [SHA256SUMS.txt](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/SHA256SUMS.txt) | [Galería de capturas](docs/GALERIA_1.17.1.md) |

## Qué puedes hacer

- **Conversar.** Escribe o habla desde el editor flotante. Elige Windows Speech o Whisper local y escucha las respuestas con las voces de Windows y sincronización labial. DeepSeek es opcional y usa los límites y permisos que configures.
- **Organizar tu día.** Consulta agenda, pendientes y recordatorios. Guarda notas, decisiones y proyectos en la memoria contextual.
- **Usar el asistente.** Abre aplicaciones autorizadas, lee ventanas con UI Automation u OCR y revisa los planes y confirmaciones de objetivos y automatizaciones.
- **Accesibilidad por voz.** Activa la escucha local desde el menú de la mascota. Puedes dictar, corregir, escuchar el borrador y autorizar su inserción en un editor compatible. La palabra «Bali» y la escucha permanente vienen desactivadas. [Guía de comandos](docs/VOICE_COMMANDS.md)
- **Conectores y skills.** Consulta GitHub público o Wikipedia desde el panel flotante. Puedes autorizar una bóveda local, seleccionar campos de una API HTTPS e instalar skills declarativas desde carpeta o ZIP. Revisa la fuente y confirma las herramientas propuestas.
- **Cuidar a Bali.** Explora el Diorama de latón, el Puerto de píxeles y el Taller personalizable. Alimenta a Bali, recarga energía, cambia accesorios, decora el taller y juega a memoria visual.

| Menú flotante | Ajustes simplificados | Conversación flotante |
| --- | --- | --- |
| ![Destinos y accesibilidad por voz en el menú](docs/images/release-1.17.1/menu.png) | ![Categorías y buscador de Ajustes](docs/images/release-1.17.1/ajustes.png) | ![Editor y mascota con respuesta de prueba](docs/images/release-1.17.1/conversacion.png) |

Classic, Minimal, Orb y Retro Pixel comparten las expresiones y la personalidad.

![Cuatro apariencias y seis expresiones](docs/images/release-1.17.1/apariencias.png)

## Empezar

1. Comprueba la suma SHA-256 de tu descarga. Ejecuta el instalador o extrae todo el ZIP y abre **BaliDesktop.exe**.
2. Haz clic derecho sobre la mascota. Abre **Ajustes** para elegir apariencia, micrófono y permisos.
3. En **Ajustes → Manual sin conexión (PDF)** encontrarás la guía local. En **Bali Life** puedes activar la habitación cuando quieras.

La candidata y el instalador se distribuyen sin firma de código. El mismo perfil local se utiliza desde el ZIP y desde la instalación. Las credenciales se cifran con DPAPI para el usuario de Windows. Consulta los requisitos y el alcance de las integraciones antes de usarlas. [Instalación](docs/INSTALLATION.md) · [Privacidad](docs/PRIVACY.md) · [Integraciones](docs/PERSONAL_INTEGRATIONS_1.10.md) · [Limitaciones](docs/KNOWN_LIMITATIONS.md)

## Conexión y compatibilidad

Las funciones de agenda, memoria, dictado local y Bali Life se ejecutan en el equipo. Las consultas a fuentes públicas requieren Internet y están sujetas a cuotas. DeepSeek y Brave requieren cuenta propia y pueden generar cargos. Graph y GitHub MCP quedan pendientes de autenticación y verificación real. OneDrive remoto sigue pendiente de validación.

La inserción en Codex se verificó con transcripciones inyectadas en el compositor real vacío. En Word se verificó la inserción directa en un documento nuevo. Edge se comprobó en el borrador local. Outlook, Visual Studio y VS Code disponen de borrador local. Chrome queda pendiente. [Compatibilidad y pruebas](docs/HANDS_FREE_EXPERIENCE_1.17.1.md)

## Proyecto

[Publicación 1.17.1 RC1](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.17.1-rc.1) · [Distribución 1.15 RC1](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.15.0-rc.1) · [Publicaciones anteriores](https://github.com/BalamAlf/bali-desktop/releases) · [Cambios](CHANGELOG.md) · [Hoja de ruta](docs/ROADMAP.md) · [Arquitectura](docs/ARQUITECTURA.md) · [Compilación](docs/BUILD.md) · [Avisos de terceros](installer/THIRD-PARTY.md)
