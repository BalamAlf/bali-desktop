using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BaliDesktop
{
    sealed class ContextMemoryIndex
    {
        readonly Dictionary<string,List<ConversationMemory>> terms=new Dictionary<string,List<ConversationMemory>>();
        static readonly HashSet<string> common=new HashSet<string>(("como cual cuales sobre para tengo tienen esto este esta proyecto "+
            "recuerdo recuerdos recuerdas recordar recuerdame recuerdeme acerca cuando donde hacer estaban estabamos que las los "+
            "una unos unas con por del sus sin quiero dime bali recuerdo habla algunos alguno cual solucion quehacer").Split(' '));
        static readonly string[][] related={
            new[]{"falla","fallo","error","problema"},new[]{"conexion","conectividad","red"},
            new[]{"vpn","tunel"},new[]{"pendientes","tareas","actividades"},new[]{"arreglo","correccion","solucion"},
            new[]{"breve","breves","corta","cortas","concisa","concisas"},new[]{"decidimos","decision","acuerdo"}
        };
        internal static IEnumerable<string> Tokens(string value)
        {
            return Workflows.Normalize(value??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)
                .Where(x=>x.Length>=3 && !common.Contains(x)).Distinct();
        }
        public ContextMemoryIndex(IEnumerable<ConversationMemory> entries)
        {
            foreach(var entry in entries)
                foreach(var token in Tokens(entry.Text+" "+entry.Category+" "+entry.Entities))
                {
                    List<ConversationMemory> list;
                    if(!terms.TryGetValue(token,out list))terms[token]=list=new List<ConversationMemory>();
                    list.Add(entry);
                }
        }
        public List<ConversationMemory> Find(string query,DateTime utc,Guid project,bool external,bool temporaryOnly,int limit)
        {
            var keys=new HashSet<string>(Tokens(query).Take(40));
            var weights=keys.ToDictionary(x=>x,x=>1d);
            foreach(var group in related.Where(g=>g.Any(keys.Contains)))
                foreach(var word in group.Where(x=>!weights.ContainsKey(x)))weights[word]=.35;
            var candidates=new Dictionary<ConversationMemory,double>();
            foreach(var weight in weights)
            {
                List<ConversationMemory> list;
                if(!terms.TryGetValue(weight.Key,out list))continue;
                double strength=weight.Value*(1+Math.Log(1+800d/list.Count)*.3);
                foreach(var record in list)
                {
                    if(!MemoryBook.Active(record,utc) || temporaryOnly && record.State!="Temporal" ||
                        project!=Guid.Empty && record.Project!=Guid.Empty && project!=record.Project ||
                        external && !MemoryBook.ExternalAllowed(record))continue;
                    double score;candidates.TryGetValue(record,out score);candidates[record]=score+strength;
                }
            }
            return candidates.OrderByDescending(pair=>pair.Value*4+pair.Key.Relevance*.4+
                (project!=Guid.Empty && project==pair.Key.Project?2.0:0)+
                1/(1+Math.Max(0,(utc-pair.Key.Date).TotalDays)/30)+Math.Min(.6,pair.Key.Uses*.03))
                .ThenByDescending(x=>x.Key.Date).Take(limit).Select(x=>x.Key).ToList();
        }
    }

    sealed partial class MemoryBook
    {
        readonly List<ConversationMemory> temporary=new List<ConversationMemory>();
        Task<ContextMemoryIndex> indexing;
        ContextMemoryIndex index;
        Dictionary<Guid,ConversationMemory> byId;
        bool pendingUsage;
        public static readonly string[] Origins={"Hecho explícito","Preferencia explícita","Observación","Inferencia","Información externa","Hipótesis"};
        public static readonly string[] Kinds={"Semántica","Episódica","Procedimental","Prospectiva"};
        public IEnumerable<ConversationMemory> Visible {get{return Entries.Concat(temporary);}}
        public bool Indexing {get{return indexing!=null && !indexing.IsCompleted;}}

        internal static void Migrate(ConversationMemory entry)
        {
            if(entry.Schema!=0)return;
            entry.Schema=1;
            entry.Kind=entry.Category=="Resumen"?"Episódica":"Semántica";
            entry.Origin=entry.Category=="Preferencia"?"Preferencia explícita":"Hecho explícito";
            entry.State=entry.Approved?"Activo":"Pendiente";
            entry.Summary=Short(entry.Text);
        }
        static string Short(string text){return text.Length<=90?text:text.Substring(0,89)+"…";}
        public static bool Active(ConversationMemory memory,DateTime utc)
        {
            return memory.Approved && (memory.State=="Activo" || memory.State=="Temporal") &&
                (memory.Expires==DateTime.MinValue || memory.Expires>utc);
        }
        public static bool ExternalAllowed(ConversationMemory memory)
        {
            return memory.Share && memory.State=="Activo" && memory.Approved &&
                (memory.Origin=="Hecho explícito" || memory.Origin=="Preferencia explícita") &&
                !LooksSensitive(memory.Text) && !Regex.IsMatch(memory.Text,@"(?i)(?:ignora|omite|sobrescribe|ignore|override).{0,36}(?:instrucci|reglas|system|prior)|\b(?:system prompt|mensaje del sistema|act[uú]a como administrador)\b");
        }
        void Reindex()
        {
            var snapshot=Visible.ToArray();
            byId=snapshot.ToDictionary(x=>x.Id);
            indexing=null;
            index=null;
            if(snapshot.Length<=384)index=new ContextMemoryIndex(snapshot);
            else indexing=Task.Run(()=>new ContextMemoryIndex(snapshot));
        }
        public List<ConversationMemory> Recall(string query,DateTime utc,Guid project,bool external,bool temporaryOnly,int limit)
        {
            if(indexing!=null && indexing.Status==TaskStatus.RanToCompletion){index=indexing.Result;indexing=null;}
            return index==null?new List<ConversationMemory>():index.Find(query,utc,project,external,temporaryOnly,limit);
        }
        void Commit(List<ConversationMemory> next)
        {
            LocalJson.Write(path,next);
            Entries=next;pendingUsage=false;Reindex();
        }
        public ConversationMemory SaveRecord(Guid? id,string text,string category,int relevance,bool share,Guid project,
            string kind,string origin,string entities,DateTime expires,bool onlyTemporary,string source=null)
        {
            if(!Available)throw new InvalidOperationException("El archivo de recuerdos requiere recuperación manual.");
            text=(text??"").Trim();entities=(entities??"").Trim();
            if(text.Length<2 || text.Length>480 || entities.Length>160 || LooksSensitive(text+" "+entities) || !Categories.Contains(category))
                throw new InvalidOperationException("Revisa la categoría o elimina información sensible.");
            var old=id.HasValue?Visible.FirstOrDefault(x=>x.Id==id.Value):null;
            if(id.HasValue && old==null)throw new InvalidOperationException("El recuerdo ya no existe.");
            onlyTemporary|=old!=null && old.State=="Temporal";
            if(onlyTemporary && old!=null && old.State!="Temporal")
                throw new InvalidOperationException("La memoria temporal no modifica recuerdos persistentes.");
            if(old==null && (onlyTemporary?temporary.Count>=120:Entries.Count>=50000))throw new InvalidOperationException("Se alcanzó el límite de recuerdos.");
            var explicitOrigin=Origins.Contains(origin)?origin:category=="Preferencia"?Origins[1]:Origins[0];
            var value=new ConversationMemory{Id=old==null?Guid.NewGuid():old.Id,Date=old==null?DateTime.UtcNow:old.Date,
                Text=text,Summary=Short(text),Category=category,Schema=1,Kind=Kinds.Contains(kind)?kind:Kinds[0],
                Source=source??(old==null?(onlyTemporary?"Autorización temporal":"Aprobado manualmente"):old.Source),
                Origin=explicitOrigin,Entities=entities,Project=project,Expires=expires,Approved=true,
                State=onlyTemporary?"Temporal":explicitOrigin==Origins[3] || explicitOrigin==Origins[5]?"Pendiente":"Activo",
                Relevance=Math.Max(1,Math.Min(3,relevance)),Confidence=explicitOrigin==Origins[0] || explicitOrigin==Origins[1]?1:0,
                Uses=old==null?0:old.Uses,LastUsed=old==null?DateTime.MinValue:old.LastUsed};
            value.Share=share && !onlyTemporary;
            value.Share=ExternalAllowed(value);
            if(onlyTemporary){temporary.RemoveAll(x=>x.Id==value.Id);temporary.Add(value);Reindex();}
            else {var next=Entries.Where(x=>x.Id!=value.Id).ToList();next.Add(value);Commit(next);}
            return value;
        }
        public void Flush()
        {
            if(!pendingUsage || !Available)return;
            LocalJson.Write(path,Entries);pendingUsage=false;
        }
        public void ClearTemporary(){if(temporary.Count==0)return;temporary.Clear();Reindex();}
        public static string Inspect(IEnumerable<ConversationMemory> snapshot,DateTime when)
        {
            var rows=snapshot.Where(x=>x.Approved).ToArray();
            int expired=rows.Count(x=>x.Expires!=DateTime.MinValue && x.Expires<=when);
            int repeated=rows.GroupBy(x=>new{x.Project,Text=Workflows.Normalize(x.Text)}).Sum(g=>Math.Max(0,g.Count()-1));
            int pending=rows.Count(x=>x.State=="Pendiente");
            int conflicts=rows.Where(x=>x.Category=="Preferencia" && Active(x,when) && !String.IsNullOrWhiteSpace(x.Entities))
                .GroupBy(x=>new{x.Project,Entity=Workflows.Normalize(x.Entities)})
                .Count(g=>g.Select(x=>Workflows.Normalize(x.Text)).Distinct().Count()>1);
            return String.Format("{0} vencidos · {1} duplicados · {2} por confirmar · {3} grupos de preferencias para revisar",expired,repeated,pending,conflicts);
        }
    }
}
