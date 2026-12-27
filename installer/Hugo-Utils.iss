; Installer of Hugo-Utils. scripts/build.ps1 compiles it and defines Version, Source and Output.

#define Name "Hugo-Utils"
#define Executable "Hugo-Utils.exe"

[Setup]
AppId={{6D1B7C0E-3E0C-4B7B-9F43-6A9C2F5E8D21}
AppName={#Name}
AppVersion={#Version}
AppVerName={#Name} {#Version}
AppPublisher=Hugo Ramos
AppPublisherURL=https://github.com/HugoRamosEs/Hugo-Utils
VersionInfoVersion={#Version}
DefaultDirName={autopf}\{#Name}
; Updating the portable version only replaces its files.
Uninstallable=not IsPortable
; Each user installs their own copy, so Windows does not ask for an administrator.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
DisableDirPage=yes
DisableProgramGroupPage=yes
; The script closes the running copy by itself.
CloseApplications=no
OutputDir={#Output}
OutputBaseFilename=Hugo-Utils-Setup
SetupIconFile=..\src\HugoUtils.App\Assets\AppIcon.ico
UninstallDisplayIcon={app}\{#Executable}
UninstallDisplayName={#Name}
WizardStyle=modern dynamic
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
en.StartWithWindows=Start with Windows
es.StartWithWindows=Iniciar con Windows
en.SavingSpace=Saving disk space...
es.SavingSpace=Ahorrando espacio en el disco...
en.RemoveOldVersion=Delete Hugo-Utils 1?
es.RemoveOldVersion=¿Borrar Hugo-Utils 1?
en.RemoveOldVersionText=Its files and settings will be deleted from this folder. Any other file you have there will be kept.%n%n%1
es.RemoveOldVersionText=Se borrarán sus archivos y sus ajustes de esta carpeta. Cualquier otro archivo que tengas en ella se conservará.%n%n%1

[Tasks]
Name: "startup"; Description: "{cm:StartWithWindows}"; Flags: unchecked
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.xml"; Flags: ignoreversion recursesubdirs
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#Name}"; Filename: "{app}\{#Executable}"; Check: not IsPortable
Name: "{autodesktop}\{#Name}"; Filename: "{app}\{#Executable}"; Tasks: desktopicon; Check: not IsPortable

[Registry]
; The same value that the app changes in Settings, so an update must not change it again.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#Name}"; ValueData: """{app}\{#Executable}"" --background"; Tasks: startup; Check: not IsUpdate

[Run]
; Windows reads the compressed files directly, so the app works the same and takes up less than half.
Filename: "{sys}\compact.exe"; Parameters: "/c /s:""{app}"" /exe:lzx /q"; StatusMsg: "{cm:SavingSpace}"; Flags: runhidden
Filename: "{app}\{#Executable}"; Description: "{cm:LaunchProgram,{#Name}}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#Executable}"; Flags: nowait; Check: IsUpdate

[UninstallRun]
Filename: "{app}\{#Executable}"; Parameters: "--uninstall"; RunOnceId: "RemoveRegistration"

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\{#Name}"
Type: filesandordirs; Name: "{%TEMP}\{#Name}"

[Code]
const
  OldLauncher = 'RunNHide.exe';
  ClassKey = 'Software\Classes\CLSID';
  NotificationKey = 'Software\Classes\AppUserModelId';

var
  OldFolder: String;
  OldStartup: Boolean;

{ The updater of the app adds this parameter, so the app opens again at the end. }
function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:UPDATE|0}') = '1';
end;

{ The portable version adds this parameter to its updates. }
function IsPortable: Boolean;
begin
  Result := ExpandConstant('{param:PORTABLE|0}') = '1';
end;

{ Returns the folder of version 1, or an empty text if the shortcut is not from that version. }
function GetOldFolder(Shortcut: String): String;
var
  Shell, Link: Variant;
  Target: String;
begin
  Result := '';
  if FileExists(Shortcut) then
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(Shortcut);
    Target := Link.TargetPath;
    if CompareText(ExtractFileName(Target), OldLauncher) = 0 then
      Result := ExtractFileDir(Target);
  except
    Log('Cannot read the shortcut: ' + GetExceptionMessage);
  end;
end;

{ Closes the programs that run from a folder. }
procedure CloseProcesses(Folder: String);
var
  Locator, Service, Processes, Process: Variant;
  Path: String;
  Index: Integer;
begin
  Folder := AddBackslash(Lowercase(Folder));
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\cimv2');
    Processes := Service.ExecQuery(
      'SELECT * FROM Win32_Process WHERE Name = ''electron.exe'' OR Name = ''{#Executable}''');
    for Index := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(Index);
      if not VarIsNull(Process.ExecutablePath) then
      begin
        Path := Process.ExecutablePath;
        if Pos(Folder, Lowercase(Path)) = 1 then
          Process.Terminate();
      end;
    end;
    Sleep(500);
  except
    Log('Cannot close the running programs: ' + GetExceptionMessage);
  end;
end;

{ Deletes only the files that version 1 had. Any other file in the folder is kept. }
procedure DeleteOldFiles(Folder: String);
begin
  DelTree(Folder + '\node_modules', True, True, True);
  DelTree(Folder + '\src', True, True, True);
  DelTree(Folder + '\test', True, True, True);
  DelTree(Folder + '\.github', True, True, True);
  DeleteFile(Folder + '\package.json');
  DeleteFile(Folder + '\package-lock.json');
  DeleteFile(Folder + '\install.bat');
  DeleteFile(Folder + '\start.bat');
  DeleteFile(Folder + '\settings.env');
  DeleteFile(Folder + '\settings.env.example');
  DeleteFile(Folder + '\README.md');
  DeleteFile(Folder + '\LICENSE');
  DeleteFile(Folder + '\.gitignore');
  DeleteFile(Folder + '\.gitattributes');
  DeleteFile(Folder + '\{#Name}.lnk');
  DeleteFile(Folder + '\' + OldLauncher);
  RemoveDir(Folder);
end;

{ Electron registered itself in Windows to receive the clicks on its notifications. }
procedure DeleteOldRegistration(Folder: String);
var
  Names: TArrayOfString;
  Server: String;
  Index: Integer;
begin
  if RegGetSubkeyNames(HKCU, ClassKey, Names) then
    for Index := 0 to GetArrayLength(Names) - 1 do
      if RegQueryStringValue(HKCU, ClassKey + '\' + Names[Index] + '\LocalServer32', '', Server) then
        if Pos(Lowercase(AddBackslash(Folder)), Lowercase(Server)) > 0 then
          RegDeleteKeyIncludingSubkeys(HKCU, ClassKey + '\' + Names[Index]);
end;

{ Windows App SDK leaves two empty keys after removing the notifications of the app. }
procedure DeleteNotificationKeys;
var
  Name, Id: String;
begin
  Name := ExpandConstant('{app}\{#Executable}');
  StringChangeEx(Name, '\', '.', True);
  if RegQueryStringValue(HKCU, NotificationKey + '\' + Name, 'NotificationGUID', Id) and (Id <> '') then
    RegDeleteKeyIncludingSubkeys(HKCU, NotificationKey + '\' + Id);
  RegDeleteKeyIncludingSubkeys(HKCU, NotificationKey + '\' + Name);
end;

procedure RemoveOldVersion;
var
  Data: String;
begin
  CloseProcesses(OldFolder);
  DeleteOldRegistration(OldFolder);
  if GetOldFolder(ExpandConstant('{userstartup}\{#Name}.lnk')) <> '' then
    DeleteFile(ExpandConstant('{userstartup}\{#Name}.lnk'));
  if GetOldFolder(ExpandConstant('{userprograms}\{#Name}.lnk')) <> '' then
    DeleteFile(ExpandConstant('{userprograms}\{#Name}.lnk'));

  { Electron saved its data here. Version 2 does not use this folder. }
  Data := ExpandConstant('{userappdata}\{#Name}');
  if FileExists(Data + '\Local State') then
    DelTree(Data, True, True, True);

  { A folder with a Git repository is the source code of a developer, so it is never touched. }
  if FileExists(OldFolder + '\package.json') and not DirExists(OldFolder + '\.git') then
    if SuppressibleTaskDialogMsgBox(CustomMessage('RemoveOldVersion'),
      FmtMessage(CustomMessage('RemoveOldVersionText'), [OldFolder]), mbConfirmation, MB_YESNO, [], 0, IDNO) = IDYES then
      DeleteOldFiles(OldFolder);
end;

function InitializeSetup: Boolean;
begin
  OldFolder := GetOldFolder(ExpandConstant('{userstartup}\{#Name}.lnk'));
  OldStartup := OldFolder <> '';
  if not OldStartup then
    OldFolder := GetOldFolder(ExpandConstant('{userprograms}\{#Name}.lnk'));
  Result := True;
end;

{ By default the texts of a page have different margins and a large gap in the middle. }
procedure InitializeWizard;
var
  Margin, CheckBoxMargin: Integer;
begin
  Margin := WizardForm.PageNameLabel.Left;
  CheckBoxMargin := ScaleX(4);
  WizardForm.PageNameLabel.Top := WizardForm.PageNameLabel.Top + ScaleY(8);
  WizardForm.PageDescriptionLabel.Top := WizardForm.PageDescriptionLabel.Top + ScaleY(12);
  WizardForm.PageDescriptionLabel.Left := Margin;
  WizardForm.InnerNotebook.Width := WizardForm.InnerNotebook.Width + WizardForm.InnerNotebook.Left - Margin;
  WizardForm.InnerNotebook.Left := Margin;
  WizardForm.InnerNotebook.Top := WizardForm.InnerNotebook.Top - ScaleY(4);
  WizardForm.TasksList.Left := WizardForm.TasksList.Left - CheckBoxMargin;
  WizardForm.RunList.Left := WizardForm.RunList.Left - CheckBoxMargin;
end;

{ Version 1 started with Windows, so version 2 suggests the same. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectTasks) and OldStartup then
    WizardSelectTasks('startup');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseProcesses(ExpandConstant('{app}'));
  if (OldFolder <> '') and not IsPortable then
    RemoveOldVersion;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    CloseProcesses(ExpandConstant('{app}'));
  if CurUninstallStep = usPostUninstall then
    DeleteNotificationKeys;
end;
