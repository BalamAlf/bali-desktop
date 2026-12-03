using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        List<BaliSkill> installedSkills;
        string SkillsFile {get{return Path.Combine(store.Folder,"skills.json");}}

        List<BaliSkill> Skills()
        {
            if(installedSkills!=null)return installedSkills;
            try
            {
                var found=File.Exists(SkillsFile)?LocalJson.Read<List<BaliSkill>>(SkillsFile):new List<BaliSkill>();
                if(found!=null && found.Count<=32 && found.All(BaliSkill.Valid) && found.Select(x=>x.Id).Distinct().Count()==found.Count)
                    return installedSkills=found;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Runtime.Serialization.SerializationException){}
            return new List<BaliSkill>();
        }

        void ChangeSkills(Func<List<BaliSkill>,bool> mutate)
        {
            var existing=Skills();
            if(installedSkills==null)throw new InvalidOperationException("El catálogo requiere recuperación.");
            var next=LocalJson.Clone(existing);
            if(!mutate(next))return;
            if(next.Count>32)throw new InvalidOperationException("El catálogo admite hasta 32 skills.");
            LocalJson.Write(SkillsFile,next);installedSkills=next;
        }

        void BuildSkillsControl(Panel host)
        {
            var body=(Panel)ContextSection(host,"Skills declarativas").Content;
            var status=Label("Instala, revisa y activa cada skill. Sus pasos conservan los permisos de tus herramientas.");
            var chosen=new ComboBox{Margin=new Thickness(0,6,0,7)};
            var options=new BaliSkill[0];
            Func<BaliSkill> selected=()=>chosen.SelectedIndex>=0 && chosen.SelectedIndex<options.Length?options[chosen.SelectedIndex]:null;
            body.Children.Add(chosen);body.Children.Add(status);
            Action refresh=()=>{options=Skills().ToArray();chosen.ItemsSource=options.Select(x=>x.Name+(x.Enabled?" · activa":" · desactivada")).ToArray();if(chosen.Items.Count>0)chosen.SelectedIndex=0;};
            chosen.SelectionChanged+=(s,e)=>{
                var skill=selected();
                if(skill!=null)status.Text=skill.Description+"\n"+skill.Id+" · v"+skill.Version+" · "+skill.Author+
                    " · "+(skill.Enabled?"Activa":"Desactivada")+"\nPasos solicitados: "+String.Join(", ",skill.Steps)+".";
            };
            var row=new WrapPanel();body.Children.Add(row);
            Action<BaliSkill> install=skill=>{
                if(skill==null)return;
                if(MessageBox.Show(panel,skill.Name+" · "+skill.Version+"\n"+skill.Description+
                    "\nPasos: "+String.Join(", ",skill.Steps)+"\n¿Instalar o actualizar desactivada?",
                    "Revisar skill",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                ChangeSkills(items=>{
                    var former=items.FirstOrDefault(x=>x.Id==skill.Id);
                    if(former!=null && new Version(skill.Version)<new Version(former.Version))
                        throw new InvalidOperationException("La versión importada es anterior a la instalada.");
                    items.RemoveAll(x=>x.Id==skill.Id);skill.Enabled=false;skill.Stamp=Guid.NewGuid().ToString("N");items.Add(skill);return true;
                });refresh();
            };
            Action<Action> safe=action=>{try{action();}catch(Exception){status.Text="Bali no pudo validar o guardar el paquete. Revisa el formato y la versión."; }};
            ActionButton(row,"Importar carpeta",()=>safe(()=>{
                using(var dialog=new Forms.FolderBrowserDialog{ShowNewFolderButton=false})
                    if(dialog.ShowDialog()==Forms.DialogResult.OK)install(BaliSkill.Import(dialog.SelectedPath));
            }));
            ActionButton(row,"Importar ZIP",()=>safe(()=>{
                var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Paquete declarativo ZIP|*.zip"};
                if(dialog.ShowDialog(panel)==true)install(BaliSkill.Import(dialog.FileName));
            }));
            var examples=BaliSkill.Examples();
            var example=new ComboBox{ItemsSource=examples.Select(x=>x.Name).ToArray(),SelectedIndex=0,MinWidth=215};
            var exampleRow=new WrapPanel();body.Children.Add(exampleRow);exampleRow.Children.Add(example);
            ActionButton(exampleRow,"Instalar ejemplo",()=>safe(()=>install(example.SelectedIndex<0?null:examples[example.SelectedIndex])));
            ActionButton(row,"Activar o desactivar",()=>safe(()=>{
                var item=selected();if(item==null)return;
                if(!item.Enabled && MessageBox.Show(panel,"¿Activar los pasos revisados? Cada ejecución volverá a verificar permisos.",
                    item.Name,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                ChangeSkills(items=>{var entry=items.Single(x=>x.Id==item.Id);entry.Enabled=!item.Enabled;entry.Stamp=Guid.NewGuid().ToString("N");return true;});refresh();
            }));
            ActionButton(row,"Desinstalar",()=>safe(()=>{
                var item=selected();if(item==null)return;
                if(MessageBox.Show(panel,"¿Retirar "+item.Name+"?","Desinstalar skill",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                ChangeSkills(items=>items.RemoveAll(x=>x.Id==item.Id)>0);refresh();
            }));
            refresh();
        }

        WorkflowStep ConnectedStep(string id,string operation)
        {
            if(!ConnectorAllowed(id))return null;
            var grant=GetConnectorGrant(id);
            return new WorkflowStep{Tool=WorkflowTool.Connector,Target=id,ConnectorScope=grant.Scope,
                ConnectorOperation=operation,ConnectorGeneration=grant.Generation};
        }

        WorkflowPlan SkillPlan(BaliSkill skill,string parameter)
        {
            var plan=Workflows.Make(skill.Name);
            plan.SkillId=skill.Id;plan.SkillVersion=skill.Version;plan.SkillStamp=skill.Stamp;
            foreach(var operation in skill.Steps)
            {
                WorkflowStep step=null;
                switch(operation)
                {
                    case "agenda":step=new WorkflowStep{Tool=WorkflowTool.Agenda};break;
                    case "pendientes":step=new WorkflowStep{Tool=WorkflowTool.Pending};break;
                    case "cpu":step=new WorkflowStep{Tool=WorkflowTool.Cpu};break;
                    case "ram":step=new WorkflowStep{Tool=WorkflowTool.Ram};break;
                    case "disco":step=new WorkflowStep{Tool=WorkflowTool.Disk};break;
                    case "finanzas":step=ConnectedStep("finance","leer");break;
                    case "memoria":
                        var project=ActiveContextProject;
                        if(project!=null && EffectiveMemory==2 && !privateMemorySession){
                            plan.Goal=new AgentGoal{Kind="proyecto",Project=project.Id,StepLimit=workflows.MaxSteps,
                                RetryLimit=0,Seconds=plan.TimeoutSeconds,Context="Memoria local del proyecto activo",
                                Acceptance="Recuperar referencias autorizadas."};
                            step=new WorkflowStep{Tool=WorkflowTool.Project,Target=project.Id.ToString("N")};
                        }
                        break;
                    case "obsidian":step=ConnectedStep("obsidian",parameter);break;
                    case "documentos":step=ConnectedStep("onedrive",parameter);break;
                    case "github-releases":case "github-commits":case "github-incidencias":
                        step=ConnectedStep("github",operation.Substring(7));break;
                    case "calendario":case "correo":
                        var id=operation=="correo"?"graph-mail":"graph";
                        var grant=GetConnectorGrant(id);
                        if(grant!=null && grant.Scope==operation && grant.IncludeInBriefing)
                            step=ConnectedStep(id,operation=="correo"?"no leidos":"hoy");
                        break;
                }
                if(step!=null)plan.Steps.Add(step);
            }
            return plan;
        }

        bool SkillStillActive(WorkflowPlan plan)
        {return plan.SkillId==null || Skills().Any(x=>x.Enabled && x.Id==plan.SkillId && x.Version==plan.SkillVersion && x.Stamp==plan.SkillStamp);}

        bool TrySkillRoute(string phrase,string origin,bool spoken)
        {
            var match=Regex.Match(phrase,@"^(?:bali[,\s]+)?(?:usa|ejecuta|prepara)(?: la)? skill\s+(.{2,160})$",RegexOptions.IgnoreCase);
            if(!match.Success)return false;
            var request=match.Groups[1].Value.Trim().TrimEnd('?','!');
            var parts=Regex.Split(request,@"\s+sobre\s+",RegexOptions.IgnoreCase);
            var label=Workflows.Normalize(parts[0]);
            var skill=Skills().FirstOrDefault(x=>x.Enabled &&
                (Workflows.Normalize(x.Name)==label || Workflows.Normalize(x.Id.Replace('-',' '))==label));
            string parameter=parts.Length==2?parts[1].Trim():"";
            if(skill==null){
                var literal=request.Split(new[]{' '},2);
                skill=Skills().FirstOrDefault(x=>x.Enabled && x.Id.Equals(literal[0],StringComparison.OrdinalIgnoreCase));
                if(literal.Length==2)parameter=literal[1].Trim();
            }
            if(skill==null){WorkflowReply("Instala y activa esa skill desde Conexiones.",spoken);return true;}
            if(skill.Steps.Contains("finanzas") && !ConnectorAllowed("finance")){WorkflowReply("La skill requiere un endpoint financiero autorizado.",spoken);return true;}
            if(parameter.Length>120){WorkflowReply("Reduce el término de búsqueda a 120 caracteres.",spoken);return true;}
            if(MemoryBook.LooksSensitive(parameter) || parameter.Any(Char.IsControl)){
                WorkflowReply("Usa un término de búsqueda sin datos sensibles.",spoken);return true;
            }
            if(skill.Steps.Contains("obsidian") || skill.Steps.Contains("documentos")){
                if(parameter.Length<2){WorkflowReply("Indica el nombre o término de búsqueda después de "+skill.Id+".",spoken);return true;}
            }
            var plan=SkillPlan(skill,parameter);
            if(plan.Steps.Count==0){WorkflowReply("Autoriza primero una herramienta de esa skill desde Conexiones.",spoken);return true;}
            var previous=workflowPending;
            ProposeWorkflow(plan,origin,spoken);
            if(workflowPending!=null && workflowPending!=previous){
                AddLine("user",phrase,true);AddLine("assistant",lastSpoken,true);RefreshTranscript();
            }
            return true;
        }
    }
}
