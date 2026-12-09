; Instalador da Ata de frequência (Inno Setup 6). Gere com scripts\gerar-instalador.ps1 (ver README).
;
; - Instala por usuário, sem pedir administrador, em %LOCALAPPDATA%\Programs\Ata de Frequencia.
; - Os dados ficam em %LOCALAPPDATA%\Frequencia (banco, sessão do backup, cópias locais): outra pasta,
;   que o Setup nunca toca. Reinstalar ou atualizar por cima mantém tudo; desinstalar também não apaga os dados.
; - Sem atualização automática: atualizar é rodar o Setup da versão nova.
; - Instala o runtime do WebView2 (necessário para o PDF) só se ele faltar.

#define NomeDoPrograma "Ata de frequência"
#define Executavel "Frequencia.App.exe"
#define Publicacao "..\artifacts\publish"
#define InstaladorDoWebView2 "MicrosoftEdgeWebview2Setup.exe"
#define Versao GetStringFileInfo(Publicacao + "\" + Executavel, "ProductVersion")
#if Versao == ""
  #error Sem a versão do programa: gere o Setup com scripts\gerar-instalador.ps1, que publica o programa antes.
#endif

[Setup]
; Fixo para sempre: é por ele que o Setup de uma versão nova reconhece a instalação anterior e a atualiza.
AppId={{29F02618-DAB0-482D-9B8A-33E8B03B717B}
AppName={#NomeDoPrograma}
AppVersion={#Versao}
AppVerName={#NomeDoPrograma} {#Versao}
DefaultDirName={localappdata}\Programs\Ata de Frequencia
DisableDirPage=yes
DefaultGroupName={#NomeDoPrograma}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\artifacts
OutputBaseFilename=Setup-AtaDeFrequencia-{#Versao}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#Executavel}
UninstallDisplayName={#NomeDoPrograma}
; O programa cria este mutex (App.xaml.cs). Aberto, o Setup pede para fechá-lo antes de continuar: fechado pelo
; Empregador, o backup ao fechar roda. Fechar pelo Setup (CloseApplications) seria como um logoff do Windows,
; que pula o backup ao fechar.
AppMutex=Frequencia.AtaDeFrequencia.Aberta
CloseApplications=no

[Languages]
Name: "portugues"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "atalhonaareadetrabalho"; Description: "Criar um atalho na área de trabalho"; Flags: unchecked

[InstallDelete]
; Atualizar por cima começa de uma pasta limpa: nada de DLL velha de outra versão. Só a pasta do programa
; (PrepareToInstall, abaixo, recusa uma pasta que tenha os dados).
Type: filesandordirs; Name: "{app}\*"

[UninstallDelete]
; Só a pasta do programa, e só se ficar vazia. Os dados em %LOCALAPPDATA%\Frequencia nunca são apagados.
Type: dirifempty; Name: "{app}"

[Files]
Source: "{#Publicacao}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\artifacts\{#InstaladorDoWebView2}"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: FaltaOWebView2

[Icons]
Name: "{autoprograms}\{#NomeDoPrograma}"; Filename: "{app}\{#Executavel}"
Name: "{autodesktop}\{#NomeDoPrograma}"; Filename: "{app}\{#Executavel}"; Tasks: atalhonaareadetrabalho

[Run]
Filename: "{app}\{#Executavel}"; Description: "Abrir a {#NomeDoPrograma}"; Flags: nowait postinstall skipifsilent

[Code]
const
  ChaveDoWebView2 = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

{ O runtime do WebView2 está instalado se houver versão registrada para a máquina ou para o usuário
  (conforme a documentação da Microsoft para distribuir o WebView2). }
function VersaoDoWebView2Registrada(Raiz: Integer; Chave: String): Boolean;
var
  VersaoDoWebView2: String;
begin
  Result := RegQueryStringValue(Raiz, Chave, 'pv', VersaoDoWebView2)
            and (VersaoDoWebView2 <> '') and (VersaoDoWebView2 <> '0.0.0.0');
end;

function FaltaOWebView2: Boolean;
begin
  Result := not (VersaoDoWebView2Registrada(HKLM, 'SOFTWARE\WOW6432Node\' + ChaveDoWebView2)
              or VersaoDoWebView2Registrada(HKLM, 'SOFTWARE\' + ChaveDoWebView2)
              or VersaoDoWebView2Registrada(HKCU, 'Software\' + ChaveDoWebView2));
end;

{ Antes de apagar o conteúdo da pasta do programa ([InstallDelete]): nunca numa pasta com os dados, por exemplo
  com um /DIR= errado na linha de comando ou um caminho antigo guardado no registro. }
function PrepareToInstall(var PrecisaReiniciar: Boolean): String;
var
  Pasta: String;
begin
  Result := '';
  Pasta := RemoveBackslashUnlessRoot(ExpandConstant('{app}'));
  if FileExists(Pasta + '\frequencia.db')
     or (CompareText(Pasta, ExpandConstant('{localappdata}\Frequencia')) = 0) then
    Result := 'A pasta de instalação (' + Pasta + ') é a pasta dos dados da Ata de frequência. ' +
              'Instale na pasta padrão, sem o parâmetro /DIR.';
end;

{ Instala o WebView2 depois dos arquivos, conferindo o resultado: o instalador baixa o runtime da internet. }
procedure CurStepChanged(Etapa: TSetupStep);
var
  Codigo: Integer;
begin
  if (Etapa <> ssPostInstall) or not FaltaOWebView2 then
    Exit;
  WizardForm.StatusLabel.Caption := 'Instalando o componente do Windows para gerar PDF (WebView2)...';
  if not Exec(ExpandConstant('{tmp}\{#InstaladorDoWebView2}'), '/silent /install', '', SW_HIDE,
              ewWaitUntilTerminated, Codigo) or FaltaOWebView2 then
    SuppressibleMsgBox('Não foi possível instalar o WebView2 (código ' + IntToStr(Codigo) + '), ' +
                       'o componente do Windows usado para gerar os PDFs. O programa funciona, mas a exportação ' +
                       'em PDF precisa dele: conecte o computador à internet e rode este Setup de novo.',
                       mbError, MB_OK, IDOK);
end;
