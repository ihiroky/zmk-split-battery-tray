#define AppName "ZMK Split Battery Tray"
#define LegacyAppName "ZMK Split Battery"
#define AppExe "BatteryTray.exe"

[Setup]
AppId=ZmkSplitBatteryTray
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\ZmkSplitBatteryTray
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=Local\ZmkSplitBatteryTray
SetupIconFile=..\BatteryTray\Battery.ico
UninstallDisplayIcon={app}\{#AppExe}
VersionInfoDescription={#AppName} Setup
VersionInfoProductName={#AppName}
OutputBaseFilename=ZMK-Split-Battery-Tray-Setup-x64
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[Files]
Source: "{#PublishDirectory}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
Type: files; Name: "{autoprograms}\{#LegacyAppName}.lnk"
Type: files; Name: "{autodesktop}\{#LegacyAppName}.lnk"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userstartup}\{#AppName}.lnk"
Type: files; Name: "{userstartup}\{#LegacyAppName}.lnk"

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  LegacyShortcut, StartupShortcut: String;
begin
  if CurStep <> ssPostInstall then
    Exit;
  LegacyShortcut := ExpandConstant('{userstartup}\{#LegacyAppName}.lnk');
  if not FileExists(LegacyShortcut) then
    Exit;
  StartupShortcut := ExpandConstant('{userstartup}\{#AppName}.lnk');
  if FileExists(StartupShortcut) then
    DeleteFile(LegacyShortcut)
  else
    RenameFile(LegacyShortcut, StartupShortcut);
end;
