# Validación de distribución · Bali Desktop 1.13.0 RC1

La compilación Release x64 produjo el ensamblado 1.13.0.0 para .NET Framework 4.8.1. Se reutilizó Inno Setup 6.7.4. El instalador y el programa carecen de firma Authenticode.

- La evidencia de 1.13 conserva 320 pruebas unitarias y 145 comprobaciones de Windows. Se repitieron las pruebas de humo relevantes sobre los paquetes, con perfiles aislados.
- El ZIP contiene 30 archivos permitidos. Se verificaron las DLL y los modelos contra la compilación, y se incluyeron las licencias y avisos. [Dependencias](../installer/THIRD-PARTY.md)
- El instalador completó una instalación limpia, una actualización desde 1.10.1 RC1 y la desinstalación. Se comprobó la conservación de los datos sintéticos y que el estado de inicio automático no cambió.
- Se comprobó desde el ejecutable instalado el agente en la conversación flotante y la recuperación de objetivos tras reiniciar. La planificación de DeepSeek se probó con transporte simulado y sin cargos.
- Desde el ZIP extraído pasaron diez comprobaciones de iniciativas y se recuperaron el modo, la apariencia, la posición y las interacciones de un perfil sintético.

| Archivo | Bytes | SHA-256 |
| --- | ---: | --- |
| BaliDesktop-1.13.0-RC1-Setup-x64.exe | 87.633.295 | `11cac94e35335c50570c2e3fd5e1d9d40e316fe4d540fb7afbaf65f6dd3f30dd` |
| BaliDesktop-1.13.0-RC1-Portable-x64.zip | 90.755.023 | `d93ec5b57d905034ad0a5a922053cbea9d9bbf7eb522b2abcd0bfe9efbd06d39` |

[Descargas y sumas](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.13.0-rc.1) · [Informe 1.13](PROACTIVE_INTELLIGENCE_1.13.md) · [Recuperación](INSTALLATION.md) · [Galería](RELEASE_GALERIA.md) · [Limitaciones](KNOWN_LIMITATIONS.md)

## Primera distribución · Bali Desktop 1.10.1 RC1

La compilación Release x64 produjo el ensamblado 1.10.1.0 con C#, WPF y .NET Framework 4.8.1. Se verificó en una máquina Windows 11 x64. Tanto el instalador como el ejecutable de Bali carecen de firma Authenticode.

- 281 comprobaciones unitarias y 97 de regresión en Windows. Incluyen 23 del recorrido de envío, 27 de interacción, 14 de candidata, 6 de experiencia, 20 flotantes y 7 de automatizaciones. En el recorrido de envío se mantuvo el mismo identificador de ventana para pregunta, streaming, respuesta y restauración.
- El ZIP arrancó desde una carpeta temporal con perfil aislado y superó las 23 comprobaciones WPF. El paquete contenía 30 archivos permitidos, sin datos de perfil. Tiny y Base se cargaron desde el ZIP extraído y procesaron las 16 frases sintéticas.
- El instalador actualizó una base 1.10 de prueba, arrancó desde la carpeta instalada, superó seis comprobaciones de experiencia y conservó el perfil sintético tras desinstalar. También se verificaron la instalación limpia, la retirada de los accesos y la conservación del estado de inicio automático.
- Las pruebas de DeepSeek y de conectores remotos usaron transporte simulado. No hubo solicitudes facturables. Quedan pendientes otros equipos, escalado entre monitores físicos, pruebas prolongadas y una muestra de voz humana de México.

| Archivo | Bytes | SHA-256 |
| --- | ---: | --- |
| Instalador x64 | 87.590.709 | `14b624576aa6f8da54071aa1aa73d5a7f43fece0ffdb3ab2b19c0969690fcec1` |
| ZIP sin instalador x64 | 90.701.847 | `021249392375fc1a5e84b0771c051335d3dc802cb0aee57e5b8f3641a75173f9` |

[Descargas y sumas](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.10.1-rc.1) · [Recuperación](INSTALLATION.md) · [Galería](RELEASE_GALERIA.md) · [Limitaciones](KNOWN_LIMITATIONS.md)
