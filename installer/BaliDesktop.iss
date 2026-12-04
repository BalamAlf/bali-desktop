#ifndef PayloadDir
  #error Supply PayloadDir using Build-Installer.ps1.
#endif
#ifndef OutputFolder
  #error Supply OutputFolder using Build-Installer.ps1.
#endif
#ifndef ProductVersion
  #define ProductVersion "1.10.1"
#endif
#ifndef OutputName
  #define OutputName "BaliDesktop-1.10.1-RC1-Setup-x64"
#endif
#define AppName "Bali Desktop"
[Setup]
AppId={{C74D4415-0B64-42F4-8719-3FD3D042C9B1}
AppName={#AppName}
AppVersion={#ProductVersion}
AppVerName=Bali Desktop {#ProductVersion}
AppPublisher=Bali Desktop
AppPublisherURL=https://github.com/BalamAlf/bali-desktop
AppSupportURL=https://github.com/BalamAlf/bali-desktop/issues
AppUpdatesURL=https://github.com/BalamAlf/bali-desktop/releases
VersionInfoVersion={#ProductVersion}
DefaultDirName={localappdata}\Programs\Bali Desktop
DefaultGroupName=Bali Desktop
DisableProgramGroupPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.17763
OutputDir={#OutputFolder}
OutputBaseFilename={#OutputName}
SetupIconFile=BaliDesktop.ico
UninstallDisplayIcon={app}\BaliDesktop.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
CloseApplications=no
RestartApplications=no
AppMutex=Local\BaliDesktop
DisableWelcomePage=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; Flags: unchecked
Name: "startup"; Description: "Iniciar Bali al entrar en Windows"; Flags: unchecked

[Files]
Source: "{#PayloadDir}\BaliDesktop.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion
#ifdef IncludeDistribution
Source: "{#PayloadDir}\stt\*"; DestDir: "{app}\stt"; Flags: ignoreversion
Source: "{#PayloadDir}\LEEME.txt"; DestDir: "{app}"; Flags: ignoreversion
#endif

#ifdef IncludeAccessibility
Source: "{#PayloadDir}\Borrador.html"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PayloadDir}\skills\examples\*"; DestDir: "{app}\skills\examples"; Flags: ignoreversion recursesubdirs
#endif

#ifdef IncludeManual
Source: "{#PayloadDir}\BaliDesktop-*-Manual-ES.pdf"; DestDir: "{app}"; Flags: ignoreversion
#endif

[Icons]
Name: "{group}\Bali Desktop"; Filename: "{app}\BaliDesktop.exe"; IconFilename: "{app}\BaliDesktop.exe"
Name: "{userdesktop}\Bali Desktop"; Filename: "{app}\BaliDesktop.exe"; Tasks: desktopicon
Name: "{userstartup}\Bali Desktop"; Filename: "{app}\BaliDesktop.exe"; Tasks: startup

[Run]
Filename: "{app}\BaliDesktop.exe"; Description: "Abrir Bali Desktop"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
var
  ReleaseNumber: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32,
    'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', ReleaseNumber)
    and (ReleaseNumber >= 533320);
  if not Result then
    MsgBox('Bali Desktop necesita .NET Framework 4.8.1. Instálalo desde Microsoft y vuelve a ejecutar este instalador.',
      mbError, MB_OK);
end;
