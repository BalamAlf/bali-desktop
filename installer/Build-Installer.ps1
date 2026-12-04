param(
    [Parameter(Mandatory=$true)][string]$Compiler,
    [string]$BuildDirectory=(Join-Path $PSScriptRoot '..\dist\1.10.1-release'),
    [string]$OutputDirectory=(Join-Path $PSScriptRoot '..\dist\release'),
    [ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version='1.10.1',
    [ValidatePattern('^[A-Za-z0-9.-]+$')][string]$OutputName='BaliDesktop-1.10.1-RC1-Setup-x64',
    [switch]$Distribution
)
$ErrorActionPreference='Stop'
$inputPath=(Resolve-Path -LiteralPath $BuildDirectory).Path
$dest=(New-Item -ItemType Directory -Force -Path $OutputDirectory).FullName
$stage=(New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ('BaliInstaller-'+[Guid]::NewGuid().ToString('N')))).FullName
$licenseDir=(New-Item -ItemType Directory -Path (Join-Path $stage 'licenses')).FullName
$payload=@('BaliDesktop.exe','Microsoft.Bcl.HashCode.dll','System.Buffers.dll','System.Memory.dll','System.Numerics.Vectors.dll',
   'System.Runtime.CompilerServices.Unsafe.dll','UglyToad.PdfPig.Core.dll','UglyToad.PdfPig.dll','UglyToad.PdfPig.DocumentLayoutAnalysis.dll',
   'UglyToad.PdfPig.Fonts.dll','UglyToad.PdfPig.Package.dll','UglyToad.PdfPig.Tokenization.dll','UglyToad.PdfPig.Tokens.dll')
foreach($name in $payload) { Copy-Item -LiteralPath (Join-Path $inputPath $name) -Destination $stage }
foreach($name in @('PdfPig-LICENSE.txt','PdfPig-NOTICES.txt')){
    Copy-Item -LiteralPath (Join-Path (Join-Path $inputPath 'licenses') $name) -Destination $licenseDir
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Microsoft-.NET-LICENSE.txt'),(Join-Path $PSScriptRoot 'THIRD-PARTY.md') -Destination $licenseDir
$definitions=@("/DPayloadDir=$stage","/DOutputFolder=$dest","/DProductVersion=$Version","/DOutputName=$OutputName")
if($Distribution){
    $speech=(New-Item -ItemType Directory -Path (Join-Path $stage 'stt')).FullName
    $speechSource=Join-Path $inputPath 'stt'
    $speechPayload=@('whisper-cli.exe','whisper.dll','ggml.dll','ggml-base.dll','ggml-cpu.dll','SDL2.dll',
        'ggml-tiny-q5_1.bin','ggml-base-q5_1.bin','LICENSE-whisper.txt')
    foreach($name in $speechPayload){Copy-Item -LiteralPath (Join-Path $speechSource $name) -Destination $speech}
    foreach($name in @('SDL2-LICENSE.txt','OpenAI-Whisper-LICENSE.txt','Inno-Setup-LICENSE.txt')){
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $licenseDir
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LEEME.txt') -Destination $stage
    if([version]$Version -ge [version]'1.17.1'){
        Copy-Item -LiteralPath (Join-Path $inputPath 'Borrador.html') -Destination $stage
        $examples=Join-Path $PSScriptRoot '..\skills\examples'
        foreach($example in Get-ChildItem -LiteralPath $examples -Directory){
            $folder=New-Item -ItemType Directory -Force -Path (Join-Path $stage ('skills\examples\'+$example.Name))
            foreach($item in @('SKILL.md','bali-skill.json')){Copy-Item -LiteralPath (Join-Path $example.FullName $item) -Destination $folder.FullName}
        }
        Get-ChildItem -LiteralPath (Join-Path $inputPath 'licenses') -File | Where-Object Name -Match '(LICENSE|NOTICES)' | Copy-Item -Destination $licenseDir -Force
        $definitions+='/DIncludeAccessibility'
    }
    $manualPath=Join-Path $inputPath ('BaliDesktop-'+$Version+'-RC1-Manual-ES.pdf')
    if(Test-Path -LiteralPath $manualPath){
        Copy-Item -LiteralPath $manualPath -Destination $stage
        Copy-Item -LiteralPath $manualPath -Destination $dest
        $definitions+='/DIncludeManual'
    }elseif([version]$Version -ge [version]'1.15.0'){throw 'La distribución requiere el manual PDF.'}
    $definitions+='/DIncludeDistribution'
}
& (Resolve-Path -LiteralPath $Compiler).Path @definitions (Join-Path $PSScriptRoot 'BaliDesktop.iss')
if($LASTEXITCODE -ne 0) { throw "Falló Inno Setup ($LASTEXITCODE)." }
$target=Join-Path $dest ($OutputName+'.exe')
$hash=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
$hash+'  '+[IO.Path]::GetFileName($target) | Set-Content -Encoding ascii -LiteralPath ($target+'.sha256')
Get-Item -LiteralPath $target
if($Distribution){
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=Join-Path $dest ('BaliDesktop-'+$Version+'-RC1-Portable-x64.zip')
    if(Test-Path -LiteralPath $zip){throw "Ya existe $zip. Usa una carpeta nueva para preparar otra candidata."}
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
    $files=@($target,$zip)
    if(Test-Path -LiteralPath $manualPath){$files+=Join-Path $dest ([IO.Path]::GetFileName($manualPath))}
    $sums=foreach($file in $files){
        (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($file)
    }
    $sums | Set-Content -Encoding ascii -LiteralPath (Join-Path $dest 'SHA256SUMS.txt')
    Get-Item -LiteralPath $zip
}
