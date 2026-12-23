; Builds dist\Caffeinate-Setup.exe with Inno Setup 6. Run "dotnet build -c Release" first.

#define Exe "..\dist\Caffeinate.exe"
#define Version GetStringFileInfo(Exe, "ProductVersion")

[Setup]
AppId={{0C4E7B52-6A0D-4B0E-9E57-3B1F3E6B7C11}
AppName=Caffeinate
AppVersion={#Version}
AppVerName=Caffeinate {#Version}
AppPublisher=msherman123
AppPublisherURL=https://github.com/msherman123/Caffeinate
VersionInfoVersion={#Version}
; For the current user only, so there is no admin prompt.
PrivilegesRequired=lowest
DefaultDirName={autopf}\Caffeinate
DisableDirPage=yes
DisableProgramGroupPage=yes
; Unticked boxes on an update leave the person's current choices alone.
UsePreviousTasks=no
; The first Windows 10 version that includes .NET Framework 4.8.
MinVersion=10.0.18362
OutputDir=..\dist
OutputBaseFilename=Caffeinate-Setup
SetupIconFile=..\assets\Caffeinate.ico
UninstallDisplayIcon={app}\Caffeinate.exe
UninstallDisplayName=Caffeinate
WizardStyle=modern dynamic
Compression=lzma2
SolidCompression=yes

[Tasks]
Name: startup; Description: "Start Caffeinate with Windows"; Flags: unchecked
Name: desktop; Description: "Add a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Caffeinate"; Filename: "{app}\Caffeinate.exe"
Name: "{autodesktop}\Caffeinate"; Filename: "{app}\Caffeinate.exe"; Tasks: desktop

[Registry]
; The same entry the app's own "Start with Windows" menu item uses. Removed in the code below.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Caffeinate"; ValueData: """{app}\Caffeinate.exe"" --tray"; Tasks: startup

[Run]
Filename: "{app}\Caffeinate.exe"; Description: "Open Caffeinate"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userappdata}\Caffeinate\settings.txt"
Type: dirifempty; Name: "{userappdata}\Caffeinate"

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

function CloseRunningCopy: Boolean;
var
  ExitCode: Integer;
  App: String;
begin
  App := ExpandConstant('{app}\Caffeinate.exe');
  Result := True;
  if FileExists(App) then
    Result := Exec(App, '--exit', '', SW_HIDE, ewWaitUntilTerminated, ExitCode) and (ExitCode = 0);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not CloseRunningCopy then
    Result := 'Caffeinate is still running. Right-click its tray icon, choose Exit, and try again.';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if CurUninstallStep <> usUninstall then Exit;
  CloseRunningCopy;
  { The entry can also be added from the app's menu, so remove it however it got there, }
  { unless it starts a copy kept somewhere else. }
  if RegQueryStringValue(HKCU, RunKey, 'Caffeinate', Command) and
     (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, RunKey, 'Caffeinate');
end;
