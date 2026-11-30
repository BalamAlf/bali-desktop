using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;

namespace BaliDesktop
{
    static partial class Tests
    {
        static void CheckInitiatives(TextWriter log)
        {
            var utc=new DateTime(2026,11,29,16,0,0,DateTimeKind.Utc);
            var options=new ProactiveOptions();options.Normalize();
            Check(options.Level==0 && !options.Speak && options.Categories==63,"Iniciativa: el perfil existente queda en silencio por defecto",log);
            var legacy=new ProactiveOptions{Enable=true,Daily=true,Routines=true};legacy.Normalize();
            Check(legacy.Level==1 && !legacy.Speak && legacy.Categories==3,"Iniciativa: migra la elección previa de agenda y rutinas al nivel discreto",log);
            var facts=new InitiativeFacts{Due=1,Overdue=2,Project=Guid.NewGuid(),ProjectPending=3,Composed=true,ProcedureCount=2,
                ProcedureKey="procedimiento-0",ProcedureId="ejecución-de-prueba",HighSamples=2,ErrorKey="error-0",Contradiction=true};
            var choices=InitiativeDetector.Find(facts,utc,utc).ToArray();
            var day=choices.Single(x=>x.Action==InitiativeAction.Day);
            var compound=choices.Single(x=>x.Action==InitiativeAction.Project);
            Check(choices.Length==6 && day.Message.Contains("3 pendientes") && compound.Routine==facts.ProcedureId &&
                compound.Project==facts.Project && compound.Reason.Contains("herramientas vigentes"),
                "Iniciativa: combina agenda, proyecto y procedimiento verificado en una propuesta nueva",log);
            Check(!InitiativeDetector.Find(new InitiativeFacts{HighSamples=1},utc,utc).Any() &&
                choices.Any(x=>x.Action==InitiativeAction.Error) && choices.Any(x=>x.Action==InitiativeAction.Review),
                "Iniciativa: mantenimiento sostenido, recuperación vinculada y curiosidad sustentada",log);
            Check(InitiativePolicy.Silent(23,22,8) && InitiativePolicy.Silent(7,22,8) &&
                !InitiativePolicy.Silent(8,22,8) && !InitiativePolicy.Silent(22,22,22),"Iniciativa: horas silenciosas cruzan medianoche",log);
            Check(InitiativePolicy.CanPresent(2,Mode.Libre,false,false,true,true,20,utc,22,8) &&
                !InitiativePolicy.CanPresent(2,Mode.Concentrado,false,false,true,true,20,utc,22,8) &&
                !InitiativePolicy.CanPresent(2,Mode.Descanso,false,false,true,true,20,utc,22,8) &&
                !InitiativePolicy.CanPresent(2,Mode.Interactivo,true,false,true,true,20,utc,22,8) &&
                !InitiativePolicy.CanPresent(2,Mode.Interactivo,false,true,true,true,20,utc,22,8) &&
                !InitiativePolicy.CanPresent(2,Mode.Interactivo,false,false,false,true,20,utc,22,8) &&
                !InitiativePolicy.CanPresent(2,Mode.Interactivo,false,false,true,true,3,utc,22,8),
                "Iniciativa: protege concentración, descanso, escritura, pantalla completa y bloqueo",log);
            options.Level=2;options.Frequency=15;
            Check(InitiativePolicy.Score(day,options,true,.8)<InitiativePolicy.Score(day,options,true,.1) &&
                InitiativePolicy.Decide(day,options,utc,true,.1)==null,"Iniciativa: puntúa evidencia, urgencia y coste de interrupción",log);
            Check(InitiativePolicy.Add(options,day,utc,"Mostrada",.8) && !InitiativePolicy.Add(options,day,utc,"Mostrada",.8) &&
                !InitiativePolicy.BudgetAvailable(options,utc.AddMinutes(14)),"Iniciativa: deduplicación y presupuesto tras una muestra",log);
            var record=options.Journal.Single();
            double before=InitiativePolicy.Score(day,options,true,.1);
            InitiativePolicy.React(options,day,record,InitiativeReaction.Later,utc,true);
            Check(InitiativePolicy.Decide(day,options,utc.AddMinutes(29),true,.1)!=null &&
                InitiativePolicy.Decide(day,options,utc.AddMinutes(31),true,.1)==null &&
                before==InitiativePolicy.Score(day,options,true,.1),"Iniciativa: posponer conserva vigencia sin contar como rechazo",log);
            Check(InitiativePolicy.Add(options,day,utc.AddMinutes(31),"Mostrada",.8),"Iniciativa: permite recuperar la sugerencia pospuesta",log);
            InitiativePolicy.React(options,day,options.Journal.Last(),InitiativeReaction.Reject,utc.AddMinutes(31),true);
            Check(InitiativePolicy.Score(day,options,true,.1)<before && InitiativePolicy.Score(day,options,false,.1)==before &&
                options.Journal.First().Reaction=="Pospuesta","Iniciativa: rechazo explícito solo reduce la categoría con aprendizaje activo",log);
            InitiativePolicy.React(options,day,options.Journal.Last(),InitiativeReaction.Never,utc,true);
            var tomorrow=InitiativeDetector.Find(new InitiativeFacts{Due=4},utc.AddDays(1),utc.AddDays(1)).Single();
            Check(InitiativePolicy.Decide(tomorrow,options,utc.AddDays(1),true,.1)=="Descartada permanentemente",
                "Iniciativa: respeta el descarte persistente",log);
            options.Categories=0;var restored=LocalJson.Clone(options);restored.Normalize();
            Check(restored.Categories==0 && restored.Journal.Count==2 && restored.Muted.Contains(day.Key) &&
                !restored.Journal.Any(x=>x.Reason.Contains("ejecución-de-prueba")),"Iniciativa: reinicio conserva prohibiciones y metadatos acotados",log);
            Check(InitiativePolicy.Decide(day,new ProactiveOptions{Level=2},utc.AddDays(2),true,.1)=="Caducó" &&
                InitiativePolicy.Parse("¿Por qué me sugeriste eso?")==InitiativeReaction.Why &&
                InitiativePolicy.Parse("No quiero habilitar esto")==InitiativeReaction.None,"Iniciativa: caducidad y respuestas explícitas",log);
            Check(RunInitiativeSimulation(7,2,1,null)>0 && RunInitiativeSimulation(7,0,1,null)==0,
                "Iniciativa: el laboratorio distingue evaluación contextual frente a motor apagado",log);
            CheckInitiativeRecall(utc,log);
        }

