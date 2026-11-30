# Compilar y empaquetar

Desde la raíz del repositorio ejecuta `./Build.ps1 -OutputDirectory dist/1.13.0-release`. Usa el compilador x64 de .NET Framework con optimización, las bibliotecas de WPF y las dependencias locales de `vendor`. Añade `-Test` para ejecutar el conjunto unitario completo.

Ejecuta `./installer/Build-Installer.ps1 -Compiler ruta/ISCC.exe -BuildDirectory dist/1.13.0-release -OutputDirectory dist/release-1.13.0-rc1 -Version 1.13.0 -OutputName BaliDesktop-1.13.0-RC1-Setup-x64 -Distribution`. Usa una carpeta de salida nueva. Inno Setup 6.7.4 genera el instalador por usuario y el script crea el ZIP desde los mismos archivos permitidos. [Inno Setup](https://jrsoftware.org/inno-setup/downloads) · [Dependencias](../installer/THIRD-PARTY.md)

`BaliDesktop.exe --compact-send-check "carpeta de prueba"` ejecuta el recorrido real de WPF con proveedor simulado y un perfil aislado.
