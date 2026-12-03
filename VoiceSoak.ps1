param([Parameter(Mandatory=$true)][string]$Executable,[Parameter(Mandatory=$true)][string]$Report)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
$t=[Reflection.Assembly]::LoadFrom((Resolve-Path $Executable)).GetType('BaliDesktop.BaliApp')
$factory=$t.GetMethod('NewWakeEngine',[Reflection.BindingFlags]'NonPublic,Static')
$accept=$t.GetMethod('WakeMatch',[Reflection.BindingFlags]'NonPublic,Static')
$format=New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(16000,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)
$synth=New-Object System.Speech.Synthesis.SpeechSynthesizer
$synth.SelectVoice(($synth.GetInstalledVoices() | Where-Object {$_.VoiceInfo.Name -like '*Helena*'} | Select-Object -First 1).VoiceInfo.Name)
$clips=@{}
foreach($phrase in @('Bali','Te escucho','Hoy tengo una pregunta')){
 $stream=New-Object IO.MemoryStream
 $synth.SetOutputToAudioStream($stream,$format);$synth.Speak($phrase);$synth.SetOutputToNull()
 $stream.Write((New-Object byte[] 32000),0,32000);$clips[$phrase]=$stream.ToArray();$stream.Dispose()
}
$synth.Dispose()
$clips['silencio']=New-Object byte[] 64000
$engine=$factory.Invoke($null,$null)
$watch=[Diagnostics.Stopwatch]::StartNew()
$phrases=@('Bali','silencio','Te escucho','Hoy tengo una pregunta')
$index=0;$wrong=0
"seconds,workingMiB,privateMiB,cpuSeconds,completed,errors" | Set-Content $Report
try{
 do {
 $phrase=$phrases[$index % 4];$stream=New-Object IO.MemoryStream(,$clips[$phrase])
 try{
 $engine.SetInputToAudioStream($stream,$format);$hit=$engine.Recognize()
 if($accept.Invoke($null,(,$hit)) -ne ($phrase -eq 'Bali')){$wrong++}
 }finally{$engine.SetInputToNull();$stream.Dispose()}
 $index++;$p=[Diagnostics.Process]::GetCurrentProcess()
 ('{0},{1},{2},{3},{4},{5}' -f [int]$watch.Elapsed.TotalSeconds,[int]($p.WorkingSet64/1MB),[int]($p.PrivateMemorySize64/1MB),[int]$p.TotalProcessorTime.TotalSeconds,$index,$wrong) | Add-Content $Report
 $p.Dispose()
 if($watch.Elapsed.TotalSeconds -lt 1800){Start-Sleep -Seconds 5}
 }while($watch.Elapsed.TotalSeconds -lt 1800)
}finally{$engine.Dispose()}
"duracionSegundos=$([int]$watch.Elapsed.TotalSeconds) ciclos=$index errores=$wrong" | Add-Content $Report
if($wrong){exit 1}
