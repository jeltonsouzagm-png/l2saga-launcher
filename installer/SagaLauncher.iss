#if (Ver < EncodeVer(6, 7, 1)) || (Ver >= EncodeVer(6, 8, 0))
  #error This build needs Inno Setup 6.7.1 or later in the 6.7 series
#endif
#ifndef AppVersion
  #define AppVersion "1.6.1"
#endif
#ifndef PublishDir
  #define PublishDir "..\publish"
#endif
#ifndef OutputPath
  #define OutputPath "..\..\outputs"
#endif
#define AppName "L2 Saga Club"

[Setup]
#ifdef InstallerPreview
; A separate, non-installing build for reviewing all three visual states.
AppId=L2SagaClubInstallerPreview
CreateAppDir=no
Uninstallable=no
CreateUninstallRegKey=no
PrivilegesRequired=lowest
CloseApplications=no
UsePreviousAppDir=no
UsePreviousTasks=no
#else
AppId={{4E0787C2-0CDE-4C0D-A522-932765A971B1}
PrivilegesRequired=admin
CloseApplications=yes
AppMutex=Local\L2SagaClub.Launcher
UsePreviousAppDir=yes
UsePreviousTasks=yes
#endif
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
AppPublisherURL=https://l2saga.club/home
AppSupportURL=https://l2saga.club/home
AppUpdatesURL=https://l2saga.club/home
DefaultDirName={autopf}\L2 Saga Club
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
AllowNoIcons=no
ArchitecturesAllowed=x86compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=6.1sp1
OutputDir={#OutputPath}
OutputBaseFilename=L2SagaClub-Setup
#ifdef SignPathExternal
  #ifndef SignPathUninstallerDir
    #error SignPathUninstallerDir is required for SignPathExternal
  #endif
SignedUninstaller=yes
SignedUninstallerDir={#SignPathUninstallerDir}
#endif
SetupIconFile=..\src\Saga.Launcher\Assets\launcher.ico
UninstallDisplayName=L2 Saga Club Launcher
UninstallDisplayIcon={app}\SagaLauncher.exe
WizardStyle=modern dark hidebevels includetitlebar
WizardBackColor=#11120F
DisableWelcomePage=yes
DisableDirPage=no
DisableReadyPage=yes
ShowLanguageDialog=yes
LanguageDetectionMethod=none
UsePreviousLanguage=no
Compression=lzma2
SolidCompression=yes
CloseApplicationsFilter=SagaLauncher.exe
RestartApplications=no
RestartIfNeededByRun=no
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription=Instalador do launcher L2 Saga Club
VersionInfoProductName=L2 Saga Club Launcher

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[CustomMessages]
english.SagaAutomatic=Check for game updates when the launcher opens
brazilianportuguese.SagaAutomatic=Verificar atualizações do jogo ao abrir o launcher
spanish.SagaAutomatic=Buscar actualizaciones al abrir el launcher
russian.SagaAutomatic=Проверять обновления игры при запуске лаунчера
english.SagaPrivacy=Updates share your IP, launcher version and requested file paths with the download service. Logs stay on this PC.
brazilianportuguese.SagaPrivacy=Ao atualizar, o serviço de download recebe seu IP, a versão do launcher e os caminhos dos arquivos solicitados. Os logs ficam neste PC.
spanish.SagaPrivacy=El servicio de descarga recibe tu IP, la versión del launcher y las rutas de los archivos solicitados. Los registros quedan en este PC.
russian.SagaPrivacy=Сервис обновлений получает IP, версию лаунчера и пути запрошенных файлов. Журналы остаются на компьютере.
brazilianportuguese.SeparateGameFolder=Escolha uma pasta separada para o launcher. A pasta do jogo será selecionada dentro do launcher.
english.SeparateGameFolder=Choose a separate folder for the launcher. You will select the game folder inside the launcher.
spanish.SeparateGameFolder=Elige una carpeta separada para el launcher. La carpeta del juego se selecciona dentro del launcher.
russian.SeparateGameFolder=Выберите отдельную папку для лаунчера. Папку игры можно будет выбрать в лаунчере.
brazilianportuguese.RuntimeInfo=Instale o Microsoft .NET Framework 4.6.1 ou superior pelo Windows Update ou pelo site da Microsoft. Depois, abra este instalador novamente.
english.RuntimeInfo=Install Microsoft .NET Framework 4.6.1 or later from Windows Update or the Microsoft website. Then run this installer again.
spanish.RuntimeInfo=Instala Microsoft .NET Framework 4.6.1 o posterior desde Windows Update o el sitio de Microsoft. Después, abre este instalador de nuevo.
russian.RuntimeInfo=Установите Microsoft .NET Framework 4.6.1 или более новую версию через Центр обновления Windows или с сайта Microsoft. Затем снова запустите установщик.
brazilianportuguese.SagaWelcome=Sua jornada continua aqui.
english.SagaWelcome=Your journey continues here.
spanish.SagaWelcome=Tu aventura continúa aquí.
russian.SagaWelcome=Ваше путешествие продолжается здесь.
brazilianportuguese.SagaIntro=Instale o launcher para entrar no mundo do L2 Saga Club.
english.SagaIntro=Install the launcher to enter the world of L2 Saga Club.
spanish.SagaIntro=Instala el launcher para entrar al mundo de L2 Saga Club.
russian.SagaIntro=Установите лаунчер, чтобы войти в мир L2 Saga Club.
brazilianportuguese.SagaFolder=PASTA DO LAUNCHER
english.SagaFolder=LAUNCHER FOLDER
spanish.SagaFolder=CARPETA DEL LAUNCHER
russian.SagaFolder=ПАПКА ЛАУНЧЕРА
brazilianportuguese.SagaGameInfo=Depois de instalar, abra o launcher para baixar o jogo ou usar uma pasta que você já tem.
english.SagaGameInfo=After installation, open the launcher to download the game or use an existing game folder.
spanish.SagaGameInfo=Después de instalar, abre el launcher para descargar el juego o usar una carpeta existente.
russian.SagaGameInfo=После установки откройте лаунчер, чтобы скачать игру или выбрать существующую папку игры.
brazilianportuguese.SagaOptions=&Opções
english.SagaOptions=&Options
spanish.SagaOptions=&Opciones
russian.SagaOptions=&Настройки
brazilianportuguese.SagaOptionsDone=&Pronto
english.SagaOptionsDone=&Done
spanish.SagaOptionsDone=&Listo
russian.SagaOptionsDone=&Готово
brazilianportuguese.SagaInstall=&Instalar
english.SagaInstall=&Install
spanish.SagaInstall=&Instalar
russian.SagaInstall=&Установить
brazilianportuguese.SagaInstalling=Preparando sua jornada.
english.SagaInstalling=Preparing your journey.
spanish.SagaInstalling=Preparando tu aventura.
russian.SagaInstalling=Готовимся к путешествию.
brazilianportuguese.SagaInstallingInfo=Estamos instalando o launcher. Aguarde a conclusão.
english.SagaInstallingInfo=The launcher is being installed. Please wait until it finishes.
spanish.SagaInstallingInfo=Estamos instalando el launcher. Espera a que termine.
russian.SagaInstallingInfo=Идёт установка лаунчера. Дождитесь её завершения.
brazilianportuguese.SagaPreparing=Preparando a instalação.
english.SagaPreparing=Preparing installation.
spanish.SagaPreparing=Preparando la instalación.
russian.SagaPreparing=Подготовка к установке.
brazilianportuguese.SagaPreparingInfo=Conferindo os componentes necessários para o launcher.
english.SagaPreparingInfo=Checking the components required by the launcher.
spanish.SagaPreparingInfo=Comprobando los componentes necesarios para el launcher.
russian.SagaPreparingInfo=Проверяем компоненты, необходимые для лаунчера.
brazilianportuguese.SagaFinished=Seu launcher está pronto.
english.SagaFinished=Your launcher is ready.
spanish.SagaFinished=Tu launcher está listo.
russian.SagaFinished=Ваш лаунчер готов.
brazilianportuguese.SagaFinishedInfo=Tudo pronto para começar. Abra o launcher e prepare seu jogo.
english.SagaFinishedInfo=You are ready to begin. Open the launcher and prepare your game.
spanish.SagaFinishedInfo=Todo listo para comenzar. Abre el launcher y prepara tu juego.
russian.SagaFinishedInfo=Всё готово. Откройте лаунчер и подготовьте игру.
brazilianportuguese.SagaOpen=&Abrir launcher
english.SagaOpen=&Open launcher
spanish.SagaOpen=&Abrir launcher
russian.SagaOpen=&Открыть лаунчер
brazilianportuguese.SagaClose=&Fechar
english.SagaClose=&Close
spanish.SagaClose=&Cerrar
russian.SagaClose=&Закрыть
brazilianportuguese.SagaRestart=Instalação concluída.
english.SagaRestart=Installation complete.
spanish.SagaRestart=Instalación completada.
russian.SagaRestart=Установка завершена.
brazilianportuguese.SagaRestartInfo=Reinicie o Windows antes de abrir o launcher.
english.SagaRestartInfo=Restart Windows before opening the launcher.
spanish.SagaRestartInfo=Reinicia Windows antes de abrir el launcher.
russian.SagaRestartInfo=Перезагрузите Windows перед запуском лаунчера.
brazilianportuguese.SagaPreview=PRÉVIA VISUAL — nenhuma instalação ou abertura de programa
english.SagaPreview=VISUAL PREVIEW — no installation or program launch
spanish.SagaPreview=VISTA PREVIA — sin instalación ni ejecución de programas
russian.SagaPreview=ПРЕДПРОСМОТР — без установки и запуска программ
brazilianportuguese.SagaPreviewNext=Ver conclusão
english.SagaPreviewNext=Preview completion
spanish.SagaPreviewNext=Ver finalización
russian.SagaPreviewNext=Экран завершения
brazilianportuguese.SagaRestartNow=Sim, reiniciar o computador agora
english.SagaRestartNow=Yes, restart the computer now
spanish.SagaRestartNow=Sí, reiniciar el equipo ahora
russian.SagaRestartNow=Да, перезагрузить компьютер сейчас
brazilianportuguese.SagaRestartLater=Não, reiniciar mais tarde
english.SagaRestartLater=No, restart later
spanish.SagaRestartLater=No, reiniciar más tarde
russian.SagaRestartLater=Нет, перезагрузить позже
brazilianportuguese.SagaUninstallInteractive=Abra o desinstalador normalmente para confirmar a pasta do jogo. A remoção silenciosa não é permitida.
english.SagaUninstallInteractive=Run the uninstaller normally to confirm the game folder. Silent removal is not supported.
spanish.SagaUninstallInteractive=Abre el desinstalador normalmente para confirmar la carpeta del juego. No se permite la eliminación silenciosa.
russian.SagaUninstallInteractive=Запустите удаление в обычном режиме, чтобы подтвердить папку игры. Тихое удаление не поддерживается.
brazilianportuguese.SagaUninstallHelperMissing=O launcher necessário para remover o jogo não foi encontrado. Reinstale a versão atual do launcher nesta pasta e tente novamente. Nenhum arquivo foi removido.
english.SagaUninstallHelperMissing=The launcher required to remove the game was not found. Reinstall the current launcher in this folder and try again. No files were removed.
spanish.SagaUninstallHelperMissing=No se encontró el launcher necesario para eliminar el juego. Reinstala la versión actual del launcher en esta carpeta e inténtalo de nuevo. No se eliminó ningún archivo.
russian.SagaUninstallHelperMissing=Лаунчер, необходимый для удаления игры, не найден. Установите текущую версию лаунчера в эту папку и повторите попытку. Файлы не были удалены.
brazilianportuguese.SagaUninstallInvalid=Não foi possível identificar com segurança os dados de desinstalação. Abra o launcher e escolha Desinstalar novamente.
english.SagaUninstallInvalid=The uninstall information could not be identified safely. Open the launcher and choose Uninstall again.
spanish.SagaUninstallInvalid=No se pudieron identificar de forma segura los datos de desinstalación. Abre el launcher y elige Desinstalar otra vez.
russian.SagaUninstallInvalid=Не удалось безопасно определить параметры удаления. Откройте лаунчер и снова выберите удаление.
brazilianportuguese.SagaUninstallStopped=A remoção do jogo foi cancelada ou não pôde ser concluída. O launcher foi mantido. Confira a mensagem exibida e tente novamente.
english.SagaUninstallStopped=Game removal was canceled or could not finish. The launcher has been kept. Review the displayed message and try again.
spanish.SagaUninstallStopped=La eliminación del juego se canceló o no pudo completarse. El launcher se ha conservado. Revisa el mensaje mostrado e inténtalo de nuevo.
russian.SagaUninstallStopped=Удаление игры отменено или не завершено. Лаунчер сохранён. Проверьте показанное сообщение и повторите попытку.
brazilianportuguese.SagaUninstallStartFailed=Não foi possível iniciar a remoção do jogo. Nenhum arquivo foi removido. Tente abrir o launcher e escolher Desinstalar novamente.
english.SagaUninstallStartFailed=Game removal could not start. No files were removed. Open the launcher and choose Uninstall again.
spanish.SagaUninstallStartFailed=No se pudo iniciar la eliminación del juego. No se eliminó ningún archivo. Abre el launcher y elige Desinstalar otra vez.
russian.SagaUninstallStartFailed=Не удалось начать удаление игры. Файлы не были удалены. Откройте лаунчер и снова выберите удаление.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "assets\installer-hero.bmp"; Flags: dontcopy
Source: "assets\installer-logo.bmp"; Flags: dontcopy
#ifndef InstallerPreview
; Inno tracks exactly these installed files. Game removal is performed by the
; validated, interactive launcher helper before Inno removes its own files.
Source: "{#PublishDir}\Newtonsoft.Json.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\Saga.Updater.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\SagaLauncher.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\SagaLauncher.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
; Use the embedded configuration only. Preserve an existing installation on upgrade.
Source: "{#PublishDir}\launcher.ini"; DestDir: "{app}"; Flags: onlyifdoesntexist
Source: "{#PublishDir}\SagaClub-Shield.ico"; DestDir: "{app}"; Flags: ignoreversion
; First-launch language only. Player settings remain authoritative after selection.
Source: "languages\en.txt"; DestDir: "{app}"; DestName: "installation-language.txt"; Languages: english; Flags: ignoreversion
Source: "languages\pt-BR.txt"; DestDir: "{app}"; DestName: "installation-language.txt"; Languages: brazilianportuguese; Flags: ignoreversion
Source: "languages\es.txt"; DestDir: "{app}"; DestName: "installation-language.txt"; Languages: spanish; Flags: ignoreversion
Source: "languages\ru.txt"; DestDir: "{app}"; DestName: "installation-language.txt"; Languages: russian; Flags: ignoreversion
#endif

[INI]
#ifndef InstallerPreview
Filename: "{app}\install-options.ini"; Section: "Preferences"; Key: "AutoCheck"; String: "{code:AutoCheckValue}"
#endif

[Icons]
#ifndef InstallerPreview
Name: "{group}\L2 Saga Club"; Filename: "{app}\SagaLauncher.exe"; WorkingDir: "{app}"; IconFilename: "{app}\SagaClub-Shield.ico"; IconIndex: 0; AppUserModelID: "L2SagaClub.Launcher"
Name: "{autodesktop}\L2 Saga Club"; Filename: "{app}\SagaLauncher.exe"; WorkingDir: "{app}"; IconFilename: "{app}\SagaClub-Shield.ico"; IconIndex: 0; AppUserModelID: "L2SagaClub.Launcher"; Tasks: desktopicon
#endif

[Run]
#ifndef InstallerPreview
Filename: "{app}\SagaLauncher.exe"; Description: "{cm:LaunchProgram,L2 Saga Club}"; Flags: nowait postinstall skipifsilent runasoriginaluser unchecked; Check: CanLaunch
#endif

[UninstallDelete]
#ifndef InstallerPreview
; Older releases deliberately kept this exact configuration file. Never use
; filesandordirs or a wildcard here: unrelated files in {app} must be preserved.
Type: files; Name: "{app}\launcher.ini"
Type: files; Name: "{app}\install-options.ini"
#endif

[Code]
type
  TSagaMonitorInfo = record
    Size: Cardinal;
    MonitorRect: TRect;
    WorkRect: TRect;
    Flags: Cardinal;
  end;

function SagaMonitorFromWindow(Window: HWND; Flags: Cardinal): THandle;
  external 'MonitorFromWindow@user32.dll stdcall setuponly';
function SagaGetMonitorInfo(Monitor: THandle; var Info: TSagaMonitorInfo): Boolean;
  external 'GetMonitorInfoW@user32.dll stdcall setuponly';

var
  OptionsExpanded: Boolean;
  HeroImage, BrandImage: TBitmapImage;
  StageHeading, StageText, VersionText, FolderHeading, FolderSummary,
    GameInfo, ProgressText: TNewStaticText;
  OptionsButton, CloseFinishedButton: TNewButton;
  DesktopCheck, AutoCheckBox: TNewCheckBox;
  PrivacyText: TNewStaticText;
  NativeNextClick: TNotifyEvent;
  LayoutRatio, LayoutBaseX, LayoutBaseY, LayoutFontDpi: Double;
  LayoutWorkArea: TRect;
  HasLayoutWorkArea: Boolean;
#ifdef InstallerPreview
  PreviewStep: Integer;
  PreviewPage: TWizardPage;
  PreviewScenario: String;
#endif

function AutoCheckValue(Param: String): String;
begin
  if AutoCheckBox.Checked then Result := 'true' else Result := 'false';
end;

function SagaX(Value: Integer): Integer;
begin
  Result := Round(Value * LayoutBaseX * LayoutRatio);
end;

#ifndef InstallerPreview
function SagaUninstallLanguage: String;
var
  Requested: String;
begin
  Requested := Lowercase(ExpandConstant('{param:SAGALANGUAGE|}'));
  if Requested = '' then
  begin
    if ActiveLanguage = 'brazilianportuguese' then Requested := 'pt-br'
    else if ActiveLanguage = 'spanish' then Requested := 'es'
    else if ActiveLanguage = 'russian' then Requested := 'ru'
    else Requested := 'en';
  end;
  if Requested = 'pt-br' then Result := 'pt-BR'
  else if (Requested = 'en') or (Requested = 'es') or (Requested = 'ru') then
    Result := Requested
  else
    RaiseException(CustomMessage('SagaUninstallInvalid'));
end;

function SagaSafeEncodedGameRoot(const Value: String): Boolean;
var
  I: Integer;
begin
  { This argument is opaque UTF-8 base64. The launcher validates the decoded
    path and asks the player to confirm it; no path is deleted by this script. }
  Result := (Length(Value) > 0) and (Length(Value) <= 16000) and
    ((Length(Value) mod 4) = 0);
  if not Result then exit;
  for I := 1 to Length(Value) do
    if Pos(Value[I], 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=') = 0 then
    begin
      Result := False;
      exit;
    end;
end;

function InitializeUninstall: Boolean;
begin
  { Never remove the game without an interactive, exact-folder confirmation. }
  Result := not UninstallSilent;
  if not Result then
  begin
    Log(CustomMessage('SagaUninstallInteractive'));
    exit;
  end;
  Result := FileExists(ExpandConstant('{app}\SagaLauncher.exe'));
  if not Result then
    MsgBox(CustomMessage('SagaUninstallHelperMissing'), mbError, MB_OK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  GameRootBase64, NoGame, HelperArguments: String;
  ResultCode: Integer;
begin
  if CurUninstallStep <> usUninstall then exit;
  { Inno has already confirmed uninstall and checked AppMutex. An exception
    here aborts BEFORE PerformUninstall, preserving the installed launcher. }
  if UninstallSilent then
    RaiseException(CustomMessage('SagaUninstallInteractive'));

  GameRootBase64 := ExpandConstant('{param:SAGAGAMEROOT|}');
  NoGame := ExpandConstant('{param:SAGANOGAME|}');
  if ((NoGame <> '') and (NoGame <> '1')) or
     ((GameRootBase64 <> '') and (NoGame <> '')) then
    RaiseException(CustomMessage('SagaUninstallInvalid'));
  if (GameRootBase64 <> '') and not SagaSafeEncodedGameRoot(GameRootBase64) then
    RaiseException(CustomMessage('SagaUninstallInvalid'));

  HelperArguments := '--uninstall-game --language ' + SagaUninstallLanguage;
  if GameRootBase64 <> '' then
    HelperArguments := HelperArguments + ' --game-root-base64 ' + GameRootBase64
  else if NoGame = '1' then
    HelperArguments := HelperArguments + ' --no-game';
  { Without explicit context (Windows Apps uninstall), the helper asks for the
    game folder. It must not guess another user's LocalAppData after elevation. }
  if not Exec(ExpandConstant('{app}\SagaLauncher.exe'), HelperArguments,
    ExpandConstant('{app}'), SW_SHOWNORMAL, ewWaitUntilTerminated, ResultCode) then
  begin
    Log('Game removal helper could not start: ' + SysErrorMessage(ResultCode));
    RaiseException(CustomMessage('SagaUninstallStartFailed'));
  end;
  if ResultCode <> 0 then
  begin
    Log('Game removal helper returned exit code ' + IntToStr(ResultCode));
    RaiseException(CustomMessage('SagaUninstallStopped'));
  end;
end;
#endif

function SagaY(Value: Integer): Integer;
begin
  Result := Round(Value * LayoutBaseY * LayoutRatio);
end;

procedure SagaFont(Font: TFont; PointSize: Integer);
begin
  Font.Name := 'Segoe UI';
  Font.Height := -Round(PointSize * LayoutFontDpi * LayoutRatio / 72.0);
end;

procedure InitializeLayout;
var
  Info: TSagaMonitorInfo;
  AvailableWidth, AvailableHeight: Integer;
  CandidateRatio: Double;
#ifdef InstallerPreview
  PreviewDpi: Integer;
#endif
begin
  LayoutRatio := 1.0;
  LayoutBaseX := ScaleX(1000) / 1000.0;
  LayoutBaseY := ScaleY(1000) / 1000.0;
  LayoutFontDpi := WizardForm.Font.PixelsPerInch;
  Info.Size := SizeOf(Info);
  HasLayoutWorkArea := SagaGetMonitorInfo(SagaMonitorFromWindow(WizardForm.Handle, 2), Info);
  if HasLayoutWorkArea then LayoutWorkArea := Info.WorkRect;
#ifdef InstallerPreview
  { These parameters simulate layout only; no Windows settings are changed. }
  PreviewDpi := StrToIntDef(ExpandConstant('{param:PREVIEWDPI|0}'), 0);
  if (PreviewDpi >= 100) and (PreviewDpi <= 300) then
  begin
    LayoutBaseX := PreviewDpi / 100.0;
    LayoutBaseY := PreviewDpi / 100.0;
    LayoutFontDpi := 96.0 * LayoutBaseY;
  end;
  if HasLayoutWorkArea and
    (CompareText(ExpandConstant('{param:PREVIEWWORKAREA|}'), 'small') = 0) then
  begin
    if LayoutWorkArea.Right - LayoutWorkArea.Left > 1366 then
      LayoutWorkArea.Right := LayoutWorkArea.Left + 1366;
    if LayoutWorkArea.Bottom - LayoutWorkArea.Top > 708 then
      LayoutWorkArea.Bottom := LayoutWorkArea.Top + 708;
  end;
  PreviewScenario := LowerCase(ExpandConstant('{param:PREVIEWSCENARIO|normal}'));
#endif
  if HasLayoutWorkArea then
  begin
    { Include non-client borders/title bar and a 16px margin on each side. }
    AvailableWidth := LayoutWorkArea.Right - LayoutWorkArea.Left -
      (WizardForm.Width - WizardForm.ClientWidth) - 32;
    AvailableHeight := LayoutWorkArea.Bottom - LayoutWorkArea.Top -
      (WizardForm.Height - WizardForm.ClientHeight) - 32;
    CandidateRatio := AvailableWidth / (900.0 * LayoutBaseX);
    if CandidateRatio < LayoutRatio then LayoutRatio := CandidateRatio;
    CandidateRatio := AvailableHeight / (520.0 * LayoutBaseY);
    if CandidateRatio < LayoutRatio then LayoutRatio := CandidateRatio;
    if LayoutRatio <= 0 then LayoutRatio := 1.0;
  end;
end;

function FrameworkReady: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 394254);
  if (not Result) and IsWin64 then
    Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 394254);
end;

function CanLaunch: Boolean;
begin
  Result := FrameworkReady;
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo,
  MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
begin
  Result := MemoDirInfo + NewLine + NewLine + MemoTasksInfo;
  if not FrameworkReady then Result := Result + NewLine + NewLine + CustomMessage('RuntimeInfo');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
#ifdef InstallerPreview
  { Defense in depth: a preview can never reach an installation, even if a
    command-line mode or future UI change bypasses its visual navigation. }
  Result := CustomMessage('SagaPreview');
  exit;
#endif
  if FileExists(ExpandConstant('{app}\system\l2.exe')) then
  begin
    Result := CustomMessage('SeparateGameFolder');
    exit;
  end;
  if not FrameworkReady then
    Result := CustomMessage('RuntimeInfo');
end;

function SagaText(ParentControl: TWinControl; X, Y, W, H, FontSize: Integer;
  Caption: String): TNewStaticText;
begin
  Result := TNewStaticText.Create(WizardForm);
  Result.Parent := ParentControl;
  Result.AutoSize := False;
  Result.SetBounds(SagaX(X), SagaY(Y), SagaX(W), SagaY(H));
  Result.Caption := Caption;
  SagaFont(Result.Font, FontSize);
  Result.WordWrap := True;
  Result.ShowAccelChar := False;
end;

procedure SetOptionVisibility;
begin
  WizardForm.DirEdit.Visible := OptionsExpanded;
  WizardForm.DirBrowseButton.Visible := OptionsExpanded;
  DesktopCheck.Visible := OptionsExpanded;
  if OptionsExpanded then AutoCheckBox.Top := SagaY(96) else AutoCheckBox.Top := SagaY(68);
  FolderSummary.Visible := not OptionsExpanded;
  FolderSummary.Caption := WizardForm.DirEdit.Text;
  if OptionsExpanded then
  begin
    OptionsButton.Caption := CustomMessage('SagaOptionsDone');
    GameInfo.Top := SagaY(124);
  end
  else
  begin
    OptionsButton.Caption := CustomMessage('SagaOptions');
    GameInfo.Top := SagaY(98);
  end;
end;

procedure OptionsClick(Sender: TObject);
begin
  OptionsExpanded := not OptionsExpanded;
  SetOptionVisibility;
  if OptionsExpanded then WizardForm.ActiveControl := WizardForm.DirEdit;
end;

procedure DesktopClick(Sender: TObject);
begin
  if DesktopCheck.Checked then WizardSelectTasks('desktopicon')
  else WizardSelectTasks('!desktopicon');
end;

#ifdef InstallerPreview
procedure ClosePreview;
begin
  { Preview remains in ssPreInstall. Inno only accepts Close in that state
    while its native Cancel button can receive focus. }
  WizardForm.CancelButton.Visible := True;
  WizardForm.CancelButton.Enabled := True;
  WizardForm.Close;
end;
#endif

procedure CloseFinishedClick(Sender: TObject);
var
  Index: Integer;
begin
#ifdef InstallerPreview
  ClosePreview;
#else
  { Let Inno finish normally, but do not execute any post-install run entry. }
  for Index := 0 to WizardForm.RunList.Items.Count - 1 do
    WizardForm.RunList.Checked[Index] := False;
  NativeNextClick(WizardForm.NextButton);
#endif
end;

function ReadyToOpen: Boolean;
begin
#ifdef InstallerPreview
  Result := PreviewScenario <> 'restart';
#else
  Result := CanLaunch and (not WizardForm.YesRadio.Visible);
#endif
end;

procedure PrimaryClick(Sender: TObject);
var
  Index: Integer;
begin
#ifndef InstallerPreview
  { Only this explicit button click opts into opening the launcher. Closing the
    window, Alt+F4, silent installation and the secondary button cannot do so. }
  if (WizardForm.CurPageID = wpFinished) and ReadyToOpen then
    for Index := 0 to WizardForm.RunList.Items.Count - 1 do
      WizardForm.RunList.Checked[Index] := True;
#endif
  NativeNextClick(Sender);
end;

procedure RenderStage(PageID: Integer);
var
  Index: Integer;
begin
  OptionsButton.Visible := PageID = wpSelectDir;
  PrivacyText.Visible := PageID = wpSelectDir;
  if PageID = wpSelectDir then
  begin
    WizardForm.OuterNotebook.Height := SagaY(172);
    WizardForm.InnerNotebook.Height := SagaY(172);
  end
  else
  begin
    WizardForm.OuterNotebook.Height := SagaY(192);
    WizardForm.InnerNotebook.Height := SagaY(192);
  end;
  CloseFinishedButton.Visible := False;
  WizardForm.BackButton.Visible := False;
  ProgressText.Visible := PageID = wpInstalling;
  case PageID of
    wpSelectDir:
      begin
        StageHeading.Caption := CustomMessage('SagaWelcome');
        StageText.Caption := CustomMessage('SagaIntro');
        WizardForm.NextButton.Caption := CustomMessage('SagaInstall');
        DesktopCheck.Checked := WizardIsTaskSelected('desktopicon');
        SetOptionVisibility;
      end;
    wpPreparing:
      begin
        StageHeading.Caption := CustomMessage('SagaPreparing');
        StageText.Caption := CustomMessage('SagaPreparingInfo');
      end;
    wpInstalling:
      begin
        StageHeading.Caption := CustomMessage('SagaInstalling');
        StageText.Caption := CustomMessage('SagaInstallingInfo');
      end;
    wpFinished:
      begin
#ifdef InstallerPreview
        { Keep Inno's close gate available for X and Alt+F4 as well. The custom
          Close button uses the same bounds and is painted above this control. }
        WizardForm.CancelButton.Visible := True;
        WizardForm.CancelButton.Enabled := True;
        WizardForm.CancelButton.Caption := CustomMessage('SagaClose');
#else
        WizardForm.CancelButton.Visible := False;
#endif
        WizardForm.RunList.Visible := False;
        for Index := 0 to WizardForm.RunList.Items.Count - 1 do
          WizardForm.RunList.Checked[Index] := False;
        WizardForm.FinishedHeadingLabel.Visible := False;
        if ReadyToOpen then
        begin
          StageHeading.Caption := CustomMessage('SagaFinished');
          StageText.Caption := CustomMessage('SagaFinishedInfo');
          WizardForm.FinishedLabel.Visible := False;
          WizardForm.NextButton.Caption := CustomMessage('SagaOpen');
          CloseFinishedButton.Visible := True;
        end
        else
        begin
          { Keep Inno's restart controls and error details available. }
          StageHeading.Caption := CustomMessage('SagaRestart');
          StageText.Caption := CustomMessage('SagaRestartInfo');
          WizardForm.FinishedLabel.Visible := True;
#ifdef InstallerPreview
          WizardForm.NextButton.Caption := SetupMessage(msgButtonFinish);
#endif
        end;
      end;
  end;
end;

procedure InitializeWizard;
var
  InstallSurface: TWinControl;
begin
  InitializeLayout;
#ifdef InstallerPreview
  { CreateAppDir=no intentionally suppresses the native directory page.
    A custom surface reproduces it without enabling filesystem installation. }
  PreviewPage := CreateCustomPage(wpWelcome, '', '');
  InstallSurface := PreviewPage.Surface;
  WizardForm.DirEdit.Parent := InstallSurface;
  WizardForm.DirBrowseButton.Parent := InstallSurface;
  WizardForm.DirEdit.Text := ExpandConstant('{commonpf}\L2 Saga Club');
#else
  InstallSurface := WizardForm.SelectDirPage;
#endif
  WizardForm.Caption := '{#AppName}';
  WizardForm.ClientWidth := SagaX(900);
  WizardForm.ClientHeight := SagaY(520);
  if HasLayoutWorkArea then
  begin
    WizardForm.CenterOnShow := False;
    WizardForm.Position := poDesigned;
    WizardForm.Left := LayoutWorkArea.Left +
      (LayoutWorkArea.Right - LayoutWorkArea.Left - WizardForm.Width) div 2;
    WizardForm.Top := LayoutWorkArea.Top +
      (LayoutWorkArea.Bottom - LayoutWorkArea.Top - WizardForm.Height) div 2;
  end;
  SagaFont(WizardForm.Font, 9);
  WizardForm.MainPanel.Visible := False;
  WizardForm.Bevel.Visible := False;
  WizardForm.Bevel1.Visible := False;
  WizardForm.WizardBitmapImage.Visible := False;
  WizardForm.WizardBitmapImage2.Visible := False;
  WizardForm.OuterNotebook.SetBounds(SagaX(340), SagaY(224), SagaX(520), SagaY(172));
  WizardForm.InnerNotebook.SetBounds(0, 0, SagaX(520), SagaY(172));

  ExtractTemporaryFile('installer-hero.bmp');
  HeroImage := TBitmapImage.Create(WizardForm);
  HeroImage.Parent := WizardForm;
  HeroImage.SetBounds(0, 0, SagaX(300), SagaY(520));
  HeroImage.Stretch := True;
  HeroImage.Bitmap.LoadFromFile(ExpandConstant('{tmp}\installer-hero.bmp'));

  ExtractTemporaryFile('installer-logo.bmp');
  BrandImage := TBitmapImage.Create(WizardForm);
  BrandImage.Parent := WizardForm;
  BrandImage.SetBounds(SagaX(340), SagaY(26), SagaX(260), SagaY(70));
  BrandImage.Stretch := True;
  BrandImage.Bitmap.LoadFromFile(ExpandConstant('{tmp}\installer-logo.bmp'));

  VersionText := SagaText(WizardForm, 670, 43, 190, 24, 9, 'LAUNCHER  {#AppVersion}');
  VersionText.Alignment := taRightJustify;
  StageHeading := SagaText(WizardForm, 340, 111, 520, 76, 24, '');
  StageHeading.Font.Style := [fsBold];
  StageText := SagaText(WizardForm, 340, 190, 520, 34, 10, '');

  WizardForm.SelectDirLabel.Visible := False;
  WizardForm.SelectDirBrowseLabel.Visible := False;
  WizardForm.SelectDirBitmapImage.Visible := False;
  WizardForm.DiskSpaceLabel.Visible := False;
  FolderHeading := SagaText(InstallSurface, 0, 10, 520, 20, 9,
    CustomMessage('SagaFolder'));
  FolderHeading.Font.Style := [fsBold];
  FolderSummary := SagaText(InstallSurface, 0, 34, 520, 34, 10, '');
  GameInfo := SagaText(InstallSurface, 0, 98, 520, 38, 9,
    CustomMessage('SagaGameInfo'));
#ifndef InstallerPreview
  if not FrameworkReady then GameInfo.Caption := CustomMessage('RuntimeInfo');
#endif
  WizardForm.DirEdit.SetBounds(0, SagaY(34), SagaX(400), SagaY(28));
  WizardForm.DirBrowseButton.SetBounds(SagaX(414), SagaY(34), SagaX(106), SagaY(28));
  DesktopCheck := TNewCheckBox.Create(WizardForm);
  DesktopCheck.Parent := InstallSurface;
  DesktopCheck.SetBounds(0, SagaY(66), SagaX(520), SagaY(26));
  DesktopCheck.Caption := CustomMessage('CreateDesktopIcon');
  DesktopCheck.OnClick := @DesktopClick;
  AutoCheckBox := TNewCheckBox.Create(WizardForm);
  AutoCheckBox.Parent := InstallSurface;
  AutoCheckBox.SetBounds(0, SagaY(68), SagaX(520), SagaY(26));
  AutoCheckBox.Caption := CustomMessage('SagaAutomatic');
  AutoCheckBox.Checked := True;
#ifndef InstallerPreview
  if WizardSilent then AutoCheckBox.Checked := False;
  if not WizardSilent then
    AutoCheckBox.Checked := GetIniBool('Preferences', 'AutoCheck', True,
      AddBackslash(WizardDirValue) + 'install-options.ini');
#endif
  PrivacyText := SagaText(WizardForm, 340, 401, 520, 47, 9, CustomMessage('SagaPrivacy'));
  PrivacyText.Visible := False;
  SagaFont(DesktopCheck.Font, 9);
  SagaFont(AutoCheckBox.Font, 9);

  WizardForm.NextButton.SetBounds(SagaX(660), SagaY(452), SagaX(200), SagaY(42));
  SagaFont(WizardForm.NextButton.Font, 11);
  WizardForm.NextButton.Font.Style := [fsBold];
  NativeNextClick := WizardForm.NextButton.OnClick;
  WizardForm.NextButton.OnClick := @PrimaryClick;
  WizardForm.CancelButton.SetBounds(SagaX(514), SagaY(452), SagaX(130), SagaY(42));
  SagaFont(WizardForm.CancelButton.Font, 9);
  SagaFont(WizardForm.DirEdit.Font, 9);
  SagaFont(WizardForm.DirBrowseButton.Font, 9);
  SagaFont(WizardForm.StatusLabel.Font, 9);
  SagaFont(WizardForm.FilenameLabel.Font, 9);
  SagaFont(WizardForm.PreparingLabel.Font, 9);
  SagaFont(WizardForm.PreparingMemo.Font, 9);
  SagaFont(WizardForm.PreparingYesRadio.Font, 9);
  SagaFont(WizardForm.PreparingNoRadio.Font, 9);
  SagaFont(WizardForm.FinishedLabel.Font, 9);
  SagaFont(WizardForm.YesRadio.Font, 9);
  SagaFont(WizardForm.NoRadio.Font, 9);
  OptionsButton := TNewButton.Create(WizardForm);
  OptionsButton.Parent := WizardForm;
  OptionsButton.SetBounds(SagaX(340), SagaY(452), SagaX(148), SagaY(42));
  OptionsButton.OnClick := @OptionsClick;
  CloseFinishedButton := TNewButton.Create(WizardForm);
  CloseFinishedButton.Parent := WizardForm;
  CloseFinishedButton.SetBounds(SagaX(514), SagaY(452), SagaX(130), SagaY(42));
  CloseFinishedButton.Caption := CustomMessage('SagaClose');
  CloseFinishedButton.OnClick := @CloseFinishedClick;
  CloseFinishedButton.Visible := False;

  WizardForm.StatusLabel.SetBounds(0, SagaY(10), SagaX(520), SagaY(34));
  WizardForm.ProgressGauge.SetBounds(0, SagaY(58), SagaX(520), SagaY(16));
  WizardForm.FilenameLabel.SetBounds(0, SagaY(93), SagaX(520), SagaY(40));
  ProgressText := SagaText(WizardForm.InstallingPage, 0, 147, 520, 24, 10, '0%');
  ProgressText.Alignment := taRightJustify;
  WizardForm.PreparingLabel.SetBounds(0, 0, SagaX(520), SagaY(60));
  WizardForm.PreparingMemo.SetBounds(0, SagaY(64), SagaX(520), SagaY(64));
  WizardForm.PreparingYesRadio.SetBounds(0, SagaY(133), SagaX(520), SagaY(24));
  WizardForm.PreparingNoRadio.SetBounds(0, SagaY(159), SagaX(520), SagaY(24));
  WizardForm.PreparingErrorBitmapImage.Visible := False;
  WizardForm.FinishedLabel.SetBounds(0, 0, SagaX(520), SagaY(108));
  WizardForm.YesRadio.SetBounds(0, SagaY(117), SagaX(520), SagaY(28));
  WizardForm.NoRadio.SetBounds(0, SagaY(150), SagaX(520), SagaY(28));

#ifdef InstallerPreview
  VersionText.Caption := 'VISUAL PREVIEW';
  WizardForm.Caption := '{#AppName} — VISUAL PREVIEW';
  PreviewStep := 0;
#endif
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  { The shortcut option is available on the initial page, alongside the folder. }
  Result := PageID = wpSelectTasks;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
#ifdef InstallerPreview
  if CurPageID = PreviewPage.ID then
  begin
    RenderStage(wpSelectDir);
    exit;
  end;
#endif
  RenderStage(CurPageID);
end;

procedure CurInstallProgressChanged(CurProgress, MaxProgress: Integer);
begin
  if MaxProgress > 0 then
    ProgressText.Caption := IntToStr(Round((CurProgress * 100.0) / MaxProgress)) + '%';
end;

#ifdef InstallerPreview
function InitializeSetup: Boolean;
begin
  { Preview is interactive only, never a silent installation substitute. }
  Result := not WizardSilent;
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  Confirm := False;
end;
#endif

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
#ifdef InstallerPreview
  { Inno also invokes this event while navigating skipped startup pages.
    Only our visible preview page owns the simulated button sequence. }
  if CurPageID <> PreviewPage.ID then exit;
  Result := False;
  if PreviewStep = 0 then
  begin
    PreviewStep := 1;
    if PreviewScenario = 'error' then
    begin
      WizardForm.InnerNotebook.ActivePage := WizardForm.PreparingPage;
      RenderStage(wpPreparing);
      WizardForm.PreparingLabel.Caption := CustomMessage('SagaPreparingInfo');
      WizardForm.PreparingLabel.Visible := True;
      WizardForm.PreparingMemo.Lines.Text := CustomMessage('SagaPreview') + #13#10 +
        CustomMessage('RuntimeInfo');
      WizardForm.PreparingMemo.Visible := True;
      WizardForm.PreparingYesRadio.Visible := False;
      WizardForm.PreparingNoRadio.Visible := False;
    end
    else
    begin
      WizardForm.InnerNotebook.ActivePage := WizardForm.InstallingPage;
      RenderStage(wpInstalling);
      WizardForm.StatusLabel.Caption := CustomMessage('SagaPreview');
      WizardForm.FilenameLabel.Caption := 'SagaLauncher.exe';
      WizardForm.ProgressGauge.Min := 0;
      WizardForm.ProgressGauge.Max := 100;
      WizardForm.ProgressGauge.Position := 62;
      ProgressText.Caption := '62%';
    end;
    WizardForm.NextButton.Caption := CustomMessage('SagaPreviewNext');
  end
  else if PreviewStep = 1 then
  begin
    PreviewStep := 2;
    WizardForm.OuterNotebook.ActivePage := WizardForm.FinishedPage;
    WizardForm.YesRadio.Visible := PreviewScenario = 'restart';
    WizardForm.NoRadio.Visible := PreviewScenario = 'restart';
    if PreviewScenario = 'restart' then
    begin
      WizardForm.FinishedLabel.Caption := CustomMessage('SagaRestartInfo');
      WizardForm.YesRadio.Caption := CustomMessage('SagaRestartNow');
      WizardForm.NoRadio.Caption := CustomMessage('SagaRestartLater');
      WizardForm.NoRadio.Checked := True;
    end;
    RenderStage(wpFinished);
  end
  else if PreviewScenario = 'restart' then
    ClosePreview
  else
    MsgBox(CustomMessage('SagaPreview'), mbInformation, MB_OK);
  exit;
#endif
  if CurPageID = wpSelectDir then
  begin
    if FileExists(ExpandConstant('{app}\system\l2.exe')) then
    begin
      MsgBox(CustomMessage('SeparateGameFolder'), mbError, MB_OK);
      Result := False;
    end;
  end;
end;
