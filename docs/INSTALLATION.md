# Instalar Bali Desktop 1.17.1 RC1

Descarga el instalador o el ZIP desde [GitHub Releases](https://github.com/BalamAlf/bali-desktop/releases/tag/v1.17.1-rc.1). Compara el SHA-256 con `SHA256SUMS.txt` mediante `Get-FileHash -Algorithm SHA256`.

Cierra Bali antes de instalar o actualizar. El instalador utiliza `%LOCALAPPDATA%\Programs\Bali Desktop` y crea un acceso en Inicio. Escritorio e inicio automático son opcionales y vienen desactivados en instalaciones nuevas. Windows puede mostrar advertencias de editor desconocido o SmartScreen porque el instalador y el ejecutable carecen de firma Authenticode.

Si eliges el ZIP, extrae todo en una carpeta y abre `BaliDesktop.exe`. Conserva las DLL y `stt` al lado del ejecutable. La distribución sin instalador también usa `%LOCALAPPDATA%\BaliDesktop`: reutiliza un perfil existente o crea uno limpio. Encontrarás los ejemplos instalables en `skills/examples` y el borrador local para Edge en `Borrador.html`. El ZIP y el instalador incluyen Whisper Tiny y Base y el manual PDF en español. Ábrelo desde **Ajustes → Manual sin conexión (PDF)** o desde la carpeta del ejecutable.

Requiere Windows x64 y .NET Framework 4.8.1. Se verificó en Windows 11 x64. Se recomiendan 4 GB de memoria del equipo y 350 MiB libres para la descarga y extracción. El micrófono es opcional. Los idiomas de Windows Speech dependen de Windows. Solo los servicios remotos requieren Internet. [Compatibilidad de Microsoft](https://learn.microsoft.com/es-es/dotnet/framework/migration-guide/versions-and-dependencies)

## Recuperación

La instalación, actualización y desinstalación conservan el perfil. Para recuperar la candidata, conserva los paquetes, las sumas y una copia aparte del perfil, con Bali cerrado. DPAPI vincula las credenciales al usuario de Windows. Si vuelves a una versión previa, revisa los permisos revocados: esas versiones no interpretan la marca adicional de RC1.
