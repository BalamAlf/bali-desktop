using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace BaliDesktop
{
    static class WorkflowExplorer
    {
        public static async Task<WorkflowOutcome> Open(string path,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(!Directory.Exists(path) || !DesktopPaths.Local(path))
                return WorkflowOutcome.Stop("La carpeta local ya no está disponible.");
            var request=await Task.Run(()=>
            {
                token.ThrowIfCancellationRequested();
                return BaliApp.OpenDesktopFolder(path);
            },token);
            for(int i=0;i<8;i++)
            {
                token.ThrowIfCancellationRequested();
                if(await Task.Run(()=>Observed(path,token),token))
                    return WorkflowOutcome.Ok("Carpeta abierta y verificada en el Explorador.");
                await Task.Delay(250,token);
            }
            return new WorkflowOutcome{Message=request+" No pude verificar la carpeta abierta."};
        }
        static bool Observed(string path,CancellationToken token)
        {
            object shell=null, windows=null;
            try
            {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                windows=((dynamic)shell).Windows();
                int count=Math.Min(60,(int)((dynamic)windows).Count);
                for(int i=0;i<count;i++)
                {
                    token.ThrowIfCancellationRequested();
                    object window=null;
                    try
                    {
                        window=((dynamic)windows).Item(i);
                        if(window==null || !String.Equals(Path.GetFileName((string)((dynamic)window).FullName),"explorer.exe",StringComparison.OrdinalIgnoreCase))continue;
                        Uri location;
                        if(Uri.TryCreate((string)((dynamic)window).LocationURL,UriKind.Absolute,out location) && location.IsFile &&
                            String.Equals(path.TrimEnd('\\'),location.LocalPath.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))return true;
                    }
                    catch(COMException){}
                    finally{Release(window);}
                }
            }
            catch(OperationCanceledException){throw;}
            catch(Exception){}
            finally{Release(windows);Release(shell);}
            return false;
        }
        static void Release(object value){if(value!=null && Marshal.IsComObject(value))Marshal.ReleaseComObject(value);}
    }
}
