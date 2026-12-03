using System;
using System.Threading;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Windows;
using System.Linq;
using System.IO;
using System.Threading.Tasks;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        readonly System.Collections.Generic.Dictionary<string,Tuple<string,string,DateTime,ConnectorReply>> recentConnectorSources=
            new System.Collections.Generic.Dictionary<string,Tuple<string,string,DateTime,ConnectorReply>>();

        bool TryConnectorText(string text,bool spoken=false)
        {
            var normal=Workflows.Normalize(text);
            var origin=spoken?"voz":TypedOrigin;
            if(normal=="guarda la ultima fuente" || normal=="guarda esta fuente")
            {
                Tuple<string,string,DateTime,ConnectorReply> recent;
                string feedback="Consulta primero una fuente autorizada.";
                if(recentConnectorSources.TryGetValue(origin,out recent) && recent.Item3>DateTime.UtcNow &&
                    ConnectorAllowed(recent.Item1) && GetConnectorGrant(recent.Item1).Generation==recent.Item2 &&
                    EffectiveMemory!=0 && !privateMemorySession)
                {
                    try{
                        var project=ActiveContextProject;
                        memoryBook.SaveRecord(null,"Referencia · "+recent.Item4.Source,"Dato solicitado",1,false,
                            project==null?Guid.Empty:project.Id,MemoryBook.Kinds[0],MemoryBook.Origins[4],"",
                            DateTime.UtcNow.AddDays(7),EffectiveMemory==1,"Centro de conexiones · solicitud explícita");
                        feedback="Guardé la procedencia durante siete días. El contenido de la consulta queda en la sesión.";
                    }catch(InvalidOperationException){feedback="La referencia no se pudo guardar con la política de memoria actual.";}
                    catch(IOException){feedback="No pude guardar la referencia local.";}
                    catch(UnauthorizedAccessException){feedback="Windows denegó el guardado de la referencia.";}
                }
                PublishConnectorReply(text,feedback,spoken,origin,null);return true;
            }
            string id=null,query=null,prefix=null;
            var raw=(text??"").Trim().TrimStart('¿','¡').TrimEnd('?','!','.').Trim();
            var match=Regex.Match(raw,@"^(?:bali[,\s]+)?(?:busca|consulta)\s+en\s+(obsidian|onedrive remoto|onedrive|documentos|github|calendario|outlook|wikipedia|internet|web|brave|mcp|api|finanzas)\s+(.{2,180})$",RegexOptions.IgnoreCase);
            if(match.Success){
                var target=match.Groups[1].Value.ToLowerInvariant();
                id=target=="documentos"?"onedrive":target=="calendario"?"graph":target=="outlook"?"graph-mail":target=="wikipedia"?"web":target=="internet" || target=="web"?"brave":target=="onedrive remoto"?"graph-drive":
                    target=="finanzas"?"finance":target;
                query=match.Groups[2].Value;
                if(new[]{"github","graph","graph-mail","mcp"}.Contains(id)){
                    var argument=Regex.Match(query,@"^(archivo|recurso|mensaje|conversacion|remitente|asunto|desde|intervalo)\s+(.+)$",RegexOptions.IgnoreCase);
                    query=argument.Success?argument.Groups[1].Value.ToLowerInvariant()+" "+argument.Groups[2].Value:Workflows.Normalize(query);
                }
            }
            else if(Regex.IsMatch(raw,@"^busca (?:un |el )?archivo .{2,160}$",RegexOptions.IgnoreCase)){
                id="onedrive";query=Regex.Replace(raw,@"^busca (?:un |el )?archivo ","",RegexOptions.IgnoreCase);
            }
            else if(normal=="consulta mi api autorizada"){id="api";query="leer";}
            else if(Regex.IsMatch(normal,@"(?:ultima version|release mas reciente).{0,24}bali desktop")){
                id="github";query="ultima version";
                var grant=GetConnectorGrant(id);
                if(grant!=null && !grant.Scope.Equals("BalamAlf/bali-desktop",StringComparison.OrdinalIgnoreCase)){
                    PublishConnectorReply(text,"Autoriza BalamAlf/bali-desktop en GitHub para consultar su versión.",spoken,origin,null);return true;
                }
            }
            else if(normal=="que tengo hoy" && ConnectorAllowed("graph") && GetConnectorGrant("graph").Scope=="calendario" &&
                GetConnectorGrant("graph").IncludeInBriefing)
            {
                id="graph";query="hoy";
                var local=toolsRouter.Execute(new ToolRequest{Id="agenda",Kind="Hoy",Date=DateTime.Today},origin,DateTime.Now);
                prefix="Agenda local · "+local.Message+"\n\nCalendario conectado\n";
            }
            else if(Regex.IsMatch(normal,@"^tengo (reuniones|eventos) manana$")){id="graph";query="manana";}
            else if(Regex.IsMatch(normal,@"^que correos tengo pendientes$")){id="graph-mail";query="no leidos";}
            if(id==null)return false;
            if(id=="brave" && !ConnectorAllowed(id)){
                PublishConnectorReply(text,"La búsqueda general requiere autorización en la tarjeta Brave. Para una lectura pública sin cuenta, puedes pedir «busca en Wikipedia».",spoken,origin,null);
                return true;
            }
            if((id=="graph" && GetConnectorGrant(id)!=null && GetConnectorGrant(id).Scope!="calendario")){
                PublishConnectorReply(text,"Autoriza el alcance calendario. El permiso actual corresponde a correo.",spoken,origin,null);return true;
            }
            if(spoken && sttNeedsReview && !connectorRegistry[id].Manifest.Local){
                PublishConnectorReply(text,"Repite con claridad o escribe la consulta para enviar el término al servicio.",spoken,origin,null);return true;
            }
            ReportConnectorText(text,id,query,spoken,origin,prefix);
            return true;
        }

        async void ReportConnectorText(string phrase,string id,string query,bool spoken,string origin,string prefix)
        {
            SetDialogueStatus(null,"Consultando "+connectorRegistry[id].Manifest.Name+"…");
            var owner=routedTurn??dialogue.Find(origin);
            using(var cancellation=new CancellationTokenSource())
            {
                if(owner!=null){owner.Own(cancellation,"Conexión de lectura");owner.Phase=DialoguePhase.Executing;}
                var result=await ReadConnector(id,query,origin,cancellation.Token);
                if(owner!=null){owner.Release(cancellation);if(owner.Phase!=DialoguePhase.Cancelled)owner.Phase=result.Success?DialoguePhase.Complete:DialoguePhase.Error;}
                if(cancellation.IsCancellationRequested || (spoken && !floatingActive))return;
                var grant=GetConnectorGrant(id);
                Action open=null;
                if(result.Success && grant!=null && !String.IsNullOrEmpty(result.Source)){
                    string generation=grant.Generation;
                    recentConnectorSources[origin]=Tuple.Create(id,generation,DateTime.UtcNow.AddMinutes(5),result);
                    if(result.SourceUri!=null || result.NotePath!=null)open=()=>OpenConnectorSource(id,generation,result);
                }
                PublishConnectorReply(phrase,(prefix??"")+result.Display,spoken,origin,open);
            }
        }

        void PublishConnectorReply(string phrase,string text,bool spoken,string origin,Action open)
        {
            AddLine("user",phrase,true);
            AddLine("assistant",text,true);
            session.Last().OpenSource=open;
            lastSpoken=text;
            RefreshTranscript();
            SetDialogueStatus(null,text.Length>210?"Consulta de conexión terminada.":text);
            if(spoken || (origin=="chat"?settings.Experience.CompactResponse!=0:settings.Voice))
                Play(SpokenQuestion.ForSpeech(text.Substring(0,Math.Min(350,text.Length))));
        }

        void OpenConnectorSource(string id,string generation,ConnectorReply result)
        {
            if(!ConnectorAllowed(id) || GetConnectorGrant(id).Generation!=generation){
                SetDialogueStatus(null,"La fuente ya no está autorizada.");return;
            }
            try
            {
                if(result.SourceUri!=null)Process.Start(new ProcessStartInfo(result.SourceUri.AbsoluteUri){UseShellExecute=true});
                else{
                    var local=connectorRegistry[id] as LocalNotesConnector;
                    if(local!=null && local.CanOpen(GetConnectorGrant(id),result.NotePath) &&
                        new[]{".pdf",".txt",".md",".csv",".docx"}.Contains(Path.GetExtension(result.NotePath).ToLowerInvariant()))
                        Process.Start(new ProcessStartInfo(result.NotePath){UseShellExecute=true});
                }
            }
            catch(System.ComponentModel.Win32Exception){SetDialogueStatus(null,"Windows no pudo abrir la fuente.");}
        }
    }
}
