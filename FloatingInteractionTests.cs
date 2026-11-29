using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        bool smartValidation,smartFailed;
        int smartStep,smartStyle;
        double smartSince,smartCpu;
        Drawing.Point smartPointer,smartAway;
        Drawing.Rectangle smartDragStart;
        Window smartOther,smartChat;
        Guid smartSession;
        const string SmartDraft="Qué pendientes tengo hoy";
        [DllImport("user32.dll")] static extern void mouse_event(uint flags,int x,int y,int data,UIntPtr extra);

        void SmartResult(bool ok,string description)
        {smartFailed|=!ok;WriteResult((ok?"PASS ":"FAIL ")+description);}
        void SmartNext(double now){smartSince=now;smartStep++;}
        bool ActionsVisible {get{return floatingActions!=null && floatingActions.IsVisible;}}
        void SmartMeasure(string label,double now)
        {
            using(var process=Process.GetCurrentProcess())
            {
                double cpu=process.TotalProcessorTime.TotalSeconds;
                WriteResult(String.Format("{0} · {1:0.00} s · CPU equipo {2:0.00}% · residente {3:0.0} MiB · privada {4:0.0} MiB · manejadores {5}",
                    label,now-smartSince,100*(cpu-smartCpu)/(now-smartSince)/Environment.ProcessorCount,
                    process.WorkingSet64/1048576d,process.PrivateMemorySize64/1048576d,process.HandleCount));
                smartCpu=cpu;
            }
        }

        void SmartCapture(string filename,params FrameworkElement[] components)
        {
            double scale=Desktop.Scale(handle);
            var parts=components.Select(component=>new {
                Visual=component,Bounds=Desktop.Bounds(new WindowInteropHelper(Window.GetWindow(component)).Handle)
            }).ToArray();
            var full=parts.Select(part=>part.Bounds).Aggregate(Drawing.Rectangle.Union);
            full.Inflate((int)(19*scale),(int)(19*scale));
            var visual=new DrawingVisual();
            using(var paint=visual.RenderOpen())
            {
                paint.DrawRectangle(ColorOf("#0D1925"),null,new Rect(0,0,full.Width/scale,full.Height/scale));
                foreach(var part in parts)
                {
                    var live=new VisualBrush(part.Visual){ViewboxUnits=BrushMappingMode.Absolute,
                        Viewbox=new Rect(0,0,part.Visual.ActualWidth,part.Visual.ActualHeight),Stretch=Stretch.Fill};
                    paint.DrawRectangle(live,null,new Rect((part.Bounds.X-full.X)/scale,(part.Bounds.Y-full.Y)/scale,
                        part.Bounds.Width/scale,part.Bounds.Height/scale));
                }
            }
            var image=new RenderTargetBitmap(full.Width,full.Height,96*scale,96*scale,PixelFormats.Pbgra32);
            image.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
            using(var stream=File.Create(Path.Combine(testFolder,filename)))png.Save(stream);
        }

        void SmartValidationTick(double now)
        {
            try
            {
                if(now>70)throw new TimeoutException("Se agotó el tiempo en el paso "+smartStep);
                var area=Forms.Screen.FromHandle(handle).WorkingArea;
                var anchor=PetVisualBounds();
                switch(smartStep)
                {
                    case 0:
                        smartPointer=Forms.Cursor.Position;
                        smartAway=new Drawing.Point(area.Left+40,area.Top+40);
                        Forms.Cursor.Position=smartAway;
                        Place(new Drawing.Point(area.Left+area.Width/2-PixelSize/2,area.Top+area.Height/2-PixelSize/2));
                        using(var process=Process.GetCurrentProcess())smartCpu=process.TotalProcessorTime.TotalSeconds;
                        smartSession=dialogue.Session;
                        SmartNext(now);break;
                    case 1:
                        if(now-smartSince<6)return;
                        SmartResult(!ActionsVisible && compactWindow==null && settings.Experience.FloatingActions==0,
                            "Reposo predeterminado muestra solo a Bali");
                        SmartMeasure("Reposo inicial",now);
                        SmartCapture("reposo.png",face);
                        Forms.Cursor.Position=new Drawing.Point(anchor.Left+anchor.Width/2,anchor.Top+anchor.Height/2);
                        SmartNext(now);break;
                    case 2:
                        if(now-smartSince<.7)return;
                        SmartResult(ActionsVisible && floatingWrite.ActualWidth>=40 && floatingVoice.ActualHeight>=40 &&
                            !actionsBounds.IntersectsWith(anchor),"El cursor real revela tres acciones accesibles junto al rostro");
                        if(!ActionsVisible)throw new InvalidOperationException("No se abrió la barra");
                        SmartCapture("acciones.png",face,actionsSurface);
                        Forms.Cursor.Position=new Drawing.Point(actionsBounds.Left+actionsBounds.Width/2,actionsBounds.Top-2);
                        SmartNext(now);break;
                    case 3:
                        if(now-smartSince<.22)return;
                        Forms.Cursor.Position=new Drawing.Point(actionsBounds.Left+actionsBounds.Width/2,actionsBounds.Bottom-10);
                        SmartNext(now);break;
                    case 4:
                        if(now-smartSince<.66)return;
                        SmartResult(ActionsVisible && actionsBounds.Contains(Forms.Cursor.Position) &&
                            pointerOverActions,"La barra permanece visible mientras el cursor cruza y entra");
                        Forms.Cursor.Position=smartAway;
                        SmartNext(now);break;
                    case 5:
                        if(now-smartSince<1.15)return;
                        SmartResult(!ActionsVisible,"Las acciones se ocultan al retirar el cursor");
                        FocusFloatingActions();
                        SmartNext(now);break;
                    case 6:
                        SmartResult(ActionsVisible && floatingVoice.IsKeyboardFocused &&
                            floatingVoice.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)) && floatingWrite.IsKeyboardFocused,
                            "Acceso por teclado y tabulación hacia escritura");
                        floatingWrite.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        SmartNext(now);break;
                    case 7:
                        if(now-smartSince<.24)return;
                        SmartResult(compactWindow!=null && compactWindow.IsVisible && compactScroll.Visibility==Visibility.Collapsed &&
                            compactInput.IsKeyboardFocused && Math.Abs(compactWindow.Height-120)<1,
                            "Un clic abre el editor breve y enfoca el texto");
                        smartChat=compactWindow;
                        compactInput.Text=SmartDraft;
                        smartOther=new Window{Title="Ventana sintética",Width=260,Height=110};
                        smartOther.Show();smartOther.Activate();
                        SmartNext(now);break;
                    case 8:
                        SmartResult(smartOther.IsActive && compactWindow.IsVisible && compactInput.Text==SmartDraft,
                            "El editor conserva el borrador al perder el foco con el cursor lejos");
                        SmartCapture("editor.png",face,compactSurface);
                        compactWindow.Close();OpenFloatingWriting();
                        SmartResult(compactWindow==smartChat && compactWindow.IsVisible && compactInput.Text==SmartDraft,
                            "Cerrar y reabrir el editor conserva la misma ventana y su borrador");
                        SendCompact(false);
                        SmartResult(compactWindow==smartChat && compactWindow.IsVisible && compactItems.Count==2 && compactInput.IsKeyboardFocused,
                            "La primera respuesta permanece en la ventana y el editor sigue enfocado");
                        smartStep=22;smartSince=now;break;
                    case 22:
                        if(now-smartSince<.25)return;
                        SmartResult(compactWindow==smartChat && compactWindow.Height>ComposerHeight &&
                            Math.Abs(compactWindow.Width-ComposerWidth)<1 && compactScroll.ScrollableHeight<2,
                            "El primer turno aumenta la altura y conserva el ancho original, con ambas intervenciones visibles");
                        SmartCapture("primera-respuesta.png",face,compactSurface);
                        compactInput.Text="Hola";SendCompact(false);
                        smartStep=9;smartSince=now;break;
                    case 9:
                        if(now-smartSince<.27)return;
                        SmartResult(smartChat==compactWindow && compactWindow.IsVisible && dialogue.Session==smartSession &&
                            session.Count(x=>x.Role=="user")==2 && session.Count(x=>x.Role=="assistant")==2,
                            "Dos turnos permanecen en la misma superficie y sesión");
                        SmartCapture("conversacion.png",face,compactSurface);
                        ToggleCompactExpansion();
                        SmartNext(now);break;
                    case 10:
                        if(now-smartSince<.27)return;
                        SmartCapture("conversacion-ampliada.png",face,compactSurface);
                        compactWindow.WindowState=WindowState.Minimized;
                        SmartResult(ReadFloatingState()==FloatingInteractionState.Minimized,"El estado minimizado sigue ligado a la misma conversación");
                        OpenFloatingWriting();
                        SmartResult(smartChat==compactWindow && session.Count==4,"El acceso contextual restaura la conversación y su historial");
                        smartOther.Close();
                        compactMic.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        SmartNext(now);break;
                    case 11:
                        if(now-smartSince<.3)return;
                        SmartResult(capture!=null && compactWindow.IsVisible && ReadFloatingState()==FloatingInteractionState.Listening &&
                            expressions.Expression==Expression.Escucha,"El acceso de voz abre el micrófono local y muestra escucha real");
                        if(capture!=null)SmartCapture("escucha.png",face,compactSurface);
                        if(floatingActive)CancelDialogue("voz");
                        settings.Intelligence.Enabled=settings.Intelligence.Verified=true;
                        vault.Store("synthetic-smart-provider");
                        ToggleCompactExpansion();
                        chatService=new ConversationService(usageLedger,new RcProvider{Reply=String.Join("\n\n",Enumerable.Range(1,12)
                            .Select(n=>n+". Una VPN cifra la conexión entre este equipo y el servidor. Este párrafo sintético permite comprobar el desplazamiento."))});
                        OpenFloatingWriting();compactInput.Text="¿Qué es una VPN?";SendCompact(true);
                        SmartNext(now);break;
                    case 12:
                        if(now-smartSince<.24)return;
                        bool processing=ReadFloatingState()==FloatingInteractionState.Processing && expressions.Expression==Expression.Procesamiento;
                        SmartResult(processing,"La expresión de procesamiento coincide con el turno de transporte simulado");
                        SmartResult(compactWindow==smartChat && compactWindow.IsVisible && compactLive!=null &&
                            compactLive.Text.Contains("respuesta sintética"),"El streaming llega al mismo panel mientras sigue visible");
                        if(processing)SmartCapture("procesamiento.png",face,compactSurface);
                        SmartNext(now);break;
                    case 13:
                        if(busyConversation || now-smartSince<.75)return;
                        SmartResult(dialogue.Session==smartSession && smartChat==compactWindow &&
                            session.Any(line=>line.Text.Contains("respuesta sintética")),
                            "Alternar voz y escritura conserva la sesión y recibe una respuesta simulada");
                        SmartResult(compactWindow.Height<=430.5 && compactScroll.ScrollableHeight>0 &&
                            compactScroll.ComputedVerticalScrollBarVisibility==Visibility.Visible,
                            "Una respuesta extensa alcanza el límite y utiliza desplazamiento interno");
                        SmartCapture("respuesta-extensa.png",face,compactSurface);
                        compactScroll.ScrollToTop();smartStep=20;smartSince=now;break;
                    case 20:
                        if(now-smartSince<.20)return;
                        compactInput.Text="Hola";SendCompact(false);
                        SmartNext(now);break;
                    case 21:
                        if(now-smartSince<.22)return;
                        SmartResult(compactScroll.VerticalOffset<2 && compactScroll.ScrollableHeight>100,
                            "La lectura en el historial no salta al final al recibir otro mensaje");
                        workflows.Level=1;
                        compactInput.Text="Revisa el estado de mi computadora";SendCompact(false);
                        compactWindow.Hide();
                        UpdateFloatingState();
                        SmartResult(WorkflowAwaitsAnswer("chat") && currentFloatingState==FloatingInteractionState.Confirmation &&
                            ActionsVisible && floatingWrite.ToolTip.ToString()=="Ver confirmación pendiente",
                            "El aviso conserva el acceso a la confirmación mientras el chat está oculto");
                        CancelDialogue("chat");UpdateFloatingState();
                        settings.Experience.FloatingActions=1;
                        settings.Experience.ReduceMotion=true;
                        RefreshFloatingPreferences();
                        OpenFloatingWriting();smartStep=14;smartSince=now;break;
                    case 14:
                        if(smartStyle>=4)
                        {
                            compactWindow.Hide();
                            Place(new Drawing.Point(area.Left+area.Width/2-PixelSize/2,area.Top+area.Height/2-PixelSize/2));
                            smartSince=now;smartStep=16;return;
                        }
                        if(now-smartSince<.18)return;
                        var style=(FaceStyle)smartStyle;
                        ChangeAppearance(style);
                        Place(new Drawing.Point(smartStyle%2==0?area.Left:area.Right-PixelSize,
                            smartStyle<2?area.Top:area.Bottom-PixelSize));
                        SmartNext(now);break;
                    case 15:
                        if(now-smartSince<.26)return;
                        var renderedStyle=(FaceStyle)smartStyle;
                        var windowBounds=Desktop.Bounds(new WindowInteropHelper(compactWindow).Handle);
                        SmartResult(ActionsVisible && area.Contains(actionsBounds) && !actionsBounds.IntersectsWith(PetVisualBounds()) &&
                            area.Contains(windowBounds) && !windowBounds.IntersectsWith(PetVisualBounds()) &&
                            Equals(compactSurface.Background.ToString(),FloatingFill.ToString()) && actionsSurface.Opacity==1,
                            AppearanceName(renderedStyle)+" mantiene panel y acciones dentro del borde");
                        SmartCapture("contexto-"+renderedStyle+".png",face,actionsSurface,compactSurface);
                        smartStyle++;smartSince=now;smartStep=14;break;
                    case 16:
                        if(now-smartSince<.25)return;
                        smartDragStart=Desktop.Bounds(handle);
                        var start=new Drawing.Point(anchor.Left+anchor.Width/2,anchor.Top+anchor.Height/2);
                        Forms.Cursor.Position=start;
                        SmartNext(now);break;
                    case 17:
                        if(now-smartSince<.23)return;
                        if(!pet.IsMouseOver)throw new InvalidOperationException("Bali no está bajo el cursor para la prueba de arrastre");
                        var origin=Forms.Cursor.Position;
                        SmartNext(now);
                        mouse_event(2,0,0,0,UIntPtr.Zero);
                        Task.Run(async ()=>
                        {
                            try
                            {
                                await Task.Delay(120);
                                Forms.Cursor.Position=new Drawing.Point(origin.X+26,origin.Y-10);
                                await Task.Delay(160);
                                Forms.Cursor.Position=new Drawing.Point(origin.X+95,origin.Y-46);
                                await Task.Delay(160);
                            }
                            finally{mouse_event(4,0,0,0,UIntPtr.Zero);}
                        });
                        break;
                    case 18:
                        if(now-smartSince<.85 || dragging)return;
                        SmartResult(Desktop.Bounds(handle)!=smartDragStart && ActionsVisible && area.Contains(actionsBounds) &&
                            !actionsBounds.IntersectsWith(anchor),"El arrastre real mueve a Bali y vuelve a anclar las acciones");
                        settings.Experience.FloatingActions=2;RefreshFloatingPreferences();
                        SmartResult(!ActionsVisible,"El modo manual oculta el acceso automático");
                        FocusFloatingActions();
                        SmartResult(ActionsVisible && floatingVoice.IsKeyboardFocused,"El modo manual todavía permite acceso por teclado");
                        Forms.Cursor.Position=smartPointer;
                        HideFloatingActions();
                        using(var process=Process.GetCurrentProcess())smartCpu=process.TotalProcessorTime.TotalSeconds;
                        SmartNext(now);break;
                    case 19:
                        if(now-smartSince<5)return;
                        SmartMeasure("Reposo después del recorrido",now);
                        Shutdown(smartFailed?1:0);return;
                }
            }
            catch(Exception error)
            {
                Forms.Cursor.Position=smartPointer;
                SmartResult(false,"Paso "+smartStep+": "+error);
                Shutdown(1);
            }
        }
    }
}
