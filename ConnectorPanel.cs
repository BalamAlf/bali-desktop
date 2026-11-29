using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

namespace BaliDesktop
{
    sealed partial class BaliToolRouter
    {
        public void RegisterConnector(ConnectorManifest manifest)
        {Add(manifest.Permission,"Leer mediante "+manifest.Name,"alcance y consulta",ToolRisk.Consulta,_=>No("Usa la conexión autorizada desde Conexiones."));}
    }
    sealed partial class BaliApp
    {
        Dictionary<string,IConnectorProvider> connectorRegistry;
        ConnectorProfile connectorProfile;
        string connectorFile;
        ConnectorFence connectorFence;
        bool connectorWritable;
        readonly Dictionary<string,CancellationTokenSource> connectorRunning=new Dictionary<string,CancellationTokenSource>();
        void InitConnections()
        {
            connectorRegistry=new IConnectorProvider[]{new LocalNotesConnector(true),new LocalNotesConnector(false),
                new RestReadConnector("github","GitHub"),new RestReadConnector("graph","Outlook y calendario"),
                new RestReadConnector("rest","REST de lectura"),new McpDiscoveryConnector()}.ToDictionary(p=>p.Manifest.Id);
            foreach(var provider in connectorRegistry.Values)toolsRouter.RegisterConnector(provider.Manifest);
            connectorFile=Path.Combine(store.Folder,"conexiones.json");
            connectorFence=new ConnectorFence(store.Folder);
            try
            {
                connectorProfile=File.Exists(connectorFile)?LocalJson.Read<ConnectorProfile>(connectorFile):new ConnectorProfile();
                connectorWritable=connectorProfile!=null && connectorProfile.Grants!=null;
            }
            catch(Exception){connectorWritable=false;}
            if(!connectorWritable)connectorProfile=new ConnectorProfile();
        }
        ConnectorGrant GetConnectorGrant(string id)
        {return connectorProfile.Grants.FirstOrDefault(g=>g!=null && g.Id==id);}
        bool ConnectorAllowed(string id)
        {
            IConnectorProvider provider;
            if(!connectorWritable || !connectorRegistry.TryGetValue(id,out provider) || !toolsRouter.Allowed(provider.Manifest.Permission))return false;
            var grant=GetConnectorGrant(id);
            return grant!=null && connectorFence.Allows(id,grant.Generation) && grant.Active(DateTime.UtcNow) && provider.ValidScope(grant.Scope);
        }
        bool SaveConnections()
        {
            try{LocalJson.Write(connectorFile,connectorProfile);return true;}
            catch(IOException){connectorWritable=false;}
            catch(UnauthorizedAccessException){connectorWritable=false;}
            return false;
        }
        async Task<ConnectorReply> ReadConnector(string id,string query,string origin,CancellationToken outer)
        {
            if(!ConnectorAllowed(id))return ConnectorReply.Denied(connectorWritable?"Autoriza primero el alcance en Conexiones.":"No se pudo asegurar el registro. Las conexiones están bloqueadas.");
            if(connectorRunning.ContainsKey(id))return ConnectorReply.Denied("La conexión ya está en uso.");
            var provider=connectorRegistry[id];
            var permit=GetConnectorGrant(id);
            var tokenVault=new CredentialVault(store.Folder,id);
            if(permit.LastCheck.ToUniversalTime().Date!=DateTime.UtcNow.Date)permit.Used=0;
            if(permit.Used>=Math.Max(1,Math.Min(100,permit.Limit)))return ConnectorReply.Denied("La conexión alcanzó su límite diario.");
            permit.Used++;permit.LastCheck=DateTime.UtcNow;permit.Health="Comprobación en curso";
            SaveConnections();
            if(!connectorWritable)return ConnectorReply.Denied("El registro de conexiones no está disponible.");
            var owned=CancellationTokenSource.CreateLinkedTokenSource(outer);
            var remaining=permit.Until-DateTime.UtcNow;
            if(remaining<=TimeSpan.Zero){owned.Dispose();return ConnectorReply.Denied("La autorización venció.");}
            owned.CancelAfter(Math.Max(1,(int)Math.Min(remaining.TotalMilliseconds,Math.Max(2,Math.Min(20,permit.Timeout))*1000)));
            connectorRunning[id]=owned;
            ConnectorReply result;
            try
            {
                string secret=provider.Manifest.Local || !tokenVault.Exists?null:tokenVault.Read();
                result=await provider.Read(LocalJson.Clone(permit),query,secret,owned.Token);
                if(owned.IsCancellationRequested || !ConnectorAllowed(id) || GetConnectorGrant(id)!=permit)
                    result=ConnectorReply.Denied("La conexión fue cancelada o revocada.");
            }
            catch(OperationCanceledException){result=ConnectorReply.Denied("La consulta se canceló o agotó su tiempo.");}
            catch(Exception){result=ConnectorReply.Denied("El servicio no respondió en el formato esperado.");}
            finally {connectorRunning.Remove(id);owned.Dispose();}
            if(GetConnectorGrant(id)==permit)
            {permit.Health=result.Success?"Lectura verificada":"Lectura bloqueada o fallida";SaveConnections();}
            toolsRouter.Audit(provider.Manifest.Permission,origin,"lectura",result.Success?"verificada":"bloqueada");
            return result;
        }
        bool TryConnectorText(string text,bool spoken=false)
        {
            var match=System.Text.RegularExpressions.Regex.Match(text,@"^(?:bali[,\s]+)?(?:busca|consulta)\s+en\s+(obsidian|onedrive)\s+(.{2,180})$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if(!match.Success)return false;
            ReportConnectorText(match.Groups[1].Value.ToLowerInvariant(),match.Groups[2].Value,spoken);
            return true;
        }
        async void ReportConnectorText(string id,string query,bool spoken)
        {
            SetDialogueStatus(null,"Buscando en la carpeta autorizada…");
            var origin=spoken?"voz":TypedOrigin;
            var owner=routedTurn??dialogue.Find(origin);
            using(var cancellation=new CancellationTokenSource())
            {
                if(owner!=null){owner.Own(cancellation,"Conexión de lectura");owner.Phase=DialoguePhase.Executing;}
                var result=await ReadConnector(id,query,origin,cancellation.Token);
                if(owner!=null){owner.Release(cancellation);if(owner.Phase!=DialoguePhase.Cancelled)owner.Phase=result.Success?DialoguePhase.Complete:DialoguePhase.Error;}
                if(cancellation.IsCancellationRequested)return;
            if(spoken && !floatingActive)return;
            lastSpoken=result.Text;
            AddLine("assistant",result.Text,true);RefreshTranscript();SetDialogueStatus(null,result.Text);
            if(spoken || (origin=="chat"?settings.Experience.CompactResponse!=0:settings.Voice))Play(SpokenQuestion.ForSpeech(result.Text.Length>350?result.Text.Substring(0,350):result.Text));
            }
        }
        void BuildConnectionsPage(Panel page)
        {
            Heading(page,"Conexiones de lectura");
            var status=Label("");page.Children.Add(status);
            var providers=connectorRegistry.Values.OrderBy(x=>x.Manifest.Name).ToArray();
            var chooser=Choice(page,"Servicio",providers.Select(x=>x.Manifest.Name).ToArray());
            var scope=Field(page,"Destino autorizado");var scopeLabel=(TextBlock)page.Children[page.Children.Count-2];
            var operation=Field(page,"Consulta");var operationLabel=(TextBlock)page.Children[page.Children.Count-2];
            var quota=Field(page,"Límite diario (1 a 100)");var timeout=Field(page,"Tiempo máximo (2 a 20 segundos)");
            var credential=new PasswordBox{MaxLength=8192,MinHeight=36,Margin=new Thickness(0,5,0,8)};
            var tokenLabel=Label("Token de lectura");page.Children.Add(tokenLabel);page.Children.Add(credential);
            System.Windows.Automation.AutomationProperties.SetName(credential,"Token de lectura");
            var text=new TextBox{IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=185,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            string selectedPath=null,selectedId=null;
            Func<IConnectorProvider> selected=()=>chooser.SelectedIndex<0?null:providers[chooser.SelectedIndex];
            Action describe=()=>
            {
                var item=selected();if(item==null)return;
                var grant=GetConnectorGrant(item.Manifest.Id);
                string hint=item.Manifest.Local?"Selecciona una carpeta autorizada.":item.Manifest.Id=="github"?"Repositorio en formato propietario/nombre. Operaciones: incidencias, pull requests, actividad o documentacion.":
                    item.Manifest.Id=="graph"?"Alcance correo o calendario. Requiere un token delegado de una aplicación autorizada.":item.Manifest.Id=="mcp"?
                    "Alcance github-readonly. Descubrimiento de herramientas del servidor oficial.":"URL HTTPS de un endpoint de lectura permitido de api.github.com.";
                if(!connectorWritable){status.Text="Las conexiones están bloqueadas porque el registro no se pudo guardar.";return;}
                if(grant!=null && !connectorFence.Allows(item.Manifest.Id,grant.Generation))
                {status.Text="La autorización anterior está revocada. Puedes volver a autorizar este alcance.";return;}
                status.Text=item.Manifest.Auth+" · "+(grant==null?"Sin configurar":grant.Active(DateTime.UtcNow)?
                    "Permiso vigente hasta "+grant.Until.ToLocalTime().ToString("g")+" · "+grant.Health+" · "+grant.LastCheck.ToLocalTime().ToString("g"):
                    "Permiso vencido")+". "+hint;
            };
            chooser.SelectionChanged+=(s,e)=>
            {
                credential.Clear();text.Clear();selectedPath=null;selectedId=null;
                var item=selected();if(item==null)return;
                var grant=GetConnectorGrant(item.Manifest.Id);
                scope.Text=grant==null?(item.Manifest.Id=="mcp"?"github-readonly":""):grant.Scope;
                quota.Text=(grant==null?12:grant.Limit).ToString();timeout.Text=(grant==null?8:grant.Timeout).ToString();
                describe();
            };
            chooser.SelectedIndex=0;
            if(String.IsNullOrEmpty(quota.Text)){quota.Text="12";timeout.Text="8";describe();}
            var actions=new WrapPanel();page.Children.Add(actions);
            ActionButton(actions,"Elegir carpeta",()=>
            {
                var item=selected();if(item==null || !item.Manifest.Local)return;
                using(var dialog=new Forms.FolderBrowserDialog{ShowNewFolderButton=false})
                    if(dialog.ShowDialog()==Forms.DialogResult.OK)scope.Text=dialog.SelectedPath;
            });
            ActionButton(actions,"Autorizar lectura",()=>
            {
                var item=selected();int limit,seconds;
                if(!connectorWritable || item==null || !item.ValidScope(scope.Text.Trim()) || !Int32.TryParse(quota.Text,out limit) ||
                    !Int32.TryParse(timeout.Text,out seconds) || limit<1 || limit>100 || seconds<2 || seconds>20)
                {status.Text="Revisa alcance, cuota, tiempo máximo y disponibilidad del perfil.";return;}
                if(MessageBox.Show(panel,"¿Autorizar este alcance de solo lectura durante 30 días?","Autorizar conexión",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                string id=item.Manifest.Id;CancellationTokenSource running;
                if(connectorRunning.TryGetValue(id,out running))running.Cancel();
                try
                {
                    var vault=new CredentialVault(store.Folder,id);
                    var former=GetConnectorGrant(id);
                    var generation=connectorFence.Advance(id);
                    if(generation==null){status.Text="No se pudo asegurar la autorización. El proveedor permanece bloqueado.";return;}
                    if(!item.Manifest.Local && credential.Password.Length>0)vault.Store(credential.Password);
                    else if(former!=null && !String.Equals(former.Scope,scope.Text.Trim(),StringComparison.Ordinal))vault.Delete();
                    connectorProfile.Grants.RemoveAll(g=>g!=null && g.Id==id);
                    var grant=new ConnectorGrant{Id=id,Generation=generation,Scope=scope.Text.Trim(),Until=DateTime.UtcNow.AddDays(30),Health="Sin comprobar",
                        Timeout=seconds,Limit=limit,LastCheck=DateTime.UtcNow,Used=former!=null && former.LastCheck.Date==DateTime.UtcNow.Date?former.Used:0};
                    connectorProfile.Grants.Add(grant);SaveConnections();describe();
                }
                catch(Exception){status.Text="No pude proteger la credencial o guardar el permiso.";}
                finally{credential.Clear();}
            });
            ActionButton(actions,"Consultar",async ()=>
            {
                var item=selected();if(item==null)return;
                if(item.Manifest.Local && String.IsNullOrWhiteSpace(operation.Text)){status.Text="Escribe un término de búsqueda.";return;}
                var id=item.Manifest.Id;status.Text="Lectura en curso…";
                var result=await ReadConnector(id,operation.Text.Trim().ToLowerInvariant(),"panel",CancellationToken.None);
                if(selected()!=item)return;
                text.Text=result.Text;selectedPath=result.NotePath;selectedId=id;describe();
            });
            ActionButton(actions,"Cancelar",()=>
            {var item=selected();CancellationTokenSource current;if(item!=null && connectorRunning.TryGetValue(item.Manifest.Id,out current))current.Cancel();});
            ActionButton(actions,"Revocar y desconectar",()=>
            {
                var item=selected();if(item==null)return;
                var id=item.Manifest.Id;CancellationTokenSource current;
                if(connectorRunning.TryGetValue(id,out current))current.Cancel();
                var tombstone=connectorFence.Advance(id);
                connectorProfile.Grants.RemoveAll(g=>g!=null && g.Id==id);
                bool saved=connectorWritable && SaveConnections();
                bool secretRemoved=true;
                try{new CredentialVault(store.Folder,id).Delete();}
                catch(IOException){secretRemoved=false;}
                catch(UnauthorizedAccessException){secretRemoved=false;}
                credential.Clear();text.Clear();selectedPath=null;
                if(tombstone==null && !saved)status.Text="Revocación sin confirmar en disco. El proveedor está bloqueado en esta sesión; vuelve a revocar antes de reiniciar.";
                else if(!secretRemoved)status.Text="Permiso revocado. Windows no pudo eliminar el token cifrado.";
                else status.Text="Permiso revocado y conexión desconectada.";
            });
            ActionButton(actions,"Abrir coincidencia única",()=>
            {
                if(String.IsNullOrEmpty(selectedPath) || !ConnectorAllowed(selectedId) || !DesktopPaths.Local(selectedPath) ||
                    !DesktopPaths.Under(GetConnectorGrant(selectedId).Scope,selectedPath))return;
                try
                {
                    if(selectedId=="obsidian")Process.Start(new ProcessStartInfo("obsidian://open?path="+Uri.EscapeDataString(selectedPath)){UseShellExecute=true});
                    else if(new[]{".pdf",".txt",".md",".docx",".csv",".xlsx",".png",".jpg"}.Contains(Path.GetExtension(selectedPath).ToLowerInvariant()))
                        Process.Start(new ProcessStartInfo(selectedPath){UseShellExecute=true});
                }
                catch(Exception){status.Text="Windows no pudo abrir el archivo con su aplicación asociada.";}
            });
            page.Children.Add(text);
        }
    }
}
