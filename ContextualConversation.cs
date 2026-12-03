using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BaliDesktop
{
    [DataContract] sealed class ContextProject
    {
        [DataMember] public Guid Id;
        [DataMember] public string Name,Description,Objective,Documents,Applications,Routines;
        [DataMember(EmitDefaultValue=false)] public string Folders;
        [DataMember] public DateTime LastActivity;
        [DataMember] public bool Archived;
        public override string ToString(){return Name+(Archived?" · Archivado":"");}
    }

    sealed partial class BaliApp
    {
        bool privateMemorySession;
        readonly Dictionary<string,Guid> lastRecall=new Dictionary<string,Guid>();
        readonly Dictionary<string,Tuple<Guid,DateTime>> forgotten=new Dictionary<string,Tuple<Guid,DateTime>>();
        double nextContextReview=120;
        Task<string> contextReview;
        string contextReport;
        int EffectiveMemory {get{return settings.Intelligence.Remember?settings.Intelligence.MemoryPolicy:0;}}
        ContextProject ActiveContextProject
        {get{return personal.Data.Projects.FirstOrDefault(p=>p.Id==personal.Data.ActiveProject && !p.Archived);}}

        ContextProject ContextProjectFor(string text)
        {
            var key=Workflows.Normalize(text);
            var named=personal.Data.Projects.Where(p=>!p.Archived && !String.IsNullOrWhiteSpace(p.Name) &&
                (" "+key+" ").Contains(" "+Workflows.Normalize(p.Name)+" ")).ToArray();
            if(named.Length!=0)return named.Length==1?named[0]:null;
            var selected=ActiveContextProject;
            if(selected!=null || !settings.Intelligence.MemoryAppContext || visualSettings==null || !visualSettings.Enabled ||
                !visualSettings.Identify || lastVisualWindow==null || DateTime.UtcNow-lastVisualAt>TimeSpan.FromSeconds(45))return selected;
            var active=Workflows.Normalize(lastVisualWindow.App);
            var matches=personal.Data.Projects.Where(p=>!p.Archived && (p.Applications??"").Split(',').Any(a=>Workflows.Normalize(a)==active)).ToArray();
            return matches.Length==1?matches[0]:null;
        }

        ContextProject UpdateContextProject(Guid? id,string name,string description,string objective,string apps,string docs,string routines,bool archive,bool activate,string folders=null)
        {
            name=(name??"").Trim();
            if(name.Length<2 || name.Length>65 || new[]{description,objective,apps,docs,routines,folders}.Any(s=>s!=null && s.Length>300) ||
                MemoryBook.LooksSensitive(String.Join(" ",name,description,objective,apps,docs,routines,folders)))
                throw new InvalidOperationException("Revisa el nombre y retira los posibles datos sensibles.");
            var project=id??Guid.NewGuid();
            personal.Change(copy=>
            {
                if(copy.Projects.Any(p=>p.Id!=project && Workflows.Normalize(p.Name)==Workflows.Normalize(name)))
                    throw new InvalidOperationException("Ya hay un proyecto con ese nombre.");
                var row=copy.Projects.FirstOrDefault(p=>p.Id==project);
                if(row==null){row=new ContextProject{Id=project};copy.Projects.Add(row);}
                row.Name=name;row.Description=description;row.Objective=objective;
                row.Applications=apps;row.Documents=docs;row.Routines=routines;
                if(folders!=null)row.Folders=folders;
                row.LastActivity=DateTime.UtcNow;row.Archived=archive;
                if(activate && !archive)copy.ActiveProject=project;
                if(archive && copy.ActiveProject==project)copy.ActiveProject=Guid.Empty;
            });
            return personal.Data.Projects.First(x=>x.Id==project);
        }

        bool TryContextualMemory(string text,bool floating)
        {
            string phrase=Regex.Replace(text.Trim().Trim('¿','¡','?','!',' '),@"^bali[, ]+","",RegexOptions.IgnoreCase);
            string normal=Workflows.Normalize(phrase);
            if(normal=="recuerda este procedimiento" || normal=="guarda esta fuente" || normal=="guarda la ultima fuente")return false;
            if(normal=="no guardes esta conversacion")
            {
                privateMemorySession=true;forgotten.Clear();lastRecall.Clear();
                ContextMemoryReply(text,"Esta sesión queda fuera de la memoria contextual y del historial compartido.",floating);return true;
            }
            bool memoryRequest=Regex.IsMatch(normal,@"^(?:recuerda|guarda esta|guarda esto|corrige este recuerdo|olvida esta informacion|confirma el olvido|cancela el olvido|que recuerdas|que sabes de mis preferencias|de donde obtuviste|en que nos quedamos|que estabamos haciendo|que solucion habiamos|que me recomendaste|continua (?:con el proyecto anterior|con lo anterior)|crea un proyecto|retomemos el proyecto|archiva el proyecto|actualiza el proyecto|que tenemos pendiente en|consulta el proyecto|explicame el segundo punto)\b");
            string channel=floating?"voz":TypedOrigin;
            if(!memoryRequest && !(lastRecall.ContainsKey(channel) && VoiceSession.IsFollowUp(phrase)))return false;
            if(EffectiveMemory==0 || privateMemorySession)
            {ContextMemoryReply(text,"La memoria contextual está desactivada para esta sesión.",floating);return true;}
            if(!memoryBook.Available || !personal.Available)
            {ContextMemoryReply(text,"Los datos locales de memoria necesitan revisión.",floating);return true;}
            try
            {
                if(floating && sttNeedsReview && Regex.IsMatch(normal,@"^(recuerda|guarda|corrige|olvida|confirma|crea|archiva|actualiza|retomemos|continua con el proyecto)"))
                    ContextMemoryReply(text,"Necesito una transcripción clara para cambiar la memoria. Repite la instrucción o escríbela.",floating);
                else ContextMemoryReply(text,RouteMemory(phrase,normal,channel),floating);
            }
            catch(InvalidOperationException error){ContextMemoryReply(text,error.Message,floating);}
            catch(IOException){ContextMemoryReply(text,"No se pudo guardar el cambio. Los datos anteriores siguen disponibles.",floating);}
            catch(UnauthorizedAccessException){ContextMemoryReply(text,"Windows impidió guardar el cambio.",floating);}
            return true;
        }

        string RouteMemory(string phrase,string normal,string channel)
        {
            var utc=DateTime.UtcNow;
            var project=ContextProjectFor(phrase);
            var scope=project==null?Guid.Empty:project.Id;
            var records=memoryBook.Visible.Where(x=>MemoryBook.Active(x,utc) && (EffectiveMemory==2 || x.State=="Temporal"));
            Guid lastId;
            var last=lastRecall.TryGetValue(channel,out lastId)?records.FirstOrDefault(x=>x.Id==lastId):null;
            if(normal=="cancela el olvido"){forgotten.Remove(channel);return "Cancelé la solicitud de olvido.";}
            if(normal=="confirma el olvido")
            {
                Tuple<Guid,DateTime> pending;
                if(!forgotten.TryGetValue(channel,out pending) || pending.Item2<utc || !records.Any(x=>x.Id==pending.Item1))
                    return "Pide olvidar un recuerdo concreto primero.";
                memoryBook.Delete(pending.Item1);forgotten.Remove(channel);lastRecall.Remove(channel);return "Eliminé el recuerdo seleccionado.";
            }
            if(normal.StartsWith("olvida esta informacion"))
            {
                if(normal!="olvida esta informacion")return "Selecciona el recuerdo en Conocimiento o consulta el exacto antes de pedir olvidarlo.";
                if(last==null)return "Consulta primero el recuerdo concreto o selecciónalo en Conocimiento.";
                forgotten[channel]=Tuple.Create(last.Id,utc.AddSeconds(30));
                return "¿Eliminar «"+last.Summary+"»? Di «confirma el olvido» o «cancela el olvido».";
            }
            if(normal.StartsWith("de donde obtuviste"))
            {
                if(normal!="de donde obtuviste esa informacion")return "Pregunta por ese recuerdo y luego consulta su procedencia.";
                return last==null?"Consulta primero un recuerdo concreto.":last.Source+" · "+last.Origin+" · "+last.Date.ToLocalTime().ToString("d")+".";
            }
            var rawProject=Regex.Match(phrase,@"^crea un proyecto llamado\s+(.+)$",RegexOptions.IgnoreCase);
            if(rawProject.Success)
            {
                RequirePersistentProject();
                return "Creé y activé "+UpdateContextProject(null,rawProject.Groups[1].Value,null,null,null,null,null,false,true).Name+".";
            }
            if(Regex.IsMatch(normal,@"^(?:retomemos el proyecto|continua con el proyecto anterior|archiva el proyecto|actualiza el proyecto|consulta el proyecto|que tenemos pendiente en)\b"))
                return RouteContextProject(phrase,normal,project);
            var save=Regex.Match(phrase,@"^(recuerda(?: que)?|guarda esta informaci[oó]n|guarda esto en el proyecto actual|corrige este recuerdo)(?:\s*[: ]\s*(.*))?$",RegexOptions.IgnoreCase);
            if(save.Success)
            {
                bool correction=normal.StartsWith("corrige este recuerdo");
                if(correction && last==null)return "Consulta primero el recuerdo concreto y di «corrige este recuerdo:» seguido de la corrección.";
                bool today=Regex.IsMatch(normal,@"^recuerda esto solo durante hoy\b");
                string content=today?Regex.Replace(phrase,@"^recuerda esto solo durante hoy\s*:?[ ]*","",RegexOptions.IgnoreCase):save.Groups[2].Value.Trim().TrimStart(':',' ');
                if(correction && content.Length==0)return "Di «corrige este recuerdo:» seguido de la corrección.";
                bool projectDecision=normal=="recuerda esta decision para este proyecto";
                if(projectDecision && scope==Guid.Empty)return "Activa un proyecto primero.";
                bool referenced=String.IsNullOrEmpty(content) || Workflows.Normalize(content)=="esto" || projectDecision;
                if(referenced)
                {
                    var previous=session.LastOrDefault(x=>x.Role=="user" && !x.LocalOnly);
                    content=previous==null?"":previous.Text;
                }
                if(content.Length<2)return "Dime qué quieres guardar después de «recuerda que».";
                if(normal.StartsWith("guarda esto en el proyecto actual") && scope==Guid.Empty)return "Activa un proyecto primero.";
                bool preference=Workflows.Normalize(content).StartsWith("prefiero ");
                bool decision=projectDecision || Regex.IsMatch(Workflows.Normalize(content),@"^(?:decidimos|acordamos|resolvimos|decision)\b");
                var expiry=today?DateTime.Today.AddDays(1).ToUniversalTime():normal.Contains("temporalmente")?utc.AddDays(settings.Intelligence.MemoryDays):DateTime.MinValue;
                var remembered=memoryBook.SaveRecord(correction?(Guid?)last.Id:null,content,preference?"Preferencia":decision?"Resumen":"Dato solicitado",
                    2,false,correction?last.Project:scope,decision?MemoryBook.Kinds[1]:MemoryBook.Kinds[0],
                    referenced?MemoryBook.Origins[2]:preference?MemoryBook.Origins[1]:MemoryBook.Origins[0],
                    preference?PreferenceDomain(content):"",expiry,EffectiveMemory==1,
                    channel=="voz"?"Voz, solicitud explícita":"Escritura, solicitud explícita");
                lastRecall[channel]=remembered.Id;
                return (correction?"Corregí":"Guardé")+" este recuerdo "+(EffectiveMemory==1?"en la sesión":"solo en este equipo")+
                    (today?" hasta medianoche":".");
            }
            if(normal.StartsWith("recuerda") || normal.StartsWith("guarda") || normal.StartsWith("corrige"))
                return "Indica el texto después de dos puntos.";
            if(normal.StartsWith("explicame el segundo punto"))
            {
                var previous=session.LastOrDefault(x=>x.Role=="assistant" && !x.LocalOnly);
                var point=previous==null?null:Regex.Match(previous.Text,@"(?m)^\s*2[.)]\s+(.+)$");
                return point!=null && point.Success?"El segundo punto decía: "+point.Groups[1].Value:"No encuentro un segundo punto numerado. ¿Cuál quieres retomar?";
            }
            bool yesterday=normal.Contains("ayer");
            bool recap=Regex.IsMatch(normal,@"^(?:en que nos quedamos|continua con lo anterior|que estabamos haciendo|que solucion habiamos|que me recomendaste|que recuerdas de este proyecto)") ||
                scope!=Guid.Empty && Regex.IsMatch(normal,@"^que recuerdas (?:del proyecto|de)\b");
            var found=normal=="que sabes de mis preferencias"?records.Where(x=>x.Category=="Preferencia").OrderByDescending(x=>x.Date).Take(4).ToList():
                recap?records.Where(x=>(scope==Guid.Empty?x.Kind=="Episódica":x.Project==scope) &&
                    (!yesterday || x.Date.ToLocalTime().Date==DateTime.Today.AddDays(-1))).OrderByDescending(x=>x.Date).Take(4).ToList():
                last!=null && VoiceSession.IsFollowUp(phrase)?new List<ConversationMemory>{last}:
                memoryBook.Recall(phrase,utc,scope,false,EffectiveMemory==1,4);
            if(found.Count==0)return memoryBook.Indexing?"Estoy preparando la búsqueda local. Intenta de nuevo en un momento.":"No encuentro un recuerdo autorizado para esa consulta. ¿Qué tema o proyecto quieres revisar?";
            if(recap && scope==Guid.Empty && found.Select(x=>x.Project).Distinct().Count()>1)
                return "Hay recuerdos de distintos proyectos. ¿Cuál quieres retomar?";
            lastRecall.Remove(channel);
            if(found.Count==1)lastRecall[channel]=found[0].Id;
            memoryBook.Used(found);
            return String.Join("\n",found.Select(x=>"• "+x.Text+" · "+x.Origin));
        }

        void RequirePersistentProject()
        {if(EffectiveMemory!=2)throw new InvalidOperationException("Para guardar cambios de proyectos, activa la memoria persistente autorizada en Conocimiento.");}

        string RouteContextProject(string phrase,string normal,ContextProject target)
        {
            var request=Regex.Match(phrase,@"^(archiva el proyecto|retomemos el proyecto|actualiza el proyecto|consulta el proyecto|qu[eé] tenemos pendiente en)\s+([^:]+?)(?:\s*:\s*(.*))?$",RegexOptions.IgnoreCase);
            if(request.Success && !normal.EndsWith(" de ayer") && Workflows.Normalize(request.Groups[2].Value)!="actual")
                target=personal.Data.Projects.FirstOrDefault(p=>Workflows.Normalize(p.Name)==Workflows.Normalize(request.Groups[2].Value));
            if(normal.EndsWith(" de ayer") || normal=="continua con el proyecto anterior")
            {
                var rows=personal.Data.Projects.Where(p=>!p.Archived && (normal.EndsWith(" de ayer")?
                    p.LastActivity.ToLocalTime().Date==DateTime.Today.AddDays(-1):
                    p.Id!=personal.Data.ActiveProject)).OrderByDescending(p=>p.LastActivity).Take(3).ToArray();
                if(rows.Length>1)return "¿Cuál quieres retomar: "+String.Join(", ",rows.Select(p=>p.Name))+"?";
                target=rows.FirstOrDefault();
            }
            if(target==null)return "¿Qué proyecto? Puedes decir «retomemos el proyecto» seguido del nombre exacto.";
            string label=target.Name;
            if(normal.StartsWith("que tenemos pendiente en"))
            {
                var tasks=personal.Data.Items.Where(i=>i.State=="Activo" && (i.Kind=="Pendiente" || i.Kind=="Recordatorio") &&
                    Workflows.Normalize(i.Project)==Workflows.Normalize(label)).Take(6).Select(i=>i.Text).ToArray();
                return tasks.Length==0?"La agenda no tiene pendientes activos para "+label+".":label+": "+String.Join("; ",tasks)+".";
            }
            if(normal.StartsWith("consulta el proyecto"))
                return label+(target.Archived?" · Archivado":" · Activo")+(String.IsNullOrWhiteSpace(target.Objective)?"":" · "+target.Objective);
            RequirePersistentProject();
            bool archive=normal.StartsWith("archiva el proyecto");
            bool edit=normal.StartsWith("actualiza el proyecto");
            if(edit && (!request.Success || String.IsNullOrWhiteSpace(request.Groups[3].Value)))return "Di «actualiza el proyecto "+label+":» seguido del nuevo objetivo.";
            UpdateContextProject(target.Id,label,target.Description,edit?request.Groups[3].Value:target.Objective,
                target.Applications,target.Documents,target.Routines,archive,!edit && !archive);
            return label+(archive?" quedó archivado.":edit?" tiene un objetivo actualizado.":" es el proyecto activo.");
        }

        static string PreferenceDomain(string text)
        {
            var key=Workflows.Normalize(text);
            if(Regex.IsMatch(key,@"\b(respuestas?|explicaciones?)\b"))return "longitud de respuesta";
            if(key.Contains("iniciativa"))return "nivel de iniciativa";
            return "";
        }

        bool PrefersShortContext(ContextProject project=null)
        {
            if(EffectiveMemory!=2 || privateMemorySession)return false;
            var preferences=memoryBook.Recall("preferencia longitud respuesta",DateTime.UtcNow,project==null?Guid.Empty:project.Id,false,false,12)
                .Where(x=>x.Origin==MemoryBook.Origins[1] && x.Entities=="longitud de respuesta").ToArray();
            return preferences.Length==1 && Regex.IsMatch(Workflows.Normalize(preferences[0].Text),@"\b(cortas?|breves?|concisas?)\b");
        }
        void ContextMemoryReply(string query,string answer,bool floating)
        {
            AddLine("user",query,true); AddLine("assistant",answer,true);
            lastSpoken=answer;RefreshTranscript();SetDialogueStatus(null,answer);
            life.Cue(Expression.Curiosidad,1,1);
            if(floating || TextVoiceEnabled)Play(answer);
        }
        void ResetContextMemorySession()
        {privateMemorySession=false;lastRecall.Clear();forgotten.Clear();memoryBook.ClearTemporary();}

        string ContextualVisualRemedy(VisualContext observation,string request)
        {
            var match=FindVisualRemedy(observation,request);
            if(match==null)return "";
            memoryBook.Used(new[]{match});
            return " Hay un recuerdo local relacionado que conviene revisar: "+match.Summary+" Fuente: "+match.Source+".";
        }

        ConversationMemory FindVisualRemedy(VisualContext observation,string request)
        {
            if(EffectiveMemory!=2 || privateMemorySession || observation==null || observation.Protected ||
                !Regex.IsMatch(request??"",@"(?i)error|fallo|solucion|resuelv"))return null;
            var safe=VisualText.ForProvider(observation.Text);
            var line=safe.Split('\n').FirstOrDefault(x=>Regex.IsMatch(x,@"(?i)error|exception|excepci[oó]n|fallo|\b[A-Z]{2}\d{3,}\b"));
            if(String.IsNullOrWhiteSpace(line))return null;
            var noise=new[]{"error","fallo","exception","excepcion","falta","linea","codigo","failed","check","mensaje"};
            var terms=new HashSet<string>(ContextMemoryIndex.Tokens(line).Where(x=>!noise.Contains(x)));
            if(terms.Count==0)return null;
            var project=ContextProjectFor(request);
            return memoryBook.Recall(line,DateTime.UtcNow,project==null?Guid.Empty:project.Id,false,false,4)
                .FirstOrDefault(x=>(x.Kind=="Episódica" || x.Kind=="Procedimental") &&
                    (project!=null || x.Project==Guid.Empty) && RelatedErrorTerms(x,terms));
        }

        static bool RelatedErrorTerms(ConversationMemory memory,HashSet<string> terms)
        {
            var shared=ContextMemoryIndex.Tokens(memory.Text+" "+memory.Entities).Where(terms.Contains).ToArray();
            return shared.Length>=2 || shared.Any(x=>Regex.IsMatch(x,@"^[a-z]{2,6}\d{3,}$"));
        }

        void ContextMemoryTick(double now)
        {
            if(contextReview!=null && contextReview.IsCompleted)
            {if(contextReview.Status==TaskStatus.RanToCompletion)contextReport=contextReview.Result;contextReview=null;}
            if(EffectiveMemory!=2 || privateMemorySession || floatingActive || busyConversation || speaking || capture!=null)return;
            if(settings.Intelligence.MemoryMaintenance && now>=nextContextReview && Desktop.Idle()>=45)
            {
                nextContextReview=now+900;
                try{memoryBook.Flush();}
                catch(IOException){store.Log("Memoria contextual: no se guardaron los contadores.");}
                catch(UnauthorizedAccessException){store.Log("Memoria contextual: escritura bloqueada.");}
                var snapshot=memoryBook.Entries.ToArray();
                contextReview=Task.Run(()=>MemoryBook.Inspect(snapshot,DateTime.UtcNow));
            }
        }
    }
}
