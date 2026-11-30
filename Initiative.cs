using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;

namespace BaliDesktop
{
    enum InitiativeCategory { Productividad=1, Automatización=2, Conocimiento=4, Mantenimiento=8, Compañía=16, Bienestar=32 }
    enum InitiativeAction { Day, Project, Procedure, Diagnose, Error, Review, None, Pet }
    enum InitiativeReaction { None, Accept, Reject, Later, Never, More, Quiet, Why, Help }

    sealed class Initiative
    {
        public string Key, Message, Reason, Routine;
        public InitiativeCategory Category;
        public InitiativeAction Action;
        public Guid Project;
        public double Evidence, Utility, Urgency, Fit;
        public DateTime Expires;
    }

    [DataContract] sealed class InitiativeEntry
    {
        [DataMember] public string Key, Category, Reason, Decision, Reaction;
        [DataMember] public DateTime At, Until;
        [DataMember] public double Score;
        public override string ToString(){return At.ToLocalTime().ToString("g")+" · "+Category+" · "+Decision+
            (String.IsNullOrEmpty(Reaction)?"":" · "+Reaction)+" · "+Score.ToString("0.00",CultureInfo.CurrentCulture);}
    }

    sealed class InitiativeFacts
    {
        public int Due, Overdue, ProjectPending, ProcedureCount, HighSamples;
        public Guid Project;
        public DateTime ProjectActivity;
        public string ProcedureId, ProcedureKey, ReminderKey, ErrorKey;
        public bool Interrupted, Contradiction, Returned, LongSession, Composed, LowDisk, PetInvitation;
        public double Affinity;
    }

    static class InitiativeDetector
    {
        public static IEnumerable<Initiative> Find(InitiativeFacts f,DateTime local,DateTime utc)
        {
            if(f.Due+f.Overdue>0)
                yield return New("resumen",InitiativeCategory.Productividad,InitiativeAction.Day,
                    (f.Due+f.Overdue==1?"Hay un pendiente que conviene priorizar.":"Hay "+(f.Due+f.Overdue)+" pendientes que conviene priorizar.")+
                    " ¿Organizamos tu jornada?",
                    "Agenda local: pendientes de hoy, vencidos o de prioridad alta.",.98,.90,f.Overdue>0?.89:.70,.86,utc.AddHours(18));
            if(f.ReminderKey!=null)
                yield return New(f.ReminderKey,InitiativeCategory.Productividad,InitiativeAction.Day,"Se aproxima un recordatorio en Agenda.",
                    "Recordatorio autorizado con vencimiento dentro de veinte minutos.",.99,.84,.94,.85,utc.AddMinutes(19));
            if(f.Project!=Guid.Empty && f.ProjectPending>0 && (f.Interrupted || f.ProjectActivity<=utc.AddDays(-3) || f.Composed))
            {
                var kind=f.Composed?"continuidad-compuesta":"continuidad";
                var reason=f.Composed?"Coinciden el proyecto activo, sus pendientes y un procedimiento verificado con herramientas vigentes.":
                    f.Interrupted?"El proyecto seleccionado tiene pendientes y un objetivo interrumpido.":"El proyecto seleccionado tiene pendientes y varios días sin seguimiento.";
                var message="En tu proyecto activo quedan "+f.ProjectPending+" pendientes."+
                    (f.Composed?" Puedo revisar esos pendientes junto con lo que funcionó en el procedimiento anterior.":" ¿Quieres retomarlo?");
                var project=New(InitiativePolicy.Key(kind,f.Project.ToString("N")+"|"+(f.Composed?f.ProcedureKey:"")),InitiativeCategory.Productividad,
                    InitiativeAction.Project,message,reason,.95,.88,f.Interrupted?.78:.57,f.Composed?.96:.81,utc.AddHours(20));
                project.Project=f.Project;project.Routine=f.Composed?f.ProcedureId:null;
                yield return project;
            }
            if(f.ProcedureKey!=null && f.ProcedureCount>=2)
            {
                var procedure=New(f.ProcedureKey,InitiativeCategory.Automatización,InitiativeAction.Procedure,
                    "La misma secuencia se verificó "+f.ProcedureCount+" veces. ¿Quieres revisar los pasos para convertirla en rutina?",
                    "Coincidencia de pasos, destinos y dependencias en ejecuciones locales verificadas.",.96,.87,.58,.84,utc.AddDays(1));
                procedure.Routine=f.ProcedureId;yield return procedure;
            }
            if(f.HighSamples>=2)
                yield return New("memoria",InitiativeCategory.Mantenimiento,InitiativeAction.Diagnose,
                    "La memoria libre se mantuvo baja en dos mediciones. ¿Revisamos el estado del equipo?",
                    "Windows informó menos del 10 % de memoria física libre en dos mediciones separadas.",.99,.86,.92,.83,utc.AddMinutes(12));
            if(f.LowDisk)
                yield return New("disco",InitiativeCategory.Mantenimiento,InitiativeAction.Diagnose,"Queda poco espacio libre. ¿Revisamos el estado del equipo?",
                    "La unidad local del perfil informó menos de 5 GiB disponibles.",.99,.86,.85,.83,utc.AddMinutes(12));
            if(f.ErrorKey!=null)
                yield return New(f.ErrorKey,InitiativeCategory.Conocimiento,InitiativeAction.Error,"Encontré una solución guardada relacionada con el error que revisaste.",
                    "Observación visual autorizada y coincidencia de términos distintivos en un recuerdo local vigente.",.94,.88,.70,.92,utc.AddMinutes(5));
            if(f.Contradiction)
                yield return New(InitiativePolicy.Key("preferencia",f.Project.ToString("N")),InitiativeCategory.Conocimiento,InitiativeAction.Review,
                    "Hay preferencias distintas sobre la extensión de las respuestas. ¿Cuál prefieres ahora?",
                    "Dos preferencias aprobadas y vigentes del mismo ámbito indican extensiones diferentes.",.87,.78,.41,.84,utc.AddHours(22));
            if(f.LongSession)
                yield return New("descanso",InitiativeCategory.Bienestar,InitiativeAction.None,"Llevas un rato trabajando. Si te sirve, puedes hacer una pausa.",
                    "Actividad reciente en la sesión durante al menos una hora.",.84,.67,.41,.80,utc.AddHours(2));
            if(f.PetInvitation)
                yield return New("bali-life-memoria",InitiativeCategory.Compañía,InitiativeAction.Pet,"¿Jugamos una partida corta de memoria visual?",
                    "Bali Life está activo, hay energía virtual y una partida puede subir la diversión.",.87,.70,.27,.84,utc.AddHours(18));
            if(f.Returned)
                yield return New("saludo",InitiativeCategory.Compañía,InitiativeAction.None,local.Hour<12?"Buenos días. Qué gusto verte.":"Qué gusto verte de vuelta.",
                    "Regreso tras una pausa y una hora habitual de interacción.",.84,.56,.35,.64+f.Affinity*.20,utc.AddMinutes(12));
        }
        static Initiative New(string key,InitiativeCategory category,InitiativeAction action,string message,string reason,
            double evidence,double utility,double urgency,double fit,DateTime expiry)
        {return new Initiative{Key=key,Category=category,Action=action,Message=message,Reason=reason,Evidence=evidence,Utility=utility,Urgency=urgency,Fit=fit,Expires=expiry};}
    }

