# Bali Desktop 1.10 — Personal Integrations & Experience

## Auditoría y navegación

En 1.9, dos filas mezclaban 19 áreas de uso diario, configuración y diagnóstico. La bandeja repetía muchas rutas de los paneles, y para escribir siempre había que abrir Conversar. Las herramientas de agenda, documentos, visión, control del escritorio y automatización ya estaban programadas y se reutilizan. Los identificadores internos de las páginas anteriores conservan sus accesos.

| Área anterior | Ubicación en 1.10 |
| --- | --- |
| Inicio disperso entre General, Agenda y Sistema | Inicio, con modo, agenda de hoy, actividad y accesos frecuentes |
| Conversar, historial, proveedor y recuerdos | Conversar, entrada flotante desde la mascota y gestión de recuerdos en Conversar |
| Pendientes y recordatorios | Agenda |
| Automatizaciones, Agentes y Herramientas | Automatizar |
| Conocimiento, notas y Documentos | Conocimiento |
| Aplicaciones, Sistema, Visión y Control de escritorio | Escritorio, con dictado y mantenimiento |
| Proveedores personales | Conexiones |
| Selector, tamaño, opacidad y posición | Apariencia |
| General, Voz, Inteligencia, Personalidad, Vida artificial, Habla y Diagnóstico | Ajustes |

El menú contextual ofrece escritura y voz, pendientes, rutinas, modo, apariencia y ajustes. La bandeja agrupa el control del escritorio y las acciones técnicas. Se mantuvo el clic izquierdo para hablar y el derecho para abrir el menú.

## Diseño y recursos investigados

