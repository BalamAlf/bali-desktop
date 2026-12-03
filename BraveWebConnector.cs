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
    sealed class BraveWebConnector : IConnectorProvider
    {
        const string Endpoint="https://api.search.brave.com/res/v1/web/search";
        readonly Func<HttpMessageHandler> handler;
        public ConnectorManifest Manifest {get;private set;}

        public BraveWebConnector(Func<HttpMessageHandler> transport=null)
        {
            Manifest=new ConnectorManifest("brave","Búsqueda web · Brave","Clave API propia · consulta explícita",false);
            handler=transport??(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false,
                UseDefaultCredentials=false,AutomaticDecompression=DecompressionMethods.GZip});
        }

        public bool ValidScope(string scope){return scope=="api.search.brave.com";}

        public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken cancel)
        {
            if(!ValidScope(grant.Scope) || String.IsNullOrWhiteSpace(secret) || !Regex.IsMatch(secret,@"^[A-Za-z0-9._-]{1,512}$"))
                return ConnectorReply.Denied("Configura y autoriza una clave API propia de Brave Search.");
            if(String.IsNullOrWhiteSpace(input) || input.Length<2 || input.Length>160 || input.Any(Char.IsControl) ||
                MemoryBook.LooksSensitive(input) || VisualText.HasSensitiveContent(input))
                return ConnectorReply.Denied("Indica un término público de hasta 160 caracteres, sin datos sensibles.");
            using(var client=new HttpClient(handler()))
            using(var request=new HttpRequestMessage(HttpMethod.Get,Endpoint+"?count=4&search_lang=es&q="+Uri.EscapeDataString(input)))
            {
                request.Headers.Add("X-Subscription-Token",secret);
                request.Headers.Accept.ParseAdd("application/json");
                request.Headers.UserAgent.ParseAdd("BaliDesktop/1.16.1");
                using(var response=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,cancel).ConfigureAwait(false))
                {
                    if(!response.IsSuccessStatusCode)return ConnectorReply.Denied("Brave Search respondió HTTP "+(int)response.StatusCode+".");
                    string body=await RestReadConnector.ReadBounded(response.Content,cancel).ConfigureAwait(false);
                    if(body==null)return ConnectorReply.Denied("La respuesta de búsqueda excedió 64 KB.");
                    return Format(body);
                }
            }
        }

        static ConnectorReply Format(string body)
        {
            var root=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=14}.DeserializeObject(body) as IDictionary<string,object>;
            var web=Value(root,"web") as IDictionary<string,object>;
            var results=Value(web,"results") as object[];
            if(results==null)return ConnectorReply.Denied("Brave no devolvió resultados web para mostrar.");
            var lines=new List<string>();
            Uri first=null;
            foreach(var item in results.OfType<IDictionary<string,object>>().Take(4))
            {
                var title=Snippet(Value(item,"title") as string,140);
                var link=CustomApiConnector.PublicEndpoint(Value(item,"url") as string);
                if(link==null || title.Length==0 || MemoryBook.LooksSensitive(title))continue;
                if(first==null)first=link;
                var description=Snippet(Value(item,"description") as string,240);
                lines.Add(title+"\n"+link.AbsoluteUri+(description.Length==0?"":"\n"+description));
            }
            return new ConnectorReply{Success=true,Text=lines.Count==0?"Sin resultados HTTPS para mostrar.":VisualText.LocalDisplay(String.Join("\n\n",lines)),
                Source="Brave Search · consulta "+DateTimeOffset.Now.ToString("g"),SourceUri=first};
        }

        static object Value(IDictionary<string,object> dictionary,string key)
        {object value;return dictionary!=null && dictionary.TryGetValue(key,out value)?value:null;}

        static string Snippet(string text,int max)
        {
            var clean=WebUtility.HtmlDecode(Regex.Replace(text??"",@"<[^>]*>","")).Replace('\r',' ').Replace('\n',' ').Trim();
            return clean.Substring(0,Math.Min(max,clean.Length));
        }
    }
}
