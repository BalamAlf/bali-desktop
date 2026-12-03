using System;
using System.Collections.Generic;
using System.Linq;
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
        public bool ValidScope(string scope){return scope=="github-readonly";}
        public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {
            if(!ValidScope(grant.Scope)||String.IsNullOrEmpty(secret) ||
                !new[]{"","herramientas","recursos"}.Contains(input??""))return ConnectorReply.Denied("El servidor MCP requiere un token aprobado.");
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
                        message.Headers.UserAgent.ParseAdd("BaliDesktop/1.16");
                        if(method!="initialize")message.Headers.Add("MCP-Protocol-Version",negotiated);
                        if(session!=null)message.Headers.Add("Mcp-Session-Id",session);
                        using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false))
                        {
                            if(!response.IsSuccessStatusCode)throw new InvalidOperationException("MCP rechazó la solicitud.");
                            IEnumerable<string> received;
                            if(method=="initialize" && response.Headers.TryGetValues("Mcp-Session-Id",out received))
                            {
                                session=received.Single();
                                if(!Regex.IsMatch(session,@"^[!-~]{1,160}$"))throw new InvalidOperationException("Sesión MCP inválida.");
                            }
                            if(!id.HasValue)return null;
                            var text=await RestReadConnector.ReadBounded(response.Content,token).ConfigureAwait(false);
                            if(text==null)throw new InvalidOperationException("Respuesta excesiva.");
                            if(response.Content.Headers.ContentType!=null && response.Content.Headers.ContentType.MediaType=="text/event-stream")
                                text=text.Split('\n').Select(x=>x.Trim()).FirstOrDefault(x=>x.StartsWith("data:",StringComparison.Ordinal));
                            if(text!=null && text.StartsWith("data:",StringComparison.Ordinal))text=text.Substring(5).Trim();
                            var reply=serializer.DeserializeObject(text??"") as IDictionary<string,object>;
                            object responseId,result;
                            if(reply==null || !reply.TryGetValue("id",out responseId) || !Object.Equals(responseId,id.Value) ||
                                !reply.TryGetValue("result",out result) || !(result is IDictionary<string,object>))
                                throw new InvalidOperationException("Respuesta MCP inválida.");
                            return (IDictionary<string,object>)result;
                        }
                    }
                };
                var init=await request("initialize",new{protocolVersion=Version,capabilities=new Dictionary<string,object>(),
                    clientInfo=new{name="Bali Desktop",version="1.16"}},1).ConfigureAwait(false);
                object protocol;
                if(!init.TryGetValue("protocolVersion",out protocol) || !new[]{Version,"2025-06-18"}.Contains(protocol as string))
                    return ConnectorReply.Denied("El servidor eligió una versión MCP no admitida por este cliente.");
                negotiated=(string)protocol;
                await request("notifications/initialized",null,null).ConfigureAwait(false);
                bool resources=input=="recursos";
                var list=await request(resources?"resources/list":"tools/list",null,2).ConfigureAwait(false);
                object value;
                var rows=list.TryGetValue(resources?"resources":"tools",out value)?value as object[]:null;
                if(rows==null)return ConnectorReply.Denied("El servidor no devolvió un catálogo de herramientas válido.");
                var names=rows.Take(30).Select(x=>x as IDictionary<string,object>).Where(x=>x!=null && x.ContainsKey("name"))
                    .Select(x=>x["name"] as string).Where(x=>x!=null && Regex.IsMatch(x,@"^[a-zA-Z0-9_.-]{1,80}$")).ToArray();
                return new ConnectorReply{Success=true,Text=(resources?"Recursos":"Herramientas")+" anunciados: "+String.Join(", ",names)+". Catálogo informativo.",
                    Source="Servidor MCP GitHub de solo lectura · "+negotiated};
            }
        }
    }
}
