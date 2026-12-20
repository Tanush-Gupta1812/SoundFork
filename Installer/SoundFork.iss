#define MyAppName "SoundFork"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "SoundFork"
#define MyAppURL "https://soundfork.fabmoda.in"
#define MyAppExeName "SoundFork.App.exe"

#ifndef SourceDir
  #define SourceDir "..\dist\SoundFork-win-x64"
#endif

[Setup]
AppId={{8D6B5E2E-4F2C-4E11-9F6A-2A7E9B4C1D01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\dist
OutputBaseFilename=SoundFork-Setup-win-x64
SetupIconFile=..\Src\SoundFork.App\Assets\SoundFork.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\SoundFork.DriverSetup.exe"; Parameters: "install ""{app}\driver\SoundForkSpeaker.inf"" ""ROOT\SoundForkSpeaker"""; StatusMsg: "Installing SoundFork Speaker virtual audio driver..."; Flags: shellexec runhidden waituntilterminated; Check: SoundForkDriverExists; Verb: runas
Filename: "{app}\SoundFork.DriverSetup.exe"; Parameters: "install ""{app}\driver\VirtualAudioDriver.inf"" ""ROOT\VirtualAudioDriver"""; StatusMsg: "Installing Virtual Audio Driver..."; Flags: shellexec runhidden waituntilterminated; Check: VirtualAudioDriverExists; Verb: runas
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\SoundFork.DriverSetup.exe"; Parameters: "uninstall ""ROOT\SoundForkSpeaker"" ""SoundForkSpeaker.inf"""; RunOnceId: "UninstallSoundForkDriver"; Flags: shellexec runhidden waituntilterminated; Check: SoundForkDriverExists; Verb: runas
Filename: "{app}\SoundFork.DriverSetup.exe"; Parameters: "uninstall ""ROOT\VirtualAudioDriver"" ""VirtualAudioDriver.inf"""; RunOnceId: "UninstallVirtualAudioDriver"; Flags: shellexec runhidden waituntilterminated; Check: VirtualAudioDriverExists; Verb: runas

[Code]
function SoundForkDriverExists(): Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\driver\SoundForkSpeaker.inf'));
end;

function VirtualAudioDriverExists(): Boolean;
begin
  Result := (not SoundForkDriverExists()) and FileExists(ExpandConstant('{app}\driver\VirtualAudioDriver.inf'));
end;
