[Setup]
AppId=Wave.DownloadManager
AppName=Wave Download Manager
AppVersion=0.6.8
VersionInfoVersion=0.6.8.0
DefaultDirName={localappdata}\Programs\Wave
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
WizardStyle=modern
SetupIconFile=src\Wave.ico
UninstallDisplayIcon={app}\Wave.exe
OutputDir=out
OutputBaseFilename=Wave-Setup-0.6.8
ShowLanguageDialog=yes
Compression=lzma2/ultra64
LZMAUseSeparateProcess=yes
LZMADictionarySize=196608
SolidCompression=yes
DisableProgramGroupPage=yes
UsePreviousTasks=yes
[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
[CustomMessages]
tr.StartWave=Windows ile birlikte Wave’i başlat
en.StartWave=Start Wave with Windows
[Tasks]
Name: startup; Description: "{cm:StartWave}"; Check: FirstInstall
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "out\Wave-0.6.8\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Excludes: "*.pdb"
[Icons]
Name: "{userprograms}\Wave"; Filename: "{app}\Wave.exe"
Name: "{userdesktop}\Wave"; Filename: "{app}\Wave.exe"; Tasks: desktopicon
[InstallDelete]
Type: files; Name: "{userdesktop}\Wave.lnk"; Check: RemoveOldShortcut
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "WaveDownloadManager"; ValueData: """{app}\Wave.exe"" --startup"; Check: EnableStartup
Root: HKCU; Subkey: "Software\Wave"; ValueType: string; ValueName: "Language"; ValueData: "{language}"; Flags: createvalueifdoesntexist
Root: HKCU; Subkey: "Software\Classes\akis"; ValueType: string; ValueData: "URL:Wave Download Manager"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\akis"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\akis\shell\open\command"; ValueType: string; ValueData: """{app}\Wave.exe"" ""%1"""
Root: HKCU; Subkey: "Software\Mozilla\NativeMessagingHosts\wave.manager"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Google\Chrome\NativeMessagingHosts\wave.manager"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Microsoft\Edge\NativeMessagingHosts\wave.manager"; Flags: uninsdeletekey
[Run]
Filename: "{app}\Wave.exe"; Parameters: "--register-browser"; Flags: runhidden waituntilterminated; Check: HadBrowserLink
Filename: "{app}\Wave.exe"; Description: "{cm:LaunchProgram,Wave}"; Flags: postinstall nowait skipifsilent
Filename: "{app}\Wave.exe"; Flags: nowait; Check: IsUpdate
[Code]
function HadBrowserLink(): Boolean;
begin
 Result := RegValueExists(HKCU,'Software\Mozilla\NativeMessagingHosts\wave.manager','');
end;
function IsUpdate(): Boolean;
begin
 Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;
const
 RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
 RunName = 'WaveDownloadManager';
var
 NewInstall: Boolean;
function InitializeSetup(): Boolean;
begin
 NewInstall := not IsUpdate() and not RegKeyExists(HKCU,'Software\Microsoft\Windows\CurrentVersion\Uninstall\Wave.DownloadManager_is1');
 Result := True;
end;
function FirstInstall(): Boolean;
begin
 Result := NewInstall;
end;
function EnableStartup(): Boolean;
begin
 if NewInstall then Result := WizardIsTaskSelected('startup')
 else Result := RegValueExists(HKCU,RunKey,RunName);
end;
procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
 if Step = usUninstall then RegDeleteValue(HKCU,RunKey,RunName);
end;
function RemoveOldShortcut(): Boolean;
begin
 Result := 
   not WizardIsTaskSelected('desktopicon') and RegValueExists(HKCU,'Software\Wave','Desktop');
end;
procedure CurStepChanged(Step: TSetupStep);
begin
 if Step = ssPostInstall then begin
   if WizardIsTaskSelected('desktopicon') then RegWriteStringValue(HKCU,'Software\Wave','Desktop','1')
   else RegDeleteValue(HKCU,'Software\Wave','Desktop');
 end;
end;
