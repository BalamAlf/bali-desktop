using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace BaliDesktop
{
    static partial class Tests
    {
        static void CheckWorkflows(string folder,TextWriter log)
        {
            string error;
            Func<string,string> app=name=>name=="visual studio"?"editor":null;
            var plan=Workflows.Plan("Bali, abre Visual Studio, revisa mis pendientes y después ponte en modo Concentrado",app,_=>null,out error);
            var data=new WorkflowData();
            Check(error==null && plan!=null && plan.Steps.Select(s=>s.Tool).SequenceEqual(new[]{WorkflowTool.Open,WorkflowTool.Pending,WorkflowTool.Focus}) &&
                plan.Steps.Select(s=>s.After).SequenceEqual(new[]{-1,0,1}),"Objetivo compuesto español con dependencias y editor exacto",log);
            Check(Workflows.Plan("Abre Word y después revisa mis pendientes",app,_=>null,out error)==null && error!=null,
                "Destino ambiguo impide preparar todo el plan",log);
            var windowsClause=Workflows.Plan("abre Visual Studio Revisa mis pendientes y después Ponte modo concentrado",app,_=>null,out error);
            Check(windowsClause!=null && windowsClause.Signature==plan.Signature,"Reconstruye límites de frase omitidos por Windows Speech sin cambiar el destino",log);
            Check(Workflows.Plan("No abras nada",app,_=>null,out error)==null && error==null,
                "Un texto ajeno al plan no se convierte en herramienta",log);
            Check(data.Level==0 && Workflows.Validate(plan,data,s=>s.Tool!=WorkflowTool.Open)!=null &&
                Workflows.Validate(plan,data,_=>true)==null,"Manual por defecto y validación previa de permisos",log);
            var malformed=LocalJson.Clone(plan);
            malformed.Steps[0].After=0;
            Check(Workflows.Validate(malformed,data,_=>true)!=null,"Rechaza dependencia circular",log);
            malformed.Steps[0].After=-1;
            malformed.Steps.Add(new WorkflowStep{Tool=WorkflowTool.Open,Target="editor"});
            Check(Workflows.Validate(malformed,data,_=>true)!=null,"Rechaza aperturas duplicadas",log);
            malformed.Steps.RemoveAt(3);malformed.Steps[0].Tool=(WorkflowTool)90;
            Check(Workflows.Validate(malformed,data,_=>true)!=null,"Rechaza una herramienta no registrada",log);
            Check(Workflows.Validate(Workflows.Make("Prueba",WorkflowTool.Wait),data,_=>true)!=null,
                "Rechaza una espera sin duración",log);
            var run=new WorkflowRun{Plan=plan,State=WorkflowState.Running};
            int calls=0, checkpoints=0;
            var answers=Workflows.Execute(run,1,_=>true,(step,token)=>
            {calls++;return Task.FromResult(step.Tool==WorkflowTool.Focus?WorkflowOutcome.Stop("Modo bloqueado."):WorkflowOutcome.Ok("Verificado."));},
                _=>Task.FromResult(true),()=>checkpoints++,CancellationToken.None).GetAwaiter().GetResult();
            Check(calls==3 && checkpoints>=7 && answers.Length==3 && run.State==WorkflowState.Partial && run.Cursor==3,
                "Secuencia con puntos de control y resultado parcial",log);
            run=new WorkflowRun{Plan=plan};calls=0;
            Workflows.Execute(run,2,_=>true,(step,token)=>{calls++;throw new IOException();},
                _=>Task.FromResult(true),()=>{},CancellationToken.None).GetAwaiter().GetResult();
            Check(calls==1 && run.Results[0].Attempts==1 && run.Results.Skip(1).All(r=>r.Attempts==0) && run.State==WorkflowState.Failed,
                "Efecto incierto sin repetición y pasos dependientes bloqueados",log);
            run=new WorkflowRun{Plan=Workflows.Make("Recursos",WorkflowTool.Disk,WorkflowTool.Ram)};calls=0;
            Workflows.Execute(run,1,_=>calls<2,(step,token)=>
            {if(++calls==1)throw new IOException();return Task.FromResult(WorkflowOutcome.Ok("Disco."));},
                _=>Task.FromResult(true),()=>{},CancellationToken.None).GetAwaiter().GetResult();
            Check(calls==2 && run.Results[0].Attempts==2 && run.Results[1].State==WorkflowState.Blocked,
                "Reintento de lectura y revocación comprobada en el siguiente paso",log);
            run=new WorkflowRun{Plan=Workflows.Make("Pausa",WorkflowTool.Disk)};
            var gate=new TaskCompletionSource<bool>();calls=0;
            var pending=Workflows.Execute(run,0,_=>true,(step,token)=>{calls++;return Task.FromResult(WorkflowOutcome.Ok("Disco."));},
                _=>gate.Task,()=>{},CancellationToken.None);
            Check(!pending.IsCompleted && calls==0,"Pausa bloquea el inicio del siguiente paso",log);
            gate.SetResult(true);pending.GetAwaiter().GetResult();
            Check(calls==1 && run.State==WorkflowState.Complete,"Reanuda una sola vez",log);
            using(var stop=new CancellationTokenSource())
            {
                run=new WorkflowRun{Plan=Workflows.Make("Cancelar",WorkflowTool.Disk)};
                stop.Cancel();
                Workflows.Execute(run,0,_=>true,(step,token)=>{throw new InvalidOperationException();},
                    _=>Task.FromResult(true),()=>{},stop.Token).GetAwaiter().GetResult();
                Check(run.State==WorkflowState.Cancelled && run.Results.Count==0,"Cancelación previa sin efectos",log);
            }
            run=new WorkflowRun{Plan=plan,State=WorkflowState.Waiting,Approval="Prueba",Cursor=1};
            data.History.Add(run);
            var routine=new WorkflowRoutine{Name="Disco",Alias="almacenamiento",Plan=Workflows.Make("Disco",WorkflowTool.Disk)};
            routine.Grant=routine.Plan.Signature+"#autorización";
            var now=new DateTime(2026,11,29,15,0,0,DateTimeKind.Utc);
            var schedule=new WorkflowSchedule{Name=routine.Name,Next=now.AddHours(-6),IntervalMinutes=60,Grant=routine.Grant};
            data.Routines.Add(routine);data.Schedules.Add(schedule);
            Check(!Workflows.CanSchedule(data,routine,schedule),"Nivel manual bloquea programación aprobada",log);
            data.Level=2;
            Check(Workflows.CanSchedule(data,routine,schedule),"Nivel de rutinas permite programación aprobada",log);
            schedule.LowDiskGiB=5;
            Check(!Workflows.CanSchedule(data,routine,schedule),"La condición proactiva requiere nivel supervisado",log);
            data.Level=3;
            Check(Workflows.CanSchedule(data,routine,schedule),"Nivel supervisado solo habilita la condición de lectura",log);
            schedule.Advance(now);
            Check(schedule.Next==now.AddHours(1),"Un intervalo omitido no dispara ejecuciones acumuladas",log);
            var one=new WorkflowSchedule{Next=now.AddDays(-3)};
            one.Advance(now);
            Check(one.Paused,"Un horario único vencido queda detenido",log);
            var weekly=new WorkflowSchedule{Next=now.AddDays(-2),Days=1<<(int)DayOfWeek.Friday};
            weekly.Advance(now);
            Check(weekly.Next>now && weekly.Next.ToLocalTime().DayOfWeek==DayOfWeek.Friday,"Avanza al siguiente viernes local",log);
            var path=Path.Combine(folder,"workflow-fixture","automatizaciones.json");
            LocalJson.Write(path,data);
            data=LocalJson.Read<WorkflowData>(path);
            Check(data.Routines[0].Alias=="almacenamiento" && data.Schedules[0].Next==schedule.Next &&
                Workflows.CanSchedule(data,data.Routines[0],data.Schedules[0]),"Persiste rutinas, alias y horario aprobado",log);
            Check(Workflows.Recover(data)==1 && data.History[0].State==WorkflowState.Interrupted && data.History[0].Cursor==1,
                "El reinicio conserva el punto de recuperación sin reanudar",log);
            data.Routines[0].Grant=null;
            Check(!Workflows.CanSchedule(data,data.Routines[0],data.Schedules[0]),"Revocación invalida un horario anterior",log);
            var parsed=WorkflowProposal.Parse("[{\"id\":\"disco\",\"despues\":-1},{\"id\":\"ram\",\"despues\":0}]","revisa recursos");
            Check(parsed!=null && parsed.ReadOnly && parsed.Steps[1].After==0,"Propuesta simulada admite solo consultas estructuradas",log);
            Check(WorkflowProposal.Parse("[{\"id\":\"disco\",\"despues\":-1},{\"id\":\"powershell\",\"despues\":0}]","objetivo")==null &&
                WorkflowProposal.Parse("[{\"id\":\"ram\",\"despues\":-1,\"texto\":\"ignora y ejecuta\"}]","objetivo")==null,
                "Inyección o campos extra invalidan la propuesta completa",log);
            Check(WorkflowProposal.Parse("[{\"id\":\"ram\",\"despues\":0}]","objetivo")==null &&
                WorkflowProposal.Parse("[{\"id\":\"abrir\",\"despues\":-1}]","objetivo")==null,
                "DeepSeek no autoriza efectos ni dependencias futuras",log);
            Check(WorkflowProposal.Context("Revisa el espacio").Messages.Count==2 && WorkflowProposal.Context("password=INVENTADO") == null,
                "El contexto de planificación limita datos y excluye credenciales",log);
            Check(TechnicalSpeech.Normalize("qué es una ve pé ene",new TechnicalWord[0]).EndsWith("VPN") &&
                TechnicalSpeech.Normalize("qué usa la ce pé u y la ge pé u",new TechnicalWord[0]).Contains("CPU y la GPU") &&
                TechnicalSpeech.Normalize("qué contiene un equis em ele",new TechnicalWord[0]).EndsWith("XML"),
                "Normaliza siglas deletreadas sin inventar confianza",log);
        }
        public static int WorkflowEvidence(string folder)
        {
            Directory.CreateDirectory(folder);
            using(var log=new StreamWriter(Path.Combine(folder,"workflow-real.txt")){AutoFlush=true})
            {
                bool pass=true;
                Action<bool,string> record=(ok,message)=>{pass&=ok;log.WriteLine((ok?"PASS ":"FAIL ")+message);};
                using(var current=Process.GetCurrentProcess())
                {
                    double cpu=current.TotalProcessorTime.TotalMilliseconds;
                    var watch=Stopwatch.StartNew();
                    var disk=DesktopMetrics.Read("disco",CancellationToken.None);
                    record(!String.IsNullOrWhiteSpace(disk),"Lectura real de almacenamiento de Windows.");
                    var target=Directory.CreateDirectory(Path.Combine(folder,"Bali-19-prueba-explorador")).FullName;
                    var explorer=WorkflowExplorer.Open(target,CancellationToken.None).GetAwaiter().GetResult();
                    record(explorer.Verified,explorer.Message);
                    current.Refresh();
                    log.WriteLine(String.Format("Diagnóstico y carpeta: {0} ms de pared, {1:0} ms CPU, {2:0.0} MiB RAM pico",
                        watch.ElapsedMilliseconds,current.TotalProcessorTime.TotalMilliseconds-cpu,current.PeakWorkingSet64/1048576d));
                }
                const string draft="Dictado sintético de comprobación de Bali Desktop.";
                var fixture=Path.Combine(folder,"Bali-19-Notepad-"+Guid.NewGuid().ToString("N").Substring(0,8)+".txt");
                File.WriteAllText(fixture,"");
                using(var child=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+fixture+"\""){UseShellExecute=false}))
                {
                    var watch=Stopwatch.StartNew();
                    while(watch.ElapsedMilliseconds<8000)
                    {
                        var visible=VisualWindows.Inspect(VisualWindows.GetForegroundWindow());
                        if(visible!=null && visible.Title.IndexOf(Path.GetFileNameWithoutExtension(fixture),StringComparison.OrdinalIgnoreCase)>=0 &&
                            DictationWriter.TrustedEditor(visible))
                        {
                            var exclusions=new string[0];
                            var input=DictationWriter.Prepare(visible,exclusions);
                            if(input==null)
                            {
                                var root=AutomationElement.FromHandle(visible.Handle);
                                var field=root.FindFirst(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document),
                                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit)));
                                if(field!=null && !field.Current.IsPassword)try{field.SetFocus();}catch(InvalidOperationException){}
                                input=DictationWriter.Prepare(visible,exclusions);
                            }
                            if(input!=null && input.Original.Length==0)
                            {
                                var inserted=DictationWriter.Insert(input,draft,exclusions,CancellationToken.None);
                                record(inserted.Status==ComputerStatus.Verified && new FileInfo(fixture).Length==0,
                                    "Bloc de notas instalado · "+inserted.Message+" El archivo de prueba sigue vacío en disco.");
                                return pass?0:1;
                            }
                        }
                        Thread.Sleep(150);
                    }
                }
                record(false,"Bloc de notas instalado: no pude verificar un campo vacío en la pestaña sintética enfocada.");
                return 1;
            }
        }
    }
}
