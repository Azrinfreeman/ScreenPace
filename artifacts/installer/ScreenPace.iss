; Build from ..\<version>\ScreenPace.exe using the version in ScreenPace.csproj.
; ISCC.exe /DAppVersion=2.0.0 ScreenPace.iss
#define AppName "ScreenPace"
#ifndef AppVersion
  #error Pass /DAppVersion with the published ScreenPace version.
#endif
#define AppExe "ScreenPace.exe"
#define AppGuid "{6E1B7C52-4D0A-4B8E-9F3A-7A2C5D1E8B90}"
#define UninstallKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppGuid + "_is1"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{#AppGuid}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Azrinfreeman
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
UsePreviousAppDir=not IsLegacyInstall
UsePreviousGroup=not IsLegacyInstall
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=.
OutputBaseFilename=ScreenPace-Setup-{#AppVersion}
SetupIconFile=..\..\Assets\screenpace.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=force
CloseApplicationsFilter=ScreenPace.exe,HzSwitcher.exe
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "enableStartup"; Description: "Enable launch at Windows sign-in (minimized to tray)"; Flags: unchecked; Check: not HasStartupEntry

[Files]
Source: "..\{#AppVersion}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "{#AppName}"; ValueData: "{code:StartupCommand}"; Flags: uninsdeletevalue; Check: KeepStartupEnabled

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/IM {#AppExe} /F"; Flags: runhidden; RunOnceId: "KillScreenPace"

[Code]
const
  LegacyName = 'HzSwitcher';
  LegacyExe = 'HzSwitcher.exe';
  UninstallKey = '{#UninstallKey}';
  RunKey = '{#RunKey}';

var
  LegacyDir, LegacyGroup, LegacyUninstaller: String;

function IsLegacyInstall: Boolean;
var
  DisplayName: String;
begin
  Result := RegQueryStringValue(HKA, UninstallKey, 'DisplayName', DisplayName) and
    ((DisplayName = LegacyName) or (Pos(LegacyName + ' ', DisplayName) = 1));
end;

function ReadStartupEntry(var Command: String): Boolean;
begin
  Result := RegQueryStringValue(HKCU, RunKey, '{#AppName}', Command) and (Trim(Command) <> '');
  if not Result then
    Result := RegQueryStringValue(HKCU, RunKey, LegacyName, Command) and (Trim(Command) <> '');
end;

function HasStartupEntry: Boolean;
var
  Command: String;
begin
  Result := ReadStartupEntry(Command);
end;

function KeepStartupEnabled: Boolean;
begin
  Result := HasStartupEntry or WizardIsTaskSelected('enableStartup');
end;

function StartupCommand(Param: String): String;
var
  PreviousCommand, MinimizedFlag: String;
begin
  Result := '"' + ExpandConstant('{app}\{#AppExe}') + '"';
  MinimizedFlag := ' --minimized';
  if ReadStartupEntry(PreviousCommand) then
  begin
    PreviousCommand := Lowercase(Trim(PreviousCommand));
    if Copy(PreviousCommand, Length(PreviousCommand) - Length(MinimizedFlag) + 1,
      Length(MinimizedFlag)) = MinimizedFlag then
      Result := Result + MinimizedFlag;
  end
  else
    Result := Result + MinimizedFlag;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  OtherScope: Integer;
  UninstallCommand, UninstallName: String;
begin
  Result := '';
  if IsAdminInstallMode then
    OtherScope := HKCU
  else
    OtherScope := HKLM;
  if RegKeyExists(OtherScope, UninstallKey) then
  begin
    Result := 'An installation already exists in the other installation mode. ' +
      'Run Setup again and choose the same mode as the existing installation.';
    Exit;
  end;

  if not IsLegacyInstall then
    Exit;

  RegQueryStringValue(HKA, UninstallKey, 'Inno Setup: App Path', LegacyDir);
  RegQueryStringValue(HKA, UninstallKey, 'Inno Setup: Icon Group', LegacyGroup);
  RegQueryStringValue(HKA, UninstallKey, 'UninstallString', UninstallCommand);
  UninstallCommand := RemoveQuotes(UninstallCommand);
  UninstallName := Lowercase(ExtractFileName(UninstallCommand));
  if (LegacyDir <> '') and
    (CompareText(ExtractFileDir(UninstallCommand), LegacyDir) = 0) and
    (Length(UninstallName) = 12) and (Copy(UninstallName, 1, 5) = 'unins') and
    (ExtractFileExt(UninstallName) = '.exe') then
    LegacyUninstaller := UninstallCommand;
end;

procedure RegisterExtraCloseApplicationsResources;
begin
  if LegacyDir <> '' then
    RegisterExtraCloseApplicationsResource(False, AddBackslash(LegacyDir) + LegacyExe);
end;

procedure DeleteLegacyFile(const FileName: String);
begin
  if FileExists(FileName) and not DeleteFile(FileName) then
    Log('Could not remove legacy file: ' + FileName);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  LegacyProgramsDir, Command: String;
begin
  if CurStep <> ssPostInstall then
    Exit;

  { Retire the old startup entry only after its replacement has been written. }
  if RegQueryStringValue(HKCU, RunKey, '{#AppName}', Command) and
    (CompareText(Command, StartupCommand('')) = 0) then
    RegDeleteValue(HKCU, RunKey, LegacyName);

  if LegacyDir = '' then
    Exit;

  { Keep the previous install usable until the new files and registration exist. }
  DeleteLegacyFile(AddBackslash(LegacyDir) + LegacyExe);
  DeleteLegacyFile(ExpandConstant('{autodesktop}\HzSwitcher.lnk'));
  if LegacyGroup <> '' then
  begin
    LegacyProgramsDir := ExpandConstant('{autoprograms}\') + LegacyGroup;
    DeleteLegacyFile(AddBackslash(LegacyProgramsDir) + 'HzSwitcher.lnk');
    RemoveDir(LegacyProgramsDir);
  end;

  if CompareText(LegacyDir, ExpandConstant('{app}')) <> 0 then
  begin
    if LegacyUninstaller <> '' then
    begin
      DeleteLegacyFile(LegacyUninstaller);
      DeleteLegacyFile(ChangeFileExt(LegacyUninstaller, '.dat'));
      DeleteLegacyFile(ChangeFileExt(LegacyUninstaller, '.msg'));
    end;
    RemoveDir(LegacyDir);
  end;
end;