    static class InitiativePolicy
    {
        public static readonly string[] Levels={"Desactivado","Discreto","Equilibrado","Proactivo","Compañero"};
        public static readonly string[] Replies={"buena idea","me sirve","ahora no","más tarde","recuérdamelo más tarde","no me interesa",
            "no vuelvas a sugerirme esto","sugiere esto con mayor frecuencia","deja de interrumpirme","por qué me sugeriste eso","ayúdame a realizarlo"};

        public static string Key(string kind,string value)
        {
            using(var sha=SHA256.Create())
                return kind+"-"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value??"")),0,12).Replace("-","");
        }
        public static bool Silent(int hour,int start,int end)
        {return start!=end && (start<end?hour>=start && hour<end:hour>=start || hour<end);}
        public static bool CanPresent(int level,Mode mode,bool busy,bool fullScreen,bool unlocked,bool visible,double idle,DateTime local,int start,int end)
        {return level>0 && (mode==Mode.Libre || mode==Mode.Interactivo) && !busy && !fullScreen && unlocked && visible &&
            idle>=8 && idle<90 && !Silent(local.Hour,start,end);}
        public static double Score(Initiative item,ProactiveOptions options,bool learning,double cost)
        {
            int preference=0, earlier=0;
            if(learning)
            {
                options.Preference.TryGetValue(item.Category.ToString(),out preference);
                options.Preference.TryGetValue(item.Key,out earlier);
            }
            return .36*item.Evidence+.28*item.Utility+.20*item.Urgency+.16*item.Fit-
                .18*Math.Max(0,Math.Min(1,cost))+.06*Math.Max(-4,Math.Min(4,preference))+.02*Math.Max(-4,Math.Min(4,earlier));
        }
        public static string Decide(Initiative item,ProactiveOptions options,DateTime utc,bool learning,double cost)
        {
            if(item.Expires<=utc)return "Caducó";
            if((options.Categories & (int)item.Category)==0)return "Categoría desactivada";
            if(options.Muted.Contains(item.Key))return "Descartada permanentemente";
            if(options.Journal.Any(e=>e.Key==item.Key && e.Decision=="Mostrada" && e.Until>utc))return "Ya mostrada o pospuesta";
            double[] floor={2,.78,.62,.55,.49};
            if(item.Evidence<(options.Level==1?.90:.60) || Score(item,options,learning,cost)<floor[Math.Max(0,Math.Min(4,options.Level))])
                return "Prioridad insuficiente";
            return null;
        }
        public static bool BudgetAvailable(ProactiveOptions options,DateTime utc)
        {
            var shown=options.Journal.Where(x=>x.Decision=="Mostrada").ToArray();
            var last=shown.LastOrDefault();
            return last==null || utc-last.At>=TimeSpan.FromMinutes(options.Frequency) &&
                shown.Count(x=>x.At.ToLocalTime().Date==utc.ToLocalTime().Date)<options.DailyLimit;
        }
        public static InitiativeReaction Parse(string phrase)
        {
            switch(Workflows.Normalize(phrase))
            {
                case "si":case "buena idea":case "me sirve":case "acepto sugerencia":return InitiativeReaction.Accept;
                case "no me interesa":case "rechazo sugerencia":return InitiativeReaction.Reject;
                case "ahora no":case "mas tarde":case "recuerdamelo mas tarde":return InitiativeReaction.Later;
                case "no vuelvas a sugerirme esto":return InitiativeReaction.Never;
                case "sugiere esto con mayor frecuencia":return InitiativeReaction.More;
                case "deja de interrumpirme":return InitiativeReaction.Quiet;
                case "por que me sugeriste eso":return InitiativeReaction.Why;
                case "ayudame a realizarlo":return InitiativeReaction.Help;
                default:return InitiativeReaction.None;
            }
        }
        public static void React(ProactiveOptions options,Initiative item,InitiativeEntry entry,InitiativeReaction reaction,DateTime utc,bool learning)
        {
            if(reaction==InitiativeReaction.Quiet){options.Level=0;options.Enable=false;return;}
            if(item==null || entry==null)return;
            switch(reaction)
            {
                case InitiativeReaction.Accept:case InitiativeReaction.Help:entry.Reaction="Aceptada";break;
                case InitiativeReaction.Reject:entry.Reaction="Rechazada";break;
                case InitiativeReaction.Later:entry.Reaction="Pospuesta";entry.Until=utc.AddMinutes(30);break;
                case InitiativeReaction.More:entry.Reaction="Pedida con más frecuencia";break;
                case InitiativeReaction.Never:
                    entry.Reaction="Descartada";
                    if(!options.Muted.Contains(item.Key))
                    {if(options.Muted.Count>=256)options.Muted.RemoveAt(0);options.Muted.Add(item.Key);}
                    break;
            }
            if(learning && (reaction==InitiativeReaction.Accept || reaction==InitiativeReaction.Help ||
                reaction==InitiativeReaction.Reject || reaction==InitiativeReaction.More || reaction==InitiativeReaction.Never))
            {
                string category=item.Category.ToString();
                int previous;options.Preference.TryGetValue(category,out previous);
                options.Preference[category]=ProactivePolicy.Feedback(previous,reaction!=InitiativeReaction.Reject && reaction!=InitiativeReaction.Never);
            }
        }
        public static bool Add(ProactiveOptions options,Initiative item,DateTime utc,string decision,double score)
        {
            options.Journal.RemoveAll(x=>x.At<utc.AddDays(-30) && x.Until<utc);
            var previous=options.Journal.LastOrDefault(e=>e.Key==item.Key && e.Decision==decision && e.At.ToLocalTime().Date==utc.ToLocalTime().Date);
            if(previous!=null && !(previous.Reaction=="Pospuesta" && previous.Until<=utc))return false;
            if(options.Journal.Count>=180)options.Journal.RemoveAt(0);
            options.Journal.Add(new InitiativeEntry{Key=item.Key,Category=item.Category.ToString(),Reason=item.Reason,At=utc,
                Until=item.Expires,Decision=decision,Score=Math.Round(score,2)});
            return true;
        }
    }
}
