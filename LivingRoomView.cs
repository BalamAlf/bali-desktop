using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Automation=System.Windows.Automation.AutomationProperties;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        LivingRoomArt roomArt;
        Face roomFace;
        RoomRobot roomRobot;
        Rectangle terminalCursor;
        Ellipse roomShadow;
        Button roomPet,roomGarden,roomShelfPlants;
        Canvas roomCanvas;
        TextBlock roomPeriod;
        RoomZone roomDestination;
        RoomLight roomLight,roomPreviousLight;
        double roomLightAt=-1,roomTravelAt=-1,nextRoomClock,nextRoomFrame,roomPoseAt,roomHeading;
        Point roomFrom,roomPosition,roomTo;
        RoomRoute roomRoute;
        RoomStance roomStance;
        bool foodMenuOpen;

        Viewbox CreateLivingRoom()
        {
            roomCanvas=new Canvas{Width=LivingRoomArt.SceneWidth,Height=LivingRoomArt.SceneHeight,ClipToBounds=true};
            roomArt=new LivingRoomArt{Width=LivingRoomArt.SceneWidth,Height=LivingRoomArt.SceneHeight,IsHitTestVisible=false};
            roomArt.Study=roomStudy;roomCanvas.Children.Add(roomArt);
            var crt=LivingRoomArt.Floor(.54,.249,43);
            terminalCursor=new Rectangle{Width=5,Height=1.6,Fill=Brushes.DarkSlateGray,IsHitTestVisible=false};
            Canvas.SetLeft(terminalCursor,crt.X);Canvas.SetTop(terminalCursor,crt.Y);roomCanvas.Children.Add(terminalCursor);
            RoomSpot("Cama · descansar",()=>DoPetAction(PetActivity.Dormir,Expression.Sueño));
            RoomSpot("Computadora virtual",()=>DoPetAction(PetActivity.Computadora,Expression.Curiosidad));
            RoomSpot("Estación de alimentación y recarga",OpenRoomFood);
            RoomSpot("Zona de juegos · memoria visual",BeginPetGame);
            RoomSpot("Ventana · observar",()=>DoPetAction(PetActivity.ObservarVentana,Expression.Curiosidad));

            RoomSpot("Estantería · ordenar",()=>DoPetAction(PetActivity.Ordenar,Expression.Curiosidad));
            roomGarden=RoomSpot("Plantas · cuidar",()=>DoPetAction(PetActivity.CuidarPlanta,Expression.Curiosidad));
            roomShelfPlants=RoomSpot("Helechos · cuidar",()=>DoPetAction(PetActivity.CuidarPlanta,Expression.Curiosidad));
            var shadowBrush=new RadialGradientBrush(Color.FromArgb(125,5,12,22),Color.FromArgb(0,5,12,22));
            shadowBrush.Freeze();
            roomShadow=new Ellipse{Width=44,Height=13,Fill=shadowBrush,IsHitTestVisible=false};
            roomCanvas.Children.Add(roomShadow);
            roomRobot=new RoomRobot(expressions,settings.Appearance,settings.Experience);
            roomFace=roomRobot.Head;
            roomPet=RoomSpot("Bali · acariciar",()=>DoPetAction(PetActivity.Cariño,Expression.Alegría));
            roomPet.Content=roomRobot;
            var body=Geometry.Parse("M20,20 Q49,4 80,19 L86,50 78,63 87,87 80,94 71,81 66,95 74,121 58,122 53,99 48,99 43,122 28,122 35,95 28,79 22,91 16,87 22,62 17,49Z");
            body=body.Clone();body.Transform=roomRobot.RenderTransform;roomPet.Tag=body;
            terminalCursor.Visibility=roomStudy==RoomStudy.Taller?Visibility.Visible:Visibility.Collapsed;
            return roomViewport=new Viewbox{Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,7),Child=roomCanvas};
        }

        Button RoomSpot(string label,Action action)
        {
            var button=new Button{Width=RoomRobot.BodyWidth,Height=RoomRobot.BodyHeight,Background=null,ToolTip=label,
                FocusVisualStyle=null,Template=silhouetteTemplate,Cursor=System.Windows.Input.Cursors.Hand};
            Automation.SetName(button,label);
            button.Click+=(s,e)=>{
                var edge=button.Template.FindName("rim",button) as Path;
                if(edge!=null && !settings.Experience.ReduceMotion){
                    var flash=new SolidColorBrush(System.Windows.Media.Color.FromArgb(65,255,229,160));edge.Fill=flash;
                    flash.BeginAnimation(Brush.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(180)));
                }
                action();
            };
            var menu=new ContextMenu{Resources=FloatingMenuResources(LightTheme)};var entry=new MenuItem{Header=label};
            entry.Click+=(s,e)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));menu.Items.Add(entry);button.ContextMenu=menu;
            if(roomRobot==null){SetSpotShape(button,RoomPlates.Outline(roomStudy,sceneSpots.Count));sceneSpots.Add(button);}
            roomCanvas.Children.Add(button);
            return button;
        }

        void OpenRoomFood()
        {
            if(!life.PetRunning || life.PetProgress.Sequence!=null)return;
            foodMenuOpen=!foodMenuOpen;RefreshPetLife();
        }

        Point RoomAnchor(RoomZone zone){return RoomPlates.Anchor(roomStudy,zone);}

        void ShowRoomState(double now)
        {
            roomDestination=life.PetProgress.Zone;
            roomTravelAt=-1;
            MoveRoomActor(RoomAnchor(roomDestination));
            roomStance=StanceFor(life.PetProgress.Activity);
            roomPoseAt=now-1;
            PaintRoomRobot(now,0);
            SetRoomLighting(LivingRoomArt.AtHour(DateTime.Now.Hour),now,true);
            nextRoomClock=now+15;
        }

        void MoveRoomActor(Point position)
        {
            roomPosition=position;
            Canvas.SetLeft(roomPet,position.X-roomPet.Width/2);
            Canvas.SetTop(roomPet,position.Y-RoomRobot.FootY);
            Canvas.SetLeft(roomShadow,position.X-roomShadow.Width/2);Canvas.SetTop(roomShadow,position.Y-7);
        }

        void SetRoomLighting(RoomLight next,double now,bool immediate=false)
        {
            if(!immediate && next==roomLight)return;
            roomPreviousLight=immediate?next:roomLight;
            roomLight=next;
            roomLightAt=immediate || settings.Experience.ReduceMotion?-1:now;
            roomArt.Illuminate(roomPreviousLight,roomLight,roomLightAt<0?1:0);
            roomPeriod.Text=roomLight==RoomLight.Night?"Noche":roomLight==RoomLight.Morning?"Mañana":"Tarde";
        }

        void TickLivingRoom(double now)
        {
            if(now<nextRoomFrame)return;
            if(petValidation!=null)measuredRoomUpdates++;
            terminalCursor.Opacity=settings.Experience.ReduceMotion || ((int)(now*1.4)%2)==0?1:0;
            nextRoomFrame=now+(roomLightAt>=0 || roomTravelAt>=0?.045:.085);
            if(now>=nextRoomClock)
            {
                nextRoomClock=now+15;
                if(!decorLight.HasValue)SetRoomLighting(LivingRoomArt.AtHour(DateTime.Now.Hour),now);
            }
            if(roomLightAt>=0)
            {
                double progress=Math.Min(1,(now-roomLightAt)/3);
                roomArt.Illuminate(roomPreviousLight,roomLight,EaseRoom(progress));
                if(progress>=1)roomLightAt=-1;
            }
            var target=life.PetProgress.Zone;
            if(target!=roomDestination && roomTravelAt<0)
            {
                roomRoute=new RoomRoute(roomDestination,target,roomStudy);
                roomFrom=roomPosition;roomTo=RoomAnchor(target);
                roomDestination=target;
                roomTravelAt=now;
            }
            double distance=0;
            if(roomTravelAt>=0)
            {
                double duration=Math.Max(.55,roomRoute.Distance/109);
                double progress=settings.Experience.ReduceMotion?1:Math.Min(1,(now-roomTravelAt)/duration);
                distance=roomRoute.Distance*progress;
                double heading;
                MoveRoomActor(roomRoute.At(distance,out heading));
                roomHeading+=(heading-roomHeading)*.26;
                if(progress>=1){MoveRoomActor(roomTo);roomTravelAt=-1;}
            }
            var stance=roomTravelAt>=0?RoomStance.Walk:StanceFor(life.PetProgress.Activity);
            if(roomStance!=stance){roomStance=stance;roomPoseAt=now;}
            PaintRoomRobot(now,distance);
        }

        void PaintRoomRobot(double now,double distance)
        {
            double progress=settings.Experience.ReduceMotion?1:EaseRoom(Math.Min(1,Math.Max(0,(now-roomPoseAt)/.32)));
            roomShadow.Opacity=roomStance==RoomStance.Sleep?1-progress*.85:1;
            roomFace.SpeechMouth=face.SpeechMouth;
            roomRobot.Animate(roomStance,progress,distance,roomStance==RoomStance.Sit || roomStance==RoomStance.Draw?.85:roomHeading,now,settings.Experience.ReduceMotion);
        }

        static double EaseRoom(double t){return t*t*(3-2*t);}

        static RoomStance StanceFor(PetActivity activity)
        {
            switch(activity)
            {
                case PetActivity.Dormir:return RoomStance.Sleep;
                case PetActivity.Computadora:return RoomStance.Sit;
                case PetActivity.Comer:return RoomStance.Eat;
                case PetActivity.Jugar:return RoomStance.Play;
                case PetActivity.Cariño:return RoomStance.Affection;
                case PetActivity.Recargar:return RoomStance.Charge;
                case PetActivity.Despertar:return RoomStance.Wake;
                case PetActivity.Leer:return RoomStance.Read;
                case PetActivity.Dibujar:return RoomStance.Draw;
                case PetActivity.EscucharMusica:return RoomStance.Listen;
                case PetActivity.Pelota:return RoomStance.Ball;
                case PetActivity.CuidarPlanta:return RoomStance.Water;
                case PetActivity.Ordenar:return RoomStance.Sort;
                default:return RoomStance.Stand;
            }
        }

        static string RoomActivity(PetActivity activity)
        {
            switch(activity)
            {
                case PetActivity.Comer:return "En la estación de alimentación";
                case PetActivity.Dormir:return "Descansando en la cama";
                case PetActivity.Despertar:return "Acaba de despertar";
                case PetActivity.Jugar:return "En la zona de juegos";
                case PetActivity.Explorar:return "Explorando la habitación";
                case PetActivity.Cariño:return "Recibiendo cariño";
                case PetActivity.Recargar:return "Recargando energía virtual";
                case PetActivity.Computadora:return "Usando la computadora virtual";
                case PetActivity.ObservarVentana:return "Mirando por la ventana";
                case PetActivity.Leer:return "Leyendo un libro";
                case PetActivity.Dibujar:return "Dibujando en el escritorio";
                case PetActivity.EscucharMusica:return "Escuchando su radio virtual";
                case PetActivity.Pelota:return "Jugando con su pelota";
                case PetActivity.CuidarPlanta:return "Cuidando las plantas";
                case PetActivity.Ordenar:return "Ordenando el taller";
                default:return "Descansando en la sala";
            }
        }
    }
}
