using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace BaliDesktop
{
    static partial class Tests
    {
        static void CheckRecoveryCandidate(TextWriter log)
        {
            var coordinator=new DialogueCoordinator();
            using(var chat=new CancellationTokenSource())
            using(var voice=new CancellationTokenSource())
            {
                var written=coordinator.Begin("chat","texto");
                var spoken=coordinator.Begin("voz","voz");
                written.Own(chat,"consulta");spoken.Own(voice,"escucha");
                Check(written.Id!=spoken.Id && written.Session==spoken.Session,"Identidad de turno y sesión compartida",log);
                Check(coordinator.Cancel("chat") && chat.IsCancellationRequested && !voice.IsCancellationRequested &&
                    written.Phase==DialoguePhase.Cancelled,"Cancelar el chat no cancela el turno de voz",log);
                var sessionId=written.Session;coordinator.Reset();
                Check(coordinator.Session!=sessionId && coordinator.Find("chat")==null,"Nueva conversación explícita reinicia una sola sesión",log);
            }
            var generations=new Dictionary<string,string>();
            Func<string,string> lookup=id=>generations.ContainsKey(id)?generations[id]:null;
            var fence=new ConnectorFence(lookup,(id,value)=>generations[id]=value);
            Check(fence.Allows("github",null),"Autorización anterior compatible antes de una revocación",log);
            var marker=fence.Advance("github");
            var restarted=new ConnectorFence(lookup,(id,value)=>generations[id]=value);
            Check(marker!=null && !restarted.Allows("github",null),"Fallo intermedio de JSON deja revocada la autorización anterior al reiniciar",log);
            var first=restarted.Advance("github");
            Check(restarted.Allows("github",first) && !restarted.Allows("github",marker),
                "Sustituir credencial invalida el permiso anterior sin afectar otros proveedores",log);
            var denied=new ConnectorFence(lookup,(id,value)=>{throw new UnauthorizedAccessException();});
            Check(denied.Advance("github")==null && !denied.Allows("github",first),"Fallo de escritura bloquea localmente la conexión",log);
            Check(!new ConnectorFence(_=>{throw new InvalidDataException();},(id,value)=>{}).Allows("github",first),
                "Marca truncada o ilegible falla cerrada",log);
        }
    }

    sealed partial class BaliApp
    {
        int rcStep, rcCycles;
        bool rcFailed;
        double rcStarted, rcBefore, rcCpu;
        int rcCalls;
        Window rcOther;
        ChatLine rcFirst;
        string rcDraft="Borrador de prueba sin publicar";
        RcProvider rcProvider;
        sealed class RcProvider : IStreamingConversationProvider
        {
            public int Calls;
            public bool Fail;
            public string Prompt;
            public string Reply="con código:\n```text\nBali Desktop\n```\n";
            public async Task<ProviderUsage> StreamAsync(string key,IntelligenceSettings options,IList<ChatLine> messages,
                Action<string> output,Action<ProviderUsage> usage,CancellationToken token)
            {
                Interlocked.Increment(ref Calls);
                Prompt=messages.Last().Text;
                output("Una respuesta sintética, ");
                await Task.Delay(700,token);
                if(Fail)throw new ConversationError("Error de transporte simulado.");
                output(Reply);
                return new ProviderUsage{Input=20,Output=12,Total=32};
            }
        }
        void RcResult(bool ok,string label)
        {rcFailed|=!ok;WriteResult((ok?"PASS ":"FAIL ")+label);}
        void RcMeasure(string label,double now)
        {
            using(var process=Process.GetCurrentProcess())
                WriteResult(String.Format("{0} · {1:0.00} s · CPU equipo {2:0.00}% · residente {3:0.0} MiB · privada {4:0.0} MiB · handles {5}",
                    label,now-rcBefore,100*(process.TotalProcessorTime.TotalSeconds-rcCpu)/Math.Max(.01,now-rcBefore)/Environment.ProcessorCount,
                    process.WorkingSet64/1048576d,process.PrivateMemorySize64/1048576d,process.HandleCount));
        }
        void RcStartSample(double now)
        {rcBefore=now;using(var process=Process.GetCurrentProcess())rcCpu=process.TotalProcessorTime.TotalSeconds;}
        void CandidateValidationTick(double now)
        {
            if(now>75){RcResult(false,"Tiempo máximo de validación RC1");Shutdown(1);return;}
            try
            {
                switch(rcStep)
                {
                    case 0:
                        if(now<1.2)return;
                        rcStarted=now;RcStartSample(now);rcStep++;break;
                    case 1:
                        if(now-rcBefore<6)return;
                        RcMeasure("Reposo inicial",now);
                        settings.Voice=false;
                        settings.Experience.Theme=2;
                        ShowFloatingActions();
                        var open=floatingWrite;
                        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        RcResult(compactWindow!=null && compactWindow.IsVisible && compactScroll.Visibility==Visibility.Collapsed && open.ActualWidth>=40 &&
                            !settings.Experience.KeepChat,"Un clic en la barra abre solo el editor con valores predeterminados");
                        compactInput.Text="Hola";SendCompact(false);
                        compactInput.Text="Qué pendientes tengo hoy";SendCompact(false);
                        rcFirst=session[0];
                        compactInput.Text=rcDraft;compactInput.Select(0,7);
                        rcOther=new Window{Title="Ventana sintética · RC1",Content=new TextBlock{Text="Cambio de aplicación sintético"},Width=310,Height=135};
                        rcOther.Show();rcOther.Activate();
                        rcStep++;break;
                    case 2:
                        RcResult(rcOther.IsActive && compactWindow.IsVisible && compactInput.Text==rcDraft &&
                            compactItems.Count>=4,"Cambio real de foco conserva el panel, dos turnos y borrador");
                        var host=compactWindow;
                        var chosen=compactInput.SelectionLength;
                        host.WindowState=WindowState.Minimized;OpenCompactChat();
                        RcResult(host==compactWindow && host.WindowState==WindowState.Normal && compactInput.Text==rcDraft,
                            "Minimizar y restaurar conserva la misma vista y borrador");
                        Capture(host,"chat-compacto.png");
                        compactExpanded=true;ApplyCompactBounds(true);
                        RcResult(host==compactWindow && compactInput.Text==rcDraft && compactInput.SelectionLength==chosen && session.Contains(rcFirst),
                            "Expandir conserva selección, borrador, historial e identidad de ventana");
                        rcStep++;break;
                    case 3:
                        Capture(compactWindow,"chat-ampliado.png");
                        compactExpanded=false;ApplyCompactBounds(true);compactWindow.Close();
                        RcResult(compactWindow!=null && !compactWindow.IsVisible && compactInput.Text==rcDraft,
                            "La X oculta el panel sin destruir sesión o borrador");
                        OpenCompactChat();
                        workflows.Level=1;
                        compactInput.Text="Revisa el estado de mi computadora";SendCompact(false);
                        RcResult(WorkflowAwaitsAnswer("chat") && !WorkflowAwaitsAnswer("texto") && compactApproval.IsVisible,
                            "La tarjeta de aprobación pertenece al chat y queda aislada del panel principal");
                        CancelDialogue("texto");
                        RcResult(WorkflowAwaitsAnswer("chat"),"Cancelar en el panel principal conserva la confirmación del chat");
                        CancelDialogue("chat");
                        RcResult(!WorkflowAwaitsAnswer("chat"),"Cancelar en el chat elimina únicamente su confirmación");
                        settings.Intelligence.Enabled=settings.Intelligence.Verified=true;
                        settings.Intelligence.VoiceTopicContext=true;
                        vault.Store("clave-sintetica-de-prueba-rc1");
                        rcProvider=new RcProvider();chatService=new ConversationService(usageLedger,rcProvider);
                        RcStartSample(now);
                        compactInput.Text="¿Qué es una VPN?";SendCompact(true);
                        rcStep++;break;
                    case 4:
                        if(compactLive==null && now-rcBefore<.63)return;
                        RcResult(compactLive!=null && compactLive.Text.Contains("respuesta sintética"),"Streaming visible en el chat antes del mensaje final");
                        compactWindow.Hide();
                        OpenPanel(0);panel.Close();
                        rcStep++;break;
                    case 5:
                        if(busyConversation)return;
                        RcResult(rcProvider.Calls==1 && session.Any(x=>x.Text.Contains("Bali Desktop")) && !compactWindow.IsVisible,
                            "El resultado llega tras ocultar el chat y cerrar el panel principal");
                        OpenCompactChat();
                        rcProvider.Fail=true;compactInput.Text="¿Qué es una API?";SendCompact(true);rcStep++;break;
                    case 6:
                        if(busyConversation)return;
                        RcResult(compactWindow.IsVisible && dialogue.Find("chat").Error=="Error de transporte simulado.",
                            "Error de transporte conserva la ventana y se asocia al turno");
                        rcProvider.Fail=false;compactInput.Text="¿Qué es SQL?";SendCompact(true);rcCalls=rcProvider.Calls;rcStep++;break;
                    case 7:
                        if(rcProvider.Calls<=rcCalls)return;
                        CancelDialogue("chat");rcStep++;break;
                    case 8:
                        if(busyConversation)return;
                        RcResult(dialogue.Find("chat").Phase==DialoguePhase.Cancelled && session.Contains(rcFirst),
                            "Cancelación durante streaming conserva la sesión");
                        settings.VoiceName="Microsoft Helena Desktop";settings.Volume=16;
                        SimulateQuestion("¿Y para qué sirve?",.92);
                        rcStep++;break;
                    case 9:
                        if(!speaking && !speechPending && busyConversation)return;
                        if(speaking || speechPending)rcOther.Activate();
                        rcStep++;break;
                    case 10:
                        if(speaking || speechPending || busyConversation)return;
                        RcResult(rcProvider.Prompt.Contains("Qué es una VPN") && compactWindow.IsVisible && visemeCount>0,
                            "Locución y visemas con seguimiento escrito a voz; el panel permanece visible");
                        rcOther.Close();compactWindow.Hide();OpenPanel(HomeTab);rcStep++;break;
                    case 11:
                        Capture(panel,"panel-oscuro.png");
                        OpenPanel(WorkflowTab);Capture(panel,"automatizaciones.png");
                        OpenPanel(ConnectionsTab);Capture(panel,"conexiones.png");
                        desktopApps=new[]{new DesktopApp{Id="fixture-list",Name="Aplicación sintética",Origin="Catálogo de prueba"}};
                        catalogLoaded=true;OpenPanel(AgendaTab+1);Capture(panel,"escritorio-contraste.png");
                        OpenPanel(AgendaTab);Capture(panel,"agenda.png");
                        OpenPanel(ComputerTab);Capture(panel,"desktop-control.png");
                        OpenPanel(AppearanceTab);Capture(panel,"selector.png");
                        panel.Close();settings.Experience.Theme=1;OpenPanel(HomeTab);rcStep++;break;
                    case 12:
                        Capture(panel,"panel-claro.png");panel.Close();
                        OpenPetMenu();Capture(petMenu,"menu-contextual.png");petMenu.IsOpen=false;
                        rcCycles=0;RcStartSample(now);rcStep++;break;
                    case 13:
                        if(rcCycles<4){ChangeAppearance((FaceStyle)rcCycles);Capture(face,new[]{"minimal.png","classic.png","orb.png","retro-pixel.png"}[rcCycles]);rcCycles++;return;}
                        rcCycles=0;rcStep++;break;
                    case 14:
                        if(rcCycles++<25)
                        {
                            OpenCompactChat();compactWindow.WindowState=WindowState.Minimized;
                            OpenCompactChat();compactWindow.Close();return;
                        }
                        RcResult(compactWindow!=null && !compactWindow.IsVisible && session.Contains(rcFirst),
                            "25 ciclos de apertura, minimizar, restaurar y cierre conservan la sesión");
                        RcMeasure("Evitar recreación de la ventana",now);
                        RcStartSample(now);rcStep++;break;
                    case 15:
                        if(now-rcBefore<20)return;
                        RcMeasure("Reposo posterior a 25 ciclos",now);
                        WriteResult("Tiempo total desde la primera muestra: "+(now-rcStarted).ToString("0.00")+" s. Transporte no facturable, perfil aislado.");
                        Shutdown(rcFailed?1:0);rcStep++;break;
                }
            }
            catch(Exception e){RcResult(false,"Fase "+rcStep+": "+e.ToString());Shutdown(1);}
        }
    }
}
