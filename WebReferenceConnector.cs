using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BaliDesktop
{
    sealed class WebReferenceConnector : IConnectorProvider
    {
        public ConnectorManifest Manifest {get;private set;}
        public WebReferenceConnector(){Manifest=new ConnectorManifest("web","Wikipedia en español","Lectura pública · sin cuenta",false);}
        public bool ValidScope(string scope){return scope=="es.wikipedia.org";}

        public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {
            if(!ValidScope(grant.Scope) || String.IsNullOrWhiteSpace(input) || input.Length<2 || input.Length>150 ||
                input.Any(Char.IsControl) || MemoryBook.LooksSensitive(input))
                return ConnectorReply.Denied("Introduce un tema público de hasta 150 caracteres, sin datos privados.");
            string url="https://es.wikipedia.org/w/api.php?action=query&list=search&format=json&formatversion=2&srlimit=4&srnamespace=0&srsearch="+
                Uri.EscapeDataString(input);
            using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false,UseDefaultCredentials=false}))
            using(var request=new HttpRequestMessage(HttpMethod.Get,url))
            {
                request.Headers.UserAgent.ParseAdd("BaliDesktop/1.16 (https://github.com/BalamAlf/bali-desktop)");
                using(var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false))
                {
                    if(!response.IsSuccessStatusCode)return ConnectorReply.Denied("Wikipedia respondió HTTP "+(int)response.StatusCode+".");
                    var body=await RestReadConnector.ReadBounded(response.Content,token).ConfigureAwait(false);
                    if(body==null)return ConnectorReply.Denied("Respuesta demasiado extensa.");
                    var obj=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=10}.DeserializeObject(body) as IDictionary<string,object>;
                    object property;var query=obj!=null && obj.TryGetValue("query",out property)?property as IDictionary<string,object>:null;
                    var results=query!=null && query.TryGetValue("search",out property)?property as object[]:null;
                    if(results==null)return ConnectorReply.Denied("Wikipedia no devolvió resultados válidos.");
                    Uri first=null;
                    var lines=new List<string>();
                    foreach(var row in results.OfType<IDictionary<string,object>>().Take(4))
                    {
                        string title=row.TryGetValue("title",out property)?property as string:null;
                        if(String.IsNullOrWhiteSpace(title) || title.Length>170 || title.Any(Char.IsControl))continue;
                        string fragment=WebUtility.HtmlDecode(Regex.Replace(row.TryGetValue("snippet",out property)?property as string??"":"",@"<[^>]*>",""));
                        var link=new Uri("https://es.wikipedia.org/wiki/"+Uri.EscapeDataString(title.Replace(' ','_')));
                        if(first==null)first=link;
                        lines.Add(title+"\n"+link.AbsoluteUri+"\n"+fragment.Substring(0,Math.Min(230,fragment.Length)));
                    }
                    return new ConnectorReply{Success=true,Text=lines.Count==0?"No encontré resultados en Wikipedia.":VisualText.LocalDisplay(String.Join("\n\n",lines)),
                        Source="Wikipedia en español · consulta "+DateTimeOffset.Now.ToString("g"),SourceUri=first};
                }
            }
        }
    }
}
