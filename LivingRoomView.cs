using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Automation=System.Windows.Automation.AutomationProperties;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        LivingRoomArt roomArt;
        Face roomFace;
        Button roomPet;
        Canvas roomCanvas;
        TextBlock roomPeriod;
        RoomZone roomDestination;
        RoomLight roomLight,roomPreviousLight;
        double roomLightAt=-1,roomTravelAt=-1,nextRoomClock;
        Point roomFrom,roomPosition,roomTo;
        bool foodMenuOpen;

        Viewbox CreateLivingRoom()
        {
            roomCanvas=new Canvas{Width=LivingRoomArt.SceneWidth,Height=LivingRoomArt.SceneHeight,ClipToBounds=true};
            roomArt=new LivingRoomArt{Width=LivingRoomArt.SceneWidth,Height=LivingRoomArt.SceneHeight,IsHitTestVisible=false};
            roomCanvas.Children.Add(roomArt);
            RoomSpot("Cama · descansar",106,172,140,78,()=>DoPetAction(PetActivity.Dormir,Expression.Sueño));
            RoomSpot("Computadora virtual",365,123,124,74,()=>DoPetAction(PetActivity.Computadora,Expression.Curiosidad));
            RoomSpot("Estación de alimentación y recarga",337,236,76,60,OpenRoomFood);
            RoomSpot("Zona de juegos · memoria visual",214,253,111,61,BeginPetGame);
            RoomSpot("Ventana · observar",111,69,123,100,()=>DoPetAction(PetActivity.ObservarVentana,Expression.Curiosidad));
            roomFace=new Face(expressions,settings.Appearance){Width=82,Height=82,Options=settings.Experience};
            roomPet=RoomSpot("Bali · acariciar",0,0,82,82,()=>DoPetAction(PetActivity.Cariño,Expression.Alegría));
            roomPet.Content=roomFace;
            return new Viewbox{Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,7),Child=roomCanvas};
        }

        Button RoomSpot(string label,double x,double y,double width,double height,Action action)
        {
            var button=new Button{Width=width,Height=height,Background=Brushes.Transparent,ToolTip=label,
                Template=FloatingButtonTemplate,Cursor=System.Windows.Input.Cursors.Hand};
            Automation.SetName(button,label);
            button.Click+=(s,e)=>action();
            Canvas.SetLeft(button,x);Canvas.SetTop(button,y);roomCanvas.Children.Add(button);
            return button;
        }

        void OpenRoomFood()
        {
            if(!life.PetRunning || life.PetProgress.Sequence!=null)return;
            foodMenuOpen=!foodMenuOpen;RefreshPetLife();
        }

        static Point RoomAnchor(RoomZone zone)
        {
            switch(zone)
            {
                case RoomZone.Bed:return LivingRoomArt.Floor(.31,.77,25);
                case RoomZone.Desk:return LivingRoomArt.Floor(.56,.37,5);
                case RoomZone.Station:return LivingRoomArt.Floor(.76,.61);
                case RoomZone.Game:return LivingRoomArt.Floor(.58,.75);
                case RoomZone.Window:return LivingRoomArt.Floor(.16,.39);
                case RoomZone.Explore:return LivingRoomArt.Floor(.82,.81);
                default:return LivingRoomArt.Floor(.42,.43);
            }
        }

        void ShowRoomState(double now)
        {
            roomDestination=life.PetProgress.Zone;
            roomTravelAt=-1;
            MoveRoomActor(RoomAnchor(roomDestination));
            SetRoomLighting(LivingRoomArt.AtHour(DateTime.Now.Hour),now,true);
            nextRoomClock=now+15;
        }

        void MoveRoomActor(Point position)
        {
            roomPosition=position;
            Canvas.SetLeft(roomPet,position.X-roomPet.Width/2);
            Canvas.SetTop(roomPet,position.Y-roomPet.Height+13);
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
            if(now>=nextRoomClock)
            {
                nextRoomClock=now+15;
                SetRoomLighting(LivingRoomArt.AtHour(DateTime.Now.Hour),now);
            }
            if(roomLightAt>=0)
            {
                double progress=Math.Min(1,(now-roomLightAt)/3);
                roomArt.Illuminate(roomPreviousLight,roomLight,EaseRoom(progress));
                if(progress>=1)roomLightAt=-1;
            }
            var target=life.PetProgress.Zone;
            if(target!=roomDestination)
            {
                roomDestination=target;roomFrom=roomPosition;roomTo=RoomAnchor(target);
                roomTravelAt=now;
            }
            if(roomTravelAt>=0)
            {
                double progress=settings.Experience.ReduceMotion?1:Math.Min(1,(now-roomTravelAt)/1.45);
                var via=new Point(310,216);
                MoveRoomActor(progress<.52?MixRoom(roomFrom,via,EaseRoom(progress/.52)):
                    MixRoom(via,roomTo,EaseRoom((progress-.52)/.48)));
                if(progress>=1)roomTravelAt=-1;
            }
            roomFace.SpeechMouth=face.SpeechMouth;
            roomFace.InvalidateVisual();
        }

        static double EaseRoom(double t){return t*t*(3-2*t);}
        static Point MixRoom(Point a,Point b,double t){return a+(b-a)*t;}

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
                default:return "Descansando en la sala";
            }
        }
    }
}