        static void CheckInitiativeRecall(DateTime utc,TextWriter log)
        {
            var project=Guid.NewGuid();
            var first=new ConversationMemory{Text="La corrección fue recargar el adaptador del túnel",Entities="VPN Atlas",Kind="Episódica",Source="Ensayo Atlas",
                Approved=true,State="Activo",Project=project,Date=utc.AddDays(-2)};
            var second=new ConversationMemory{Text="CS1002 se resolvió revisando el separador del generador",Entities="XML CS1002 Atlas",Kind="Procedimental",
                Source="Ensayo compilación",Approved=true,State="Activo",Project=project,Date=utc.AddDays(-1)};
            var misleading=new ConversationMemory{Text="VPN de otro proyecto",Entities="Atlas VPN",Approved=true,State="Activo",Project=Guid.NewGuid(),Date=utc};
            var expired=new ConversationMemory{Text="Configuración antigua del túnel VPN",Entities="VPN Atlas",Approved=true,State="Activo",
                Project=project,Date=utc.AddDays(-7),Expires=utc.AddDays(-1)};
            var data=new[]{first,second,misleading,expired};
            var index=new ContextMemoryIndex(data);
            var cases=new[]{
                Tuple.Create("Qué arreglo usamos para la falla del túnel",first),Tuple.Create("Fallo VPN de Atlas",first),
                Tuple.Create("Cómo corregimos CS1002",second),Tuple.Create("Qué decidimos sobre XML en Atlas",second),
                Tuple.Create("Configuración antigua del túnel VPN",first),Tuple.Create("Quién editó la factura del cliente",(ConversationMemory)null)};
            var watch=Stopwatch.StartNew();
            int correct=cases.Count(x=>ReferenceEquals(index.Find(x.Item1,utc,project,false,false,1).FirstOrDefault(),x.Item2));
            watch.Stop();
            log.WriteLine(String.Format("Memoria 1.13: {0}/{1} primeros resultados · {2:0.000} ms conjunto · aislamiento y caducidad",correct,cases.Length,watch.Elapsed.TotalMilliseconds));
            Check(correct==cases.Length && index.Find("vpn",utc,project,false,false,5).All(x=>x.Project==project && x!=expired) &&
                index.Find("CS1002",utc,project,false,false,1).Single().Source=="Ensayo compilación",
                "Iniciativa: recupera paráfrasis, códigos y procedencia sin cruzar proyectos ni usar recuerdos vencidos",log);
        }

