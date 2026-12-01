using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Automation=System.Windows.Automation.AutomationProperties;
using Drawing=System.Drawing;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        const int PetPanelWidth=650;
        int petPanelHeight=536;
        readonly Random petGameRandom=new Random();
        Window petWindow;
        Border petSurface;
        Drawing.Rectangle petPanelBounds;
        TextBlock petSummary,petActivity,petGameHint,petFlash,petScore;
        ProgressBar[] petBars;
        TextBlock[] petValues;
        Button[] petSymbols;
        Panel petFoodRow,petActionRow,petGameRow;
        Button petStartGame,petReplayGame,roomCancel,roomRecharge;
        double petPreviewAt=-1;
        double petBiteAt=-10;
        int petPreviewFrame=-2;
        string petGameNote;
        static readonly string[] PetSymbols={"●","▲","■","◆"};
        static readonly string[] PetSymbolNames={"Círculo","Triángulo","Cuadrado","Rombo"};

        bool PetPanelVisible {get{return petWindow!=null && petWindow.IsVisible;}}
        void PetSettings(Panel page)
        {
            var body=(StackPanel)ContextSection(page,"Bali Life").Content;
            body.Children.Add(Label("Modo de mascota virtual. El progreso se guarda localmente."));
            var enabled=new CheckBox{Content="Activar Bali Life",IsChecked=life.PetProgress!=null && life.PetProgress.Enabled,Foreground=ink,Margin=new Thickness(0,8,0,8)};
            var paused=new CheckBox{Content="Pausar la evolución virtual",IsChecked=life.PetProgress!=null && life.PetProgress.Paused,
                IsEnabled=enabled.IsChecked==true,Foreground=ink,Margin=new Thickness(0,2,0,8)};
            body.Children.Add(enabled);body.Children.Add(paused);
            var open=ActionButton(body,"Consultar Bali Life",OpenPetLife);
            open.IsEnabled=paused.IsEnabled;
            enabled.Click+=(s,e)=>{TogglePetLife(enabled.IsChecked==true);paused.IsEnabled=open.IsEnabled=enabled.IsChecked==true;};
            paused.Click+=(s,e)=>
            {
                life.SetPetPaused(paused.IsChecked==true,DateTime.UtcNow);Save();
                if(paused.IsChecked==true)
                {
                    petPreviewAt=-1;
                    if(initiative!=null && initiative.Action==InitiativeAction.Pet)CloseInitiative();
                }
                else if(PetPanelVisible)ReplayPetSequence();
                RefreshPetLife();
            };
        }
        void TogglePetLife(bool enabled)
        {
            life.SetPetEnabled(enabled,DateTime.UtcNow);
            if(!enabled)
            {
                HidePetLife();
                if(initiative!=null && initiative.Action==InitiativeAction.Pet)CloseInitiative();
            }
            Save();
        }
        void OpenPetLife()
        {
            if(life.PetProgress==null || !life.PetProgress.Enabled)return;
            if(petWindow==null)CreatePetLife();
            if(!petWindow.IsVisible)
            {
                StylePetLife();if(roomArt.Study!=roomStudy)SetRoomStudy(roomStudy);ShowRoomState(clock.Elapsed.TotalSeconds);ShowFloatingSurface(petWindow,petSurface);ReplayPetSequence();
            }
            PlaceFloatingSurface(petWindow,PetPanelWidth,petPanelHeight,ref petPanelBounds,true);
            RefreshPetLife();petWindow.Activate();
        }
        void HidePetLife()
        {
            if(PetPanelVisible)petWindow.Hide();
            roomArrival=null;roomNotice=null;ResetWorldPresentation();
            petPreviewAt=-1;
            roomTravelAt=roomLightAt=-1;foodMenuOpen=false;
        }
        void BindPetInk(FrameworkElement element,DependencyProperty property)
        {element.SetBinding(property,new System.Windows.Data.Binding("Foreground"){Source=petWindow});}
        TextBlock PetText(Panel parent,string value,double font=14)
        {
            var block=new TextBlock{Text=value,FontSize=font,TextWrapping=TextWrapping.Wrap};
            BindPetInk(block,TextBlock.ForegroundProperty);parent.Children.Add(block);return block;
        }
        Button PetIcon(Panel parent,string label,string icon,Action click)
        {
            var button=FloatingButton(parent,label,icon,click);
            BindPetInk(button,Control.ForegroundProperty);return button;
        }
        Button PetControl(Panel parent,string label,Action click)
        {
            var button=new Button{Content=label,MinHeight=36,MinWidth=40,Padding=new Thickness(7,2,7,2),Margin=new Thickness(0,1,4,0),
                Template=FloatingButtonTemplate,Background=Brushes.Transparent};
            BindPetInk(button,Control.ForegroundProperty);
            button.Click+=(s,e)=>click();parent.Children.Add(button);return button;
        }
        void FitRoomView()
        {
            if(roomViewport!=null && petWindow.ActualHeight>100)
                roomViewport.MaxHeight=Math.Max(95,Math.Min(372,petWindow.ActualHeight-95)*roomScale);
        }
        void CreatePetLife()
        {
            petWindow=FloatingSurface(true);petWindow.Title="Bali Life";
            petWindow.Width=PetPanelWidth;petWindow.Height=petPanelHeight;
            var layout=new StackPanel{Margin=new Thickness(14,8,14,10)};
            var body=layout;
            var stage=new Grid();body.Children.Add(stage);stage.Children.Add(CreateLivingRoom());
            var top=new DockPanel{VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(9,3,6,0)};stage.Children.Add(top);
            var close=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(close,Dock.Right);top.Children.Add(close);
            PetIcon(close,"Cerrar Bali Life","M5,5 L15,15 M5,15 L15,5",HidePetLife);
            var artPicker=PetControl(top,"Bali Life  ⌄",()=>{});artPicker.HorizontalAlignment=HorizontalAlignment.Left;artPicker.FontWeight=FontWeights.SemiBold;
            artPicker.ToolTip="Comparar estilos de habitación";artPicker.Click+=(s,e)=>RoomArtMenu(artPicker);

            var roomStatus=new DockPanel{Margin=new Thickness(1,0,1,7)};body.Children.Add(roomStatus);
            var commands=new StackPanel{Orientation=Orientation.Horizontal};
            DockPanel.SetDock(commands,Dock.Right);roomStatus.Children.Add(commands);
            roomCancel=PetIcon(commands,"Cancelar actividad","M5,5 L15,15 M5,15 L15,5",CancelRoomActivity);
            roomCancel.MinHeight=25;roomCancel.MinWidth=30;roomCancel.Visibility=Visibility.Collapsed;
            roomPeriod=PetText(roomStatus,"",12);roomPeriod.Width=55;roomPeriod.TextAlignment=TextAlignment.Right;DockPanel.SetDock(roomPeriod,Dock.Right);
            petActivity=PetText(roomStatus,"",13);
            BuildWorldControls(body);
            worldQuickControls=new StackPanel();body.Children.Add(worldQuickControls);
            body=(StackPanel)worldQuickControls;
            var details=WorldRow(body);
            PetControl(details,"Estado y aficiones",()=>OpenWorldPage(WorldPage.Estado));
            PetControl(details,"Diario",()=>OpenWorldPage(WorldPage.Diario));
            var needs=new System.Windows.Controls.Primitives.UniformGrid{Columns=5,Margin=new Thickness(0,0,0,2)};
            body.Children.Add(needs);
            var labels=new[]{"Alimentación","Energía","Diversión","Descanso","Curiosidad"};
            petBars=new ProgressBar[labels.Length];petValues=new TextBlock[labels.Length];
            for(int i=0;i<labels.Length;i++)
            {
                var cell=new StackPanel{Margin=new Thickness(1,0,8,5)};needs.Children.Add(cell);
                petValues[i]=PetText(cell,labels[i],11);
                var meter=new ProgressBar{Minimum=0,Maximum=100,Height=3,Margin=new Thickness(0,3,0,0)};
                Automation.SetName(meter,labels[i]);cell.Children.Add(meter);petBars[i]=meter;
            }
            petFoodRow=new WrapPanel{Margin=new Thickness(0,3,0,0)};body.Children.Add(petFoodRow);
            foreach(var food in BaliLifeEngine.Foods)PetIcon(petFoodRow,food.Name,food.Icon,()=>
            ApproachRoom(RoomZone.Station,"Alimentación",()=>{
                if(life.FeedPet(food,DateTime.UtcNow)){petBiteAt=clock.Elapsed.TotalSeconds;ReactPet(Expression.Satisfacción);}
            }));
            roomRecharge=PetControl(body,"Recargar energía",()=>DoPetAction(PetActivity.Recargar,Expression.Satisfacción));
            var actionLine=new WrapPanel();body.Children.Add(actionLine);
            PetIcon(actionLine,"Elegir alimento","M4,6 H16 L13,15 H7 Z M3,6 H17",OpenRoomFood);
            petActionRow=new WrapPanel();actionLine.Children.Add(petActionRow);
            PetIcon(petActionRow,"Descansar","M14,3 A8,8 0 1 0 17,14 A7,7 0 0 1 14,3",()=>DoPetAction(PetActivity.Dormir,Expression.Sueño));
            PetIcon(petActionRow,"Despertar","M6,6 L3,3 M14,6 L17,3 M6,14 L3,17 M14,14 L17,17 M10,5 A5,5 0 1 1 9.9,5",()=>DoPetAction(PetActivity.Despertar,Expression.Saludo));
            PetIcon(petActionRow,"Acariciar","M10,17 L3,10 C-1,4 7,2 10,7 C13,2 21,4 17,10 Z",()=>DoPetAction(PetActivity.Cariño,Expression.Alegría));
            petStartGame=PetIcon(actionLine,"Jugar a memoria visual","M4,7 H16 L18,14 L16,16 L12,13 H8 L4,16 L2,14 Z M5,10 H9 M7,8 V12 M13,10 H14 M15,12 H16",BeginPetGame);
            petGameRow=new WrapPanel();body.Children.Add(petGameRow);
            petSymbols=new Button[4];
            for(int i=0;i<petSymbols.Length;i++)
            {
                int symbol=i;petSymbols[i]=PetControl(petGameRow,PetSymbols[i],()=>ChoosePetSymbol(symbol));
                petSymbols[i].FontSize=20;Automation.SetName(petSymbols[i],PetSymbolNames[i]);
            }
            petReplayGame=PetControl(petGameRow,"Ver",ReplayPetSequence);Automation.SetName(petReplayGame,"Volver a ver la secuencia");
            PetControl(petGameRow,"Cancelar",()=>{life.CancelPetGame(DateTime.UtcNow);petPreviewAt=-1;petGameNote="Partida cancelada.";Save();RefreshPetLife();});
            petFlash=PetText(body,"",20);petFlash.Height=26;
            petGameHint=PetText(body,"");
            petScore=PetText(body,"",12);petScore.Margin=new Thickness(0,5,0,0);
            petSummary=PetText(body,"",11);
            petScroll=new ScrollViewer{Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            petScroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=CompactScrollbar;
            petSurface=new Border{CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(1),Child=petScroll};
            petWindow.Content=petSurface;
            petWindow.SizeChanged+=(s,e)=>FitRoomView();
            petWindow.Closing+=(s,e)=>{if(!closing){e.Cancel=true;HidePetLife();}};
            petWindow.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){if(roomArrival!=null || life.PetProgress.Sequence!=null)CancelRoomActivity();else if(worldDraft!=null)LeaveWorldEditor(false);else if(worldPage!=WorldPage.Habitacion || careOpen || foodMenuOpen){careOpen=foodMenuOpen=false;OpenWorldPage(WorldPage.Habitacion);}else HidePetLife();e.Handled=true;}};
        }
        void StylePetLife()
        {
            if(petSurface==null)return;
            petSurface.Background=LightTheme?ColorOf("#F1E8D6"):ColorOf("#222D27");
            petSurface.BorderBrush=LightTheme?ColorOf("#947557"):ColorOf("#9C8061");
            petWindow.Foreground=LightTheme?ColorOf("#3E4A41"):ColorOf("#E7D5AE");
            roomRobot.StyleVariant=settings.Appearance;
            foreach(var meter in petBars){meter.Foreground=LightTheme?ColorOf("#526959"):ColorOf("#C1AA7B");meter.Background=LightTheme?ColorOf("#D8CCB6"):ColorOf("#42483B");}
        }
        void DoPetAction(PetActivity action,Expression expression)
        {
            var zone=action==PetActivity.Cariño?roomDestination:life.ActivityZone(action);
            ApproachRoom(zone,RoomActivity(action),()=>{
                if(life.PetAction(action,DateTime.UtcNow)){
                    if(action==PetActivity.Cariño)life.Cue(expression,2.4,4);
                    ReactPet(expression);
                }else RoomFeedback("Esta actividad no está disponible.");
            });
        }
        void ReactPet(Expression expression)
        {
            if(!ProactiveBusy && (settings.Mode==Mode.Libre || settings.Mode==Mode.Interactivo))life.Cue(expression,2.4,4);
            Save();RefreshPetLife();
        }
        MouthPose? PetBite()
        {
            if(!life.PetRunning)return null;
            double age=clock.Elapsed.TotalSeconds-petBiteAt;
            if(age>=1.75 || settings.Experience.ReduceMotion || ProactiveBusy ||
                compactWindow!=null && compactWindow.IsVisible ||
                settings.Mode!=Mode.Libre && settings.Mode!=Mode.Interactivo)return null;
            return new MouthPose(.84,.10+.16*(.5+.5*Math.Cos(age*15)),.44);
        }
        void BeginPetGame()
        {
            if(worldDraftDirty){RoomFeedback("Guarda o cancela la edición.");return;}
            if(worldPage!=WorldPage.Habitacion)OpenWorldPage(WorldPage.Habitacion);
            if(life.PetProgress.Sequence!=null){RefreshPetLife();return;}
            foodMenuOpen=false;
            ApproachRoom(RoomZone.Game,"Memoria visual",()=>{
                if(!life.StartPetGame(petGameRandom,DateTime.UtcNow))return;
                ReplayPetSequence();ReactPet(Expression.Entusiasmo);
            });
        }
        void ReplayPetSequence()
        {
            if(!life.PetRunning || life.PetProgress.Sequence==null)return;
            petPreviewAt=clock.Elapsed.TotalSeconds;petPreviewFrame=-2;petGameNote=null;RefreshPetLife();
        }
        void ChoosePetSymbol(int symbol)
        {
            if(petPreviewAt>=0)return;
            int result=life.PlayPetSymbol(symbol,DateTime.UtcNow);
            if(result==0)return;
            if(result<0){ReplayPetSequence();petGameNote="Puedes volver a mirar la secuencia.";}
            if(result==2)petGameNote="Secuencia completa. Ganaste diversión y experiencia virtual.";
            ReactPet(result==2?Expression.Alegría:result>0?Expression.Curiosidad:Expression.Neutral);
        }
        void TickPetPresentation(double now)
        {
            if(!PetPanelVisible || !life.PetRunning || petPreviewAt<0)return;
            var p=life.PetProgress;
            if(p.Sequence==null){petPreviewAt=-1;return;}
            var elapsed=Math.Max(0,now-petPreviewAt);
            int frame=(int)(elapsed/.9);
            if(frame>=p.Sequence.Length)
            {
                petPreviewAt=-1;petGameNote=null;RefreshPetLife();
                if(petWindow.IsActive)petSymbols[0].Focus();
                return;
            }
            int shown=elapsed-frame*.9<.65?frame:-1;
            if(shown==petPreviewFrame)return;
            petPreviewFrame=shown;
            petFlash.Text=shown<0?"":(shown+1)+"  "+PetSymbols[p.Sequence[shown]]+"  "+PetSymbolNames[p.Sequence[shown]];
        }
        void RefreshPetLife()
        {
            if(!PetPanelVisible || life.PetProgress==null)return;
            var p=life.PetProgress;
            UpdateWorldDesign();
            worldQuickControls.Visibility=worldPage==WorldPage.Habitacion && (careOpen || foodMenuOpen || p.Sequence!=null)?Visibility.Visible:Visibility.Collapsed;
            var profile=life.Profile.Traits;
            string trait=profile.Curious>=profile.Social && profile.Curious>=profile.Calm?"curiosa":profile.Social>=profile.Calm?"sociable":"serena";
            petSummary.Text=(settings.Memory.Mood>=.68?"Buen ánimo":"En calma")+" · Personalidad "+trait+
                " · Edad digital "+life.Profile.AgeDays(DateTime.UtcNow)+" d · Nivel "+BaliLifeEngine.PetLevel(p)+" · "+p.Experience+" XP";
            roomCancel.Visibility=roomArrival!=null || p.Sequence!=null || p.Activity!=PetActivity.Tranquilo?Visibility.Visible:Visibility.Collapsed;
            petActivity.Text=roomNotice??(p.Paused?"Evolución en pausa":p.Sequence!=null?"Memoria visual":RoomActivity(p.Activity));
            var values=new[]{p.Food,p.Energy,p.Fun,p.Rest,life.PetCuriosity};
            for(int i=0;i<values.Length;i++){petBars[i].Value=values[i];petValues[i].Text=Automation.GetName(petBars[i])+"  "+values[i].ToString("0");}
            bool active=life.PetRunning, playing=p.Sequence!=null;
            petFoodRow.IsEnabled=petActionRow.IsEnabled=active && !playing;petStartGame.IsEnabled=active && !playing;
            petFoodRow.Visibility=foodMenuOpen && active && !playing?Visibility.Visible:Visibility.Collapsed;
            roomRecharge.Visibility=petFoodRow.Visibility;
            petGameRow.Visibility=playing?Visibility.Visible:Visibility.Collapsed;
            foreach(var symbol in petSymbols)symbol.IsEnabled=active && petPreviewAt<0;
            petReplayGame.IsEnabled=active;
            petFlash.Visibility=playing?Visibility.Visible:Visibility.Collapsed;
            if(petPreviewAt<0)petFlash.Text="";
            petGameHint.Text=petGameNote??(!playing?"Memoriza una secuencia de símbolos para jugar.":p.Paused?"La partida sigue guardada.":
                petPreviewAt>=0?"Observa la secuencia.":"Repite desde el símbolo "+(p.GameIndex+1)+" de "+p.Sequence.Length+".");
            petGameHint.Visibility=playing || petGameNote!=null?Visibility.Visible:Visibility.Collapsed;
            petScore.Text=p.Contacts+(p.Contacts==1?" interacción":" interacciones")+" · "+
                p.GamesWon+(p.GamesWon==1?" partida completa":" partidas completas")+" · Mejor secuencia "+p.BestSequence;
            petScore.Visibility=playing || petGameNote!=null?Visibility.Visible:Visibility.Collapsed;
            int height=worldPage==WorldPage.Personalizacion?768:worldPage!=WorldPage.Habitacion?690:
                playing?700:careOpen || foodMenuOpen?650:468;
            if(petPanelHeight!=height)
            {
                petPanelHeight=height;petWindow.Height=height;
                PlaceFloatingSurface(petWindow,PetPanelWidth,height,ref petPanelBounds,true);
            }
        }
    }
}
