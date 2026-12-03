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
        [DataMember] public DateTime Until, LastCheck, VerifiedAt, CredentialUntil;
        [DataMember] public string Exclusions;
        [DataMember] public string ServiceName, ResponseFields;
        [DataMember] public bool IncludeInBriefing;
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
        public string Text, NotePath, Source;
        public Uri SourceUri;
        public string Display {get{return String.IsNullOrEmpty(Source)?Text:Text+"\n\nFuente: "+Source;}}
        public static ConnectorReply Denied(string text){return new ConnectorReply{Text=text};}
    }
    interface IConnectorProvider
    {
        ConnectorManifest Manifest {get;}
        bool ValidScope(string scope);
        Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token);
    }
    sealed class RestReadConnector : IConnectorProvider
    {
        public ConnectorManifest Manifest{get;private set;}
        readonly Func<HttpMessageHandler> handler;
        static readonly string[] Fields={"name","full_name","title","number","state","subject","displayName","receivedDateTime",
            "bodyPreview","start","end","size","lastModifiedDateTime","type","action","login","html_url","tag_name","published_at","sha","default_branch","description","message","commit","from","webLink","webUrl","id","conversationId","isRead","importance"};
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
                string suffix;
                switch(operation){
                    case "":case "repositorio":suffix="";break;
                    case "incidencias":suffix="/issues?state=open&per_page=10";break;
                    case "pull requests":suffix="/pulls?per_page=10";break;
                    case "actividad":suffix="/events?per_page=5";break;
                    case "documentacion":case "readme":suffix="/readme";break;
                    case "ramas":suffix="/branches?per_page=10";break;
                    case "commits":suffix="/commits?per_page=5";break;
                    case "releases":suffix="/releases?per_page=5";break;
                    case "ultima version":suffix="/releases?per_page=1";break;
                    case "tags":suffix="/tags?per_page=10";break;
                    default:
                        if(!operation.StartsWith("archivo ",StringComparison.Ordinal))return null;
                        var parts=operation.Substring(8).Split('/');
                        if(parts.Length>8 || parts.Any(x=>!Regex.IsMatch(x,@"^[\p{L}\p{N}_. -]{1,80}$") || x=="." || x==".."))return null;
                        suffix="/contents/"+String.Join("/",parts.Select(Uri.EscapeDataString));break;
                }
                return new Uri("https://api.github.com/repos/"+scope+suffix);
            }
            if(id=="graph" || id=="graph-mail" || id=="graph-drive")
            {
                return id=="graph-mail" && scope!="correo" || id=="graph-drive" && scope!="onedrive" || id=="graph" && scope=="onedrive"?null:GraphDesktop.ReadUri(scope,operation);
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
            var uri=Destination(Manifest.Id,grant.Scope,input??"");
            input=input??"";
            if(uri==null)return ConnectorReply.Denied("Endpoint fuera del alcance permitido.");
            if(Manifest.Id.StartsWith("graph",StringComparison.Ordinal) && String.IsNullOrEmpty(secret))return ConnectorReply.Denied("Pendiente de consentimiento y token delegado.");
            using(var transport=handler())
            using(var client=new HttpClient(transport,false))
            using(var request=new HttpRequestMessage(HttpMethod.Get,uri))
            {
                client.Timeout=TimeSpan.FromSeconds(Math.Max(2,Math.Min(20,grant.Timeout)));
                request.Headers.UserAgent.ParseAdd("BaliDesktop/1.16");
                if(Manifest.Id.StartsWith("graph",StringComparison.Ordinal))request.Headers.TryAddWithoutValidation("Prefer","outlook.timezone=\"UTC\"");
                request.Headers.Accept.ParseAdd("application/json");
                if(!String.IsNullOrEmpty(secret))request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",secret);
                using(var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false))
                {
                    if(!response.IsSuccessStatusCode)return ConnectorReply.Denied("El servicio respondió HTTP "+(int)response.StatusCode+".");
                    var body=await ReadBounded(response.Content,token).ConfigureAwait(false);
                    if(body==null)return ConnectorReply.Denied("La respuesta excedió el límite permitido.");
                    var result=Project(body,input=="documentacion" || input=="readme" || input.StartsWith("archivo ",StringComparison.Ordinal),
                        Manifest.Id=="github" && input=="incidencias",Manifest.Id=="graph-mail" || Manifest.Id=="graph" && grant.Scope=="correo",Manifest.Id.StartsWith("graph",StringComparison.Ordinal) && grant.Scope=="calendario");
                    result.Source=Manifest.Name+" · "+grant.Scope+" · consulta "+DateTimeOffset.Now.ToString("g");
                    if(Manifest.Id=="github" && result.SourceUri==null)result.SourceUri=new Uri("https://github.com/"+grant.Scope);
                    return result;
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
        static ConnectorReply Project(string body,bool readme,bool issues,bool mail,bool calendar)
        {
            object json=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=12}.DeserializeObject(body);
            var named=json as IDictionary<string,object>;
            object values;
            if(readme && named!=null && named.TryGetValue("content",out values) && values is string)
            {
                var raw=Convert.FromBase64String((string)values);
                return new ConnectorReply{Success=true,Text=VisualText.LocalDisplay(Encoding.UTF8.GetString(raw.Take(1500).ToArray())),SourceUri=SourceLink(named)};
            }
            bool incomplete=named!=null && named.ContainsKey("@odata.nextLink");
            if(named!=null && named.TryGetValue("value",out values))json=values;
            var rows=json as object[]??new[]{json};
            var records=rows.Take(calendar?20:10).Select(obj=>obj as IDictionary<string,object>).Where(obj=>obj!=null)
                .Where(obj=>(!issues || !obj.ContainsKey("pull_request")) && (!calendar || !obj.ContainsKey("isCancelled") || !Object.Equals(obj["isCancelled"],true))).ToArray();
            var lines=records.Select(obj=>String.Join(" · ",Fields.Where(key=>key!="html_url" && key!="webLink" && key!="webUrl" &&
                    (key!="id" && key!="conversationId" || mail) && obj.ContainsKey(key))
                    .Select(key=>Scalar(obj[key])).Where(x=>!String.IsNullOrWhiteSpace(x) &&
                        !VisualText.HasSensitiveContent(x) && !MemoryBook.LooksSensitive(x)).Take(mail?11:8)))
                    .Where(x=>x.Length>0).ToArray();
            string text=lines.Length==0?"El servicio respondió sin registros para el esquema de lectura.":String.Join("\n",lines);
            if(calendar)text+=GraphDesktop.Conflicts(records);
            if(incomplete)text+="\nResultado parcial. El servicio ofrece más registros.";
            return new ConnectorReply{Success=true,Text=text,SourceUri=records.Select(SourceLink).FirstOrDefault(x=>x!=null)};
        }
        static Uri SourceLink(IDictionary<string,object> row)
        {
            object value;Uri link;
            if((row.TryGetValue("html_url",out value) || row.TryGetValue("webLink",out value) || row.TryGetValue("webUrl",out value)) &&
                Uri.TryCreate(value as string,UriKind.Absolute,out link) && link.Scheme=="https" && link.IsDefaultPort &&
                link.UserInfo.Length==0 && (new[]{"github.com","outlook.office.com","outlook.office365.com","outlook.live.com","onedrive.live.com"}.Contains(link.Host) ||
                    link.Host.EndsWith(".sharepoint.com",StringComparison.OrdinalIgnoreCase)))
                return link;
            return null;
        }
        static string Scalar(object value)
        {
            var item=value as IDictionary<string,object>;
            object date;
            if(item!=null){
                if(item.TryGetValue("dateTime",out date) || item.TryGetValue("message",out date))value=date;
                else if(item.TryGetValue("emailAddress",out date)){
                    var address=date as IDictionary<string,object>;
                    if(address!=null && address.TryGetValue("name",out date))value=date;
                }
            }
            if(value is bool)return (bool)value?"Sí":"No";
            if(!(value is string) && !(value is int) && !(value is long))return "";
            var text=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture);
            return text.Replace("\r"," ").Replace("\n"," ").Substring(0,Math.Min(180,text.Length));
        }
    }
}
