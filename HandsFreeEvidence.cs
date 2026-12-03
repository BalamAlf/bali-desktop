using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

namespace BaliDesktop
{
    static partial class Tests
    {
        internal static int EdgeEditorCheck(string folder)
        {
            Directory.CreateDirectory(folder);
            var edge=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
            var profile=Directory.CreateDirectory(Path.Combine(folder,"perfil-"+Guid.NewGuid().ToString("N"))).FullName;
            string url=new Uri(BrowserDraft.Page).AbsoluteUri+"#"+Guid.NewGuid().ToString("N");
            VisualWindow owned=null;
            using(var log=File.CreateText(Path.Combine(folder,"editor-edge.txt")))
            using(var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(edge,
                "--no-first-run --no-default-browser-check --disable-sync --disable-background-networking --user-data-dir=\""+profile+"\" "+url){UseShellExecute=false})){
                try{
                    VisualWindow window=null;
                    for(int i=0;i<40 && window==null;i++){Thread.Sleep(200);
                        foreach(var candidate in VisualWindows.List(true).Where(w=>BrowserDraft.Browser(w) && w.Title.Contains("Borrador local de Bali"))){
                            var rootWindow=AutomationElement.FromHandle(candidate.Handle);
                            var docs=rootWindow.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
                            if(docs.Cast<AutomationElement>().Any(d=>{object pv;return d.TryGetCurrentPattern(ValuePattern.Pattern,out pv) &&
                                String.Equals(((ValuePattern)pv).Current.Value,url,StringComparison.OrdinalIgnoreCase);})){window=owned=candidate;break;}
                        }
                    }
                    if(window==null){log.WriteLine("No encontré el navegador aislado.");return 1;}
                    ComputerActions.Window(window,ComputerVerb.Activate,new string[0],CancellationToken.None);
                    var root=AutomationElement.FromHandle(window.Handle);
                    var field=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"bali-draft"));
                    if(field==null || !BrowserDraft.LocalField(window,field)){log.WriteLine("No se verificó el origen local.");return 1;}
                    field.SetFocus();Thread.Sleep(250);
                    var target=DictationWriter.Prepare(window,new string[0]);if(target==null || target.Original!=""){log.WriteLine("No se verificó el campo vacío.");return 1;}
                    var written=DictationWriter.Insert(target,"Texto sintético para Edge.",new string[0],CancellationToken.None);
                    log.WriteLine(written.Status+" · "+written.Message);
                    var tab=ComputerActions.Control(window,null,ComputerVerb.NewTab,new string[0],CancellationToken.None);
                    log.WriteLine(tab.Status+" · "+tab.Message);
                    var prior=ComputerActions.Control(window,null,ComputerVerb.PreviousTab,new string[0],CancellationToken.None);
                    log.WriteLine(prior.Status+" · "+prior.Message);
                    return written.Status==ComputerStatus.Verified && tab.Status==ComputerStatus.Verified && prior.Status==ComputerStatus.Verified?0:1;
                }finally{if(owned!=null){using(var owner=System.Diagnostics.Process.GetProcessById(owned.ProcessId)){if(owner.MainWindowHandle==owned.Handle)owner.CloseMainWindow();}}}
            }
        }
        internal static int NumbersCheck(string folder)
        {
            Directory.CreateDirectory(folder);
            using(var log=File.CreateText(Path.Combine(folder,"numeros.txt")))
            using(var child=StartComputerFixture("numbers")){
                try{
                    var w=WaitComputerFixture(child);if(w==null)return 1;
                    ComputerActions.Window(w,ComputerVerb.Activate,new string[0],CancellationToken.None);
                    var items=BaliApp.NumberChoices(w);log.WriteLine("Controles numerados: "+items.Length);
                    var second=items.SingleOrDefault(x=>x.Kind=="TabItem" && x.Name=="Segunda");if(second==null)return 1;
                    log.WriteLine("Número de Segunda: "+(Array.IndexOf(items,second)+1));
                    using(var overlay=new NumberOverlay(w,items)){
                        overlay.Show();overlay.Refresh();System.Windows.Forms.Application.DoEvents();Thread.Sleep(200);
                        if(VisualWindows.GetForegroundWindow()!=w.Handle){log.WriteLine("La ventana de prueba perdió el foco.");return 1;}
                        using(var image=new System.Drawing.Bitmap(w.Bounds.Width,w.Bounds.Height))
                        using(var g=System.Drawing.Graphics.FromImage(image)){
                            if(!w.Same(VisualWindows.Inspect(VisualWindows.GetForegroundWindow())))return 1;
                            g.CopyFromScreen(w.Bounds.Location,System.Drawing.Point.Empty,w.Bounds.Size);
                            image.Save(Path.Combine(folder,"navegacion-numerada.png"));
                        }
                    }
                    var selected=ComputerActions.Control(w,second,ComputerVerb.Select,new string[0],CancellationToken.None);
                    log.WriteLine(selected.Status+" · "+selected.Message);
                    return selected.Status==ComputerStatus.Verified?0:1;
                }finally{CloseFixture(child);}
            }
        }
        internal static int WordEditorCheck(string folder)
        {
            Directory.CreateDirectory(folder);
            using(var log=File.CreateText(Path.Combine(folder,"editor-word.txt"))){
                dynamic word=Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application",true)),doc=null,window=null;
                try{
                    word.DisplayAlerts=0;doc=word.Documents.Add();word.Visible=true;window=doc.ActiveWindow;
                    var handle=new IntPtr((int)window.Hwnd);window.Activate();Thread.Sleep(600);
                    var w=VisualWindows.Inspect(handle);if(w==null || !WordDictation.Trusted(w)){log.WriteLine("No se pudo verificar la ventana de Word.");return 1;}
                    ComputerActions.Window(w,ComputerVerb.Activate,new string[0],CancellationToken.None);
                    var root=AutomationElement.FromHandle(handle);
                    var document=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
                    if(document!=null && document.Current.IsKeyboardFocusable){for(int i=0;i<8;i++){document.SetFocus();Thread.Sleep(150);if(VisualWindows.GetForegroundWindow()==handle)break;}}
                    doc.Range(0,0).Select();Thread.Sleep(300);
                    var focused=AutomationElement.FocusedElement;
                    log.WriteLine("Primer plano "+(VisualWindows.GetForegroundWindow()==w.Handle)+" · campo "+focused.Current.ControlType.ProgrammaticName+" · clase "+focused.Current.ClassName+" · mismo proceso "+(focused.Current.ProcessId==w.ProcessId));
                    var target=DictationWriter.Prepare(w,new string[0]);if(target==null){log.WriteLine("No se verificó el foco del cuerpo del documento.");return 1;}
                    var result=DictationWriter.Insert(target,"Párrafo sintético.\nSegunda línea.",new string[0],CancellationToken.None);
                    log.WriteLine(result.Status+" · "+result.Message);return result.Status==ComputerStatus.Verified?0:1;
                }finally{if(doc!=null)doc.Close(0);word.Quit(0);}
            }
        }
        internal static int CodexEditorCheck(string folder)
        {
            Directory.CreateDirectory(folder);var ex=new string[0];
            using(var log=File.CreateText(Path.Combine(folder,"editor-codex.txt"))){
                var windows=VisualWindows.List(true).Where(DictationWriter.IsCodex).ToArray();
                if(windows.Length!=1){log.WriteLine("No hay una ventana única del paquete Codex.");return 1;}
                var w=windows[0];if(VisualWindows.GetForegroundWindow()!=w.Handle)
                    ComputerActions.Window(w,ComputerVerb.Activate,ex,CancellationToken.None);
                if(!DictationWriter.FocusComposer(w,ex)){log.WriteLine("No fue posible enfocar el editor por UI Automation.");return 1;}
                Thread.Sleep(200);
                var target=DictationWriter.Prepare(w,ex);if(target==null){log.WriteLine("El proveedor no expuso un campo escribible verificable.");return 1;}
                if(!String.IsNullOrWhiteSpace(target.Original)){log.WriteLine("Editor ocupado. Se conservó el borrador existente.");return 2;}
                const string sample="Bali · texto sintético de accesibilidad.";
                try{
                    var outcome=DictationWriter.Insert(target,sample,ex,CancellationToken.None);
                    log.WriteLine(outcome.Status+" · "+outcome.Message);
                    return outcome.Status==ComputerStatus.Verified?0:1;
                }finally{
                    var after=DictationWriter.Prepare(w,ex);
                    if(after!=null && after.Runtime==target.Runtime && after.Original.Trim()==sample){
                        var focused=AutomationElement.FocusedElement;
                        if(String.Join(".",focused.GetRuntimeId())==target.Runtime){
                            ((ValuePattern)focused.GetCurrentPattern(ValuePattern.Pattern)).SetValue(target.Original.Trim());
                            Thread.Sleep(300);var clear=DictationWriter.Prepare(w,ex);
                            log.WriteLine(clear!=null && String.IsNullOrWhiteSpace(clear.Original)?"PASS Borrador temporal retirado.":"El campo no confirmó la limpieza.");
                        }
                    }
                }
            }
        }
    }
}