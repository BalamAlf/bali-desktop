using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        bool compactSendValidation;
        int compactEvidenceStep;
        double compactEvidenceSince;
        Window compactEvidenceHost,compactEvidenceOther;
        IntPtr compactEvidenceHandle;
        Guid compactEvidenceSession;
        CompactEvidenceProvider compactEvidenceProvider;
        readonly HashSet<Window> compactEvidenceWindows=new HashSet<Window>();
        const string CompactEvidenceQuestion="¿Qué es una VPN?";
        sealed class CompactEvidenceProvider : IStreamingConversationProvider
        {
            public readonly SemaphoreSlim Start=new SemaphoreSlim(0),Finish=new SemaphoreSlim(0);
            public int Calls;
            public bool Fail,Long,Hold;
            public async Task<ProviderUsage> StreamAsync(string key,IntelligenceSettings options,IList<ChatLine> messages,
                Action<string> output,Action<ProviderUsage> usage,CancellationToken token)
            {
                if(Interlocked.Increment(ref Calls)==1)
                {
                    await Start.WaitAsync(token);
                    output("Una VPN crea una conexión cifrada. ");
                    await Finish.WaitAsync(token);
                }
                if(Hold)await Finish.WaitAsync(token);
                if(Fail)throw new ConversationError("Error de conexión simulado.");
                output(Long?String.Join("\n\n",Enumerable.Range(1,14).Select(i=>i+". Este párrafo de prueba permite comprobar el desplazamiento interno del historial.")):
                    "Ayuda a proteger el tráfico entre tu equipo y el servidor VPN.");
                return new ProviderUsage{Input=10,Output=24,Total=34};
            }
        }
        void CompactEvidenceNext(double now){compactEvidenceSince=now;compactEvidenceStep++;}
        void CompactEvidenceWatch(bool reject=true)
        {
            foreach(Window window in Windows)compactEvidenceWindows.Add(window);
            if(reject && compactEvidenceWindows.Any(window=>window.Title=="Bali · Conversación" || window.Title=="Bali Desktop"))
                throw new InvalidOperationException("Se creó o abrió una ventana convencional durante el recorrido flotante.");
        }
        void CompactEvidenceCheckpoint(string name)
        {
            CompactEvidenceWatch();
            var host=compactWindow;
            var hwnd=new WindowInteropHelper(host).Handle;
            bool same=host==compactEvidenceHost && hwnd==compactEvidenceHandle && hwnd!=IntPtr.Zero &&
                Window.GetWindow(compactInput)==host && dialogue.Session==compactEvidenceSession && panel==null;
            SmartResult(same,name+" · HWND 0x"+hwnd.ToInt64().ToString("X",CultureInfo.InvariantCulture)+
                " · objeto "+RuntimeHelpers.GetHashCode(host)+" · sesión "+dialogue.Session);
        }
        void CompactEvidencePhoto(string file){SmartCapture(file,face,compactSurface);}
        void CompactEvidenceOnline()
        {
            var action=compactSurface.ContextMenu.Items.OfType<MenuItem>().Single(item=>(string)item.Header=="Enviar a DeepSeek");
            action.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        }
        void CompactSendValidationTick(double now)
        {
            try
            {
                if(now>60)throw new TimeoutException("Tiempo agotado en el paso "+compactEvidenceStep);
                switch(compactEvidenceStep)
                {
                    case 0:
                        settings.Voice=false;
                        settings.Intelligence.Enabled=settings.Intelligence.Verified=true;
                        settings.Intelligence.DirectVoiceOnline=true;
                        settings.Intelligence.AutoOpenVoiceChat=true; // Comprobar que esta preferencia no abre el panel desde el chat.
                        var area=Forms.Screen.FromHandle(handle).WorkingArea;
                        Place(new Drawing.Point(area.Left+area.Width/2-PixelSize/2,area.Top+area.Height/2-PixelSize/2));
                        vault.Store("credencial-sintetica-para-la-prueba");
                        compactEvidenceProvider=new CompactEvidenceProvider();
                        chatService=new ConversationService(usageLedger,compactEvidenceProvider);
                        Dispatcher.Hooks.OperationCompleted+=(s,e)=>CompactEvidenceWatch(false);
                        OpenFloatingWriting();
                        compactEvidenceHost=compactWindow;compactEvidenceHandle=new WindowInteropHelper(compactWindow).Handle;
                        compactEvidenceSession=dialogue.Session;
                        CompactEvidenceNext(now);break;
                    case 1:
                        if(now-compactEvidenceSince<.26)return;
                        SmartResult(compactInput.IsKeyboardFocused && compactInput.Text.Length==0 && compactWindow.WindowStyle==WindowStyle.None &&
                            compactWindow.AllowsTransparency && compactScroll.Visibility==Visibility.Collapsed,"Editor vacío enfocado y sin marco nativo");
                        CompactEvidenceCheckpoint("01 · Editor vacío");
                        CompactEvidencePhoto("01-editor-vacio.png");
                        TogglePetLife(true);OpenPetLife();OpenFloatingWriting();
                        compactInput.Text=CompactEvidenceQuestion;PetClickTest(compactSend);CompactEvidenceNext(now);break;
                    case 2:
                        if(now-compactEvidenceSince<.28)return;
                        if(!busyConversation)throw new InvalidOperationException("La flecha dejó la consulta general sin iniciar un turno de DeepSeek.");
                        SmartResult(PetPanelVisible && busyConversation && compactLive==null && session.Any(x=>x.Role=="user" && x.Text==CompactEvidenceQuestion),
                            "La pregunta se muestra antes de recibir el primer fragmento");
                        CompactEvidenceCheckpoint("02 · Pregunta enviada");
                        CompactEvidencePhoto("02-pregunta-enviada.png");
                        compactEvidenceProvider.Start.Release();CompactEvidenceNext(now);break;
                    case 3:
                        if(compactLive==null || now-compactEvidenceSince<.27)return;
                        SmartResult(busyConversation && compactWindow.IsVisible && compactLive.Text.Contains("conexión cifrada"),
                            "Procesamiento y streaming visibles en el mismo panel");
                        CompactEvidenceCheckpoint("03 · Procesamiento con streaming");
                        CompactEvidencePhoto("03-procesamiento.png");
                        compactEvidenceProvider.Finish.Release();CompactEvidenceNext(now);break;
                    case 4:
                        if(busyConversation || now-compactEvidenceSince<.34)return;
                        SmartResult(compactItems.Count==2 && compactInput.IsKeyboardFocused && compactInput.Text.Length==0 &&
                            session.Any(x=>x.Role=="assistant" && x.Text.Contains("servidor VPN")),"La respuesta final deja el editor enfocado");
                        CompactEvidenceCheckpoint("04 · Respuesta recibida");
                        CompactEvidencePhoto("04-respuesta.png");
                        compactInput.Text="Hola";
                        var key=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(compactInput),0,Key.Enter)
                            {RoutedEvent=Keyboard.PreviewKeyDownEvent,Source=compactInput};
                        compactInput.RaiseEvent(key);
                        SmartResult(key.Handled && session.Count==4 && compactInput.Text.Length==0,"Enter envía la segunda pregunta mediante el evento WPF");
                        compactInput.Text="Qué pendientes tengo hoy";
                        ((IInvokeProvider)new ButtonAutomationPeer(compactSend).GetPattern(PatternInterface.Invoke)).Invoke();
                        CompactEvidenceNext(now);break;
                    case 5:
                        if(now-compactEvidenceSince<.2)return;
                        SmartResult(session.Count==6 && session[4].Text=="Qué pendientes tengo hoy" && compactInput.Text.Length==0,
                            "La flecha invoca el botón real y la tercera pregunta se resuelve localmente");
                        compactInput.Text="muestra el laboratorio";SendCompact(false);
                        SmartResult(panel==null && session.Last().Text.Contains("bandeja"),
                            "Un comando de navegación ofrece acceso manual desde el chat flotante");
                        workflows.Level=1;
                        compactInput.Text="Revisa el estado de mi computadora";SendCompact(false);
                        SmartResult(WorkflowAwaitsAnswer("chat") && compactApproval.IsVisible && panel==null,"La aprobación de la herramienta vive en el panel");
                        compactInput.Text="cancela";SendCompact(false);
                        SmartResult(!WorkflowAwaitsAnswer("chat"),"Cancelar la confirmación conserva la sesión");
                        compactEvidenceProvider.Fail=true;
                        compactInput.Text="¿Qué es una API?";CompactEvidenceOnline();CompactEvidenceNext(now);break;
                    case 6:
                        if(busyConversation)return;
                        SmartResult(dialogue.Find("chat").Error=="Error de conexión simulado." &&
                            compactStatus.Text.Contains("Error de conexión"),"El error del proveedor aparece junto al editor");
                        CompactEvidenceCheckpoint("Error de conexión");
                        compactEvidenceProvider.Fail=false;compactEvidenceProvider.Long=true;
                        TogglePetLife(false);
                        compactInput.Text="¿Qué es SQL?";
                        compactInput.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(compactInput),0,Key.Enter)
                            {RoutedEvent=Keyboard.PreviewKeyDownEvent,Source=compactInput});
                        SmartResult(!PetPanelVisible && busyConversation,"Enter consulta con Bali Life desactivado");
                        CompactEvidenceNext(now);break;
                    case 7:
                        if(busyConversation || now-compactEvidenceSince<.35)return;
                        SmartResult(compactScroll.ScrollableHeight>80 && compactScroll.ComputedVerticalScrollBarVisibility==Visibility.Visible &&
                            compactWindow.Height<=430.5 && compactInput.IsVisible,"La respuesta extensa utiliza scroll interno integrado");
                        compactEvidenceProvider.Long=false;
                        compactInput.Text="Borrador sintético";
                        compactEvidenceOther=new Window{Title="Cambio de foco de prueba",Width=250,Height=90};
                        compactEvidenceOther.Show();compactEvidenceOther.Activate();CompactEvidenceNext(now);break;
                    case 8:
                        SmartResult(compactEvidenceOther.IsActive && compactWindow.IsVisible && compactInput.Text=="Borrador sintético",
                            "La pérdida de foco conserva el panel y el borrador");
                        compactWindow.WindowState=WindowState.Minimized;
                        OpenFloatingWriting();compactEvidenceOther.Close();
                        SmartResult(compactWindow.WindowState==WindowState.Normal && compactInput.Text=="Borrador sintético","Minimizar y restaurar conserva el borrador");
                        CompactEvidenceCheckpoint("Restauración");
                        settings.VoiceName="Microsoft Helena Desktop";settings.Volume=10;
                        StartCompactVoice();CompactEvidenceNext(now);break;
                    case 9:
                        if(now-compactEvidenceSince<.25)return;
                        SmartResult(capture!=null && compactVoiceTurn && compactWindow.IsVisible,"El micrófono real escucha en la misma conversación");
                        // Liberar únicamente la captura de prueba para suministrar una transcripción reproducible.
                        if(capture!=null){capture.Dispose();capture=null;}
                        SimulateQuestion("¿Qué es una red local?",.96);
                        CompactEvidenceNext(now);break;
                    case 10:
                        if(busyConversation || speaking || speechPending || now-compactEvidenceSince<.55)return;
                        SmartResult(compactEvidenceProvider.Calls==4 && visemeCount>0 && compactWindow.IsVisible &&
                            session.Any(x=>x.Role=="user" && x.Text=="¿Qué es una red local?"),
                            "La transcripción controlada usa el proveedor simulado y Helena completa la locución en el panel");
                        CompactEvidenceCheckpoint("Voz y regreso al editor");
                        SmartResult(compactEvidenceWindows.Count(window=>window.Title.StartsWith("Bali · ",StringComparison.Ordinal))==1 &&
                            panel==null,"Se observó un solo chat WPF, sin ventana tradicional ni panel principal");
                        settings.Experience.CompactResponse=0;
                        compactEvidenceProvider.Hold=true;
                        compactInput.Text="¿Qué es DNS?";PetClickTest(compactSend);CompactEvidenceNext(now);break;
                    case 11:
                        if(compactEvidenceProvider.Calls!=5)return;
                        PetClickTest(compactCancel);CompactEvidenceNext(now);break;
                    case 12:
                        if(busyConversation)return;
                        SmartResult(dialogue.Find("chat").Phase==DialoguePhase.Cancelled && usageLedger.Rows.Last().Status.Contains("cancelada"),
                            "Cancelar durante la consulta libera el turno sin reintentar");
                        compactEvidenceProvider.Hold=false;
                        compactInput.Text="¿Qué es TLS?";PetClickTest(compactSend);CompactEvidenceNext(now);break;
                    case 13:
                        if(busyConversation)return;
                        SmartResult(compactEvidenceProvider.Calls==6 && dialogue.Find("chat").Phase==DialoguePhase.Complete,
                            "La siguiente consulta completa en la misma ventana después de cancelar");
                        CompactEvidenceCheckpoint("Consulta tras cancelar");
                        Shutdown(smartFailed?1:0);break;
                }
            }
            catch(Exception error)
            {SmartResult(false,"Paso "+compactEvidenceStep+": "+error);Shutdown(1);}
        }
    }
}
