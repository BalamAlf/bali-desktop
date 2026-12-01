using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace BaliDesktop
{
    enum PetShelf { Alimentos, Juguetes, Accesorios, Muebles, Decoraciones, Coleccionables }
    enum RoomSlot { Cama, Escritorio, Alfombra, Plantas, Luz, Cuadro, Estanteria, Recarga, Ambiente }
    enum GearSlot { Crown, Eyes, Back, Chest, Wrist }

    sealed class WorldItem
    {
        internal readonly string Id, Name, Symbol;
        internal readonly PetShelf Shelf;
        internal readonly int Xp, Variant;
        internal readonly RoomSlot Room;
        internal readonly GearSlot Gear;
        internal readonly PetActivity Activity;
        internal readonly VirtualFood Food;
        internal WorldItem(string id,string name,string symbol,PetShelf shelf,int xp=0,RoomSlot room=0,int variant=0,
            GearSlot gear=0,PetActivity activity=0,VirtualFood food=null)
        {Id=id;Name=name;Symbol=symbol;Shelf=shelf;Xp=xp;Room=room;Variant=variant;Gear=gear;Activity=activity;Food=food;}
    }

    [DataContract] public sealed class PetRoomDesign
    {
        [DataMember] public int Shell, Light, Finish;
        [DataMember] public string[] Gear=new string[5];
        [DataMember] public int[] Room=new int[9];
        internal PetRoomDesign Copy()
        {
            return new PetRoomDesign{Shell=Shell,Light=Light,Finish=Finish,Gear=(string[])Gear.Clone(),Room=(int[])Room.Clone()};
        }
        internal int At(RoomSlot slot){return Room[(int)slot];}
        internal bool Has(GearSlot slot,string item){return Gear[(int)slot]==item;}
    }

    [DataContract] public sealed class PetJournalNote
    {
        [DataMember] public DateTime Utc;
        [DataMember] public string Text;
    }

    [DataContract] public sealed class PetWorld
    {
        [DataMember] public PetRoomDesign Design=new PetRoomDesign();
        [DataMember] public Dictionary<string,int> Stock=new Dictionary<string,int>();
        [DataMember] public Dictionary<PetActivity,int> Interests=new Dictionary<PetActivity,int>();
        [DataMember] public List<PetJournalNote> Journal=new List<PetJournalNote>();
        [DataMember] public bool Autonomous;
        [DataMember] public DateTime LastAutoNote;
    }

    public sealed partial class BaliLifeEngine
    {
        internal static readonly PetActivity[] Hobbies={PetActivity.Leer,PetActivity.Dibujar,PetActivity.EscucharMusica,
            PetActivity.Pelota,PetActivity.CuidarPlanta,PetActivity.Ordenar,PetActivity.Computadora,PetActivity.Explorar,PetActivity.Dormir};
        internal static string Hobby(PetActivity activity)
        {
            switch(activity)
            {
                case PetActivity.Leer:return "Lectura";
                case PetActivity.Dibujar:return "Dibujo";
                case PetActivity.EscucharMusica:return "Música";
                case PetActivity.Pelota:return "Juegos";
                case PetActivity.CuidarPlanta:return "Jardinería";
                case PetActivity.Ordenar:return "Decoración";
                case PetActivity.Computadora:return "Tecnología";
                case PetActivity.Explorar:return "Exploración";
                default:return "Descanso";
            }
        }

        static readonly Lazy<WorldItem[]> Catalog=new Lazy<WorldItem[]>(BuildWorldCatalog);
        internal static WorldItem[] WorldCatalog {get{return Catalog.Value;}}
        static WorldItem[] BuildWorldCatalog()
        {
            var items=new List<WorldItem>();
            string[] ids={"apple","cookie","battery","cake","drink"}, symbols={"●","◉","ϟ","▤","▿"};
            for(int i=0;i<ids.Length;i++)items.Add(new WorldItem(ids[i],Foods[i].Name,symbols[i],PetShelf.Alimentos,food:Foods[i]));
            items.AddRange(new[]{
                new WorldItem("ball","Pelota de goma","●",PetShelf.Juguetes,activity:PetActivity.Pelota),
                new WorldItem("book","Cuaderno de lectura","▤",PetShelf.Juguetes,activity:PetActivity.Leer),
                new WorldItem("pencil","Cuaderno de dibujo","✎",PetShelf.Juguetes,activity:PetActivity.Dibujar),
                new WorldItem("radio","Radio portátil","♫",PetShelf.Juguetes,activity:PetActivity.EscucharMusica),
                new WorldItem("phones","Auriculares","♫",PetShelf.Accesorios,gear:GearSlot.Crown),
                new WorldItem("cap","Gorra de taller","⌒",PetShelf.Accesorios,10,gear:GearSlot.Crown),
                new WorldItem("antenna","Antena de radio","⌁",PetShelf.Accesorios,16,gear:GearSlot.Crown),
                new WorldItem("glasses","Gafas digitales","∞",PetShelf.Accesorios,gear:GearSlot.Eyes),
                new WorldItem("visor","Visor tintado","▰",PetShelf.Accesorios,55,gear:GearSlot.Eyes),
                new WorldItem("pack","Mochila de herramientas","▣",PetShelf.Accesorios,24,gear:GearSlot.Back),
                new WorldItem("badge","Insignia de taller","◆",PetShelf.Accesorios,gear:GearSlot.Chest),
                new WorldItem("bracelet","Pulsera luminosa","◈",PetShelf.Accesorios,30,gear:GearSlot.Wrist),
                new WorldItem("quilt","Colcha verde de lino","▰",PetShelf.Muebles,room:RoomSlot.Cama,variant:1),
                new WorldItem("walnut","Escritorio de nogal","▣",PetShelf.Muebles,room:RoomSlot.Escritorio,variant:1),
                new WorldItem("shelf","Estantería de cerezo","▤",PetShelf.Muebles,28,room:RoomSlot.Estanteria,variant:1),
                new WorldItem("dock","Estación de porcelana","ϟ",PetShelf.Muebles,40,room:RoomSlot.Recarga,variant:1),
                new WorldItem("rug","Alfombra granate","◇",PetShelf.Decoraciones,room:RoomSlot.Alfombra,variant:1),
                new WorldItem("fern","Helechos de repisa","♧",PetShelf.Decoraciones,room:RoomSlot.Plantas,variant:1),
                new WorldItem("lamp","Lámpara verde de taller","☼",PetShelf.Decoraciones,room:RoomSlot.Luz,variant:1),
                new WorldItem("olive","Muros verde oliva","◒",PetShelf.Decoraciones,room:RoomSlot.Ambiente,variant:1),
                new WorldItem("print","Grabado de la órbita","⊙",PetShelf.Coleccionables,65,room:RoomSlot.Cuadro,variant:1)
            });
            return items.ToArray();
        }

        internal PetWorld World
        {
            get
            {
                var p=PetProgress;
                if(p.World==null)
                {
                    p.World=new PetWorld();
                    RefillWorldFood();
                }
                return p.World;
            }
        }
        internal void RefillWorldFood()
        {
            foreach(var item in WorldCatalog.Where(x=>x.Food!=null))
                World.Stock[item.Id]=Math.Max(StockFor(item),3);
        }
        internal int StockFor(WorldItem item)
        {
            int amount;
            return World.Stock.TryGetValue(item.Id,out amount)?amount:0;
        }
        internal bool Owns(WorldItem item){return PetProgress.Experience>=item.Xp;}
        internal bool UseWorldItem(WorldItem item,DateTime utc)
        {
            if(!Owns(item))return false;
            return item.Food!=null?StockFor(item)>0 && FeedPet(item.Food,utc):item.Activity!=0 && PetAction(item.Activity,utc);
        }
        internal bool SaveWorldDesign(PetRoomDesign draft,DateTime utc)
        {
            NormalizeDesign(draft);
            if(SameDesign(World.Design,draft))return false;
            bool roomChanged=!World.Design.Room.SequenceEqual(draft.Room);
            World.Design=draft.Copy();
            NoteWorld(utc,roomChanged?"Decoró su habitación.":"Personalizó su cuerpo virtual.");
            if(roomChanged)LearnHobby(PetActivity.Ordenar,utc);
            return true;
        }
        WorldItem FoodItem(VirtualFood food){return WorldCatalog.First(x=>x.Food==food);}
        static bool SameDesign(PetRoomDesign a,PetRoomDesign b)
        {return a.Shell==b.Shell && a.Light==b.Light && a.Finish==b.Finish && a.Gear.SequenceEqual(b.Gear) && a.Room.SequenceEqual(b.Room);}
        void NormalizeDesign(PetRoomDesign design)
        {
            design.Shell=Math.Max(0,Math.Min(2,design.Shell));
            design.Light=Math.Max(0,Math.Min(2,design.Light));
            design.Finish=Math.Max(0,Math.Min(1,design.Finish));
            if(design.Gear==null || design.Gear.Length!=5)design.Gear=new string[5];
            if(design.Room==null || design.Room.Length!=9)design.Room=new int[9];
            for(int i=0;i<design.Gear.Length;i++)
                if(!WorldCatalog.Any(x=>x.Shelf==PetShelf.Accesorios && (int)x.Gear==i && x.Id==design.Gear[i] && Owns(x)))design.Gear[i]=null;
            for(int i=0;i<design.Room.Length;i++)
            {
                int variant=design.Room[i];
                bool removable=i==(int)RoomSlot.Cuadro || i==(int)RoomSlot.Plantas;
                if(variant!=0 && !(removable && variant==2) &&
                    !WorldCatalog.Any(x=>x.Variant==variant && (int)x.Room==i && Owns(x)))design.Room[i]=0;
            }
        }
        void ValidateWorld()
        {
            var w=PetProgress.World;
            if(w==null)return;
            if(w.Design==null)w.Design=new PetRoomDesign();
            NormalizeDesign(w.Design);
            if(w.Stock==null)w.Stock=new Dictionary<string,int>();
            w.Stock=WorldCatalog.Where(x=>x.Food!=null).ToDictionary(x=>x.Id,x=>Math.Max(0,Math.Min(3,StockFor(x))));
            w.Interests=(w.Interests??new Dictionary<PetActivity,int>()).Where(x=>Hobbies.Contains(x.Key) && x.Value>0)
                .ToDictionary(x=>x.Key,x=>Math.Min(99,x.Value));
            w.Journal=(w.Journal??new List<PetJournalNote>()).Where(x=>x!=null && !String.IsNullOrWhiteSpace(x.Text) && x.Text.Length<=150)
                .Take(24).ToList();
        }
        void NoteWorld(DateTime utc,string message)
        {
            var journal=World.Journal;
            if(journal.Count>0 && journal[0].Text==message && (utc-journal[0].Utc).TotalHours<1)return;
            journal.Insert(0,new PetJournalNote{Utc=utc,Text=message});
            if(journal.Count>24)journal.RemoveAt(24);
        }
        void AwardWorld(int xp,DateTime utc)
        {
            var p=PetProgress;
            int before=p.Experience, level=PetLevel(p);
            p.Experience=Math.Min(1000000,p.Experience+xp);
            foreach(var item in WorldCatalog.Where(x=>x.Xp>before && Owns(x)))NoteWorld(utc,"Desbloqueó "+item.Name+".");
            if(PetLevel(p)>level)NoteWorld(utc,"Alcanzó el nivel "+PetLevel(p)+".");
        }
        void LearnHobby(PetActivity activity,DateTime utc)
        {
            if(!Hobbies.Contains(activity))return;
            int count=Interest(activity);
            World.Interests[activity]=Math.Min(99,count+1);
            if(count==2)NoteWorld(utc,"Descubrió una afición: "+Hobby(activity)+".");
        }
        internal int Interest(PetActivity activity)
        {
            int count;
            return World.Interests.TryGetValue(activity,out count)?count:0;
        }
        void CompleteWorldActivity(PetActivity activity,DateTime utc)
        {
            if(!Hobbies.Contains(activity))return;
            bool autonomous=World.Autonomous;
            World.Autonomous=false;
            LearnHobby(activity,utc);
            if(!autonomous)return;
            AwardWorld(2,utc);
            var p=PetProgress;
            p.Fun=Meter(p.Fun+2);
            if((utc-World.LastAutoNote).TotalMinutes>=30)
            {
                NoteWorld(utc,"Terminó una actividad por iniciativa propia: "+Hobby(activity)+".");
                World.LastAutoNote=utc;
            }
        }
    }
}

