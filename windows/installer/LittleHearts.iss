#ifndef AppVersion
  #error AppVersion must be supplied by the build script
#endif
#ifndef PublishDir
  #error PublishDir must be supplied by the build script
#endif

[Setup]
AppId={{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}
AppName=Little Hearts
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\LittleHearts
DefaultGroupName=Little Hearts
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=LittleHearts-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
CloseApplications=force
CloseApplicationsFilter=LittleHearts.exe
RestartApplications=no
UninstallDisplayIcon={app}\LittleHearts.exe

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Little Hearts"; Filename: "{app}\LittleHearts.exe"

[Run]
Filename: "{app}\LittleHearts.exe"; Description: "Open Little Hearts"; Flags: nowait postinstall skipifsilent

[Code]
var
  KeepPairing: Boolean;
  CleanupFailed: Boolean;
  ChoiceText: TNewStaticText;
  KeepCheck: TNewCheckBox;

procedure UpdateChoice(Sender: TObject);
begin
  if KeepCheck.Checked then
    ChoiceText.Caption := 'These stay on this computer: your pairing keys, your name and picture, and your settings. Messages and your partner''s name and picture are erased. Reinstall within 30 days to stay linked.' + #13#10#13#10 + 'Files left:' + #13#10 + '%LOCALAPPDATA%\LittleHearts\default\state.dat' + #13#10 + '%LOCALAPPDATA%\LittleHearts\default\keys.dat'
  else
    ChoiceText.Caption := 'Unlinks your partner and erases everything Little Hearts saved on this computer.';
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
  if UninstallSilent and (Pos('/ASK', Uppercase(GetCmdTail)) = 0) then exit;
  Form := CreateCustomForm(ScaleX(440), ScaleY(250), False, True);
  try
    Form.Caption := 'Uninstall Little Hearts?';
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
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Key, Value: String;
begin
  if CurStep = ssPostInstall then begin
    Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{13BE60A4-6974-4A9E-8C5A-D0E1FAF19684}_is1';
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
    if KeepPairing then Args := Args + ' --keep-pairing';
    // 0 = done, 1 = done but the server did not hear the unlink. Anything else: the app did not finish.
    CleanupFailed := not Exec(ExpandConstant('{app}\LittleHearts.exe'), Args, '', SW_HIDE, ewWaitUntilTerminated, ResultCode)
      or (ResultCode < 0) or (ResultCode > 1);
    if (ResultCode = 1) and not KeepPairing and (Pos('/ASK', Uppercase(GetCmdTail)) > 0) then
      MsgBox('Your partner may stay linked for up to 30 days because Little Hearts could not reach the server.', mbInformation, MB_OK);
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM LittleHearts.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'LittleHearts');
  end;
  // Wiping, or keeping failed: never leave messages behind.
  if (CurUninstallStep = usPostUninstall) and (not KeepPairing or CleanupFailed) then
  begin
    DelTree(ExpandConstant('{localappdata}\LittleHearts'), True, True, True);
    if KeepPairing and (Pos('/ASK', Uppercase(GetCmdTail)) > 0) then
      MsgBox('Little Hearts could not keep your pairing, so it erased its saved data.', mbInformation, MB_OK);
  end;
end;
