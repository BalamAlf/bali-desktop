using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BaliDesktop
{
    sealed class CustomApiConnector : IConnectorProvider
    {
        public ConnectorManifest Manifest {get;private set;}

        public CustomApiConnector(string id,string name)
        {Manifest=new ConnectorManifest(id,name,"HTTPS público fijo · token Bearer opcional",false);}

        public bool ValidScope(string scope){return PublicEndpoint(scope)!=null;}

        internal static Uri PublicEndpoint(string value)
        {
            Uri uri;
            if(String.IsNullOrWhiteSpace(value) || value.Length>1200 ||
                value.Any(Char.IsControl) || value.IndexOfAny(new[]{'"','\\'})>=0 ||
                !Uri.TryCreate(value,UriKind.Absolute,out uri) || uri.Scheme!="https" || !uri.IsDefaultPort ||
                uri.HostNameType!=UriHostNameType.Dns || uri.UserInfo.Length!=0 || uri.Fragment.Length!=0 ||
                !Regex.IsMatch(uri.IdnHost,@"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$",RegexOptions.IgnoreCase) ||
                new[]{"localhost","local","internal","lan","home","arpa","test","invalid","example"}.Contains(uri.IdnHost.Split('.').Last()) ||
                Regex.IsMatch(Uri.UnescapeDataString(uri.Query),@"(?i)(?:^|[?&])[^=&]*(?:token|password|secret|signature|credential|key|auth)[^=&]*=") ||
                MemoryBook.LooksSensitive(Uri.UnescapeDataString(uri.PathAndQuery)))return null;
            return uri;
        }

        internal static bool PublicAddress(IPAddress address)
        {
            // IPv4 only. Exclude all private, shared, link-local, multicast and special-use ranges.
            if(address.AddressFamily!=AddressFamily.InterNetwork)return false;
            var n=address.GetAddressBytes();
            if(n[0]==0 || n[0]==10 || n[0]==127 || n[0]>=224 || n[0]==100 && n[1]>=64 && n[1]<=127 ||
                n[0]==169 && n[1]==254 || n[0]==172 && n[1]>=16 && n[1]<=31 ||
                n[0]==192 && (n[1]==0 || n[1]==168 || n[1]==88 && n[2]==99) ||
                n[0]==198 && (n[1]==18 || n[1]==19 || n[1]==51 && n[2]==100) ||
                n[0]==203 && n[1]==0 && n[2]==113)return false;
            return true;
        }

        internal static bool ValidDefinition(string name,string fields)
        {
            var paths=Paths(fields);
            return !String.IsNullOrWhiteSpace(name) && name.Length<=55 && !name.Any(Char.IsControl) &&
                !MemoryBook.LooksSensitive(name) && paths.Length>0 && paths.Length<=8 &&
                paths.All(x=>Regex.IsMatch(x,@"^[a-zA-Z0-9_-]{1,45}(?:\.[a-zA-Z0-9_-]{1,45}){0,4}$") &&
                    !Regex.IsMatch(x,@"(?i)token|password|secret|signature|credential|apikey|cvv|(^|\.)pin($|\.)"));
        }

        internal static bool AllowsRequest(ConnectorGrant grant,string input)
        {return ValidDefinition(grant.ServiceName,grant.ResponseFields) && (String.IsNullOrWhiteSpace(input) || input=="leer");}

        public async Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {
            var uri=PublicEndpoint(grant.Scope);
            if(uri==null || !AllowsRequest(grant,input))
                return ConnectorReply.Denied("Configura el endpoint HTTPS y sus campos. Esta conexión solo admite «leer».");
            if(!String.IsNullOrEmpty(secret) && !Regex.IsMatch(secret,@"^[A-Za-z0-9._~+/=-]{1,4096}$"))
                return ConnectorReply.Denied("El token Bearer tiene un formato no admitido.");

            var dns=Dns.GetHostAddressesAsync(uri.IdnHost);
            if(await Task.WhenAny(dns,Task.Delay(Timeout.Infinite,token)).ConfigureAwait(false)!=dns)
                token.ThrowIfCancellationRequested();
            var addresses=await dns.ConfigureAwait(false);
            var ipv4=addresses.Where(x=>x.AddressFamily==AddressFamily.InterNetwork).ToArray();
            if(ipv4.Length==0 || ipv4.Any(x=>!PublicAddress(x)) ||
                addresses.Any(x=>x.AddressFamily==AddressFamily.InterNetworkV6 && (x.IsIPv6LinkLocal || x.IsIPv6SiteLocal ||
                    x.IsIPv6Multicast || x.IsIPv4MappedToIPv6 || IPAddress.IsLoopback(x) || (x.GetAddressBytes()[0]&0xfe)==0xfc)))
                return ConnectorReply.Denied("El destino no tiene una dirección pública admitida.");
            var body=await Download(uri,ipv4[0],secret,grant.Timeout,token).ConfigureAwait(false);
            if(body==null)return ConnectorReply.Denied("No hubo una respuesta HTTPS 2xx de hasta 64 KB.");
            var output=Project(body,grant.ResponseFields);
            return new ConnectorReply{Success=output.Length>0,Text=output.Length>0?output:"El JSON no contiene los campos autorizados.",
                Source=grant.ServiceName+" · "+uri.IdnHost+" · consulta "+DateTimeOffset.Now.ToString("g")};
        }

        static async Task<string> Download(Uri uri,IPAddress address,string secret,int timeout,CancellationToken token)
        {
            string binary=Path.Combine(Environment.SystemDirectory,"curl.exe");
            if(!File.Exists(binary))throw new InvalidOperationException("Falta el cliente HTTPS de Windows.");
            var options=new StringBuilder();
            options.AppendLine("url = \""+uri.AbsoluteUri+"\"");
            options.AppendLine("resolve = \""+uri.IdnHost+":443:"+address+"\"");
            options.AppendLine("header = \"Accept: application/json\"");
            if(!String.IsNullOrEmpty(secret))options.AppendLine("header = \"Authorization: Bearer "+secret+"\"");
            var start=new ProcessStartInfo(binary,
                "-q --config - --silent --show-error --fail --proxy \"\" --noproxy \"*\" --globoff --proto =https --max-redirs 0 --tlsv1.2 "+
                "--max-filesize 65536 --max-time "+Math.Max(2,Math.Min(20,timeout))+" --write-out \"\\n%{http_code}\"")
                {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
                 RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
            // Windows trust store and curl's standard verification remain enabled.
            foreach(var key in new[]{"CURL_CA_BUNDLE","SSL_CERT_FILE","SSL_CERT_DIR","SSLKEYLOGFILE"})
                start.EnvironmentVariables.Remove(key);
            using(var process=Process.Start(start))
            using(token.Register(()=>Terminate(process)))
            {
                var ignore=process.StandardError.ReadToEndAsync();
                try{
                    await process.StandardInput.WriteAsync(options.ToString()).ConfigureAwait(false);
                    process.StandardInput.Close();
                    var bounded=new StringBuilder();
                    var piece=new char[2048];
                    int count;
                    while((count=await process.StandardOutput.ReadAsync(piece,0,piece.Length).ConfigureAwait(false))>0)
                    {
                        token.ThrowIfCancellationRequested();
                        if(bounded.Length+count>65542){Terminate(process);return null;}
                        bounded.Append(piece,0,count);
                    }
                    await ignore.ConfigureAwait(false);
                    process.WaitForExit();
                    token.ThrowIfCancellationRequested();
                    string output=bounded.ToString();
                    int marker=output.LastIndexOf('\n'),status;
                    return process.ExitCode==0 && marker>=0 && Int32.TryParse(output.Substring(marker+1),out status) &&
                        status>=200 && status<300 && Encoding.UTF8.GetByteCount(output.Substring(0,marker))<=65536?output.Substring(0,marker):null;
                }
                finally{Terminate(process);}
            }
        }

        static void Terminate(Process process)
        {
            try{if(!process.HasExited)process.Kill();}
            catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }

        static string[] Paths(string fields)
        {return (fields??"").Split(',').Select(x=>x.Trim()).Where(x=>x.Length>0).Distinct(StringComparer.Ordinal).ToArray();}

        internal static string Project(string body,string fields)
        {
            var root=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=12}.DeserializeObject(body);
            var rows=root as object[]??new[]{root};
            var lines=new List<string>();
            foreach(var row in rows.Take(8))
            foreach(string path in Paths(fields))
            {
                object value=row;
                foreach(string key in path.Split('.'))
                {
                    var dictionary=value as IDictionary<string,object>;
                    if(dictionary==null || !dictionary.TryGetValue(key,out value)){value=null;break;}
                }
                if(!(value is string || value is bool || value is int || value is long || value is decimal || value is double))continue;
                var formatted=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture).Replace("\r"," ").Replace("\n"," ");
                if(!MemoryBook.LooksSensitive(formatted) && !VisualText.HasSensitiveContent(formatted))
                    lines.Add(path+" · "+formatted.Substring(0,Math.Min(180,formatted.Length)));
            }
            return VisualText.LocalDisplay(String.Join("\n",lines));
        }
    }
}
