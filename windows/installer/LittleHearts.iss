#ifndef AppVersion
  #error AppVersion must be supplied by the build script
#endif
#ifndef PublishDir
  #error PublishDir must be supplied by the build script
#endif

#ifdef LittleHeartsUpdateTrial
  #ifdef LittleHeartsPublic
    #error Public and update trial identities cannot be combined
  #endif
  #define ProductName "Little Hearts Update Trial"
  #define InstallerAppId "{{C942F908-9DFA-49EC-A75B-7CB7A323B292}"
  #define UninstallEntryName "{C942F908-9DFA-49EC-A75B-7CB7A323B292}_is1"
  #define InstallFolder "LittleHeartsUpdateTrial"
  #define ExecutableBaseName "LittleHeartsUpdateTrial"
  #define DataRoot "LittleHeartsUpdateTrial"
  #define LoginEntryName "LittleHeartsUpdateTrial"
  #define MutexName "Local\LittleHeartsUpdateTrial-default"
  #define QuitEventName "Local\LittleHeartsUpdateTrial-quit-default"
#else
#ifdef LittleHeartsPublic
  #define ProductName "Little Hearts"
  #define InstallerAppId "{{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}"
  #define UninstallEntryName "{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}_is1"
  #define InstallFolder "LittleHearts"
  #define ExecutableBaseName "LittleHearts"
  #define DataRoot "LittleHearts"
  #define LoginEntryName "LittleHearts"
  #define MutexName "Local\LittleHearts-default"
  #define QuitEventName "Local\LittleHearts-quit-default"
#else
  #define ProductName "Little Hearts Developer"
  #define InstallerAppId "{{E62719C1-DF04-4F59-A2E6-7294A14EFAB1}"
  #define UninstallEntryName "{E62719C1-DF04-4F59-A2E6-7294A14EFAB1}_is1"
  #define InstallFolder "LittleHeartsDeveloper"
  #define ExecutableBaseName "LittleHeartsDeveloper"
  #define DataRoot "LittleHeartsDeveloper"
  #define LoginEntryName "LittleHeartsDeveloper"
  #define MutexName "Local\LittleHeartsDeveloper-default"
  #define QuitEventName "Local\LittleHeartsDeveloper-quit-default"
#endif
#endif

