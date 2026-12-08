using System;
using System.Collections.Generic;
using System.Globalization;

namespace Duo
{
    internal enum UiLabel
    {
        Title,
        TrayHint,
        Show,
        Hide,
        Options,
        Settings,
        Collapse,
        Panel,
        Animate,
        Playful,
        Play,
        PlayHint,
        Pin,
        Pause,
        Quit,
        About,
        Author,
        CodexHelp,
        ClaudeHelp,
        Close,
        Language,
        Mascot,
        SaveError,
        NoQuota,
        Reset,
        Gesture,
        Projects,
        Sessions,
        LastUse,
        Hours,
        Days,
        Loading,
        Fault,
        Index,
        ClaudeTokens,
        CodexTokens,
        Missing,
        NoClaude,
        NoCodex,
        Paused,
        Local,
        IdleState,
        WorkingState,
        ReceivingState,
        WaitingState,
        Presentation,
        OngoingSessions, NoSessions, Now, LastSignal,
        Snooze,
        Minutes,
        Wake,
        OpenDecision,
        SessionUnavailable,
        AutoUpdate,
        CheckUpdate,
        InstallUpdate,
        Checking,
        Updating,
        UpToDate,
        UpdateFound,
        UpdateFailed,
        UpdateConfirm,
        QuotaUsed
    }

