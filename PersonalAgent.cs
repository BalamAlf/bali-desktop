using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;

namespace BaliDesktop
{
    [DataContract] sealed class AgentGoal
    {
        [DataMember] public Guid Id=Guid.NewGuid(), Project;
        [DataMember] public DateTime Created=DateTime.UtcNow;
        [DataMember] public int Priority=2, StepLimit, RetryLimit, Seconds, PauseAfter, OnlineRequests, PriorVerified, Executions;
        [DataMember] public string Context, Acceptance, Blockers, Kind, OriginalRun;
    }

    static class PersonalAgent
    {
        public static string Classify(string input)
        {
            var text=Workflows.Normalize(input);
            if(Regex.IsMatch(text,@"^(?:prepara mi entorno de desarrollo|prepara el entorno del proyecto)(?:\s|$)"))return "entorno";
            if(Regex.IsMatch(text,@"^(?:organiza mi jornada|revisa mis pendientes y dime por donde empezar)$"))return "jornada";
            if(Regex.IsMatch(text,@"^(?:revisa por que mi computadora esta lenta|mi computadora esta lenta|diagnostica mi computadora|ayudame a liberar espacio)$"))return "diagnóstico";
            if(Regex.IsMatch(text,@"^(?:ayudame a retomar este proyecto|resume este proyecto|prepara un resumen de lo que hicimos)$"))return "proyecto";
            if(Regex.IsMatch(text,@"^(?:busca si ya resolvimos este error|busca una solucion anterior para este error)$"))return "error";
            if(Regex.IsMatch(text,@"^busca informacion relacionada con (?:este|el) documento(?: |$)"))return "documento";
            if(Regex.IsMatch(text,@"^(?:nuevo objetivo|objetivo|propon un objetivo)\b"))return "ambiguo";
            return null;
        }
        public static bool ValidStep(AgentGoal goal,WorkflowStep step)
        {
            if(step.Tool==WorkflowTool.Project || step.Tool==WorkflowTool.ProjectPending)
            {Guid id;return goal!=null && Guid.TryParseExact(step.Target,"N",out id) && id!=Guid.Empty && goal.Project==id;}
            if(step.Tool==WorkflowTool.Document)return goal!=null && goal.Kind=="documento" && step.Target=="documento-seleccionado";
            return step.Tool<WorkflowTool.Project || goal!=null;
        }
        public static WorkflowPlan Build(string kind,string objective,Guid project,IEnumerable<string> apps,
            IEnumerable<string> folders,WorkflowData limits,string documentQuery=null)
        {
            if(kind==null || !new[]{"entorno","proyecto","jornada","diagnóstico","error","documento"}.Contains(kind))return null;
            if((kind=="entorno" || kind=="proyecto") && project==Guid.Empty || kind=="documento" &&
                (String.IsNullOrWhiteSpace(documentQuery) || documentQuery.Length>120 || MemoryBook.LooksSensitive(documentQuery)))return null;
            var goal=new AgentGoal{Kind=kind,Project=project,StepLimit=Math.Min(12,limits.MaxSteps),RetryLimit=Math.Min(1,limits.Retries),
                Seconds=Math.Min(75,limits.MaxSeconds), Context=project==Guid.Empty?"Solicitud directa":"Proyecto seleccionado",
                Acceptance="Cada consulta debe devolver datos y cada acción debe tener una poscondición observada."};
            var plan=new WorkflowPlan{Goal=goal,Intent="Objetivo de "+kind,Objective=Workflows.SafeObjective(objective,"Objetivo de "+kind),TimeoutSeconds=goal.Seconds};
            Action<WorkflowTool,string,int> add=(tool,target,after)=>plan.Steps.Add(new WorkflowStep{Tool=tool,Target=target,After=after});
            if(kind=="diagnóstico")
                foreach(var tool in new[]{WorkflowTool.Cpu,WorkflowTool.Ram,WorkflowTool.Disk,WorkflowTool.Processes,WorkflowTool.Uptime,WorkflowTool.Temp})
                    add(tool,null,-1);
            if(kind=="jornada")
                foreach(var tool in new[]{WorkflowTool.Agenda,WorkflowTool.Pending,WorkflowTool.Overdue})add(tool,null,-1);
            if(kind=="error")add(WorkflowTool.PreviousError,null,-1);
            if(kind=="documento")add(WorkflowTool.Document,"documento-seleccionado",-1);
            if(project!=Guid.Empty && (kind=="proyecto" || kind=="entorno" || kind=="jornada"))
            {
                int first=plan.Steps.Count;
                add(WorkflowTool.Project,project.ToString("N"),-1);
                add(WorkflowTool.ProjectPending,project.ToString("N"),first);
                foreach(var app in apps.Where(x=>x!=null).Distinct(StringComparer.OrdinalIgnoreCase))add(WorkflowTool.Open,app,first);
                foreach(var folder in folders.Where(x=>x!=null).Distinct(StringComparer.OrdinalIgnoreCase))add(WorkflowTool.Folder,folder,first);
            }
            return plan;
        }
        public static WorkflowPlan Remaining(WorkflowRun run,WorkflowData limits,out string error)
        {
            error=null;
            var source=run==null || run.Plan==null?null:run.Plan.Goal;
            if(source==null || !(run.State==WorkflowState.Interrupted || run.State==WorkflowState.Partial || run.State==WorkflowState.Blocked || run.State==WorkflowState.Failed))
            {error="No hay un objetivo interrumpido para retomar.";return null;}
            if(source.Executions>=2){error="Se alcanzó el límite de continuaciones del objetivo.";return null;}
            var done=new HashSet<int>(run.Results.Where(r=>r.State==WorkflowState.Complete).Select(r=>r.Index));
            if(run.Results.Any(r=>r.Attempts>0 && !done.Contains(r.Index) && run.Plan.Steps[r.Index].Changes))
            {error="Una acción pudo producir efectos. Verifica el destino manualmente antes de preparar otro objetivo.";return null;}
            var goal=LocalJson.Clone(source);
            goal.PriorVerified+=done.Count;goal.OriginalRun=run.Id;goal.PauseAfter=0;
            var elapsed=run.Started==DateTime.MinValue?0:Math.Max(0,(int)Math.Ceiling((run.Ended-run.Started).TotalSeconds));
            goal.Seconds=Math.Min(limits.MaxSeconds,goal.Seconds-elapsed);
            if(goal.Seconds<5){error="Se agotó el tiempo total del objetivo.";return null;}
            var next=new WorkflowPlan{Goal=goal,Intent=run.Plan.Intent,Objective=run.Plan.Objective,TimeoutSeconds=goal.Seconds};
            var map=new Dictionary<int,int>();
            for(int i=0;i<run.Plan.Steps.Count;i++)
            {
                if(done.Contains(i))continue;
                var step=LocalJson.Clone(run.Plan.Steps[i]);
                if(step.After>=0)step.After=done.Contains(step.After)?-1:map[step.After];
                map[i]=next.Steps.Count;next.Steps.Add(step);
            }
            if(next.Steps.Count==0){error="Los pasos ya están verificados.";return null;}
            return next;
        }
        public static string Reflect(WorkflowRun run)
        {
            var goal=run.Plan.Goal;
            int verified=run.Results.Count(r=>r.State==WorkflowState.Complete), blocked=run.Results.Count(r=>r.State==WorkflowState.Blocked);
            int retries=run.Results.Sum(r=>Math.Max(0,r.Attempts-1));
            return "Verifiqué "+(goal.PriorVerified+verified)+" pasos en total. "+
                (blocked==0?"":blocked+" se omitieron por una condición o permiso. ")+
                (retries==0?"":retries+" reintentos de lectura. ")+
                (String.IsNullOrWhiteSpace(goal.Blockers)?"":goal.Blockers+" ")+
                (run.State==WorkflowState.Complete && run.Plan.Steps.All(x=>x.Tool!=WorkflowTool.PreviousError && x.Tool!=WorkflowTool.Document)?
                    "Puedes pedir «recuerda este procedimiento».":"Puedes consultar el detalle del objetivo.");
        }
    }
}