Se eligieron recursos WPF nativos para conservar .NET Framework 4.8.1 y el compilador existente. El sistema centraliza los colores de superficie, contraste y campos en los recursos de la ventana. Usa Segoe UI, posiciones en píxeles de pantalla con escala DPI, filas de navegación de 36 DIP, botones de 38 DIP en el panel y 34 DIP en la conversación compacta. Conserva el foco y los estados nativos de WPF. La aplicación distingue el tema claro, oscuro y el tema de Windows de la apariencia de la mascota. [Guía de diseño de Windows](https://learn.microsoft.com/en-us/windows/apps/design/)

| Alternativa | Compatibilidad, instalación y decisión |
| --- | --- |
| UI UX Pro Max | Proyecto de Next Level Builder con licencia MIT. El repositorio declara soporte de Codex CLI mediante su herramienta de inicialización. La ruta oficial documentada usa los comandos npm install -g ui-ux-pro-max-cli y uipro init --ai codex, con Python 3 para su buscador. Sus recomendaciones de contraste, tipografía y espaciado se pueden trasladar a WPF, pero sus referencias y ejemplos se orientan a pilas web. npm y el instalador amplían la superficie de dependencias, por lo que no se instalaron. [Repositorio y licencia](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) |
| Frontend Design | Fuente publicada por Anthropic para interfaces del navegador. Sus criterios de jerarquía son transferibles. El paquete publicado incluye una licencia propia y su objetivo es producir frontend web. No se asumió soporte oficial de Codex ni se instaló el paquete. [Fuente y licencia de la skill](https://github.com/anthropics/skills/tree/main/skills/frontend-design) |
| WPF UI 4.3.0 | NuGet ofrece destinos compatibles, incluido net481, con sus bibliotecas auxiliares. Licencia MIT. Aporta navegación y controles modernos, con coste de adaptar plantillas y empaquetado. [Paquete y dependencias](https://www.nuget.org/packages/WPF-UI/4.3.0) |
| ModernWpfUI 0.9.6 | NuGet declara net452/net462, compatibles con 4.8.1. Sus estilos Fluent aportan temas, con una nueva capa de plantillas. Licencia MIT. [Paquete](https://www.nuget.org/packages/ModernWpfUI/0.9.6) |
| MaterialDesignThemes 5.x | El paquete 5.0.0 publica net462 y XAML Behaviors como dependencia. Aporta controles y estados visuales. Su lenguaje visual añade una capa innecesaria para esta aplicación. Licencia MIT. [Paquete y dependencias](https://www.nuget.org/packages/MaterialDesignThemes/5.0.0) |
| Fluent y WPF nativo | Se aplicaron criterios de navegación, foco, densidad y tipografía de Windows con controles WPF existentes. Los requisitos se cubren sin una instalación adicional. [Guía de diseño de Windows](https://learn.microsoft.com/en-us/windows/apps/design/) |

## Conversación y mascotas

**Escribir a Bali** abre la ventana junto a la mascota con el foco en el mensaje. Enter envía, Mayús+Enter escribe otra línea y Escape cancela o cierra. El botón **DeepSeek** es el envío explícito de una consulta abierta y conserva las verificaciones de proveedor, privacidad y presupuesto. Puedes copiar el texto, usar el micrófono y abrir Conversar desde **Más**. En **Ajustes → General** eliges solo texto, voz con texto disponible o ambos, y si la ventana permanece al cambiar de aplicación.

La conversación usa la misma sesión y el mismo contexto temporal que la voz. En la prueba de seguimiento se escribió una consulta sobre una API y se continuó por voz en el mismo tema. Los resultados de conectores se marcan como locales y quedan fuera del contexto enviado al proveedor. **Más → Corregir transcripción** permite editar la última transcripción. El diccionario aprobado y editable sigue en **Escritorio → Sistema**.

**Classic** y **Minimal** mantienen su dibujo. **Orb** y **Retro Pixel** comparten el motor de 15 poses y los siete visemas. El selector permite dirigir el color, brillo y movimiento de las nuevas apariencias. El estilo, tamaño, opacidad, posición, movimiento reducido y modo compacto se guardan en el perfil existente. La aprobación de los nuevos estilos corresponde al usuario.

## Conectores y permisos

| Conector | Estado en 1.10 |
| --- | --- |
| Obsidian | Lectura local implementada. Selección explícita de carpeta, búsqueda de Markdown, títulos, referencias, etiquetas y apertura de una coincidencia única con el protocolo de Obsidian. Se probó una bóveda sintética. [Protocolo oficial de Obsidian](https://obsidian.md/help/Extending+Obsidian/Obsidian+URI) |
| OneDrive sincronizado | Búsqueda local en una carpeta autorizada y apertura de tipos de documento permitidos. El conector no descarga archivos en línea ni considera puntos de reanálisis. |
| GitHub | GET de repositorio, incidencias, pull requests, actividad y README en el repositorio elegido. Es posible usar datos públicos o un token de lectura. El transporte, extracción y bloqueos se probaron de forma simulada. |
| REST | URL HTTPS exacta, métodos restringidos a GET, destino permitido, lectura con esquema acotado, cuota y tiempo configurables. El catálogo de origen está limitado a rutas revisadas de api.github.com. Un futuro adaptador para Control de Tarjetas necesita su contrato y autorización específicos. Se evaluó OpenAPI como formato de datos descriptivos. La importación de especificaciones y la habilitación de nuevos orígenes quedan pendientes. [Especificación OpenAPI](https://spec.openapis.org/oas/latest.html) |
| Outlook y calendario | Adaptador Microsoft Graph de lectura con un alcance elegido, correo o calendario. La sesión real y la autenticación interactiva están pendientes. Requiere un registro independiente en Entra como aplicación móvil y de escritorio, identificador de cliente, audiencia adecuada, navegador del sistema con retorno http://localhost y consentimiento delegado a Mail.ReadBasic o Calendars.ReadBasic. MSAL.NET publica un destino .NET Framework compatible. La entrega no instala MSAL y el adaptador solo acepta un token delegado ya aprobado. [Registro de escritorio](https://learn.microsoft.com/en-us/azure/active-directory/develop/scenario-desktop-app-registration) · [Permisos Graph](https://learn.microsoft.com/en-us/graph/permissions-reference) · [MSAL.NET](https://www.nuget.org/packages/Microsoft.Identity.Client/) |
| MCP de GitHub | Cliente acotado para el origen oficial de solo lectura. Incluye negociación y descubrimiento de herramientas Streamable HTTP 2025-06-18, con transporte simulado. El catálogo se presenta como datos, la ejecución de herramientas remotas queda pendiente. El SDK oficial publica netstandard2.0, pero añade dependencias de DI, transporte y serialización. No se instaló un SDK auxiliar, servidor ni transporte stdio. [SDK C#](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/src/ModelContextProtocol/ModelContextProtocol.csproj) · [Configuración del servidor](https://github.com/github/github-mcp-server/blob/main/docs/server-configuration.md) |

Los seis proveedores quedan sin configurar por defecto. Los permisos de lectura caducan a los 30 días y se vuelven a comprobar al ejecutar. Las credenciales se cifran con DPAPI CurrentUser y se separan por proveedor. Hay límites de peticiones, tiempo y tamaño. Las rutas de red vienen de un registro cerrado, con HTTPS sin redirecciones. Las búsquedas locales tienen límite de archivos, profundidad y lectura. El diario guarda estados de ejecución y operación, sin respuestas ni credenciales.

El plan **Prepara mi resumen del día** consulta agenda y pendientes. Puede incluir el alcance exacto autorizado de Graph al preparar el plan. Se confirma en cada ejecución y Bali comprueba que siga vigente. Los planes con conexiones externas no se programan ni se ejecutan por iniciativa cognitiva.

## Voz y visión

Windows Speech, Whisper y Helena se mantuvieron. La prueba anterior de 1.9 con voz sintética sirve para distinguir captura, transcripción e interpretación. En 1.10 se añadió corrección escrita y se verificó el paso de texto a voz. El resultado con una persona, en ruido y en español de México, requiere validación humana. La visión usa UI Automation y OCR de Windows. El resumen indica selección y disponibilidad de controles, además de posición y diálogos modales. Se guarda la ventana anterior al abrir la entrada flotante. Florence-2-base fue evaluado por documentación. Su ruta de referencia agrega un modelo y un entorno de inferencia. No se incorporó. [Ficha de Microsoft](https://huggingface.co/microsoft/Florence-2-base)

## Validación y archivos

Pasaron 271 comprobaciones automatizadas, 20 pruebas flotantes de regresión, 7 de automatizaciones y 6 de experiencia WPF. Las seis últimas verificaron la navegación, el selector de cuatro muestras y la conversación flotante. Las transcripciones y el transporte de red se simularon en ese recorrido. El audio y los visemas de Helena se observaron en Windows. Las pruebas no hicieron solicitudes facturables ni conectaron cuentas reales.

| Medición | Resultado |
| --- | --- |
| Turno flotante comparable en 1.9 | 4,5 s · 1,38 % de CPU del equipo · 130,9 MiB |
| Turno flotante comparable en 1.10 | 4,5 s · 1,47 % · 129,4 MiB |
| Recorrido de apertura, capturas y texto a voz en 1.10 | 4,37 s de pared · 2,77 s de CPU acumulada · 194,1 MiB |
| Animación al dejar solo Bali flotante, después del recorrido | Minimal 0,68 % · Classic 0,95 % · Orb 0,68 % · Retro Pixel 0,86 % |

La última comparación usa muestras de aproximadamente 1,5 segundos en un solo proceso. El conjunto de trabajo de 200,5 a 206,4 MiB incluye los recursos ya usados por la interfaz y la voz. Estos datos no son una medición de latencia de servicios externos ni una comparación estadística de memoria por apariencia. La ubicación se probó con coordenadas de monitor negativo y área reducida, además de las ventanas WPF en el escritorio de prueba. Quedan pendientes combinaciones de resolución y DPI en varios monitores físicos.


Para compilar, ejecuta **Build.ps1 -Test** y pasa **dist/1.10** como directorio de salida. Para recuperar 1.9, selecciona previamente Classic o Minimal si has usado uno de los dos estilos nuevos, cierra Bali y ejecuta la copia 1.9 con sus bibliotecas. El código y las dependencias de 1.9 están en el mismo directorio de recuperación.
