using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        double nextProactive=18, nextInitiativeResources, lastInitiativeIdle, initiativeActiveSeconds;
        int initiativeLowMemory;
        DateTime resourceSampleAt;
        bool initiativeDiskLow, initiativeProbe, initiativeWritable=true;
        Initiative initiative;
        InitiativeEntry initiativeEntry;
        DateTime initiativeUntil, initiativeBannerUntil;
        Window initiativeWindow;
        Border initiativeBorder;
        TextBlock initiativeText;
        Panel initiativeActions;
        int initiativeHeight=114;
        Drawing.Rectangle initiativeBounds;
        Action refreshInitiatives;
        bool ProactiveBusy {get{return floatingActive || busyConversation || speaking || speechPending || capture!=null ||
            transcription!=null || desktopWork!=null || workflowCurrent!=null;}}
        bool InitiativeOccupied {get{return ProactiveBusy || PetPanelVisible || privateMemorySession || workflowPending!=null || desktopPending!=null ||
            visualWork!=null || computerWork!=null || dictationActive || AgentAwaitsClarification ||
            panel!=null && panel.IsActive || compactWindow!=null && compactWindow.IsVisible && compactWindow.WindowState!=WindowState.Minimized;}}

        bool ForegroundFullScreen()
        {
            var foreground=VisualWindows.GetForegroundWindow();
            if(foreground==IntPtr.Zero || VisualWindows.OwnForeground())return false;
            var rect=Desktop.Bounds(foreground);
            if(rect.Width<100 || rect.Height<100)return false;
            var area=Forms.Screen.FromRectangle(rect).Bounds;
            return Math.Abs(rect.Left-area.Left)<=2 && Math.Abs(rect.Top-area.Top)<=2 &&
                Math.Abs(rect.Right-area.Right)<=2 && Math.Abs(rect.Bottom-area.Bottom)<=2;
        }

        ContextProject InitiativeProject()
        {
            var project=ContextProjectFor("");
            if(project!=null || !desktopConfig.Proactive.Foreground || !settings.Intelligence.MemoryAppContext ||
                !toolsRouter.Allowed("catalogo") || !VisualWindows.Interactive())return project;
            var window=VisualWindows.Inspect(VisualWindows.GetForegroundWindow());
            if(VisualWindows.Excluded(window,visualSettings.Exclusions))return null;
            try
            {
                using(var process=Process.GetProcessById(window.ProcessId))
                {
                    string path=process.MainModule.FileName;
                    var selected=desktopApps.Where(a=>!a.Packaged && CanUseDesktopApp(a) &&
                        String.Equals(a.Path,path,StringComparison.OrdinalIgnoreCase) && !String.IsNullOrWhiteSpace(a.Project)).ToArray();
                    if(selected.Length!=1)return null;
                    return personal.Data.Projects.FirstOrDefault(p=>!p.Archived && Workflows.Normalize(p.Name)==Workflows.Normalize(selected[0].Project));
                }
            }
            catch(ArgumentException){return null;}
            catch(System.ComponentModel.Win32Exception){return null;}
            catch(InvalidOperationException){return null;}
        }

        async void SampleInitiativeResources(bool disk)
        {
            initiativeProbe=true;
            try
            {
                var measurement=await Task.Run(()=>
                {
                    long free=long.MaxValue;
                    if(disk)try{free=new DriveInfo(Path.GetPathRoot(DesktopMaintenance.UserRoot())).AvailableFreeSpace;}catch(IOException){}catch(UnauthorizedAccessException){}
                    return Tuple.Create(DesktopMetrics.AvailableRamFraction(),free);
                });
                if(closing || desktopConfig.Proactive.Level==0 || (desktopConfig.Proactive.Categories & (int)InitiativeCategory.Mantenimiento)==0)return;
                var utc=DateTime.UtcNow;
                if(utc-resourceSampleAt>TimeSpan.FromMinutes(7))initiativeLowMemory=0;
                initiativeLowMemory=measurement.Item1<.10?Math.Min(2,initiativeLowMemory+1):0;
                initiativeDiskLow=measurement.Item2<5L*1073741824;
                resourceSampleAt=utc;
            }
            catch(Exception e){store.Log("Muestra de recursos · "+e.GetType().Name);}
            finally{initiativeProbe=false;}
        }

        InitiativeFacts ReadInitiativeFacts(DateTime local,DateTime utc,double idle,bool returned)
        {
            var options=desktopConfig.Proactive;
            var facts=new InitiativeFacts();
            if((options.Categories & (int)InitiativeCategory.Productividad)!=0 && personal.Available && toolsRouter.Allowed("agenda"))
            {
                var rows=personal.Data.Items.Where(x=>x.State=="Activo").ToArray();
                var pending=rows.Where(x=>x.Kind=="Pendiente").ToArray();
                facts.Due=pending.Count(x=>x.Date.HasValue?x.Date.Value.Date==local.Date && x.Date>=local:x.Priority==1);
                facts.Overdue=pending.Count(x=>x.Date.HasValue && x.Date<local);
                var reminder=options.Reminders || personal.Data.Suggest?
                    rows.FirstOrDefault(x=>x.Kind=="Recordatorio" && x.Date>local && x.Date<=local.AddMinutes(20)):null;
                if(reminder!=null)facts.ReminderKey=InitiativePolicy.Key("recordatorio",reminder.Id.ToString("N"));
                var project=EffectiveMemory==2?InitiativeProject():null;
                if(project!=null && (options.Level>=2 || settings.Intelligence.MemorySuggestions))
                {
                    facts.Project=project.Id;facts.ProjectActivity=project.LastActivity;
                    facts.ProjectPending=pending.Count(x=>Workflows.Normalize(x.Project)==Workflows.Normalize(project.Name));
                    facts.Interrupted=workflows.History.Any(x=>x.Plan.Goal!=null && x.Plan.Goal.Project==project.Id &&
                        x.State==WorkflowState.Interrupted && utc-x.Ended<TimeSpan.FromDays(14));
                }
            }
            if(workflows.Level>0 && workflowWritable && toolsRouter.Allowed("rutina") &&
                (options.Categories & (int)InitiativeCategory.Automatización)!=0)
            {
                var verified=workflows.History.AsEnumerable().Reverse().Take(48).Where(r=>r.State==WorkflowState.Complete && r.Origin!="programada" &&
                    r.Approval!=null && r.Results.Count>=2 && r.Results.Count==r.Plan.Steps.Count && r.Results.All(q=>q.State==WorkflowState.Complete) &&
                    utc-r.Ended<TimeSpan.FromDays(30) && LearnableAgent(r.Plan) &&
                    r.Plan.Steps.All(step=>step.Tool!=WorkflowTool.Connector && WorkflowAllowed(step))).ToArray();
                var group=verified.GroupBy(x=>x.Plan.Signature).Where(g=>g.Count()>=2 &&
                    !workflows.Routines.Any(r=>r.Plan.Signature==g.Key)).OrderByDescending(g=>g.Count()).ThenByDescending(g=>g.Max(x=>x.Ended)).FirstOrDefault();
                if(group!=null)
                {
                    var latest=group.OrderByDescending(x=>x.Ended).First();
                    facts.ProcedureKey=InitiativePolicy.Key("procedimiento",group.Key);
                    facts.ProcedureCount=group.Count();facts.ProcedureId=latest.Id;
                    facts.Composed=facts.Project!=Guid.Empty && latest.Plan.Goal!=null && latest.Plan.Goal.Project==facts.Project &&
                        latest.Plan.Steps.Any(s=>s.Tool==WorkflowTool.Open || s.Tool==WorkflowTool.Folder);
                }
            }
            if((options.Categories & (int)InitiativeCategory.Conocimiento)!=0 && EffectiveMemory==2 && memoryBook.Available)
            {
                var prefs=memoryBook.Visible.Where(x=>x.Project==facts.Project && x.Category=="Preferencia" && MemoryBook.Active(x,utc)).
                    Select(x=>Workflows.Normalize(x.Text)).ToArray();
                facts.Contradiction=prefs.Any(x=>x.Contains("respuestas cortas") || x.Contains("respuestas breves")) &&
                    prefs.Any(x=>x.Contains("respuestas largas") || x.Contains("respuestas detalladas"));
                if(toolsRouter.Allowed("vision-local") && visualSettings.Enabled && HasVisualContext())
                {
                    var match=FindVisualRemedy(visualContext,"error");
                    if(match!=null)facts.ErrorKey=InitiativePolicy.Key("solución",match.Id.ToString("N"));
                }
            }
            if(utc-resourceSampleAt<TimeSpan.FromMinutes(7))
            {facts.HighSamples=initiativeLowMemory;facts.LowDisk=initiativeDiskLow;}
            facts.LongSession=initiativeActiveSeconds>=3600;
            facts.PetInvitation=life.PetRunning && life.PetProgress.Sequence==null && life.PetProgress.Fun<58 &&
                life.PetProgress.Energy>=55 && life.PetProgress.Activity!=PetActivity.Dormir;
            facts.Returned=returned && idle<30 && life.Profile.Hours[local.Hour].Active>0;
            facts.Affinity=Math.Max(0,Math.Min(1,(life.Profile.InteractionNeed+settings.Autonomy)/2));
            return facts;
        }

        void ProactiveTick(double now)
        {
            var options=desktopConfig.Proactive;
            if(initiativeWindow!=null && initiativeWindow.IsVisible &&
                (DateTime.UtcNow>=initiativeBannerUntil || options.Level==0 && initiativeEntry!=null ||
                    initiativeEntry!=null && (options.Categories & (int)initiative.Category)==0 || settings.Mode==Mode.Concentrado ||
                    settings.Mode==Mode.Descanso || InitiativeOccupied || !pet.IsVisible))
                initiativeWindow.Hide();
            if(options.Level==0 || !initiativeWritable || now<nextProactive)return;
            nextProactive=now+45;
            if(privateMemorySession)return;
            var utc=DateTime.UtcNow;var local=utc.ToLocalTime();
            double idle=Desktop.Idle();
            bool returned=lastInitiativeIdle>=300 && idle<30;
            lastInitiativeIdle=idle;
            initiativeActiveSeconds=idle>=120?0:Math.Min(7200,initiativeActiveSeconds+45);
            bool maintenance=(options.Categories & (int)InitiativeCategory.Mantenimiento)!=0 && toolsRouter.Allowed("sistema");
            if(maintenance && !InitiativeOccupied && !initiativeProbe && now>=nextInitiativeResources)
            {nextInitiativeResources=now+180;SampleInitiativeResources(desktopConfig.Suggestions);}
            if(initiative!=null && utc<initiativeUntil)return;
            if(!InitiativePolicy.BudgetAvailable(options,utc))return;
            bool busy=InitiativeOccupied;
            bool allowed=InitiativePolicy.CanPresent(options.Level,settings.Mode,busy,!busy && ForegroundFullScreen(),
                !busy && VisualWindows.Interactive(),pet.IsVisible,idle,local,options.QuietStart,options.QuietEnd);
            EvaluateInitiatives(ReadInitiativeFacts(local,utc,idle,returned),utc,allowed,idle<20?.66:idle<40?.27:.13);
        }

        void EvaluateInitiatives(InitiativeFacts facts,DateTime utc,bool allowed,double cost)
        {
            var options=desktopConfig.Proactive;
            var local=utc.ToLocalTime();
            var candidates=InitiativeDetector.Find(facts,local,utc).OrderByDescending(x=>InitiativePolicy.Score(x,options,settings.Learning,cost)).ToArray();
            bool changed=false;
            foreach(var item in candidates)
            {
                double score=InitiativePolicy.Score(item,options,settings.Learning,cost);
                var why=InitiativePolicy.Decide(item,options,utc,settings.Learning,cost);
                if(why!=null || !allowed || options.HideVisual && (!options.Speak || !settings.Voice))
                {
                    if(why!="Ya mostrada o pospuesta")
                        changed|=InitiativePolicy.Add(options,item,utc,why??"Contexto de interrupción",score);
                    continue;
                }
                if(!InitiativePolicy.Add(options,item,utc,"Mostrada",score))continue;
                if(PersistInitiatives())
                    PresentInitiative(item,options.Journal.Last(),utc,options.Speak && settings.Voice,false);
                return;
            }
            if(changed)PersistInitiatives();
        }

        bool PersistInitiatives()
        {
            if(!initiativeWritable)return false;
            try{SaveDesktop();}
            catch(IOException){initiativeWritable=false;store.Log("Iniciativa: no se pudo guardar la política local.");return false;}
            catch(UnauthorizedAccessException){initiativeWritable=false;store.Log("Iniciativa: escritura bloqueada.");return false;}
            if(refreshInitiatives!=null)refreshInitiatives();
            return true;
        }

        void PresentInitiative(Initiative item,InitiativeEntry entry,DateTime utc,bool audible,bool demonstration)
        {
            initiative=item;initiativeEntry=entry;
            initiativeUntil=item.Expires<utc.AddMinutes(10)?item.Expires:utc.AddMinutes(10);
            initiativeBannerUntil=utc.AddSeconds(18);
            life.Cue(Expression.Curiosidad,1.2,2);
            if(demonstration || !desktopConfig.Proactive.HideVisual)
            {
                if(initiativeWindow==null)CreateInitiativeSurface();
                initiativeText.Text=(demonstration?"Demostración · ":"")+item.Message;
                StyleInitiativeSurface();
                initiativeText.Measure(new Size(278,65));
                initiativeHeight=(int)Math.Ceiling(initiativeText.DesiredSize.Height)+55;
                initiativeWindow.Height=initiativeHeight;
                ShowFloatingSurface(initiativeWindow,initiativeBorder);
                PlaceFloatingSurface(initiativeWindow,304,initiativeHeight,ref initiativeBounds,true);
            }
            if(audible)Play(SpokenQuestion.ForSpeech(item.Message));
        }

        void CreateInitiativeSurface()
        {
            initiativeWindow=FloatingSurface(false);
            initiativeWindow.Width=304;
            var body=new StackPanel{Margin=new Thickness(12,9,12,3)};
            initiativeText=new TextBlock{TextWrapping=TextWrapping.Wrap,MaxHeight=65,TextTrimming=TextTrimming.CharacterEllipsis};
            body.Children.Add(initiativeText);
            var actions=new StackPanel{Orientation=Orientation.Horizontal};body.Children.Add(actions);
            initiativeActions=actions;
            FloatingButton(actions,"Ver la sugerencia","M2,4 H16 Q18,4 18,6 V12 Q18,14 16,14 H10 L5,18 V14 H4 Q2,14 2,12 Z",ShowInitiativeDetail);
            FloatingButton(actions,"Aceptar y revisar el plan","M4,10 L8,14 L16,6",()=>HandleInitiativeClick("Ayúdame a realizarlo"));
            FloatingButton(actions,"Posponer treinta minutos","M10,3 A7,7 0 1 1 9.9,3 M10,6 V10 L13,12",()=>ReactToInitiative(InitiativeReaction.Later,false));
            FloatingButton(actions,"Descartar esta vez","M5,5 L15,15 M5,15 L15,5",()=>ReactToInitiative(InitiativeReaction.Reject,false));
            initiativeBorder=new Border{CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(1),Child=body};
            initiativeWindow.Content=initiativeBorder;
            initiativeWindow.SourceInitialized+=(s,e)=>Desktop.Styles(new WindowInteropHelper(initiativeWindow).Handle,false);
        }

        void StyleInitiativeSurface()
        {
            if(initiativeBorder==null)return;
            initiativeBorder.Background=FloatingFill;initiativeBorder.BorderBrush=FloatingEdge;
            initiativeWindow.Foreground=FloatingInk;initiativeText.Foreground=FloatingInk;
            foreach(var button in initiativeActions.Children.OfType<Button>())button.Foreground=FloatingInk;
        }

        void ShowInitiativeDetail()
        {
            if(initiative==null || DateTime.UtcNow>=initiativeUntil)return;
            initiativeWindow.Hide();
            OpenFloatingWriting();
            AddLine("assistant",initiative.Message+" "+initiative.Reason,true);
            RefreshTranscript();
        }

        void HandleInitiativeClick(string message)
        {
            ShowInitiativeDetail();
            if(compactWindow!=null && compactWindow.IsVisible)SubmitTyped(message,false,"chat");
        }

        bool TryProactiveReply(string text,bool floating)
        {
            var reaction=InitiativePolicy.Parse(text);
            if(reaction==InitiativeReaction.None)return false;
            var plainYes=Workflows.Normalize(text)=="si";
            var origin=floating?"voz":TypedOrigin;
            if(plainYes && (initiative==null || DateTime.UtcNow>=initiativeUntil || WorkflowAwaitsAnswer(origin) ||
                desktopPending!=null || VisualAwaitsReply() || ComputerAwaiting || spokenQuestion.Active(clock.Elapsed.TotalSeconds) ||
                toolsRouter.AwaitsApproval(origin,DateTime.Now)))return false;
            if(floating && sttNeedsReview && (reaction==InitiativeReaction.Help || reaction==InitiativeReaction.Quiet ||
                reaction==InitiativeReaction.Never))
            {DesktopReply("Repite la instrucción con claridad o escríbela.",true);return true;}
            ReactToInitiative(reaction,floating);
            return true;
        }

        void ReactToInitiative(InitiativeReaction reaction,bool floating)
        {
            var utc=DateTime.UtcNow;
            var options=desktopConfig.Proactive;
            if(reaction==InitiativeReaction.Quiet)
            {
                InitiativePolicy.React(options,null,null,reaction,utc,false);
                CloseInitiative();PersistInitiatives();
                DesktopReply("Iniciativa espontánea desactivada.",floating);return;
            }
            if(initiative==null || utc>=initiativeUntil || privateMemorySession)
            {DesktopReply("No hay una sugerencia vigente.",floating);return;}
            var item=initiative;
            if(reaction==InitiativeReaction.Why){DesktopReply(item.Reason,floating);return;}
            InitiativePolicy.React(options,item,initiativeEntry,reaction,utc,initiativeEntry!=null && settings.Learning);
            if(initiativeEntry!=null && !PersistInitiatives()){CloseInitiative();DesktopReply("No pude guardar la respuesta.",floating);return;}
            bool demo=initiativeEntry==null;
            CloseInitiative();
            if(reaction==InitiativeReaction.Help && !demo)
            {PlanInitiative(item,floating);return;}
            DesktopReply(demo?"Demostración completada.":reaction==InitiativeReaction.Later?"La revisaré en treinta minutos si sigue siendo pertinente.":
                reaction==InitiativeReaction.Never?"Descarté esta sugerencia.":reaction==InitiativeReaction.Accept?"Entendido. Puedes pedirme ayuda cuando te convenga.":
                "Guardé tu respuesta.",floating);
        }

        void CloseInitiative()
        {initiative=null;initiativeEntry=null;if(initiativeWindow!=null)initiativeWindow.Hide();}

        void PlanInitiative(Initiative item,bool floating)
        {
            string origin=floating?"voz":TypedOrigin;
            var options=desktopConfig.Proactive;
            if(options.Level==0 || (options.Categories & (int)item.Category)==0 || privateMemorySession)
            {DesktopReply("La sugerencia ya no está habilitada.",floating);return;}
            WorkflowPlan plan=null;
            switch(item.Action)
            {
                case InitiativeAction.Procedure:
                    var previous=workflows.History.FirstOrDefault(r=>r.Id==item.Routine && r.State==WorkflowState.Complete);
                    if(previous!=null && LearnableAgent(previous.Plan) && previous.Plan.Steps.All(WorkflowInitiativeStep))
                    {
                        DesktopReply("Pasos para revisar: "+DescribeWorkflow(previous.Plan)+
                            ". En Automatizaciones puedes editar el nombre y guardar el procedimiento con tu aprobación.",floating);
                        return;
                    }
                    break;
                case InitiativeAction.Project:
                    var project=EffectiveMemory==2?personal.Data.Projects.FirstOrDefault(x=>x.Id==item.Project && !x.Archived):null;
                    if(project!=null)
                        plan=PersonalAgent.Build("proyecto","Revisar el proyecto sugerido",project.Id,new string[0],new string[0],workflows);
                    var history=workflows.History.FirstOrDefault(r=>r.Id==item.Routine && r.State==WorkflowState.Complete);
                    if(plan!=null && history!=null && history.Plan.Steps.All(WorkflowInitiativeStep))
                        DesktopReply("Referencia local verificada: "+DescribeWorkflow(history.Plan)+".",floating);
                    break;
                case InitiativeAction.Day:
                    plan=PersonalAgent.Build("jornada","Organizar la jornada sugerida",Guid.Empty,new string[0],new string[0],workflows);break;
                case InitiativeAction.Diagnose:
                    plan=PersonalAgent.Build("diagnóstico","Diagnosticar el equipo",Guid.Empty,new string[0],new string[0],workflows);break;
                case InitiativeAction.Error:
                    var remedy=EffectiveMemory==2 && toolsRouter.Allowed("vision-local") && HasVisualContext()?FindVisualRemedy(visualContext,"error"):null;
                    if(remedy!=null && item.Key==InitiativePolicy.Key("solución",remedy.Id.ToString("N")))
                    {RoutePersonalAgent("Busca si ya resolvimos este error","busca si ya resolvimos este error",origin,floating);return;}
                    break;
                case InitiativeAction.Review:
                    DesktopReply("Dime si prefieres respuestas breves o detalladas. Puedes revisar los recuerdos en Conocimiento.",floating);return;
                case InitiativeAction.None:
                    DesktopReply("Queda como sugerencia. Puedes decidir cuándo te conviene.",floating);return;
                case InitiativeAction.Pet:
                    if(life.PetRunning){OpenPetLife();DesktopReply("Puedes iniciar la partida desde Bali Life.",floating);return;}
                    break;
            }
            if(plan==null){DesktopReply("El contexto autorizado cambió. Revisa los permisos o los datos del objetivo.",floating);return;}
            ProposeWorkflow(plan,origin,floating);
            AddLine("assistant",lastSpoken,true);RefreshTranscript();
        }

        bool WorkflowInitiativeStep(WorkflowStep step)
        {return step.Tool!=WorkflowTool.Connector && WorkflowAllowed(step);}
    }
}
