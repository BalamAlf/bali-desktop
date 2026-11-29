using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BaliDesktop
{
    [DataContract] sealed class ConnectorGrant
    {
        [DataMember] public string Id, Scope, Generation;
        [DataMember] public DateTime Until, LastCheck;
        [DataMember] public string Health;
        [DataMember] public int Limit=12, Timeout=8, Used;
        public bool Active(DateTime utc){return Until>utc && !String.IsNullOrWhiteSpace(Scope);}
    }
    [DataContract] sealed class ConnectorProfile
    {
        [DataMember] public List<ConnectorGrant> Grants=new List<ConnectorGrant>();
    }
    sealed class ConnectorManifest
    {
        public readonly string Id, Name, Auth, Permission;
        public readonly bool Local;
        public ConnectorManifest(string id,string name,string auth,bool local)
        {Id=id;Name=name;Auth=auth;Local=local;Permission="conexion-"+id;}
    }
    sealed class ConnectorReply
    {
        public bool Success;
        public string Text, NotePath;
        public static ConnectorReply Denied(string text){return new ConnectorReply{Text=text};}
    }
    interface IConnectorProvider
    {
        ConnectorManifest Manifest {get;}
        bool ValidScope(string scope);
        Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token);
    }
    sealed class LocalNotesConnector : IConnectorProvider
    {
        public ConnectorManifest Manifest {get;private set;}
        readonly bool markdown;
        public LocalNotesConnector(bool markdown)
        {
            this.markdown=markdown;
            Manifest=new ConnectorManifest(markdown?"obsidian":"onedrive",markdown?"Obsidian":"OneDrive sincronizado",
                "Selección local de carpeta",true);
        }
        public bool ValidScope(string scope)
        {
            return !String.IsNullOrWhiteSpace(scope) && Directory.Exists(scope) && DesktopPaths.Local(scope) &&
                !String.Equals(Path.GetPathRoot(scope).TrimEnd('\\'),scope.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);
        }
        public Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {return Task.Run(()=>Search(grant.Scope,input,token),token);}
        ConnectorReply Search(string root,string input,CancellationToken token)
        {
            if(!ValidScope(root))return ConnectorReply.Denied("La carpeta autorizada no está disponible.");
            var terms=Regex.Split((input??"").Trim(),@"\s+").Where(x=>x.Length>=2).Take(8).ToArray();
            if(terms.Length==0)return ConnectorReply.Denied("Escribe al menos una palabra para buscar.");
            var folders=new Queue<Tuple<string,int>>();folders.Enqueue(Tuple.Create(root,0));
            var matches=new List<string>();var paths=new List<string>();
            int scanned=0,visited=0;
            while(folders.Count>0 && scanned<400 && visited++<100 && matches.Count<10)
            {
                var item=folders.Dequeue();
                token.ThrowIfCancellationRequested();
                try
                {
                    foreach(var file in Directory.EnumerateFiles(item.Item1).Take(401-scanned))
                    {
                        token.ThrowIfCancellationRequested();
                        scanned++;
                        if(!DesktopPaths.Local(file))continue;
                        var extension=Path.GetExtension(file);
                        if(markdown && !extension.Equals(".md",StringComparison.OrdinalIgnoreCase))continue;
                        var name=Path.GetFileNameWithoutExtension(file);
                        string details="";
                        if(markdown && new FileInfo(file).Length<=131072)
                        {
                            using(var reader=new StreamReader(file,Encoding.UTF8,true))
                            {
                                var chars=new char[12000];
                                int count=reader.ReadBlock(chars,0,chars.Length);
                                details=new string(chars,0,count);
                            }
                        }
                        if(!terms.All(t=>(name+" "+details).IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0))continue;
                        var title=Regex.Match(details,@"(?m)^#\s+([^\r\n]{1,125})");
                        var excerpt=details.Split('\n').Where(line=>terms.Any(t=>line.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0) &&
                            !VisualText.HasSensitiveContent(line) && !MemoryBook.LooksSensitive(line)).Select(line=>line.Trim()).FirstOrDefault();
                        string label=VisualText.LocalDisplay(title.Success?title.Groups[1].Value:name);
                        if(String.IsNullOrWhiteSpace(label))continue;
                        string relative=file.Substring(root.TrimEnd('\\').Length).TrimStart('\\');
                        var references=Regex.Matches(details,@"\[\[([^\]|\r\n]{1,70})(?:\|[^\]\r\n]+)?\]\]").Cast<Match>().Select(m=>m.Groups[1].Value)
                            .Concat(Regex.Matches(details,@"(?<!\w)#[\p{L}\p{N}_/-]{2,35}").Cast<Match>().Select(m=>m.Value))
                            .Distinct(StringComparer.OrdinalIgnoreCase).Take(5).Where(x=>!VisualText.HasSensitiveContent(x)).ToArray();
                        matches.Add(label+" · "+relative+(String.IsNullOrWhiteSpace(excerpt)?"":"\n"+excerpt.Substring(0,Math.Min(200,excerpt.Length)))+
                            (references.Length==0?"":"\nReferencias: "+String.Join(", ",references)));
                        paths.Add(file);
                        if(matches.Count>=10)break;
                    }
                    if(item.Item2<5)
                        foreach(var child in Directory.EnumerateDirectories(item.Item1).Take(100))
                            if(folders.Count<100 && !Path.GetFileName(child).StartsWith(".",StringComparison.Ordinal) && DesktopPaths.Local(child))
                                folders.Enqueue(Tuple.Create(child,item.Item2+1));
                }
                catch(IOException){}
                catch(UnauthorizedAccessException){}
            }
            return new ConnectorReply{Success=true,Text=matches.Count==0?"No encontré coincidencias en la búsqueda acotada.":String.Join("\n\n",matches),
                NotePath=paths.Count==1?paths[0]:null};
        }
    }
    sealed class RestReadConnector : IConnectorProvider
    {
        public ConnectorManifest Manifest{get;private set;}
        readonly Func<HttpMessageHandler> handler;
        static readonly string[] Fields={"name","full_name","title","number","state","subject","displayName","receivedDateTime",
            "bodyPreview","start","end","size","lastModifiedDateTime","type","action","login","html_url"};
        public RestReadConnector(string id,string label,Func<HttpMessageHandler> transport=null)
        {
            Manifest=new ConnectorManifest(id,label,id=="github"?"Público o token de lectura":"Token delegado de lectura",false);
            handler=transport??(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false,UseDefaultCredentials=false});
        }
        public bool ValidScope(string scope){return Destination(Manifest.Id,scope,"")!=null;}
        internal static Uri Destination(string id,string scope,string operation)
        {
            if(String.IsNullOrWhiteSpace(scope))return null;
            if(id=="github")
            {
                if(!Regex.IsMatch(scope,@"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})/[A-Za-z0-9_.-]{1,100}$"))return null;
                if(scope.EndsWith("/.",StringComparison.Ordinal) || scope.EndsWith("/..",StringComparison.Ordinal))return null;
                string suffix=operation=="incidencias"?"/issues?per_page=10":operation=="pull requests"?"/pulls?per_page=10":
                    operation=="actividad"?"/events?per_page=10":operation=="documentacion"?"/readme":"";
                return new Uri("https://api.github.com/repos/"+scope+suffix);
            }
            if(id=="graph")
            {
                if(scope!="correo" && scope!="calendario")return null;
                return new Uri("https://graph.microsoft.com/v1.0/me/"+(scope=="correo"?
                    "messages?$select=subject,receivedDateTime,from&$top=10":"events?$select=subject,start,end&$top=10"));
            }
            Uri uri;
            if(id!="rest" || !Uri.TryCreate(scope,UriKind.Absolute,out uri) || uri.Scheme!="https" || !uri.IsDefaultPort ||
                uri.UserInfo.Length>0 || uri.Fragment.Length>0 || uri.Query.Length>0 ||
                !String.Equals(uri.Host,"api.github.com",StringComparison.OrdinalIgnoreCase) ||
                !Regex.IsMatch(uri.AbsolutePath,@"^/repos/[A-Za-z0-9-]{1,39}/[A-Za-z0-9_.-]{1,100}(?:/(?:issues|pulls|events|languages))?$"))return null;
            return uri;
        }
        public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {
            var uri=Destination(Manifest.Id,grant.Scope,input);
            if(uri==null)return ConnectorReply.Denied("Endpoint fuera del alcance permitido.");
            if(Manifest.Id=="graph" && String.IsNullOrEmpty(secret))return ConnectorReply.Denied("Pendiente de consentimiento y token delegado.");
            using(var transport=handler())
            using(var client=new HttpClient(transport,false))
            using(var request=new HttpRequestMessage(HttpMethod.Get,uri))
            {
                client.Timeout=TimeSpan.FromSeconds(Math.Max(2,Math.Min(20,grant.Timeout)));
                request.Headers.UserAgent.ParseAdd("BaliDesktop/1.10");
                request.Headers.Accept.ParseAdd("application/json");
                if(!String.IsNullOrEmpty(secret))request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",secret);
                using(var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false))
                {
                    if(!response.IsSuccessStatusCode)return ConnectorReply.Denied("El servicio respondió HTTP "+(int)response.StatusCode+".");
                    var body=await ReadBounded(response.Content,token).ConfigureAwait(false);
                    if(body==null)return ConnectorReply.Denied("La respuesta excedió el límite permitido.");
                    return Project(body,input=="documentacion");
                }
            }
        }
        internal static async Task<string> ReadBounded(HttpContent content,CancellationToken token)
        {
            if(content.Headers.ContentLength>65536)return null;
            using(var stream=await content.ReadAsStreamAsync().ConfigureAwait(false))
            using(var data=new MemoryStream())
            {
                var buffer=new byte[4096];
                for(int count;(count=await stream.ReadAsync(buffer,0,buffer.Length,token).ConfigureAwait(false))>0;)
                {if(data.Length+count>65536)return null;data.Write(buffer,0,count);}
                return Encoding.UTF8.GetString(data.ToArray());
            }
        }
        static ConnectorReply Project(string body,bool readme)
        {
            object json=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=12}.DeserializeObject(body);
            var named=json as IDictionary<string,object>;
            object values;
            if(readme && named!=null && named.TryGetValue("content",out values) && values is string)
            {
                var raw=Convert.FromBase64String((string)values);
                return new ConnectorReply{Success=true,Text=VisualText.LocalDisplay(Encoding.UTF8.GetString(raw.Take(1500).ToArray()))};
            }
            if(named!=null && named.TryGetValue("value",out values))json=values;
            var rows=json as object[]??new[]{json};
            var lines=rows.Take(10).Select(obj=>obj as IDictionary<string,object>).Where(obj=>obj!=null)
                .Select(obj=>String.Join(" · ",Fields.Where(obj.ContainsKey).Select(key=>Scalar(obj[key]))
                    .Where(x=>!String.IsNullOrWhiteSpace(x)).Take(8))).Where(x=>x.Length>0).ToArray();
            return new ConnectorReply{Success=true,Text=lines.Length==0?"El servicio respondió sin registros para el esquema de lectura.":
                VisualText.LocalDisplay(String.Join("\n",lines))};
        }
        static string Scalar(object value)
        {
            var item=value as IDictionary<string,object>;
            object date;
            if(item!=null && item.TryGetValue("dateTime",out date))value=date;
            if(!(value is string) && !(value is int) && !(value is long))return "";
            var text=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture);
            return text.Replace("\r"," ").Replace("\n"," ").Substring(0,Math.Min(180,text.Length));
        }
    }
}
