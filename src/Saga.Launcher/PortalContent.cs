namespace Saga.Launcher;

internal static class PortalContent
{
    static int Language => Localizer.CurrentLanguage switch
    {
        "pt-BR" => 0,
        "es" => 2,
        "ru" => 3,
        _ => 1 // English
    };

    internal static string Label(string key) => Labels.TryGetValue(key, out var row) ? row[Language] : key;

    internal static string Banner(int slide, int field) => Banners[Language, slide, field];

    internal static string Article(int index, int field) => Articles[Language, index, field];

    // pt-BR, en, es, ru
    static readonly Dictionary<string, string[]> Labels = new(StringComparer.Ordinal)
    {
        ["language"] = new[] { "Português", "English", "Español", "Русский" },
        ["site"] = new[] { "Site oficial", "Official site", "Sitio oficial", "Сайт игры" },
        ["guide"] = new[] { "Guia do jogo", "Game guide", "Guía del juego", "Руководство" },
        ["verify"] = new[] { "Verificar arquivos", "Verify files", "Verificar archivos", "Проверить файлы" },
        ["folder"] = new[] { "Abrir pasta", "Open folder", "Abrir carpeta", "Открыть папку" },
        ["select"] = new[] { "Escolher pasta do jogo", "Select game folder", "Elegir carpeta del juego", "Выбрать папку игры" },
        ["repair"] = new[] { "Reparar arquivos", "Repair files", "Reparar archivos", "Исправить файлы" },
        ["uninstall"] = new[] { "Desinstalar", "Uninstall", "Desinstalar", "Удалить" },
        ["state"] = new[] { "Pronto para entrar", "Ready to play", "Listo para jugar", "Всё готово" },
        ["interrupted"] = new[] { "Interrompido", "Interrupted", "Interrumpido", "Прервано" },
        ["error"] = new[] { "Falha na atualização", "Update failed", "Error al actualizar", "Ошибка обновления" },
        ["checking"] = new[] { "Verificando", "Checking", "Verificando", "Проверка" },
        ["play"] = new[] { "Jogar", "Play", "Jugar", "Играть" },
        ["install"] = new[] { "Baixar", "Download", "Descargar", "Скачать" },
        ["first"] = new[] { "Instalar o jogo", "Install game", "Instalar el juego", "Установка" },
        ["updating"] = new[] { "Atualizando", "Updating", "Actualizando", "Обновление" },
        ["cancel"] = new[] { "Cancelar", "Cancel", "Cancelar", "Отмена" },
        ["news"] = new[] { "Conheça o Saga", "Discover Saga", "Conoce Saga", "Мир Saga" },
        ["all"] = new[] { "Ver guia", "View guide", "Ver guía", "Все темы" },
        ["community"] = new[] { "Comunidade", "Community", "Comunidad", "Сообщество" },
        ["back"] = new[] { "Voltar", "Back", "Volver", "Назад" },
        ["current"] = new[] { "Arquivo atual", "Current file", "Archivo actual", "Текущий файл" },
        ["game"] = new[] { "Abrir o jogo", "Start game", "Iniciar juego", "Начать игру" },
        ["min"] = new[] { "Minimizar", "Minimize", "Minimizar", "Свернуть" },
        ["close"] = new[] { "Fechar", "Close", "Cerrar", "Закрыть" },
        ["quick"] = new[] { "Opções do jogo", "Game options", "Opciones del juego", "Параметры игры" },
        ["prefs"] = new[] { "Configurações", "Settings", "Ajustes", "Настройки" },
        ["join"] = new[] { "Entrar no Discord", "Join Discord", "Unirse a Discord", "Перейти в Discord" },
        ["home"] = new[] { "Início", "Home", "Inicio", "Главная" },
        ["next"] = new[] { "Próximo", "Next", "Siguiente", "Далее" },
        ["previous"] = new[] { "Anterior", "Previous", "Anterior", "Назад" }
    };

    // Language, slide, field (eyebrow, first line, second line, action)
    static readonly string[,,] Banners =
    {
        {   // pt-BR
            { "Interlude · 20x", "Sua jornada", "continua aqui.", "Conhecer o servidor" },
            { "O mundo de Aden", "De Gludio", "a Giran.", "Explorar o mundo" },
            { "Comunidade", "Encontre", "seu clã.", "Como encontrar um grupo" }
        },
        {   // en
            { "Interlude · 20x", "Your journey", "continues here.", "Explore the server" },
            { "The world of Aden", "From Gludio", "to Giran.", "Explore the world" },
            { "Community", "Find your", "clan.", "How to find a party" }
        },
        {   // es
            { "Interlude · 20x", "Tu aventura", "continúa aquí.", "Conocer el servidor" },
            { "El mundo de Aden", "De Gludio", "a Giran.", "Explorar el mundo" },
            { "Comunidad", "Encuentra", "tu clan.", "Cómo encontrar un grupo" }
        },
        {   // ru
            { "Interlude · 20x", "Твой путь", "продолжается.", "О сервере" },
            { "Мир Адена", "Из Глудио", "в Гиран.", "Исследовать мир" },
            { "Сообщество", "Найди", "свой клан.", "Как найти группу" }
        }
    };

