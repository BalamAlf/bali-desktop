using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        Expander initiativeSettings;
        void AddProactiveLab(Panel page)
        {
            var options=desktopConfig.Proactive;
            initiativeSettings=ContextSection(page,"Iniciativas locales");
            var body=(StackPanel)initiativeSettings.Content;
            var status=Label("");body.Children.Add(status);
            var level=Choice(body,"Nivel de iniciativa · Equilibrado recomendado",InitiativePolicy.Levels);
            level.SelectedIndex=options.Level;
            level.SelectionChanged+=(s,e)=>
            {
                if(level.SelectedIndex<0)return;
                options.Level=level.SelectedIndex;options.Enable=options.Level>0;
                if(options.Level==0)CloseInitiative();
                PersistInitiatives();
            };
            foreach(InitiativeCategory category in Enum.GetValues(typeof(InitiativeCategory)))
            {
                int bit=(int)category;
                Toggle(body,category.ToString(),(options.Categories & bit)!=0,value=>
                {options.Categories=value?options.Categories|bit:options.Categories & ~bit;PersistInitiatives();});
            }
            Toggle(body,"Mostrar sugerencias junto a la mascota",!options.HideVisual,value=>{options.HideVisual=!value;PersistInitiatives();});
            Toggle(body,"Hablar espontáneamente con Helena",options.Speak,value=>{options.Speak=value;PersistInitiatives();});
            Toggle(body,"Usar la aplicación activa autorizada para identificar el proyecto",options.Foreground,value=>{options.Foreground=value;PersistInitiatives();});
            var intervals=new[]{15,30,45,60,90,120,180,240};
            var frequency=Choice(body,"Intervalo mínimo en minutos",intervals.Select(n=>n.ToString()).ToArray());
            frequency.SelectedIndex=Array.IndexOf(intervals,options.Frequency);
            frequency.SelectionChanged+=(s,e)=>{if(frequency.SelectedIndex>=0){options.Frequency=intervals[frequency.SelectedIndex];PersistInitiatives();}};
            var budget=Choice(body,"Máximo de sugerencias por día",new[]{"1","2","3","4","5"});
            budget.SelectedIndex=options.DailyLimit-1;
            budget.SelectionChanged+=(s,e)=>{if(budget.SelectedIndex>=0){options.DailyLimit=budget.SelectedIndex+1;PersistInitiatives();}};
            var hours=Enumerable.Range(0,24).Select(x=>x.ToString("00")+":00").ToArray();
            var start=Choice(body,"Hora de inicio del silencio",hours);start.SelectedIndex=options.QuietStart;
            var end=Choice(body,"Hora de fin del silencio (misma hora para desactivar)",hours);end.SelectedIndex=options.QuietEnd;
            start.SelectionChanged+=(s,e)=>{if(start.SelectedIndex>=0){options.QuietStart=start.SelectedIndex;PersistInitiatives();}};
            end.SelectionChanged+=(s,e)=>{if(end.SelectedIndex>=0){options.QuietEnd=end.SelectedIndex;PersistInitiatives();}};
            Heading(body,"Historial de decisiones");
            var list=new ListBox{Height=126};body.Children.Add(list);
            var detail=Label("");body.Children.Add(detail);
            list.SelectionChanged+=(s,e)=>
            {
                var record=list.SelectedItem as InitiativeEntry;
                detail.Text=record==null?"":record.Reason+(record.Reaction=="Pospuesta"?" · revisar después de "+record.Until.ToLocalTime().ToString("g"):"");
            };
            Action refresh=()=>
            {
                if(level.SelectedIndex!=options.Level)level.SelectedIndex=options.Level;
                var previous=list.SelectedItem;
                list.ItemsSource=options.Journal.AsEnumerable().Reverse().ToArray();list.SelectedItem=previous;
                var learned=options.Preference.Where(x=>Enum.GetNames(typeof(InitiativeCategory)).Contains(x.Key));
                status.Text=!initiativeWritable?"No se pudo guardar la política de iniciativa.":learned.Any()?
                    "Preferencias aprendidas "+String.Join(", ",learned.Select(x=>x.Key+" "+x.Value)):"Aún no hay preferencias aprendidas.";
            };
            refreshInitiatives=refresh;
            panel.Closed+=(s,e)=>
            {if(refreshInitiatives==refresh){refreshInitiatives=null;initiativeSettings=null;}};
            ActionButton(body,"Restablecer reacciones aprendidas",()=>
            {
                if(MessageBox.Show(panel,"¿Restablecer las preferencias de iniciativa y las sugerencias descartadas?","Iniciativas",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                options.Preference.Clear();options.Muted.Clear();PersistInitiatives();
            });
            ActionButton(body,"Ver demostración visual",()=>
            {
                if(ProactiveBusy){status.Text="Espera a que termine el turno actual.";return;}
                var utc=DateTime.UtcNow;
                var sample=InitiativeDetector.Find(new InitiativeFacts{Due=2},utc.ToLocalTime(),utc).First();
                panel.Hide();
                PresentInitiative(sample,null,utc,false,true);
            });
            refresh();
        }
    }
}
