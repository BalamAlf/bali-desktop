using System;
using System.Linq;
using System.Runtime.Serialization;

namespace BaliDesktop
{
    public enum PetActivity { Tranquilo, Comer, Dormir, Despertar, Jugar, Explorar, Cariño, Recargar, Computadora, ObservarVentana, Leer, Dibujar, EscucharMusica, Pelota, CuidarPlanta, Ordenar }
    public enum RoomZone { Unknown, Center, Bed, Desk, Station, Game, Window, Explore, Garden, Shelf }
    [DataContract] public sealed class VirtualPetProgress
    {
        [DataMember] public bool Enabled, Paused;
        [DataMember] public double Food=75, Energy=75, Fun=65, Rest=72;
        [DataMember] public int Experience, Contacts, GamesWon, BestSequence, GameIndex;
        [DataMember] public double FrozenSeconds, FrozenCuriosity;
        [DataMember] public int[] Sequence;
        [DataMember] public PetActivity Activity;
        [DataMember] public RoomZone Zone;
        [DataMember] public DateTime Updated, ActivityUntil;
        [DataMember(EmitDefaultValue=false)] public PetWorld World;
    }

    sealed class VirtualFood
    {
        public readonly string Name, Icon;
        public readonly int Food,Energy,Fun;
        public VirtualFood(string name,string icon,int food,int energy,int fun)
        {Name=name;Icon=icon;Food=food;Energy=energy;Fun=fun;}
    }

    public sealed partial class BaliLifeEngine
    {
        internal static readonly VirtualFood[] Foods={
            new VirtualFood("Manzana","M10,6 C2,3 1,11 5,16 Q7,19 10,16 Q13,19 15,16 C19,11 18,3 10,6 M10,6 Q10,2 14,2",19,4,2),
            new VirtualFood("Galleta","M10,2 A8,8 0 1 1 9.9,2 M7,7 h1 M12,9 h1 M7,13 h1",10,2,11),
            new VirtualFood("Batería energética","M3,5 H15 V15 H3 Z M15,8 H17 V12 H15 M9,7 L7,11 H11 L9,14",4,22,2),
            new VirtualFood("Pastel","M3,10 H17 V16 H3 Z M3,12 Q6,9 10,12 Q14,15 17,12 M10,10 V6 M10,3 V4",15,4,15),
            new VirtualFood("Bebida virtual","M5,6 H15 L13,17 H7 Z M10,6 L13,2 H16 M6,10 H14",8,11,4)
        };
        internal VirtualPetProgress PetProgress {get{return settings.VirtualPet;}}
        internal bool PetRunning {get{return PetProgress!=null && PetProgress.Enabled && !PetProgress.Paused;}}
        internal double PetCuriosity {get{return PetRunning?CurrentPetCuriosity:PetProgress==null?0:PetProgress.FrozenCuriosity;}}
        double CurrentPetCuriosity {get{return Math.Round(100*Limit(.55*settings.Memory.Curiosity+.30*Profile.Traits.Curious+
            .15*Math.Min(1,(PetProgress==null?0:PetProgress.Experience)/120d)));}}
        internal static int PetLevel(VirtualPetProgress p){return 1+p.Experience/40;}
        static double Meter(double value){return Math.Max(0,Math.Min(100,value));}

