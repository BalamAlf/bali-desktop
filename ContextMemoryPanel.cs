using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        Expander ContextSection(Panel page,string title,bool open=false)
        {
            var expander=new Expander{Header=title,IsExpanded=open,Margin=new Thickness(0,4,0,12),Foreground=ink};
            expander.Content=new StackPanel{Margin=new Thickness(9,10,0,0)};
            page.Children.Add(expander);return expander;
        }
        void ContextMemoryPage(Panel page)
        {
            var group=ContextSection(page,"Memoria contextual",true);
            var body=(StackPanel)group.Content;
            var list=new ListBox{Height=135,Margin=new Thickness(0,4,0,9)};
            var search=Field(body,"Buscar recuerdos por texto, entidad o procedencia");
            var kinds=Choice(body,"Categoría",new[]{"Todas"}.Concat(MemoryBook.Kinds).ToArray());
            body.Children.Add(list);
            var details=Label("");body.Children.Add(details);
            var edit=(StackPanel)ContextSection(body,"Editar, guardar o eliminar").Content;
            var entry=Field(edit,"Texto del recuerdo");entry.MaxLength=480;
            var entities=Field(edit,"Entidades o tema");entities.MaxLength=160;
            var kind=Choice(edit,"Tipo de memoria",MemoryBook.Kinds);
            var origin=Choice(edit,"Procedencia",MemoryBook.Origins);
            var expiry=Choice(edit,"Vigencia",new[]{"Sin caducidad","Hasta medianoche","Vigencia temporal","Conservar la vigencia actual"});
            var consent=new CheckBox{Content="Autorizo guardar este recuerdo",Foreground=ink};
            var share=new CheckBox{Content="Permitir uso en contexto de DeepSeek",Foreground=ink};
            edit.Children.Add(consent);edit.Children.Add(share);
            var status=Label("");body.Children.Add(status);
            int revision=0;
            Action reload=async ()=>
            {
                int request=++revision;
                string query=Workflows.Normalize(search.Text);
                string category=kinds.SelectedIndex<=0?null:(string)kinds.SelectedItem;
                var snapshot=memoryBook.Visible.ToArray();
                Func<ConversationMemory[]> select=()=>snapshot.Where(x=>(category==null || x.Kind==category) &&
                    (query.Length==0 || Workflows.Normalize(x.Text+" "+x.Entities+" "+x.Origin).Contains(query)))
                    .OrderByDescending(x=>x.Date).Take(120).ToArray();
                var result=snapshot.Length>384?await System.Threading.Tasks.Task.Run(select):select();
                if(request==revision)list.ItemsSource=result;
            };
            search.TextChanged+=(s,e)=>reload();kinds.SelectionChanged+=(s,e)=>reload();
            list.SelectionChanged+=(s,e)=>
            {
                var record=list.SelectedItem as ConversationMemory;
                entry.Text=record==null?"":record.Text;entities.Text=record==null?"":record.Entities??"";
                kind.SelectedIndex=record==null?0:Math.Max(0,Array.IndexOf(MemoryBook.Kinds,record.Kind));
                origin.SelectedIndex=record==null?0:Math.Max(0,Array.IndexOf(MemoryBook.Origins,record.Origin));
                expiry.SelectedIndex=record==null?0:3;
                consent.IsChecked=false;share.IsChecked=record!=null && MemoryBook.ExternalAllowed(record);
                details.Text=record==null?"":record.Source+" · "+record.Origin+" · "+
                    (MemoryBook.Active(record,DateTime.UtcNow)?record.State:record.State=="Pendiente"?"Por confirmar":"Vencido")+
                    (record.Expires==DateTime.MinValue?"":" · vence "+record.Expires.ToLocalTime().ToString("g"))+
                    (MemoryBook.ExternalAllowed(record)?" · permitido para DeepSeek":" · solo local");
            };
            var commands=new WrapPanel();edit.Children.Add(commands);
            ActionButton(commands,"Nuevo",()=>{list.SelectedIndex=-1;entry.Clear();entities.Clear();consent.IsChecked=share.IsChecked=false;});
            ActionButton(commands,"Guardar",()=>MemoryPanelTry(status,()=>
            {
                if(consent.IsChecked!=true || EffectiveMemory==0 || privateMemorySession)throw new InvalidOperationException("Activa la memoria y autoriza el texto antes de guardar.");
                var current=list.SelectedItem as ConversationMemory;
                var until=expiry.SelectedIndex==1?DateTime.Today.AddDays(1).ToUniversalTime():
                    expiry.SelectedIndex==2?DateTime.UtcNow.AddDays(settings.Intelligence.MemoryDays):
                    expiry.SelectedIndex==3 && current!=null?current.Expires:DateTime.MinValue;
                var project=ActiveContextProject;
                var provenance=(string)origin.SelectedItem;
                var category=provenance==MemoryBook.Origins[1]?"Preferencia":kind.SelectedIndex==1?"Resumen":"Dato solicitado";
                var saved=memoryBook.SaveRecord(current==null?(Guid?)null:current.Id,entry.Text,category,2,share.IsChecked==true,
                    current==null?(project==null?Guid.Empty:project.Id):current.Project,(string)kind.SelectedItem,provenance,entities.Text,until,EffectiveMemory==1);
                reload();list.SelectedItem=saved;return "Recuerdo guardado.";
            }));
            ActionButton(commands,"Eliminar selección",()=>MemoryPanelTry(status,()=>
            {
                var selected=list.SelectedItem as ConversationMemory;
                if(selected==null || MessageBox.Show(panel,"¿Eliminar solo el recuerdo seleccionado?","Memoria contextual",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return "";
                memoryBook.Delete(selected.Id);reload();return "Recuerdo eliminado de la memoria activa y de la búsqueda.";
            }));
            ActionButton(commands,"Exportar recuerdos",()=>MemoryPanelTry(status,()=>
            {
                var dialog=new SaveFileDialog{FileName="recuerdos-bali.json",Filter="JSON|*.json"};
                if(dialog.ShowDialog(panel)!=true)return "";
                LocalJson.Write(dialog.FileName,memoryBook.Visible.Where(x=>!MemoryBook.LooksSensitive(x.Text+" "+x.Entities)).ToList());
                return "Exportación guardada en el archivo elegido.";
            }));
            var privacy=(StackPanel)ContextSection(body,"Privacidad y mantenimiento").Content;
            var mode=Choice(privacy,"Política de memoria",new[]{"Desactivada","Temporal en la sesión","Persistente con autorización"});
            mode.SelectedIndex=EffectiveMemory;
            mode.SelectionChanged+=(s,e)=>
            {
                settings.Intelligence.MemoryPolicy=mode.SelectedIndex;settings.Intelligence.Remember=mode.SelectedIndex!=0;
                if(mode.SelectedIndex==0){memoryBook.ClearTemporary();lastRecall.Clear();forgotten.Clear();}
                Save();
            };
            Toggle(privacy,"Usar asociaciones autorizadas de aplicaciones",settings.Intelligence.MemoryAppContext,v=>settings.Intelligence.MemoryAppContext=v);
            Toggle(privacy,"Revisar la memoria durante la inactividad",settings.Intelligence.MemoryMaintenance,v=>settings.Intelligence.MemoryMaintenance=v);
            Toggle(privacy,"Sugerir pendientes del proyecto activo",settings.Intelligence.MemorySuggestions,v=>settings.Intelligence.MemorySuggestions=v);
            Range(privacy,"Días para los recuerdos temporales con caducidad",1,90,settings.Intelligence.MemoryDays,n=>settings.Intelligence.MemoryDays=(int)n,x=>x.ToString("0"));
            ActionButton(privacy,"Revisar duplicados, vigencia y preferencias",async ()=>
            {
                var snapshot=memoryBook.Visible.ToArray();
                var result=await System.Threading.Tasks.Task.Run(()=>MemoryBook.Inspect(snapshot,DateTime.UtcNow));
                status.Text=result;
            });
            if(!String.IsNullOrEmpty(contextReport))privacy.Children.Add(Label(contextReport));
            ContextProjectsPanel((StackPanel)ContextSection(page,"Proyectos personales").Content);
            group.Expanded+=(s,e)=>reload();reload();
        }

        void ContextProjectsPanel(Panel body)
        {
            var list=new ListBox{Height=95,Margin=new Thickness(0,0,0,8)};body.Children.Add(list);
            var name=Field(body,"Nombre");var description=Field(body,"Descripción");var goal=Field(body,"Objetivo");
            var apps=Field(body,"Aplicaciones asociadas, separadas por comas (nombre del proceso)");
            var folders=Field(body,"Nombres de carpetas autorizadas, separados por comas");
            var documents=Field(body,"Referencias a documentos");
            var routines=Field(body,"Rutinas relacionadas");
            var status=Label("");body.Children.Add(status);
            Action reload=()=>{list.ItemsSource=personal.Data.Projects.OrderByDescending(x=>x.LastActivity).ToArray();};
            list.SelectionChanged+=(s,e)=>
            {
                var value=list.SelectedItem as ContextProject;
                name.Text=value==null?"":value.Name??"";description.Text=value==null?"":value.Description??"";goal.Text=value==null?"":value.Objective??"";
                apps.Text=value==null?"":value.Applications??"";documents.Text=value==null?"":value.Documents??"";routines.Text=value==null?"":value.Routines??"";
                folders.Text=value==null?"":value.Folders??"";
                status.Text=value==null?"":value.Id==personal.Data.ActiveProject?"Proyecto activo":value.Archived?"Archivado":"Disponible";
            };
            var controls=new WrapPanel();body.Children.Add(controls);
            ActionButton(controls,"Nuevo",()=>list.SelectedIndex=-1);
            ActionButton(controls,"Guardar y activar",()=>MemoryPanelTry(status,()=>
            {
                RequirePersistentProject();
                var selected=list.SelectedItem as ContextProject;
                var saved=UpdateContextProject(selected==null?(Guid?)null:selected.Id,name.Text,description.Text,goal.Text,
                    apps.Text,documents.Text,routines.Text,false,true,folders.Text);
                reload();list.SelectedItem=saved;return "Proyecto guardado y activo.";
            }));
            ActionButton(controls,"Archivar",()=>MemoryPanelTry(status,()=>
            {
                RequirePersistentProject();
                var selected=list.SelectedItem as ContextProject;
                if(selected==null)return "Selecciona un proyecto.";
                UpdateContextProject(selected.Id,selected.Name,selected.Description,selected.Objective,selected.Applications,
                    selected.Documents,selected.Routines,true,false);reload();return "Proyecto archivado.";
            }));
            reload();
        }
        static void MemoryPanelTry(TextBlock status,Func<string> operation)
        {
            try{status.Text=operation();}
            catch(InvalidOperationException error){status.Text=error.Message;}
            catch(IOException){status.Text="No se pudo escribir el archivo. Los datos anteriores se conservaron.";}
            catch(UnauthorizedAccessException){status.Text="Windows impidió guardar el archivo.";}
        }
    }
}
