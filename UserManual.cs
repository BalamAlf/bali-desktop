using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        const string ManualFile = "BaliDesktop-1.17.1-RC1-Manual-ES.pdf";

        void OpenUserManual()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ManualFile);
            if (!File.Exists(path))
            {
                MessageBox.Show("El manual debe estar junto a BaliDesktop.exe. Extrae el ZIP completo o vuelve a ejecutar el instalador de esta versión.", "Manual de Bali Desktop");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                MessageBox.Show("Abre el manual con un lector de PDF.\n\n" + path, "Manual de Bali Desktop");
            }
        }
    }
}