    // Language, article, field (title, subtitle, first paragraph, second paragraph)
    static readonly string[,,] Articles =
    {
        {   // pt-BR
            {
                "O mundo de Aden", "Cidades e regiões de caça",
                "Em Gludio, procure a Guardiã do Portal para conhecer os destinos disponíveis. Em Giran, passe pela praça para comparar preços de armas e armaduras.",
                "Antes de sair para caçar, combine um ponto de encontro na cidade. Assim, até quem acabou de chegar consegue acompanhar o grupo."
            },
            {
                "Classes e evolução", "Raças, profissões e equipamentos",
                "Prefere lutar de perto, atacar à distância ou manter o grupo de pé? Escolha uma raça e veja quais profissões levam ao estilo que você quer jogar.",
                "Ao trocar de classe, confira as novas habilidades antes de investir em equipamento. A arma ideal para um arqueiro é bem diferente da que serve a um mago."
            },
            {
                "PvE e PvP", "Caçadas, chefes e cercos a castelos",
                "Para enfrentar um chefe, reúna uma party e defina quem segura os ataques, quem cura e quem causa dano.",
                "Nos cercos a castelos, o clã também precisa combinar onde se reunir e quais passagens defender. Mesmo quem prefere jogar de suporte faz diferença na disputa."
            },
            {
                "Primeiros passos", "Da criação do personagem à caça",
                "Crie seu personagem e converse com o guia da vila inicial. Comece pelos monstros próximos e volte à vila para aprender habilidades.",
                "Está voltando ao Interlude? Revise seus atalhos, confira o equipamento e procure uma party da sua faixa de nível."
            },
            {
                "Grupos e clãs", "Encontre gente para jogar",
                "No Discord do Saga, diga sua classe, seu nível e quando costuma jogar. Inclua o que procura, seja uma party para hoje ou um clã para jogar com frequência.",
                "Por exemplo, “Sou healer, jogo à noite e procuro um grupo para evoluir durante a semana.”"
            },
            {
                "Notícias e suporte", "Avisos oficiais e ajuda da equipe",
                "Acompanhe os comunicados do Saga Club no site oficial e no Discord. Consulte os avisos mais recentes antes de organizar uma atividade com seu clã.",
                "Se precisar de ajuda, explique o que aconteceu e envie uma captura da tela sem senhas, códigos ou dados pessoais."
            },
            {
                "L2 Saga Club · Interlude 20x", "Sobre o servidor",
                "O Saga Club é um servidor de Lineage II Interlude 20x. Você pode explorar Aden no seu ritmo, evoluir em grupo ou disputar castelos com um clã.",
                "Comece pelo guia de classes para escolher seu personagem. Se já conhece o Interlude, procure outros jogadores no Discord para montar uma party."
            }
        },
        {   // en
            {
                "The world of Aden", "Towns and hunting grounds",
                "In Gludio, visit the Gatekeeper to see where you can travel. Stop by Giran’s town square to compare prices for weapons and armor.",
                "Pick a meeting place in town before you head out. That way even a first-time visitor can find your party."
            },
            {
                "Classes and progression", "Races, professions and gear",
                "Do you prefer close combat, ranged attacks or keeping your party alive? Choose a race and explore the professions that match your style.",
                "Check your new skills after each class transfer before investing in gear. An archer and a mage rely on very different weapons."
            },
            {
                "PvE and PvP", "Hunting, bosses and castle sieges",
                "Before taking on a boss, get a party together and agree on who will tank, heal and deal damage.",
                "In a castle siege, your clan also needs to plan where to regroup and which passages to defend. Support classes can decide a battle."
            },
            {
                "Getting started", "From character creation to your first hunt",
                "Create your character and speak to the guide in your starting village. Hunt nearby monsters and head back to learn new skills.",
                "Returning to Interlude? Check your shortcuts and equipment, then look for a party around your level."
            },
            {
                "Parties and clans", "Find people to play with",
                "Share your class, level and usual hours on the Saga Discord. Say whether you need a party for tonight or a clan to play with regularly.",
                "For example, “Healer here. I play in the evenings and want to join a leveling party on weekdays.”"
            },
            {
                "News and support", "Official notices and player help",
                "Follow Saga Club announcements on the official website and Discord. Check the latest notices when planning a clan activity.",
                "If you need help, describe what happened and share a screenshot without passwords, codes or personal information."
            },
            {
                "L2 Saga Club · Interlude 20x", "About the server",
                "Saga Club is a Lineage II Interlude 20x server. Explore Aden at your own pace, level with a party or fight for castles with your clan.",
                "Start with the class guide to choose your character. If you already know Interlude, meet other players on Discord and form a party."
            }
        },
        {   // es
            {
                "El mundo de Aden", "Ciudades y zonas de caza",
                "En Gludio, visita a la Guardiana del Portal para conocer los destinos disponibles. En Giran, pasa por la plaza para comparar los precios de armas y armaduras.",
                "Antes de salir de caza, elijan un punto de encuentro en la ciudad. Así todos podrán encontrar al grupo."
            },
            {
                "Clases y progreso", "Razas, profesiones y equipo",
                "¿Prefieres luchar cuerpo a cuerpo, atacar a distancia o proteger al grupo? Elige una raza y explora las profesiones que se adaptan a ti.",
                "Al cambiar de clase, revisa las nuevas habilidades antes de invertir en equipo. Un arquero y un mago usan armas muy distintas."
            },
            {
                "PvE y PvP", "Cacerías, jefes y asedios",
                "Para enfrentarte a un jefe, reúne a tu grupo y decidan quién recibirá los ataques, quién curará y quién hará daño.",
                "En los asedios, el clan también debe acordar dónde reunirse y qué pasos defender. Las clases de apoyo pueden decidir una batalla."
            },
            {
                "Primeros pasos", "De la creación a la primera cacería",
                "Crea tu personaje y habla con el guía de la aldea inicial. Caza monstruos cercanos y vuelve para aprender habilidades.",
                "¿Vuelves a Interlude? Revisa tus accesos rápidos y tu equipo, y busca un grupo de tu nivel."
            },
            {
                "Grupos y clanes", "Encuentra compañeros de juego",
                "Comparte tu clase, nivel y horario habitual en el Discord de Saga. Cuenta si buscas un grupo para hoy o un clan para jugar con frecuencia.",
                "Por ejemplo, “Soy healer, juego por la noche y busco un grupo para subir de nivel entre semana.”"
            },
            {
                "Noticias y soporte", "Avisos oficiales y ayuda",
                "Sigue los anuncios de Saga Club en el sitio oficial y en Discord. Revisa los avisos recientes antes de organizar una actividad con tu clan.",
                "Si necesitas ayuda, explica qué ocurrió y comparte una captura sin contraseñas, códigos ni datos personales."
            },
            {
                "L2 Saga Club · Interlude 20x", "Sobre el servidor",
                "Saga Club es un servidor de Lineage II Interlude 20x. Explora Aden a tu ritmo, sube de nivel en grupo o conquista castillos con tu clan.",
                "Consulta la guía de clases para elegir tu personaje. Si ya conoces Interlude, busca compañeros en Discord y forma un grupo."
            }
        },
        {   // ru
            {
                "Мир Адена", "Города и места охоты",
                "В Глудио поговори с Хранительницей Портала, чтобы узнать о доступных направлениях. На площади Гирана можно сравнить цены на оружие и доспехи.",
                "Перед охотой договоритесь о месте встречи в городе. Так даже новички легко найдут группу."
            },
            {
                "Классы и развитие", "Расы, профессии и снаряжение",
                "Что тебе ближе — сражаться вблизи, атаковать издалека или лечить союзников? Выбери расу и изучи доступные ей профессии.",
                "После смены профессии проверь новые умения, прежде чем покупать снаряжение. Лучнику и магу нужно разное оружие."
            },
            {
                "PvE и PvP", "Охота, боссы и осады замков",
                "Перед боем с боссом собери группу. Решите, кто будет принимать удары, кто будет лечить, а кто — наносить урон.",
                "На осаде замка клану важно знать, где собраться и какие проходы защищать. Игроки поддержки могут решить исход боя."
            },
            {
                "Первые шаги", "От создания героя до первой охоты",
                "Создай персонажа и поговори с помощником в начальной деревне. Поохоться на монстров рядом и вернись за новыми умениями.",
                "Возвращаешься в Interlude? Проверь панель умений и снаряжение, затем найди группу своего уровня."
            },
            {
                "Группы и кланы", "Найди друзей для игры",
                "Укажи в Discord Saga свой класс, уровень и обычное время игры. Расскажи, нужна ли тебе группа на вечер или постоянный клан.",
                "Например, «Играю за целителя по вечерам. Ищу группу для прокачки по будням»."
            },
            {
                "Новости и помощь", "Объявления и поддержка",
                "Следи за объявлениями Saga Club на официальном сайте и в Discord. Проверь последние новости перед встречей с кланом.",
                "Если нужна помощь, опиши проблему и приложи снимок экрана без паролей, кодов и личных данных."
            },
            {
                "L2 Saga Club · Interlude 20x", "О сервере",
                "Saga Club — сервер Lineage II Interlude 20x. Исследуй Аден в своём темпе, развивай персонажа в группе или сражайся за замки вместе с кланом.",
                "Выбери персонажа с помощью руководства по классам. Если уже знаком с Interlude, найди товарищей для игры в Discord."
            }
        }
    };
}
