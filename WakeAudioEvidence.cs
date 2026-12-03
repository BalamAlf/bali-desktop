using System;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Speech.AudioFormat;

namespace BaliDesktop
{
    static partial class Tests
    {
        public static int WakeAudio(string folder)
        {
            Directory.CreateDirectory(folder);
            using(var log=File.CreateText(Path.Combine(folder,"wake.txt")))
            using(var synth=new SpeechSynthesizer())
            {
                synth.SelectVoice(synth.GetInstalledVoices().First(x=>x.Enabled && x.VoiceInfo.Name.Contains("Helena")).VoiceInfo.Name);
                bool pass=true;
                foreach(string phrase in new[]{"Bali","Te escucho","Hoy tengo una pregunta","Bali"})
                using(var engine=BaliApp.NewWakeEngine())
                using(var pcm=new MemoryStream())
                {
                    var format=new SpeechAudioFormatInfo(16000,AudioBitsPerSample.Sixteen,AudioChannel.Mono);
                    synth.SetOutputToAudioStream(pcm,format);synth.Speak(phrase);synth.SetOutputToNull();
                    pcm.Write(new byte[32000],0,32000);pcm.Position=0;engine.SetInputToAudioStream(pcm,format);
                    var hit=engine.Recognize();bool ok=BaliApp.WakeMatch(hit)==(phrase=="Bali");pass&=ok;
                    log.WriteLine("{0} · Helena / {1} · {2} · {3}",ok?"PASS":"FAIL",engine.RecognizerInfo.Culture,phrase,hit==null?"rechazado":hit.Confidence.ToString("0.00"));
                }
                return pass?0:1;
            }
        }
    }
}