[Setup]
AppId={#InstallerAppId}
AppName={#ProductName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\{#InstallFolder}
DefaultGroupName={#ProductName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename={#ExecutableBaseName}-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
CloseApplications=no
RestartApplications=no
UninstallDisplayIcon={app}\{#ExecutableBaseName}.exe

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#ProductName}"; Filename: "{app}\{#ExecutableBaseName}.exe"

[Run]
Filename: "{app}\{#ExecutableBaseName}.exe"; Flags: nowait; Check: ShouldRelaunch
Filename: "{app}\{#ExecutableBaseName}.exe"; Description: "Open {#ProductName}"; Flags: nowait postinstall skipifsilent; Check: not ShouldRelaunch

[Code]
function ShouldRelaunch(): Boolean;
var I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), '/RELAUNCH') = 0 then Result := True;
end;

function OpenEvent(dwDesiredAccess: LongWord; bInheritHandle: Boolean; lpName: String): THandle;
  external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(hEvent: THandle): Boolean;
  external 'SetEvent@kernel32.dll stdcall';
function CloseHandle(hObject: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';

var
  KeepPairing: Boolean;
  CleanupFailed: Boolean;
  ChoiceText: TNewStaticText;
  KeepCheck: TNewCheckBox;

function InitializeSetup(): Boolean;
var
  InstalledVersion, SetupVersion: Int64;
  InstalledVersionText, InstalledLocation, InstalledExecutable: String;
  VersionKnown, HasInstalledEntry: Boolean;
begin
  Result := True;
  HasInstalledEntry := RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#UninstallEntryName}');
  VersionKnown := RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#UninstallEntryName}', 'DisplayVersion', InstalledVersionText)
    and StrToVersion(InstalledVersionText, InstalledVersion);
  if not VersionKnown then begin
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#UninstallEntryName}', 'InstallLocation', InstalledLocation) and (InstalledLocation <> '') then
      InstalledExecutable := AddBackslash(InstalledLocation) + '{#ExecutableBaseName}.exe'
    else
      InstalledExecutable := ExpandConstant('{localappdata}\Programs\{#InstallFolder}\{#ExecutableBaseName}.exe');
    VersionKnown := GetPackedVersion(InstalledExecutable, InstalledVersion);
  end;
  if HasInstalledEntry and not VersionKnown then begin
    SuppressibleMsgBox('Could not check the installed {#ProductName} version. Setup stopped without changing the installation.', mbError, MB_OK, IDOK);
    Result := False;
    exit;
  end;
  if VersionKnown and StrToVersion('{#AppVersion}', SetupVersion) and (ComparePackedVersion(SetupVersion, InstalledVersion) < 0) then begin
    SuppressibleMsgBox('A newer version of {#ProductName} is already installed. Install that version or a newer one.', mbError, MB_OK, IDOK);
    Result := False;
  end;
end;

function RequestRunningAppToQuit(): Boolean;
var
  EventHandle: THandle;
  Attempt: Integer;
begin
  Result := True;
  if not CheckForMutexes('{#MutexName}') then exit;
  EventHandle := 0;
  for Attempt := 1 to 20 do begin
    EventHandle := OpenEvent($0002, False, '{#QuitEventName}');
    if EventHandle <> 0 then break;
    if not CheckForMutexes('{#MutexName}') then exit;
    Sleep(100);
  end;
  if EventHandle = 0 then begin
    Result := not CheckForMutexes('{#MutexName}');
    exit;
  end;
  try
    if not SetEvent(EventHandle) then begin
      Result := False;
      exit;
    end;
  finally
    CloseHandle(EventHandle);
  end;
  for Attempt := 1 to 100 do begin
    if not CheckForMutexes('{#MutexName}') then begin
      Result := True;
      exit;
    end;
    Sleep(100);
  end;
  Result := not CheckForMutexes('{#MutexName}');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not RequestRunningAppToQuit() then
    Result := 'Could not close {#ProductName}. Close it and try again.';
end;

function RemainingFiles(Dir: String): String;
var
  FindRec: TFindRec;
  Path: String;
begin
  Result := '';
  if FindFirst(Dir + '\*', FindRec) then begin
    try
      repeat
        if (FindRec.Name <> '.') and (FindRec.Name <> '..') then begin
          Path := Dir + '\' + FindRec.Name;
          if FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0 then
            Result := Result + RemainingFiles(Path)
          else Result := Result + #13#10 + Path;
        end;
      until not FindNext(FindRec);
    finally
      FindClose(FindRec);
    end;
  end;
  if (Result = '') and DirExists(Dir) then Result := #13#10 + Dir;
end;

function PrepareKeep(): Boolean;
var
  Code, Attempt: Integer;
  Paths, ReportFile: String;
  ReportText: AnsiString;
begin
  Result := False;
  ReportFile := ExpandConstant('{tmp}\{#ExecutableBaseName}-keep-failures.txt');
  for Attempt := 1 to 3 do begin
    Code := -1;
    DeleteFile(ReportFile);
    if Exec(ExpandConstant('{app}\{#ExecutableBaseName}.exe'), '--uninstall --keep-pairing --failure-report "' + ReportFile + '"', '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0) then begin
      Result := True;
      exit;
    end;
    Sleep(200);
  end;
  if not UninstallSilent or (Pos('/ASK', Uppercase(GetCmdTail)) > 0) then begin
    Paths := '';
    if LoadStringFromFile(ReportFile, ReportText) and (Trim(UTF8Decode(ReportText)) <> '') then Paths := #13#10 + Trim(UTF8Decode(ReportText));
    if Paths = '' then Paths := #13#10 + ExpandConstant('{localappdata}\{#DataRoot}\default\state.dat') + #13#10 + ExpandConstant('{localappdata}\{#DataRoot}\default\keys.dat');
    MsgBox('Couldn''t keep your pairing. Check these files, then try again, or uncheck the box:' + Paths, mbError, MB_OK);
  end;
end;

procedure UpdateChoice(Sender: TObject);
begin
  if KeepCheck.Checked then
    ChoiceText.Caption := 'These stay on this computer: your pairing keys, your name and picture, and your settings. Messages and your partner''s name and picture are erased. Reinstall within 30 days to stay linked.' + #13#10#13#10 + 'Files left:' + #13#10 + '%LOCALAPPDATA%\{#DataRoot}\default\state.dat' + #13#10 + '%LOCALAPPDATA%\{#DataRoot}\default\keys.dat'
  else
    ChoiceText.Caption := 'Unlinks your partner and erases everything {#ProductName} saved on this computer.';
end;

function InitializeUninstall(): Boolean;
var
  Form: TSetupForm;
  Button: TNewButton;
  ResultCode: Integer;
begin
  KeepPairing := True;
  Result := True;
  if not UninstallSilent then begin
    Exec(ExpandConstant('{uninstallexe}'), '/SILENT /NORESTART /ASK', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
    Result := False;
    exit;
  end;
  if UninstallSilent and (Pos('/ASK', Uppercase(GetCmdTail)) = 0) then begin
    Result := PrepareKeep();
    exit;
  end;
  // Only an explicit no-pairing result skips the choice; errors preserve the pairing.
  ResultCode := -1;
  if Exec(ExpandConstant('{app}\{#ExecutableBaseName}.exe'), '--check-pairing', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0) then begin
    KeepPairing := False;
    exit;
  end;
  Form := CreateCustomForm(ScaleX(440), ScaleY(250), False, True);
  try
    Form.Caption := 'Uninstall {#ProductName}?';
    Form.ClientWidth := ScaleX(440);
    Form.ClientHeight := ScaleY(250);
    Form.Position := poScreenCenter;
    KeepCheck := TNewCheckBox.Create(Form);
    KeepCheck.Parent := Form;
    KeepCheck.SetBounds(ScaleX(20), ScaleY(20), ScaleX(400), ScaleY(24));
    KeepCheck.Caption := 'Keep pairing for reinstall';
    KeepCheck.Checked := True;
    KeepCheck.OnClick := @UpdateChoice;
    ChoiceText := TNewStaticText.Create(Form);
    ChoiceText.Parent := Form;
    ChoiceText.SetBounds(ScaleX(20), ScaleY(58), ScaleX(400), ScaleY(130));
    ChoiceText.AutoSize := False;
    ChoiceText.WordWrap := True;
    UpdateChoice(nil);
    Button := TNewButton.Create(Form);
    Button.Parent := Form;
    Button.SetBounds(ScaleX(230), ScaleY(205), ScaleX(90), ScaleY(26));
    Button.Caption := 'Uninstall';
    Button.ModalResult := mrOk;
    Button.Default := True;
    Button := TNewButton.Create(Form);
    Button.Parent := Form;
    Button.SetBounds(ScaleX(330), ScaleY(205), ScaleX(90), ScaleY(26));
    Button.Caption := 'Cancel';
    Button.ModalResult := mrCancel;
    Button.Cancel := True;
    Result := Form.ShowModal() = mrOk;
    KeepPairing := KeepCheck.Checked;
  finally
    Form.Free();
  end;
  if Result and KeepPairing then Result := PrepareKeep();
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Key, Value: String;
begin
  if CurStep = ssPostInstall then begin
    Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
    if RegValueExists(HKCU, Key, '{#LoginEntryName}') then
      if not RegWriteStringValue(HKCU, Key, '{#LoginEntryName}', '"' + ExpandConstant('{app}\{#ExecutableBaseName}.exe') + '" --login') then
        MsgBox('Could not update the startup entry.', mbError, MB_OK);
    Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#UninstallEntryName}';
    RegWriteStringValue(HKCU, Key, 'InstallLocation', ExpandConstant('{app}'));
    if RegQueryStringValue(HKCU, Key, 'UninstallString', Value) then
      RegWriteStringValue(HKCU, Key, 'UninstallString', Value + ' /SILENT /NORESTART /ASK');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
  Args: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    Args := '--uninstall';
    // 0 = done, 1 = done but the server did not hear the unlink. Anything else: the app did not finish.
    ResultCode := 0;
    if not KeepPairing then
      CleanupFailed := not Exec(ExpandConstant('{app}\{#ExecutableBaseName}.exe'), Args, '', SW_HIDE, ewWaitUntilTerminated, ResultCode)
        or (ResultCode < 0) or (ResultCode > 1);
    if (ResultCode = 1) and not KeepPairing and (Pos('/ASK', Uppercase(GetCmdTail)) > 0) then
      MsgBox('Your partner may stay linked for up to 30 days because {#ProductName} could not reach the server.', mbInformation, MB_OK);
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM {#ExecutableBaseName}.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    if not KeepPairing then RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#LoginEntryName}');
  end;
  if (CurUninstallStep = usPostUninstall) and not KeepPairing then
  begin
    DelTree(ExpandConstant('{localappdata}\{#DataRoot}'), True, True, True);
    if DirExists(ExpandConstant('{localappdata}\{#DataRoot}')) and (Pos('/ASK', Uppercase(GetCmdTail)) > 0) then
      MsgBox('{#ProductName} could not erase these files. Delete them by hand:' + RemainingFiles(ExpandConstant('{localappdata}\{#DataRoot}')), mbError, MB_OK);
  end;
end;