        public static int InitiativeSimulation(string output)
        {
            Directory.CreateDirectory(output);
            using(var log=new StreamWriter(Path.Combine(output,"iniciativas-simuladas.txt")))
            {
                log.WriteLine("Simulación determinista · intervalos de 30 min · señales sintéticas");
                for(int profile=0;profile<6;profile++)
                    foreach(int days in new[]{1,7,30,90})
                    {
                        RunInitiativeSimulation(days,0,profile,log);
                        RunInitiativeSimulation(days,2,profile,log);
                    }
            }
            return 0;
        }

        static int RunInitiativeSimulation(int days,int level,int profile,TextWriter log)
        {
            var options=new ProactiveOptions{Level=level};
            var utc=new DateTime(2026,11,1,14,0,0,DateTimeKind.Utc);
            var rng=new Random(97+profile);
            int shown=0, detected=0, suppressed=0, interruptions=0, repeated=0, accepted=0, rejected=0, deferred=0, procedures=0;
            var primary=new Guid("637a4ff2-8d56-4da8-a0a9-24a710540601");
            var other=new Guid("637a4ff2-8d56-4da8-a0a9-24a710540602");
            var timer=Stopwatch.StartNew();
            for(int i=0;i<48*days && level>0;i++,utc=utc.AddMinutes(30))
            {
                var local=utc.ToLocalTime();
                bool work=local.Hour>=8 && local.Hour<18+rng.Next(2);
                var mode=profile==0 && work?Mode.Concentrado:Mode.Libre;
                bool full=profile==2 && i%9==0;
                bool procedureOnly=work && (i/48+i%48)%11==0;
                var facts=new InitiativeFacts{Due=work && i%2==0 && !procedureOnly?2:0,Overdue=work && i%3==0 && !procedureOnly?1:0,Project=profile==5 && i%2==0?other:primary,
                    ProjectPending=work && !procedureOnly?2:0,ProjectActivity=utc.AddDays(-4),ProcedureCount=i%6==0 || procedureOnly?3:0,
                    ProcedureKey=procedureOnly || i%6==0?"procedimiento-ensayo":null,ProcedureId="plan-fixture",Composed=i%6==0 && work,
                    HighSamples=work && i%11==0?2:0,Returned=work && i%7==0,LongSession=work && i%5==0};
                var ranked=InitiativeDetector.Find(facts,local,utc).OrderByDescending(x=>InitiativePolicy.Score(x,options,true,.2)).ToArray();
                detected+=ranked.Length;
                bool allowed=InitiativePolicy.CanPresent(level,mode,!work,full,true,true,25,local,options.QuietStart,options.QuietEnd);
                if(!allowed || !InitiativePolicy.BudgetAvailable(options,utc)){suppressed+=ranked.Length;continue;}
                var candidate=ranked.FirstOrDefault(x=>InitiativePolicy.Decide(x,options,utc,true,.2)==null);
                if(candidate==null){suppressed+=ranked.Length;continue;}
                suppressed+=ranked.Length-1;
                if(!InitiativePolicy.Add(options,candidate,utc,"Mostrada",InitiativePolicy.Score(candidate,options,true,.2)))
                {repeated++;continue;}
                shown++;if(!allowed)interruptions++;
                if(candidate.Action==InitiativeAction.Procedure)procedures++;
                var reaction=profile==1?InitiativeReaction.Accept:profile==3?InitiativeReaction.Reject:
                    profile==4?InitiativeReaction.None:shown%3==0?InitiativeReaction.Later:InitiativeReaction.None;
                if(reaction==InitiativeReaction.Accept)accepted++;
                if(reaction==InitiativeReaction.Reject)rejected++;
                if(reaction==InitiativeReaction.Later)deferred++;
                InitiativePolicy.React(options,candidate,options.Journal.Last(),reaction,utc,true);
            }
            if(log!=null)log.WriteLine(String.Format("{0} días · perfil {1} · nivel {2} · detectadas {3} · mostradas {4} · suprimidas {5} · inoportunas {6} · duplicados bloqueados {7} · aceptadas {8} · rechazadas {9} · pospuestas {10} · procedimientos {11} · {12:0.0} ms",
                days,profile,level,detected,shown,suppressed,interruptions,repeated,accepted,rejected,deferred,procedures,timer.Elapsed.TotalMilliseconds));
            return shown;
        }
    }

