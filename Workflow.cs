using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace BaliDesktop
{
    [DataContract] enum WorkflowTool
    {
        [EnumMember] Agenda, [EnumMember] Pending, [EnumMember] Overdue, [EnumMember] Cpu, [EnumMember] Ram,
        [EnumMember] Disk, [EnumMember] Processes, [EnumMember] Temp, [EnumMember] Apps,
        [EnumMember] Open, [EnumMember] Folder, [EnumMember] Focus, [EnumMember] Rest, [EnumMember] Wait, [EnumMember] Connector,
        [EnumMember] Project, [EnumMember] ProjectPending, [EnumMember] PreviousError, [EnumMember] Document, [EnumMember] Uptime
    }
    [DataContract] enum WorkflowState
    {
        [EnumMember] Created, [EnumMember] Planned, [EnumMember] Approval, [EnumMember] Running, [EnumMember] Waiting,
        [EnumMember] Paused, [EnumMember] Blocked, [EnumMember] Complete, [EnumMember] Partial, [EnumMember] Failed,
        [EnumMember] Cancelled, [EnumMember] Interrupted, [EnumMember] Skipped
    }
    [DataContract] sealed class WorkflowStep
    {
        [DataMember] public WorkflowTool Tool;
        [DataMember] public string Target, ConnectorScope;
        [DataMember(EmitDefaultValue=false)] public string ConnectorOperation, ConnectorGeneration;
        [DataMember] public int Seconds;
        [DataMember] public int After = -1;
        public int ExecutionSeconds {get{return Tool==WorkflowTool.Wait?Seconds+2:Tool==WorkflowTool.Temp?20:12;}}
        public string Verification {get{return Changes?"Poscondición observada en Windows":"Resultado de lectura disponible";}}
        public bool Changes {get{return Tool==WorkflowTool.Open || Tool==WorkflowTool.Folder || Tool==WorkflowTool.Focus || Tool==WorkflowTool.Rest;}}
        public string Permission
        {
            get
            {
                switch(Tool)
                {
                    case WorkflowTool.Agenda:case WorkflowTool.Pending:case WorkflowTool.Overdue:return "agenda";
                    case WorkflowTool.Open:case WorkflowTool.Folder:return "abrir-catalogo";
                    case WorkflowTool.Apps:return "catalogo";
                    case WorkflowTool.Temp:return "analizar-temporales";
                    case WorkflowTool.Connector:return "conexion-"+Target;
                    case WorkflowTool.Project:case WorkflowTool.ProjectPending:return "agenda";
                    case WorkflowTool.PreviousError:return "vision-local";
                    case WorkflowTool.Document:return "documentos";
                    case WorkflowTool.Focus:case WorkflowTool.Rest:case WorkflowTool.Wait:return "rutina";
                    default:return "sistema";
                }
            }
        }
        public string Label
        {
            get{return new[]{"consultar agenda","consultar pendientes","contar pendientes vencidos","medir CPU","medir RAM","consultar espacio disponible",
                "consultar procesos con mayor uso de RAM","analizar temporales","consultar aplicaciones abiertas","abrir aplicación","abrir carpeta",
                "activar modo Concentrado","activar modo Descanso","esperar","consultar conexión autorizada",
                "recuperar proyecto y decisiones","consultar pendientes del proyecto","relacionar el error observado con recuerdos",
                "buscar en el documento seleccionado","consultar tiempo de actividad"}[(int)Tool];}
        }
    }
    [DataContract] sealed class WorkflowPlan
    {
        [DataMember] public string Id=Guid.NewGuid().ToString("N"), Objective, Intent;
        [DataMember] public List<WorkflowStep> Steps=new List<WorkflowStep>();
        [DataMember] public int TimeoutSeconds=90;
        [DataMember(EmitDefaultValue=false)] public string SkillId, SkillVersion, SkillStamp;
        [DataMember(EmitDefaultValue=false)] public AgentGoal Goal;
        public bool ReadOnly {get{return Steps.All(s=>!s.Changes);}}
        public string Signature {get{return String.Join("|",Steps.Select(s=>s.Tool+":"+s.Seconds+":"+s.After+":"+
            (s.Target??"").ToUpperInvariant()+(s.ConnectorScope==null?"":":"+s.ConnectorScope)+
            (s.ConnectorGeneration==null?"":":"+s.ConnectorGeneration+":"+s.ConnectorOperation)))+(SkillId==null?"":":"+SkillId+":"+SkillVersion+":"+SkillStamp);}}
    }
    [DataContract] sealed class WorkflowRun
    {
        [DataMember] public string Id=Guid.NewGuid().ToString("N"), Origin, Approval, Recovery, Routine, Grant;
        [DataMember] public bool LegacyRoutine;
        [DataMember] public WorkflowPlan Plan;
        [DataMember] public WorkflowState State;
        [DataMember] public DateTime Created=DateTime.UtcNow, Started, Ended;
        [DataMember] public int Cursor;
        [DataMember] public List<WorkflowStepResult> Results=new List<WorkflowStepResult>();
        public override string ToString(){return Created.ToLocalTime().ToString("g")+" · "+Workflows.Status(State)+" · "+Plan.Intent;}
    }
    [DataContract] sealed class WorkflowStepResult
    {
        [DataMember] public int Index, Attempts;
        [DataMember] public WorkflowState State;
        [DataMember] public string Note;
        [DataMember] public long Milliseconds;
    }
    sealed class WorkflowOutcome
    {
        public bool Verified, Blocked;
        public string Message;
        public static WorkflowOutcome Ok(string message){return new WorkflowOutcome{Verified=true,Message=message};}
        public static WorkflowOutcome Stop(string message){return new WorkflowOutcome{Blocked=true,Message=message};}
    }
    [DataContract] sealed class WorkflowRoutine
    {
        [DataMember] public string Name, Alias, Grant;
        [DataMember] public WorkflowPlan Plan;
        [DataMember] public bool Disabled;
        public override string ToString(){return Name+(Disabled?" (desactivada)":"");}
    }
    [DataContract] sealed class WorkflowSchedule
    {
        [DataMember] public string Name, Grant;
        [DataMember] public DateTime Next;
        [DataMember] public int Days, IntervalMinutes, LowDiskGiB;
        [DataMember] public bool Paused;
        public override string ToString(){return Name+" · "+(Paused?"pausada":Next.ToLocalTime().ToString("g"));}
        public void Advance(DateTime now)
        {
            if(IntervalMinutes>0)
            {
                long count=Math.Max(1,(now.Ticks-Next.Ticks)/TimeSpan.FromMinutes(IntervalMinutes).Ticks+1);
                Next=Next.AddMinutes(count*IntervalMinutes);return;
            }
            if(Days==0){Paused=true;return;}
            var local=now.ToLocalTime().Date+Next.ToLocalTime().TimeOfDay;
            while(local<=now.ToLocalTime() || (Days&(1<<(int)local.DayOfWeek))==0)local=local.AddDays(1);
            if(TimeZoneInfo.Local.IsInvalidTime(local))local=local.AddHours(1);
            Next=local.ToUniversalTime();
        }
    }
    [DataContract] sealed class WorkflowData
    {
        [DataMember] public int Level, MaxSteps=12, MaxSeconds=120, Retries=1;
        [DataMember] public int OnlineDaily=2, OnlineAttempts;
        [DataMember] public string OnlineDay;
        [DataMember] public List<WorkflowRun> History=new List<WorkflowRun>();
        [DataMember] public List<WorkflowRoutine> Routines=new List<WorkflowRoutine>();
        [DataMember] public List<WorkflowSchedule> Schedules=new List<WorkflowSchedule>();
        [OnDeserializing] void Defaults(StreamingContext _){MaxSteps=12;MaxSeconds=120;Retries=1;OnlineDaily=2;}
    }
    static class Workflows
    {
        public static readonly string[] VoicePhrases={"revisa el estado de mi computadora","revisa el estado de mi equipo","prepara mi entorno de trabajo",
            "prepara mi rutina de programación","qué estás haciendo","cuánto te falta","qué salió mal","pausa la tarea","continúa la tarea",
            "continúa con lo que estabas haciendo","cancela la tarea","cancela todo","guarda esto como una rutina","qué rutinas conoces",
            "todos los viernes revisa el espacio disponible","repite lo que hicimos ayer","prepara mi día","finaliza mi jornada","prepara mi resumen del día",
            "organiza mi jornada","prepara mi entorno de desarrollo","revisa por qué mi computadora está lenta","ayúdame a retomar este proyecto",
            "busca si ya resolvimos este error","explícame qué vas a hacer","pausa esta actividad","continúa con el objetivo pendiente",
            "detente después del segundo paso","recuerda este procedimiento","cancela únicamente esa actividad"};

        public static string Normalize(string text)
        {return Regex.Replace(DesktopCatalog.Normalize(text??""),@"^(?:oye )?bali\s+","");}
        public static string Status(WorkflowState state)
        {return new[]{"Creada","Planificada","Pendiente de autorización","En ejecución","En espera","Pausada","Bloqueada","Completada","Completada parcialmente","Fallida","Cancelada","Interrumpida","Omitida"}[(int)state];}
        public static bool Active(WorkflowState state)
        {return state<=WorkflowState.Paused;}
        public static string Validate(WorkflowPlan plan,WorkflowData options,Func<WorkflowStep,bool> allowed)
        {
            if(plan==null || plan.Steps==null || plan.Steps.Count<1 || plan.Steps.Count>Math.Min(20,options.MaxSteps) ||
                plan.TimeoutSeconds<5 || plan.TimeoutSeconds>options.MaxSeconds)return "El plan supera los límites o no contiene pasos.";
            if(plan.Goal!=null && (plan.Goal.Id==Guid.Empty || plan.Goal.StepLimit<plan.Steps.Count ||
                plan.Goal.RetryLimit<0 || plan.Goal.RetryLimit>1 || plan.Goal.Seconds<plan.TimeoutSeconds || plan.Goal.OnlineRequests>1))
                return "El objetivo supera su presupuesto.";
            var unique=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<plan.Steps.Count;i++)
            {
                var step=plan.Steps[i];
                if(step==null || !Enum.IsDefined(typeof(WorkflowTool),step.Tool) || step.After< -1 || step.After>=i)
                    return "El plan contiene una herramienta o dependencia inválida.";
                bool target=step.Tool==WorkflowTool.Open || step.Tool==WorkflowTool.Folder || step.Tool==WorkflowTool.Connector ||
                    step.Tool==WorkflowTool.Project || step.Tool==WorkflowTool.ProjectPending || step.Tool==WorkflowTool.Document;
                if(target && (String.IsNullOrWhiteSpace(step.Target) || step.Target.Length>1024) ||
                    !target && step.Target!=null || (step.Tool==WorkflowTool.Wait?(step.Seconds<1 || step.Seconds>20):step.Seconds!=0))
                    return "El plan contiene parámetros inválidos.";
                if(step.Tool==WorkflowTool.Connector && !ValidConnectorStep(step) ||
                    step.Tool!=WorkflowTool.Connector && (step.ConnectorScope!=null || step.ConnectorOperation!=null || step.ConnectorGeneration!=null))
                    return "La conexión no está habilitada en planes.";
                if(!PersonalAgent.ValidStep(plan.Goal,step))return "Paso de objetivo o argumento inválido.";
                if(step.Changes && !unique.Add(step.Tool+"|"+step.Target))
                    return "El plan contiene operaciones repetidas.";
                if(!allowed(step))return "Falta un permiso vigente para "+step.Label+".";
            }
            return null;
        }
        static bool ValidConnectorStep(WorkflowStep step)
        {
            if(String.IsNullOrWhiteSpace(step.ConnectorScope) || step.ConnectorScope.Length>2048)return false;
            if(step.ConnectorGeneration==null)return step.Target=="graph" && step.ConnectorOperation==null &&
                (step.ConnectorScope=="correo" || step.ConnectorScope=="calendario");
            if(step.ConnectorOperation==null || step.ConnectorOperation.Length>120 || step.ConnectorOperation.Any(Char.IsControl) ||
                MemoryBook.LooksSensitive(step.ConnectorOperation))return false;
            if(step.Target=="finance")return step.ConnectorOperation=="leer" && CustomApiConnector.PublicEndpoint(step.ConnectorScope)!=null;
            if(step.Target=="obsidian" || step.Target=="onedrive")return step.ConnectorOperation.Length>=2;
            return new[]{"github","graph","graph-mail"}.Contains(step.Target) &&
                RestReadConnector.Destination(step.Target,step.ConnectorScope,step.ConnectorOperation)!=null;
        }
        public static WorkflowPlan Plan(string text,Func<string,string> app,Func<string,string> folder,out string error)
        {
            error=null;
            var clean=Normalize(text);
            if(clean=="abre mi carpeta de proyectos"){
                var path=folder("proyectos");
                if(path==null){error="Necesito una sola carpeta autorizada con el nombre Proyectos.";return null;}
                var directory=Make("Abrir carpeta de proyectos",WorkflowTool.Folder);directory.Steps[0].Target=path;return directory;
            }
            switch(clean)
            {
                case "revisa el estado de mi computadora":case "revisa el estado de mi equipo":case "diagnostico del equipo":
                    return Make("Diagnóstico del equipo",WorkflowTool.Cpu,WorkflowTool.Ram,WorkflowTool.Disk,WorkflowTool.Processes,WorkflowTool.Temp);
                case "inicio del dia":case "prepara mi dia":
                    return Make("Inicio del día",WorkflowTool.Agenda,WorkflowTool.Pending,WorkflowTool.Overdue);
                case "finaliza mi jornada":case "finalizar jornada":
                    return Make("Finalizar jornada",WorkflowTool.Pending,WorkflowTool.Apps,WorkflowTool.Rest);
            }
            if(!Regex.IsMatch(clean,@"\b(?:y despues|y luego|despues|luego|y revisa|y abre|y activa|y ponte)\b") && !(text??"").Contains(","))return null;
            var parts=Regex.Split(Regex.Replace((text??"").Trim(' ','¿','¡'),@"^bali[,\s]+","",RegexOptions.IgnoreCase),@",\s*")
                .SelectMany(p=>Regex.Split(Normalize(p),@"\s+(?:(?:y\s+)?(?:despues|luego)(?:\s+de\s+eso)?|y(?=\s+(?:abre|revisa|reviza|consulta|ponte|activa|espera)))\s+"))
                .SelectMany(p=>Regex.Split(p,@"(?<=\S)\s+(?=(?:revisa|reviza|consulta)(?: mis| los)? pendientes(?: de hoy)?$)"))
                .Select(p=>Regex.Replace(p,@"^(?:y )?(?:despues|luego)\s+","")).ToArray();
            if(parts.Length<2 || !Regex.IsMatch(parts[0],@"^(?:abre|revisa|consulta|ponte|activa|espera)\b"))return null;
            var plan=new WorkflowPlan{Intent="Instrucción compuesta",Objective=SafeObjective(text,"Instrucción compuesta")};
            foreach(var part in parts.SelectMany(p=>Regex.Split(p,@"\s*,\s*")))
            {
                WorkflowStep step;
                if(!TryPart(part,app,folder,out step))
                {error="No pude interpretar un paso o encontrar un destino autorizado y único. Dime de nuevo la instrucción completa.";return null;}
                step.After=plan.Steps.Count-1;
                plan.Steps.Add(step);
            }
            return plan;
        }
        static bool TryPart(string text,Func<string,string> app,Func<string,string> folder,out WorkflowStep step)
        {
            step=new WorkflowStep();
            if(Regex.IsMatch(text,@"^(?:revisa|reviza|consulta)(?: mis| los)? pendientes(?: de hoy)?$"))step.Tool=WorkflowTool.Pending;
            else if(Regex.IsMatch(text,@"^(?:revisa|consulta)(?: mi| la)? agenda$"))step.Tool=WorkflowTool.Agenda;
            else if(Regex.IsMatch(text,@"^(?:ponte(?: en)?|activa)(?: el)? modo concentrado$"))step.Tool=WorkflowTool.Focus;
            else if(Regex.IsMatch(text,@"^(?:ponte(?: en)?|activa)(?: el)? modo descanso$"))step.Tool=WorkflowTool.Rest;
            else if(Regex.IsMatch(text,@"^(?:revisa|consulta)(?: el)? espacio disponible$"))step.Tool=WorkflowTool.Disk;
            else
            {
                var target=Regex.Match(text,@"^abre\s+(?:(?:(?:la )?carpeta)\s+)?(.+)$");
                var delay=Regex.Match(text,@"^espera ([0-9]{1,2}) segundos$");
                if(delay.Success){step.Tool=WorkflowTool.Wait;step.Seconds=Int32.Parse(delay.Groups[1].Value);}
                else if(target.Success)
                {
                    bool isFolder=Regex.IsMatch(text,@"^abre (?:la )?carpeta ");
                    step.Tool=isFolder?WorkflowTool.Folder:WorkflowTool.Open;
                    step.Target=(isFolder?folder:app)(target.Groups[1].Value);
                    return step.Target!=null;
                }
                else return false;
            }
            return true;
        }
        public static string SafeObjective(string text,string fallback)
        {return String.IsNullOrWhiteSpace(text) || text.Length>180 || MemoryBook.LooksSensitive(text) ?fallback:text.Trim();}
        public static WorkflowPlan Make(string name,params WorkflowTool[] tools)
        {return new WorkflowPlan{Objective=name,Intent=name,Steps=tools.Select(t=>new WorkflowStep{Tool=t}).ToList()};}
        public static int Recover(WorkflowData data)
        {
            int changed=0;
            foreach(var run in data.History.Where(r=>Active(r.State)))
            {
                run.State=WorkflowState.Interrupted;run.Ended=DateTime.UtcNow;
                run.Recovery="Reinicio de Bali. Requiere revisión antes de continuar.";changed++;
            }
            return changed;
        }
        public static bool Authorized(WorkflowRoutine routine)
        {return routine!=null && !routine.Disabled && routine.Grant!=null && routine.Grant.StartsWith(routine.Plan.Signature+"#",StringComparison.Ordinal);}
        public static bool CanSchedule(WorkflowData data,WorkflowRoutine routine,WorkflowSchedule schedule)
        {
            return data.Level>=2 && Authorized(routine) && routine.Plan.Goal==null && routine.Plan.SkillId==null &&
                routine.Plan.Steps.All(s=>s.Tool!=WorkflowTool.Connector || s.Target=="github" && s.ConnectorGeneration!=null &&
                    s.ConnectorOperation=="releases" && schedule.IntervalMinutes>=60) &&
                schedule.Grant==routine.Grant && (schedule.LowDiskGiB==0 || data.Level>=3 && routine.Plan.ReadOnly);
        }
        public static async Task<string[]> Execute(WorkflowRun run,int retries,Func<WorkflowStep,bool> allowed,
            Func<WorkflowStep,CancellationToken,Task<WorkflowOutcome>> execute,Func<CancellationToken,Task> gate,Action checkpoint,
            CancellationToken stop)
        {
            var messages=new List<string>();
            using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(run.Plan.TimeoutSeconds)))
            using(var cancel=CancellationTokenSource.CreateLinkedTokenSource(stop,timeout.Token))
            {
                var token=cancel.Token;
                try
                {
                    for(int i=run.Cursor;i<run.Plan.Steps.Count;i++)
                    {
                        await gate(token);token.ThrowIfCancellationRequested();
                        var step=run.Plan.Steps[i];
                        var result=new WorkflowStepResult{Index=i,State=WorkflowState.Waiting};
                        run.Results.Add(result);
                        WorkflowOutcome outcome=null;
                        if(step.After>=0 && !run.Results.Any(r=>r.Index==step.After && r.State==WorkflowState.Complete))
                            outcome=WorkflowOutcome.Stop("Dependencia sin verificar.");
                        var elapsed=System.Diagnostics.Stopwatch.StartNew();
                        for(int attempt=0;outcome==null;attempt++)
                        {
                            token.ThrowIfCancellationRequested();
                            if(!allowed(step)){outcome=WorkflowOutcome.Stop("Operación omitida por permiso revocado o destino no disponible.");break;}
                            run.State=step.Tool==WorkflowTool.Wait?WorkflowState.Waiting:WorkflowState.Running;
                            result.Attempts++;
                            checkpoint();
                            try
                            {
                                if(run.Plan.Goal==null)outcome=await execute(step,token);
                                else using(var limit=CancellationTokenSource.CreateLinkedTokenSource(token))
                                {
                                    limit.CancelAfter(TimeSpan.FromSeconds(step.ExecutionSeconds));
                                    outcome=await execute(step,limit.Token);
                                    limit.Token.ThrowIfCancellationRequested();
                                }
                            }
                            catch(OperationCanceledException)
                            {
                                if(token.IsCancellationRequested || run.Plan.Goal==null)throw;
                                if(!step.Changes && attempt<retries)continue;
                                outcome=new WorkflowOutcome{Message=step.Changes?"Se agotó el tiempo de verificación. No repetiré la acción.":
                                    "La consulta alcanzó su tiempo máximo."};
                            }
                            catch(Exception)
                            {
                                if(!step.Changes && attempt<retries)continue;
                                outcome=new WorkflowOutcome{Message=step.Changes?"Resultado incierto. No se repetirá la operación.":"La herramienta no respondió."};
                            }
                        }
                        result.State=outcome.Verified?WorkflowState.Complete:outcome.Blocked?WorkflowState.Blocked:WorkflowState.Failed;
                        result.Note=result.State==WorkflowState.Complete?"Resultado verificado.":outcome.Blocked?"Precondición o dependencia incumplida.":"Resultado sin verificar.";
                        result.Milliseconds=elapsed.ElapsedMilliseconds;
                        messages.Add(outcome.Message);
                        run.Cursor=i+1;
                        checkpoint();
                        token.ThrowIfCancellationRequested();
                    }
                    int finished=run.Results.Count(r=>r.State==WorkflowState.Complete);
                    run.State=finished==run.Plan.Steps.Count?WorkflowState.Complete:finished>0?WorkflowState.Partial:
                        run.Results.Any(r=>r.State==WorkflowState.Failed)?WorkflowState.Failed:WorkflowState.Blocked;
                }
                catch(OperationCanceledException)
                {
                    run.State=stop.IsCancellationRequested?WorkflowState.Cancelled:WorkflowState.Failed;
                    if(run.Cursor<run.Plan.Steps.Count && run.Results.Any(r=>r.Index==run.Cursor && r.Attempts>0))
                        run.Recovery="Resultado del último paso sin verificar. No se repetirá automáticamente.";
                    messages.Add(stop.IsCancellationRequested?"Tarea cancelada.":"La tarea alcanzó su tiempo máximo.");
                }
            }
            run.Ended=DateTime.UtcNow;
            checkpoint();
            return messages.ToArray();
        }
    }
}
