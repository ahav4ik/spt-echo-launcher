namespace SptLauncher;
public static partial class Loc
{
    static Loc()
    {
        static void Add(string key,string ru,string en,string de,string zh)
        {
            Tables["ru"][key]=ru;Tables["en"][key]=en;
            Tables["de"][key]=de;Tables["zh"][key]=zh;
        }
        Add("showTooltips","Подсказки при наведении","Show hover tooltips","Kurzhinweise beim Darüberfahren anzeigen","显示悬停提示");
        Add("performanceMode","Режим производительности","Performance mode","Leistungsmodus","性能模式");
        Add("performanceHeader","Верхняя панель в режиме производительности","Top bar in performance mode","Obere Leiste im Leistungsmodus","性能模式顶部栏");
        Add("performanceHeaderFill","Заливка верхней панели","Top bar background","Hintergrund der oberen Leiste","顶部栏背景");
        Add("performanceHeaderColor","Цвет верхней панели","Top bar color","Farbe der oberen Leiste","顶部栏颜色");
        Add("panelSoftness","Мягкость краёв","Edge softness","Weiche Kanten","边缘柔和度");
        Add("performanceHelp","Отключает анимации и движение фона. Обои, оформление и затемнение за диалогами сохраняются.","Turns off animations and wallpaper movement. The wallpaper and interface remain visible behind dialogs.","Deaktiviert Animationen und Hintergrundbewegung. Hintergrundbild und Oberfläche bleiben hinter Dialogen sichtbar.","关闭动画和壁纸移动。壁纸和界面仍显示在对话框后方。");
        Add("logoTitle","Логотип","Logo","Logo","标志");
        Add("logoSize","Размер логотипа","Logo size","Logogröße","标志大小");
        Add("logoCustom","Свой логотип","Custom logo","Eigenes Logo","自定义标志");
        Add("logoHidden","Скрыть","Hidden","Ausblenden","隐藏");
        Add("showEscape","Кнопка выхода рядом с профилем","Exit button next to profile","Beenden neben dem Profil anzeigen","在存档旁显示退出按钮");
        Add("exitHighlight","Подсветка при наведении","Hover highlight","Farbe bei Mauszeigerkontakt","悬停高亮");
        Add("exitGreen","Зелёная","Green","Grün","绿色");
        Add("exitTheme","В цвет темы","Match theme","Designfarbe","跟随主题");
        Add("exitBoth","Сохранить профили, остановить локальный сервер и выйти из Echo?","Save profiles, stop the local server and exit Echo?","Profile speichern, den lokalen Server stoppen und Echo beenden?","保存存档、停止本地服务器并退出 Echo？");
        Add("exitOnly","Полностью выйти из Echo?","Exit Echo completely?","Echo vollständig beenden?","完全退出 Echo？");
        Add("exitRemote","Выйти из Echo? Удалённый сервер продолжит работу.","Exit Echo? The remote server will keep running.","Echo beenden? Der entfernte Server läuft weiter.","退出 Echo？远程服务器将继续运行。");
        Add("wallOriginal","Оригинал","Original","Original","原版");
        Add("wallCity","Город","City","Stadt","城市");
        Add("wallMask","Маска","Mask","Maske","面具");
        Add("wallLoot","Трофеи","Loot","Beute","战利品");
        Add("soundsTab","Звуки","Sounds","Klänge","声音");
        Add("soundVolume","Громкость звуков","Sound volume","Lautstärke","音效音量");
        Add("soundEnabled","Звуки интерфейса","Interface sounds","Oberflächentöne","界面音效");
        Add("soundPack","Пакет звуков","Sound pack","Klangpaket","音效包");
        Add("soundTarkov","Тарков","Tarkov","Tarkov","塔科夫");
























































        Add("stopSignalFailed","Не удалось отправить серверу команду завершения. Проверь права доступа и повтори попытку.","Could not send the shutdown signal to the server. Check access permissions and retry.","Das Stoppsignal konnte nicht gesendet werden. Prüfe die Zugriffsrechte und versuche es erneut.","无法向服务器发送关闭信号。请检查访问权限并重试。");
        Add("depTitle","Проверка зависимостей","Dependency check","Abhängigkeiten prüfen","依赖检查");
        Add("depEssential","Для запуска нужны эти файлы. Восстанови их и повтори проверку.","Restore these required files and check again before starting.","Stelle die erforderlichen Dateien wieder her und prüfe erneut.","启动前请恢复以下必需文件并重新检查。");
        Add("depWarning","Некоторые функции могут не работать. Проверь компоненты и версии плагинов.","Some features may be unavailable. Check the components and plugin versions below.","Einige Funktionen könnten fehlen. Prüfe die Komponenten und Plugin-Versionen.","部分功能可能无法使用。请检查以下组件和插件版本。");
        Add("checkAgain","Проверить снова","Check again","Erneut prüfen","重新检查");
        Add("depContinue","Продолжить","Continue","Fortfahren","继续");
        Add("guardMissing","Без Echo.ExitGuard закрыть игру можно только из её меню.","Echo.ExitGuard is missing. Quit from the game menu instead.","Echo.ExitGuard fehlt. Beende das Spiel über das Spielmenü.","缺少 Echo.ExitGuard，请通过游戏菜单退出。");
        Add("cannotInspect","Не удалось проверить {0}","Could not inspect {0}","Prüfung fehlgeschlagen für {0}","无法检查 {0}");
        Add("layoutTab","Интерфейс","Layout","Layout","布局");
        Add("alignNav","Линии меню на уровне «Игра»","Align underlines with Game","Linien an „Spiel“ ausrichten","菜单下划线与游戏对齐");
        Add("launchPanel","Фон панели запуска","Launch panel background","Hintergrund der Startleiste","启动栏背景");
        Add("panelOpacity","Непрозрачность","Opacity","Deckkraft","不透明度");
        Add("glowScale","Размер свечения","Glow size","Leuchtgröße","光晕大小");
        Add("movePlay","Переместить «Играть»","Position Play button","Spielen-Taste bewegen","移动开始游戏按钮");
        Add("resetPlay","Кнопку вниз","Reset Play position","Taste zurücksetzen","恢复按钮位置");
        Add("arrangeScreen","Расположение на экране","Home layout","Startbildschirm","主界面布局");
        Add("moveBoth","Перетаскивай кнопку и карточки. Чтобы поменять карточки местами, перетащи одну на другую.","Drag Play or a card. Drop one card onto another to swap them.","Ziehe die Taste oder Karten. Lege eine Karte zum Tauschen auf eine andere.","拖动开始按钮或卡片。将一张卡片拖到另一张上可交换位置。");
        Add("dragPlay","Перетащи кнопку «Играть». Свечение перемещается вместе с ней.","Drag Play to reposition the button and its glow.","Ziehe die Spielen-Taste mit ihrem Leuchteffekt an die gewünschte Stelle.","拖动开始按钮，光晕将随之移动。");
        Add("moveCards","Расположение карточек","Position cards","Karten anordnen","调整卡片位置");
        Add("groupCards","Двигать вместе","Move together","Gemeinsam bewegen","整体移动");
        Add("dragHelp","Перетащи карточку мышью. Чтобы поменять их местами, отпусти одну над другой.","Drag a card to move it. Drop it on another card to swap them.","Ziehe eine Karte oder lege sie zum Tauschen auf eine andere.","拖动卡片以移动。拖放到另一张卡片上可交换位置。");
        Add("centerCards","Вернуть в центр","Center cards","Karten zentrieren","恢复居中");
        Add("pickCards","Сначала включи хотя бы одну карточку.","Enable at least one card first.","Aktiviere zuerst mindestens eine Karte.","请先启用至少一张卡片。");
        Add("themeCustom","Свой цвет","Custom color","Eigene Farbe","自定义颜色");
        Add("minimal","Минимализм","Minimal layout","Minimalistisches Layout","极简布局");
        Add("minimalBar","Показывать верхнюю панель","Show top bar","Obere Leiste anzeigen","显示顶部栏");
        Add("enableSic","SIC и страницы модов","SIC and mod pages","SIC und Mod-Seiten","SIC 和模组页面");
        Add("defaultLook","По умолчанию","Restore look","Standarddesign","恢复默认外观");
        Add("cardWidth","Ширина карточек","Card width","Kartenbreite","卡片宽度");
        Add("cardHeight","Высота карточек","Card height","Kartenhöhe","卡片高度");
        Add("wallLight","Яркость фона","Wallpaper brightness","Hintergrundhelligkeit","背景亮度");
        Add("profilesBtn","Профили","Profiles","Profile","存档");
        Add("Red","Красный","Red","Rot","红");
        Add("Green","Зелёный","Green","Grün","绿");
        Add("Blue","Синий","Blue","Blau","蓝");
        Add("apply","Применить","Apply","Übernehmen","应用");
        Add("artMissing","Не найдена папка artwork или её файлы.","Missing files in the artwork folder.","Dateien im Ordner artwork fehlen.","artwork 文件夹中缺少文件。");
        Add("sicTitle","SIC  ·  Центр информации о сервере","SIC  ·  Server Information Center","SIC  ·  Serverinformationen","SIC  ·  服务器信息中心");
        Add("openSic","Открыть SIC в браузере  ↗","Open SIC in browser  ↗","SIC im Browser öffnen  ↗","在浏览器中打开 SIC  ↗");
        Add("modPages","Страницы модов","Mod pages","Mod-Seiten","模组页面");
        Add("refreshPages","Обновить","Refresh","Aktualisieren","刷新");
        Add("pagesLoading","Запрашиваю страницы у сервера…","Loading pages from the server…","Seiten werden geladen…","正在从服务器加载页面…");
        Add("pagesError","Сервер не вернул список страниц. Проверь подключение и повтори попытку.","Could not load pages. Check the connection and retry.","Seiten konnten nicht geladen werden. Verbindung prüfen und erneut versuchen.","无法加载页面。请检查连接并重试。");
        Add("pagesEmpty","Моды на этом сервере не предоставляют страниц.","No mod pages on this server.","Keine Mod-Seiten auf diesem Server.","此服务器未提供模组页面。");
        Add("stopGame","Завершить","Exit game","Spiel beenden","退出游戏");
        Add("stopping","Завершение…","Exiting…","Beenden…","正在退出…");
        Add("checkingGame","Проверка…","Checking…","Prüfung…","正在检查…");
        Add("menuOnly","Сначала вернись в главное меню Таркова. Во время рейда, загрузки или перехода выход заблокирован.","Return to the Tarkov main menu first. Exit is blocked during raids, loading and transitions.","Kehre ins Hauptmenü zurück. Während Raids, Ladezeiten und Übergängen ist das Beenden gesperrt.","请先返回塔科夫主菜单。战局、加载或切换期间无法退出。");
        Add("noClient","Игра не подтвердила главное меню. Дождись загрузки и проверь плагин Echo.ExitGuard. Можно выйти из самой игры.","No response from the game. Wait for the main menu and check Echo.ExitGuard, or exit from inside the game.","Keine Antwort vom Spiel. Warte auf das Hauptmenü und prüfe Echo.ExitGuard oder beende das Spiel direkt.","游戏未响应。请等待主菜单并检查 Echo.ExitGuard，或在游戏内退出。");
        Add("noChannel","Для выхода через Echo нужен локальный сервер, запущенный этим лаунчером, и мод Save Confirmation. Выйди через меню игры.","Exiting through Echo requires a local server started by Echo with Save Confirmation. Use the in-game exit.","Echo benötigt einen selbst gestarteten lokalen Server mit Save Confirmation. Beende das Spiel über das Spielmenü.","通过 Echo 退出需要由 Echo 启动的本地服务器和 Save Confirmation 模组。请从游戏内退出。");
        Add("exitWait","Игра ещё работает. Проверь её окно. Повторный запуск заблокирован до полного выхода.","The game is still running. Check its window. Restart stays locked until it exits.","Das Spiel läuft noch. Prüfe das Spielfenster. Ein Neustart ist erst nach dem Beenden möglich.","游戏仍在运行。请检查游戏窗口，完全退出后才能重新启动。");
        Add("serverUnsafe","Сервер не подтвердил готовность. Проверь подключение и версию SptEcho.SaveConfirmation, затем переподключись.","The server did not confirm readiness. Check connectivity and the SptEcho.SaveConfirmation version, then reconnect.","Der Server ist nicht bereit. Prüfe Verbindung und SptEcho.SaveConfirmation-Version und verbinde dich erneut.","服务器未确认就绪。请检查连接和 SptEcho.SaveConfirmation 版本，然后重新连接。");
        Add("lostServer","Сервер перестал отвечать или завершился. Выход через Echo недоступен, пока сохранение не подтверждено.","Server stopped responding or exited. Echo cannot exit the game without a confirmed save.","Der Server antwortet nicht oder wurde beendet. Ohne bestätigte Speicherung kann Echo das Spiel nicht beenden.","服务器无响应或已退出。未确认保存前，Echo 无法关闭游戏。");
        Add("saveRetry","Сохранение после игры не подтверждено. Переподключись для повторной проверки.","Post-game save not confirmed. Reconnect to check again.","Speicherung nach dem Spiel nicht bestätigt. Zur erneuten Prüfung erneut verbinden.","未确认游戏结束后的保存。请重新连接以再次检查。");
    }
}