    internal sealed class UiText
    {
        internal static readonly string[] Codes = { "pt-BR", "en-US", "zh-CN", "ru-RU" };
        internal static readonly string[] Names = { "Português (Brasil)", "English", "简体中文", "Русский" };
        // Columns follow Codes so each phrase can be reviewed across languages.
        static readonly Dictionary<UiLabel, string[]> Phrases = new Dictionary<UiLabel, string[]> {
            { UiLabel.Title, new[] { "DUO", "DUO", "DUO", "DUO" } },
            { UiLabel.OngoingSessions, new[] { "Sessões em andamento", "Ongoing sessions", "进行中的会话", "Активные сеансы" } },
            { UiLabel.NoSessions, new[] { "Nenhuma sessão ativa", "No active sessions", "暂无活跃会话", "Нет активных сеансов" } },
            { UiLabel.Now, new[] { "< 1 min", "< 1 min", "不到 1 分钟", "< 1 мин" } },
            { UiLabel.LastSignal, new[] { "Última atividade · {0}", "Last activity · {0}", "上次活动 · {0}", "Последняя активность · {0}" } },
            { UiLabel.Snooze, new[] { "Cochilar", "Snooze", "小憩", "Отложить" } },
            { UiLabel.Minutes, new[] { "{0} min", "{0} min", "{0} 分钟", "{0} мин" } },
            { UiLabel.Wake, new[] { "Acordar agora", "Wake now", "立即唤醒", "Разбудить сейчас" } },
            { UiLabel.OpenDecision, new[] { "Abrir sessão pendente", "Open pending session", "打开待处理会话", "Открыть ожидающий сеанс" } },
            { UiLabel.SessionUnavailable, new[] { "Abra a sessão original no seu cliente. O DUO não encontrou um vínculo único com a janela dessa conversa.", "Open the original session in your client. DUO could not identify a unique desktop link for this conversation.", "请在客户端打开原会话。DUO 无法确定此会话的唯一桌面链接。", "Откройте исходный сеанс в клиенте. DUO не нашёл однозначную ссылку на эту беседу." } },
            { UiLabel.AutoUpdate, new[] { "Procurar atualizações automaticamente", "Automatically check for updates", "自动检查更新", "Автоматически проверять обновления" } },
            { UiLabel.CheckUpdate, new[] { "Verificar atualizações", "Check for updates", "检查更新", "Проверить обновления" } },
            { UiLabel.InstallUpdate, new[] { "Atualizar agora…", "Update now…", "立即更新…", "Обновить сейчас…" } },
            { UiLabel.Checking, new[] { "Verificando…", "Checking…", "正在检查…", "Проверка…" } },
            { UiLabel.Updating, new[] { "Preparando atualização…", "Preparing update…", "正在准备更新…", "Подготовка обновления…" } },
            { UiLabel.UpToDate, new[] { "Você já está usando a edição publicada.", "You are running the published build.", "已是发布版本。", "Установлена опубликованная сборка." } },
            { UiLabel.UpdateFound, new[] { "Há uma edição do DUO disponível no GitHub. Abra o menu da bandeja e escolha Atualizar agora.", "A DUO build is available on GitHub. Open the tray menu and choose Update now.", "GitHub 上有可用的 DUO 版本。请在托盘菜单中选择立即更新。", "На GitHub доступна сборка DUO. Выберите «Обновить сейчас» в меню трея." } },
            { UiLabel.UpdateFailed, new[] { "Não foi possível consultar ou iniciar a atualização. Confira o acesso ao GitHub e tente novamente.", "Could not check for or start the update. Check your connection to GitHub and try again.", "无法检查或启动更新。请检查与 GitHub 的连接后重试。", "Не удалось проверить или начать обновление. Проверьте доступ к GitHub и повторите попытку." } },
            { UiLabel.UpdateConfirm, new[] { "Instalar a edição publicada do DUO neste perfil do Windows? O mascote será reaberto quando a instalação terminar.", "Install the published DUO build in this Windows profile? The mascot will reopen when installation finishes.", "要为此 Windows 用户安装已发布的 DUO 版本吗？安装完成后吉祥物会重新打开。", "Установить опубликованную сборку DUO для этого пользователя Windows? Маскот откроется после установки." } },
            { UiLabel.TrayHint, new[] { "DUO · Clique direito para opções", "DUO · Right-click for options", "DUO · 右键打开选项", "DUO · Щёлкните правой кнопкой для настройки" } },
            { UiLabel.Show, new[] { "Mostrar mascote", "Show mascot", "显示吉祥物", "Показать маскота" } },
            { UiLabel.Hide, new[] { "Recolher à bandeja", "Hide in tray", "收起到托盘", "Свернуть в трей" } },
            { UiLabel.Options, new[] { "Opções", "Options", "选项", "Опции" } },
            { UiLabel.Settings, new[] { "Configurações", "Settings", "设置", "Настройки" } },
            { UiLabel.Collapse, new[] { "Recolher painel", "Collapse panel", "收起面板", "Свернуть панель" } },
            { UiLabel.Panel, new[] { "Exibir painel", "Show panel", "显示面板", "Показать панель" } },
            { UiLabel.Animate, new[] { "Animar mascote", "Animate mascot", "启用动画", "Анимация маскота" } },
            { UiLabel.Playful, new[] { "Brincar de esconde-esconde", "Play hide-and-seek", "玩捉迷藏", "Играть в прятки" } },
            { UiLabel.Play, new[] { "Brincar agora", "Play now", "马上玩", "Играть сейчас" } },
            { UiLabel.PlayHint, new[] { "Ative a animação e o esconde-esconde e retome a coleta para brincar.", "Enable animation and hide-and-seek, then resume monitoring to play.", "请开启动画和捉迷藏，并恢复监测。", "Включите анимацию и прятки и возобновите сбор данных, чтобы начать игру." } },
            { UiLabel.Pin, new[] { "Sempre à frente", "Always on top", "总在最前", "Поверх всех окон" } },
            { UiLabel.Pause, new[] { "Pausar coleta", "Pause monitoring", "暂停监测", "Приостановить сбор данных" } },
            { UiLabel.Quit, new[] { "Sair do DUO", "Quit DUO", "退出 DUO", "Выйти из DUO" } },
            { UiLabel.About, new[] { "Sobre", "About", "关于", "О программе" } },
            { UiLabel.Author, new[] { "Autor", "Author", "作者", "Автор" } },
            { UiLabel.CodexHelp, new[] { "Entre no Codex com sua conta do ChatGPT e use uma sessão neste perfil do Windows. O DUO lê os tokens e as cotas que o Codex registra localmente.", "Sign in to Codex with your ChatGPT account and use a session in this Windows profile. DUO reads the token counts and quotas that Codex records locally.", "在此 Windows 用户下使用 ChatGPT 账号登录 Codex 并开始会话。DUO 会读取 Codex 在本地记录的词元数和配额用量。", "Войдите в Codex с учётной записью ChatGPT и начните сеанс в этом профиле Windows. DUO читает расход токенов и квот из локальных записей Codex." } },
            { UiLabel.ClaudeHelp, new[] { "Entre no Claude Code e use uma sessão neste perfil. O DUO soma os tokens dos projetos locais. Para mostrar percentuais, ele precisa de uma captura recente da linha de status do Claude Code Usage Monitor.", "Sign in to Claude Code and use a session in this profile. DUO totals tokens from local projects. Percentages require a recent status line snapshot from Claude Code Usage Monitor.", "在此用户下登录 Claude Code 并开始会话。DUO 会统计本地项目的词元数。要显示百分比，需要 Claude Code Usage Monitor 最近保存的状态栏数据。", "Войдите в Claude Code и начните сеанс в этом профиле. DUO суммирует токены локальных проектов. Для показа процентов нужна свежая запись строки состояния от Claude Code Usage Monitor." } },
            { UiLabel.Close, new[] { "Fechar", "Close", "关闭", "Закрыть" } },
            { UiLabel.Language, new[] { "Idioma", "Language", "语言", "Язык" } },
            { UiLabel.Mascot, new[] { "Mascote", "Mascot", "吉祥物", "Маскот" } },
            { UiLabel.SaveError, new[] { "A preferência vale nesta sessão. Confira o acesso à pasta local do aplicativo para salvá-la.", "This setting applies for this session. Check write access to the app’s local folder to save it.", "设置已在本次会话生效。请检查应用本地文件夹的写入权限以保存设置。", "Настройка действует до выхода. Для сохранения проверьте права записи в локальную папку приложения." } },
            { UiLabel.NoQuota, new[] { "sem captura válida", "no valid reading", "暂无有效数据", "нет свежих данных" } },
            { UiLabel.Reset, new[] { "renova em {0}", "resets {0}", "重置时间 {0}", "сброс {0}" } },
            { UiLabel.Gesture, new[] { "Clique para alternar o painel. Arraste para mover.", "Click to toggle the panel. Drag to move.", "单击可展开或收起面板，拖动可移动。", "Щелчок открывает или закрывает панель. Перетащите маскота для перемещения." } },
            { UiLabel.Projects, new[] { "Claude · projetos locais", "Claude · local projects", "Claude · 本地项目", "Claude · локальные проекты" } },
            { UiLabel.Sessions, new[] { "Codex · sessões locais", "Codex · local sessions", "Codex · 本地会话", "Codex · локальные сеансы" } },
            { UiLabel.LastUse, new[] { "Último uso registrado em {0}", "Last usage recorded at {0}", "上次使用时间 {0}", "Последняя активность: {0}" } },
            { UiLabel.Hours, new[] { "5 horas", "5 hours", "5 小时", "5 часов" } },
            { UiLabel.Days, new[] { "7 dias", "7 days", "7 天", "7 дней" } },
            { UiLabel.Loading, new[] { "Lendo registros…", "Reading logs…", "正在读取记录…", "Чтение журналов…" } },
            { UiLabel.Fault, new[] { "Leitura parcial · confira o acesso", "Partial read · check access", "读取不完整，请检查权限", "Неполные данные · проверьте доступ" } },
            { UiLabel.Index, new[] { "Atualizando histórico…", "Updating history…", "正在更新历史记录…", "Обновление истории…" } },
            { UiLabel.ClaudeTokens, new[] { "{0} tokens nas últimas 5h", "{0} tokens in the last 5h", "近 5 小时：{0} 个词元", "Токены за 5 ч: {0}" } },
            { UiLabel.CodexTokens, new[] { "{0} tokens no último uso", "{0} tokens in the latest usage event", "上次使用：{0} 个词元", "Токены за последнее обращение: {0}" } },
            { UiLabel.Missing, new[] { "Sem pasta de sessões", "Session folder missing", "找不到会话文件夹", "Нет папки сеансов" } },
            { UiLabel.NoClaude, new[] { "Sem registros nas últimas 5h", "No records in the last 5h", "近 5 小时暂无记录", "Нет записей за 5 ч" } },
            { UiLabel.NoCodex, new[] { "Sem amostra recente", "No recent reading", "暂无近期记录", "Нет свежих данных" } },
            { UiLabel.Paused, new[] { "PAUSADO", "PAUSED", "已暂停", "ПАУЗА" } },
            { UiLabel.Local, new[] { "USO LOCAL", "LOCAL USAGE", "本地用量", "ЛОКАЛЬНО" } },
            { UiLabel.IdleState, new[] { "Em repouso", "Idle", "空闲", "В покое" } },
            { UiLabel.WorkingState, new[] { "Processando", "Processing", "处理中", "Обработка" } },
            { UiLabel.ReceivingState, new[] { "Recebendo", "Receiving", "接收中", "Приём" } },
            { UiLabel.WaitingState, new[] { "Aguardando você", "Waiting for you", "等待您回应", "Ждёт ответа" } },
            { UiLabel.Presentation, new[] { "Modo apresentação por monitor", "Presentation mode per monitor", "按显示器启用演示模式", "Режим презентации по мониторам" } },
            { UiLabel.QuotaUsed, new[] { "Cota usada", "Quota used", "已用配额", "Расход квоты" } },
        };

        readonly int index;
        internal readonly CultureInfo Culture;
        internal UiText(string code)
        {
            index = Math.Max(0, Array.IndexOf(Codes, code));
            Culture = CultureInfo.GetCultureInfo(Codes[index]);
        }
        internal string this[UiLabel key] { get { return Phrases[key][index]; } }
        internal string Format(UiLabel key, object value)
        {
            return string.Format(Culture, this[key], value);
        }
    }
}
