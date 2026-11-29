using System;
using System.Diagnostics;
using System.Linq;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        int workflowQaStep;
        bool workflowQaFailed, workflowQaMouth, workflowQaMicrophone;
        double workflowQaStart, workflowQaCpu;

        void WorkflowValidationTick(double now)
        {
            if(now>65){WorkflowQa(false,"Tiempo máximo de la prueba flotante alcanzado.");Shutdown(1);return;}
            workflowQaMicrophone|=(speaking || speechPending) && capture!=null;
            switch(workflowQaStep)
            {
                case 0:
                    if(now<4)return;
                    using(var process=Process.GetCurrentProcess())
                        WriteResult(String.Format("Reposo inicial · CPU {0:0.00} s · RAM {1:0.0} MiB",process.TotalProcessorTime.TotalSeconds,process.WorkingSet64/1048576d));
                    settings.Intelligence.ContinuousVoice=false;
                    settings.Intelligence.Enabled=false;
                    workflows.Level=1;
                    floatingActive=true;
                    sttNeedsReview=true;
                    RouteFloating("Bali, revisa el estado de mi computadora");
                    WorkflowQa(WorkflowAwaitsAnswer() && workflowCurrent==null && panel==null &&
                        workflows.History.Last().Plan.Steps.Count==5,"Transcripción Whisper simulada prepara cinco pasos y espera autorización con el chat cerrado");
                    workflowQaStep++;
                    break;
                case 1:
                    workflowQaMouth|=face.SpeechMouth.HasValue && face.SpeechMouth.Value.Opening>.12;
                    if(capture==null)return;
                    WorkflowQa(workflowQaMouth && visemeCount>0 && !speaking && !speechPending,
                        "Helena y visemas reales. El micrófono se rearma después de la pregunta de confirmación");
                    StopListening();floatingDetector=null;floatingRearm=0;
                    lastSpeech=new SpeechResult{Text="sí",Confidence=.94,Provider="Windows simulado"};
                    sttNeedsReview=false;
                    workflowQaStart=now;
                    using(var process=Process.GetCurrentProcess())workflowQaCpu=process.TotalProcessorTime.TotalSeconds;
                    RouteFloating("sí");
                    workflowQaStep++;
                    break;
                case 2:
                    if(workflowCurrent!=null || workflowSpeech!=null || speechPending || speaking)return;
                    var run=workflows.History.Last();
                    WorkflowQa(run.State==WorkflowState.Complete && run.Results.Count==5 && run.Results.All(r=>r.State==WorkflowState.Complete),
                        "Confirmación Windows simulada activa cinco comprobaciones reales de Windows verificadas");
                    WorkflowQa(panel==null && chatService==null && usageLedger.Rows.Count==0 && !workflowQaMicrophone && visemeCount>0,
                        "Resultado hablado con visemas, sin chat, sin captura simultánea y sin uso de DeepSeek");
                    WorkflowQa(SaveWorkflowRoutine("Recursos de prueba","mi equipo",run.Plan).StartsWith("Rutina guardada",StringComparison.Ordinal) &&
                        WorkflowNamed("mi equipo").Plan.Signature==run.Plan.Signature && WorkflowNamed("mi equipo").Grant==null,
                        "Aprendizaje explícito guarda los pasos y un alias sin conceder permiso recurrente");
                    using(var process=Process.GetCurrentProcess())
                        WriteResult(String.Format("Recorrido con síntesis · {0:0.00} s pared · {1:0.00} s CPU · {2:0.0} MiB RAM · ejecución local {3:0.00} s",
                            now-workflowQaStart,process.TotalProcessorTime.TotalSeconds-workflowQaCpu,
                            process.WorkingSet64/1048576d,(run.Ended-run.Started).TotalSeconds));
                    var disk=new WorkflowRoutine{Name="Disco programado",Plan=Workflows.Make("Disco programado",WorkflowTool.Disk)};
                    disk.Grant=disk.Plan.Signature+"#prueba";
                    workflows.Routines.Add(disk);
                    workflows.Level=2;
                    settings.Voice=false;
                    workflows.Schedules.Add(new WorkflowSchedule{Name=disk.Name,Grant=disk.Grant,Next=DateTime.UtcNow.AddHours(-1),IntervalMinutes=60});
                    workflows.Schedules.Add(new WorkflowSchedule{Name=disk.Name,Grant=disk.Grant,Next=DateTime.UtcNow.AddSeconds(-1)});
                    SaveWorkflows();
                    workflowQaStep++;
                    break;
                case 3:
                    var scheduled=workflows.History.Where(r=>r.Origin=="programada").ToArray();
                    if(scheduled.Length<2 || workflowCurrent!=null)return;
                    WorkflowQa(scheduled.Length==2 && scheduled[0].State==WorkflowState.Skipped &&
                        scheduled[1].State==WorkflowState.Complete && scheduled[1].Results.Count==1 &&
                        workflows.Schedules.Count(s=>s.Paused)==1 && workflows.Schedules.Single(s=>!s.Paused).Next>DateTime.UtcNow,
                        "Un horario vencido se omite y un horario vigente ejecuta una sola consulta real");
                    var reloaded=LocalJson.Read<WorkflowData>(workflowFile);
                    WorkflowQa(reloaded.History.Count(r=>r.Origin=="programada")==2 &&
                        reloaded.Schedules.Count==2 && reloaded.Schedules.All(s=>s.Paused || s.Next>DateTime.UtcNow),
                        "El horario consumido y su resultado sobreviven a recargar el archivo local");
                    workflowQaStep++;
                    Shutdown(workflowQaFailed?1:0);
                    break;
            }
        }
        void WorkflowQa(bool ok,string name)
        {
            workflowQaFailed|=!ok;
            WriteResult((ok?"PASS ":"FAIL ")+name);
        }
    }
}
