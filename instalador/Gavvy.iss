#define Version "1.2.2"
[Setup]
AppId=Gavvy.Desktop.1
AppName=Gavvy
AppPublisher=David Daniel
AppVersion={#Version}
AppVerName=Gavvy {#Version}
AppMutex=Local\NichoDesktop,Local\NichoMaintenance,Local\GavvyDesktop,Local\GavvyMaintenance
DefaultDirName={commonappdata}\Gavvy
DisableDirPage=no
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=Gavvy-Setup-{#Version}
LicenseFile=Termos.txt
SetupIconFile=..\Gavvy.ico
UninstallDisplayIcon={app}\Gavvy.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
ChangesAssociations=yes
CloseApplications=no
RestartApplications=no
VersionInfoVersion={#Version}.0
VersionInfoDescription=Instalador do Gavvy
UsePreviousTasks=no

[Languages]
Name: "ptBR"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
SetupAppRunningError=Fechar o Gavvy e o Nicho, se estiverem abertos, antes de continuar. Clicar com o botão direito no ícone ao lado do relógio e escolher Sair.%n%nDepois, clicar em OK para continuar.
UninstallAppRunningError=Fechar o Gavvy pelo ícone ao lado do relógio antes de desinstalar.%n%nDepois, clicar em OK para continuar.
SelectDirDesc=Escolher onde instalar o aplicativo.
SelectDirLabel3=O programa será instalado nesta pasta. Suas gavetas e atalhos ficam separados no AppData do seu perfil.

[Tasks]
Name: "desktopmenu"; Description: "Adicionar “Criar gaveta do Gavvy” ao menu da área de trabalho"; GroupDescription: "Integração com o Windows"; Check: MenuEnabled
Name: "desktopmenu"; Description: "Adicionar “Criar gaveta do Gavvy” ao menu da área de trabalho"; GroupDescription: "Integração com o Windows"; Flags: unchecked; Check: not MenuEnabled
Name: "login"; Description: "Inicializar o Gavvy ao entrar no Windows"; GroupDescription: "Integração com o Windows"; Check: LoginEnabled
Name: "login"; Description: "Inicializar o Gavvy ao entrar no Windows"; GroupDescription: "Integração com o Windows"; Flags: unchecked; Check: not LoginEnabled

[Files]
Source: "..\Fonts\OFL.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Gavvy.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Gavvy.Updater.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Gavvy.update"; DestDir: "{app}"; Flags: ignoreversion
Source: "Termos.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Recuperar Gavvy"; Filename: "{app}\Gavvy.Updater.exe"; WorkingDir: "{app}"
Name: "{userprograms}\Gavvy"; Filename: "{app}\Gavvy.exe"; WorkingDir: "{app}"

[Registry]
Root: HKCU; Subkey: "Software\Classes\DesktopBackground\Shell\Gavvy.NewBox"; ValueType: string; ValueName: ""; ValueData: "Criar gaveta do Gavvy"; Tasks: desktopmenu
Root: HKCU; Subkey: "Software\Classes\DesktopBackground\Shell\Gavvy.NewBox"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\Gavvy.exe"",0"; Tasks: desktopmenu
Root: HKCU; Subkey: "Software\Classes\DesktopBackground\Shell\Gavvy.NewBox"; ValueType: string; ValueName: "Position"; ValueData: "Top"; Tasks: desktopmenu
Root: HKCU; Subkey: "Software\Classes\DesktopBackground\Shell\Gavvy.NewBox\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Gavvy.exe"" --new-box"; Tasks: desktopmenu
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Gavvy"; ValueData: """{app}\Gavvy.exe"" --startup"; Tasks: login

[Run]
Filename: "{app}\Gavvy.exe"; Description: "Abrir o Gavvy"; Flags: nowait postinstall skipifsilent

[Code]
const
 RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
 MenuKey = 'Software\Classes\DesktopBackground\Shell\Gavvy.NewBox';
 UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\Gavvy.Desktop.1_is1';
type
 TSecurityAttributes = record
  Size: LongWord;
  Descriptor: LongWord;
  Inherit: LongWord;
 end;
function ConvertSD(S: String; Rev: LongWord; var D: LongWord; Len: LongWord): Boolean;
 external 'ConvertStringSecurityDescriptorToSecurityDescriptorW@advapi32.dll stdcall';
function CreatePrivateDirectory(Name: String; var SA: TSecurityAttributes): Boolean;
 external 'CreateDirectoryW@kernel32.dll stdcall';
function FreeSD(D: LongWord): LongWord;
 external 'LocalFree@kernel32.dll stdcall';
function PreviousDir: String;
begin
 if not RegQueryStringValue(HKCU,UninstallKey,'InstallLocation',Result) then Result := '';
 Result := RemoveBackslashUnlessRoot(Result);
end;

function LoginEnabled: Boolean;
begin
 Result := RegValueExists(HKCU,RunKey,'Gavvy');
end;
function MenuEnabled: Boolean;
begin
 Result := (PreviousDir='') or RegValueExists(HKCU,MenuKey+'\command','');
end;
procedure InitializeWizard;
begin
 if PreviousDir <> '' then begin
  WizardForm.DirEdit.ReadOnly := True;
  WizardForm.DirBrowseButton.Enabled := False;
 end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Dir: String; SA: TSecurityAttributes;
begin
 Result := '';
 Dir := RemoveBackslashUnlessRoot(WizardDirValue);
 if PreviousDir <> '' then begin
  if CompareText(PreviousDir,Dir)<>0 then Result := 'Para mudar a pasta, desinstalar o Gavvy mantendo os dados e instalar novamente.';
  exit;
 end;
 if DirExists(Dir) then begin
  Result := 'Escolher uma pasta nova para o Gavvy. A pasta indicada já existe.';
  exit;
 end;
 if not ForceDirectories(ExtractFileDir(Dir)) then begin
  Result := 'Não foi possível criar a pasta. Escolher outro local.';
  exit;
 end;
 SA.Size := 12; SA.Inherit := 0;
 if not ConvertSD('D:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;FA;;;OW)',1,SA.Descriptor,0) then begin
  Result := 'Não foi possível definir as permissões da pasta.';
  exit;
 end;
 try
  if not CreatePrivateDirectory(Dir,SA) then Result := 'Não foi possível criar a pasta de instalação. Escolher outro local gravável.';
 finally
  FreeSD(SA.Descriptor);
 end;
end;

procedure RemoveIntegration(Menu,Login: Boolean);
var S, Exe: String;
begin
 Exe := '"'+ExpandConstant('{app}\Gavvy.exe')+'"';
 if Menu and RegQueryStringValue(HKCU,MenuKey+'\command','',S) and (CompareText(S,Exe+' --new-box')=0) then
  RegDeleteKeyIncludingSubkeys(HKCU,MenuKey);
 if Login and RegQueryStringValue(HKCU,RunKey,'Gavvy',S) and (CompareText(S,Exe+' --startup')=0) then
  RegDeleteValue(HKCU,RunKey,'Gavvy');
end;
procedure CurStepChanged(Step: TSetupStep);
begin
 if Step=ssPostInstall then RemoveIntegration(not WizardIsTaskSelected('desktopmenu'),not WizardIsTaskSelected('login'));
end;
function NormalDir(Path: String): Boolean;
var Info: TFindRec;
begin
 Result := False;
 if not FindFirst(Path,Info) then exit;
 try
  Result := ((Info.Attributes and $400)=0) and ((Info.Attributes and $10)<>0);
 finally
  FindClose(Info);
 end;
end;

procedure RemoveLocalData;
var Root, Links, Sub, Backups: String; Info: TFindRec;
begin
 Root := ExpandConstant('{localappdata}\Gavvy');
 if not NormalDir(Root) then exit;
 if not FileExists(Root+'\caixas.xml') then exit;
 if SuppressibleMsgBox('Também excluir as gavetas, configurações, backups e cópias dos atalhos deste usuário?'+#13#10+#13#10+
   'Escolher Não para mantê-los em uma futura instalação. Os programas e arquivos de destino não serão apagados.',
   mbConfirmation,MB_YESNO or MB_DEFBUTTON2,IDNO) <> IDYES then exit;
 Links := Root+'\Atalhos';
 if NormalDir(Links) and FindFirst(Links+'\*',Info) then begin
  try
   repeat
    Sub := Links+'\'+Info.Name;
    if (Length(Info.Name)=24) and NormalDir(Sub) then begin
     DelTree(Sub+'\*.url',False,True,False);
     DelTree(Sub+'\*.lnk',False,True,False);
     RemoveDir(Sub);
    end;
   until not FindNext(Info);
  finally
   FindClose(Info);
  end;
  RemoveDir(Links);
 end;
 Backups := Root+'\Backups';
 if NormalDir(Backups) then begin
  DelTree(Backups+'\antes-migracao-*.xml',False,True,False);
  RemoveDir(Backups);
 end;
 DeleteFile(Root+'\caixas.xml');
 DeleteFile(Root+'\caixas.xml.bak');
 DeleteFile(Root+'\central.xml');
 DeleteFile(Root+'\erro.log');
 RemoveDir(Root);
end;
procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
 if Step=usUninstall then RemoveIntegration(True,True);
 if Step=usPostUninstall then begin
  RemoveDir(ExpandConstant('{app}'));
  if not UninstallSilent then RemoveLocalData;
 end;
end;
