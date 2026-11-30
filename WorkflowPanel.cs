using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        WorkflowRun LearnableWorkflow()
        {
            return workflows.History.LastOrDefault(r=>r.State==WorkflowState.Complete && r.Origin!="programada" &&
                !String.IsNullOrEmpty(r.Approval) && r.Plan.Steps.Count>0 && LearnableAgent(r.Plan));
        }
        string SaveWorkflowRoutine(string name,string alias,WorkflowPlan plan)
        {
            name=(name??"").Trim();alias=(alias??"").Trim();
            if(name.Length<2 || name.Length>60 || alias.Length>60 || Workflows.Normalize(name).Length<2 ||
                MemoryBook.LooksSensitive(name+" "+alias) || WorkflowNamed(name)!=null ||
                !String.IsNullOrEmpty(alias) && WorkflowNamed(alias)!=null || workflows.Routines.Count>=30)
                return "Usa un nombre y un alias únicos y breves.";
            if(!workflowWritable || workflows.Level==0 || !toolsRouter.Allowed("rutina"))return "Gestionar rutinas no está habilitado.";
            if(plan==null)return "Primero ejecuta y verifica un plan o selecciona una plantilla.";
            if(!LearnableAgent(plan))return "El documento o la ventana requieren una selección nueva en cada objetivo.";
            var copy=LocalJson.Clone(plan);
            ResetRoutineGoal(copy);
            copy.Objective=copy.Intent=name;
            workflows.Routines.Add(new WorkflowRoutine{Name=name,Alias=alias,Plan=copy});
            TrySaveWorkflow();
            return workflowWritable?"Rutina guardada. Puedes ejecutarla con confirmación.":"No se pudo guardar la rutina.";
        }
        static void ResetRoutineGoal(WorkflowPlan plan)
        {
            if(plan.Goal==null)return;
            plan.Goal.Id=Guid.NewGuid();plan.Goal.Created=DateTime.UtcNow;
            plan.Goal.Executions=plan.Goal.PriorVerified=plan.Goal.PauseAfter=plan.Goal.OnlineRequests=0;
            plan.Goal.OriginalRun=null;
        }
        void RevokeWorkflow(WorkflowRoutine routine)
        {
            routine.Grant=null;
            foreach(var schedule in workflows.Schedules.Where(s=>s.Name==routine.Name))
            {schedule.Paused=true;schedule.Grant=null;}
        }
        string SaveWorkflowSchedule(WorkflowRoutine routine,DateTime when,int days,int interval,int lowDisk,WorkflowSchedule previous=null)
        {
            if(routine==null || previous==null && workflows.Schedules.Count>=40 || when<=DateTime.UtcNow || when>DateTime.UtcNow.AddYears(2))
                return "Elige una rutina y una fecha futura dentro de dos años.";
            var schedule=new WorkflowSchedule{Name=routine.Name,Next=when,Days=days,IntervalMinutes=interval,LowDiskGiB=lowDisk,Grant=routine.Grant};
            if(workflows.Schedules.Any(s=>s!=previous && !s.Paused && s.Name==schedule.Name && s.Next==schedule.Next && s.Days==days && s.IntervalMinutes==interval))
                return "Ya hay un horario equivalente.";
            if(!Workflows.CanSchedule(workflows,routine,schedule) || Workflows.Validate(routine.Plan,workflows,step=>WorkflowAllowed(step))!=null)
                return "La programación requiere permisos vigentes y una rutina aprobada en el nivel adecuado.";
            if(previous!=null)workflows.Schedules.Remove(previous);
            workflows.Schedules.Add(schedule);
            TrySaveWorkflow();
            return workflowWritable?"Programada para "+when.ToLocalTime().ToString("g")+".":"No se pudo guardar la programación.";
        }
        Action BuildWorkflowPage(Panel page)
        {
            Heading(page,"Automatizaciones");
            var status=Label("");page.Children.Add(status);
            var report=Label("");page.Children.Add(report);
            if(!workflowWritable){status.Text="No pude leer el archivo de automatizaciones. La ejecución está deshabilitada.";return ()=>{};}
            var autonomy=new ComboBox{ItemsSource=new[]{"Manual","Asistido","Rutinas autorizadas","Proactivo supervisado"},SelectedIndex=workflows.Level,Margin=new Thickness(0,5,0,10)};
            page.Children.Add(autonomy);
            autonomy.SelectionChanged+=(s,e)=>
            {
                if(autonomy.SelectedIndex<0)return;
                workflows.Level=autonomy.SelectedIndex;
                if(workflows.Level==0)
                {CloseWorkflowApproval();if(workflowCancellation!=null)workflowCancellation.Cancel();}
                TrySaveWorkflow();
            };
            var goal=Field(page,"Objetivo o instrucción compuesta");
            var actions=new WrapPanel();page.Children.Add(actions);
            ActionButton(actions,"Preparar plan",()=>
            {
                if(!RouteWorkflow(goal.Text,false))report.Text="Prueba un objetivo local o una secuencia separada por «y después».";
            });
            ActionButton(actions,"Confirmar plan",()=>
            {
                if(!WorkflowAwaitsAnswer("texto") && !WorkflowAwaitsAnswer("panel"))return;
                var run=workflowPending;workflowPending=null;StartWorkflow(run,"Confirmación en Automatizaciones",false);
            });
            ActionButton(actions,"Pausar",()=>{report.Text=PauseWorkflow()?"Pausa solicitada.":"No hay tarea activa.";});
            ActionButton(actions,"Reanudar",()=>{report.Text=ResumeWorkflow()?"Tarea reanudada.":"No hay tarea pausada.";});
            ActionButton(actions,"Cancelar tarea",()=>{CloseWorkflowApproval();if(workflowCancellation!=null)workflowCancellation.Cancel();});
            ActionButton(actions,"Detener todo",StopAllWorkflows);
            ActionButton(actions,"Pedir propuesta de diagnóstico a DeepSeek",()=>RequestWorkflowProposal(goal.Text,report));
            var current=Label("");page.Children.Add(current);
            var resources=Label("");page.Children.Add(resources);
            var laboratory=(StackPanel)ContextSection(page,"Laboratorio de objetivos",true).Content;
            var example=Choice(laboratory,"Escenario local",new[]{"Organiza mi jornada","Prepara mi entorno de desarrollo","Revisa por qué mi computadora está lenta","Busca si ya resolvimos este error"});
            example.SelectedIndex=0;
            ActionButton(laboratory,"Preparar escenario",()=>
            {
                goal.Text=(string)example.SelectedItem;
                RouteWorkflow(goal.Text,false);
                report.Text=lastSpoken;
            });
            ActionButton(laboratory,"Ver el plan actual",()=>
            {
                var plan=workflowCurrent!=null?workflowCurrent.Plan:workflowPending!=null?workflowPending.Plan:null;
                report.Text=plan==null || plan.Goal==null?"Primero prepara un objetivo.":DescribeAgent(plan);
            });
            Heading(page,"Rutinas");
            var names=new ListBox{Height=98};page.Children.Add(names);
            var name=Field(page,"Nombre de la rutina");
            var alias=Field(page,"Alias opcional");
            var template=new ComboBox{ItemsSource=new[]{"Último plan verificado","Espacio disponible","Diagnóstico del equipo","Inicio del día","Finalizar jornada","Rutina Desarrollo de Sistema"},SelectedIndex=0};page.Children.Add(template);
            Func<WorkflowRoutine> routine=()=>names.SelectedItem as WorkflowRoutine;
            var routineActions=new WrapPanel();page.Children.Add(routineActions);
            ActionButton(routineActions,"Guardar rutina",()=>
            {
                var learned=LearnableWorkflow();
                string ignored;
                var plan=template.SelectedIndex==0?(learned==null?null:learned.Plan):template.SelectedIndex==1?Workflows.Make("Espacio disponible",WorkflowTool.Disk):
                    template.SelectedIndex==5?ExistingWorkflow("desarrollo"):Workflows.Plan((string)template.SelectedItem,WorkflowApp,WorkflowFolder,out ignored);
                report.Text=SaveWorkflowRoutine(name.Text,alias.Text,plan);
            });
            ActionButton(routineActions,"Duplicar",()=>{if(routine()!=null)report.Text=SaveWorkflowRoutine(name.Text,alias.Text,routine().Plan);});
            ActionButton(routineActions,"Editar nombre y alias",()=>
            {
                var item=routine();if(item==null)return;
                string newName=name.Text.Trim(), newAlias=alias.Text.Trim();
                if(newName.Length<2 || newName.Length>60 || newAlias.Length>60 || Workflows.Normalize(newName).Length<2 || MemoryBook.LooksSensitive(newName+" "+newAlias) ||
                    WorkflowNamed(newName)!=null && WorkflowNamed(newName)!=item || newAlias.Length>0 && WorkflowNamed(newAlias)!=null && WorkflowNamed(newAlias)!=item)
                {report.Text="Usa un nombre y alias únicos.";return;}
                RevokeWorkflow(item);
                foreach(var schedule in workflows.Schedules.Where(s=>s.Name==item.Name))schedule.Name=newName;
                item.Name=newName;item.Alias=newAlias;item.Plan.Intent=item.Plan.Objective=newName;
                TrySaveWorkflow();
            });
            ActionButton(routineActions,"Reemplazar pasos con el último plan verificado",()=>
            {
                var item=routine();var learned=LearnableWorkflow();
                if(item==null || learned==null || !toolsRouter.Allowed("rutina"))return;
                if(MessageBox.Show(panel,"¿Reemplazar los pasos de "+item.Name+"? Deberás volver a autorizar la rutina.","Editar pasos",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                RevokeWorkflow(item);
                item.Plan=LocalJson.Clone(learned.Plan);item.Plan.Intent=item.Plan.Objective=item.Name;
                ResetRoutineGoal(item.Plan);
                TrySaveWorkflow();
            });
            ActionButton(routineActions,"Ejecutar",()=>
            {
                var item=routine();if(item==null || item.Disabled)return;
                if(Workflows.Authorized(item) && workflows.Level>=2)StartApprovedWorkflow(item,"panel","Rutina aprobada",false);
                else ProposeWorkflow(item.Plan,"panel",false);
            });
            ActionButton(routineActions,"Autorizar esta secuencia",()=>
            {
                var item=routine();if(item==null || item.Disabled || workflows.Level<2)return;
                if(item.Plan.Goal!=null){report.Text="Este procedimiento requiere confirmación cada vez.";return;}
                var error=Workflows.Validate(item.Plan,workflows,step=>WorkflowAllowed(step));
                if(error!=null){report.Text=error;return;}
                if(MessageBox.Show(panel,"¿Permitir futuras ejecuciones de esta secuencia? "+DescribeWorkflow(item.Plan)+".","Autorizar rutina",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                RevokeWorkflow(item);
                item.Grant=item.Plan.Signature+"#"+Guid.NewGuid().ToString("N");TrySaveWorkflow();
            });
            ActionButton(routineActions,"Revocar autorización",()=>{if(routine()!=null){RevokeWorkflow(routine());TrySaveWorkflow();}});
            ActionButton(routineActions,"Desactivar o activar",()=>
            {var item=routine();if(item!=null){item.Disabled=!item.Disabled;if(item.Disabled)RevokeWorkflow(item);TrySaveWorkflow();}});
            ActionButton(routineActions,"Eliminar",()=>
            {
                var item=routine();if(item==null || MessageBox.Show(panel,"¿Eliminar "+item.Name+" y sus horarios?","Eliminar rutina",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                workflows.Schedules.RemoveAll(s=>s.Name==item.Name);workflows.Routines.Remove(item);TrySaveWorkflow();
            });
            var details=Label("");page.Children.Add(details);
            names.SelectionChanged+=(s,e)=>{var item=routine();details.Text=item==null?"":DescribeWorkflow(item.Plan)+". "+(Workflows.Authorized(item)?"Autorizada para reutilización.":"Requiere confirmación.");};
            Heading(page,"Programación local");
            var schedules=new ListBox{Height=95};page.Children.Add(schedules);
            var when=Field(page,"Próxima fecha y hora local (AAAA-MM-DD HH:mm)");
            when.Text=DateTime.Now.AddMinutes(10).ToString("yyyy-MM-dd HH:mm");
            var recurrence=new ComboBox{ItemsSource=new[]{"Una vez","Diaria","Semanal","Días seleccionados","Intervalo"},SelectedIndex=0};page.Children.Add(recurrence);
            var daysBar=new WrapPanel();page.Children.Add(daysBar);
            var days=new[]{"Dom","Lun","Mar","Mié","Jue","Vie","Sáb"}.Select(d=>new CheckBox{Content=d,Foreground=ink,Margin=new Thickness(0,5,10,5)}).ToArray();
            foreach(var day in days)daysBar.Children.Add(day);
            var interval=Field(page,"Intervalo en minutos (mínimo 15)");interval.Text="60";
            var lowDisk=Field(page,"Condición de disco en GiB (0 = sin condición)");lowDisk.Text="0";
            var scheduleActions=new WrapPanel();page.Children.Add(scheduleActions);
            Action<bool> setSchedule=replace=>
            {
                DateTime date;int minutes=0, threshold, mask=0;
                var old=schedules.SelectedItem as WorkflowSchedule;
                if(replace && old==null)return;
                if(!DateTime.TryParseExact(when.Text.Trim(),"yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out date) ||
                    TimeZoneInfo.Local.IsInvalidTime(date) || !Int32.TryParse(lowDisk.Text,out threshold) || threshold<0 || threshold>1024 ||
                    recurrence.SelectedIndex==4 && (!Int32.TryParse(interval.Text,out minutes) || minutes<15 || minutes>10080))
                {report.Text="Revisa la fecha, el intervalo y la condición.";return;}
                if(recurrence.SelectedIndex==1)mask=127;
                if(recurrence.SelectedIndex==2)mask=1<<(int)date.DayOfWeek;
                if(recurrence.SelectedIndex==3)
                {
                    for(int i=0;i<days.Length;i++)if(days[i].IsChecked==true)mask|=1<<i;
                    if(mask==0){report.Text="Selecciona al menos un día.";return;}
                    while((mask&(1<<(int)date.DayOfWeek))==0)date=date.AddDays(1);
                }
                var item=replace?WorkflowNamed(old.Name):routine();
                if(item==null)return;
                if(MessageBox.Show(panel,"¿Programar "+item.Name+" desde "+date.ToString("g")+"?","Confirmar horario",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                report.Text=SaveWorkflowSchedule(item,date.ToUniversalTime(),mask,minutes,threshold,replace?old:null);
            };
            ActionButton(scheduleActions,"Programar rutina seleccionada",()=>setSchedule(false));
            ActionButton(scheduleActions,"Reprogramar horario seleccionado",()=>setSchedule(true));
            ActionButton(scheduleActions,"Pausar o reactivar horario",()=>
            {
                var selected=schedules.SelectedItem as WorkflowSchedule;
                if(selected==null)return;
                if(selected.Paused && (selected.Next<=DateTime.UtcNow || !Workflows.CanSchedule(workflows,WorkflowNamed(selected.Name),selected)))
                {report.Text="Reprograma el horario con una autorización vigente.";return;}
                selected.Paused=!selected.Paused;TrySaveWorkflow();
            });
            ActionButton(scheduleActions,"Cancelar horario",()=>
            {var selected=schedules.SelectedItem as WorkflowSchedule;if(selected!=null){workflows.Schedules.Remove(selected);TrySaveWorkflow();}});
            Heading(page,"Historial y límites");
            var history=new ListBox{Height=110};page.Children.Add(history);
            var historyDetails=Label("");page.Children.Add(historyDetails);
            history.SelectionChanged+=(s,e)=>
            {
                var run=history.SelectedItem as WorkflowRun;
                historyDetails.Text=run==null?"":run.Plan.Objective+"\n"+(run.Plan.Goal==null?DescribeWorkflow(run.Plan):
                    DescribeAgent(run.Plan)+"\nPrioridad "+run.Plan.Goal.Priority+" · Consultas externas "+run.Plan.Goal.OnlineRequests+"\n"+
                    String.Join("\n",run.Plan.Steps.Select(step=>step.Label+" · "+step.Permission+" · "+step.Verification)))+"\n"+
                    String.Join("\n",run.Results.Select(r=>(r.Index+1)+". "+Workflows.Status(r.State)+" · "+r.Note+" · "+r.Milliseconds+" ms"))+
                    (run.Recovery==null?"":"\n"+run.Recovery);
            };
            ActionButton(page,"Eliminar historial de automatizaciones",()=>
            {
                if(MessageBox.Show(panel,"¿Eliminar las ejecuciones finalizadas del historial?","Eliminar historial",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                workflows.History.RemoveAll(r=>!Workflows.Active(r.State));workflowResults=new string[0];TrySaveWorkflow();
            });
            var maxSteps=Field(page,"Máximo de pasos (1 a 20)");maxSteps.Text=workflows.MaxSteps.ToString();
            var maxTime=Field(page,"Tiempo máximo en segundos (5 a 300)");maxTime.Text=workflows.MaxSeconds.ToString();
            var retries=Field(page,"Reintentos de lectura (0 a 2)");retries.Text=workflows.Retries.ToString();
            var online=Field(page,"Propuestas de DeepSeek diarias (0 a 10)");online.Text=workflows.OnlineDaily.ToString();
            ActionButton(page,"Guardar límites",()=>
            {
                int steps,time,retry,budget;
                if(!Int32.TryParse(maxSteps.Text,out steps) || steps<1 || steps>20 || !Int32.TryParse(maxTime.Text,out time) || time<5 || time>300 ||
                    !Int32.TryParse(retries.Text,out retry) || retry<0 || retry>2 || !Int32.TryParse(online.Text,out budget) || budget<0 || budget>10)
                {report.Text="Revisa los límites.";return;}
                workflows.MaxSteps=steps;workflows.MaxSeconds=time;workflows.Retries=retry;workflows.OnlineDaily=budget;TrySaveWorkflow();
            });
            Action refresh=()=>
            {
                var selected=names.SelectedItem;
                names.ItemsSource=workflows.Routines.ToArray();names.SelectedItem=selected;
                selected=schedules.SelectedItem;
                schedules.ItemsSource=workflows.Schedules.ToArray();schedules.SelectedItem=selected;
                selected=history.SelectedItem;
                history.ItemsSource=workflows.History.AsEnumerable().Reverse().ToArray();history.SelectedItem=selected;
                var run=workflowCurrent??workflowPending??workflows.History.LastOrDefault();
                current.Text=run==null?"Sin ejecuciones.":Workflows.Status(run.State)+" · "+run.Cursor+"/"+run.Plan.Steps.Count+" · "+DescribeWorkflow(run.Plan);
                resources.Text="Propuestas hoy: "+(workflows.OnlineDay==DateTime.Now.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)?workflows.OnlineAttempts:0)+
                    "/"+workflows.OnlineDaily+". El consumo facturado se consulta en Inteligencia.";
                status.Text=workflowWritable?"Programación local. Los horarios se omiten si Bali estuvo cerrado más de tres minutos.":"La escritura del historial falló.";
            };
            WorkflowChanged+=refresh;refresh();
            return refresh;
        }

    }
}
