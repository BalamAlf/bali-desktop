using System;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace BaliDesktop
{
    static partial class WorkflowProposal
    {
        static readonly Dictionary<string,WorkflowTool> Catalog=new Dictionary<string,WorkflowTool>(StringComparer.Ordinal)
        {
            {"agenda",WorkflowTool.Agenda},{"pendientes",WorkflowTool.Pending},{"vencidos",WorkflowTool.Overdue},
            {"cpu",WorkflowTool.Cpu},{"ram",WorkflowTool.Ram},{"disco",WorkflowTool.Disk},
            {"procesos",WorkflowTool.Processes},{"temporales",WorkflowTool.Temp},{"aplicaciones",WorkflowTool.Apps}
        };
        public static ChatContext Context(string objective)
        {
            if(String.IsNullOrWhiteSpace(objective) || objective.Length>180 || MemoryBook.LooksSensitive(objective))
                return null;
            var context=new ChatContext();
            context.Messages.Add(new ChatLine("system","Propón solo consultas locales. Responde exclusivamente con un arreglo JSON de hasta 8 objetos. "+
                "Cada objeto lleva los campos id y despues. id debe ser uno de "+String.Join(", ",Catalog.Keys)+
                ". despues es -1 para independiente o el índice empezando en 0 de una consulta anterior. No uses otros campos. Si no se puede representar, devuelve []."));
            context.Messages.Add(new ChatLine("user",objective.Trim()));
            context.Budget=8+context.Messages.Sum(line=>ChatContext.Measure(line));
            context.Categories.Add("Solo objetivo explícito de automatización");
            return context;
        }
        public static WorkflowPlan Parse(string json,string objective)
        {
            if(String.IsNullOrEmpty(json) || json.Length>3000)return null;
            try
            {
                var entries=new JavaScriptSerializer{MaxJsonLength=3000,RecursionLimit=6}.DeserializeObject(json) as object[];
                if(entries==null || entries.Length==0 || entries.Length>8)return null;
                var plan=new WorkflowPlan{Intent="Diagnóstico propuesto",Objective=Workflows.SafeObjective(objective,"Diagnóstico propuesto")};
                foreach(var entry in entries)
                {
                    var item=entry as Dictionary<string,object>;
                    object id, dependency;WorkflowTool tool;
                    if(item==null || item.Count!=2 || !item.TryGetValue("id",out id) || !(id is string) ||
                        !Catalog.TryGetValue((string)id,out tool) || !item.TryGetValue("despues",out dependency) ||
                        !(dependency is int) || (int)dependency < -1 || (int)dependency>=plan.Steps.Count)return null;
                    plan.Steps.Add(new WorkflowStep{Tool=tool,After=(int)dependency});
                }
                return plan;
            }
            catch(ArgumentException){return null;}
            catch(InvalidOperationException){return null;}
        }
    }
    sealed partial class BaliApp
    {
        void RequestWorkflowProposal(string objective,TextBlock report)
        {
            var context=WorkflowProposal.Context(objective);
            if(context==null){report.Text="Escribe un objetivo breve sin datos personales ni credenciales.";return;}
            if(privateMemorySession || !workflowWritable || workflows.Level==0 || workflowCurrent!=null || workflowPending!=null || busyConversation ||
                capture!=null || transcription!=null || !settings.Intelligence.Enabled || !settings.Intelligence.Verified || !vault.Exists)
            {report.Text="La propuesta necesita el nivel Asistido, DeepSeek configurado y ningún turno activo.";return;}
            var day=DateTime.Now.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            if(workflows.OnlineDay!=day){workflows.OnlineDay=day;workflows.OnlineAttempts=0;}
            if(workflows.OnlineAttempts>=workflows.OnlineDaily){report.Text="Alcanzaste el límite diario de propuestas.";return;}
            if(MessageBox.Show(panel,"¿Enviar este objetivo a DeepSeek? La consulta puede consumir parte de tu presupuesto.","Propuesta de diagnóstico",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            workflows.OnlineAttempts++;TrySaveWorkflow();
            if(!workflowWritable)return;
            RunWorkflowProposal(objective,context,report);
        }
        void RunWorkflowProposal(string objective,ChatContext context,TextBlock report)
        {
            RunOnline(objective,false,report,proposal:answer=>
            {
                var plan=WorkflowProposal.Parse(answer,objective);
                if(plan==null){report.Text="DeepSeek no devolvió un plan compatible.";return;}
                plan.Goal=new AgentGoal{Kind="propuesta",Context="Objetivo explícito enviado con autorización",
                    Acceptance="Cada consulta local debe devolver un resultado comprobable.",OnlineRequests=1,
                    StepLimit=Math.Min(8,workflows.MaxSteps),Seconds=Math.Min(75,workflows.MaxSeconds),RetryLimit=Math.Min(1,workflows.Retries)};
                plan.TimeoutSeconds=plan.Goal.Seconds;
                ProposeWorkflow(plan,"panel",false);
                report.Text=workflowPending==null?"La propuesta no pasó la validación local.":"Revisa y confirma la propuesta en Automatizaciones.";
            },proposalContext:context);
        }
    }
}
