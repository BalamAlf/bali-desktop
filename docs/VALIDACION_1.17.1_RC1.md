# Validación de Bali Desktop 1.17.1 RC1

La rama de partida fue `development/1.17-voice-first-accessibility`, con origen recuperable en `d1a19210bc61a28c828d8488cd65a4823d5a6409`. La versión pública anterior apuntaba a `a0bd82adb36fd68c86ce03d33351fd6c8ab8afb2`. Se verificó una copia Git recuperable antes de preparar la distribución.

## Compilación y recorridos

- Ejecutable x64 de .NET Framework 4.8.1. La candidata superó las 338 comprobaciones automatizadas.
- La aplicación WPF conservó el editor y la sesión durante las respuestas, el streaming y la cancelación con transporte DeepSeek simulado. Se comprobaron las cuatro apariencias, la memoria, las iniciativas, el agente personal y las automatizaciones en perfiles sintéticos.
- La lectura de GitHub público y Wikipedia utilizó sus servidores reales. Una API HTTPS devolvió exclusivamente los campos seleccionados. Una skill instalada desde un paquete declarativo encontró un documento sintético tras confirmar el plan. Al reiniciar se conservaron el permiso de GitHub, la skill y la revocación probada.
- Microsoft Helena proporcionó el audio de control. La prueba local distinguió «Bali» de frases ajenas. En el editor de Codex se inyectaron transcripciones, se corrigió el borrador y se comprobó una única inserción confirmada. Después se retiró el texto sintético. La captura se limitó al campo. La confirmación humana de la palabra de activación corresponde a la etapa 1.17.
- Se verificaron etiquetas numeradas sobre una ventana real de prueba. Edge recibió el dictado en Borrador.html y confirmó el cambio de pestaña. Word recibió texto en un documento nuevo y vacío. En el recorrido conversacional WPF de Word expiró la espera del foco. Outlook, Visual Studio y VS Code disponen de borrador local. Chrome queda pendiente.
- En Bali Life se comprobó la llegada a la cama en los tres escenarios. El recorrido ejercitó el juego, el inventario, el guardado de accesorios, la cancelación de decoración y la autonomía.
- La medición previa de 30 minutos y 358 ciclos corresponde al proceso de medición. Sus resultados de 0,04 % de CPU y 137 MiB de RAM no describen el consumo total de la aplicación. En seis segundos de reposo durante la prueba de conexiones, el ejecutable registró 0,58 % de CPU del equipo y 158 MiB de RAM.
- Costes externos de las pruebas: cero llamadas facturables a DeepSeek.

## Privacidad y licencias

Los cuatro commits de desarrollo se revisaron buscando rutas personales, patrones de claves y archivos de perfil. La galería utiliza perfiles de prueba. Se comprobaron DPAPI CurrentUser y los límites de lectura, revocación y confirmación. Los datos personales no forman parte del empaquetado. Se verificaron los hashes de ambos modelos locales contra el inventario de licencias. [Avisos de terceros](../installer/THIRD-PARTY.md)

## Paquetes

| Archivo | Bytes | SHA-256 |
| --- | ---: | --- |
| BaliDesktop-1.17.1-RC1-Setup-x64.exe | 96014687 | `8d5ed3436e73971ad8483d9ee65d800490a9cb0154bed92499fea260f2a540e8` |
| BaliDesktop-1.17.1-RC1-Portable-x64.zip | 99289685 | `012d174f0ec30cc68ce764ad2b35c5c62c0d1d7e70e2d5d71e0c1943c2ea55f2` |
| BaliDesktop-1.17.1-RC1-Manual-ES.pdf | 1194479 | `eee59d65399ccbef54c4f0b5ce885b58e5613a92f6a17b8ae5e8b9ba52d045df` |

El archivo SHA256SUMS.txt ocupa 315 bytes y su SHA-256 es `ea125c728ed612e6273974e8c9838704c317494c3d906a08a66f29008d322fd4`. El ejecutable extraído del ZIP coincide byte por byte con el compilado. El ZIP contiene 44 archivos, seis ejemplos de skills y el PDF. El botón del manual en Ajustes abrió la copia extraída en el lector Edge.

La galería local contiene 31 imágenes, incluida una portada formada por dos capturas. El manual contiene 18 páginas renderizadas y revisadas, índice navegable y marcadores. El instalador y el ZIP se prepararon desde la misma selección de archivos. El ZIP conserva el perfil en `%LOCALAPPDATA%\BaliDesktop`. El instalador carece de firma Authenticode. [Manual](MANUAL_1.17.1_ES.md) · [Galería](GALERIA_1.17.1.md) · [Comandos](VOICE_COMMANDS.md)

## Instalación y publicación

Se ejecutaron los instaladores de 1.15 RC1 y 1.17.1 RC1 en una cuenta local estándar temporal. La instalación limpia abrió la RC1 con escucha permanente y conversación continua desactivadas. Se instaló y abrió 1.15, se prepararon preferencias, un permiso, memoria, progreso de Bali Life y una credencial sintética. Después de actualizar se comprobó el ejecutable instalado, el primer arranque y la recuperación de esos datos. La credencial conservó sus bytes cifrados y se descifró mediante DPAPI en la misma cuenta. Se comparó el PDF instalado con el descargable. La desinstalación retiró el ejecutable y conservó el perfil. La reinstalación abrió Bali y conservó la credencial. Se desinstaló la última copia de prueba y se retiró la cuenta temporal.

El ejecutable extraído del ZIP completó el recorrido WPF de arranque, conversación y apariencias con perfil sintético. Se verificaron los metadatos públicos de las tres publicaciones históricas antes de publicar. La [etiqueta v1.17.1-rc.1](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.17.1-rc.1) identifica el [commit final del producto 8b918c1c83c64ed6e0b62bca3c2d881a070665ae](https://github.com/BalamAlf/bali-desktop/commit/8b918c1c83c64ed6e0b62bca3c2d881a070665ae).

## Verificación pública posterior

El 3 de diciembre de 2026, hora de Ciudad de México, se consultó la publicación pública 468670019. GitHub devolvió HTTP 200, estado de prerelease y cuatro adjuntos. Se descargaron completos y sin credenciales el instalador, el ZIP, el PDF y SHA256SUMS.txt. Se compararon los tamaños y los cuatro SHA-256 con los originales locales. Coincidieron todos. También se comprobaron las tres entradas del manifiesto descargado.

El README, el manual Markdown, la guía de comandos, la galería, el roadmap y el informe de validación respondieron públicamente y su contenido coincidió con los archivos locales. Se descargaron las 31 imágenes públicas y se compararon sus SHA-256 con las capturas revisadas. GitHub confirmó las tres publicaciones anteriores con las mismas etiquetas, identificadores y archivos. El avance de main posterior a la etiqueta añade este resultado documental. [Historial público del informe](https://github.com/BalamAlf/bali-desktop/commits/main/docs/VALIDACION_1.17.1_RC1.md)

[Instalador Windows x64](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/BaliDesktop-1.17.1-RC1-Setup-x64.exe) · [ZIP portable](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/BaliDesktop-1.17.1-RC1-Portable-x64.zip) · [Manual PDF](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/BaliDesktop-1.17.1-RC1-Manual-ES.pdf) · [SHA256SUMS.txt](https://github.com/BalamAlf/bali-desktop/releases/download/v1.17.1-rc.1/SHA256SUMS.txt)
