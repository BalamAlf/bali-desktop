using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        string connectedValidation;
        bool connectedEvidenceStarted;
        double connectedIdleNow,connectedIdleCpu;

        async void ConnectedEvidenceTick(double now)
        {
            if(connectedValidation=="--connected-ui"){ConnectedUiTick(now);return;}
            if(connectedEvidenceStarted)return;
            if(connectedValidation!="--connected-restart"){
                if(now<6)return;
                if(connectedIdleNow==0){connectedIdleNow=now;connectedIdleCpu=CurrentCpuTime();return;}
                if(now-connectedIdleNow<6)return;
            }else if(now<2)return;
            connectedEvidenceStarted=true;
            try
            {
                if(connectedValidation=="--connected-restart")
                {
                    SmartResult(!ConnectorAllowed("obsidian") && ConnectorAllowed("github") &&
                        Skills().Any(x=>x.Id=="document-finder" && x.Enabled),"Reinicio conserva revocación, permiso GitHub y skill instalada");
                    Shutdown(smartFailed?1:0);return;
                }
                using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(50)))
                {
                    settings.Voice=false;settings.Experience.CompactResponse=0;settings.Intelligence.Enabled=false;workflows.Level=1;
                    WriteResult("Reposo de 6 s tras el arranque · CPU "+
                        (100*(CurrentCpuTime()-connectedIdleCpu)/(now-connectedIdleNow)/Environment.ProcessorCount).ToString("0.00")+
                        " % equipo · RAM "+currentRam+" MiB");
                    var vault=Directory.CreateDirectory(Path.Combine(testFolder,"Boveda-Prueba")).FullName;
                    var files=Directory.CreateDirectory(Path.Combine(testFolder,"Documentos-Prueba")).FullName;
                    var hidden=Directory.CreateDirectory(Path.Combine(vault,"Privado")).FullName;
                    File.WriteAllText(Path.Combine(vault,"Atlas.md"),"# Continuidad\nPendiente Atlas: comprobar el manual. [[Diseño]] #proyecto");
                    File.WriteAllText(Path.Combine(hidden,"No-leer.md"),"# Atlas\nSolo para el filtro de exclusiones.");
                    File.WriteAllText(Path.Combine(files,"Informe.txt"),"Informe Horizonte de ejemplo. Revisar los datos de diciembre.");
                    SeedConnection("obsidian",vault,"Privado");
                    SeedConnection("onedrive",files,null);
                    SeedConnection("github","BalamAlf/bali-desktop",null);
                    SeedConnection("web","es.wikipedia.org",null);
                    SeedPublicApi();
                    var api=await ReadConnector("api","leer","prueba",timeout.Token);
                    SmartResult(api.Success && api.Text.Contains("full_name · BalamAlf/bali-desktop") &&
                        api.Text.Contains("default_branch · main") && !api.Text.Contains("owner"),
                        "API HTTPS personalizada externa real con campos limitados");
                    var apiGrant=GetConnectorGrant("api");
                    int used=apiGrant.Used;
                    SmartResult(!(await ReadConnector("api","https://localhost/","prueba",timeout.Token)).Success &&
                        apiGrant.Used==used && apiGrant.Health=="Lectura verificada",
                        "La API rechaza otro endpoint sin consumir cuota ni borrar el estado verificado");
                    var elapsed=Stopwatch.StartNew();
                    var notes=await ReadConnector("obsidian","Atlas","prueba",timeout.Token);
                    WriteResult("Indexación local "+elapsed.ElapsedMilliseconds+" ms");
                    SmartResult(notes.Success && notes.Text.Contains("Continuidad") && notes.Text.Contains("[[Diseño]]") &&
                        !notes.Text.Contains("No-leer"),"Lectura real local de la bóveda autorizada y exclusión");
                    var doc=await ReadConnector("onedrive","Horizonte ext:txt","prueba",timeout.Token);
                    SmartResult(doc.Success && doc.Text.Contains("Informe.txt") && doc.NotePath!=null,"Texto local real, búsqueda por contenido y extensión");

                    OpenFloatingWriting();var window=compactWindow;
                    int previous=session.Count;
                    elapsed.Restart();
                    SendMemoryFixture("¿Cuál es la última versión de Bali Desktop?");
                    await WaitConnected(()=>session.Count>previous && session.Last().Role=="assistant",timeout.Token);
                    WriteResult("GitHub real, turno WPF "+elapsed.ElapsedMilliseconds+" ms");
                    SmartResult(System.Text.RegularExpressions.Regex.IsMatch(lastSpoken,@"v?\d+\.\d+\.\d+") && session.Last().LocalOnly && session.Last().OpenSource!=null &&
                        compactWindow==window && panel==null,"GitHub público real en conversación flotante con procedencia y enlace");
                    SmartCapture("github-conversacion.png",face,compactSurface);
                    foreach(var operation in new[]{"repositorio","ramas","commits","releases","tags","incidencias","pull requests","readme","archivo docs/ROADMAP.md"}){
                        var real=await ReadConnector("github",operation,"prueba",timeout.Token);
                        SmartResult(real.Success && real.SourceUri!=null && real.SourceUri.Host=="github.com","GitHub externo real · "+operation);
                    }
                    SendMemoryFixture("Guarda la última fuente");
                    SmartResult(memoryBook.Visible.Any(x=>x.Origin=="Información externa" && !x.Share && x.Text.Contains("GitHub")),
                        "Guardado explícito de procedencia con caducidad local");

                    var raw=Path.Combine(testFolder,"skill-source");
                    Directory.CreateDirectory(raw);
                    const string json="{\"id\":\"document-finder\",\"name\":\"Encontrar documentos\",\"version\":\"1.0.0\",\"author\":\"Equipo de prueba\",\"description\":\"Recupera referencias locales.\",\"steps\":[\"documentos\"]}";
                    File.WriteAllText(Path.Combine(raw,"bali-skill.json"),json);
                    var install=BaliSkill.Import(raw);
                    install.Enabled=true;install.Stamp=Guid.NewGuid().ToString("N");
                    ChangeSkills(items=>{items.Add(install);return true;});
                    var package=Path.Combine(testFolder,"prueba-skill.zip");
                    using(var zipStream=File.Create(package))
                    using(var archive=new ZipArchive(zipStream,ZipArchiveMode.Create))
                    using(var writer=new StreamWriter(archive.CreateEntry("bali-skill.json").Open()))
                        writer.Write(json);
                    SmartResult(BaliSkill.Import(package).Id==install.Id,"Importa carpeta y ZIP declarativo sin ejecutar contenidos");
                    var hostile=Path.Combine(testFolder,"bloqueado.zip");
                    using(var stream=File.Create(hostile))
                    using(var zip=new ZipArchive(stream,ZipArchiveMode.Create))
                        zip.CreateEntry("../bali-skill.json");
                    bool rejected=false;
                    try{BaliSkill.Import(hostile);}catch(InvalidDataException){rejected=true;}
                    SmartResult(rejected,"Rechaza un ZIP con ruta fuera del paquete");

                    SendMemoryFixture("Usa skill document-finder Horizonte");
                    var pending=workflowPending;
                    SmartResult(pending!=null && pending.Plan.Steps.Count==1 && pending.Plan.Steps[0].Target=="onedrive",
                        "Skill declarativa reutiliza un plan de herramientas con confirmación");
                    SendMemoryFixture("Sí");
                    await WaitConnected(()=>workflowCurrent==null && workflowPending==null,timeout.Token);
                    SmartResult(pending!=null && pending.State==WorkflowState.Complete && lastSpoken.Contains("Informe.txt"),
                        "Skill real desde conversación con lectura y fuente");
                    SmartCapture("skill-conversacion.png",face,compactSurface);

                    var original=connectorRegistry["github"];
                    var held=new WaitingConnector(original.Manifest);
                    connectorRegistry["github"]=held;
                    try{
                        using(var cancel=new CancellationTokenSource()){
                            var pendingRead=ReadConnector("github","repositorio","prueba",cancel.Token);
                            await Task.Delay(90,timeout.Token);cancel.Cancel();
                            var stopped=await pendingRead;
                            SmartResult(!stopped.Success && !connectorRunning.ContainsKey("github"),"Cancelación termina el proveedor y libera la conexión");
                        }
                    }finally{connectorRegistry["github"]=original;}
                    await ReadConnector("github","repositorio","prueba",timeout.Token);
                    var tombstone=connectorFence.Advance("obsidian");
                    SmartResult(tombstone!=null && !(await ReadConnector("obsidian","Atlas","prueba",timeout.Token)).Success,
                        "Revocación persistente bloquea lectura aunque siga presente la concesión anterior");

                    var wiki=await ReadConnector("web","Sistema Solar","prueba",timeout.Token);
                    SmartResult(wiki.Success && wiki.SourceUri!=null && wiki.SourceUri.Host=="es.wikipedia.org",
                        "Búsqueda pública real de Wikipedia con referencia");
                    OpenPanel(ConnectionsTab);panel.UpdateLayout();
                    await Task.Delay(350,timeout.Token);
                    Capture(panel,"centro-de-conexiones.png");
                    var settingsPage=(ScrollViewer)((TabItem)tabs.Items[ConnectionsTab]).Content;
                    var skills=Descendants(settingsPage).OfType<Expander>().First(x=>(string)x.Header=="Skills declarativas");
                    skills.IsExpanded=true;skills.BringIntoView();
                    await Task.Delay(250,timeout.Token);
                    Capture(panel,"centro-skills.png");
                    using(var process=Process.GetCurrentProcess())
                        WriteResult("Sesión conectada · RAM "+(process.WorkingSet64/1048576)+" MiB · CPU acumulada "+
                            process.TotalProcessorTime.TotalMilliseconds.ToString("0")+" ms");
                    SmartResult(usageLedger.Rows.Count==0 && chatService==null,"El recorrido no consultó DeepSeek");
                    Save();Shutdown(smartFailed?1:0);
                }
            }
            catch(Exception exception){SmartResult(false,"Connected QA: "+exception);Shutdown(1);}
        }

        int connectedUiEvidence;
        void ConnectedUiTick(double now)
        {
            if(now<2)return;
            if(now>360 || File.Exists(Path.Combine(testFolder,"done"))){Shutdown(smartFailed?1:0);return;}
            if(connectedUiEvidence==0)
            {
                settings.Voice=false;settings.Experience.CompactResponse=0;settings.Intelligence.Enabled=false;workflows.Level=1;
                SeedConnection("github","BalamAlf/bali-desktop",null);
                SeedPublicApi();
                var files=Directory.CreateDirectory(Path.Combine(testFolder,"Documentos-Prueba")).FullName;
                File.WriteAllText(Path.Combine(files,"Informe.txt"),"Informe Horizonte. Evidencia de lectura local.");
                SeedConnection("onedrive",files,null);
                var skill=BaliSkill.Examples().Single(x=>x.Id=="document-finder");
                skill.Stamp=Guid.NewGuid().ToString("N");skill.Enabled=true;
                ChangeSkills(items=>{items.Add(skill);return true;});
                OpenFloatingWriting();
                compactWindow.Title="Bali · Pruebas 1.16.1";
                connectedUiEvidence=1;
                WriteResult("Preparado para teclado real en el chat.");
            }
            if(connectedUiEvidence==1 && lastSpoken!=null && lastSpoken.Contains("full_name · BalamAlf/bali-desktop"))
            {
                SmartCapture("api-teclado-real.png",face,compactSurface);
                WriteResult("API consultada desde el editor.");
                connectedUiEvidence=2;
            }
            if(connectedUiEvidence==2 && lastSpoken!=null && lastSpoken.Contains("Informe.txt") && workflowCurrent==null)
            {
                SmartCapture("skill-teclado-real.png",face,compactSurface);
                WriteResult("Skill completada desde el editor.");
                connectedUiEvidence=3;
                OpenPanel(ConnectionsTab);
                panel.Title="Bali · Centro de conexiones de prueba";
            }
        }

        void SeedPublicApi()
        {
            SeedConnection("api","https://api.github.com/repos/BalamAlf/bali-desktop",null);
            var grant=GetConnectorGrant("api");
            grant.ServiceName="Repositorio público de prueba";grant.ResponseFields="full_name, default_branch";
            if(!SaveConnections())throw new IOException("No se guardó la API de prueba.");
        }

        void SeedConnection(string id,string scope,string excludes)
        {
            connectorProfile.Grants.Add(new ConnectorGrant{Id=id,Generation=connectorFence.Advance(id),Scope=scope,Exclusions=excludes,
                Until=DateTime.UtcNow.AddDays(1),Limit=20,Timeout=14});
            if(!SaveConnections())throw new IOException("No se guardó el permiso de prueba.");
        }

        static async Task WaitConnected(Func<bool> complete,CancellationToken cancel)
        {
            while(!complete())await Task.Delay(60,cancel);
        }

        sealed class WaitingConnector : IConnectorProvider
        {
            public WaitingConnector(ConnectorManifest manifest){Manifest=manifest;}
            public ConnectorManifest Manifest {get;private set;}
            public bool ValidScope(string scope){return true;}
            public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken cancel)
            {
                await Task.Delay(Timeout.Infinite,cancel);
                throw new InvalidOperationException();
            }
        }
    }
}
