using System;
using System.Linq;
using System.Runtime.Serialization;

namespace BaliDesktop
{
    public enum PetActivity { Tranquilo, Comer, Dormir, Despertar, Jugar, Explorar, Cariño }
    [DataContract] public sealed class VirtualPetProgress
    {
        [DataMember] public bool Enabled, Paused;
        [DataMember] public double Food=75, Energy=75, Fun=65, Rest=72;
        [DataMember] public int Experience, Contacts, GamesWon, BestSequence, GameIndex;
        [DataMember] public double FrozenSeconds, FrozenCuriosity;
        [DataMember] public int[] Sequence;
        [DataMember] public PetActivity Activity;
        [DataMember] public DateTime Updated, ActivityUntil;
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
            if(PetProgress==null)settings.VirtualPet=new VirtualPetProgress{Energy=Meter(55+30*settings.Memory.Energy)};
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
                if(utc>=p.ActivityUntil && p.Rest>=76)p.Activity=PetActivity.Despertar;
                return true;
            }
            p.Energy=Math.Max(22,p.Energy-.3*minutes);
            p.Rest=Math.Max(22,p.Rest-.45*minutes);
            if(utc<p.ActivityUntil)return true;
            if(p.Rest<42 || p.Energy<41 || occupied && p.Rest<70)
            {p.Activity=PetActivity.Dormir;p.ActivityUntil=utc.AddMinutes(2);}
            else if(!occupied && (p.Fun<58 || PetCuriosity>57 && Profile.Traits.Explore>=.50))
            {p.Activity=p.Fun<58?PetActivity.Jugar:PetActivity.Explorar;p.Fun=Meter(p.Fun+4);p.ActivityUntil=utc.AddMinutes(3);}
            else
            {p.Activity=PetActivity.Tranquilo;p.Energy=Meter(p.Energy+.6*minutes);}
            return true;
        }
        internal bool FeedPet(VirtualFood food,DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence!=null || !Foods.Contains(food))return false;
            var p=PetProgress;
            p.Food=Meter(p.Food+food.Food);p.Energy=Meter(p.Energy+food.Energy);p.Fun=Meter(p.Fun+food.Fun);
            PetContact(PetActivity.Comer,2,utc,TimeSpan.FromSeconds(6));return true;
        }
        internal bool PetAction(PetActivity action,DateTime utc)
        {
            if(!PetRunning || PetProgress.Sequence!=null)return false;
            var p=PetProgress;
            switch(action)
            {
                case PetActivity.Dormir: PetContact(action,1,utc,TimeSpan.FromMinutes(2));return true;
                case PetActivity.Despertar: PetContact(action,1,utc,TimeSpan.FromSeconds(8));return true;
                case PetActivity.Cariño: p.Fun=Meter(p.Fun+7);PetContact(action,2,utc,TimeSpan.FromSeconds(6));return true;
                default:return false;
            }
        }
        void PetContact(PetActivity activity,int xp,DateTime utc,TimeSpan length)
        {
            var p=PetProgress;
            p.Contacts=Math.Min(1000000,p.Contacts+1);p.Experience=Math.Min(1000000,p.Experience+xp);
            p.Activity=activity;p.ActivityUntil=utc.Add(length);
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
            p.BestSequence=Math.Max(p.BestSequence,length);p.GamesWon=Math.Min(1000000,p.GamesWon+1);
            p.Fun=Meter(p.Fun+12);p.Experience=Math.Min(1000000,p.Experience+length*2);
            CancelPetGame(utc);
            return 2;
        }
        internal void CancelPetGame(DateTime utc)
        {
            if(PetProgress==null || PetProgress.Sequence==null)return;
            PetProgress.Sequence=null;PetProgress.GameIndex=0;
            if(PetProgress.Activity==PetActivity.Jugar){PetProgress.Activity=PetActivity.Tranquilo;PetProgress.ActivityUntil=utc;}
        }
        internal void ValidatePet()
        {
            var p=PetProgress;if(p==null)return;
            p.Food=SafeMeter(p.Food);p.Energy=SafeMeter(p.Energy);p.Fun=SafeMeter(p.Fun);p.Rest=SafeMeter(p.Rest);
            p.Experience=Math.Max(0,Math.Min(1000000,p.Experience));p.Contacts=Math.Max(0,Math.Min(1000000,p.Contacts));
            p.BestSequence=Math.Max(0,Math.Min(8,p.BestSequence));p.GamesWon=Math.Max(0,Math.Min(1000000,p.GamesWon));
            p.FrozenSeconds=Double.IsNaN(p.FrozenSeconds)?0:Math.Max(0,Math.Min(180,p.FrozenSeconds));
            p.FrozenCuriosity=SafeMeter(p.FrozenCuriosity);
            if(!Enum.IsDefined(typeof(PetActivity),p.Activity))p.Activity=PetActivity.Tranquilo;
            if(p.Updated>DateTime.UtcNow)p.Updated=DateTime.UtcNow;
            if(p.Sequence!=null && (p.Sequence.Length<3 || p.Sequence.Length>8 || p.Sequence.Any(s=>s<0 || s>3) ||
                p.GameIndex<0 || p.GameIndex>=p.Sequence.Length))CancelPetGame(DateTime.UtcNow);
        }
        static double SafeMeter(double value){return Double.IsNaN(value)?70:Meter(value);}
    }
}
