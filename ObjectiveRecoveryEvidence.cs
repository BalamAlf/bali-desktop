using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        string objectiveValidation;
        int objectiveStage;
        WorkflowRun interruptedFixture, resumedFixture;
        PlanFixtureTransport planTransport;

        sealed class PlanFixtureTransport : IStreamingConversationProvider
        {
            public int Calls;
            public bool Scoped;
            public async Task<ProviderUsage> StreamAsync(string key,IntelligenceSettings options,IList<ChatLine> messages,
                Action<string> output,Action<ProviderUsage> usage,CancellationToken token)
            {
                Calls++;
                Scoped=messages.Count==2 && messages.Last().Text=="Revisa recursos del equipo";
                output("[{\"id\":\"disco\",");
                await Task.Delay(100,token);
                output("\"despues\":-1},{\"id\":\"ram\",\"despues\":-1}]");
                return new ProviderUsage{Input=18,Output=13,Total=31};
            }
        }

        void ObjectiveRecoveryTick(double now)
        {
            try
            {
                if(now>48)throw new TimeoutException("Objetivo de recuperación");
                if(objectiveValidation=="--objective-seed")
                {SeedInterruptedObjective();return;}
                switch(objectiveStage)
                {
                    case 0:
                        settings.Voice=false;
                        interruptedFixture=workflows.History.Single();
                        SmartResult(interruptedFixture.State==WorkflowState.Interrupted && interruptedFixture.Cursor==1 &&
                            interruptedFixture.Results.Single().State==WorkflowState.Complete && workflowCurrent==null,
                            "Reinicio real de Bali carga el objetivo interrumpido sin ejecución automática");
                        OpenFloatingWriting();SendMemoryFixture("Sí");
                        SmartResult(workflowPending==null && workflowCurrent==null,"La confirmación de la instancia anterior no se recupera");
                        SendMemoryFixture("Continúa con el objetivo pendiente");
                        resumedFixture=workflowPending;
                        SmartResult(resumedFixture!=null && resumedFixture.Plan.Goal.Id==interruptedFixture.Plan.Goal.Id &&
                            resumedFixture.Plan.Steps.Single().Tool==WorkflowTool.Uptime && resumedFixture.Approval==null,
                            "Tras reiniciar propone únicamente el paso pendiente con autorización nueva");
                        if(resumedFixture==null){Shutdown(1);return;}
                        SendMemoryFixture("Sí");objectiveStage++;break;
                    case 1:
                        if(workflowCurrent!=null)return;
                        SmartResult(resumedFixture.State==WorkflowState.Complete && resumedFixture.Results.Count==1 &&
                            lastSpoken.Contains("Windows lleva"),"Reanuda con la métrica real pendiente y conserva el resultado anterior");
                        vault.Store("test-fixture-for-local-plan");
                        settings.Intelligence.Enabled=settings.Intelligence.Verified=true;
                        planTransport=new PlanFixtureTransport();
                        chatService=new ConversationService(usageLedger,planTransport);
                        AddLine("user","Texto privado sintético que no debe salir",true);
                        const string objective="Revisa recursos del equipo";
                        RunWorkflowProposal(objective,WorkflowProposal.Context(objective),new TextBlock());
                        objectiveStage++;break;
                    case 2:
                        if(busyConversation)return;
                        var proposal=workflowPending;
                        SmartResult(planTransport.Calls==1 && planTransport.Scoped && proposal!=null && proposal.Plan.Goal.Kind=="propuesta" &&
                            proposal.Plan.ReadOnly && proposal.Plan.Steps.Count==2 && proposal.Approval==null && workflowCurrent==null,
                            "Transporte simulado genera propuesta acotada sin memoria, permisos nuevos ni ejecución automática");
                        if(proposal==null){Shutdown(1);return;}
                        workflowPending=null;StartWorkflow(proposal,"Confirmación de prueba local",false);objectiveStage++;break;
                    case 3:
                        if(workflowCurrent!=null)return;
                        SmartResult(workflows.History.Last().State==WorkflowState.Complete &&
                            workflows.History.Last().Results.Count==2,"El plan simulado aprobado comprueba RAM y disco con herramientas reales");
                        Shutdown(smartFailed?1:0);break;
                }
            }
            catch(Exception e){SmartResult(false,e.ToString());Shutdown(1);}
        }

        void SeedInterruptedObjective()
        {
            if(objectiveStage==0)
            {
                settings.Voice=false;workflows.Level=1;
                var plan=Workflows.Make("Recuperación de prueba",WorkflowTool.Disk,WorkflowTool.Uptime);
                plan.Goal=new AgentGoal{Kind="diagnóstico",Context="Perfil de ensayo",Acceptance="Observar dos métricas de Windows",
                    Seconds=60,StepLimit=2,PauseAfter=1};
                plan.TimeoutSeconds=60;
                var run=CreateWorkflow(plan,"chat");
                StartWorkflow(run,"Confirmación de prueba",false);
                objectiveStage++;return;
            }
            var latest=workflows.History.Single();
            if(objectiveStage==1)
            {
                if(latest.State!=WorkflowState.Paused)return;
                SmartResult(latest.Cursor==1 && latest.Results.Single().State==WorkflowState.Complete,
                    "Windows verifica el espacio de disco y pausa antes del segundo paso");
                WorkflowPowerChanged(null,new PowerModeChangedEventArgs(PowerModes.Suspend));
                objectiveStage++;return;
            }
            if(workflowCurrent!=null)return;
            SmartResult(latest.State==WorkflowState.Interrupted,"Evento de suspensión simulado guarda el punto de recuperación");
            Shutdown(smartFailed?1:0);
        }
    }
}
