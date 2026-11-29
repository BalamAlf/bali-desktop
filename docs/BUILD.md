# Compilar y empaquetar

Desde la raíz del repositorio ejecuta `./Build.ps1 -Test -OutputDirectory dist/1.10.1-release`. Usa el compilador x64 de .NET Framework con optimización, las bibliotecas de WPF y las dependencias locales de `vendor`.

Ejecuta `./installer/Build-Installer.ps1 -Compiler ruta/ISCC.exe -BuildDirectory dist/1.10.1-release -OutputDirectory dist/release-rc1 -Distribution`. Usa una carpeta de salida nueva. Inno Setup 6.7.4 genera el instalador por usuario y el script crea el ZIP desde los mismos archivos permitidos. [Inno Setup](https://jrsoftware.org/inno-setup/downloads) · [Dependencias](../installer/THIRD-PARTY.md)

`BaliDesktop.exe --compact-send-check "carpeta de prueba"` ejecuta el recorrido real de WPF con proveedor simulado y un perfil aislado.
