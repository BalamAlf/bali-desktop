using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BaliDesktop
{
    sealed class McpDiscoveryConnector:IConnectorProvider
    {
        const string Version="2025-11-25";
        const string Endpoint="https://api.githubcopilot.com/mcp/readonly";
        readonly Func<HttpMessageHandler> handler;
        public ConnectorManifest Manifest{get;private set;}
        public McpDiscoveryConnector(Func<HttpMessageHandler> transport=null)
        {
            Manifest=new ConnectorManifest("mcp","MCP de GitHub","Token aprobado para el servidor",false);
            handler=transport??(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false,UseDefaultCredentials=false});
        }
        public bool ValidScope(string scope){return scope=="github-readonly" || Repository(scope)!=null;}
        public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {
            input=input??"";
            if(!ValidScope(grant.Scope)||String.IsNullOrEmpty(secret))return ConnectorReply.Denied("El servidor MCP requiere un token aprobado.");
            var repository=Repository(grant.Scope);
            string path=input.StartsWith("archivo ",StringComparison.Ordinal)?input.Substring(8):null;
            string resource=input.StartsWith("recurso ",StringComparison.Ordinal)?input.Substring(8):null;
            if(path!=null && (repository==null || !ValidFile(repository,path)) ||
                resource!=null && (repository==null || !AllowedResource(repository,resource)) ||
                path==null && resource==null && !new[]{"","herramientas","recursos"}.Contains(input))
                return ConnectorReply.Denied("La lectura MCP requiere un archivo o recurso concreto del repositorio autorizado.");
            using(var client=new HttpClient(handler()))
            {
                var serializer=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=12};
                string session=null, negotiated=Version;
                Func<string,object,int?,Task<IDictionary<string,object>>> request=async (method,args,id)=>
                {
                    using(var message=new HttpRequestMessage(HttpMethod.Post,Endpoint))
                    {
                        var rpc=new Dictionary<string,object>{{"jsonrpc","2.0"},{"method",method}};
                        if(args!=null)rpc["params"]=args;
                        if(id.HasValue)rpc["id"]=id.Value;
                        message.Content=new StringContent(serializer.Serialize(rpc),Encoding.UTF8,"application/json");
                        message.Headers.Authorization=new AuthenticationHeaderValue("Bearer",secret);
                        message.Headers.Accept.ParseAdd("application/json");
                        message.Headers.Accept.ParseAdd("text/event-stream");
                        message.Headers.UserAgent.ParseAdd("BaliDesktop/1.16.1");
                        if(method!="initialize")message.Headers.Add("MCP-Protocol-Version",negotiated);
                        if(session!=null)message.Headers.Add("Mcp-Session-Id",session);
                        using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false))
                        using(token.Register(response.Dispose))
                        {
                            if(!response.IsSuccessStatusCode)throw new McpHttpException((int)response.StatusCode);
                            IEnumerable<string> received;
                            if(method=="initialize" && response.Headers.TryGetValues("Mcp-Session-Id",out received))
                            {
                                session=received.Single();
                                if(!Regex.IsMatch(session,@"^[!-~]{1,160}$"))throw new InvalidOperationException("Sesión MCP inválida.");
                            }
                            if(!id.HasValue)return null;
                            var reply=await ReadRpc(response.Content,serializer,id.Value,token).ConfigureAwait(false);
                            object responseId,result;
                            if(reply==null || !reply.TryGetValue("id",out responseId) || !Object.Equals(responseId,id.Value) ||
                                !reply.TryGetValue("result",out result) || !(result is IDictionary<string,object>))
                                throw new InvalidOperationException("Respuesta MCP inválida.");
                            return (IDictionary<string,object>)result;
                        }
                    }
                };
                try{
                var init=await request("initialize",new{protocolVersion=Version,capabilities=new Dictionary<string,object>(),
                    clientInfo=new{name="Bali Desktop",version="1.16.1"}},1).ConfigureAwait(false);
                object protocol;
                if(!init.TryGetValue("protocolVersion",out protocol) || !new[]{Version,"2025-06-18"}.Contains(protocol as string))
                    return ConnectorReply.Denied("El servidor eligió una versión MCP no admitida por este cliente.");
                negotiated=(string)protocol;
                await request("notifications/initialized",null,null).ConfigureAwait(false);
                bool resources=input=="recursos" || resource!=null;
                var list=await request(resources?"resources/list":"tools/list",null,2).ConfigureAwait(false);
                object value;
                var rows=list.TryGetValue(resources?"resources":"tools",out value)?value as object[]:null;
                if(rows==null)return ConnectorReply.Denied("El servidor no devolvió un catálogo de herramientas válido.");
                if(path!=null)
                {
                    var matching=rows.OfType<IDictionary<string,object>>().Where(x=>Text(x,"name")=="get_file_contents").Take(2).ToArray();
                    if(matching.Length!=1 || !SafeFileSchema(matching[0]))
                        return ConnectorReply.Denied("El servidor no anunció un esquema compatible para leer archivos.");
                    var repo=repository.Split('/');
                    var file=await request("tools/call",new{name="get_file_contents",arguments=new{owner=repo[0],repo=repo[1],path=path}},3).ConfigureAwait(false);
                    return ReadContent(file,"content","MCP GitHub · "+repository+" / "+path);
                }
                if(resource!=null)
                {
                    if(!rows.OfType<IDictionary<string,object>>().Any(x=>Text(x,"uri")==resource))
                        return ConnectorReply.Denied("El recurso concreto no fue anunciado por el servidor.");
                    var result=await request("resources/read",new{uri=resource},3).ConfigureAwait(false);
                    return ReadContent(result,"contents","MCP GitHub · recurso de "+repository,resource);
                }
                var names=rows.Take(30).Select(x=>x as IDictionary<string,object>).Where(x=>x!=null && x.ContainsKey("name"))
                    .Select(x=>x["name"] as string).Where(x=>x!=null && Regex.IsMatch(x,@"^[a-zA-Z0-9_.-]{1,80}$")).ToArray();
                return new ConnectorReply{Success=true,Text=(resources?"Recursos":"Herramientas")+" anunciados: "+String.Join(", ",names)+". Catálogo informativo.",
                    Source="Servidor MCP GitHub de solo lectura · "+negotiated};
                }catch(McpHttpException error){return ConnectorReply.Denied("GitHub MCP respondió HTTP "+error.Status+".");}
            }
        }

        const string Prefix="github-readonly ";
        static string Repository(string scope)
        {
            if(scope==null || !scope.StartsWith(Prefix,StringComparison.Ordinal))return null;
            string repository=scope.Substring(Prefix.Length);
            return RestReadConnector.Destination("github",repository,"repositorio")!=null?repository:null;
        }

        static bool ValidFile(string repository,string path)
        {
            return path.Length<=150 && new[]{".txt",".md",".csv",".json"}.Contains(Path.GetExtension(path).ToLowerInvariant()) &&
                !path.Split('/').Any(x=>x.StartsWith(".",StringComparison.Ordinal)) && !MemoryBook.LooksSensitive(path) &&
                RestReadConnector.Destination("github",repository,"archivo "+path)!=null;
        }

        static bool AllowedResource(string repository,string value)
        {
            if(value.Length>240 || !value.StartsWith("repo://"+repository+"/",StringComparison.Ordinal) ||
                value.IndexOfAny(new[]{'%','?','#','@','\\'})>=0)return false;
            var path=value.Substring(repository.Length+8);
            return path.StartsWith("contents/",StringComparison.Ordinal) && ValidFile(repository,path.Substring(9));
        }

        static bool SafeFileSchema(IDictionary<string,object> tool)
        {
            var schema=Value(tool,"inputSchema") as IDictionary<string,object>;
            var properties=Value(schema,"properties") as IDictionary<string,object>;
            var expected=new[]{"owner","repo","path"};
            var required=Value(schema,"required") as object[]??new object[0];
            return Text(schema,"type")=="object" && properties!=null &&
                expected.All(x=>Text(Value(properties,x) as IDictionary<string,object>,"type")=="string") &&
                required.All(x=>x is string && expected.Contains((string)x));
        }

        static ConnectorReply ReadContent(IDictionary<string,object> result,string key,string source,string uri=null)
        {
            var rows=Value(result,key) as object[];
            if(Object.Equals(Value(result,"isError"),true) || rows==null)
                return ConnectorReply.Denied("El servidor no confirmó una lectura válida.");
            var parts=rows.OfType<IDictionary<string,object>>().Where(x=>uri==null?Text(x,"type")=="text":Text(x,"uri")==uri)
                .Select(x=>Text(x,"text")).Where(x=>x!=null).Take(6);
            var text=VisualText.LocalDisplay(String.Join("\n",parts));
            return text.Length==0?ConnectorReply.Denied("El servidor no devolvió texto apto para mostrar."):
                new ConnectorReply{Success=true,Text=text.Substring(0,Math.Min(text.Length,4000)),Source=source};
        }

        static object Value(IDictionary<string,object> dictionary,string key)
        {object value;return dictionary!=null && dictionary.TryGetValue(key,out value)?value:null;}
        static string Text(IDictionary<string,object> dictionary,string key){return Value(dictionary,key) as string;}

        static async Task<IDictionary<string,object>> ReadRpc(HttpContent content,JavaScriptSerializer serializer,int id,CancellationToken token)
        {
            bool events=content.Headers.ContentType!=null && content.Headers.ContentType.MediaType=="text/event-stream";
            if(!events){
                string text=await RestReadConnector.ReadBounded(content,token).ConfigureAwait(false);
                return text==null?null:serializer.DeserializeObject(text) as IDictionary<string,object>;
            }
            using(var stream=await content.ReadAsStreamAsync().ConfigureAwait(false))
            using(var line=new MemoryStream())
            {
                int total=0;
                var data=new StringBuilder();
                var buffer=new byte[2048];
                int count;
                while((count=await stream.ReadAsync(buffer,0,buffer.Length,token).ConfigureAwait(false))>0)
                for(int i=0;i<count;i++)
                {
                    if(++total>65536)return null;
                    if(buffer[i]!=10){line.WriteByte(buffer[i]);continue;}
                    string decoded=Encoding.UTF8.GetString(line.ToArray()).TrimEnd('\r');
                    line.SetLength(0);
                    if(decoded.StartsWith("data:",StringComparison.Ordinal))data.AppendLine(decoded.Substring(5).TrimStart(' '));
                    if(decoded.Length!=0 || data.Length==0)continue;
                    var parsed=serializer.DeserializeObject(data.ToString()) as IDictionary<string,object>;
                    if(Object.Equals(Value(parsed,"id"),id))return parsed;
                    data.Clear();
                }
                return null;
            }
        }

        sealed class McpHttpException:Exception
        {
            public readonly int Status;
            public McpHttpException(int status){Status=status;}
        }
    }
}
