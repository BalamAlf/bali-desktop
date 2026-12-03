using System;
using System.IO;
using System.Threading;
using System.Windows.Automation;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        sealed class FlowSpeech : ILocalSpeechOutput
        {
            public string[] Names{get{return new[]{"Salida de prueba"};}}
            public string Speak(string text,Settings options,SpeechSignals signals)
            {signals.Started();signals.Completed(false,false);return "Reproduciendo con Windows.";}
            public bool PauseSpeech(bool paused){return false;}
            public void StopSpeech(){}
            public void Dispose(){}
        }
        bool handsFreeValidation,handsFreeCodex,handsFreeFailed;
        VisualWindow testCodex;
        int handsFreePhase,focusRetries;
        dynamic handsFreeWord,handsFreeDoc;
        double handsFreeStart;
        void FlowCheck(bool ok,string message){WriteResult((ok?"PASS ":"FAIL ")+message);handsFreeFailed|=!ok;}
        void InjectHandsFree(string phrase)
        {
            floatingActive=true;
            lastSpeech=new SpeechResult{Text=phrase,Provider="Transcripción inyectada",Confidence=.95};
            sttNeedsReview=false;RouteFloating(phrase);
        }
        void EndHandsFreeCheck()
        {
            handsFreeValidation=false;
            if(testCodex!=null && VisualWindows.GetForegroundWindow()==testCodex.Handle){
                var clean=DictationWriter.Prepare(testCodex,new string[0]);
                if(clean!=null && clean.Original.Trim()=="Revisa los cambios del martes"){
                    var field=AutomationElement.FocusedElement;var value=(ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern);
                    if(String.Join(".",field.GetRuntimeId())==clean.Runtime && value.Current.Value.Trim()=="Revisa los cambios del martes"){
                        value.SetValue("");Thread.Sleep(350);var after=DictationWriter.Prepare(testCodex,new string[0]);
                        FlowCheck(after!=null && String.IsNullOrWhiteSpace(after.Original),"Borrador de prueba retirado de Codex");
                    }
                }
            }
            try{if(handsFreeDoc!=null)handsFreeDoc.Close(0);}finally{if(handsFreeWord!=null)handsFreeWord.Quit(0);}
            Shutdown(handsFreeFailed?1:0);
        }
        void HandsFreeTick(double now)
        {
            if(now<1 || handsFreePhase<0)return;
            if(handsFreeStart>0 && now-handsFreeStart>100){FlowCheck(false,"Tiempo agotado");EndHandsFreeCheck();return;}
            if(speaking || speechPending || computerWork!=null)return;
            int step=handsFreePhase;handsFreePhase=-1;
            if(step>=2)WriteResult("Paso "+step+" · "+computerSummary+" · dictado "+dictationActive+" · "+(dictation==null?"(sin borrador)":dictation.Text));
            try{
                switch(step){
                case 0:
                    WriteResult("Recorrido WPF: transcripción inyectada, salida hablada simulada, aplicación real: "+(handsFreeCodex?"Codex":"Word"));
                    speechOutput=new FlowSpeech();handsFreeStart=now;settings.Intelligence.Enabled=false;settings.Volume=0;settings.Rate=8;
                    computerSettings.Dictation=true;computerSettings.WordDraft=true;
                    if(handsFreeCodex){
                        computerSettings.CodexDraft=computerSettings.Windows=true;
                        var candidates=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(VisualWindows.List(true),DictationWriter.IsCodex));
                        if(candidates.Length!=1)throw new InvalidOperationException("No hay un Codex único.");
                        testCodex=candidates[0];ComputerActions.Window(testCodex,ComputerVerb.Activate,new string[0],CancellationToken.None);
                        if(!DictationWriter.FocusComposer(testCodex,new string[0]))throw new InvalidOperationException("Windows no confirmó el foco en Codex.");
                        Thread.Sleep(180);var initial=DictationWriter.Prepare(testCodex,new string[0]);
                        if(initial==null || !String.IsNullOrWhiteSpace(initial.Original))throw new InvalidOperationException("El compositor debe estar vacío.");
                        break;
                    }
                    handsFreeWord=Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application",true));handsFreeWord.DisplayAlerts=0;
                    handsFreeDoc=handsFreeWord.Documents.Add();handsFreeDoc.ActiveWindow.Caption="Bali · Documento de prueba manos libres";handsFreeWord.Visible=true;handsFreeDoc.Activate();
                    var hwnd=new IntPtr((int)handsFreeDoc.ActiveWindow.Hwnd);
                    var root=AutomationElement.FromHandle(hwnd);
                    var area=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
                    if(area!=null)area.SetFocus();
                    break;
                case 1:
                    if(handsFreeCodex){InjectHandsFree("inicia dictado en Codex");break;}
                    var wordHwnd=new IntPtr((int)handsFreeDoc.ActiveWindow.Hwnd);
                    var wordRoot=AutomationElement.FromHandle(wordHwnd);
                    var field=wordRoot.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
                    if(field!=null){field.SetFocus();handsFreeDoc.Range(0,0).Select();}
                    if(VisualWindows.GetForegroundWindow()!=wordHwnd){handsFreePhase=step;return;}
                    InjectHandsFree("inicia dictado");break;
                case 2:
                    if(!handsFreeCodex && dictationTarget!=null && !DictationWriter.SameFocus(dictationTarget)){
                        WriteResult("Preparación: reenfoque del documento sintético antes de la primera frase.");
                        var refocus=AutomationElement.FromHandle(dictationTarget.Window.Handle).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
                        if(refocus!=null)refocus.SetFocus();
                        if(!DictationWriter.SameFocus(dictationTarget)){handsFreePhase=step;return;}
                    }
                    FlowCheck(dictationActive && !detachedDraft,"El comando fija el editor autorizado · "+computerSummary);if(!dictationActive){EndHandsFreeCheck();return;}
                    InjectHandsFree("Revisa los cambios del lunes");break;
                case 3:InjectHandsFree("Cambia lunes por martes");break;
                case 4:FlowCheck(dictation.Text=="Revisa los cambios del martes","Corrección en memoria antes de insertar");
                    InjectHandsFree("léelo");break;
                case 5:InjectHandsFree("inserta el texto");break;
                case 6:
                    var codexBefore=handsFreeCodex?DictationWriter.Prepare(testCodex,new string[0]):null;
                    if(handsFreeCodex && (!ComputerAwaiting || codexBefore==null) && focusRetries++<3){
                        WriteResult("Foco interrumpido antes de confirmar. Se cancela la propuesta y se solicita una nueva para el mismo borrador.");
                        if(ComputerAwaiting)InjectHandsFree("no");
                        ComputerActions.Window(testCodex,ComputerVerb.Activate,new string[0],CancellationToken.None);
                        if(!DictationWriter.FocusComposer(testCodex,new string[0]))throw new InvalidOperationException("Windows impidió recuperar el foco en Codex.");
                        Thread.Sleep(160);InjectHandsFree("reanuda el dictado");handsFreePhase=5;return;
                    }
                    FlowCheck(ComputerAwaiting && (handsFreeCodex?codexBefore!=null && String.IsNullOrWhiteSpace(codexBefore.Original):((string)handsFreeDoc.Content.Text)=="\r"),"La propuesta deja vacío el documento hasta recibir confirmación");
                    InjectHandsFree("sí");break;
                case 7:
                    var codexAfter=handsFreeCodex?DictationWriter.Prepare(testCodex,new string[0]):null;
                    FlowCheck((handsFreeCodex?(codexAfter==null?"":codexAfter.Original):(string)handsFreeDoc.Content.Text).Trim()=="Revisa los cambios del martes","La operación confirmada inserta una sola vez en el editor");
                    InjectHandsFree("prepara un borrador local");break;
                case 8:InjectHandsFree("modo técnico");break;
                case 9:InjectHandsFree("término ese cu ele");break;
                case 10:InjectHandsFree("abre paréntesis");break;
                case 11:InjectHandsFree("datos");break;
                case 12:InjectHandsFree("cierra paréntesis");break;
                case 13:FlowCheck(dictationActive && detachedDraft && dictation.Text=="SQL(datos)","Borrador técnico sin acceso a la aplicación externa");
                    InjectHandsFree("inserta el texto");break;
                case 14:FlowCheck(!ComputerAwaiting,"El borrador local nunca inicia inserción externa");InjectHandsFree("termina el borrador");break;
                case 15:InjectHandsFree("recupera el borrador");break;
                case 16:FlowCheck(dictationActive && dictation.Text=="SQL(datos)","Recuperación del borrador local");InjectHandsFree("cancela el dictado");break;
                case 17:
                    FlowCheck(dictation==null && !ComputerAwaiting,"Cancelar descarta el borrador y la operación");
                    settings.Intelligence.WakeByName=true;ApplyWakePower(true);
                    FlowCheck(wake==null && wakeSystemPaused && settings.Intelligence.WakeByName,"Suspensión inyectada libera el detector y conserva el consentimiento");
                    ApplyWakePower(false);FlowCheck(!wakeSystemPaused,"Reanudación inyectada permite el próximo intento");
                    WakeInterrupted();WakeInterrupted();WakeInterrupted();
                    FlowCheck(!settings.Intelligence.WakeByName && wake==null,"Tres fallos inyectados detienen los reintentos de audio");
                    EndHandsFreeCheck();return;
                }
                handsFreePhase=step+1;
                if(step>=2 && step<=5 && computerWork==null && !speaking && !speechPending)HandsFreeTick(now);
            }catch(Exception e){FlowCheck(false,"Paso "+step+" · "+e.GetType().Name+" "+e.Message);EndHandsFreeCheck();}
        }
    }
}