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
        double wakeAfter;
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
        void WakeTick(double now)
        {
            if(!settings.Intelligence.WakeByName || closing)return;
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
                engine.SetInputToDefaultAudioDevice();
                var stop=new Button{Content="Escuchando «Bali» · Detener",Padding=new Thickness(5)};
                stop.Click+=(s,e)=>EmergencyVoiceStop();
                wakeIndicator=new Popup{PlacementTarget=pet,Placement=PlacementMode.Bottom,Child=stop,StaysOpen=true};
                wakeIndicator.IsOpen=true;engine.RecognizeAsync(RecognizeMode.Multiple);
            }
            catch(Exception){StopWake();settings.Intelligence.WakeByName=false;Save();SetDialogueStatus(null,"Activación deshabilitada. Revisa el reconocedor español y el micrófono predeterminado de Windows.");}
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
                case "abre el manual":OpenUserManual();break;
                case "repite":SpeakFloatingNotice(String.IsNullOrWhiteSpace(lastSpoken)?"Todavía no hay respuesta para repetir.":lastSpoken);return true;
                case "continua":listenOnce=true;SpeakFloatingNotice("Te escucho.");return true;
                default:return false;
            }
            Save();SpeakFloatingNotice("De acuerdo.");return true;
        }
    }
}