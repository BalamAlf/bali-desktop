using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        const string LiveQuestion="¿Qué es una VPN?";
        bool deepSeekLiveCheck,liveStarted,livePartial,liveSpeaking;
        DeepSeekLiveTransport liveTransport;
        int liveUsageBefore;
        double liveSent;
        void DeepSeekLiveTick(double now)
        {
            try
            {
                if(!liveStarted)
                {
                    if(now<2)return;
                    liveStarted=true;liveSent=now;
                    BeginDeepSeekLiveCheck();
                    return;
                }
                livePartial|=compactLive!=null;
                liveSpeaking|=speaking;
                if(now-liveSent>72)throw new TimeoutException("Tiempo agotado durante la verificación local.");
                if(busyConversation || speaking || speechPending)return;
                var row=usageLedger.Rows.LastOrDefault();
                bool recorded=usageLedger.Rows.Count==liveUsageBefore+1 && row!=null;
                WriteResult("POST observados: "+liveTransport.Posts+" · HTTP "+liveTransport.Status+
                    " · fragmentos de contenido: "+liveTransport.Fragments+" · streaming visible: "+livePartial);
                if(recorded)WriteResult(String.Format(CultureInfo.InvariantCulture,
                    "Consumo · {0} · entrada {1} · salida {2} · total {3} · USD estimados {4:0.0000000} · {5} ms",
                    row.Status,row.Input,row.Output,row.Total,row.Estimated,row.Milliseconds));
                var reply=session.LastOrDefault(x=>x.Role=="assistant");
                SmartResult(liveTransport.Posts==1 && liveTransport.Status==200 && liveTransport.Fragments>0 &&
                    recorded && row.Status=="Completada" && reply!=null && compactWindow.IsVisible && panel==null,
                    "Respuesta real de DeepSeek en el mismo panel flotante");
                SmartResult(liveSpeaking && visemeCount>0 && wordCount>0 && lipStatus=="Reproducción finalizada.",
                    "Microsoft Helena Desktop completó la locución de la respuesta real");
                Capture(compactWindow,"respuesta-real.png");
                Shutdown(smartFailed?1:0);
            }
            catch(Exception error)
            {
                SmartResult(false,"Verificación real detenida · "+DeepSeekDiagnostics.Chain(error));
                Shutdown(1);
            }
        }
        void BeginDeepSeekLiveCheck()
        {
            var usual=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BaliDesktop");
            if(String.Equals(Path.GetFullPath(usual).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(store.Folder).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El ensayo requiere una carpeta aislada.");
            using(File.Open(Path.Combine(store.Folder,"deepseek-live-attempt"),FileMode.CreateNew)) {}
            var configured=new Store(usual).Load().Intelligence;
            if(!configured.Enabled || !configured.Verified)throw new InvalidOperationException("Proveedor desactivado o sin verificar.");
            settings.Intelligence=configured.Snapshot();
            var options=settings.Intelligence;
            options.ShareHistory=options.ShareState=options.ShareHabits=options.ShareMemories=false;
            options.Remember=options.VoiceTopicContext=options.AutoOpenVoiceChat=false;
            options.Output=Math.Min(options.Output,64);
            settings.Voice=true;
            settings.VoiceName="Microsoft Helena Desktop";
            settings.Volume=18;
            settings.Experience.CompactResponse=2;
            vault=new CredentialVault(usual);
            usageLedger=new UsageLedger(usual);
            liveUsageBefore=usageLedger.Rows.Count;
            liveTransport=new DeepSeekLiveTransport();
            chatService=new ConversationService(usageLedger,liveTransport);
            TogglePetLife(true);
            OpenFloatingWriting();
            compactInput.Text=LiveQuestion;
            SendCompact(false);
            if(!busyConversation)throw new InvalidOperationException("La consulta no llegó al coordinador.");
        }

        sealed class DeepSeekLiveTransport : IStreamingConversationProvider
        {
            sealed class TraceHeaders : DelegatingHandler
            {
                readonly DeepSeekLiveTransport trace;
                internal TraceHeaders(DeepSeekLiveTransport trace)
                    :base(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){this.trace=trace;}
                protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel)
                {
                    if(Interlocked.Increment(ref trace.Posts)!=1)throw new InvalidOperationException("Se autorizó una sola solicitud real.");
                    var response=await base.SendAsync(request,cancel).ConfigureAwait(false);
                    trace.Status=(int)response.StatusCode;
                    return response;
                }
            }
            internal int Posts,Status,Fragments;
            public async Task<ProviderUsage> StreamAsync(string key,IntelligenceSettings options,IList<ChatLine> messages,
                Action<string> chunk,Action<ProviderUsage> usage,CancellationToken cancel)
            {
                if(messages.Count!=2 || messages[0].Role!="system" || messages[1].Role!="user" || messages[1].Text!=LiveQuestion)
                    throw new InvalidOperationException("El ensayo usa solo la pregunta autorizada.");
                using(var provider=new DeepSeekProvider(new TraceHeaders(this)))
                    return await provider.StreamAsync(key,options,messages,part=>{Fragments++;chunk(part);},usage,cancel).ConfigureAwait(false);
            }
        }
    }
}