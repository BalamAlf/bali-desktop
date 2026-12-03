using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;

namespace BaliDesktop
{
    partial class Tests
    {
        static void CheckConnectedCompletion(TextWriter log)
        {
            Check(CustomApiConnector.PublicEndpoint("https://api.github.com/repos/bali/desktop?limit=4")!=null &&
                CustomApiConnector.PublicEndpoint("https://127.0.0.1/status")==null &&
                CustomApiConnector.PublicEndpoint("https://internal.local/status")==null &&
                CustomApiConnector.PublicEndpoint("https://api.github.com/status?token=abc")==null &&
                CustomApiConnector.PublicEndpoint("https://api.github.com:8443/status")==null &&
                !CustomApiConnector.PublicAddress(IPAddress.Parse("100.64.0.10")) &&
                !CustomApiConnector.PublicAddress(IPAddress.Parse("169.254.169.254")) &&
                !CustomApiConnector.PublicAddress(IPAddress.Parse("192.168.1.5")) &&
                CustomApiConnector.PublicAddress(IPAddress.Parse("140.82.116.5")),
                "API personalizada limita URL, puerto, credenciales y direcciones de red",log);
            Check(CustomApiConnector.ValidDefinition("Servicio sintético","count, totals.amount") &&
                !CustomApiConnector.ValidDefinition("Servicio sintético","payment.token") &&
                CustomApiConnector.Project("{\"count\":2,\"ignored\":\"traza\",\"totals\":{\"amount\":17}}","count,totals.amount")==
                "count · 2\ntotals.amount · 17","JSON solo proyecta los campos autorizados",log);

            var requests=new List<string>();
            var mcp=new McpDiscoveryConnector(()=>new ConnectorFixture((request,index)=>{
                var sent=request.Content.ReadAsStringAsync().GetAwaiter().GetResult();requests.Add(sent);
                var response=new HttpResponseMessage(index==1?HttpStatusCode.Accepted:HttpStatusCode.OK);
                if(index==0){
                    response.Content=new StringContent("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\"}}");
                    response.Headers.Add("Mcp-Session-Id","sesion-fixture");
                }
                if(index==2)response.Content=new StringContent(
                    "{\"id\":2,\"result\":{\"tools\":[{\"name\":\"get_file_contents\",\"inputSchema\":{\"type\":\"object\",\"properties\":{\"owner\":{\"type\":\"string\"},\"repo\":{\"type\":\"string\"},\"path\":{\"type\":\"string\"}},\"required\":[\"owner\",\"repo\"]}},{\"name\":\"push_files\"}]}}");
                if(index==3)response.Content=new StringContent(
                    ": latido\n\n"+"data: {\"method\":\"notifications/progress\"}\n\n"+
                    "data: {\"id\":3,\"result\":{\"content\":[{\"type\":\"text\",\"text\":\"Lectura MCP sintética\"}]}}\n\n",Encoding.UTF8,"text/event-stream");
                return response;
            }));
            var grant=new ConnectorGrant{Scope="github-readonly BalamAlf/bali-desktop"};
            var mcpResult=mcp.Read(grant,"archivo docs/ROADMAP.md","token-fixture",CancellationToken.None).GetAwaiter().GetResult();
            Check(mcpResult.Success && mcpResult.Text.Contains("Lectura MCP") && requests.Count==4 &&
                requests[3].Contains("tools/call") && requests[3].Contains("get_file_contents") && !requests[3].Contains("push_files"),
                "MCP simulado lee SSE y llama exclusivamente la operación declarada",log);
            Check(!mcp.Read(grant,"archivo ../README.md","token-fixture",CancellationToken.None).GetAwaiter().GetResult().Success &&
                !mcp.Read(grant,"push_files","token-fixture",CancellationToken.None).GetAwaiter().GetResult().Success &&
                !mcp.Read(grant,"recurso repo://otra/cuenta/contents/README.md","token-fixture",CancellationToken.None).GetAwaiter().GetResult().Success &&
                requests.Count==4,"MCP rechaza rutas, otros repositorios y escrituras antes de consultar",log);

            var resourceMethods=new List<string>();
            const string allowed="repo://BalamAlf/bali-desktop/contents/README.md";
            var resources=new McpDiscoveryConnector(()=>new ConnectorFixture((request,index)=>{
                resourceMethods.Add(request.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                string payload=index==0?"{\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\"}}":
                    index==2?"{\"id\":2,\"result\":{\"resources\":[{\"uri\":\""+allowed+"\"}]}}":
                    index==3?"{\"id\":3,\"result\":{\"contents\":[{\"uri\":\""+allowed+"\",\"text\":\"Recurso autorizado de ensayo\"},{\"uri\":\"repo://otra/cuenta/contents/README.md\",\"text\":\"Datos fuera de alcance\"}]}}":"{}";
                return new HttpResponseMessage(index==1?HttpStatusCode.Accepted:HttpStatusCode.OK){Content=new StringContent(payload)};
            }));
            var resource=resources.Read(grant,"recurso "+allowed,"token-fixture",CancellationToken.None).GetAwaiter().GetResult();
            Check(resource.Success && resource.Text=="Recurso autorizado de ensayo" &&
                resourceMethods.Count==4 && resourceMethods[2].Contains("resources/list") && resourceMethods[3].Contains("resources/read"),
                "MCP simulado lee un recurso anunciado y descarta contenido de otro repositorio",log);

            var brave=new BraveWebConnector(()=>new ConnectorFixture((request,index)=>{
                if(request.Method!=HttpMethod.Get || request.RequestUri.Host!="api.search.brave.com" ||
                    !request.Headers.GetValues("X-Subscription-Token").Contains("fixture"))
                    throw new InvalidOperationException("Solicitud de búsqueda inesperada.");
                return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(
                    "{\"web\":{\"results\":[{\"title\":\"<b>Prueba</b>\",\"url\":\"https://www.example.org/guia\",\"description\":\"Resumen breve\"},{\"title\":\"Bloqueado\",\"url\":\"http://localhost/\"}]}}")};
            }));
            var web=brave.Read(new ConnectorGrant{Scope="api.search.brave.com"},"tema público","fixture",CancellationToken.None).GetAwaiter().GetResult();
            Check(web.Success && web.SourceUri.Host=="www.example.org" && web.Text.Contains("Resumen breve") &&
                !web.Text.Contains("Bloqueado") && !web.Text.Contains("<b>") &&
                !brave.Read(new ConnectorGrant{Scope="api.search.brave.com"},"tema público",null,CancellationToken.None).GetAwaiter().GetResult().Success,
                "Brave simulado proyecta fuentes HTTPS y exige clave separada",log);
            var drive=GraphDesktop.ReadUri("onedrive","proyecto x' y");
            Check(drive!=null && drive.Host=="graph.microsoft.com" &&
                Uri.UnescapeDataString(drive.AbsolutePath).Contains("'proyecto x'' y'") &&
                RestReadConnector.Destination("graph-drive","correo","")==null,"OneDrive remoto prepara solo metadatos y codifica el literal de búsqueda",log);
        }
    }
}
