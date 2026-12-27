using System.Globalization;
using System.Windows;

namespace Saga.Launcher;

public static class Localizer
{
    static readonly Dictionary<string, Dictionary<string, string>> Dictionaries = CreateDictionaries();
    public static string CurrentLanguage { get; private set; } = "en";
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(CurrentLanguage switch { "pt-BR" => "pt-BR", "es" => "es-ES", "ru" => "ru-RU", _ => "en-US" });

    public static string Normalize(string? language) => language?.ToLowerInvariant() switch
    {
        "pt" or "pt-br" => "pt-BR", "en" or "en-us" or "en-gb" => "en", "es" or "es-es" or "es-mx" => "es", "ru" or "ru-ru" => "ru", _ => "en"
    };

    public static void Apply(string? language)
    {
        CurrentLanguage = Normalize(language);
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        if (Application.Current is not null)
            foreach (var entry in Dictionaries[CurrentLanguage]) Application.Current.Resources[entry.Key] = Display(entry.Value);
    }

    public static string Display(string? text) => text ?? "";

    public static string T(string key, params object[] arguments)
    {
        string text = Dictionaries[CurrentLanguage].TryGetValue(key, out string? value) ? value : key;
        return Display(arguments.Length == 0 ? text : string.Format(Culture, text, arguments));
    }

