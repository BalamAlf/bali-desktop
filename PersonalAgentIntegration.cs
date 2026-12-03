using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        readonly Dictionary<string,Tuple<string,DateTime>> agentClarifications=new Dictionary<string,Tuple<string,DateTime>>();
        Reading agentReading;
        VisualContext agentObservation;
        string agentSourceRun, agentDocumentQuery;
        bool AgentAwaitsClarification
        {get{Tuple<string,DateTime> ticket;return agentClarifications.TryGetValue("voz",out ticket) && ticket.Item2>DateTime.UtcNow;}}
        void ClearAgentSource(string runId)
        {
            if(agentSourceRun!=runId)return;
            agentSourceRun=null;agentReading=null;agentObservation=null;agentDocumentQuery=null;
        }

        void AgentReply(string input,string message,bool floating)
        {
            if(!privateMemorySession)
            {AddLine("user",input,true);AddLine("assistant",message,true);RefreshTranscript();}
            WorkflowReply(message,floating);
        }

        bool RouteAgentControl(string input,string origin,bool floating)
        {
            var text=Workflows.Normalize(input);
            if(!new[]{"explicame que vas a hacer","explicame primero que vas a hacer","pausa esta actividad",
                "continua con el objetivo pendiente","detente despues del segundo paso","cancela unicamente esa actividad",
                "cancela este objetivo"}.Contains(text))return false;
            if(floating && text=="continua con el objetivo pendiente" && sttNeedsReview)
            {AgentReply(input,"Necesito una confirmación clara para reanudar el objetivo. Repite la instrucción o escríbela.",true);return true;}
            var current=workflowCurrent!=null && workflowCurrent.Plan.Goal!=null && workflowCurrent.Origin==origin?workflowCurrent:null;
            var staged=workflowPending!=null && workflowPending.Plan.Goal!=null && WorkflowAwaitsAnswer(origin)?workflowPending:null;
            string message;
            if(text.StartsWith("explicame ",StringComparison.Ordinal))
            {
                var described=current??staged??workflows.History.LastOrDefault(x=>x.Plan.Goal!=null && x.Origin==origin);
                message=described==null?"En esta conversación aún no hay un objetivo.":DescribeAgent(described.Plan);
            }
            else if(text=="pausa esta actividad")message=current!=null && PauseWorkflow()?"Pausa solicitada al finalizar el paso en curso.":"No hay un objetivo activo en esta conversación.";
            else if(text=="detente despues del segundo paso")
            {
                var target=current??staged;
                if(target==null || target.Cursor>1 || target.Plan.Steps.Count<3)message="No queda una pausa aplicable tras el segundo paso.";
                else {target.Plan.Goal.PauseAfter=2;TrySaveWorkflow();message="Pausa programada después del segundo paso.";}
            }
            else if(text.StartsWith("cancela ",StringComparison.Ordinal))
            {
                agentClarifications.Remove(origin);
                if(staged!=null)CloseWorkflowApproval(origin);
                if(current!=null && workflowCancellation!=null)workflowCancellation.Cancel();
                message=current!=null || staged!=null?"Cancelación solicitada para ese objetivo.":"No hay un objetivo activo o pendiente de aprobación en esta conversación.";
            }
            else if(current!=null)
                message=ResumeWorkflow()?"Objetivo reanudado.":"El objetivo ya está en ejecución.";
            else
            {
                var previous=workflows.History.LastOrDefault(x=>x.Plan.Goal!=null && x.Origin==origin);
                var plan=PersonalAgent.Remaining(previous,workflows,out message);
                if(plan!=null)
                {
                    if(privateMemorySession || plan.Steps.Any(x=>x.Tool==WorkflowTool.PreviousError || x.Tool==WorkflowTool.Document))
                    {AgentReply(input,"Vuelve a seleccionar el documento o la ventana y formula un objetivo nuevo.",floating);return true;}
                    ProposeWorkflow(plan,origin,floating);return true;
                }
            }
            AgentReply(input,message,floating);
            return true;
        }

        string DescribeAgent(WorkflowPlan plan)
        {
            return DescribeWorkflow(plan)+". "+plan.Goal.Acceptance+" "+plan.Goal.Context+". Límite: "+plan.Goal.StepLimit+" pasos, "+
                plan.TimeoutSeconds+" segundos y "+plan.Goal.RetryLimit+" reintentos por lectura. "+(plan.Goal.Blockers??"");
        }

        bool RoutePersonalAgent(string input,string text,string origin,bool floating)
        {
            if(text=="recuerda este procedimiento")
            {
                var previous=workflows.History.LastOrDefault(x=>x.Origin==origin && x.Plan.Goal!=null && x.Plan.Goal.Kind!="propuesta");
                if(previous==null || previous.State!=WorkflowState.Complete || privateMemorySession || !LearnableAgent(previous.Plan))
                {AgentReply(input,"Necesito una secuencia verificada y reutilizable de esta conversación.",floating);return true;}
                string name=previous.Plan.Intent;
                AgentReply(input,AskDesktop("rutina","¿Guardar la secuencia como «"+name+"»? "+DescribeWorkflow(previous.Plan)+".",origin,
                    token=>Dispatcher.Invoke(()=>{token.ThrowIfCancellationRequested();return SaveWorkflowRoutine(name,null,previous.Plan);})),floating);
                return true;
            }
            var kind=PersonalAgent.Classify(text);
            Tuple<string,DateTime> pending;
            ContextProject project=null;
            if(agentClarifications.TryGetValue(origin,out pending))
            {
                if(pending.Item2<=DateTime.UtcNow)agentClarifications.Remove(origin);
                else if(kind==null)
                {
                    var match=Regex.Match(text,@"^(?:no me referia a |me referia a |el )?proyecto (.+)$");
                    if(match.Success)
                    {
                        kind=pending.Item1;
                        project=personal.Data.Projects.FirstOrDefault(x=>!x.Archived && Workflows.Normalize(x.Name)==match.Groups[1].Value);
                        if(project==null)
                        {AgentReply(input,"No encontré ese proyecto. Di «proyecto» y su nombre exacto.",floating);return true;}
                    }
                }
            }
            if(kind==null)return false;
            if(privateMemorySession || MemoryBook.LooksSensitive(input))
            {AgentReply(input,"Este objetivo necesita un historial local. Retira los datos sensibles o termina la sesión privada.",floating);return true;}
            if(floating && sttNeedsReview && (lastSpeech==null || lastSpeech.Rejected>0 || lastSpeech.Confidence.HasValue))
            {AgentReply(input,"Repite el objetivo con claridad o escríbelo.",floating);return true;}
            if(kind=="ambiguo")
            {AgentReply(input,"¿Quieres organizar tu jornada, preparar un proyecto o revisar tu computadora?",floating);return true;}
            if((kind=="entorno" || kind=="proyecto" || kind=="error") && EffectiveMemory!=2)
            {AgentReply(input,"Este objetivo requiere memoria contextual persistente autorizada.",floating);return true;}
            if(kind=="entorno" || kind=="proyecto" || kind=="jornada" && EffectiveMemory==2)
            {
                var explicitName=Regex.Match(text,@"(?:del|el) proyecto (.+)$");
                if(project==null)
                    project=explicitName.Success?personal.Data.Projects.FirstOrDefault(x=>!x.Archived && Workflows.Normalize(x.Name)==explicitName.Groups[1].Value):
                        ContextProjectFor(text);
                if(project==null && kind!="jornada")
                {
                    agentClarifications[origin]=Tuple.Create(kind,DateTime.UtcNow.AddSeconds(60));
                    AgentReply(input,"¿De qué proyecto se trata? Di «proyecto» y su nombre exacto.",floating);return true;
                }
            }
            agentClarifications.Remove(origin);
            string query=null;
            if(kind=="documento")
            {
                query=Regex.Replace(text,@"^busca informacion relacionada con (?:este|el) documento(?: sobre)?\s*","");
                if(reading==null || query.Length==0)
                {AgentReply(input,"Selecciona un documento en Documentos y pide buscar información relacionada con ese documento sobre un tema concreto.",floating);return true;}
            }
            if(kind=="error" && !HasVisualContext())
            {AgentReply(input,"Primero pide «lee la ventana» y mantén visible la ventana del error.",floating);return true;}
            var appNames=kind=="entorno"?AgentNames(project.Applications):new string[0];
            var folderNames=kind=="entorno"?AgentNames(project.Folders):new string[0];
            var apps=appNames.Select(WorkflowApp).ToArray();
            var folders=folderNames.Select(x=>WorkflowFolder(DesktopCatalog.Normalize(x))).ToArray();
            var plan=PersonalAgent.Build(kind,kind=="documento"?"Buscar información en documento seleccionado":input,
                project==null?Guid.Empty:project.Id,apps,folders,workflows,query);
            if(plan==null){AgentReply(input,"No pude preparar un objetivo compatible con los límites.",floating);return true;}
            if(kind=="jornada")
            {
                foreach(var id in new[]{"graph","graph-mail"}){
                    var grant=GetConnectorGrant(id);
                    if(grant==null || !grant.IncludeInBriefing ||
                        grant.CredentialUntil!=DateTime.MinValue && grant.CredentialUntil<=DateTime.UtcNow ||
                        !new CredentialVault(store.Folder,id).Exists)continue;
                    var step=ConnectedStep(id,grant.Scope=="correo"?"no leidos":"hoy");
                    if(step!=null && plan.Steps.Count<plan.Goal.StepLimit)plan.Steps.Add(step);
                }
            }
            if(kind=="proyecto" && project!=null && project.Name.Length<=120 && !MemoryBook.LooksSensitive(project.Name))
                foreach(var id in new[]{"obsidian","onedrive"}){
                    var step=ConnectedStep(id,project.Name);
                    if(step!=null && plan.Steps.Count<plan.Goal.StepLimit)plan.Steps.Add(step);
                }
            int missing=apps.Count(x=>x==null)+folders.Count(x=>x==null);
            if(missing>0)plan.Goal.Blockers=missing+" destinos asociados requieren revisión en el catálogo autorizado.";
            else if(kind=="entorno" && apps.Length+folders.Length==0)plan.Goal.Blockers="Este proyecto aún no tiene aplicaciones ni carpetas asociadas.";
            var previousRun=workflowPending;
            ProposeWorkflow(plan,origin,floating);
            if(workflowPending!=null && workflowPending!=previousRun && workflowPending.Plan.Goal!=null &&
                workflowPending.Plan.Goal.Id==plan.Goal.Id)
            {
                agentSourceRun=workflowPending.Id;
                agentReading=kind=="documento"?reading:null;
                agentObservation=kind=="error"?visualContext:null;
                agentDocumentQuery=kind=="documento"?query:null;
                AddLine("user",plan.Objective,true);AddLine("assistant",lastSpoken,true);RefreshTranscript();
            }
            return true;
        }

        static string[] AgentNames(string value)
        {return (value??"").Split(',').Select(x=>x.Trim()).Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}

        static bool LearnableAgent(WorkflowPlan plan)
        {return plan.SkillId==null && (plan.Goal==null || plan.Steps.All(x=>x.Tool!=WorkflowTool.PreviousError && x.Tool!=WorkflowTool.Document));}

        WorkflowOutcome ObserveAgentStep(WorkflowStep step)
        {
            switch(step.Tool)
            {
                case WorkflowTool.Uptime:
                    var age=DesktopMetrics.Uptime;
                    return WorkflowOutcome.Ok("Windows lleva "+age.Days+" días y "+age.Hours+" horas en funcionamiento.");
                case WorkflowTool.Document:
                    if(workflowCurrent.Id!=agentSourceRun || reading==null || !ReferenceEquals(reading,agentReading))
                        return WorkflowOutcome.Stop("El documento seleccionado cambió. Prepara un nuevo objetivo.");
                    var found=reading.Find(agentDocumentQuery);
                    var excerpt=VisualText.ForProvider(found);
                    return found.StartsWith("No encontré",StringComparison.Ordinal) || String.IsNullOrWhiteSpace(excerpt)?
                        WorkflowOutcome.Stop("No encontré fragmentos pertinentes que pueda mostrar."):
                        WorkflowOutcome.Ok("Documento seleccionado: "+reading.Name+". "+excerpt);
                case WorkflowTool.PreviousError:
                    if(workflowCurrent.Id!=agentSourceRun || !ReferenceEquals(visualContext,agentObservation) || !HasVisualContext())
                        return WorkflowOutcome.Stop("La ventana cambió o el análisis venció.");
                    var remedy=ContextualVisualRemedy(visualContext,"busca una solución para este error");
                    return remedy.Length==0?WorkflowOutcome.Stop("No encontré coincidencias suficientes en los recuerdos locales."):
                        WorkflowOutcome.Ok(remedy.Trim()+" La solución recordada necesita revisión antes de aplicarse.");
                default:
                    var project=personal.Data.Projects.FirstOrDefault(x=>!x.Archived && x.Id.ToString("N")==step.Target);
                    if(project==null)return WorkflowOutcome.Stop("El proyecto dejó de estar disponible.");
                    if(step.Tool==WorkflowTool.ProjectPending)
                    {
                        var pending=personal.Data.Items.Where(x=>x.State=="Activo" && x.Kind=="Pendiente" &&
                            Workflows.Normalize(x.Project)==Workflows.Normalize(project.Name)).OrderBy(x=>x.Priority)
                            .ThenBy(x=>x.Date??DateTime.MaxValue).Take(3).ToArray();
                        return WorkflowOutcome.Ok(pending.Length==0?"El proyecto no tiene pendientes activos.":
                            "Primeros pendientes por prioridad y fecha: "+String.Join("; ",pending.Select(x=>x.Text))+".");
                    }
                    var notes=memoryBook.Visible.Where(x=>x.Project==project.Id && MemoryBook.Active(x,DateTime.UtcNow) &&
                        (x.Kind=="Episódica" || x.Kind=="Procedimental")).OrderByDescending(x=>x.Date).Take(2).ToArray();
                    memoryBook.Used(notes);
                    return WorkflowOutcome.Ok("Proyecto registrado: "+project.Name+". "+(project.Objective??"")+
                        (notes.Length==0?"":" Recuerdos locales: "+String.Join(" ",notes.Select(x=>x.Summary+" ("+x.Source+")."))));
            }
        }
    }
}
