using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace BaliDesktop
{
    static partial class Tests
    {
        static void CheckPersonalAgent(TextWriter log)
        {
            var limits=new WorkflowData();
            var project=Guid.NewGuid();
            var environment=PersonalAgent.Build("entorno","Prepara mi entorno",project,new[]{"editor",null,"Editor"},new[]{"C:\\Pruebas"},limits);
            Check(PersonalAgent.Classify("Bali, organiza mi jornada")=="jornada" &&
                PersonalAgent.Classify("¿Por qué una VPN?")==null &&
                PersonalAgent.Classify("Revisa por qué mi computadora está lenta")=="diagnóstico","Agente: interpreta objetivos sin interceptar preguntas generales",log);
            Check(PersonalAgent.Build("entorno","Prepara mi entorno",Guid.Empty,new string[0],new string[0],limits)==null &&
                environment.Steps.Count==4 && environment.Steps.Skip(1).All(x=>x.After==0),
                "Agente: requiere proyecto, deduplica y vincula dependencias",log);
            Check(Workflows.Validate(environment,limits,x=>true)==null &&
                Workflows.Validate(environment,limits,x=>!x.Changes)!=null,"Agente: verifica permisos al planificar",log);
            environment.Goal.StepLimit=3;
            Check(Workflows.Validate(environment,limits,x=>true)!=null,"Agente: bloquea planes que exceden el presupuesto",log);
            environment.Goal.StepLimit=12;
            var serialized=LocalJson.Clone(environment);
            Check(serialized.Goal.Project==project && serialized.Goal.Id==environment.Goal.Id,"Agente: conserva identidad y contexto al persistir",log);
            var run=new WorkflowRun{Plan=environment,State=WorkflowState.Running};
            int reads=0, writes=0;
            Workflows.Execute(run,1,x=>x.Tool!=WorkflowTool.Folder,(step,token)=>
            {
                if(step.Tool==WorkflowTool.Project && ++reads==1)throw new IOException();
                if(step.Changes){writes++;throw new IOException();}
                return Task.FromResult(WorkflowOutcome.Ok("evidencia de prueba"));
            },token=>Task.FromResult(true),()=>{},CancellationToken.None).GetAwaiter().GetResult();
            Check(run.State==WorkflowState.Partial && reads==2 && writes==1 && run.Results.Last().Attempts==0 &&
                PersonalAgent.Reflect(run).Contains("2 pasos"),"Agente: reintento de lectura, revocación y efectos inciertos sin repetición",log);
            string error;
            Check(PersonalAgent.Remaining(run,limits,out error)==null && error.Contains("efectos"),
                "Agente: recuperación rechaza repetir una acción incierta",log);
            run.Results.RemoveAll(x=>x.Index>=2);run.State=WorkflowState.Interrupted;
            var recovery=PersonalAgent.Remaining(run,limits,out error);
            Check(recovery!=null && recovery.Goal.Id==environment.Goal.Id && recovery.Goal.PriorVerified==2 &&
                recovery.Steps.Count==2 && recovery.Steps.All(x=>x.After==-1),"Agente: recuperación conserva objetivo y omite pasos verificados",log);
            var noPermission=new WorkflowRun{Plan=environment};
            Workflows.Execute(noPermission,1,x=>x.Tool!=WorkflowTool.Project,
                (step,token)=>{throw new InvalidOperationException();},token=>Task.FromResult(true),()=>{},CancellationToken.None)
                .GetAwaiter().GetResult();
            Check(noPermission.State==WorkflowState.Blocked && noPermission.Results.All(x=>x.Attempts==0),
                "Agente: dependencias sin verificar impiden ejecutar efectos",log);
            Check(WorkflowProposal.Parse("[{\"id\":\"cpu\",\"despues\":-1}]", "Revisa CPU")!=null &&
                WorkflowProposal.Parse("[{\"id\":\"cpu\",\"despues\":-1,\"argumento\":\"otro\"}]", "Revisa CPU")==null &&
                WorkflowProposal.Parse("[{\"id\":\"abrir\",\"despues\":-1}]", "Revisa CPU")==null,
                "Agente: propuesta remota solo admite lecturas tipadas",log);
            var routine=new WorkflowRoutine{Plan=environment};
            routine.Grant=environment.Signature+"#ejemplo";
            limits.Level=3;
            Check(!Workflows.CanSchedule(limits,routine,new WorkflowSchedule{Grant=routine.Grant}),
                "Agente: procedimiento aprendido no se convierte en programación autónoma",log);
            MeasureAgentRecall(log);
        }

        static void MeasureAgentRecall(TextWriter log)
        {
            var project=Guid.NewGuid();
            var other=Guid.NewGuid();
            var now=DateTime.UtcNow;
            var rows=new[]
            {
                new ConversationMemory{Id=Guid.NewGuid(),Project=project,Text="Arreglo de VPN: reiniciar adaptador",Entities="túnel vpn Atlas",Approved=true,State="Activo",Date=now},
                new ConversationMemory{Id=Guid.NewGuid(),Project=project,Text="Actualizar dependencias de la compilación",Entities="Visual Studio",Approved=true,State="Activo",Date=now},
                new ConversationMemory{Id=Guid.NewGuid(),Project=other,Text="VPN de oficina: verificar router",Entities="VPN",Approved=true,State="Activo",Date=now}
            };
            var index=new ContextMemoryIndex(rows);
            var cases=new[]{
                Tuple.Create(rows[0].Text,0),Tuple.Create("¿Qué arreglo usamos para la falla del túnel?",0),
                Tuple.Create("¿Qué decidimos sobre la VPN de Atlas?",0),Tuple.Create("¿Qué anotamos de Visual Studio?",1),
                Tuple.Create("¿Qué aplicación usamos para generar ejecutables?",1)
            };
            int exact=0, weighted=0, entities=0;
            foreach(var item in cases)
            {
                var expected=rows[item.Item2];
                var scoped=rows.Where(x=>x.Project==project).ToArray();
                if(scoped.FirstOrDefault(x=>Workflows.Normalize(x.Text)==Workflows.Normalize(item.Item1))==expected)exact++;
                var words=ContextMemoryIndex.Tokens(item.Item1);
                var matches=scoped.Select(x=>Tuple.Create(x,ContextMemoryIndex.Tokens(x.Entities).Count(words.Contains)))
                    .Where(x=>x.Item2>0).OrderByDescending(x=>x.Item2).ToArray();
                if(matches.Length>0 && (matches.Length==1 || matches[0].Item2>matches[1].Item2) && matches[0].Item1==expected)entities++;
                if(index.Find(item.Item1,now,project,false,false,1).FirstOrDefault()==expected)weighted++;
            }
            log.WriteLine("Memoria contextual de prueba: coincidencia exacta "+exact+"/5 · índice ponderado "+weighted+"/5 · entidades "+entities+"/5.");
            Check(weighted>=4 && index.Find("VPN",now,project,false,false,4).All(x=>x.Project==project) &&
                index.Find(cases.Last().Item1,now,project,false,false,1).Count==0,
                "Agente: recuperación contextual, aislamiento y límite ante paráfrasis sin vocabulario compartido",log);
        }
    }

    sealed partial class BaliApp
    {
        bool personalAgentValidation;
        int agentEvidenceStage;
        Window agentEvidenceWindow;
        IntPtr agentEvidenceHandle;
        WorkflowRun agentEvidenceRun;
        double agentEvidenceAt;

        void PersonalAgentValidationTick(double now)
        {
            try
            {
                if(now>48)throw new TimeoutException("Validación de objetivos.");
                switch(agentEvidenceStage)
                {
                    case 0:
                        settings.Voice=false;settings.Intelligence.Remember=true;settings.Intelligence.MemoryPolicy=2;workflows.Level=1;
                        OpenFloatingWriting();agentEvidenceWindow=compactWindow;agentEvidenceHandle=new WindowInteropHelper(compactWindow).Handle;
                        SendMemoryFixture("Prepara mi entorno de desarrollo");
                        SmartResult(workflowPending==null && lastSpoken.Contains("qué proyecto"),"Agente WPF pide aclaración sin preparar una acción");
                        UpdateContextProject(null,"Atlas","","Preparar la compilación de ensayo","Editor inexistente",null,null,false,false);
                        SendMemoryFixture("Proyecto Atlas");
                        SmartResult(workflowPending!=null && workflowPending.Plan.Goal.Project!=Guid.Empty &&
                            workflowPending.Plan.Steps.All(x=>!x.Changes),"Agente WPF aclara el proyecto y descarta un destino ausente");
                        SendMemoryFixture("No");
                        SmartResult(workflowPending==null && workflows.History.Last().State==WorkflowState.Cancelled,"Agente WPF cancela una propuesta desde su vista");
                        SendMemoryFixture("Revisa por qué mi computadora está lenta");
                        agentEvidenceRun=workflowPending;
                        SmartResult(agentEvidenceRun!=null && agentEvidenceRun.Plan.Steps.Any(x=>x.Tool==WorkflowTool.Uptime) && agentEvidenceRun.Results.Count==0,
                            "Agente WPF presenta un plan de diagnóstico sin ejecutarlo");
                        SendMemoryFixture("Explícame primero qué vas a hacer");
                        SendMemoryFixture("Detente después del segundo paso");
                        SmartResult(agentEvidenceRun.Plan.Goal.PauseAfter==2,"Agente WPF fija una pausa tras el paso indicado");
                        agentEvidenceAt=now;agentEvidenceStage++;break;
                    case 1:
                        if(now-agentEvidenceAt<.3)return;
                        SmartCapture("objetivo-flotante.png",face,compactSurface);
                        SendMemoryFixture("Sí");agentEvidenceStage++;break;
                    case 2:
                        if(agentEvidenceRun.State!=WorkflowState.Paused)return;
                        SmartResult(agentEvidenceRun.Cursor==2 && agentEvidenceRun.Results.Count==2,"Agente WPF pausa el diagnóstico real en el paso indicado");
                        RouteAgentControl("Continúa con el objetivo pendiente","otro",false);
                        SmartResult(agentEvidenceRun.State==WorkflowState.Paused,"Agente WPF otro canal no reanuda el objetivo");
                        SendMemoryFixture("Continúa con el objetivo pendiente");agentEvidenceStage++;break;
                    case 3:
                        if(workflowCurrent!=null)return;
                        SmartResult(agentEvidenceRun.Results.Any(x=>x.Index==4 && x.State==WorkflowState.Complete) &&
                            agentEvidenceRun.Results.Count==6 && lastSpoken.Contains("Windows lleva"),"Agente WPF vuelve a medir y obtiene el tiempo de actividad de Windows");
                        SmartResult(panel==null && compactWindow==agentEvidenceWindow && new WindowInteropHelper(compactWindow).Handle==agentEvidenceHandle,
                            "Agente WPF conserva la misma ventana flotante durante todo el objetivo");
                        SmartResult(LocalJson.Read<WorkflowData>(workflowFile).History.Last().Results.Count==6,"Agente WPF guarda resultados y punto de recuperación");
                        agentEvidenceAt=now;agentEvidenceStage++;break;
                    case 4:
                        if(now-agentEvidenceAt<.3)return;
                        session.Clear();RefreshTranscript();
                        personal.Change(data=>
                        {
                            data.Items.Add(new PersonalItem{Text="Revisar compilación de ensayo",Kind="Pendiente",Priority=1,Date=DateTime.Today.AddDays(-1).AddHours(10)});
                            data.Items.Add(new PersonalItem{Text="Actualizar guía de ejemplo",Kind="Pendiente",Priority=3});
                        });
                        SendMemoryFixture("Organiza mi jornada");
                        SendMemoryFixture("Sí");agentEvidenceStage++;break;
                    case 5:
                        if(workflowCurrent!=null)return;
                        SmartResult(workflows.History.Last().State==WorkflowState.Complete &&
                            lastSpoken.IndexOf("Revisar compilación",StringComparison.Ordinal)>=0 &&
                            lastSpoken.LastIndexOf("Actualizar guía",StringComparison.Ordinal)>lastSpoken.IndexOf("Revisar compilación",StringComparison.Ordinal),
                            "Agente WPF ordena la jornada sintética por vencimiento y prioridad, sin duplicar pendientes");
                        agentEvidenceAt=now;agentEvidenceStage++;break;
                    case 6:
                        if(now-agentEvidenceAt<.3)return;
                        SmartCapture("jornada-verificada.png",face,compactSurface);
                        SendMemoryFixture("Recuerda este procedimiento");
                        SmartResult(workflows.Routines.Count==0 && desktopPending!=null,"Agente WPF exige autorización separada para guardar una rutina");
                        SendMemoryFixture("Sí");agentEvidenceStage++;break;
                    case 7:
                        if(desktopWork!=null)return;
                        SmartResult(workflows.Routines.Count==1 && workflows.Routines[0].Grant==null &&
                            personal.Data.Items.Count==2,"Agente WPF aprende el procedimiento sin permiso permanente ni cambios en la agenda");
                        OpenPanel(ComputerTab+1);agentEvidenceStage++;break;
                    case 8:
                        Capture(panel,"laboratorio-agente.png");Shutdown(smartFailed?1:0);break;
                }
            }
            catch(Exception error){SmartResult(false,error.ToString());Shutdown(1);}
        }
    }
}
