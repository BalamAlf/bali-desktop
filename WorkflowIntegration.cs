using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        WorkflowData workflows;
        string workflowFile;
        bool workflowWritable, workflowPaused, workflowSuspended;
        double nextWorkflowTick;
        WorkflowRun workflowCurrent, workflowPending;
        DateTime workflowExpires;
        CancellationTokenSource workflowCancellation;
        TaskCompletionSource<bool> workflowResume;
        string workflowSpeech;
        DateTime workflowSpeechUntil;
        string[] workflowResults=new string[0];
        event Action WorkflowChanged;

        void InitWorkflows()
        {
            workflowFile=Path.Combine(store.Folder,"automatizaciones.json");
            try
            {
                workflows=File.Exists(workflowFile)?LocalJson.Read<WorkflowData>(workflowFile):new WorkflowData();
                if(workflows==null || workflows.History==null || workflows.Routines==null || workflows.Schedules==null)
                    throw new InvalidDataException();
                workflows.Level=Math.Max(0,Math.Min(3,workflows.Level));
                workflows.MaxSteps=Math.Max(1,Math.Min(20,workflows.MaxSteps));
                workflows.MaxSeconds=Math.Max(5,Math.Min(300,workflows.MaxSeconds));
                workflows.Retries=Math.Max(0,Math.Min(2,workflows.Retries));
                workflowWritable=true;
                if(Workflows.Recover(workflows)>0)SaveWorkflows();
            }
            catch(Exception)
            {workflows=new WorkflowData();workflowWritable=false;store.Log("Automatizaciones: historial no disponible.");}
        }
        void SaveWorkflows()
        {
            if(!workflowWritable)throw new IOException("Historial no disponible.");
            try{LocalJson.Write(workflowFile,workflows);}
            catch(Exception){workflowWritable=false;throw;}
            if(WorkflowChanged!=null)WorkflowChanged();
        }
        bool WorkflowAllowed(WorkflowStep step,bool legacy=false)
        {
            if(!workflowWritable || workflows.Level==0 && !legacy || !toolsRouter.Allowed("rutina") || !toolsRouter.Allowed(step.Permission))return false;
            switch(step.Tool)
            {
                case WorkflowTool.Open:return desktopApps.Any(a=>a.Id==step.Target && CanUseDesktopApp(a));
                case WorkflowTool.Folder:return desktopConfig.Folders.Contains(step.Target,StringComparer.OrdinalIgnoreCase) && DesktopPaths.Local(step.Target) && Directory.Exists(step.Target);
                case WorkflowTool.Connector:
                    var grant=GetConnectorGrant(step.Target);
                    return ConnectorAllowed(step.Target) && grant.Scope==step.ConnectorScope &&
                        (step.ConnectorGeneration==null || grant.Generation==step.ConnectorGeneration);
                case WorkflowTool.Project:case WorkflowTool.ProjectPending:
                    return EffectiveMemory==2 && !privateMemorySession && personal.Data.Projects.Any(p=>!p.Archived && p.Id.ToString("N")==step.Target);
                case WorkflowTool.PreviousError:return EffectiveMemory==2 && !privateMemorySession && visualSettings.Enabled && HasVisualContext();
                case WorkflowTool.Document:return reading!=null && reading.Parts.Count>0;
                default:return true;
            }
        }
        string WorkflowApp(string name)
        {
            var apps=DesktopCatalog.Match(VisibleDesktopApps().Where(CanUseDesktopApp),name);
            return apps.Length==1 && DesktopCatalog.Exact(apps[0],name)?apps[0].Id:null;
        }
        string WorkflowFolder(string name)
        {
            var paths=desktopConfig.Folders.Where(p=>DesktopCatalog.Normalize(Path.GetFileName(p.TrimEnd('\\')))==name).ToArray();
            return paths.Length==1?paths[0]:null;
        }
        WorkflowRoutine WorkflowNamed(string name)
        {
            var label=Workflows.Normalize(name);
            return workflows.Routines.FirstOrDefault(r=>Workflows.Normalize(r.Name)==label || !String.IsNullOrWhiteSpace(r.Alias) && Workflows.Normalize(r.Alias)==label);
        }
        WorkflowPlan ExistingWorkflow(string name)
        {
            return PlanFromLegacy(desktopConfig.Routines.FirstOrDefault(r=>Workflows.Normalize(r.Name)==Workflows.Normalize(name)));
        }
        WorkflowPlan PlanFromLegacy(DesktopRoutine routine)
        {
            if(routine==null || routine.Steps.Count==0)return null;
            var plan=new WorkflowPlan{Objective=routine.Name,Intent=routine.Name};
            foreach(var step in routine.Steps)
            {
                if(!Enum.IsDefined(typeof(DesktopStepKind),step.Kind))return null;
                plan.Steps.Add(new WorkflowStep{Tool=new[]{WorkflowTool.Open,WorkflowTool.Folder,WorkflowTool.Agenda,WorkflowTool.Focus}[(int)step.Kind],
                    Target=step.Target});
            }
            return plan;
        }
        string WorkflowAppName(string id)
        {
            var app=desktopApps.FirstOrDefault(a=>a.Id==id);
            return app==null?"sin identificar":app.Name;
        }
        string DescribeWorkflow(WorkflowPlan plan)
        {
            return String.Join(", ",plan.Steps.Select(s=>s.Label+(s.Tool==WorkflowTool.Open?" "+WorkflowAppName(s.Target):
                s.Tool==WorkflowTool.Folder?" "+Path.GetFileName(s.Target.TrimEnd('\\')):s.Tool==WorkflowTool.Wait?" "+s.Seconds+" segundos":
                s.Tool==WorkflowTool.Connector?" ("+DescribeConnectorStep(s)+")":"")));
        }
        string DescribeConnectorStep(WorkflowStep step)
        {
            IConnectorProvider provider;
            if(!connectorRegistry.TryGetValue(step.Target,out provider))return "conexión no disponible";
            var scope=provider.Manifest.Local?"carpetas autorizadas":step.ConnectorScope;
            return provider.Manifest.Name+" · "+scope+(String.IsNullOrEmpty(step.ConnectorOperation)?"":" · "+step.ConnectorOperation);
        }
        // Confirmation is scoped to this exact plan snapshot and to its originating channel.
        bool WorkflowAwaitsAnswer(string origin="voz")
        {return workflowPending!=null && workflowPending.Origin==origin && DateTime.UtcNow<workflowExpires;}
        void CloseWorkflowApproval(string origin=null)
        {
            if(workflowPending==null || origin!=null && workflowPending.Origin!=origin)return;
            var run=workflowPending;workflowPending=null;
            ClearAgentSource(run.Id);
            run.State=WorkflowState.Cancelled;run.Ended=DateTime.UtcNow;TrySaveWorkflow();
        }
        void TrySaveWorkflow()
        {
            try{SaveWorkflows();}
            catch(IOException){store.Log("Automatizaciones: no se pudo guardar el historial.");}
            catch(UnauthorizedAccessException){store.Log("Automatizaciones: acceso al historial denegado.");}
        }
        WorkflowRun CreateWorkflow(WorkflowPlan plan,string origin)
        {
            var copy=LocalJson.Clone(plan);
            copy.Id=Guid.NewGuid().ToString("N");
            var run=new WorkflowRun{Plan=copy,Origin=origin,State=WorkflowState.Created};
            workflows.History.Add(run);
            if(workflows.History.Count>100)workflows.History.RemoveAt(0);
            return run;
        }
        void ProposeWorkflow(WorkflowPlan plan,string origin,bool floating,bool legacy=false)
        {
            if(workflowPending!=null && workflowPending.Origin!=origin && DateTime.UtcNow<workflowExpires)
            {WorkflowReply("Hay un plan pendiente de autorización en otro canal.",floating);return;}
            if(!workflowWritable){WorkflowReply("El historial de automatizaciones no está disponible.",floating);return;}
            if(workflows.Level==0 && !legacy){WorkflowReply("Activa el nivel Asistido en Automatizaciones para usar planes.",floating);return;}
            if(workflowCurrent!=null || desktopWork!=null || visualWork!=null || computerWork!=null)
            {WorkflowReply("Ya hay una tarea en curso.",floating);return;}
            plan=LocalJson.Clone(plan);
            plan.TimeoutSeconds=Math.Min(plan.TimeoutSeconds,workflows.MaxSeconds);
            string invalid=Workflows.Validate(plan,workflows,step=>legacy?toolsRouter.Allowed(step.Permission):WorkflowAllowed(step));
            if(invalid!=null){WorkflowReply(invalid,floating);return;}
            CloseWorkflowApproval();
            var run=CreateWorkflow(plan,origin);run.LegacyRoutine=legacy;
            run.State=WorkflowState.Planned;
            workflowPending=run;workflowExpires=DateTime.UtcNow.AddSeconds(60);
            run.State=WorkflowState.Approval;
            TrySaveWorkflow();
            if(!workflowWritable){workflowPending=null;WorkflowReply("No pude preparar la autorización.",floating);return;}
            WorkflowReply(plan.Goal==null?"Plan de "+plan.Intent+". Voy a "+DescribeWorkflow(plan)+". ¿Comienzo? Di sí o no.":
                "Voy a "+DescribeAgent(plan)+" ¿Comienzo? Di sí o no.",floating);
        }
        void WorkflowReply(string message,bool floating)
        {
            lastSpoken=message;SetDialogueStatus(null,message);
            if(floating && floatingActive || !floating && TextVoiceEnabled && !speaking && capture==null && transcription==null)
                Play(SpokenQuestion.ForSpeech(message));
        }
        bool RouteWorkflow(string input,bool floating)
        {
            var text=Workflows.Normalize(input);
            string origin=floating?"voz":TypedOrigin;
            if(RouteAgentControl(input,origin,floating))return true;
            if(text=="cancela todo")
            {
                StopAllWorkflows();CancelConversation();SetDialogueStatus(null,"Detención solicitada.");Play("Detención solicitada.");
                return true;
            }
            if(text=="cancela la tarea" || text=="cancela tarea")
            {
                if(workflowCurrent!=null && workflowCurrent.Plan.Goal!=null && workflowCurrent.Origin!=origin)
                {WorkflowReply("El objetivo pertenece a otro canal. Cancélalo desde su conversación o desde Automatizaciones.",floating);return true;}
                CloseWorkflowApproval();if(workflowCancellation!=null)workflowCancellation.Cancel();WorkflowReply("Cancelación solicitada.",floating);return true;
            }
            if(WorkflowAwaitsAnswer(origin))
            {
                var answer=SpokenQuestion.DesktopAnswer(input);
                if(answer==SpokenReply.Cancel || answer==SpokenReply.No)
                {CloseWorkflowApproval(origin);WorkflowReply("Plan cancelado. Puedes decir de nuevo el objetivo.",floating);return true;}
                if(answer==SpokenReply.Yes && (!floating || lastSpeech!=null && lastSpeech.Rejected==0 &&
                    (lastSpeech.ConfirmedDesktopOpening || lastSpeech.Confidence.HasValue && !lastSpeech.NeedsReview && lastSpeech.Confidence.Value>=.72)))
                {
                    var run=workflowPending;workflowPending=null;
                    StartWorkflow(run,"Confirmación explícita",floating);
                    return true;
                }
                var correction=SpokenQuestion.Correction(input);
                if(correction!=input && answer==SpokenReply.Other && !String.IsNullOrWhiteSpace(correction))
                {CloseWorkflowApproval(origin);if(RouteWorkflow(correction,floating))return true;}
                WorkflowReply("Para confirmar este plan, di sí. Para volver a formularlo, di no.",floating);return true;
            }
            if(TrySkillRoute(input,origin,floating))return true;
            if(RoutePersonalAgent(input,text,origin,floating))return true;
            if(text=="que estas haciendo" || text=="cuanto te falta" || text=="que salio mal")
            {
                var run=workflowCurrent??workflows.History.LastOrDefault();
                if(run==null)return false;
                WorkflowReply(Workflows.Status(run.State)+". Pasos revisados: "+run.Cursor+" de "+run.Plan.Steps.Count+"."+
                    (text=="que salio mal"?" "+String.Join(" ",run.Results.Where(r=>r.State!=WorkflowState.Complete).Select(r=>r.Note).Distinct()):""),floating);
                return true;
            }
            if(text=="pausa la tarea" || text=="pausa tarea")
            {WorkflowReply((workflowCurrent==null || workflowCurrent.Plan.Goal==null || workflowCurrent.Origin==origin) && PauseWorkflow()?
                "Pausa solicitada. El paso en curso puede terminar.":"No hay una tarea que pausar en esta conversación.",floating);return true;}
            if(text=="continua" || text=="continua la tarea" || text=="continua con lo que estabas haciendo")
            {
                if((workflowCurrent==null || workflowCurrent.Plan.Goal==null || workflowCurrent.Origin==origin) && ResumeWorkflow())
                {WorkflowReply("Tarea reanudada.",floating);return true;}
                var interrupted=workflows.History.LastOrDefault(r=>r.Plan.Goal==null && r.State==WorkflowState.Interrupted && r.Plan.ReadOnly && r.Approval!=null);
                if(interrupted!=null){ProposeWorkflow(interrupted.Plan,origin,floating);return true;}
                if(text=="continua" && workflowCurrent==null)return false;
                WorkflowReply("No hay una tarea pausada. Las acciones interrumpidas requieren un plan nuevo.",floating);return true;
            }
            if(text=="cuales" && workflowResults.Length>0 && workflows.History.Count>0 &&
                DateTime.UtcNow-workflows.History.Last().Ended<TimeSpan.FromMinutes(3))
            {WorkflowReply(String.Join(" ",workflowResults),floating);return true;}
            if(text=="que rutinas conoces")
            {
                WorkflowReply("Rutinas: "+String.Join(", ",new[]{"Diagnóstico del equipo","Inicio del día","Finalizar jornada"}
                    .Concat(workflows.Routines.Where(r=>!r.Disabled).Select(r=>r.Name)).Concat(desktopConfig.Routines.Select(r=>r.Name)).Distinct()),floating);
                return true;
            }
            if(text=="guarda esto como una rutina")return SaveLastRoutineByVoice(origin,floating);
            if(TrySpokenWorkflowSchedule(text,origin,floating))return true;
            WorkflowPlan plan=null;
            string error=null;
            var match=Regex.Match(text,@"^(?:ejecuta|inicia|repite) (?:la )?rutina (.+)$");
            var chosen=match.Success?WorkflowNamed(match.Groups[1].Value):null;
            if(chosen!=null)
            {
                if(chosen.Disabled){WorkflowReply("La rutina está desactivada.",floating);return true;}
                plan=LocalJson.Clone(chosen.Plan);ResetRoutineGoal(plan);
            }
            else if(text=="prepara mi entorno de trabajo" || text=="prepara mi rutina de programacion")
            {var development=WorkflowNamed("desarrollo");plan=development==null?ExistingWorkflow("desarrollo"):development.Disabled?null:development.Plan;}
            else if(text=="repite lo que hicimos ayer")
            {var prior=workflows.History.LastOrDefault(r=>r.Plan.Goal==null && r.State==WorkflowState.Complete && r.Ended.ToLocalTime().Date==DateTime.Today.AddDays(-1));if(prior!=null)plan=prior.Plan;}
            else if(text=="prepara una revision de releases")
            {
                var connected=ConnectedStep("github","releases");
                if(connected==null)error="Autoriza un repositorio en GitHub antes de preparar la rutina.";
                else{plan=Workflows.Make("Revisión de releases");plan.Steps.Add(connected);}
            }
            else if(text=="prepara mi resumen del dia")
            {
                plan=Workflows.Make("Resumen del día",WorkflowTool.Agenda,WorkflowTool.Pending);
                foreach(var id in new[]{"graph","graph-mail"}){
                    var permission=GetConnectorGrant(id);
                    if(permission!=null && permission.IncludeInBriefing && new CredentialVault(store.Folder,id).Exists){
                        var connected=ConnectedStep(id,permission.Scope=="correo"?"no leidos":"hoy");
                        if(connected!=null)plan.Steps.Add(connected);
                    }
                }
            }
            else if(match.Success && workflows.Level>0)
                plan=ExistingWorkflow(match.Groups[1].Value)??Workflows.Plan(match.Groups[1].Value,WorkflowApp,WorkflowFolder,out error);
            else plan=Workflows.Plan(input,WorkflowApp,WorkflowFolder,out error);
            if(plan==null && error==null)
            {
                if(text=="prepara mi entorno de trabajo" || text=="prepara mi rutina de programacion")
                    error="Configura una rutina llamada Desarrollo en Sistema con tu editor y carpeta autorizados.";
                if(text=="repite lo que hicimos ayer")error="No hay un plan verificado de ayer.";
                if(error==null)return false;
            }
            if(error!=null){WorkflowReply(error,floating);return true;}
            if(chosen!=null && workflows.Level>=2 && Workflows.Authorized(chosen) && (!floating || !sttNeedsReview))
                StartApprovedWorkflow(chosen,origin,"Rutina aprobada",floating);
            else ProposeWorkflow(plan,origin,floating);
            return true;
        }
        bool SaveLastRoutineByVoice(string origin,bool floating)
        {
            var run=LearnableWorkflow();
            if(run==null){WorkflowReply("Todavía no hay un plan verificado para guardar.",floating);return true;}
            string name=run.Plan.Intent;
            if(WorkflowNamed(name)!=null)
            {WorkflowReply("Ya existe una rutina con ese nombre. Puedes administrar sus pasos en Automatizaciones.",floating);return true;}
            WorkflowReply(AskDesktop("rutina","¿Guardo esta secuencia como "+name+"? "+DescribeWorkflow(run.Plan)+".",origin,
                t=>Dispatcher.Invoke(()=>{t.ThrowIfCancellationRequested();return SaveWorkflowRoutine(name,null,run.Plan);})),floating);
            return true;
        }
        bool TrySpokenWorkflowSchedule(string text,string origin,bool floating)
        {
            var match=Regex.Match(text,@"^(?:todos los|cada) (lunes|martes|miercoles|jueves|viernes|sabados?|domingos?) revisan? (?:el )?espacio disponible(?: a las ([0-9]{1,2}))?$");
            if(!match.Success)return false;
            var routine=WorkflowNamed("espacio disponible");
            int hour=9;
            if(match.Groups[2].Success && (!Int32.TryParse(match.Groups[2].Value,out hour) || hour>23))
            {WorkflowReply("Indica una hora local entre cero y veintitrés.",floating);return true;}
            if(workflows.Level<2 || !Workflows.Authorized(routine) || routine.Plan.Steps.Count!=1 || routine.Plan.Steps[0].Tool!=WorkflowTool.Disk)
            {WorkflowReply("Primero guarda y autoriza la plantilla Espacio disponible en Automatizaciones.",floating);return true;}
            string day=Regex.Replace(match.Groups[1].Value,@"^(domingo|sabado)s$","$1");
            int weekday=Array.IndexOf(new[]{"domingo","lunes","martes","miercoles","jueves","viernes","sabado"},day);
            if(weekday<0){WorkflowReply("No identifiqué el día.",floating);return true;}
            var next=DateTime.Today.AddHours(hour);
            while(next<=DateTime.Now || (int)next.DayOfWeek!=weekday)next=next.AddDays(1);
            var grant=routine.Grant;
            WorkflowReply(AskDesktop("rutina","¿Reviso el espacio disponible cada "+match.Groups[1].Value+" a las "+hour+" horas?",origin,
                t=>Dispatcher.Invoke(()=>
                {
                    t.ThrowIfCancellationRequested();
                    if(routine.Grant!=grant)return "La autorización cambió.";
                    return SaveWorkflowSchedule(routine,next.ToUniversalTime(),1<<weekday,0,0);
                })),floating);
            return true;
        }
        bool PauseWorkflow()
        {
            if(workflowCurrent==null || workflowCancellation==null || workflowCancellation.IsCancellationRequested)return false;
            workflowPaused=true;
            return true;
        }
        bool ResumeWorkflow()
        {
            if(!workflowPaused || workflowCurrent==null)return false;
            workflowPaused=false;
            if(workflowResume!=null)workflowResume.TrySetResult(true);
            return true;
        }
        void StopAllWorkflows()
        {
            CloseWorkflowApproval();
            if(workflowCancellation!=null)workflowCancellation.Cancel();
            if(workflows.Schedules.Any(s=>!s.Paused))
            {
                foreach(var schedule in workflows.Schedules)schedule.Paused=true;
                TrySaveWorkflow();
            }
        }
        void WorkflowPowerChanged(object sender,Microsoft.Win32.PowerModeChangedEventArgs e)
        {
            if(e.Mode!=Microsoft.Win32.PowerModes.Suspend)return;
            Dispatcher.BeginInvoke(new Action(()=>
            {
                CloseWorkflowApproval();
                if(workflowCancellation==null)return;
                workflowSuspended=true;
                workflowCancellation.Cancel();
            }),System.Windows.Threading.DispatcherPriority.Send);
        }
        async Task WorkflowGate(CancellationToken token)
        {
            if(workflowCurrent!=null && workflowCurrent.Plan.Goal!=null &&
                workflowCurrent.Plan.Goal.PauseAfter>0 && workflowCurrent.Cursor>=workflowCurrent.Plan.Goal.PauseAfter)
            {workflowCurrent.Plan.Goal.PauseAfter=0;workflowPaused=true;}
            if(!workflowPaused)return;
            workflowCurrent.State=WorkflowState.Paused;SaveWorkflows();
            var resume=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            workflowResume=resume;
            using(token.Register(()=>resume.TrySetCanceled()))await resume.Task;
        }
        void StartApprovedWorkflow(WorkflowRoutine routine,string origin,string approval,bool floating)
        {
            if(!workflowWritable || workflowCurrent!=null || workflowPending!=null || workflows.Level<2 || !Workflows.Authorized(routine) ||
                routine.Plan.Steps.Any(s=>s.Tool==WorkflowTool.Connector))
            {if(origin!="programada")WorkflowReply("Hay otra tarea en curso o el historial no está disponible.",floating);return;}
            var run=CreateWorkflow(routine.Plan,origin);
            run.Routine=routine.Name;run.Grant=routine.Grant;
            StartWorkflow(run,approval,floating);
        }
        async void StartWorkflow(WorkflowRun run,string approval,bool floating,Action<string> callback=null)
        {
            run.Plan.TimeoutSeconds=Math.Min(run.Plan.TimeoutSeconds,workflows.MaxSeconds);
            string invalid=Workflows.Validate(run.Plan,workflows,step=>run.LegacyRoutine?toolsRouter.Allowed(step.Permission):WorkflowAllowed(step));
            if(invalid!=null)
            {
                ClearAgentSource(run.Id);
                run.State=WorkflowState.Blocked;run.Ended=DateTime.UtcNow;run.Recovery=invalid;TrySaveWorkflow();
                if(callback!=null)callback(invalid);else if(run.Origin!="programada")WorkflowReply(invalid,floating);
                return;
            }
            if(workflowCurrent!=null || desktopWork!=null || computerWork!=null || visualWork!=null ||
                workflows.History.Any(r=>r!=run && r.Approval!=null && r.Started!=default(DateTime) &&
                    DateTime.UtcNow-r.Started<TimeSpan.FromSeconds(6) && r.Plan.Signature==run.Plan.Signature))
            {
                ClearAgentSource(run.Id);
                run.State=WorkflowState.Blocked;run.Ended=DateTime.UtcNow;run.Recovery="Otra acción en curso o solicitud duplicada.";
                TrySaveWorkflow();if(run.Origin!="programada")WorkflowReply(run.Recovery,floating);return;
            }
            var cancel=new CancellationTokenSource();
            workflowCurrent=run;workflowCancellation=cancel;
            var owner=routedTurn??dialogue.Find(run.Origin);if(owner!=null){owner.Own(cancel,"Automatización");owner.Phase=DialoguePhase.Executing;}
            run.Approval=approval;run.Started=DateTime.UtcNow;run.State=WorkflowState.Running;
            if(run.Plan.Goal!=null)run.Plan.Goal.Executions++;
            workflowResults=new string[0];workflowSpeech=null;
            string summary;
            if(floating){EndFloating();Play("Tarea iniciada.");}
            try
            {
                SaveWorkflows();
                workflowResults=await Workflows.Execute(run,run.Plan.Goal==null?workflows.Retries:Math.Min(workflows.Retries,run.Plan.Goal.RetryLimit),step=>
                {
                    if(!SkillStillActive(run.Plan) || !WorkflowAllowed(step,run.LegacyRoutine))return false;
                    if(run.Routine==null)return true;
                    var routine=WorkflowNamed(run.Routine);
                    return workflows.Level>=2 && Workflows.Authorized(routine) && routine.Grant==run.Grant;
                },RunWorkflowStep,WorkflowGate,()=>
                {
                    SaveWorkflows();
                    if(run.Plan.Goal!=null && run.Origin!="programada" && run.Cursor<run.Plan.Steps.Count)
                        SetDialogueStatus(null,"Objetivo de "+run.Plan.Goal.Kind+" · "+run.Results.Count(x=>x.State==WorkflowState.Complete)+
                            " verificados · "+(run.State==WorkflowState.Paused?"pausado":run.Plan.Steps[run.Cursor].Label));
                },cancel.Token);
                if(workflowSuspended)
                {
                    run.State=WorkflowState.Interrupted;
                    run.Recovery="Windows suspendió la sesión. Revisa el resultado antes de continuar.";
                    SaveWorkflows();
                }
                if(run.Plan.Goal!=null && run.State==WorkflowState.Complete && !String.IsNullOrWhiteSpace(run.Plan.Goal.Blockers))
                {run.State=WorkflowState.Partial;TrySaveWorkflow();}
                summary=Workflows.Status(run.State)+". "+String.Join(" ",workflowResults);
                if(run.Plan.Goal!=null && run.Plan.Goal.Kind=="diagnóstico" && run.State!=WorkflowState.Cancelled)
                    summary+=" Estas mediciones son una muestra. Si la lentitud vuelve, repite el diagnóstico mientras ocurre y compara CPU, RAM y espacio en disco.";
                if(run.Plan.Goal!=null)summary+=" "+PersonalAgent.Reflect(run);
                if(run.State==WorkflowState.Complete && run.Plan.Intent=="Finalizar jornada")
                    summary+=" Si quieres cerrar una aplicación, indícala por nombre.";
            }
            catch(Exception)
            {
                run.State=WorkflowState.Interrupted;run.Ended=DateTime.UtcNow;
                summary="Tarea interrumpida. No pude guardar o verificar el siguiente paso.";
                store.Log("Automatizaciones: ejecución interrumpida.");
            }
            finally
            {
                ClearAgentSource(run.Id);
                if(owner!=null){owner.Release(cancel);if(owner.Phase!=DialoguePhase.Cancelled)owner.Phase=DialoguePhase.Complete;}
                workflowCurrent=null;workflowCancellation=null;workflowResume=null;workflowPaused=false;workflowSuspended=false;cancel.Dispose();
                if(WorkflowChanged!=null)WorkflowChanged();
            }
            if(callback!=null)callback(summary);
            if(run.Origin=="chat" || run.Origin=="texto" || floating){AddLine("assistant",summary,true);RefreshTranscript();}
            lastSpoken=summary;SetDialogueStatus(null,summary);
            if(!closing && (floating || run.Origin=="programada" && settings.Mode!=Mode.Descanso && settings.Mode!=Mode.Concentrado && settings.Voice))
            {
                var details=" Puedes preguntar cuáles para escuchar los detalles.";
                workflowSpeech=summary.Length<=240?summary:Workflows.Status(run.State)+". "+run.Results.Count(r=>r.State==WorkflowState.Complete)+
                    " pasos verificados."+details;
                workflowSpeechUntil=DateTime.UtcNow.AddSeconds(25);
            }
        }
        async Task<WorkflowOutcome> RunWorkflowStep(WorkflowStep step,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            switch(step.Tool)
            {
                case WorkflowTool.Wait:
                    await Task.Delay(TimeSpan.FromSeconds(step.Seconds),token);return WorkflowOutcome.Ok("Espera completada.");
                case WorkflowTool.Focus:case WorkflowTool.Rest:
                    var mode=step.Tool==WorkflowTool.Focus?Mode.Concentrado:Mode.Descanso;
                    ChangeMode(mode);
                    return settings.Mode==mode?WorkflowOutcome.Ok("Modo "+mode+" activado."):WorkflowOutcome.Stop("No se verificó el modo.");
                case WorkflowTool.Agenda:case WorkflowTool.Pending:
                    if(step.Tool==WorkflowTool.Pending && workflowCurrent!=null && workflowCurrent.Plan.Goal!=null && workflowCurrent.Plan.Goal.Kind=="jornada")
                    {
                        var top=personal.Data.Items.Where(x=>x.State=="Activo" && x.Kind=="Pendiente")
                            .OrderByDescending(x=>x.Date.HasValue && x.Date<=DateTime.Now).ThenBy(x=>x.Priority)
                            .ThenBy(x=>x.Date??DateTime.MaxValue).Take(3).Select(x=>x.Text).ToArray();
                        return WorkflowOutcome.Ok(top.Length==0?"No hay pendientes activos.":"Orden sugerido por vencimiento y prioridad: "+String.Join(", ",top)+".");
                    }
                    var result=toolsRouter.Execute(new ToolRequest{Id="agenda",Kind=step.Tool==WorkflowTool.Agenda?"Hoy":"Pendiente",
                        Date=DateTime.Today},"panel",DateTime.Now);
                    return result.Ok?WorkflowOutcome.Ok(result.Message):WorkflowOutcome.Stop(result.Message);
                case WorkflowTool.Overdue:
                    return WorkflowOutcome.Ok("Pendientes vencidos: "+personal.Data.Items.Count(x=>x.State=="Activo" && x.Kind=="Pendiente" && x.Date<DateTime.Today)+".");
                case WorkflowTool.Connector:
                    var connected=await ReadConnector(step.Target,step.ConnectorOperation??"","panel",token);
                    return connected.Success?WorkflowOutcome.Ok(connected.Display):WorkflowOutcome.Stop(connected.Text);
                case WorkflowTool.Project:case WorkflowTool.ProjectPending:case WorkflowTool.PreviousError:case WorkflowTool.Document:case WorkflowTool.Uptime:
                    return ObserveAgentStep(step);
                case WorkflowTool.Open:
                    var app=desktopApps.First(a=>a.Id==step.Target);
                    var permission=Permission(app);
                    var launch=await Task.Run(()=>
                    {
                        token.ThrowIfCancellationRequested();bool started;
                        string message=DesktopCatalog.Launch(app,permission,out started);
                        return started?WorkflowOutcome.Ok(message):WorkflowOutcome.Stop(message);
                    },token);
                    if(!launch.Verified || workflowCurrent==null || workflowCurrent.Plan.Goal==null)return launch;
                    for(int i=0;i<8;i++)
                    {
                        token.ThrowIfCancellationRequested();
                        bool observed=await Task.Run(()=>DesktopCatalog.Running(app).Length>0,token);
                        if(observed)return WorkflowOutcome.Ok("Ventana verificada para "+app.Name+".");
                        await Task.Delay(250,token);
                    }
                    return new WorkflowOutcome{Message="Windows aceptó abrir "+app.Name+", pero no verifiqué una ventana de ese destino."};
                case WorkflowTool.Folder:
                    return await WorkflowExplorer.Open(step.Target,token);
                case WorkflowTool.Apps:
                    var apps=VisibleDesktopApps().Where(a=>Permission(a)==null || !Permission(a).Excluded).ToArray();
                    return await Task.Run(()=>WorkflowOutcome.Ok(SummarizeApps(apps.Where(a=>DesktopCatalog.Running(a).Length>0).ToArray(),true)),token);
                case WorkflowTool.Temp:
                    return await Task.Run(()=>
                    {
                        var plan=DesktopMaintenance.Analyze(DesktopMaintenance.UserRoot(),DateTime.UtcNow,token);
                        return WorkflowOutcome.Ok("Temporales analizados: "+plan.Files.Length+" candidatos, "+DesktopMetrics.Size(plan.Bytes)+".");
                    },token);
                default:
                    return await Task.Run(()=>
                    {
                        string metric=step.Tool==WorkflowTool.Cpu?"cpu":step.Tool==WorkflowTool.Ram?"ram":step.Tool==WorkflowTool.Disk?"disco":"procesos-ram";
                        var message=DesktopMetrics.Read(metric,token);
                        return String.IsNullOrWhiteSpace(message) || message.StartsWith("No pude",StringComparison.Ordinal) || message.StartsWith("CPU total sin dato",StringComparison.Ordinal)?
                            new WorkflowOutcome{Message=String.IsNullOrWhiteSpace(message)?"Windows no devolvió mediciones.":message}:WorkflowOutcome.Ok(message);
                    },token);
            }
        }
        void WorkflowTick(double now)
        {
            if(workflowSpeech!=null && DateTime.UtcNow>=workflowSpeechUntil)workflowSpeech=null;
            if(workflowSpeech!=null && !ProactiveBusy && visualWork==null && computerWork==null)
            {
                var message=workflowSpeech;workflowSpeech=null;Play(SpokenQuestion.ForSpeech(message));
            }
            if(now<nextWorkflowTick)return;
            nextWorkflowTick=now+2;
            if(workflowPending!=null && !WorkflowAwaitsAnswer(workflowPending.Origin))CloseWorkflowApproval();
            if(!workflowWritable || workflowCurrent!=null || workflowPending!=null || ProactiveBusy || visualWork!=null || computerWork!=null)return;
            if(workflows.Schedules.Count==0)return;
            var utc=DateTime.UtcNow;
            var due=workflows.Schedules.Where(s=>!s.Paused && s.Next<=utc).OrderBy(s=>s.Next).FirstOrDefault();
            if(due==null)return;
            var scheduledAt=due.Next;
            due.Advance(utc);
            var routine=WorkflowNamed(due.Name);
            if(routine==null){due.Paused=true;TrySaveWorkflow();return;}
            bool authorized=Workflows.CanSchedule(workflows,routine,due) && settings.Mode!=Mode.Descanso && settings.Mode!=Mode.Concentrado;
            if(utc-scheduledAt>TimeSpan.FromMinutes(3) || !authorized)
            {
                var run=CreateWorkflow(routine.Plan,"programada");
                run.State=WorkflowState.Skipped;run.Ended=utc;
                run.Recovery=authorized?"Bali no estaba disponible a la hora prevista.":"Nivel, modo o autorización no compatible.";
                TrySaveWorkflow();return;
            }
            TrySaveWorkflow(); // Persist the consumed occurrence before any action.
            if(!workflowWritable)return;
            if(due.LowDiskGiB>0)
            {
                try
                {
                    if(new DriveInfo(Path.GetPathRoot(DesktopMaintenance.UserRoot())).AvailableFreeSpace>=due.LowDiskGiB*1073741824L)return;
                }
                catch(IOException){return;}
                catch(UnauthorizedAccessException){return;}
            }
            StartApprovedWorkflow(routine,"programada","Programación aprobada",false);
        }
    }
}
