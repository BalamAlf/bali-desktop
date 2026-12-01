using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        enum WorldPage { Habitacion, Inventario, Personalizacion, Decoracion, Diario, Estado }
        static readonly string[] WorldPages={"Cuidados","Inventario","Personalización","Decoración","Diario","Estado"};
        static readonly string[] DecorLabels={"Cama","Escritorio","Alfombra","Plantas","Lámpara","Cuadro","Estantería","Recarga","Ambiente"};
        static readonly string[] GearLabels={"Cabeza","Rostro","Espalda","Pecho","Muñeca"};
        StackPanel worldPanel;
        Button[] worldTabs;
        WorldPage worldPage;
        PetShelf activeShelf;
        RoomSlot activeSlot;
        GearSlot activeGear;
        PetRoomDesign worldDraft;
        bool worldDraftDirty;
        RoomLight? decorLight;
        TextBlock worldDraftInfo;
        ScrollViewer petScroll;
        FrameworkElement worldQuickControls;

        bool careOpen;
        RoomStudy? studyBeforeDecoration;
        void BuildWorldControls(Panel body)
        {
            var nav=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,1,0,2)};body.Children.Add(nav);
            var icons=new[]{"M10,17 L3,10 C-1,4 7,2 10,7 C13,2 21,4 17,10Z","M3,7 L10,3 17,7 10,11Z M3,7 V15 L10,19 17,15 V7 M10,11 V19","M4,5 H16 M4,10 H16 M4,15 H16 M7,3 V7 M13,8 V12 M9,13 V17","M3,9 L10,3 17,9 M5,8 V17 H15 V8","M3,3 H16 V17 H3Z","M3,15 L8,10 11,12 17,5"};
            worldTabs=new Button[WorldPages.Length];
            for(int i=0;i<WorldPages.Length;i++)
            {
                var page=(WorldPage)i;
                worldTabs[i]=PetIcon(nav,WorldPages[i],icons[i],()=>{if(page==WorldPage.Habitacion)careOpen=worldPage!=page || !careOpen;OpenWorldPage(page!=WorldPage.Habitacion && page==worldPage && !worldDraftDirty?WorldPage.Habitacion:page);});
                if(i>=4)worldTabs[i].Visibility=Visibility.Collapsed;
            }
            PetIcon(nav,"Juegos","M4,7 H16 L18,14 L16,16 L12,13 H8 L4,16 L2,14Z M5,10 H9 M7,8 V12 M13,10 H14 M15,12 H16",()=>{if(worldDraftDirty)return;OpenWorldPage(WorldPage.Habitacion);if(life.PetProgress.Sequence==null)BeginPetGame();});
            worldPanel=new StackPanel{Margin=new Thickness(1,0,0,9)};body.Children.Add(worldPanel);
            SetWorldTab();
        }
        void SetWorldTab()
        {
            for(int i=0;i<worldTabs.Length;i++)
            {
                bool selected=(int)worldPage==i;
                worldTabs[i].Opacity=selected?1:.85;
                ToolTipService.SetShowOnDisabled(worldTabs[i],true);
                worldTabs[i].ToolTip=WorldPages[i];
                System.Windows.Automation.AutomationProperties.SetItemStatus(worldTabs[i],selected?"Seleccionado":"");
            }
            worldPanel.Visibility=worldPage==WorldPage.Habitacion?Visibility.Collapsed:Visibility.Visible;
        }
        void OpenWorldPage(WorldPage page)
        {
            if(page!=worldPage && worldDraftDirty)return;
            if(page!=worldPage)
            {
                worldDraft=null;decorLight=null;
                SetRoomLighting(LivingRoomArt.AtHour(DateTime.Now.Hour),clock.Elapsed.TotalSeconds,true);
            }
            worldPage=page;SetWorldTab();
            if(page==WorldPage.Decoracion && roomStudy!=RoomStudy.Taller){
                studyBeforeDecoration=roomStudy;SetRoomStudy(RoomStudy.Taller);
            }else if(page!=WorldPage.Decoracion && studyBeforeDecoration.HasValue){
                var previous=studyBeforeDecoration.Value;studyBeforeDecoration=null;SetRoomStudy(previous);
            }
            if(page==WorldPage.Personalizacion || page==WorldPage.Decoracion)
            {
                if(worldDraft==null)worldDraft=life.World.Design.Copy();
            }
            RenderWorldPage();RefreshPetLife();
        }
        void LeaveWorldEditor(bool save)
        {
            if(save && life.SaveWorldDesign(worldDraft,DateTime.UtcNow))Save();
            worldDraft=null;worldDraftDirty=false;
            foreach(var tab in worldTabs)tab.IsEnabled=true;
            if(decorLight.HasValue)
            {
                decorLight=null;
                SetRoomLighting(LivingRoomArt.AtHour(DateTime.Now.Hour),clock.Elapsed.TotalSeconds,true);
            }
            OpenWorldPage(WorldPage.Habitacion);
            worldTabs[0].Focus();
        }
        void UpdateWorldDesign()
        {
            var design=worldDraft??life.World.Design;
            roomArt.SetDesign(design);roomRobot.SetDesign(design);
            int plants=design.At(RoomSlot.Plantas);
            roomGarden.Visibility=plants==0?Visibility.Visible:Visibility.Collapsed;
            roomShelfPlants.Visibility=plants==1?Visibility.Visible:Visibility.Collapsed;
        }
        void MarkWorldDraft()
        {
            worldDraftDirty=true;UpdateWorldDesign();
            worldDraftInfo.Text="Vista previa · Usa Guardar o Cancelar.";
            foreach(var tab in worldTabs)tab.IsEnabled=tab==worldTabs[(int)worldPage];
        }
        WrapPanel WorldRow(Panel parent)
        {
            var row=new WrapPanel{Margin=new Thickness(0,1,0,2)};parent.Children.Add(row);return row;
        }
        Button WorldChoice(Panel row,string name,bool selected,Action action)
        {
            var button=PetControl(row,name,action);
            if(selected)button.FontWeight=FontWeights.Bold;
            button.BorderBrush=LightTheme?ColorOf("#9E7957"):ColorOf("#8D7757");
            button.Background=selected?(LightTheme?ColorOf("#D9CEB6"):ColorOf("#444D3A")):Brushes.Transparent;
            System.Windows.Automation.AutomationProperties.SetItemStatus(button,selected?"Seleccionado":"");
            return button;
        }
        void WorldSelection(Panel parent,string heading,string[] labels,int selected,Action<int> change,bool compact=false)
        {
            if(!compact)PetText(parent,heading,12).FontWeight=FontWeights.SemiBold;
            var row=WorldRow(parent);
            if(compact)
            {
                var label=PetText(row,heading,12);
                label.FontWeight=FontWeights.SemiBold;label.Width=96;label.VerticalAlignment=VerticalAlignment.Center;
            }
            for(int i=0;i<labels.Length;i++)
            {
                int option=i;
                WorldChoice(row,labels[i],i==selected,()=>{change(option);RenderWorldPage(labels[option]);});
            }
        }
        void RenderWorldPage(string restoreFocus=null)
        {
            worldPanel.Children.Clear();
            switch(worldPage)
            {
                case WorldPage.Personalizacion:
                    WorldSelection(worldPanel,"Carcasa",new[]{"Esmalte verde","Cobre","Acero"},worldDraft.Shell,i=>{worldDraft.Shell=i;MarkWorldDraft();},true);
                    WorldSelection(worldPanel,"Luz del cuerpo",new[]{"Cian","Ámbar","Salvia"},worldDraft.Light,i=>{worldDraft.Light=i;MarkWorldDraft();},true);
                    WorldSelection(worldPanel,"Acabado",new[]{"Satinado","Mate"},worldDraft.Finish,i=>{worldDraft.Finish=i;MarkWorldDraft();},true);
                    WorldSelection(worldPanel,"Accesorios",GearLabels,(int)activeGear,i=>activeGear=(GearSlot)i,true);
                    var gear=WorldRow(worldPanel);
                    WorldChoice(gear,"Sin accesorio",worldDraft.Gear[(int)activeGear]==null,()=>ChooseGear(null));
                    foreach(var item in BaliLifeEngine.WorldCatalog.Where(x=>x.Shelf==PetShelf.Accesorios && x.Gear==activeGear))
                        DesignItem(gear,item,worldDraft.Has(item.Gear,item.Id),()=>ChooseGear(item));
                    WorldDraftButtons();break;
                case WorldPage.Decoracion:
                    WorldSelection(worldPanel,"Objetos y ambiente",DecorLabels,(int)activeSlot,i=>activeSlot=(RoomSlot)i);
                    var colors=WorldRow(worldPanel);
                    WorldChoice(colors,"Original",worldDraft.At(activeSlot)==0,()=>ChooseDecor(null,0));
                    foreach(var item in BaliLifeEngine.WorldCatalog.Where(x=>x.Variant!=0 && x.Room==activeSlot))
                        DesignItem(colors,item,worldDraft.At(activeSlot)==item.Variant,()=>ChooseDecor(item,item.Variant));
                    if(activeSlot==RoomSlot.Cuadro || activeSlot==RoomSlot.Plantas)
                        WorldChoice(colors,"Retirar",worldDraft.At(activeSlot)==2,()=>ChooseDecor(null,2));
                    var preview=WorldRow(worldPanel);
                    WorldChoice(preview,"Vista de día",decorLight==RoomLight.Afternoon,()=>PreviewDecorLight(RoomLight.Afternoon));
                    WorldChoice(preview,"Vista de noche",decorLight==RoomLight.Night,()=>PreviewDecorLight(RoomLight.Night));
                    WorldDraftButtons();break;
                case WorldPage.Inventario:RenderInventory();break;
                case WorldPage.Diario:RenderDiary();break;
                case WorldPage.Estado:RenderWorldStatus();break;
            }
            if(restoreFocus!=null)
            {
                var target=worldPanel.Children.OfType<Panel>().SelectMany(x=>x.Children.OfType<Button>())
                    .FirstOrDefault(x=>(string)x.Content==restoreFocus);
                if(target!=null)target.Focus();
            }
        }
        void WorldDraftButtons()
        {
            var row=WorldRow(worldPanel);
            PetControl(row,"Guardar",()=>LeaveWorldEditor(true));
            PetControl(row,"Cancelar",()=>LeaveWorldEditor(false));
            worldDraftInfo=PetText(worldPanel,worldDraftDirty?"Vista previa · Usa Guardar o Cancelar.":"Puedes probar cambios en el cuarto.",12);
        }
        void ChooseGear(WorldItem item)
        {
            worldDraft.Gear[(int)activeGear]=item==null?null:item.Id;
            MarkWorldDraft();RenderWorldPage(item==null?"Sin accesorio":item.Name);
        }
        void ChooseDecor(WorldItem item,int variant)
        {
            worldDraft.Room[(int)activeSlot]=variant;
            MarkWorldDraft();RenderWorldPage(item==null?(variant==0?"Original":"Retirar"):item.Name);
        }
        void PreviewDecorLight(RoomLight light)
        {
            decorLight=light;SetRoomLighting(light,clock.Elapsed.TotalSeconds,true);
            RenderWorldPage(light==RoomLight.Night?"Vista de noche":"Vista de día");
        }
        void DesignItem(Panel row,WorldItem item,bool selected,Action apply)
        {
            bool owned=life.Owns(item);
            var button=WorldChoice(row,owned?item.Name:item.Name+" · "+item.Xp+" XP",selected,apply);
            button.IsEnabled=owned || selected;
            if(!owned)button.ToolTip="Se desbloquea con "+item.Xp+" XP";
        }

        void RenderInventory()
        {
            WorldSelection(worldPanel,"Inventario",Enum.GetNames(typeof(PetShelf)),(int)activeShelf,i=>activeShelf=(PetShelf)i);
            var items=WorldRow(worldPanel);
            foreach(var item in BaliLifeEngine.WorldCatalog.Where(x=>x.Shelf==activeShelf))
            {
                bool owned=life.Owns(item);
                int stock=item.Food==null?0:life.StockFor(item);
                string label=item.Symbol+"  "+item.Name+(owned?(item.Food==null?"":" · "+stock.ToString()):" · "+item.Xp+" XP");
                var button=WorldChoice(items,label,false,()=>SelectWorldItem(item));
                button.IsEnabled=owned && (item.Food==null || stock>0) &&
                    (item.Food==null && item.Activity==0 || life.PetRunning && life.PetProgress.Sequence==null);
                button.ToolTip=owned?(item.Food!=null?"Dar alimento":item.Activity!=0?"Usar":item.Shelf==PetShelf.Accesorios?"Probar accesorio":"Probar en el cuarto"):
                    "Se desbloquea con "+item.Xp+" XP";
            }
            if(activeShelf==PetShelf.Alimentos)
                PetControl(WorldRow(worldPanel),"Reponer despensa",()=>{life.RefillWorldFood();Save();RenderWorldPage("Reponer despensa");});
        }
        void SelectWorldItem(WorldItem item)
        {
            if(item.Food!=null || item.Activity!=0)
            {
                var activity=item.Food!=null?PetActivity.Comer:item.Activity;
                ApproachRoom(life.ActivityZone(activity),RoomActivity(activity),()=>{
                    if(!life.UseWorldItem(item,DateTime.UtcNow)){RoomFeedback("Ese artículo ya no está disponible.");return;}
                    if(item.Food!=null)petBiteAt=clock.Elapsed.TotalSeconds;
                    ReactPet(item.Food!=null?Expression.Satisfacción:Expression.Curiosidad);
                    if(worldPage==WorldPage.Inventario)RenderWorldPage();
                });
                return;
            }
            if(item.Shelf==PetShelf.Accesorios)
            {
                activeGear=item.Gear;OpenWorldPage(WorldPage.Personalizacion);
                ChooseGear(worldDraft.Has(item.Gear,item.Id)?null:item);
            }
            else
            {
                activeSlot=item.Room;OpenWorldPage(WorldPage.Decoracion);
                ChooseDecor(item,item.Variant);
            }
        }
        void RenderDiary()
        {
            var notes=life.World.Journal;
            if(notes.Count==0)PetText(worldPanel,"El diario se llenará con los momentos destacados de Bali.");
            foreach(var note in notes)
            {
                var line=PetText(worldPanel,note.Utc.ToLocalTime().ToString("dd MMM · HH:mm")+"   "+note.Text,12);
                line.Margin=new Thickness(0,3,0,1);
            }
        }
        void RenderWorldStatus()
        {
            var p=life.PetProgress;
            PetText(worldPanel,"Nivel "+BaliLifeEngine.PetLevel(p)+" · "+p.Experience+" XP",16).FontWeight=FontWeights.SemiBold;
            var next=BaliLifeEngine.WorldCatalog.Where(x=>!life.Owns(x)).OrderBy(x=>x.Xp).FirstOrDefault();
            if(next!=null)PetText(worldPanel,"Próximo objeto · "+next.Name+" · "+next.Xp+" XP",12);
            var hobbies=BaliLifeEngine.Hobbies.Select(x=>new{Activity=x,Count=life.Interest(x)}).Where(x=>x.Count>0).OrderByDescending(x=>x.Count).ToArray();
            PetText(worldPanel,"Aficiones del personaje",13).FontWeight=FontWeights.SemiBold;
            PetText(worldPanel,hobbies.Length==0?"Bali aún está descubriendo su taller.":
                String.Join(" · ",hobbies.Select(x=>BaliLifeEngine.Hobby(x.Activity)+(x.Count<3?" (probando)":""))),12);
        }
        void ResetWorldPresentation()
        {
            if(studyBeforeDecoration.HasValue){roomStudy=studyBeforeDecoration.Value;studyBeforeDecoration=null;}
            careOpen=false;worldDraft=null;worldDraftDirty=false;decorLight=null;worldPage=WorldPage.Habitacion;
            if(worldTabs==null)return;
            foreach(var tab in worldTabs)tab.IsEnabled=true;
            SetWorldTab();worldPanel.Children.Clear();petScroll.ScrollToTop();
        }
    }
}

