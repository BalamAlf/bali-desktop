using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;

namespace BaliDesktop
{
    [DataContract] sealed class ProactiveOptions
    {
        [DataMember] public bool Enable, Foreground, Greeting=false, Daily, Routines, Reminders, Resume=false, Memory;
        [DataMember] public Dictionary<string,int> Preference=new Dictionary<string,int>();
        [DataMember] public Dictionary<string,string> Shown=new Dictionary<string,string>();
        [DataMember] public Dictionary<string,int> Uses=new Dictionary<string,int>();
        [DataMember] public int Level=-1, Categories=63, Frequency=45, QuietStart=22, QuietEnd=8, DailyLimit=3;
        [DataMember] public bool Speak, HideVisual;
        [DataMember] public List<InitiativeEntry> Journal=new List<InitiativeEntry>();
        [DataMember] public List<string> Muted=new List<string>();
        public void Normalize()
        {
            if(Level<0)
            {
                Level=Enable?1:0;
                Categories=(Daily || Reminders || Resume?1:0)|(Routines?2:0)|(Memory?8:0)|(Greeting?16:0);
                if(!Enable)Categories=63;
            }
            Level=Math.Min(4,Level);Frequency=Math.Max(15,Math.Min(240,Frequency));DailyLimit=Math.Max(1,Math.Min(5,DailyLimit));
            QuietStart=Math.Max(0,Math.Min(23,QuietStart));QuietEnd=Math.Max(0,Math.Min(23,QuietEnd));
            if(Preference==null)Preference=new Dictionary<string,int>();
            if(Shown==null)Shown=new Dictionary<string,string>();
            if(Uses==null)Uses=new Dictionary<string,int>();
            Journal=(Journal??new List<InitiativeEntry>()).Where(e=>e!=null && e.Key!=null).Skip(Math.Max(0,(Journal??new List<InitiativeEntry>()).Count-180)).ToList();
            if(Muted==null)Muted=new List<string>();
        }
        [OnDeserializing] void Defaults(StreamingContext _) {
            Preference=new Dictionary<string,int>();Shown=new Dictionary<string,string>();Uses=new Dictionary<string,int>();
            Level=-1;Categories=63;Frequency=45;QuietStart=22;QuietEnd=8;DailyLimit=3;
            Journal=new List<InitiativeEntry>();Muted=new List<string>();
        }
    }
    sealed class ProactiveCandidate
    {
        public string Id;
        public double Weight;
    }
    static class ProactivePolicy
    {
        public static bool CanNotify(Mode mode,bool busy,bool visible,double idle,double autonomy)
        {return (mode==Mode.Libre || mode==Mode.Interactivo) && !busy && visible && idle<90 && autonomy>=.20;}
        public static ProactiveCandidate Select(IEnumerable<ProactiveCandidate> choices,ProactiveOptions options,DateTime now,bool learning)
        {
            var key=now.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
            return choices.Where(c=>!options.Shown.ContainsKey(c.Id) || options.Shown[c.Id]!=key)
                .Select(c=>new {Item=c,Score=c.Weight+(learning && options.Preference.ContainsKey(c.Id)?options.Preference[c.Id]*.13:0)})
                .Where(x=>x.Score>=.30).OrderByDescending(x=>x.Score).Select(x=>x.Item).FirstOrDefault();
        }
        public static int Feedback(int previous,bool yes){return Math.Max(-4,Math.Min(4,previous+(yes?1:-1)));}
    }
}
