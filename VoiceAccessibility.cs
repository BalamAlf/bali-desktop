using System;
using System.Linq;
using System.Speech.Recognition;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        SpeechRecognitionEngine wake;
        Popup wakeIndicator;
        bool listenOnce;
        double wakeAfter,wakeDesktopCheck,wakeHealthyAt;
        bool wakeInteractive=true,wakeSystemPaused;
        int wakeFailures;
        internal static readonly string[] AccessibilityCommands={"activa el modo concentrado","consulta mi API autorizada","activa la conversación continua","desactiva la conversación continua",
            "habla más despacio","habla más rápido","sube el volumen","baja el volumen","termina la conversación",
            "deja de escuchar","desactiva la escucha permanente","abre mis conexiones","abre Bali Life","abre el manual",
            "cambia al estilo minimalista","repite","continúa","inicia dictado","muéstrame las skills"};
        internal static SpeechRecognitionEngine NewWakeEngine()
        {
            var info=SpeechRecognitionEngine.InstalledRecognizers().Where(i=>i.Culture.TwoLetterISOLanguageName=="es")
                .OrderByDescending(i=>i.Culture.Name=="es-MX").FirstOrDefault();
            if(info==null)throw new InvalidOperationException("Falta un reconocedor de español.");
            var engine=new SpeechRecognitionEngine(info);
            try{engine.LoadGrammar(new Grammar(new GrammarBuilder("Bali"){Culture=info.Culture}));return engine;}
            catch{engine.Dispose();throw;}
        }
        internal static bool WakeMatch(RecognitionResult hit)
        {return hit!=null && String.Equals(hit.Text,"Bali",StringComparison.OrdinalIgnoreCase) && hit.Confidence>=.82f;}
        void StopWake()
        {
            wakeAfter=clock.Elapsed.TotalSeconds+1;
            if(wakeIndicator!=null){wakeIndicator.IsOpen=false;wakeIndicator=null;}
            var previous=wake;wake=null;
            if(previous!=null)previous.Dispose();
        }
        void EmergencyVoiceStop()
        {
            settings.Intelligence.WakeByName=false;
            StopWake();CancelDialogue("voz");CancelConversation();
            if(workflowCancellation!=null)workflowCancellation.Cancel();Save();
        }
        void WakeInterrupted()
        {
            StopWake();
            if(++wakeFailures>=3){settings.Intelligence.WakeByName=false;Save();SetDialogueStatus(null,"Se detuvo la activación después de tres fallos de audio. Revisa el micrófono y vuelve a activarla.");wakeFailures=0;return;}
            wakeAfter=clock.Elapsed.TotalSeconds+5*wakeFailures;SetDialogueStatus(null,"Windows interrumpió la entrada. Bali volverá a intentar la activación local.");
        }
        void WakePowerChanged(object sender,Microsoft.Win32.PowerModeChangedEventArgs e)
        {
            if(e.Mode==Microsoft.Win32.PowerModes.Suspend || e.Mode==Microsoft.Win32.PowerModes.Resume)
                Dispatcher.BeginInvoke(new Action(()=>ApplyWakePower(e.Mode==Microsoft.Win32.PowerModes.Suspend)));
        }
        void ApplyWakePower(bool suspend)
        {
            if(closing)return;
            wakeSystemPaused=suspend;wakeDesktopCheck=0;wakeFailures=0;StopWake();
            if(suspend && (floatingActive || capture!=null || transcription!=null))CancelConversation();
        }
        void WakeTick(double now)
        {
            if(!settings.Intelligence.WakeByName || closing || wakeSystemPaused)return;
            if(now>=wakeDesktopCheck){wakeDesktopCheck=now+1;wakeInteractive=VisualWindows.Interactive();}
            if(!wakeInteractive){if(wake!=null)StopWake();return;}
            if(wake!=null && now>=wakeHealthyAt)wakeFailures=0;
            if(pet==null || !pet.IsVisible){if(wake!=null)StopWake();return;}
            if(floatingActive || capture!=null || transcription!=null || speaking || speechPending || busyConversation)
            {if(wake!=null)StopWake();wakeAfter=now+1;return;}
            if(wake!=null || now<wakeAfter || pet==null || !pet.IsVisible)return;
            try
            {
                var engine=NewWakeEngine();wake=engine;
                engine.SpeechRecognized+=(s,e)=>{
                    if(!WakeMatch(e.Result))return;
                    Dispatcher.BeginInvoke(new Action(()=>{
                        if(wake!=engine || !pet.IsVisible || speaking || speechPending || floatingActive || busyConversation || !VisualWindows.Interactive())return;
                        StopWake();floatingActive=true;listenOnce=true;
                        dialogue.Begin("voz",null).Phase=DialoguePhase.Listening;
                        SpeakFloatingNotice("Te escucho.");
                    }));
                };
                engine.RecognizeCompleted+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(!closing && wake==engine && settings.Intelligence.WakeByName)WakeInterrupted();}));
                engine.SetInputToDefaultAudioDevice();wakeHealthyAt=now+15;
                var stop=new Button{Content="Escuchando «Bali» · Detener",Padding=new Thickness(5)};
                stop.Click+=(s,e)=>EmergencyVoiceStop();
                wakeIndicator=new Popup{PlacementTarget=pet,Placement=PlacementMode.Bottom,Child=stop,StaysOpen=true};
                wakeIndicator.IsOpen=true;engine.RecognizeAsync(RecognizeMode.Multiple);
            }
            catch(Exception){WakeInterrupted();}
        }
        bool VoicePreference(string text)
        {
            string key=DesktopCatalog.Normalize(VisualSpeech.Normalize(text));
            switch(key)
            {
                case "deja de escuchar":case "desactiva la escucha permanente":EmergencyVoiceStop();return true;
                case "termina la conversacion":voiceSession.Clear();CancelDialogue("voz");return true;
                case "activa el modo concentrado":ChangeMode(Mode.Concentrado);break;
                case "activa la conversacion continua":settings.Intelligence.ContinuousVoice=true;break;
                case "desactiva la conversacion continua":settings.Intelligence.ContinuousVoice=false;break;
                case "habla mas despacio":settings.Rate=Math.Max(-10,settings.Rate-1);break;
                case "habla mas rapido":settings.Rate=Math.Min(10,settings.Rate+1);break;
                case "sube el volumen":settings.Volume=Math.Min(100,settings.Volume+10);break;
                case "baja el volumen":settings.Volume=Math.Max(0,settings.Volume-10);break;
                case "cambia al estilo minimalista":ChangeAppearance(FaceStyle.Minimalista);break;
                case "muestrame las skills":SpeakFloatingNotice(String.Join(", ",Skills().Where(x=>x.Enabled).Select(x=>x.Name).DefaultIfEmpty("No hay skills activas.")));return true;
                case "abre mis conexiones":OpenPanel(ConnectionsTab);break;
                case "abre bali life":OpenPetLife();break;
                case "abre el documento seleccionado":
                    if(reading==null || !toolsRouter.Allowed("documentos")){SpeakFloatingNotice("Necesito un documento seleccionado en Bali y permiso de lectura.");return true;}
                    OpenPanel(AgendaTab+2);SpeakFloatingNotice("Documento seleccionado en Bali: "+reading.Name);return true;
                case "abre el manual":OpenUserManual();break;
                case "repite":SpeakFloatingNotice(String.IsNullOrWhiteSpace(lastSpoken)?"Todavía no hay respuesta para repetir.":lastSpoken);return true;
                case "continua":listenOnce=true;SpeakFloatingNotice("Te escucho.");return true;
                default:return false;
            }
            Save();SpeakFloatingNotice("De acuerdo.");return true;
        }
    }
}