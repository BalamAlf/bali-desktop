using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        const int WorkflowTab=ComputerTab+1, HomeTab=WorkflowTab+1, ConnectionsTab=HomeTab+1;
        const int SettingsTab=ConnectionsTab+1;
        static readonly string[] Sections={"Conversar","Mi día","Asistente","Memoria","Bali Life","Ajustes"};
        static readonly int[][] Destinations={
            new[]{0},new[]{HomeTab,AgendaTab},new[]{WorkflowTab,AgendaTab+4,AgendaTab+1,AgendaTab+5,VisionTab,ComputerTab},
            new[]{AgendaTab+3,AgendaTab+2},new int[0],new[]{SettingsTab,1,AppearanceTab,3,IntelligenceTab,2,LifeTab,ConnectionsTab,LipTab,DiagnosticTab,AgentsTab}};
        bool LightTheme
        {
            get
            {
                if(settings.Experience.Theme!=3)return settings.Experience.Theme==1 || settings.Experience.Theme==0 && settings.Light;
                return (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) as int?).GetValueOrDefault(1)==1;
            }
        }
        static int NavigationSection(int page)
        {for(int i=0;i<Destinations.Length;i++)if(Destinations[i].Contains(page))return i;return 0;}
        void FitMainPanel(Window window)
        {
            var monitor=System.Windows.Forms.Screen.FromPoint(Desktop.Position(handle)).WorkingArea;
            double scale=Desktop.Scale(handle);
            window.MinWidth=Math.Min(window.MinWidth,(monitor.Width-26)/scale);
            window.MinHeight=Math.Min(window.MinHeight,(monitor.Height-26)/scale);
            window.SourceInitialized+=(s,e)=>
            {
                int width=Math.Min(monitor.Width-20,(int)(window.Width*scale));
                int height=Math.Min(monitor.Height-20,(int)(window.Height*scale));
                var point=new System.Drawing.Point(monitor.Left+(monitor.Width-width)/2,monitor.Top+(monitor.Height-height)/2);
                Desktop.PlaceWindow(new System.Windows.Interop.WindowInteropHelper(window).Handle,point,width,height);
            };
        }
        ResourceDictionary ExperienceResources(Brush foreground,Brush background,Brush outline)
        {
            var resources=new ResourceDictionary();
            resources[SystemColors.WindowBrushKey]=background;
            resources[SystemColors.WindowTextBrushKey]=foreground;
            resources[SystemColors.ControlTextBrushKey]=foreground;
            resources[SystemColors.ControlBrushKey]=background;
            var field=new Style(typeof(TextBox));
            field.Setters.Add(new Setter(Control.ForegroundProperty,foreground));
            field.Setters.Add(new Setter(Control.BackgroundProperty,background));
            field.Setters.Add(new Setter(Control.BorderBrushProperty,outline));
            field.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,6,9,6)));
            field.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,36d));
            field.Setters.Add(new Setter(TextBox.CaretBrushProperty,foreground));
            resources[typeof(TextBox)]=field;
            RecoveryStyles(resources,foreground,background,outline);
            return resources;
        }
        void InstallNavigation(DockPanel root)
        {
            var sidebar=new DockPanel{Width=172,Background=surface,LastChildFill=true,Margin=new Thickness(0,0,18,0)};
            var brand=new StackPanel{Margin=new Thickness(15,16,12,10)};
            brand.Children.Add(Label("Bali Desktop",23));DockPanel.SetDock(brand,Dock.Top);sidebar.Children.Add(brand);
            var navigation=new ListBox{ItemsSource=Sections,Background=surface,Foreground=ink,BorderThickness=new Thickness(0),Margin=new Thickness(7,0,7,7)};
            var rows=new Style(typeof(ListBoxItem));
            rows.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,7,6,7)));
            rows.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,36d));navigation.ItemContainerStyle=rows;
            System.Windows.Automation.AutomationProperties.SetName(navigation,"Navegación principal");
            sidebar.Children.Add(navigation);DockPanel.SetDock(sidebar,Dock.Left);root.Children.Add(sidebar);
            var area=new DockPanel{LastChildFill=true};
            var header=new StackPanel{Margin=new Thickness(0,5,0,8)};
            var heading=Label("",28);header.Children.Add(heading);
            var subnav=new WrapPanel();header.Children.Add(subnav);
            DockPanel.SetDock(header,Dock.Top);area.Children.Add(header);area.Children.Add(tabs);root.Children.Add(area);
            var content=new FrameworkElementFactory(typeof(ContentPresenter),"PART_SelectedContentHost");
            content.SetValue(ContentPresenter.ContentSourceProperty,"SelectedContent");
            tabs.Template=new ControlTemplate(typeof(TabControl)){VisualTree=content};
            bool synchronizing=false;
            Action refresh=()=>
            {
                if(tabs.SelectedIndex<0)return;
                synchronizing=true;
                int group=NavigationSection(tabs.SelectedIndex);
                navigation.SelectedIndex=group;heading.Text=Sections[group];subnav.Children.Clear();
                if(group==5 && tabs.SelectedIndex!=SettingsTab)ActionButton(subnav,"‹ Todos los ajustes",()=>tabs.SelectedIndex=SettingsTab);
                else if(group!=5 && Destinations[group].Length>1)
                    foreach(int index in Destinations[group])
                    {
                        var item=(TabItem)tabs.Items[index];int destinationIndex=index;
                        var link=ActionButton(subnav,(string)item.Header,()=>tabs.SelectedIndex=destinationIndex);
                        if(index==tabs.SelectedIndex){link.FontWeight=FontWeights.Bold;link.BorderBrush=ColorOf(LightTheme?"#237698":"#5FBFDC");}
                    }
                synchronizing=false;
            };
            tabs.SelectionChanged+=(s,e)=>{if(e.Source==tabs)refresh();};
            navigation.SelectionChanged+=(s,e)=>{if(synchronizing || navigation.SelectedIndex<0)return;
                if(navigation.SelectedIndex==4){OpenWorldDestination();refresh();return;}
                tabs.SelectedIndex=Destinations[navigation.SelectedIndex][0];};
            refresh();
        }
        void Dashboard(Panel page)
        {
            var summary=new StackPanel{Margin=new Thickness(18,14,18,12)};
            page.Children.Add(new Border{Background=canvas,CornerRadius=new CornerRadius(8),Child=summary,Margin=new Thickness(0,0,0,16)});
            var state=Label("",20);summary.Children.Add(state);
            var overview=Label("");summary.Children.Add(overview);
            Heading(page,"Agenda de hoy");
            var agenda=Label("");page.Children.Add(agenda);
            var recent=Label("");
            Action paint=()=>
            {
                var now=DateTime.Today;
                var daily=personal.Data.Items.Where(x=>x.State=="Activo" && (x.Kind=="Pendiente" || x.Kind=="Recordatorio") &&
                    x.Date.HasValue && x.Date.Value.Date==now).OrderBy(x=>x.Date).Take(5).ToArray();
                state.Text="Modo "+settings.Mode;
                overview.Text=(workflowCurrent==null?"Sin automatizaciones activas":workflowCurrent.Plan.Intent)+"  ·  "+
                    (settings.Intelligence.Enabled && settings.Intelligence.Verified?"DeepSeek disponible bajo demanda":"Conversación local disponible");
                agenda.Text=daily.Length==0?"No hay tareas ni recordatorios programados para hoy.":String.Join("\n",daily.Select(x=>
                    x.Date.Value.ToString("HH:mm")+"   "+x.Text.Substring(0,Math.Min(125,x.Text.Length))));
                recent.Text=workflows.History.Count==0?"Todavía no hay automatizaciones recientes.":workflows.History.Last().ToString();
            };
            page.IsVisibleChanged+=(s,e)=>{if(page.IsVisible)paint();};paint();
            var actions=new WrapPanel();page.Children.Add(actions);
            ActionButton(actions,"Escribir a Bali",OpenFloatingWriting);
            ActionButton(actions,"Ver agenda",()=>OpenPanel(AgendaTab));
            ActionButton(actions,"Ver automatizaciones",()=>OpenPanel(WorkflowTab));
            ActionButton(actions,"Ver conexiones",()=>OpenPanel(ConnectionsTab));
            Heading(page,"Actividad reciente");page.Children.Add(recent);
        }
        void ThemeSelection(Panel page)
        {
            var themes=Choice(page,"Tema",new[]{"Preferencia anterior","Claro","Oscuro","Automático según Windows"});
            themes.SelectedIndex=Math.Max(0,Math.Min(3,settings.Experience.Theme));
            themes.SelectionChanged+=(s,e)=>
            {
                if(themes.SelectedIndex<0)return;
                settings.Experience.Theme=themes.SelectedIndex;
                Save();
                int index=tabs.SelectedIndex;
                Dispatcher.BeginInvoke(new Action(()=>{if(panel!=null){panel.Close();OpenPanel(index);}}));
            };
        }
        void ApplyExperience()
        {
            var options=settings.Experience;
            face.Options=options;
            if(gallery!=null)gallery.Options=options;
            if(conversationFace!=null)conversationFace.Options=options;
            foreach(var sample in appearancePreviews){sample.Options=options;sample.InvalidateVisual();}
            face.InvalidateVisual();Apply();RefreshFloatingPreferences();
        }
        static string AppearanceName(FaceStyle style)
        {
            switch(style)
            {
                case FaceStyle.Clásico:return "Classic";
                case FaceStyle.Minimalista:return "Minimal";
                case FaceStyle.Orb:return "Orb";
                default:return "Retro Pixel";
            }
        }
    }
}
