using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        void OpenWorldDestination()
        {
            if(life.PetProgress!=null && life.PetProgress.Enabled)OpenPetLife();
            else JumpToSetting(LifeTab,"Activar Bali Life");
        }
        static string SectionIcon(string title){return new[]{"\uE8BD","\uE787","\uE90F","\uE8F1","\uE80F","\uE713"}[Array.IndexOf(Sections,title)];}
        static string MenuSection(string label)
        {
            if(label=="Bali Life")return label;
            if(label.Contains("Hablar") || label.Contains("Escribir") || label.Contains("escucha") || label=="Acciones de Bali")return "Conversar";
            if(label=="Agenda" || label.Contains("pendientes") || label=="Abrir panel principal")return "Mi día";
            if(label.Contains("rutina") || label.Contains("automatiza") || label.Contains("Automatiza") || label.Contains("control") ||
                label.Contains("Control") || label.Contains("ventana") || label=="Sistema" || label=="Visión")return "Asistente";
            return "Ajustes";
        }
        static IEnumerable<FrameworkElement> Descendants(DependencyObject root)
        {
            foreach(var node in LogicalTreeHelper.GetChildren(root).OfType<FrameworkElement>())
            {
                yield return node;
                foreach(var child in Descendants(node))yield return child;
            }
        }
        void JumpToSetting(int index,string caption)
        {
            OpenPanel(index);
            Dispatcher.BeginInvoke(new Action(()=>{
                if(panel==null || tabs.SelectedIndex!=index)return;
                var root=(ScrollViewer)((TabItem)tabs.Items[index]).Content;
                var target=Descendants(root).FirstOrDefault(x=>{
                    var block=x as TextBlock;var control=x as ContentControl;
                    var name=block!=null?block.Text:control==null?"":control.Content as string;
                    return !String.IsNullOrEmpty(name) && Workflows.Normalize(name).Contains(Workflows.Normalize(caption));
                });
                if(target==null)return;
                for(var parent=target.Parent;parent!=null;parent=LogicalTreeHelper.GetParent(parent))
                    if(parent is Expander)((Expander)parent).IsExpanded=true;
                target.BringIntoView();target.Focus();
                var layer=System.Windows.Documents.AdornerLayer.GetAdornerLayer(target);
                if(layer==null)return;
                var mark=new SettingMark(target);layer.Add(mark);
                var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
                timer.Tick+=(s,e)=>{timer.Stop();layer.Remove(mark);};timer.Start();
            }),System.Windows.Threading.DispatcherPriority.Loaded);
        }
        sealed class SettingMark:System.Windows.Documents.Adorner
        {
            internal SettingMark(UIElement target):base(target){IsHitTestVisible=false;}
            protected override void OnRender(DrawingContext dc)
            {dc.DrawRoundedRectangle(null,new Pen(Brushes.DarkTurquoise,2),new Rect(AdornedElement.RenderSize),4,4);}
        }
        void SettingsDirectory(Panel page)
        {
            ActionButton(page,"Manual sin conexión (PDF)",OpenUserManual);
            var search=new TextBox{MaxLength=100,Margin=new Thickness(0,0,0,12)};
            page.Children.Add(Label("Buscar en ajustes"));page.Children.Add(search);
            System.Windows.Automation.AutomationProperties.SetName(search,"Buscar en ajustes");
            var list=new StackPanel();page.Children.Add(list);
            var groups=new[]{"General","Apariencia","Voz e IA","Vida artificial","Conexiones","Privacidad y seguridad","Avanzado"};
            var rows=new List<Tuple<int,int,string,string,string>>();
            Action<int,int,string,string,string> add=(g,i,title,anchor,tags)=>rows.Add(Tuple.Create(g,i,title,anchor,tags));
            add(0,1,"Inicio automático","Iniciar al entrar","inicio con windows arrancar comportamiento");
            add(0,AgendaTab,"Avisos y notificaciones","Leer recordatorios explícitos en Concentrado","agenda recordatorios voz");
            add(0,VisionTab,"Idioma de lectura de pantalla","Idioma OCR","idiomas reconocimiento visual");
            add(1,AppearanceTab,"Movimiento reducido","Movimiento reducido","accesibilidad animaciones");
            add(1,AppearanceTab,"Posición del editor","Posición de acciones y editor","ubicación mascota");
            add(1,AppearanceTab,"Estilo y tema","Tema","apariencia clásico minimal orb retro pixel animaciones movimiento reducido");
            add(1,1,"Tamaño y posición","Tamaño","escala mascota posición escritorio");
            add(2,3,"Micrófono y reconocimiento","Micrófono de Windows","entrada windows whisper escucha");
            add(2,3,"Voz de Windows","Voz de Windows","helena síntesis volumen");
            add(2,IntelligenceTab,"DeepSeek y modelo","Modelo conversacional","proveedor inteligencia clave API");
            add(2,IntelligenceTab,"Longitud de respuesta","Longitud de respuesta","tokens salida presupuesto consumo");
            add(2,IntelligenceTab,"Límite diario","Peticiones diarias","consumo consultas máximas");
            add(2,IntelligenceTab,"Presupuesto mensual","Presupuesto mensual estimado","consumo dólares gasto");
            add(3,LifeTab,"Nivel de iniciativa","Nivel de iniciativa","autonomía entretenimiento sugerencias");
            add(3,2,"Personalidad","Personalidad","autonomía comportamiento");
            add(3,LifeTab,"Bali Life","Activar Bali Life","tamagotchi mascota entretenimiento habitación");
            add(4,ConnectionsTab,"Servicios conectados","Conexiones","conectores integraciones autorizaciones");
            add(5,IntelligenceTab,"Credencial y revocación","Eliminar clave","privacidad permisos revocar deepseek");
            add(5,AgendaTab+3,"Memoria y datos locales","Memoria","privacidad recuerdos exportar eliminar proyectos");
            add(5,AgendaTab+3,"Exportar recuerdos","Exportar recuerdos","descargar privacidad copia local");
            add(5,AgendaTab+1,"Revocar una aplicación","Revocar autorización","permisos aplicaciones quitar acceso");
            add(5,ConnectionsTab,"Revocar una conexión","Revocar y desconectar","permisos servicios");
            add(5,ComputerTab,"Permisos del escritorio","Permitir","seguridad control autorizaciones");
            add(6,DiagnosticTab,"Diagnóstico y registros","Diagnóstico","rendimiento bitácora cpu ram");
            add(6,AgentsTab,"Laboratorio de agentes","Laboratorio","motor cognitivo desarrollo");
            add(6,LipTab,"Laboratorio de voz","Sincronización","visemas habla diagnóstico");
            Action render=()=>{
                list.Children.Clear();
                var term=Workflows.Normalize(search.Text);
                for(int g=0;g<groups.Length;g++){
                    int group=g;
                    var matches=rows.Where(r=>r.Item1==group && Workflows.Normalize(groups[group]+" "+r.Item3+" "+r.Item4+" "+r.Item5).Contains(term)).ToArray();
                    if(matches.Length==0)continue;
                    var entries=new WrapPanel();
                    var section=new Expander{Header=groups[g],Content=entries,IsExpanded=term.Length>0 || g==0,Padding=new Thickness(8),Margin=new Thickness(0,2,0,3),Foreground=ink};
                    list.Children.Add(section);
                    foreach(var row in matches)ActionButton(entries,row.Item3,()=>JumpToSetting(row.Item2,row.Item4));
                }
                if(list.Children.Count==0)list.Children.Add(Label("Sin coincidencias."));
            };
            search.TextChanged+=(s,e)=>render();render();
        }
    }
}