    static Dictionary<string, Dictionary<string, string>> CreateDictionaries()
    {
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
        {
            ["pt-BR"] = new(StringComparer.Ordinal), ["en"] = new(StringComparer.Ordinal),
            ["es"] = new(StringComparer.Ordinal), ["ru"] = new(StringComparer.Ordinal)
        };
        void Add(string key, string pt, string en, string es, string ru)
        {
            result["pt-BR"].Add(key, pt); result["en"].Add(key, en); result["es"].Add(key, es); result["ru"].Add(key, ru);
        }
        Add("NavHome", "Início", "Home", "Inicio", "Главная");
        Add("PortalMotto", "Sua jornada continua aqui.", "Your journey continues here.", "Tu aventura continúa aquí.", "Твоё путешествие продолжается здесь.");
        Add("NavWebsite", "Site oficial", "Official website", "Sitio oficial", "Официальный сайт");
        Add("NavDiscord", "Discord", "Discord", "Discord", "Discord");
        Add("OpenGameFolder", "Abrir pasta", "Open folder", "Abrir carpeta", "Открыть папку");
        Add("OpenGameFolderTooltip", "Abrir a pasta do jogo selecionada", "Open the selected game folder", "Abrir la carpeta del juego seleccionada", "Открыть выбранную папку игры");
        Add("NoGameFolderToOpen", "A pasta do jogo estará disponível quando o download começar. Clique em BAIXAR para começar.", "The game folder will be available once the download starts. Click DOWNLOAD to begin.", "La carpeta del juego estará disponible cuando comience la descarga. Pulsa DESCARGAR para empezar.", "Папка игры появится после начала загрузки. Нажми СКАЧАТЬ, чтобы начать.");
        Add("GameFolderUnavailable", "A pasta do jogo salva está indisponível. Confira se o disco está conectado e se a pasta ainda existe.", "The saved game folder is unavailable. Check that the drive is connected and the folder still exists.", "La carpeta del juego guardada no está disponible. Comprueba que el disco esté conectado y que la carpeta aún exista.", "Сохранённая папка игры недоступна. Проверь, подключён ли диск и существует ли папка.");
        Add("OpenGameFolderError", "Não foi possível abrir a pasta do jogo. Tente novamente.", "Could not open the game folder. Please try again.", "No se pudo abrir la carpeta del juego. Inténtalo de nuevo.", "Не удалось открыть папку игры. Повтори попытку.");
        Add("NavSettings", "Configurações", "Settings", "Configuración", "Настройки");
        Add("BundledSettingsError", "Não foi possível confirmar a pasta salva desta cópia do launcher. Entre em contato com o suporte para continuar.", "The saved game folder for this copy of the launcher could not be confirmed. Please contact support to continue.", "No se pudo confirmar la carpeta guardada de esta copia del launcher. Contacta con el soporte para continuar.", "Не удалось подтвердить сохранённую папку игры для этой копии лаунчера. Обратись в службу поддержки.");
        Add("UninstallPortableOtherFolder", "Esta cópia do launcher está junto de outro cliente. Para removê-los juntos, selecione novamente a pasta do cliente que contém este launcher.", "This copy of the launcher is bundled with a different client. To remove them together, select the client folder that contains this launcher again.", "Esta copia del launcher está junto a otro cliente. Para eliminarlos juntos, selecciona de nuevo la carpeta del cliente que contiene este launcher.", "Эта копия лаунчера находится в папке другого клиента. Чтобы удалить их вместе, снова выбери папку клиента, содержащую этот лаунчер.");
        Add("UninstallPortableRepairFirst", "Não foi possível reconhecer o cliente nesta pasta. Feche esta janela, abra o launcher e use Reparar arquivos antes de tentar desinstalar novamente.", "The client in this folder could not be recognized. Close this window, open the launcher and use Repair files before trying to uninstall again.", "No se pudo reconocer el cliente de esta carpeta. Cierra esta ventana, abre el launcher y usa Reparar archivos antes de intentar desinstalar de nuevo.", "Не удалось распознать клиент в этой папке. Закрой это окно, открой лаунчер и выбери «Восстановить файлы», затем повтори удаление.");
        Add("PortalTagline", "INTERLUDE C6", "INTERLUDE C6", "INTERLUDE C6", "INTERLUDE C6");
        Add("WebsiteButton", "SITE OFICIAL  ↗", "OFFICIAL WEBSITE  ↗", "SITIO OFICIAL  ↗", "ОФИЦИАЛЬНЫЙ САЙТ  ↗");
        Add("Minimize", "Minimizar", "Minimize", "Minimizar", "Свернуть");
        Add("Close", "Fechar", "Close", "Cerrar", "Закрыть");
        Add("HeroTitle", "L2 SAGA CLUB", "L2 SAGA CLUB", "L2 SAGA CLUB", "L2 SAGA CLUB");
        Add("HeroSubtitle", "Lineage 2 Interlude 20x. Espírito clássico, aventuras sem fim.", "Lineage 2 Interlude 20x. Classic spirit, endless adventures.", "Lineage 2 Interlude 20x. Espíritu clásico, aventuras sin fin.", "Lineage 2 Interlude 20x. Дух классики, бесконечные приключения.");
        Add("CommunityButton", "ENTRE PARA A COMUNIDADE  ↗", "JOIN THE COMMUNITY  ↗", "ÚNETE A LA COMUNIDAD  ↗", "ПРИСОЕДИНИТЬСЯ К СООБЩЕСТВУ  ↗");
        Add("WorldTagline", "SUA HISTÓRIA COMEÇA EM ADEN", "YOUR STORY BEGINS IN ADEN", "TU HISTORIA COMIENZA EN ADEN", "ТВОЯ ИСТОРИЯ НАЧИНАЕТСЯ В АДЕНЕ");
        Add("ChronicleSpirit", "ESPÍRITO CLÁSSICO", "CLASSIC SPIRIT", "ESPÍRITU CLÁSICO", "ДУХ КЛАССИКИ");
        Add("WelcomeHeading", "BEM-VINDO AO SAGA CLUB", "WELCOME TO SAGA CLUB", "BIENVENIDO A SAGA CLUB", "ДОБРО ПОЖАЛОВАТЬ В SAGA CLUB");
        Add("PrepareJourney", "Instalar o jogo", "Install the game", "Instalar el juego", "Установка игры");
        Add("ChooseFolderHint", "A pasta do jogo será criada automaticamente.", "Your game folder will be created automatically.", "La carpeta del juego se creará automáticamente.", "Папка игры будет создана автоматически.");
        Add("SmartUpdate", "ATUALIZAÇÃO INTELIGENTE", "SMART UPDATES", "ACTUALIZACIÓN INTELIGENTE", "БЫСТРОЕ ОБНОВЛЕНИЕ");
        Add("Play", "JOGAR", "PLAY", "JUGAR", "ИГРАТЬ");
        Add("Start", "BAIXAR", "DOWNLOAD", "DESCARGAR", "СКАЧАТЬ");
        Add("ContinueDownload", "CONTINUAR", "CONTINUE", "CONTINUAR", "ПРОДОЛЖИТЬ");
        Add("CheckFiles", "Verificar arquivos", "Verify files", "Verificar archivos", "Проверить файлы");
        Add("CancelUpdate", "CANCELAR ATUALIZAÇÃO", "CANCEL UPDATE", "CANCELAR ACTUALIZACIÓN", "ОТМЕНИТЬ ОБНОВЛЕНИЕ");
        Add("PlayOffline", "Jogar sem verificar", "Play without checking", "Jugar sin verificar", "Играть без проверки");
        Add("FolderNotSelected", "INSTALAÇÃO AUTOMÁTICA EM UM DISCO COM ESPAÇO", "AUTOMATIC INSTALLATION ON A DRIVE WITH FREE SPACE", "INSTALACIÓN AUTOMÁTICA EN UN DISCO CON ESPACIO", "АВТОМАТИЧЕСКАЯ УСТАНОВКА НА ДИСК СО СВОБОДНЫМ МЕСТОМ");
        Add("SettingsTitle", "Seu portal, do seu jeito.", "Your portal, your way.", "Tu portal, a tu manera.", "Твой портал, твои настройки.");
        Add("GameFolderHeading", "PASTA DO LINEAGE II", "LINEAGE II FOLDER", "CARPETA DE LINEAGE II", "ПАПКА LINEAGE II");
        Add("GameFolderHelp", "Ao clicar em BAIXAR, o launcher cria a pasta em um disco com espaço. Já tem o jogo ou prefere outro local? Use o botão abaixo. Os arquivos existentes permanecem no local anterior.", "Click DOWNLOAD to create the game folder on a drive with free space. Already have the game or prefer another location? Use the button below. Existing files stay in their previous location.", "Pulsa DESCARGAR para crear la carpeta en un disco con espacio. ¿Ya tienes el juego o prefieres otra ubicación? Usa el botón de abajo. Los archivos existentes permanecen en su ubicación anterior.", "Нажми СКАЧАТЬ: лаунчер создаст папку на диске со свободным местом. Игра уже есть или нужна другая папка? Используй кнопку ниже. Существующие файлы останутся на прежнем месте.");
        Add("ChooseGameFolder", "ESCOLHER PASTA DO JOGO", "CHOOSE GAME FOLDER", "ELEGIR CARPETA DEL JUEGO", "ВЫБРАТЬ ПАПКУ ИГРЫ");
        Add("RepairHeading", "ARQUIVOS DO JOGO", "GAME FILES", "ARCHIVOS DEL JUEGO", "ФАЙЛЫ ИГРЫ");
        Add("RepairHelp", "Se o jogo apresentar problemas, confira todos os arquivos e baixe novamente os que estiverem ausentes ou alterados.", "If the game has problems, check all files and download any that are missing or changed.", "Si el juego presenta problemas, comprueba todos los archivos y descarga de nuevo los que falten o hayan cambiado.", "Если в игре возникли проблемы, проверь все файлы и загрузи отсутствующие или изменённые заново.");
        Add("RepairFiles", "REPARAR ARQUIVOS", "REPAIR FILES", "REPARAR ARCHIVOS", "ВОССТАНОВИТЬ ФАЙЛЫ");
        Add("UninstallTitle", "Desinstalar o Saga Club", "Uninstall Saga Club", "Desinstalar Saga Club", "Удалить Saga Club");
        Add("UninstallAction", "Desinstalar launcher e jogo", "Uninstall launcher and game", "Desinstalar launcher y juego", "Удалить лаунчер и игру");
        Add("UninstallHelp", "Remove o launcher e o jogo da pasta selecionada, incluindo configurações e capturas de tela. Você confirmará a pasta antes da exclusão.", "Remove the launcher and the game from the selected folder, including settings and screenshots. You will confirm the folder before deletion.", "Elimina el launcher y el juego de la carpeta seleccionada, incluidos los ajustes y las capturas de pantalla. Confirmarás la carpeta antes de eliminarla.", "Удаляет лаунчер и игру из выбранной папки, включая настройки и снимки экрана. Перед удалением нужно подтвердить папку.");
        Add("UninstallConfirmHelp", "A pasta selecionada e todo o seu conteúdo serão apagados permanentemente, incluindo arquivos do jogo, configurações, capturas de tela e replays. Salve em outro local o que quiser manter.", "The selected folder and all its contents will be permanently deleted, including game files, settings, screenshots and replays. Copy anything you want to keep to another location.", "La carpeta seleccionada y todo su contenido se eliminarán permanentemente, incluidos los archivos del juego, ajustes, capturas de pantalla y repeticiones. Guarda en otro lugar lo que quieras conservar.", "Выбранная папка и всё её содержимое будут удалены безвозвратно, включая файлы игры, настройки, снимки экрана и записи повторов. Скопируй нужные файлы в другое место.");
        Add("UninstallAcknowledgement", "Entendo que a pasta do jogo selecionada e todo o seu conteúdo serão apagados.", "I understand that the selected game folder and all its contents will be deleted.", "Entiendo que se eliminarán la carpeta del juego seleccionada y todo su contenido.", "Я понимаю, что выбранная папка игры и всё её содержимое будут удалены.");
        Add("UninstallChooseFolder", "Escolher pasta para remover", "Choose folder to remove", "Elegir carpeta para eliminar", "Выбрать папку для удаления");
        Add("UninstallNoGame", "O jogo não foi baixado ou já foi removido", "The game was not downloaded or has already been removed", "El juego no se descargó o ya fue eliminado", "Игра не была загружена или уже удалена");
        Add("UninstallSelectFolder", "Selecione a pasta principal do jogo, que contém a pasta system.", "Select the main game folder, which contains the system folder.", "Selecciona la carpeta principal del juego, que contiene la carpeta system.", "Выбери основную папку игры, в которой находится папка system.");
        Add("UninstallUnknownFolder", "Selecione a pasta do jogo para removê-la junto com o launcher ou confirme que o jogo não está instalado.", "Select the game folder to remove with the launcher, or confirm that the game is not installed.", "Selecciona la carpeta del juego para eliminarla junto con el launcher o confirma que el juego no está instalado.", "Выбери папку игры для удаления вместе с лаунчером или подтверди, что игра не установлена.");
        Add("UninstallMissingFolder", "A pasta selecionada não existe mais. Somente o launcher será removido.", "The selected folder no longer exists. Only the launcher will be removed.", "La carpeta seleccionada ya no existe. Solo se eliminará el launcher.", "Выбранная папка больше не существует. Будет удалён только лаунчер.");
        Add("UninstallNoGameHelp", "Somente o launcher será removido.", "Only the launcher will be removed.", "Solo se eliminará el launcher.", "Будет удалён только лаунчер.");
        Add("UninstallConfirmNoGame", "Confirmo que não há arquivos do jogo para remover.", "I confirm that there are no game files to remove.", "Confirmo que no hay archivos del juego para eliminar.", "Подтверждаю, что файлов игры для удаления нет.");
        Add("UninstallProgress", "Removendo arquivos do jogo: {0} / {1}", "Removing game files: {0} / {1}", "Eliminando archivos del juego: {0} / {1}", "Удаление файлов игры: {0} / {1}");
        Add("UninstallPreparing", "Conferindo a pasta antes de remover...", "Checking the folder before removal...", "Comprobando la carpeta antes de eliminarla...", "Проверка папки перед удалением...");
        Add("UninstallCancel", "Cancelar", "Cancel", "Cancelar", "Отмена");
        Add("UninstallCloseGame", "Feche o jogo desta pasta antes de desinstalar.", "Close the game from this folder before uninstalling.", "Cierra el juego de esta carpeta antes de desinstalar.", "Перед удалением закрой игру из этой папки.");
        Add("UninstallCloseLauncher", "Feche o launcher antes de continuar a desinstalação.", "Close the launcher before continuing the uninstall.", "Cierra el launcher antes de continuar con la desinstalación.", "Закрой лаунчер перед продолжением удаления.");
        Add("UninstallInvalidFolder", "Não é possível remover esta pasta com segurança. Selecione uma pasta dedicada ao jogo.", "This folder cannot be safely removed. Select a folder dedicated to the game.", "No se puede eliminar esta carpeta de forma segura. Selecciona una carpeta dedicada al juego.", "Эту папку нельзя безопасно удалить. Выбери отдельную папку, предназначенную для игры.");
        Add("UninstallFailed", "Não foi possível remover todos os arquivos. O launcher foi mantido. Feche o jogo e os programas que estejam usando esta pasta e tente novamente.", "Some files could not be removed. The launcher has been kept. Close the game and any programs using this folder, then try again.", "No se pudieron eliminar todos los archivos. El launcher se ha conservado. Cierra el juego y los programas que usen esta carpeta e inténtalo de nuevo.", "Не удалось удалить все файлы. Лаунчер сохранён. Закрой игру и программы, использующие эту папку, и повтори попытку.");
        Add("UninstallUnavailable", "O desinstalador não foi encontrado. Instale a versão mais recente do setup e use a opção de desinstalar novamente.", "The uninstaller was not found. Install the latest setup and use the uninstall option again.", "No se encontró el desinstalador. Instala la versión más reciente del setup y vuelve a usar la opción de desinstalar.", "Программа удаления не найдена. Установи последнюю версию setup и снова выбери удаление.");
        Add("UninstallStartFailed", "Não foi possível abrir o desinstalador. Tente novamente.", "Could not open the uninstaller. Please try again.", "No se pudo abrir el desinstalador. Inténtalo de nuevo.", "Не удалось открыть программу удаления. Повтори попытку.");
        Add("UninstallPreview", "Esta é uma prévia. Nenhum arquivo será removido.", "This is a preview. No files will be removed.", "Esta es una vista previa. No se eliminará ningún archivo.", "Это предварительный просмотр. Файлы не будут удалены.");
        Add("UninstallBusy", "Aguarde a atualização terminar ou cancele-a antes de desinstalar.", "Wait for the update to finish or cancel it before uninstalling.", "Espera a que termine la actualización o cancélala antes de desinstalar.", "Дождись завершения обновления или отмени его перед удалением.");
        Add("UninstallDriveUnavailable", "O disco do jogo está indisponível. Reconecte-o para remover o jogo junto com o launcher.", "The game's drive is unavailable. Reconnect it to remove the game with the launcher.", "El disco del juego no está disponible. Vuelve a conectarlo para eliminar el juego junto con el launcher.", "Диск с игрой недоступен. Подключи его снова, чтобы удалить игру вместе с лаунчером.");
        Add("LanguageLabel", "IDIOMA", "LANGUAGE", "IDIOMA", "ЯЗЫК");
        Add("NoneFolder", "Definida automaticamente ao baixar.", "Chosen automatically when downloading.", "Se elige automáticamente al descargar.", "Будет выбрана автоматически при загрузке.");
        Add("PreparingInstallation", "Preparando a instalação...", "Preparing installation...", "Preparando la instalación...", "Подготовка установки...");
        Add("ChoosingDrive", "Procurando espaço para instalar o jogo.", "Finding space to install the game.", "Buscando espacio para instalar el juego.", "Поиск места для установки игры.");
        Add("InstallationUnavailable", "Confira o espaço e a pasta", "Check free space and folder", "Comprueba el espacio y la carpeta", "Проверь место и папку");
        Add("AutomaticSpaceError", "Nenhum disco interno tem espaço suficiente. Libere espaço e tente novamente.", "No internal drive has enough free space. Free up space and try again.", "Ningún disco interno tiene espacio suficiente. Libera espacio e inténtalo de nuevo.", "На внутренних дисках недостаточно места. Освободи место и попробуй снова.");
        Add("AutomaticFolderError", "Não foi possível criar a pasta automaticamente. Confira os discos e as permissões ou escolha outra pasta nas configurações.", "Could not create the folder automatically. Check drives and permissions or choose another folder in settings.", "No se pudo crear la carpeta automáticamente. Comprueba los discos y permisos o elige otra carpeta en los ajustes.", "Не удалось создать папку автоматически. Проверь диски и права доступа или выбери другую папку в настройках.");
        Add("SelectedSpaceError", "O disco da pasta salva não tem espaço suficiente. Libere espaço ou escolha outra pasta nas configurações.", "The saved folder's drive has insufficient space. Free up space or choose another folder in settings.", "El disco de la carpeta guardada no tiene espacio suficiente. Libera espacio o elige otra carpeta en los ajustes.", "На диске сохранённой папки недостаточно места. Освободи место или выбери другую папку в настройках.");
        Add("RequiredSpace", "Espaço livre necessário, incluindo margem: {0}.", "Free space required, including reserve: {0}.", "Espacio libre necesario, incluido el margen: {0}.", "Требуется свободное место с запасом: {0}.");
        Add("SpaceAvailableRequired", "Disponível: {0}. Necessário, incluindo margem: {1}.", "Available: {0}. Required, including reserve: {1}.", "Disponible: {0}. Necesario, incluido el margen: {1}.", "Доступно: {0}. Требуется с запасом: {1}.");
        Add("SavedDriveUnavailable", "O disco da pasta salva está indisponível. Reconecte esse disco ou escolha outra pasta nas configurações.", "The saved folder's drive is unavailable. Reconnect that drive or choose another folder in settings.", "El disco de la carpeta guardada no está disponible. Vuelve a conectarlo o elige otra carpeta en los ajustes.", "Диск сохранённой папки недоступен. Подключи его или выбери другую папку в настройках.");
        Add("DriveChoiceTitle", "ESCOLHA UM DISCO", "CHOOSE A DRIVE", "ELIGE UN DISCO", "ВЫБЕРИ ДИСК");
        Add("DriveChoiceSpaceHelp", "C: e D: não têm espaço suficiente ou não estão disponíveis. Escolha outro disco. A pasta L2SagaClub será criada automaticamente.", "C: and D: have insufficient space or are unavailable. Choose another drive. The L2SagaClub folder will be created automatically.", "C: y D: no tienen espacio suficiente o no están disponibles. Elige otro disco. La carpeta L2SagaClub se creará automáticamente.", "На дисках C: и D: недостаточно места или они недоступны. Выбери другой диск. Папка L2SagaClub будет создана автоматически.");
        Add("DriveChoiceHelp", "Não foi possível criar a pasta em C: ou D:. Escolha um disco com espaço e permissão de gravação. A pasta L2SagaClub será criada automaticamente.", "Could not create the folder on C: or D:. Choose a drive with free space and write permission. The L2SagaClub folder will be created automatically.", "No se pudo crear la carpeta en C: o D:. Elige un disco con espacio y permiso de escritura. La carpeta L2SagaClub se creará automáticamente.", "Не удалось создать папку на C: или D:. Выбери диск со свободным местом и правом записи. Папка L2SagaClub будет создана автоматически.");
        Add("DriveAvailableSpace", "{0} — {1} LIVRES", "{0} — {1} FREE", "{0} — {1} LIBRES", "{0} — СВОБОДНО {1}");
        Add("DriveTooSmall", "SEM ESPAÇO", "NOT ENOUGH SPACE", "SIN ESPACIO", "МАЛО МЕСТА");
        Add("SelectDriveHint", "Selecione o disco e clique em INSTALAR.", "Select the drive and click INSTALL.", "Selecciona el disco y pulsa INSTALAR.", "Выбери диск и нажми УСТАНОВИТЬ.");
        Add("NoEligibleDrive", "Nenhum disco tem espaço suficiente. Libere espaço e clique em ATUALIZAR, ou cancele para tentar depois.", "No drive has enough space. Free up space and click REFRESH, or cancel and try later.", "Ningún disco tiene espacio suficiente. Libera espacio y pulsa ACTUALIZAR, o cancela para intentarlo después.", "Ни на одном диске нет места. Освободи место и нажми ОБНОВИТЬ или отмени установку и попробуй позже.");
        Add("DriveListError", "Não foi possível consultar os discos. Clique em ATUALIZAR para tentar novamente.", "Could not read the drive list. Click REFRESH to try again.", "No se pudo consultar la lista de discos. Pulsa ACTUALIZAR para intentarlo de nuevo.", "Не удалось получить список дисков. Нажми ОБНОВИТЬ для повтора.");
        Add("DriveCreationFailed", "Não foi possível usar esse disco. Confira o espaço e as permissões ou selecione outro disco.", "Could not use that drive. Check free space and permissions or select another drive.", "No se pudo usar ese disco. Comprueba el espacio y los permisos o selecciona otro disco.", "Не удалось использовать этот диск. Проверь место и права доступа или выбери другой диск.");
        Add("RefreshDrives", "ATUALIZAR", "REFRESH", "ACTUALIZAR", "ОБНОВИТЬ");
        Add("CancelInstall", "CANCELAR", "CANCEL", "CANCELAR", "ОТМЕНА");
        Add("InstallOnDrive", "INSTALAR", "INSTALL", "INSTALAR", "УСТАНОВИТЬ");
        Add("FeedPendingAddress", "Aguardando o endereço do servidor de atualização.", "Waiting for the update server address.", "Esperando la dirección del servidor de actualización.", "Адрес сервера обновлений ещё не настроен.");
        Add("FeedPendingStatus", "Servidor de atualização pendente", "Update server not configured", "Servidor de actualización pendiente", "Сервер обновлений не настроен");
        Add("FeedPendingDetail", "O administrador precisa configurar os endereços de atualização.", "The administrator needs to configure the update addresses.", "El administrador debe configurar las direcciones de actualización.", "Администратору нужно настроить адреса обновлений.");
        Add("InvalidExecutableRelative", "O executável deve estar dentro da pasta do jogo.", "The executable must be inside the game folder.", "El ejecutable debe estar dentro de la carpeta del juego.", "Исполняемый файл должен находиться в папке игры.");
        Add("InvalidExecutablePath", "O caminho do executável está incorreto na configuração.", "The configured executable path is invalid.", "La ruta del ejecutable en la configuración no es válida.", "В настройках указан неверный путь к исполняемому файлу.");
        Add("SelectFolderTitle", "Escolha uma pasta vazia para instalar o jogo ou a pasta do cliente existente.", "Choose an empty folder to install the game or your existing client folder.", "Elige una carpeta vacía para instalar el juego o la carpeta de tu cliente existente.", "Выбери пустую папку для установки игры или папку существующего клиента.");
        Add("ChooseSubfolder", "Crie e selecione uma pasta dentro do disco, como C:\\L2SagaClub. Não selecione apenas C:\\ ou D:\\.", "Create and select a folder on the drive, such as C:\\L2SagaClub. Do not select only C:\\ or D:\\.", "Crea y selecciona una carpeta dentro del disco, como C:\\L2SagaClub. No selecciones solo C:\\ o D:\\.", "Создай и выбери папку на диске, например C:\\L2SagaClub. Не выбирай только C:\\ или D:\\.");
        Add("SeparateGameFolder", "Escolha uma pasta separada da instalação do launcher, por exemplo C:\\L2SagaClub.", "Choose a folder separate from the launcher installation, such as C:\\L2SagaClub.", "Elige una carpeta distinta de la del launcher, por ejemplo C:\\L2SagaClub.", "Выбери отдельную папку для игры, например C:\\L2SagaClub.");
        Add("WriteFolderError", "Não foi possível criar ou gravar na pasta escolhida. Crie uma pasta pelo Explorador de Arquivos, como C:\\L2SagaClub, e selecione-a novamente.", "Could not create or write to the selected folder. Create a folder in File Explorer, such as C:\\L2SagaClub, and select it again.", "No se pudo crear la carpeta o escribir en ella. Crea una carpeta con el Explorador de archivos, como C:\\L2SagaClub, y selecciónala de nuevo.", "Не удалось создать папку или записать в неё файлы. Создай папку в Проводнике, например C:\\L2SagaClub, и выбери её снова.");
        Add("FolderSaveError", "A pasta permite gravação, mas não foi possível salvar sua escolha. Feche o launcher e tente novamente.", "The folder is writable, but your selection could not be saved. Close the launcher and try again.", "La carpeta permite escribir, pero no se pudo guardar tu selección. Cierra el launcher e inténtalo de nuevo.", "Запись в папку разрешена, но сохранить выбор не удалось. Закрой лаунчер и попробуй снова.");
        Add("GameProcessUnknown", "Não foi possível conferir se o jogo está aberto. Feche os clientes do Lineage II e tente novamente.", "Could not check whether the game is running. Close any Lineage II clients and try again.", "No se pudo comprobar si el juego está abierto. Cierra los clientes de Lineage II e inténtalo de nuevo.", "Не удалось проверить, запущена ли игра. Закрой клиенты Lineage II и попробуй снова.");
        Add("AlmostReady", "Sua jornada está quase pronta", "Your journey is almost ready", "Tu aventura está a punto de comenzar", "Всё почти готово к приключению");
        Add("CheckBeforePlay", "Verifique os arquivos antes de entrar no mundo de Aden.", "Check your files before entering the world of Aden.", "Verifica los archivos antes de entrar al mundo de Aden.", "Проверь файлы перед входом в мир Адена.");
        Add("CloseGameForUpdate", "Feche o Lineage II desta pasta antes de atualizar os arquivos.", "Close the Lineage II client from this folder before updating.", "Cierra el cliente de Lineage II de esta carpeta antes de actualizar.", "Перед обновлением закрой клиент Lineage II из этой папки.");
        Add("FullVerification", "VERIFICAÇÃO COMPLETA", "FULL VERIFICATION", "VERIFICACIÓN COMPLETA", "ПОЛНАЯ ПРОВЕРКА");
        Add("PreparingJourney", "PREPARANDO SUA JORNADA", "PREPARING YOUR JOURNEY", "PREPARANDO TU AVENTURA", "ПОДГОТОВКА К ПРИКЛЮЧЕНИЮ");
        Add("CheckingFiles", "Conferindo os arquivos...", "Checking your files...", "Verificando los archivos...", "Проверка файлов...");
        Add("FilesUpdated", "ARQUIVOS ATUALIZADOS", "FILES UP TO DATE", "ARCHIVOS ACTUALIZADOS", "ФАЙЛЫ ОБНОВЛЕНЫ");
        Add("AdenAwaits", "Jogo atualizado", "Game up to date", "Juego actualizado", "Игра обновлена");
        Add("FilesChecked", "Arquivos conferidos", "Files verified", "Archivos verificados", "Файлы проверены");
        Add("ReadyDetail", "Pronto para entrar", "Ready to enter", "Listo para entrar", "Всё готово для входа");
        Add("MissingExecutableDetail", "system\\l2.exe não foi encontrado. Selecione o cliente correto ou aguarde a publicação do arquivo.", "system\\l2.exe was not found. Select the correct client or wait for the file to be published.", "No se encontró system\\l2.exe. Selecciona el cliente correcto o espera a que se publique el archivo.", "Файл system\\l2.exe не найден. Выбери нужный клиент или дождись публикации файла.");
        Add("FilesCheckedCount", "{0:N0} ARQUIVOS CONFERIDOS", "{0:N0} FILES VERIFIED", "{0:N0} ARCHIVOS VERIFICADOS", "ПРОВЕРЕНО ФАЙЛОВ: {0:N0}");
        Add("UpdateInterrupted", "ATUALIZAÇÃO INTERROMPIDA", "UPDATE INTERRUPTED", "ACTUALIZACIÓN INTERRUMPIDA", "ОБНОВЛЕНИЕ ПРЕРВАНО");
        Add("ContinueLater", "Você pode continuar depois", "You can continue later", "Puedes continuar más tarde", "Можно продолжить позже");
        Add("ResumeDetail", "Os arquivos já concluídos serão reaproveitados na próxima verificação.", "Completed files will be reused during the next check.", "Los archivos completados se reutilizarán en la próxima verificación.", "Уже загруженные файлы будут использованы при следующей проверке.");
        Add("UpdateFailed", "NÃO FOI POSSÍVEL ATUALIZAR", "UPDATE FAILED", "NO SE PUDO ACTUALIZAR", "НЕ УДАЛОСЬ ОБНОВИТЬ");
        Add("TryAgain", "Vamos tentar novamente?", "Let's try again", "Volvamos a intentarlo", "Попробуем ещё раз");
        Add("ConnectionError", "Não foi possível acessar a atualização. Confira sua conexão e tente novamente.", "Could not reach the update server. Check your connection and try again.", "No se pudo acceder a la actualización. Comprueba tu conexión e inténtalo de nuevo.", "Не удалось подключиться к серверу обновлений. Проверь соединение и попробуй ещё раз.");
        Add("PermissionError", "O Windows bloqueou a escrita. Use uma pasta com permissão ou abra como administrador.", "Windows blocked writing to this folder. Choose a writable folder or run as administrator.", "Windows bloqueó la escritura. Usa una carpeta con permisos o ejecuta como administrador.", "Windows запретила запись. Выбери папку с правом записи или запусти программу от имени администратора.");
        Add("InvalidServerData", "Os arquivos recebidos não passaram na verificação. Tente novamente ou avise a equipe do servidor.", "The received files failed verification. Try again or contact the server team.", "Los archivos recibidos no superaron la verificación. Inténtalo de nuevo o avisa al equipo del servidor.", "Полученные файлы не прошли проверку. Попробуй ещё раз или сообщи команде сервера.");
        Add("FileUpdateError", "Não foi possível atualizar um arquivo. Feche o jogo e confira o espaço em disco.", "A file could not be updated. Close the game and check your free disk space.", "No se pudo actualizar un archivo. Cierra el juego y comprueba el espacio en disco.", "Не удалось обновить файл. Закрой игру и проверь свободное место на диске.");
        Add("UnexpectedError", "Não foi possível concluir esta ação. Tente novamente. Os detalhes foram registrados no log.", "This action could not be completed. Try again. Details were recorded in the log.", "No se pudo completar esta acción. Inténtalo de nuevo. Los detalles se guardaron en el registro.", "Не удалось выполнить действие. Попробуй ещё раз. Подробности сохранены в журнале.");
        Add("UpdatingWorld", "Atualizando seu mundo...", "Updating your world...", "Actualizando tu mundo...", "Обновляем твой мир...");
        Add("CheckingServer", "Verificando a versão disponível no servidor.", "Checking the version available on the server.", "Consultando la versión disponible en el servidor.", "Проверка доступной версии на сервере.");
        Add("ConnectingServer", "Conectando ao servidor...", "Connecting to the server...", "Conectando al servidor...", "Подключение к серверу...");
        Add("PreparingDownload", "Preparando atualização...", "Preparing the update...", "Preparando la actualización...", "Подготовка обновления...");
        Add("FilesProgress", "{0:N0} / {1:N0} ARQUIVOS", "{0:N0} / {1:N0} FILES", "{0:N0} / {1:N0} ARCHIVOS", "ФАЙЛЫ: {0:N0} / {1:N0}");
        Add("QuickCheck", "VERIFICAÇÃO RÁPIDA", "QUICK CHECK", "VERIFICACIÓN RÁPIDA", "БЫСТРАЯ ПРОВЕРКА");
        Add("AlreadyRunningGame", "O jogo desta pasta já está aberto.", "The game from this folder is already running.", "El juego de esta carpeta ya está abierto.", "Игра из этой папки уже запущена.");
        Add("MissingExecutable", "system\\l2.exe não foi encontrado. Escolha a pasta correta ou faça a atualização.", "system\\l2.exe was not found. Choose the correct folder or update the game.", "No se encontró system\\l2.exe. Elige la carpeta correcta o actualiza el juego.", "Файл system\\l2.exe не найден. Выбери нужную папку или обнови игру.");
        Add("LaunchGameError", "Não foi possível iniciar o jogo. Verifique os arquivos e tente novamente.", "The game could not be started. Check your files and try again.", "No se pudo iniciar el juego. Verifica los archivos e inténtalo de nuevo.", "Не удалось запустить игру. Проверь файлы и попробуй ещё раз.");
        Add("LinkMissing", "Este link ainda não foi configurado pela equipe do servidor.", "This link has not been configured by the server team yet.", "El equipo del servidor aún no ha configurado este enlace.", "Команда сервера ещё не настроила эту ссылку.");
        Add("OpenLinkError", "Não foi possível abrir o link. Confira seu navegador padrão.", "Could not open the link. Check your default browser.", "No se pudo abrir el enlace. Comprueba tu navegador predeterminado.", "Не удалось открыть ссылку. Проверь браузер по умолчанию.");
        Add("ClosingSafe", "Encerrando com segurança...", "Closing safely...", "Cerrando de forma segura...", "Безопасное завершение...");
        Add("OfflineConfirm", "Iniciar sem confirmar a versão dos arquivos? O cliente pode estar desatualizado.", "Start without checking the file version? Your client may be out of date.", "¿Iniciar sin comprobar la versión de los archivos? El cliente podría estar desactualizado.", "Запустить игру без проверки версии файлов? Клиент может быть устаревшим.");
        Add("OpenFolderError", "Não foi possível abrir a pasta do launcher.", "Could not open the launcher folder.", "No se pudo abrir la carpeta del launcher.", "Не удалось открыть папку лаунчера.");
        Add("InstanceAlreadyOpen", "O launcher já está aberto.", "The launcher is already open.", "El launcher ya está abierto.", "Лаунчер уже открыт.");
        Add("AppUnexpectedError", "O launcher encontrou um problema. Feche e abra novamente. Os detalhes foram registrados no log.", "The launcher encountered a problem. Close it and open it again. Details were recorded in the log.", "El launcher encontró un problema. Ciérralo y vuelve a abrirlo. Los detalles se guardaron en el registro.", "В лаунчере произошла ошибка. Закрой и открой его снова. Подробности сохранены в журнале.");
        Add("LanguageSaveError", "O idioma foi alterado, mas não foi possível salvar a preferência para a próxima abertura.", "The language was changed, but the preference could not be saved for the next launch.", "El idioma cambió, pero no se pudo guardar la preferencia para el próximo inicio.", "Язык изменён, но сохранить выбор для следующего запуска не удалось.");
        Add("UnitGb", "GB", "GB", "GB", "ГБ");
        Add("UnitMb", "MB", "MB", "MB", "МБ");
        Add("UnitKb", "KB", "KB", "KB", "КБ");
        Add("UnitBytes", "B", "B", "B", "Б");
        Add("PerSecond", "/s", "/s", "/s", "/с");
        Add("InstalledProgress", "Gravados {0} / {1}", "Written {0} / {1}", "Guardados {0} / {1}", "Записано {0} / {1}");
        Add("ReceivedProgress", "Recebidos pela rede: {0}. A barra mostra os arquivos descompactados; a velocidade mostra os dados recebidos.", "Received over the network: {0}. The bar shows decompressed files; speed shows incoming data.", "Recibidos por la red: {0}. La barra muestra los archivos descomprimidos; la velocidad muestra los datos recibidos.", "Получено по сети: {0}. Полоса показывает распакованные файлы, скорость — полученные данные.");
        return result;
    }
}
