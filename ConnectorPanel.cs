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
                new RestReadConnector("github","GitHub"),new RestReadConnector("graph","Calendario Microsoft"),
                new RestReadConnector("graph-mail","Correo Outlook"),new RestReadConnector("graph-drive","OneDrive remoto"),new RestReadConnector("rest","REST de lectura"),
                new WebReferenceConnector(),new BraveWebConnector(),new CustomApiConnector("api","API personalizada"),
                new CustomApiConnector("finance","API financiera"),new McpDiscoveryConnector()}.ToDictionary(p=>p.Manifest.Id);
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
            if(provider is CustomApiConnector && !CustomApiConnector.AllowsRequest(permit,query))
                return ConnectorReply.Denied("Esta API solo admite «leer» con los campos y endpoint configurados.");
            var tokenVault=new CredentialVault(store.Folder,id);
            if(permit.CredentialUntil!=DateTime.MinValue && permit.CredentialUntil<=DateTime.UtcNow)
                return ConnectorReply.Denied("Conexión caducada. Autoriza de nuevo en el Centro de conexiones.");
            if((id.StartsWith("graph",StringComparison.Ordinal) || id=="mcp" || id=="brave") && !tokenVault.Exists)
                return ConnectorReply.Denied("Requiere autorización delegada del servicio.");
            if(permit.LastCheck.ToUniversalTime().Date!=DateTime.UtcNow.Date)permit.Used=0;
            if(permit.Used>=Math.Max(1,Math.Min(id=="brave"?15:100,permit.Limit)))return ConnectorReply.Denied("La conexión alcanzó su límite diario.");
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
            {
                permit.Health=result.Success?"Lectura verificada":result.Text;
                if(result.Success)permit.VerifiedAt=DateTime.UtcNow;
                if(!SaveConnections())result=ConnectorReply.Denied("El registro no se pudo guardar. Las conexiones quedan bloqueadas.");
            }
            toolsRouter.Audit(provider.Manifest.Permission,origin,"lectura",result.Success?"verificada":"bloqueada");
            return result;
        }
        void BuildConnectionsPage(Panel page)
        {
            Heading(page,"Centro de conexiones");
            page.Children.Add(Label("Elige un servicio y autoriza el alcance. Las lecturas muestran su procedencia."));
            var cards=new WrapPanel{Margin=new Thickness(0,4,0,9)};page.Children.Add(cards);
            var editor=(Panel)ContextSection(page,"Configurar conexión").Content;
            var status=Label("");editor.Children.Add(status);
            var providers=connectorRegistry.Values.OrderBy(x=>x.Manifest.Name).ToArray();
            var chooser=Choice(editor,"Servicio",providers.Select(x=>x.Manifest.Name).ToArray());
            var scope=Field(editor,"Destino autorizado");
            var operation=Field(editor,"Operación o término");
            var quota=Field(editor,"Límite diario (1 a 100)");var timeout=Field(editor,"Tiempo máximo (2 a 20 segundos)");
            var exclusions=Field(editor,"Rutas excluidas, separadas con |");
            var exclusionsLabel=(FrameworkElement)editor.Children[editor.Children.Count-2];
            var apiOptions=new StackPanel();editor.Children.Add(apiOptions);
            var serviceName=Field(apiOptions,"Nombre del servicio");
            var fields=Field(apiOptions,"Campos JSON permitidos, separados por coma");
            var graphIdentity=new StackPanel();editor.Children.Add(graphIdentity);
            var clientId=Field(graphIdentity,"Id de aplicación pública propia de Bali Desktop");
            var authority=Field(graphIdentity,"Tenant de Entra");
            authority.Text="common";
            var include=new CheckBox{Content="Incluir en respuestas de agenda o resumen",Foreground=ink,Margin=new Thickness(0,4,0,7)};
            graphIdentity.Children.Add(include);
            var credential=new PasswordBox{MaxLength=8192,MinHeight=36,Margin=new Thickness(0,5,0,8)};
            var tokenLabel=Label("Token de lectura");editor.Children.Add(tokenLabel);editor.Children.Add(credential);
            System.Windows.Automation.AutomationProperties.SetName(credential,"Token de lectura");
            var text=new TextBox{IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=185,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            ConnectorReply last=null;string selectedId=null,selectedGeneration=null;
            var cardStatuses=new Dictionary<string,TextBlock>();
            Func<IConnectorProvider> selected=()=>chooser.SelectedIndex<0?null:providers[chooser.SelectedIndex];
            Action describe=()=>
            {
                var item=selected();if(item==null)return;
                var grant=GetConnectorGrant(item.Manifest.Id);
                foreach(var row in cardStatuses)row.Value.Text=ConnectionState(row.Key);
                string hint=item.Manifest.Local?"Agrega hasta cinco carpetas locales. Filtros: ext:pdf y desde:AAAA-MM-DD.":
                    item.Manifest.Id=="github"?"Propietario/nombre. Prueba repositorio, ramas, commits, releases, tags, incidencias, pull requests, readme o archivo RUTA.":
                    item.Manifest.Id.StartsWith("graph",StringComparison.Ordinal)?"OAuth delegado de una aplicación Entra independiente. Revisa el permiso antes de conectar.":
                    item.Manifest.Id=="mcp"?"Prueba el catálogo o autoriza github-readonly propietario/repositorio para leer un archivo.":
                    item is CustomApiConnector?"Endpoint HTTPS exacto, nombre y campos JSON. Una consulta explícita por vez.":
                    item.Manifest.Id=="brave"?"Búsqueda general opcional. Requiere tu propia clave y plan API. Máximo 15 peticiones al día.":
                    item.Manifest.Id=="web"?"Wikipedia en español. El término se envía a Wikipedia.":"URL HTTPS exacta de un endpoint GitHub aprobado.";
                if(!connectorWritable){status.Text="Las conexiones están bloqueadas porque el registro no se pudo guardar.";return;}
                if(grant!=null && !connectorFence.Allows(item.Manifest.Id,grant.Generation))
                {status.Text="La autorización anterior está revocada. Puedes volver a autorizar este alcance.";return;}
                status.Text=ConnectionState(item.Manifest.Id)+" · "+item.Manifest.Auth+". "+hint+
                    (grant!=null && grant.VerifiedAt!=DateTime.MinValue?" Última lectura correcta: "+grant.VerifiedAt.ToLocalTime().ToString("g")+".":"");
            };
            chooser.SelectionChanged+=(s,e)=>
            {
                credential.Clear();text.Clear();last=null;selectedId=null;selectedGeneration=null;
                var item=selected();if(item==null)return;
                var grant=GetConnectorGrant(item.Manifest.Id);
                string id=item.Manifest.Id;
                scope.Text=grant==null?DefaultConnectorScope(id):grant.Scope;
                apiOptions.Visibility=item is CustomApiConnector?Visibility.Visible:Visibility.Collapsed;
                serviceName.Text=grant==null?"":grant.ServiceName??"";
                fields.Text=grant==null?"":grant.ResponseFields??"";
                exclusions.Text=grant==null?"":grant.Exclusions??"";
                var local=item.Manifest.Local?Visibility.Visible:Visibility.Collapsed;
                exclusions.Visibility=exclusionsLabel.Visibility=local;
                include.IsChecked=grant!=null && grant.IncludeInBriefing;
                graphIdentity.Visibility=id.StartsWith("graph",StringComparison.Ordinal)?Visibility.Visible:Visibility.Collapsed;
                credential.Visibility=tokenLabel.Visibility=item.Manifest.Local || id=="web" || id.StartsWith("graph",StringComparison.Ordinal)?
                    Visibility.Collapsed:Visibility.Visible;
                operation.Text=DefaultConnectorOperation(id);
                quota.Text=(grant==null?12:grant.Limit).ToString();timeout.Text=(grant==null?8:grant.Timeout).ToString();
                describe();
            };
            chooser.SelectedIndex=0;
            if(String.IsNullOrEmpty(quota.Text)){quota.Text="12";timeout.Text="8";describe();}
            var actions=new WrapPanel();editor.Children.Add(actions);
            Action selectEditor=()=>{
                var expander=(Expander)page.Children.OfType<Expander>().First(x=>x.Content==editor);
                expander.IsExpanded=true;expander.BringIntoView();scope.Focus();
            };
            ActionButton(actions,"Agregar carpeta",()=>
            {
                var item=selected();if(item==null || !item.Manifest.Local)return;
                using(var dialog=new Forms.FolderBrowserDialog{ShowNewFolderButton=false})
                    if(dialog.ShowDialog()==Forms.DialogResult.OK)scope.Text=String.IsNullOrWhiteSpace(scope.Text)?dialog.SelectedPath:scope.Text+"|"+dialog.SelectedPath;
            });
            Action authorize=()=>
            {
                var item=selected();int limit,seconds;
                if(!connectorWritable || item==null || !item.ValidScope(scope.Text.Trim()) || !Int32.TryParse(quota.Text,out limit) ||
                    !Int32.TryParse(timeout.Text,out seconds) || limit<1 || limit>100 || seconds<2 || seconds>20 ||
                    item is CustomApiConnector && !CustomApiConnector.ValidDefinition(serviceName.Text.Trim(),fields.Text))
                {status.Text="Revisa alcance, cuota, tiempo máximo y disponibilidad del perfil.";return;}
                if(MessageBox.Show(panel,item.Manifest.Id=="brave"?"¿Autorizar búsquedas explícitas durante 30 días? Verifica primero tus créditos y límites del proveedor.":"¿Autorizar este alcance de solo lectura durante 30 días?","Autorizar conexión",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                string id=item.Manifest.Id;
                string excluded;
                try{excluded=item.Manifest.Local?NormalizeExclusions(exclusions.Text):null;}
                catch(ArgumentException){status.Text="Usa rutas relativas exactas para excluir archivos o carpetas.";return;}
                CancellationTokenSource running;
                if(connectorRunning.TryGetValue(id,out running))running.Cancel();
                try
                {
                    var vault=new CredentialVault(store.Folder,id);
                    var former=GetConnectorGrant(id);
                    var generation=connectorFence.Advance(id);
                    if(generation==null){status.Text="No se pudo asegurar la autorización. El proveedor permanece bloqueado.";return;}
                    if(!item.Manifest.Local && credential.Password.Length>0)vault.Store(credential.Password);
                    else if(former==null || !String.Equals(former.Scope,scope.Text.Trim(),StringComparison.Ordinal))vault.Delete();
                    connectorProfile.Grants.RemoveAll(g=>g!=null && g.Id==id);
                    var grant=new ConnectorGrant{Id=id,Generation=generation,Scope=scope.Text.Trim(),Until=DateTime.UtcNow.AddDays(30),Health="Sin comprobar",
                        Exclusions=excluded,ServiceName=item is CustomApiConnector?serviceName.Text.Trim():null,
                        ResponseFields=item is CustomApiConnector?fields.Text.Trim():null,IncludeInBriefing=id.StartsWith("graph",StringComparison.Ordinal) && include.IsChecked==true,
                        CredentialUntil=former!=null && former.Scope==scope.Text.Trim()?former.CredentialUntil:DateTime.MinValue,
                        Timeout=seconds,Limit=limit,LastCheck=DateTime.UtcNow,Used=former!=null && former.LastCheck.Date==DateTime.UtcNow.Date?former.Used:0};
                    connectorProfile.Grants.Add(grant);SaveConnections();describe();
                }
                catch(Exception){status.Text="No pude proteger la credencial o guardar el permiso.";}
                finally{credential.Clear();}
            };
            ActionButton(actions,"Guardar autorización",authorize);
            ActionButton(actions,"Iniciar sesión en Microsoft",async ()=>{
                var item=selected();if(item==null || !item.Manifest.Id.StartsWith("graph",StringComparison.Ordinal)){
                    status.Text="Elige una tarjeta de Microsoft.";return;
                }
                var id=item.Manifest.Id;
                var grant=GetConnectorGrant(id);
                if(grant==null || !ConnectorAllowed(id) || grant.Scope!=scope.Text.Trim()){
                    status.Text="Guarda primero la autorización del alcance.";return;
                }
                string app=clientId.Text.Trim(),tenant=authority.Text.Trim().ToLowerInvariant();
                if(!GraphDesktop.ValidIdentity(app,tenant)){status.Text="Introduce el identificador y tenant de la app Entra independiente.";return;}
                if(connectorRunning.ContainsKey(id)){status.Text="Hay una conexión en curso para este servicio.";return;}
                var cancel=new CancellationTokenSource();
                connectorRunning[id]=cancel;
                try{
                    var token=await GraphDesktop.Authorize(app,tenant,grant.Scope,(code,link)=>Dispatcher.InvokeAsync(()=>{
                        cancel.Token.ThrowIfCancellationRequested();
                        if(MessageBox.Show(panel,"Microsoft mostrará el consentimiento. Escribe este código en el navegador: "+code+
                            "\n¿Abrir el navegador del sistema?",item.Manifest.Name,MessageBoxButton.YesNo)!=MessageBoxResult.Yes){
                            cancel.Cancel();return;
                        }
                        Process.Start(new ProcessStartInfo(link.AbsoluteUri){UseShellExecute=true});
                        status.Text="Esperando confirmación en Microsoft.";
                    }).Task,cancel.Token);
                    if(!cancel.IsCancellationRequested && GetConnectorGrant(id)==grant && ConnectorAllowed(id)){
                        var generation=connectorFence.Advance(id);
                        if(generation==null){status.Text="No pude proteger el nuevo permiso de Microsoft.";return;}
                        new CredentialVault(store.Folder,id).Store(token.access_token);
                        grant.Generation=generation;
                        grant.CredentialUntil=DateTime.UtcNow.AddSeconds(Math.Min(86400,token.expires_in)-30);
                        grant.VerifiedAt=DateTime.MinValue;grant.Health="Autorización recibida";
                        if(SaveConnections())describe();
                        else status.Text="La autorización no se pudo guardar. El servicio queda bloqueado.";
                    }
                }catch(OperationCanceledException){status.Text="Autorización cancelada o vencida.";}
                catch(Exception){status.Text="Microsoft no completó la autorización. Revisa el tenant, el flujo público y el consentimiento.";}
                finally{connectorRunning.Remove(id);cancel.Dispose();}
            });
            Func<bool,Task> test=async defaultOperation=>
            {
                var item=selected();if(item==null)return;
                if(item.Manifest.Local && !defaultOperation && String.IsNullOrWhiteSpace(operation.Text)){status.Text="Escribe un término de búsqueda.";return;}
                var id=item.Manifest.Id;status.Text="Lectura en curso…";
                var input=defaultOperation?DefaultConnectorOperation(id):operation.Text.Trim();
                var result=await ReadConnector(id,input,"panel",CancellationToken.None);
                if(selected()!=item)return;
                text.Text=result.Display;last=result;selectedId=id;
                var current=GetConnectorGrant(id);selectedGeneration=current==null?null:current.Generation;
                describe();
            };
            ActionButton(actions,"Consultar",async ()=>await test(false));
            ActionButton(actions,"Cancelar",()=>
            {var item=selected();CancellationTokenSource current;if(item!=null && connectorRunning.TryGetValue(item.Manifest.Id,out current))current.Cancel();});
            Action revoke=()=>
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
                credential.Clear();text.Clear();last=null;describe();
                if(tombstone==null && !saved)status.Text="Revocación sin confirmar en disco. El proveedor está bloqueado en esta sesión; vuelve a revocar antes de reiniciar.";
                else if(!secretRemoved)status.Text="Permiso revocado. Windows no pudo eliminar el token cifrado.";
                else status.Text="Permiso revocado y conexión desconectada.";
            };
            ActionButton(actions,"Revocar y desconectar",revoke);
            ActionButton(actions,"Abrir fuente",()=>
            {if(last!=null)OpenConnectorSource(selectedId,selectedGeneration,last);});
            editor.Children.Add(text);
            foreach(var item in providers)
            {
                var provider=item;var id=provider.Manifest.Id;
                var card=new StackPanel{Margin=new Thickness(12),Width=255};
                var frame=new Border{Child=card,CornerRadius=new CornerRadius(9),Margin=new Thickness(0,0,8,8),
                    Background=button,BorderBrush=ink,BorderThickness=new Thickness(.35)};
                cards.Children.Add(frame);
                var title=Label(ConnectorGlyph(id)+"  "+provider.Manifest.Name,15);
                title.FontWeight=FontWeights.SemiBold;card.Children.Add(title);
                card.Children.Add(Label(ConnectorCategory(id)+" · "+ConnectorDescription(id),12));
                var state=Label(ConnectionState(id),13);card.Children.Add(state);cardStatuses.Add(id,state);
                var buttons=new WrapPanel();card.Children.Add(buttons);
                Action select=()=>{chooser.SelectedItem=provider.Manifest.Name;selectEditor();};
                ActionButton(buttons,"Conectar",select);
                ActionButton(buttons,"Configurar",select);
                ActionButton(buttons,"Probar conexión",async ()=>{select();await test(true);});
                ActionButton(buttons,"Desconectar",()=>{
                    select();
                    if(MessageBox.Show(panel,"¿Revocar el permiso y desconectar "+provider.Manifest.Name+"?",
                        "Desconectar",MessageBoxButton.YesNo)==MessageBoxResult.Yes)revoke();
                });
            }
            BuildSkillsControl(page);
            describe();
        }

        static string DefaultConnectorScope(string id)
        {
            switch(id)
            {
                case "github":return "BalamAlf/bali-desktop";
                case "graph":return "calendario";
                case "graph-mail":return "correo";
                case "graph-drive":return "onedrive";
                case "mcp":return "github-readonly";
                case "web":return "es.wikipedia.org";
                case "brave":return "api.search.brave.com";
                default:return "";
            }
        }

        static string DefaultConnectorOperation(string id)
        {
            switch(id){
                case "github":return "repositorio";
                case "obsidian":case "onedrive":return "";
                case "web":return "México";
                case "brave":return "México";
                default:return "";
            }
        }

        string ConnectionState(string id)
        {
            if(!connectorWritable)return "Desactivado · almacenamiento no disponible";
            var grant=GetConnectorGrant(id);
            if(grant==null)return id=="mcp"?"Experimental · no conectado":"Disponible · no conectado";
            if(!connectorFence.Allows(id,grant.Generation))return "No conectado · revocado";
            if(!grant.Active(DateTime.UtcNow) || grant.CredentialUntil!=DateTime.MinValue && grant.CredentialUntil<=DateTime.UtcNow)
                return "Conexión caducada";
            if(connectorRunning.ContainsKey(id))return "Consulta o autorización en curso";
            if(!toolsRouter.Allowed(connectorRegistry[id].Manifest.Permission))return "Permisos insuficientes";
            var status=grant.Health??"";
            if(status.Contains("HTTP 401"))return "Requiere autorización";
            if(status.Contains("HTTP 403"))return "Permisos insuficientes o cuota del servicio";
            if(status=="Lectura verificada" && grant.VerifiedAt>DateTime.UtcNow.AddDays(-1))
                return id=="mcp"?"Experimental · catálogo verificado":"Conectado · lectura verificada";
            if(status.Length>0 && status!="Lectura verificada" && status!="Sin comprobar" && status!="Autorización recibida" &&
                status!="Comprobación en curso")
                return "Error · "+status.Substring(0,Math.Min(110,status.Length));
            return "Requiere autorización o prueba de lectura";
        }

        static string ConnectorCategory(string id)
        {
            switch(id){
                case "graph":case "graph-mail":return "Productividad";
                case "obsidian":case "onedrive":case "graph-drive":return "Documentos y conocimiento";
                case "github":return "Desarrollo";
                case "rest":case "api":case "finance":return "API personalizadas";
                case "mcp":return "MCP";
                default:return "Servicios personales";
            }
        }

        static string ConnectorGlyph(string id)
        {
            switch(id){
                case "graph":return "▦";
                case "graph-mail":return "✉";
                case "obsidian":case "onedrive":return "▤";
                case "github":return "⌘";
                case "mcp":return "◇";
                default:return "◎";
            }
        }

        static string ConnectorDescription(string id)
        {
            switch(id){
                case "graph":return "Eventos por fecha";
                case "graph-mail":return "Bandeja y filtros";
                case "obsidian":return "Notas y referencias";
                case "onedrive":return "Archivos del equipo";
                case "graph-drive":return "Metadatos y vínculos de archivos en línea";
                case "github":return "Repositorios y versiones";
                case "mcp":return "Descubrimiento supervisado";
                case "rest":case "api":case "finance":return "GET exacto";
                case "brave":return "Búsqueda general y fuentes";
                default:return "Referencias enciclopédicas";
            }
        }

        static string NormalizeExclusions(string input)
        {
            if(input.Length>640)throw new ArgumentException("Exclusiones demasiado largas.");
            var entries=input.Split('|').Select(x=>x.Trim().Replace('/','\\')).Where(x=>x.Length>0).ToArray();
            if(entries.Any(x=>x.StartsWith("\\",StringComparison.Ordinal) || x.IndexOfAny(new[]{':','*','?'})>=0 ||
                x.Split('\\').Any(part=>part=="." || part==".." || part.Length==0)))
                throw new ArgumentException("Exclusión no válida.");
            return String.Join("|",entries.Distinct(StringComparer.OrdinalIgnoreCase));
        }
    }
}