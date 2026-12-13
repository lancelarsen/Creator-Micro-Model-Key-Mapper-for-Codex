#define Product "Creator Micro - Model Key Mapper for Codex"
#define Helper "CodexMicroPresets.exe"
#define Release GetStringFileInfo("..\publish\CodexMicroPresets.exe", "ProductVersion")
[Setup]
AppId=CreatorMicroModelKeys
AppName={#Product}
AppVersion={#Release}
VersionInfoVersion={#Release}
AppPublisher=Lance Larsen
DefaultDirName={localappdata}\CreatorMicroModelKeys
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.17763
OutputDir=..\artifacts
OutputBaseFilename=CreatorMicroSetup
SetupIconFile=..\assets\codex-micro-presets.ico
UninstallDisplayIcon={app}\{#Helper}
Compression=lzma2/fast
SolidCompression=yes
RestartApplications=no
CloseApplications=yes
WizardStyle=modern
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs
[Icons]
Name: "{userprograms}\{#Product}"; Filename: "{app}\{#Helper}"; Parameters: "--settings"
Name: "{userstartup}\{#Product}"; Filename: "{app}\{#Helper}"; Parameters: "--listen"; Check: WantsStartup
[Run]
Filename: "{app}\{#Helper}"; Parameters: "--listen --settings"; Flags: nowait skipifdoesntexist; Check: StartMapper
[UninstallRun]
Filename: "{app}\{#Helper}"; Parameters: "--stop"; Flags: runhidden waituntilterminated skipifdoesntexist
[Code]
var AutoStart, Stopped, Finished: Boolean;
function WantsStartup: Boolean;
begin
  Result := AutoStart;
end;
function StartMapper: Boolean;
begin
  Result := ExpandConstant('{param:NoLaunch|0}') <> '1';
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
var Code: Integer;
begin
  Result := '';
  AutoStart := not FileExists(ExpandConstant('{app}\{#Helper}')) or
    FileExists(ExpandConstant('{userstartup}\{#Product}.lnk'));
  if FileExists(ExpandConstant('{app}\{#Helper}')) then begin
    if not Exec(ExpandConstant('{app}\{#Helper}'), '--stop', '', SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
      Result := 'Close the mapper and try again.'
    else Stopped := True;
  end;
end;
procedure CurStepChanged(Step: TSetupStep);
begin
  if Step = ssPostInstall then Finished := True;
end;
procedure DeinitializeSetup;
var Code: Integer;
begin
  if Stopped and not Finished then
    Exec(ExpandConstant('{app}\{#Helper}'), '--listen', '', SW_HIDE, ewNoWait, Code);
end;
