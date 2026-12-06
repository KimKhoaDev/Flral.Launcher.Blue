#ifndef MyAppVersion
  #define MyAppVersion "1.0.0.0"
#endif

[Setup]
AppId={{8D6B8E5C-4D4B-4D7A-9B6A-2A7C5E9F1D01}
AppName=Flarial Launcher
AppVersion={#MyAppVersion}
AppPublisher=KimKhoaDev
DefaultDirName={localappdata}\Programs\Flarial.Launcher
DefaultGroupName=Flarial Launcher
UninstallDisplayIcon={app}\Flarial.Launcher.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=Flarial.Launcher-setup
SetupIconFile=..\src\Flarial.Launcher\Resources\app.ico

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\Flarial.Launcher\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Flarial Launcher"; Filename: "{app}\Flarial.Launcher.exe"
Name: "{autodesktop}\Flarial Launcher"; Filename: "{app}\Flarial.Launcher.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Flarial.Launcher.exe"; Description: "{cm:LaunchProgram,Flarial Launcher}"; Flags: nowait postinstall skipifsilent
