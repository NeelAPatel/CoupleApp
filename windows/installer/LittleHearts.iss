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
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    Exec(ExpandConstant('{app}\LittleHearts.exe'), '--uninstall', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM LittleHearts.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'LittleHearts');
  end;
  if CurUninstallStep = usPostUninstall then
    DelTree(ExpandConstant('{localappdata}\LittleHearts'), True, True, True);
end;
