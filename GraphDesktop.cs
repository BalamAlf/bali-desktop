using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace BaliDesktop
{
    static class GraphDesktop
    {
        const string Authority="https://login.microsoftonline.com/";
        static readonly string[] VerificationHosts={"microsoft.com","www.microsoft.com","login.microsoftonline.com","login.live.com"};
        internal sealed class Device
        {
            public string device_code {get;set;}
            public string user_code {get;set;}
            public string verification_uri {get;set;}
            public int expires_in {get;set;}
            public int interval {get;set;}
        }
        internal sealed class Token
        {
            public string access_token {get;set;}
            public string error {get;set;}
            public string token_type {get;set;}
            public int expires_in {get;set;}
        }

        public static bool ValidIdentity(string client,string tenant)
        {
            Guid id;
            return Guid.TryParseExact(client,"D",out id) && id!=Guid.Empty &&
                (tenant=="common" || tenant=="organizations" || tenant=="consumers" || Guid.TryParseExact(tenant,"D",out id));
        }

        static HttpClient Client()
        {
            return new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false,UseProxy=false})
                {Timeout=TimeSpan.FromSeconds(15)};
        }

        static async Task<T> Post<T>(HttpClient client,string tenant,string path,Dictionary<string,string> fields,CancellationToken cancel)
        {
            using(var content=new FormUrlEncodedContent(fields))
            using(var response=await client.PostAsync(Authority+tenant+"/oauth2/v2.0/"+path,content,cancel).ConfigureAwait(false))
            {
                var json=await RestReadConnector.ReadBounded(response.Content,cancel).ConfigureAwait(false);
                if(json==null)throw new InvalidOperationException("Respuesta de identidad excesiva.");
                return new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=8}.Deserialize<T>(json);
            }
        }

        public static async Task<Token> Authorize(string clientId,string tenant,string scope,Func<string,Uri,Task> show,CancellationToken cancel)
        {
            if(!ValidIdentity(clientId,tenant) || (scope!="correo" && scope!="calendario" && scope!="onedrive"))
                throw new ArgumentException("Indica el identificador y tenant de la app pública de Bali Desktop.");
            using(var client=Client())
            {
                var device=await Post<Device>(client,tenant,"devicecode",new Dictionary<string,string>{
                    {"client_id",clientId},{"scope","https://graph.microsoft.com/"+(scope=="correo"?"Mail.Read":scope=="onedrive"?"Files.Read":"Calendars.ReadBasic")}
                },cancel).ConfigureAwait(false);
                Uri verification;
                if(device==null || String.IsNullOrEmpty(device.device_code) || device.device_code.Length>4000 || device.expires_in<1 ||
                    !Regex.IsMatch(device.user_code??"",@"^[A-Z0-9-]{4,20}$") ||
                    !Uri.TryCreate(device.verification_uri,UriKind.Absolute,out verification) || verification.Scheme!="https" ||
                    !verification.IsDefaultPort || verification.UserInfo.Length!=0 || Array.IndexOf(VerificationHosts,verification.Host)<0)
                    throw new InvalidOperationException("Microsoft no devolvió una autorización de dispositivo válida.");
                using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(Math.Min(900,device.expires_in)));
                    await show(device.user_code,verification).ConfigureAwait(false);
                    int interval=Math.Max(5,Math.Min(40,device.interval));
                    while(true)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(interval),timeout.Token).ConfigureAwait(false);
                        var answer=await Post<Token>(client,tenant,"token",new Dictionary<string,string>{
                            {"client_id",clientId},{"grant_type","urn:ietf:params:oauth:grant-type:device_code"},{"device_code",device.device_code}
                        },timeout.Token).ConfigureAwait(false);
                        if(answer==null)throw new InvalidOperationException("La autorización no devolvió un token.");
                        if(!String.IsNullOrEmpty(answer.access_token) && answer.access_token.Length<=8192 && answer.expires_in>=60 &&
                            String.Equals(answer.token_type,"Bearer",StringComparison.OrdinalIgnoreCase))return answer;
                        if(answer.error=="authorization_pending")continue;
                        if(answer.error=="slow_down"){interval+=5;continue;}
                        throw new InvalidOperationException("Microsoft rechazó o canceló la autorización.");
                    }
                }
            }
        }

        public static Uri ReadUri(string scope,string operation)
        {
            const string endpoint="https://graph.microsoft.com/v1.0/me/";
            operation=(operation??"").Trim();
            if(scope=="onedrive"){
                if(operation=="")return new Uri(endpoint+"drive/root/children?$select=name,size,lastModifiedDateTime,webUrl&$top=8");
                if(operation.Length<2 || operation.Length>120 || operation.AnyControl())return null;
                var term=Uri.EscapeDataString(operation.Replace("'","''"));
                return new Uri(endpoint+"drive/root/search(q='"+term+"')?$select=name,size,lastModifiedDateTime,webUrl&$top=8");
            }
            if(scope=="correo")
            {
                var selected=Regex.Match(operation,@"^mensaje ([a-zA-Z0-9_=-]{1,512})$");
                if(selected.Success)return new Uri(endpoint+"messages/"+Uri.EscapeDataString(selected.Groups[1].Value)+
                    "?$select=subject,receivedDateTime,from,bodyPreview,importance,isRead,webLink");
                var fields="$select=id,conversationId,subject,receivedDateTime,from,bodyPreview,importance,isRead,webLink&$top=6";
                string filter=null;
                if(operation=="no leidos")filter="isRead eq false";
                else if(Regex.IsMatch(operation,@"^conversacion [a-zA-Z0-9_=-]{1,180}$"))filter="conversationId eq '"+operation.Substring(13)+"'";
                else if(operation=="importantes")filter="importance eq 'high'";
                else if(operation=="no leidos importantes")filter="isRead eq false and importance eq 'high'";
                else if(operation.StartsWith("remitente ",StringComparison.Ordinal) || operation.StartsWith("asunto ",StringComparison.Ordinal)){
                    var parts=operation.Split(new[]{' '},2);
                    if(parts[1].Length<2 || parts[1].Length>130 || parts[1].AnyControl())return null;
                    var value=parts[1].Replace("'","''");
                    filter=parts[0]=="remitente"?"from/emailAddress/address eq '"+value+"'":"contains(subject,'"+value+"')";
                }
                else if(operation.StartsWith("desde ",StringComparison.Ordinal)){
                    DateTime date;if(!ParseDate(operation.Substring(6),out date))return null;
                    filter="receivedDateTime ge "+date.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ",CultureInfo.InvariantCulture);
                }else if(operation!="" && operation!="recientes")return null;
                return new Uri(endpoint+"mailFolders/inbox/messages?"+fields+
                    (filter==null?"&$orderby=receivedDateTime%20desc":"&$filter="+Uri.EscapeDataString(filter)));
            }
            if(scope!="calendario")return null;
            DateTime start=DateTime.Today,end=start.AddDays(1);
            if(operation=="mañana" || operation=="manana"){start=start.AddDays(1);end=start.AddDays(1);}
            else if(operation=="proximos" || operation=="próximos")end=start.AddDays(7);
            else if(operation.StartsWith("intervalo ",StringComparison.Ordinal)){
                var dates=operation.Substring(10).Split(' ');
                if(dates.Length!=2 || !ParseDate(dates[0],out start) || !ParseDate(dates[1],out end) ||
                    end<=start || (end-start).TotalDays>31)return null;
            }else if(operation!="" && operation!="hoy")return null;
            return new Uri(endpoint+"calendar/calendarView?$select=subject,start,end,webLink,isCancelled,showAs&$top=20&$orderby=start/dateTime&startDateTime="+
                Uri.EscapeDataString(new DateTimeOffset(start).ToString("o"))+"&endDateTime="+Uri.EscapeDataString(new DateTimeOffset(end).ToString("o")));
        }

        internal static string Conflicts(IEnumerable<IDictionary<string,object>> records)
        {
            var range=records.Select(row=>Tuple.Create(EventTime(row,"start"),EventTime(row,"end")))
                .Where(x=>x.Item1.HasValue && x.Item2.HasValue && x.Item2>x.Item1).OrderBy(x=>x.Item1).ToArray();
            var latest=DateTimeOffset.MinValue;
            int conflicts=0;
            foreach(var item in range)
            {
                if(item.Item1.Value<latest)conflicts++;
                if(item.Item2.Value>latest)latest=item.Item2.Value;
            }
            return range.Length==0?"":"\nEventos superpuestos detectados en los datos recibidos: "+conflicts+". Horas devueltas en UTC.";
        }

        static DateTimeOffset? EventTime(IDictionary<string,object> row,string key)
        {
            object value,date;
            var time=row.TryGetValue(key,out value)?value as IDictionary<string,object>:null;
            DateTimeOffset parsed;
            return time!=null && time.TryGetValue("dateTime",out date) &&
                DateTimeOffset.TryParse(date as string,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out parsed)?
                (DateTimeOffset?)parsed:null;
        }

        static bool ParseDate(string text,out DateTime date)
        {return DateTime.TryParseExact(text,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date);}
        static bool AnyControl(this string value){foreach(char c in value)if(Char.IsControl(c))return true;return false;}
    }
}
