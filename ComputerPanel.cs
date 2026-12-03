using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace BaliDesktop
{
    [DataContract] sealed class ComputerSettings
    {
        [DataMember] public bool Windows, Controls, Dictation;
        [DataMember] public bool CodexDraft, WordDraft, BrowserDraft;
    }
    sealed partial class BaliToolRouter
    {
        public void RegisterComputer()
        {
            Add("control-ventana","Administrar ventana","operación tipada y ventana",ToolRisk.Acción,_=>No("Usa Control de escritorio."));
            Add("control-semantico","Interactuar con un control","elemento UI Automation",ToolRisk.Acción,_=>No("Usa Control de escritorio."));
            Add("dictado","Insertar dictado confirmado","campo y borrador vigentes",ToolRisk.Confirmación,_=>No("Usa Control de escritorio."));
        }
    }
    sealed partial class BaliApp
    {
        const int ComputerTab=AgendaTab+7;
        ComputerSettings computerSettings;
        CancellationTokenSource computerWork;
        VisualWindow computerWindow,computerPrevious;
        DateTime computerObserved;
        DateTime computerUntil;
        Func<CancellationToken,ComputerResult> computerPending;
        string computerPendingTool,computerSummary="Sin acciones.";
        string lastComputerKey;
        DateTime lastComputerAt;
        DictationDraft dictation;
        DictationTarget dictationTarget;
        bool dictationActive, detachedDraft;
        DictationTarget draftOwner,pendingField;
        bool DraftAllowed(VisualWindow w){return ComputerAllows("dictado") && (DictationWriter.IsCodex(w)?computerSettings.CodexDraft:WordDictation.Trusted(w)?computerSettings.WordDraft:BrowserDraft.Browser(w)?computerSettings.BrowserDraft:DictationWriter.TrustedEditor(w));}
        double dictationUntil,checkFieldAt;
        bool checkingField,fieldLost;
        async void CheckDictationField(double now)
        {
            if(checkingField || !dictationActive || detachedDraft || dictationTarget==null || now<checkFieldAt)return;
            checkFieldAt=now+.55;var expected=dictationTarget;checkingField=true;
            try{bool focused=await Task.Run(()=>DictationWriter.SameFocus(expected));
                if(!focused && dictationTarget==expected)fieldLost=true;
            }finally{checkingField=false;}
        }
        Action refreshComputer;
        bool ComputerEnabled
        {get{return computerSettings!=null && (computerSettings.Windows || computerSettings.Controls || computerSettings.Dictation);}}
        bool ComputerAwaiting
        {get{return computerPending!=null && DateTime.UtcNow<computerUntil;}}
        bool ComputerContinuation
        {get{return ComputerAwaiting || dictationActive && clock.Elapsed.TotalSeconds<dictationUntil;}}
        bool DictationFocusLost
        {get{return dictationActive && (fieldLost || !detachedDraft && (dictationTarget==null || VisualWindows.GetForegroundWindow()!=dictationTarget.Window.Handle) ||
            clock.Elapsed.TotalSeconds>=dictationUntil);}}
        void InitComputer()
        {
            var file=Path.Combine(store.Folder,"control-interaccion.json");
            try{computerSettings=(File.Exists(file)?LocalJson.Read<ComputerSettings>(file):null)??new ComputerSettings();}
            catch(Exception){computerSettings=new ComputerSettings();}
            toolsRouter.RegisterComputer();
        }
        void RememberComputerWindow()
        {
            if(!ComputerEnabled || !VisualWindows.Interactive())return;
            var candidate=VisualWindows.Inspect(VisualWindows.GetForegroundWindow());
            if(candidate==null)return;
            if(VisualWindows.Excluded(candidate,visualSettings.Exclusions) || ComputerActions.Restricted(candidate))
            {computerWindow=null;return;}
            if(computerWindow!=null && !computerWindow.Same(candidate))computerPrevious=computerWindow;
            computerWindow=candidate;computerObserved=DateTime.UtcNow;
        }
        VisualWindow ComputerTarget()
        {
            if(!VisualWindows.Interactive())return null;
            var live=VisualWindows.Inspect(VisualWindows.GetForegroundWindow());
            if(live!=null)return VisualWindows.Excluded(live,visualSettings.Exclusions) || ComputerActions.Restricted(live)?null:live;
            return DateTime.UtcNow-computerObserved<TimeSpan.FromSeconds(35)?computerWindow:null;
        }
        void StopComputer(bool discard)
        {
            HideNumbers();if(computerWork!=null)computerWork.Cancel();
            pendingField=null;computerPending=null;dictationActive=false;detachedDraft=false;dictationTarget=null;
            if(discard){dictation=null;draftOwner=null;}
            if(refreshComputer!=null)refreshComputer();
        }
        void ReportComputer(string message,bool spoken)
        {
            computerSummary=message;
            if(refreshComputer!=null)refreshComputer();
            if(spoken)SpeakFloatingNotice(message);
            else SetDialogueStatus(null,message);
        }
        void AskComputer(string tool,string prompt,Func<CancellationToken,ComputerResult> action)
        {
            pendingField=null;computerPending=action;computerPendingTool=tool;computerUntil=DateTime.UtcNow.AddSeconds(35);
            ReportComputer(prompt+" Di sí o no.",true);
        }
        bool ComputerAllows(string tool)
        {
            return toolsRouter.Allowed(tool) && (tool=="dictado"?computerSettings.Dictation:
                tool=="control-ventana"?computerSettings.Windows:computerSettings.Controls);
        }
        async void RunComputer(string tool,string origin,string key,Func<CancellationToken,ComputerResult> action,bool confirmed=false)
        {
            bool speakingTurn=origin=="voz";
            if(!ComputerAllows(tool) || computerWork!=null || busyConversation || visualWork!=null || desktopWork!=null ||
                capture!=null || transcription!=null)
            {ReportComputer("La acción está bloqueada o Bali está ocupado.",speakingTurn);return;}
            if(lastComputerKey==key && DateTime.UtcNow-lastComputerAt<TimeSpan.FromSeconds(4))
            {ReportComputer("Ya procesé esa acción hace unos segundos.",speakingTurn);return;}
            lastComputerKey=key;lastComputerAt=DateTime.UtcNow;
            var owned=new CancellationTokenSource(TimeSpan.FromSeconds(6));computerWork=owned;
            var clock=Stopwatch.StartNew();
            life.Cue(Expression.Procesamiento,7,9);
            ComputerResult result;
            try{result=await Task.Run(()=>action(owned.Token),owned.Token);}
            catch(OperationCanceledException){result=new ComputerResult(ComputerStatus.Cancelled,"Acción cancelada.");}
            catch(Exception){result=new ComputerResult(ComputerStatus.Failed,"Windows no devolvió un resultado verificable. No repetí la acción.");}
            finally{computerWork=null;owned.Dispose();life.ReleaseVisualCue();}
            toolsRouter.Audit(tool,origin,confirmed?"confirmada":"autorizada",result.Status+" · "+clock.ElapsedMilliseconds+" ms");
            if(tool=="dictado" && result.Status==ComputerStatus.Verified){dictation=null;dictationTarget=null;draftOwner=null;}
            ReportComputer(result.Message,speakingTurn);
        }
        bool TryComputer(string text,bool fromVoice)
        {
            if(fromVoice && dictationActive){HandleDictation(text);return true;}
            if(fromVoice && ComputerAwaiting)
            {
                var yes=SpokenQuestion.DesktopAnswer(text);
                if(pendingField!=null && !DictationWriter.SameFocus(pendingField)){
                    pendingField=null;computerPending=null;ReportComputer("El foco cambió. Conservé el borrador y cancelé la inserción.",true);return true;}
                if(yes==SpokenReply.No || yes==SpokenReply.Cancel)
                {computerPending=null;ReportComputer("Acción cancelada.",true);return true;}
                if(yes==SpokenReply.Yes)
                {
                    if(lastSpeech==null || lastSpeech.NeedsReview || lastSpeech.Confidence.GetValueOrDefault()<.72)
                    {ReportComputer("No pude confirmar. Di sí, no o cancela.",true);return true;}
                    var pending=computerPending;var tool=computerPendingTool;pendingField=null;computerPending=null;
                    RunComputer(tool,"voz",tool+"|confirmada",pending,true);return true;
                }
                computerPending=null;
            }
            var normalized=DesktopCatalog.Normalize(VisualSpeech.Normalize(text));
            if(normalized=="descarta el borrador"){StopComputer(true);ReportComputer("Borrador descartado.",fromVoice);return true;}
            bool localDraftRequest=normalized=="prepara un borrador local" || Regex.IsMatch(normalized,@"^(?:inicia dictado en|prepara un borrador para) (?:outlook|visual studio(?: code)?|chatgpt|el navegador)$");
            if(localDraftRequest || normalized=="recupera el borrador"){
                if(!fromVoice || !ComputerAllows("dictado")){ReportComputer("Necesito el permiso de dictado y un turno de voz.",fromVoice);return true;}
                if(normalized=="recupera el borrador" && dictation==null){ReportComputer("No hay un borrador pendiente.",true);return true;}
                if(localDraftRequest && dictation!=null && dictation.Text.Length>0){ReportComputer("Quedó un borrador. Di recupera el borrador o descarta el borrador.",true);return true;}
                if(localDraftRequest){dictation=new DictationDraft();draftOwner=null;}
                fieldLost=false;detachedDraft=true;dictationActive=true;dictationTarget=null;dictationUntil=clock.Elapsed.TotalSeconds+120;
                ReportComputer("Borrador local. Puedes dictar, corregir, leer o copiar.",true);return true;
            }
            if(normalized=="abre el borrador de edge" || normalized=="abre el borrador de chrome"){
                string exe=normalized.EndsWith("edge")?"msedge.exe":"chrome.exe";
                var app=VisibleDesktopApps().FirstOrDefault(a=>BrowserDraft.SupportedPath(a.Path) && Path.GetFileName(a.Path).Equals(exe,StringComparison.OrdinalIgnoreCase) && Permission(a)!=null && !Permission(a).Excluded);
                if(!fromVoice || app==null || !computerSettings.BrowserDraft || !ComputerAllows("dictado") || !toolsRouter.Allowed("abrir-catalogo")){ReportComputer("Autoriza el navegador en Aplicaciones y el dictado en Control de escritorio.",fromVoice);return true;}
                AskComputer("dictado","¿Abro el borrador local en "+app.Name+"?",t=>{
                    var grant=Dispatcher.Invoke(()=>toolsRouter.Allowed("abrir-catalogo")?Permission(app):null);
                    if(grant==null || grant.Excluded || String.IsNullOrEmpty(grant.Hash) || DesktopCatalog.Fingerprint(app.Path)!=grant.Hash || !BrowserDraft.Intact())
                        return ComputerResult.Block("La página o la autorización del navegador cambió.");
                    t.ThrowIfCancellationRequested();
                    using(Process.Start(new ProcessStartInfo(app.Path,new Uri(BrowserDraft.Page).AbsoluteUri){UseShellExecute=false})){}
                    return new ComputerResult(ComputerStatus.Requested,"Solicité abrir el borrador local. Cuando aparezca di inicia dictado.");
                });return true;
            }
            if(RouteNumbers(normalized,fromVoice))return true;
            if(normalized=="deten el control" || normalized=="cancela el control")
            {StopComputer(false);ReportComputer("Control detenido.",fromVoice);return true;}
            var request=ComputerRequest.Parse(text);
            if(request.Verb==ComputerVerb.None)return false;
            if(!ComputerEnabled)
            {ReportComputer("Activa el permiso correspondiente en Control de escritorio.",fromVoice);return true;}
            if(request.Verb==ComputerVerb.Dictate)
            {
                if(!fromVoice){ReportComputer("Inicia el dictado desde Bali flotante con Bloc de notas enfocado.",false);return true;}
                BeginDictation(normalized.EndsWith("en codex"),normalized=="reanuda el dictado");return true;
            }
            bool navigation=request.Verb>=ComputerVerb.NextTab;
            bool semantic=navigation || request.Verb>=ComputerVerb.ScrollDown && request.Verb<=ComputerVerb.Invoke;
            string toolId=semantic?"control-semantico":"control-ventana";
            if(!ComputerAllows(toolId)){ReportComputer("Activa ese permiso en Control de escritorio.",fromVoice);return true;}
            if(request.Verb==ComputerVerb.Invoke)
            {ReportComputer("Ese botón podría confirmar una acción externa o irreversible. Pulsa el control manualmente.",fromVoice);return true;}
            var window=ComputerTarget();
            if(request.Verb==ComputerVerb.Previous)window=computerPrevious;
            else if(!semantic && !String.IsNullOrWhiteSpace(request.Target) &&
                !Regex.IsMatch(DesktopCatalog.Normalize(request.Target),@"^(?:(?:esta|la|actual) )?(?:ventana|aplicacion)(?: actual)?$|^esto$"))
            {
                string wanted=DesktopCatalog.Normalize(request.Target);
                var apps=VisibleDesktopApps().Where(x=>DesktopCatalog.Exact(x,request.Target)).ToArray();
                var found=VisualWindows.List(true).Where(x=>!VisualWindows.Excluded(x,visualSettings.Exclusions) && !ComputerActions.Restricted(x))
                    .Where(x=>DesktopCatalog.Normalize(x.App)==wanted || DesktopCatalog.Normalize(x.Title)==wanted ||
                        apps.Length==1 && apps[0].Path!=null && Path.GetFileNameWithoutExtension(apps[0].Path).Equals(x.App,StringComparison.OrdinalIgnoreCase)).ToArray();
                if(found.Length!=1){ReportComputer(found.Length>1?"Hay varias ventanas con ese nombre. Enfoca la que quieres usar.":"No encontré una ventana exacta con ese nombre.",fromVoice);return true;}
                window=found[0];
            }
            if(window==null){ReportComputer("No encontré una ventana válida para esa acción.",fromVoice);return true;}
            VisualElement element=null;
            if(semantic && !navigation && request.Verb!=ComputerVerb.ScrollUp && request.Verb!=ComputerVerb.ScrollDown)
            {
                if(!HasVisualContext()){ReportComputer("Primero lee la ventana para identificar el control.",fromVoice);return true;}
                var candidates=VisualResolver.Resolve(visualContext.Elements.Where(x=>x.Source=="UI Automation"),
                    request.Target,request.Verb==ComputerVerb.Select?"TabItem":null);
                if(candidates.Length!=1){ReportComputer(candidates.Length==0?"No encontré un control con esa referencia.":"Hay varias coincidencias. Di su nombre exacto.",fromVoice);return true;}
                element=candidates[0];
            }
            if(request.Verb==ComputerVerb.Activate || request.Verb==ComputerVerb.Previous)
            {
                var previous=ComputerTarget();
                if(previous!=null && !previous.Same(window))computerPrevious=previous;
            }
            var exclusions=visualSettings.Exclusions.ToArray();
            Func<CancellationToken,ComputerResult> run=token=>semantic?ComputerActions.Control(window,element,request.Verb,exclusions,token):
                ComputerActions.Window(window,request.Verb,exclusions,token);
            string key=request.Verb+"|"+window.Handle+"|"+(element==null?"":element.Runtime);
            bool clearLocal=lastSpeech!=null && !lastSpeech.Confidence.HasValue && lastSpeech.Rejected==0 &&
                ComputerRequest.ClearLowRisk(request,text);
            if(fromVoice && sttNeedsReview && !clearLocal)
                AskComputer(toolId,"¿Aplico "+(element!=null?"el cambio en "+element.Name+" dentro de "+window.App:
                    "el cambio de ventana en "+window.App)+"?",run);
            else RunComputer(toolId,fromVoice?"voz":TypedOrigin,key,run);
            return true;
        }
        async void BeginDictation(bool codex=false,bool resume=false)
        {
            if(!ComputerAllows("dictado") || computerWork!=null)
            {ReportComputer("Activa el permiso de dictado en Control de escritorio.",true);return;}
            var target=ComputerTarget();
            var ex=visualSettings.Exclusions.ToArray();
            if(codex && !computerSettings.CodexDraft){ReportComputer("Autoriza el editor de Codex en Control de escritorio.",true);return;}
            if(codex && !DictationWriter.IsCodex(target)){
                if(!ComputerAllows("control-ventana")){ReportComputer("Para activar Codex necesito el permiso de ventanas.",true);return;}
                var matches=VisualWindows.List(true).Where(w=>DictationWriter.IsCodex(w) && !VisualWindows.Excluded(w,ex)).Take(2).ToArray();
                if(matches.Length!=1){ReportComputer("Necesito una única ventana visible de Codex.",true);return;}
                target=matches[0];
                if(ComputerActions.Window(target,ComputerVerb.Activate,ex,CancellationToken.None).Status!=ComputerStatus.Verified){ReportComputer("No pude activar Codex.",true);return;}
            }
            if(!DraftAllowed(target)){ReportComputer("Necesito un editor autorizado en Control de escritorio. También puedes decir prepara un borrador local.",true);return;}
            if(!resume && dictation!=null && dictation.Text.Length>0){ReportComputer("Conservé el borrador anterior. Di reanuda el dictado o descarta el borrador.",true);return;}
            if(resume && dictation==null){ReportComputer("No hay un borrador que reanudar.",true);return;}
            var owned=new CancellationTokenSource(TimeSpan.FromSeconds(4));computerWork=owned;
            DictationTarget field=null;
            try { field=await Task.Run(()=>{if(DictationWriter.IsCodex(target) && !DictationWriter.FocusComposer(target,ex))return null;return DictationWriter.Prepare(target,ex);},owned.Token); owned.Token.ThrowIfCancellationRequested(); }
            catch(Exception){}
            finally{computerWork=null;owned.Dispose();}
            if(!floatingActive)return;
            if(field==null){ReportComputer("Necesito el editor de Codex, Bloc de notas o un documento vacío de Word sin guardar.",true);return;}
            if(resume && draftOwner!=null && (!draftOwner.Window.Same(field.Window) || draftOwner.Runtime!=field.Runtime || draftOwner.Original!=field.Original)){
                ReportComputer("El destino del borrador cambió. Puedes decir recupera el borrador para revisarlo en Bali.",true);return;}
            fieldLost=false;detachedDraft=false;draftOwner=dictationTarget=field;dictationActive=true;if(!resume)dictation=new DictationDraft();dictationUntil=clock.Elapsed.TotalSeconds+120;
            ReportComputer("Modo dictado. Habla y, cuando acabes, di termina el dictado.",true);
        }
        void HandleDictation(string text)
        {
            if(clock.Elapsed.TotalSeconds>=dictationUntil || !detachedDraft && (fieldLost || !DictationWriter.SameFocus(dictationTarget)))
            {dictationActive=false;dictationTarget=null;ReportComputer("Se suspendió el dictado. El borrador quedó en Control de escritorio.",true);return;}
            string key=DesktopCatalog.Normalize(VisualSpeech.Normalize(text));
            if(key=="termina el borrador"){StopComputer(false);ReportComputer("Borrador conservado durante esta sesión.",true);return;}
            if(key=="cancela el dictado" || key=="cancela dictado")
            {StopComputer(true);ReportComputer("Dictado descartado.",true);return;}
            if(key=="termina el dictado" || key=="finaliza el dictado" || key=="confirma el texto" || key=="inserta el texto")
            {
                if(detachedDraft){ReportComputer("Este borrador está en Bali. Di copia el borrador o termina el borrador.",true);return;}
                var target=dictationTarget;var draft=dictation.Text;var ex=visualSettings.Exclusions.ToArray();
                dictationActive=false;dictationTarget=null;
                if(String.IsNullOrWhiteSpace(draft)){ReportComputer("El borrador está vacío.",true);return;}
                AskComputer("dictado","¿Inserto el borrador en "+(DictationWriter.IsCodex(target.Window)?"Codex":WordDictation.Trusted(target.Window)?"Word":BrowserDraft.Browser(target.Window)?"el borrador local del navegador":"Bloc de notas")+"?",t=>Dispatcher.Invoke(()=>DraftAllowed(target.Window))?DictationWriter.Insert(target,draft,ex,t):ComputerResult.Block("El permiso de dictado cambió."));pendingField=target;
                return;
            }
            if(key=="selecciona todo el borrador"){dictation.SelectionStart=0;dictation.SelectionLength=dictation.Text.Length;ReportComputer("Borrador seleccionado.",true);return;}
            if(key=="modo tecnico" || key=="modo literal"){dictation.Technical=key=="modo tecnico";dictation.JoinNext=false;ReportComputer("Modo de dictado cambiado.",true);return;}
            if(dictation.Technical && dictation.Symbol(key)){ReportComputer("Anotado.",true);return;}
            var correction=Regex.Match(text,@"^cambia\s+([\p{L}\p{N}-]+)\s+por\s+([\p{L}\p{N}-]+)[.!?]?$",RegexOptions.IgnoreCase);
            if(correction.Success)
            {
                var hits=Regex.Matches(dictation.Text,@"\b"+Regex.Escape(correction.Groups[1].Value)+@"\b",RegexOptions.IgnoreCase);
                if(hits.Count!=1){ReportComputer("Necesito una palabra que aparezca una sola vez en el borrador.",true);return;}
                dictation.SelectionStart=hits[0].Index;dictation.SelectionLength=hits[0].Length;
                ReportComputer(dictation.ReplaceSelection(correction.Groups[2].Value)?"Palabra corregida.":"El borrador excede el límite.",true);return;
            }
            if(key=="lee lo que escribi" || key=="leelo"){ReportComputer(String.IsNullOrWhiteSpace(dictation.Text)?"El borrador está vacío.":dictation.Text,true);return;}
            if(key=="borra la ultima palabra" || key=="borra la ultima frase")
            {ReportComputer(dictation.RemoveLast(key.EndsWith("frase"))?"Borrado del borrador.":"El borrador está vacío.",true);return;}
            if(key=="corrige la ultima palabra" || key=="selecciona la ultima palabra" || key=="selecciona el ultimo parrafo")
            {ReportComputer(dictation.SelectLast(key.EndsWith("parrafo"))?"Texto seleccionado en el borrador. Puedes dictar el reemplazo.":"No hay texto que seleccionar.",true);return;}
            if(key=="copia el texto seleccionado" || key=="copia el borrador")
            {
                var value=key=="copia el borrador"?dictation.Text:dictation.Selected;
                if(String.IsNullOrWhiteSpace(value)){ReportComputer("No hay texto seleccionado.",true);return;}
                try{Clipboard.SetText(value);ReportComputer("Copié el texto del borrador.",true);}
                catch(Exception){ReportComputer("El portapapeles no está disponible.",true);}
                return;
            }
            if(key=="pega en el borrador" || key=="pega el texto")
            {
                try{ReportComputer(dictation.Add(Clipboard.GetText())?"Texto pegado en el borrador.":"El texto está vacío o excede el límite.",true);}
                catch(Exception){ReportComputer("El portapapeles no está disponible.",true);}
                return;
            }
            if(key=="anade un parrafo")key="nuevo parrafo";
            var punctuation=Regex.Replace(key,@"^agrega (?:un |una )?","");
            if(punctuation=="nueva linea" || punctuation=="nuevo parrafo" || punctuation=="punto y aparte" || punctuation=="punto" || punctuation=="coma" || punctuation=="dos puntos")
            {ReportComputer(dictation.Punctuation(punctuation)?"Puntuación agregada.":"Primero dicta texto.",true);return;}
            var replacement=Regex.Match(text,@"^(?:sustituye|reemplaza) (?:por|lo seleccionado por)\s+(.+)$",RegexOptions.IgnoreCase);
            if(replacement.Success && dictation.SelectionLength>0)
            {ReportComputer(dictation.ReplaceSelection(replacement.Groups[1].Value)?"Texto reemplazado en el borrador.":"El borrador excede el límite.",true);return;}
            if(dictation.Technical)text=DictationDraft.TechnicalTerm(text,desktopConfig.Words);
            if(!dictation.Add(text)){ReportComputer("El borrador alcanzó el límite.",true);return;}
            ReportComputer("Anotado.",true);
        }
        void ComputerPage(Panel page)
        {
            Heading(page,"Control de escritorio");
            page.Children.Add(Label("Acciones por ventana y controles de UI Automation. El dictado trabaja en un borrador hasta confirmar la inserción."));
            Action save=()=>{StopComputer(false);LocalJson.Write(Path.Combine(store.Folder,"control-interaccion.json"),computerSettings);};
            Toggle(page,"Permitir administrar ventanas",computerSettings.Windows,n=>{computerSettings.Windows=n;save();});
            Toggle(page,"Permitir pestañas, menús y desplazamiento",computerSettings.Controls,n=>{computerSettings.Controls=n;save();});
            Toggle(page,"Permitir dictado local y en Bloc de notas",computerSettings.Dictation,n=>{computerSettings.Dictation=n;save();});
            Toggle(page,"Insertar en el editor vacío de Codex",computerSettings.CodexDraft,n=>{computerSettings.CodexDraft=n;save();});
            Toggle(page,"Insertar en documentos nuevos de Word",computerSettings.WordDraft,n=>{computerSettings.WordDraft=n;save();});
            Toggle(page,"Insertar en el borrador local de Edge o Chrome",computerSettings.BrowserDraft,n=>{computerSettings.BrowserDraft=n;save();});
            var state=Label("");page.Children.Add(state);
            var draft=Label("");page.Children.Add(draft);
            var audit=Label("");page.Children.Add(audit);
            refreshComputer=()=>
            {
                state.Text=computerSummary+"\nCPU "+currentCpu.ToString("0.00")+" % · RAM "+currentRam+" MiB"+
                    "\nÚltima voz: "+(lastSpeech==null?"sin muestra":lastSpeech.Provider+" · "+lastSpeech.DecodeSeconds.ToString("0.00")+" s");
                draft.Text=dictation==null?"Sin borrador.":dictation.Text;
                audit.Text=String.Join("\n",personal.Data.Audit.Where(x=>x.Contains(" · control-") || x.Contains(" · dictado · ")).Reverse().Take(8));
            };
            ActionButton(page,"Detener interacción",()=>{StopComputer(false);ReportComputer("Control detenido.",false);});
            ActionButton(page,"Copiar borrador",()=>{if(dictation!=null && dictation.Text.Length>0)Clipboard.SetText(dictation.Text);});
            ActionButton(page,"Descartar borrador",()=>{StopComputer(true);ReportComputer("Borrador descartado.",false);});
            ActionButton(page,"Actualizar diagnóstico",refreshComputer);
            panel.Closed+=(s,e)=>refreshComputer=null;
            refreshComputer();
        }
    }
}
