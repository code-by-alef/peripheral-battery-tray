[Setup]
AppId=PeripheralBatteryTray
AppName=Peripheral Battery Tray
AppVersion=0.3.0
AppPublisher=code-by-alef
AppPublisherURL=https://github.com/code-by-alef/peripheral-battery-tray
DefaultDirName={localappdata}\Programs\PeripheralBatteryTray
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename=PeripheralBatteryTray-Setup-x64
VersionInfoVersion=0.3.0.0
SetupIconFile=..\assets\PeripheralBatteryTray.ico
Compression=lzma2
WizardStyle=modern
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\PeripheralBatteryTray.exe
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
[CustomMessages]
ptbr.Start=Iniciar com o Windows
en.Start=Start with Windows
ptbr.Clear=Excluir também as preferências e os logs do Peripheral Battery Tray?
en.Clear=Also delete Peripheral Battery Tray preferences and logs?
[Tasks]
Name: "auto"; Description: "{cm:Start}"; Flags: unchecked
[Files]
Source: "..\build\PeripheralBatteryTray.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"
Source: "..\THIRD_PARTY_NOTICES"; DestDir: "{app}"
Source: "..\assets\PeripheralBatteryTray.ico"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Peripheral Battery Tray"; Filename: "{app}\PeripheralBatteryTray.exe"; IconFilename: "{app}\PeripheralBatteryTray.ico"; IconIndex: 0
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "PeripheralBatteryTray"; ValueData: """{app}\PeripheralBatteryTray.exe"""; Tasks: auto
[Run]
Filename: "{app}\PeripheralBatteryTray.exe"; Description: "{cm:LaunchProgram,Peripheral Battery Tray}"; Flags: postinstall nowait skipifsilent
[Code]
function InitializeSetup: Boolean;
var release: Cardinal;
begin
 Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full','Release',release) and (release>=528040);
 if not Result then MsgBox('Microsoft .NET Framework 4.8+ required.', mbError, MB_OK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var value, base: String;
begin
 if Step=usPostUninstall then begin
   if RegQueryStringValue(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','PeripheralBatteryTray',value) then
     if value=ExpandConstant('"{app}\PeripheralBatteryTray.exe"') then
       RegDeleteValue(HKCU,'Software\Microsoft\Windows\CurrentVersion\Run','PeripheralBatteryTray');
   if not UninstallSilent then
     if MsgBox(CustomMessage('Clear'),mbConfirmation,MB_YESNO or MB_DEFBUTTON2)=IDYES then begin
       base:=ExpandConstant('{localappdata}\PeripheralBatteryTray\');
       DeleteFile(base+'preferences.json');
       DeleteFile(base+'battery.log');
       DeleteFile(base+'battery.log.old');
       RemoveDir(base);
     end;
 end;
end;
