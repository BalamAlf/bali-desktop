# Bali Desktop

Bali Desktop es un compañero digital personal para Windows que combina vida artificial, conversación, asistencia de escritorio y automatización personal. Prioriza el procesamiento local y te permite decidir cuándo usar servicios externos.

![Bali Desktop con Classic, Minimal, Orb y Retro Pixel](docs/images/release-rc1/hero.png)

**1.13.0 RC1 · Segunda distribución candidata para Windows x64.** [Descargas de GitHub Releases](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.13.0-rc.1)

## Qué puedes hacer

- Conversar por escrito en **Escribir a Bali**. El editor crece dentro de la misma ventana y conserva el borrador y la sesión al cambiar de aplicación.
- Hablar con Bali mediante Windows Speech o Whisper local y escuchar respuestas con sincronización labial.
- Elegir entre Classic, Minimal, Orb y Retro Pixel. Las cuatro apariencias comparten el motor de expresiones, emociones y personalidad adaptativa.
- Consultar agenda, recordatorios, proyectos, decisiones y preferencias guardadas en la memoria contextual.
- Preparar objetivos, aprobar un plan, verificar los resultados y retomar pasos pendientes tras reiniciar.
- Recibir sugerencias locales sobre jornada, proyectos y procedimientos cuando la iniciativa esté activada. Puedes ver el motivo, posponer o descartar la sugerencia. Los planes conservan su confirmación independiente.
- Leer ventanas mediante UI Automation y OCR de Windows. Usar DeepSeek de forma opcional con credenciales, presupuesto y contexto configurables.

| Sugerencia de jornada | Memoria contextual |
| --- | --- |
| ![Sugerencia con acciones junto a Bali](docs/images/proactive-intelligence/sugerencia-jornada.png) | ![Recuerdos y proyectos en Conocimiento](docs/images/contextual-memory/conocimiento-memoria.png) |

| Objetivo de diagnóstico | Conversación flotante |
| --- | --- |
| ![Plan de diagnóstico de Windows pendiente de confirmación](docs/images/personal-agent/objetivo-flotante.png) | ![Jornada verificada en el editor flotante](docs/images/personal-agent/jornada-verificada.png) |

| Classic | Minimal | Orb | Retro Pixel |
| --- | --- | --- | --- |
| ![Classic](docs/images/release-rc1/classic.png) | ![Minimal](docs/images/release-rc1/minimal.png) | ![Orb](docs/images/release-rc1/orb.png) | ![Retro Pixel](docs/images/release-rc1/retro-pixel.png) |

[Galería de la candidata](docs/RELEASE_GALERIA.md)

## Instalar y empezar

1. Abre [GitHub Releases](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.13.0-rc.1) y descarga el instalador o el ZIP para Windows x64. Comprueba el SHA-256 con el archivo `SHA256SUMS.txt`.
2. Ejecuta el instalador, o extrae todo el ZIP en una carpeta y abre **BaliDesktop.exe**.
3. Acerca el cursor a Bali para abrir las acciones de voz, escritura y opciones. Elige una apariencia y concede permisos solo a las herramientas que quieras usar.
4. Para probar sugerencias, elige un nivel en **Ajustes → Vida artificial → Iniciativas locales**. DeepSeek es opcional y las iniciativas se calculan localmente.

La candidata requiere Windows x64 y .NET Framework 4.8.1. Se verificó en Windows 11 x64. Se recomiendan 4 GB de RAM del equipo y 350 MiB libres para descargar y extraer o instalar. El micrófono es opcional. Las conexiones externas requieren Internet. El ejecutable y el instalador carecen de firma de código. [Instalación, requisitos y recuperación](docs/INSTALLATION.md)

## Datos y conexiones

Bali guarda el perfil en `%LOCALAPPDATA%\BaliDesktop`, también cuando se usa desde el ZIP. El historial del chat permanece en memoria durante la sesión. Los permisos son locales, las credenciales usan DPAPI para el usuario de Windows y las configuraciones de DeepSeek controlan el contexto que puede salir del equipo. [Privacidad](docs/PRIVACY.md)

| Integración | Estado comprobado |
| --- | --- |
| Windows Speech y Whisper Tiny/Base | Reconocimiento local con audio de prueba. Los idiomas y las voces de Windows dependen del equipo. |
| DeepSeek | El usuario verificó una respuesta real en una versión previa. La planificación de objetivos de esta candidata se comprobó con transporte simulado. |
| Obsidian y archivos de OneDrive | Obsidian verificado con datos sintéticos. OneDrive se limita a carpetas sincronizadas localmente. |
| GitHub y REST | Lectura acotada y transporte simulado. |
| MCP | Descubrimiento y transporte probados con datos de prueba. |
| Outlook / Microsoft Graph | Pendiente de autenticación real. |

[Limitaciones conocidas](docs/KNOWN_LIMITATIONS.md) · [Detalles de las integraciones](docs/PERSONAL_INTEGRATIONS_1.10.md) · [Validación de la distribución](docs/RELEASE_VALIDATION.md)

## Desarrollo

El motor cognitivo y la memoria local son independientes de WPF. Un coordinador conserva los turnos de voz y escritura. Herramientas y automatizaciones aplican autorizaciones en el equipo. Las apariencias comparten el motor de expresiones y los conectores se gestionan desde su propia sección. [Arquitectura](docs/ARQUITECTURA.md) · [Compilación](docs/BUILD.md) · [Dependencias y avisos](installer/THIRD-PARTY.md) · [Cambios](CHANGELOG.md)

Después de esta candidata, la hoja de ruta continúa con **1.14 Connected Intelligence**, **1.15 Bali Life** y **2.0 Unified Bali**. [Hoja de ruta](docs/ROADMAP.md)