    sealed partial class BaliApp
    {
        bool initiativeValidation;
        int initiativeStage;
        bool initiativeVisemes;
        double initiativeStageAt, initiativeCpu;
        Window initiativeChat;
        IntPtr initiativeChatHandle;
        Initiative testInitiative;

        void InitiativeValidationTick(double now)
        {
            try
            {
                if(now>110)throw new TimeoutException("Iniciativa WPF");
                var options=desktopConfig.Proactive;
                var utc=DateTime.UtcNow;
                if(initiativeStage<3)nextProactive=now+10;
                switch(initiativeStage)
                {
                    case 0:
                        if(now<8)return;
                        settings.Voice=false;settings.Intelligence.Enabled=false;workflows.Level=1;
                        options.Level=2;options.Categories=63;options.QuietEnd=options.QuietStart;options.Speak=false;
                        personal.Change(data=>data.Items.Add(new PersonalItem{Text="Revisar jornada de ensayo",State="Activo",Kind="Pendiente",Date=DateTime.Today.AddDays(-1)}));
                        var facts=ReadInitiativeFacts(utc.ToLocalTime(),utc,25,false);
                        ChangeMode(Mode.Concentrado);
                        EvaluateInitiatives(facts,utc,InitiativePolicy.CanPresent(2,settings.Mode,false,false,true,true,25,utc.ToLocalTime(),22,22),.2);
                        SmartResult(initiativeWindow==null && options.Journal.Single().Decision=="Contexto de interrupción",
                            "Iniciativa WPF registra evidencia y evita interrumpir en Concentrado");
                        ChangeMode(Mode.Libre);
                        EvaluateInitiatives(facts,utc,true,.2);
                        testInitiative=initiative;
                        SmartResult(initiativeWindow!=null && initiativeWindow.IsVisible && compactWindow==null && panel==null &&
                            capture==null && !speaking,"Iniciativa WPF aparece junto a la mascota sin abrir conversación ni micrófono");
                        initiativeStageAt=now;initiativeCpu=CurrentCpuTime();initiativeStage++;break;
                    case 1:
                        if(now-initiativeStageAt<.35)return;
                        SmartCapture("sugerencia-jornada.png",face,initiativeBorder);
                        ShowInitiativeDetail();initiativeChat=compactWindow;initiativeChatHandle=new WindowInteropHelper(compactWindow).Handle;
                        SendMemoryFixture("¿Por qué me sugeriste eso?");
                        SmartResult(lastSpoken.Contains("Agenda local") && ReferenceEquals(compactWindow,initiativeChat) &&
                            panel==null,"Iniciativa WPF explica su motivo dentro del chat flotante");
                        SendMemoryFixture("Ayúdame a realizarlo");
                        SmartResult(workflowPending!=null && workflowPending.Plan.Goal.Kind=="jornada" && workflowCurrent==null,
                            "Iniciativa WPF convierte la aceptación en un plan que exige autorización separada");
                        SendMemoryFixture("No");
                        SmartResult(workflowPending==null && personal.Data.Items.Count==1 && workflows.Routines.Count==0,
                            "Iniciativa WPF cancela el plan sin cambiar agenda ni crear rutinas");
                        personal.Change(data=>data.Disabled.Add("agenda"));
                        PlanInitiative(testInitiative,false);
                        SmartResult(workflowPending==null && lastSpoken.Contains("permiso"),"Iniciativa WPF bloquea el paso con permiso revocado");
                        personal.Change(data=>data.Disabled.Remove("agenda"));
                        compactWindow.Hide();
                        settings.Voice=true;options.Speak=true;
                        PresentInitiative(testInitiative,options.Journal.Last(),DateTime.UtcNow,true,false);
                        initiativeStage++;break;
                    case 2:
                        initiativeVisemes|=visemeCount>0;
                        if(speechPending || speaking)return;
                        SmartResult(initiativeVisemes && capture==null && !floatingActive,"Iniciativa WPF usa Helena y visemas sin iniciar captura");
                        OpenFloatingWriting();SendMemoryFixture("Recuérdamelo más tarde");
                        var restored=LocalJson.Read<DesktopConfig>(desktopProfile);restored.Proactive.Normalize();
                        SmartResult(restored.Proactive.Journal.Last().Reaction=="Pospuesta" && restored.Proactive.Journal.Last().Until>utc &&
                            new WindowInteropHelper(compactWindow).Handle==initiativeChatHandle,"Iniciativa WPF persiste la posposición y mantiene la sesión flotante");
                        compactWindow.Hide();
                        initiativeStageAt=now;initiativeCpu=CurrentCpuTime();initiativeStage++;break;
                    case 3:
                        if(now-initiativeStageAt<60)return;
                        using(var process=Process.GetCurrentProcess())
                            WriteResult(String.Format("Reposo con iniciativa · {0:0.0} s · CPU {1:0.00} s · residente {2:0.0} MiB · privada {3:0.0} MiB · handles {4}",
                                now-initiativeStageAt,CurrentCpuTime()-initiativeCpu,process.WorkingSet64/1048576d,process.PrivateMemorySize64/1048576d,process.HandleCount));
                        SmartResult(capture==null && workflowCurrent==null && compactWindow==initiativeChat && !compactWindow.IsVisible && panel==null,
                            "Iniciativa WPF permanece visible como mascota en reposo sin turnos huérfanos");
                        OpenPanel(LifeTab);initiativeSettings.IsExpanded=true;initiativeSettings.BringIntoView();
                        initiativeStageAt=now;initiativeStage++;break;
                    case 4:
                        if(now-initiativeStageAt<.35)return;
                        Capture(panel,"configuracion-iniciativa.png");
                        var settingsPanel=panel;panel.Hide();OpenPanel(LifeTab);
                        SmartResult(ReferenceEquals(panel,settingsPanel) && panel.IsVisible,
                            "Iniciativa WPF permite volver a abrir la misma configuración después de la demostración");
                        Shutdown(smartFailed?1:0);break;
                }
            }
            catch(Exception e){SmartResult(false,e.ToString());Shutdown(1);}
        }
    }
}