        internal void SetPetEnabled(bool enabled,DateTime utc)
        {
            if(PetProgress==null && !enabled)return;
            if(PetProgress==null)settings.VirtualPet=new VirtualPetProgress{Energy=Meter(55+30*settings.Memory.Energy),Zone=RoomZone.Center};
            bool running=PetRunning;
            PetProgress.Enabled=enabled;
            FreezePetClock(running,utc);
        }
        internal void SetPetPaused(bool paused,DateTime utc)
        {
            if(PetProgress==null || !PetProgress.Enabled)return;
            bool running=PetRunning;
            PetProgress.Paused=paused;
            FreezePetClock(running,utc);
        }
        void FreezePetClock(bool running,DateTime utc)
        {
            if(running==PetRunning)return;
            var p=PetProgress;
            if(running)
            {
                p.FrozenSeconds=Math.Max(0,Math.Min(180,(p.ActivityUntil-utc).TotalSeconds));
                p.FrozenCuriosity=CurrentPetCuriosity;
            }
            else p.ActivityUntil=utc.AddSeconds(p.FrozenSeconds);
            p.Updated=utc;
        }
        internal void RestorePet(DateTime utc)
        {
            if(!PetRunning)return;
            var p=PetProgress;
            double minutes=p.Updated==default(DateTime)?0:Math.Min(15,Math.Max(0,(utc-p.Updated).TotalMinutes));
            if(p.Activity==PetActivity.Dormir)
            {p.Energy=Meter(p.Energy+minutes*.8);p.Rest=Meter(p.Rest+minutes);}
            p.Updated=utc;
        }
        internal bool TickPet(DateTime utc,bool occupied)
        {
            if(!PetRunning)return false;
            var p=PetProgress;
            if(utc<p.Updated){p.Updated=utc;return false;}
            if((utc-p.Updated).TotalSeconds<20)return false;
            double minutes=Math.Min(1,(utc-p.Updated).TotalMinutes);
            p.Updated=utc;
            if(p.Sequence!=null)return true;
            p.Food=Math.Max(18,p.Food-.35*minutes);
            p.Fun=Math.Max(20,p.Fun-.25*minutes);
            if(p.Activity==PetActivity.Dormir)
            {
                p.Rest=Meter(p.Rest+2.8*minutes);p.Energy=Meter(p.Energy+2.1*minutes);
                if(utc>=p.ActivityUntil && p.Rest>=76){CompleteWorldActivity(p.Activity,utc);MoveWithinRoom(PetActivity.Despertar,utc.AddSeconds(20));}
                return true;
            }
            p.Energy=Math.Max(22,p.Energy-.3*minutes);
            p.Rest=Math.Max(22,p.Rest-.45*minutes);
            if(p.Activity==PetActivity.Recargar && utc<p.ActivityUntil)
                p.Energy=Meter(p.Energy+4*minutes);
            if(utc<p.ActivityUntil)return true;
            CompleteWorldActivity(p.Activity,utc);
            if(p.Activity!=PetActivity.Tranquilo && p.Food>=55 && p.Energy>=56 && p.Rest>=64)
            {
                p.Activity=PetActivity.Tranquilo;
                p.ActivityUntil=utc.AddSeconds(24+24*Profile.Traits.Calm);
                return true;
            }
            var activity=ChooseRoomActivity(utc.ToLocalTime().Hour,occupied);
            double dwell=activity==PetActivity.Dormir?120:activity==PetActivity.Recargar?90:
                activity==PetActivity.Tranquilo?45:65+70*Profile.Traits.Calm+(utc.Minute%3)*13;
            MoveWithinRoom(activity,utc.AddSeconds(dwell));
            World.Autonomous=true;
            switch(activity)
            {
                case PetActivity.Comer:p.Food=Meter(p.Food+10);break;
                case PetActivity.Jugar:p.Fun=Meter(p.Fun+4);break;
                case PetActivity.Computadora:p.Fun=Meter(p.Fun+2);break;
                case PetActivity.Tranquilo:p.Energy=Meter(p.Energy+.6*minutes);break;
            }
            return true;
        }
        internal PetActivity ChooseRoomActivity(int hour,bool occupied)
        {
            var p=PetProgress;
            var traits=Profile.Traits;
            bool night=LivingRoomArt.AtHour(hour)==RoomLight.Night;
            if(p.Rest<42 || occupied && p.Rest<70 || night && p.Rest<61)return PetActivity.Dormir;
            if(p.Food<52)return PetActivity.Comer;
            if(p.Energy<52)return PetActivity.Recargar;
            if(occupied)return PetActivity.Tranquilo;
            if(p.Fun<58)return PetActivity.Jugar;
            double curiosity=PetCuriosity/100;
            var choices=new[]{
                Tuple.Create(PetActivity.Computadora,.30+curiosity*.29+traits.Active*.24+(night?.02:.09)),
                Tuple.Create(PetActivity.ObservarVentana,.28+curiosity*.28+traits.Calm*.22+(hour<12?.14:night?.06:.10)),
                Tuple.Create(PetActivity.Explorar,.31+curiosity*.30+traits.Explore*.26),
                Tuple.Create(PetActivity.Tranquilo,.45+(1-p.Rest/100)*.37+(night?.06:0)),
                Tuple.Create(PetActivity.Leer,.39+traits.Calm*.23+(night?.07:.04)+curiosity*.16),
                Tuple.Create(PetActivity.Dibujar,.37+traits.Curious*.20+curiosity*.20+(hour>=12 && hour<19?.08:0)),
                Tuple.Create(PetActivity.EscucharMusica,.38+traits.Social*.23+(night?.13:0)+curiosity*.14),
                Tuple.Create(PetActivity.Pelota,.37+traits.Active*.24+(1-p.Fun/100)*.34),
                Tuple.Create(PetActivity.CuidarPlanta,.39+traits.Calm*.20+(hour<12?.15:0)+curiosity*.10),
                Tuple.Create(PetActivity.Ordenar,.39+traits.Explore*.19+curiosity*.19)
            };
            return choices.Where(x=>x.Item1!=PetActivity.CuidarPlanta || World.Design.At(RoomSlot.Plantas)!=2)
                .OrderByDescending(x=>x.Item2+Math.Min(12,Interest(x.Item1))*.006-
                    (p.Zone==ActivityZone(x.Item1) && x.Item1!=PetActivity.Tranquilo?.12:0)).First().Item1;
        }
        internal RoomZone ActivityZone(PetActivity activity)
        {
            if(activity==PetActivity.CuidarPlanta && World.Design.At(RoomSlot.Plantas)==1)return RoomZone.Shelf;
            return ZoneFor(activity);
        }
        static RoomZone ZoneFor(PetActivity activity)
        {
            switch(activity)
            {
                case PetActivity.Dormir:case PetActivity.Despertar:return RoomZone.Bed;
                case PetActivity.Comer:case PetActivity.Recargar:return RoomZone.Station;
                case PetActivity.Dibujar:case PetActivity.Computadora:return RoomZone.Desk;
                case PetActivity.Leer:case PetActivity.EscucharMusica:return RoomZone.Bed;
                case PetActivity.Pelota:return RoomZone.Game;
                case PetActivity.CuidarPlanta:return RoomZone.Garden;
                case PetActivity.Ordenar:return RoomZone.Shelf;
                case PetActivity.ObservarVentana:return RoomZone.Window;
                case PetActivity.Jugar:return RoomZone.Game;
                case PetActivity.Explorar:return RoomZone.Explore;
                default:return RoomZone.Center;
            }
        }
        void MoveWithinRoom(PetActivity activity,DateTime until)
        {
            var p=PetProgress;
            if(p.World!=null)p.World.Autonomous=false;
            p.Activity=activity;p.ActivityUntil=until;
            if(activity!=PetActivity.Cariño)p.Zone=ActivityZone(activity);
        }
        internal bool FeedPet(VirtualFood food,DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence!=null || !Foods.Contains(food))return false;
            var p=PetProgress;
            var item=FoodItem(food);
            if(StockFor(item)==0)World.Stock[item.Id]=3;
            World.Stock[item.Id]--;
            p.Food=Meter(p.Food+food.Food);p.Energy=Meter(p.Energy+food.Energy);p.Fun=Meter(p.Fun+food.Fun);
            PetContact(PetActivity.Comer,2,utc,TimeSpan.FromSeconds(6));return true;
        }
        internal bool PetAction(PetActivity action,DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence!=null)return false;
            var p=PetProgress;
            switch(action)
            {
                case PetActivity.Recargar: PetContact(action,0,utc,TimeSpan.FromSeconds(90));return true;
                case PetActivity.Dormir: PetContact(action,1,utc,TimeSpan.FromMinutes(2));return true;
                case PetActivity.Despertar: PetContact(action,1,utc,TimeSpan.FromSeconds(8));return true;
                case PetActivity.Cariño: p.Fun=Meter(p.Fun+7);PetContact(action,2,utc,TimeSpan.FromSeconds(6));return true;
                case PetActivity.Computadora: p.Fun=Meter(p.Fun+3);PetContact(action,2,utc,TimeSpan.FromMinutes(2));return true;
                case PetActivity.ObservarVentana: PetContact(action,1,utc,TimeSpan.FromMinutes(1));return true;
                case PetActivity.Leer:case PetActivity.Dibujar:case PetActivity.EscucharMusica:case PetActivity.Pelota:
                case PetActivity.CuidarPlanta:case PetActivity.Ordenar:
                    if(action==PetActivity.CuidarPlanta && World.Design.At(RoomSlot.Plantas)==2)return false;
                    PetContact(action,2,utc,TimeSpan.FromSeconds(40));return true;
                default:return false;
            }
        }
        internal bool StopRoomActivity(DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence!=null)return false;
            var progress=PetProgress;
            World.Autonomous=false;
            progress.Activity=PetActivity.Tranquilo;
            progress.ActivityUntil=utc.AddSeconds(20);
            return true;
        }
        void PetContact(PetActivity activity,int xp,DateTime utc,TimeSpan length)
        {
            var p=PetProgress;
            p.Contacts=Math.Min(1000000,p.Contacts+1);if(xp>0)AwardWorld(xp,utc);
            MoveWithinRoom(activity,utc.Add(length));
        }
        internal bool StartPetGame(Random rng,DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence!=null)return false;
            var p=PetProgress;
            p.Sequence=Enumerable.Range(0,Math.Min(8,3+p.GamesWon/2)).Select(_=>rng.Next(4)).ToArray();
            p.GameIndex=0;PetContact(PetActivity.Jugar,0,utc,TimeSpan.FromSeconds(8));return true;
        }
        internal int PlayPetSymbol(int symbol,DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence==null || symbol<0 || symbol>3)return 0;
            var p=PetProgress;
            if(p.Sequence[p.GameIndex]!=symbol){p.GameIndex=0;return -1;}
            if(++p.GameIndex<p.Sequence.Length)return 1;
            int length=p.Sequence.Length;
            if(length>p.BestSequence)NoteWorld(utc,"Mejoró su récord de memoria visual: "+length+" símbolos.");
            p.BestSequence=Math.Max(p.BestSequence,length);p.GamesWon=Math.Min(1000000,p.GamesWon+1);
            p.Fun=Meter(p.Fun+12);AwardWorld(length*2,utc);LearnHobby(PetActivity.Pelota,utc);
            CancelPetGame(utc);
            return 2;
        }
        internal void CancelPetGame(DateTime utc)
        {
            if(PetProgress==null || PetProgress.Sequence==null)return;
            PetProgress.Sequence=null;PetProgress.GameIndex=0;
            if(PetProgress.Activity==PetActivity.Jugar)MoveWithinRoom(PetActivity.Tranquilo,utc);
        }
        internal void ValidatePet()
        {
            var p=PetProgress;if(p==null)return;
            p.Food=SafeMeter(p.Food);p.Energy=SafeMeter(p.Energy);p.Fun=SafeMeter(p.Fun);p.Rest=SafeMeter(p.Rest);
            p.Experience=Math.Max(0,Math.Min(1000000,p.Experience));p.Contacts=Math.Max(0,Math.Min(1000000,p.Contacts));
            p.BestSequence=Math.Max(0,Math.Min(8,p.BestSequence));p.GamesWon=Math.Max(0,Math.Min(1000000,p.GamesWon));
            ValidateWorld();
            p.FrozenSeconds=Double.IsNaN(p.FrozenSeconds)?0:Math.Max(0,Math.Min(180,p.FrozenSeconds));
            p.FrozenCuriosity=SafeMeter(p.FrozenCuriosity);
            if(!Enum.IsDefined(typeof(PetActivity),p.Activity))p.Activity=PetActivity.Tranquilo;
            if(p.Zone==RoomZone.Unknown || !Enum.IsDefined(typeof(RoomZone),p.Zone))p.Zone=ActivityZone(p.Activity);
            if(p.Updated>DateTime.UtcNow)p.Updated=DateTime.UtcNow;
            if(p.Sequence!=null && (p.Sequence.Length<3 || p.Sequence.Length>8 || p.Sequence.Any(s=>s<0 || s>3) ||
                p.GameIndex<0 || p.GameIndex>=p.Sequence.Length))CancelPetGame(DateTime.UtcNow);
        }
        static double SafeMeter(double value){return Double.IsNaN(value)?70:Meter(value);}
    }
}
