using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SptLauncher.Services;

namespace SptLauncher;

public partial class MainWindow : Window
{
    private enum ServerState { Connecting, Online, Offline }

    private readonly Settings _settings = Settings.Load();
    private readonly ServerManager _server = new();
    private readonly ObservableCollection<MiniProfile> _profiles = [];
    private Dictionary<string, string> _editions = [];
    private SptApi? _api;
    private MiniProfile? _current;
    private string? _serverVersion;
    private string? _lastError;
    private ServerState _serverState = ServerState.Connecting;
    private bool _ready;
    private bool _busy;
    private bool _gameRunning;
    private bool _suppressSelection;
    private bool _ownershipMissing;

    /// <summary>Предупреждение для строки статуса: несовпадение версий важнее, потом — не нашли EFT в реестре.</summary>
    private string? StartupWarning() =>
        GameService.CheckVersionMismatch(_settings.ResolveGamePath(), _serverVersion)
        ?? (_ownershipMissing ? Loc.T("errNoLegal") : null);

    public MainWindow():this(false){}
    internal MainWindow(bool preview)
    {
        InitializeComponent();
        ApplyVisualPreferences();
        ApplyAnimationOptions();
        SetupSounds(!preview);
        SetupLive();

        LauncherVersionText.Text = typeof(MainWindow).Assembly.GetName().Version!.ToString(3);

        ProfileMenuList.ItemsSource = _profiles;
        ProfileMenuList.SelectionChanged += OnProfileMenuSelectionChanged;

        PlayButton.Click += async (_, _) =>
        {
            PlayUi(_gameRunning ? "stop" : _serverState == ServerState.Offline ? "reconnect" : "play");
            await PlayAsync();
        };
        RetryButton.Click += async (_, _) => await InitAsync();
        UsernameBox.KeyDown+=async (_,e)=>{
            if(e.Key==Avalonia.Input.Key.Enter && CreatePanel.IsVisible && !Locked)
            { e.Handled=true; PlayUi("create"); await CreateProfileAsync(); }
        };
        OpenGameFolderButton.Click += (_, _) => OpenPath(_settings.ResolveGamePath());
        OpenLogButton.Click += (_, _) => ShowJournal();

        CancelCreateButton.Click += (_, _) => Dismiss(ShowMain);
        ConfirmCreateButton.Click += async (_, _) => await CreateProfileAsync();
        SetupEditionPicker();

        // своя шапка окна
        TitleBar.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
        };
        TitleBar.DoubleTapped += (_, _) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        MinimizeButton.Click += async (_, _) => await FadeAwayAsync(false);
        CloseButton.Click += (_, _) => Close();

        // карточки в центре
        if (!preview)
        {
            ForgeCard.Click += (_, _) => LaunchUrl(Links.Forge);
            ForgeFeatured.Click += (_, _) => LaunchUrl(Links.Forge+"mods?featured=only");
            ForgePopular.Click += (_, _) => LaunchUrl(Links.Forge+"mods?order=endorsed");
            ForgeUpdated.Click += (_, _) => LaunchUrl(Links.Forge+"mods?order=updated");
            GithubCard.Click += (_, _) => LaunchUrl(Links.GitHub);
            GithubSource.Click += (_, _) => LaunchUrl(Links.GitHub);
            GithubReleases.Click += (_, _) => LaunchUrl(Links.GitHub+"/releases");
            GithubIssues.Click += (_, _) => LaunchUrl(Links.GitHub+"/issues");
        }

        OpenConfigButton.Click += (_, _) => OpenTextFile(Settings.FilePath);
        CancelSettingsButton.Click += (_, _) => { if(!EditingOverlay) Dismiss(LeaveSettings); };
        SaveSettingsButton.Click += async (_, _) => await SaveSettingsAsync();

        UpdateAccount();
        SetServerState(ServerState.Connecting);

        if(!preview)SetupTray();
        SetupServers();
        SetupMods();
        RailBack.SizeChanged+=(_,_)=>PositionWarnings();
        PositionWarnings();
        if(!preview)SingleInstance.Listen(() => Avalonia.Threading.Dispatcher.UIThread.Post(ShowFromTray));
        ApplyCardVisibility();
        if(preview)return;
        WatchSessions();
        _=ReloadModsAsync();
        var health = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
        bool checking=false;
        health.Tick+=async (_,_)=>{
            if(!IsVisible||WindowState==WindowState.Minimized||checking||Locked||!_ready||ModalBackdrop.IsVisible||_api is not {} api)return;
            checking=true;
            try{if(!await Healthy(api,true) && api==_api && !Locked && !ModalBackdrop.IsVisible){OfflineState();SetStatus(Loc.T("serverUnsafe"));}}
            finally{checking=false;}
        };
        void UpdateHealthTimer()
        {
            if(IsVisible && WindowState!=WindowState.Minimized)health.Start();
            else health.Stop();
        }
        PropertyChanged+=(_,e)=>{if(e.Property==IsVisibleProperty || e.Property==WindowStateProperty)UpdateHealthTimer();};
        Opened+=(_,_)=>UpdateHealthTimer();
        UpdateHealthTimer();
        Closed+=(_,_)=>{health.Stop();_api?.Dispose();};
        // Do not label a later click handler exception as a graphics startup failure.
        Opened += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(Program.MarkStartedOk, Avalonia.Threading.DispatcherPriority.Background);
        bool initialized=false;
        Opened += async (_, _) => { if(!initialized){initialized=true;await InitAsync();} };
        Closing += OnWindowClosing;
    }

    // ---------------------------------------------------------------- старт

    void OfflineState()
    {
        _ready=false; SetServerState(ServerState.Offline); UpdatePlayButton();DrawProfiles();
    }
    private async Task InitAsync()
    {
        if(_starting||_busy||_ending||_gameRunning||_external)return;
        _starting=true;
        try{await ConnectCore();}
        catch(Exception ex){OfflineState();ShowError(ex.Message);}
        finally
        {
            _starting=false;
            UpdatePlayButton();
            DrawProfiles();
            RevealConnectionContent();
            PromptPending();
        }
    }
    private sealed class StartupProgress(Action<string> report) : IProgress<string>
    {
        private Action<string>? _report=report;
        public void End()=>Interlocked.Exchange(ref _report,null);
        public void Report(string message)
        {
            if(Volatile.Read(ref _report)!=null)
                Avalonia.Threading.Dispatcher.UIThread.Post(()=>_report?.Invoke(message));
        }
    }

    private async Task ConnectCore()
    {
#if DEBUG
        // демо-режим для проверки интерфейса без сервера: SPTLL_DEMO=1 (только Debug-сборка)
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO") == "1") { LoadDemo(); return; }
#endif
        _ready = false;
        UpdatePlayButton();

        var gamePath = _settings.ResolveGamePath();
        GameVersionText.Text = GameService.GetGameVersion(gamePath) ?? Loc.T("gameNotFound");
        UpdateServerLabel();

        // не блокируем: официальный лаунчер SPT реестр не проверяет, покупку проверяет установщик SPT
        _ownershipMissing = !GameService.HasLegalCopy();

        SetServerState(ServerState.Connecting);
        ShowLoading(Loc.T("connectingTitle"));
        try
        {
            _api?.Dispose();
            _api=null;
            _api = new SptApi(_settings.CurrentAddress,_settings);

            var progress = new StartupProgress(line => { if(LoadingPanel.IsVisible)LoadingDetail.Text = line; });
            try
            {
            if (Net.IsThisPc(_settings.CurrentAddress))
                await _server.EnsureRunningAsync(_api, _settings.ResolveServerExe(), progress);
            else
                await ConnectRemoteAsync();

            }
            finally {progress.End();}
            LoadingTitle.Text = Loc.T("loadingProfiles");
            await RefreshAsync();
            await RequireReady(_api,true);
            if(_retrySave)
            {
                if(!Local||!_server.HasChannel)throw new IOException(Loc.T("saveRetry"));
                await _server.Signal(false);
                _retrySave=false;
            }

            if(AnimateEntry && LoadingPanel.IsVisible && IsVisible && WindowState!=WindowState.Minimized && Stage.Opacity>.05)
                await Fade(LoadingPanel,0,()=>LoadingPanel.IsVisible && IsVisible,155,()=>AnimateEntry);
            _ready = true;
            SetServerState(ServerState.Online);
            PlayUi("ready");
            if (_profiles.Count == 0) ShowCreatePanel();
            else ShowMain();
        }
        catch (Exception ex)
        {
            SetServerState(ServerState.Offline);
            if(_api?.PendingFingerprint is {} digest)
            {
                var addr=_api.Address;
                bool changed=_settings.TrustedServers.ContainsKey(addr);
                if(await Confirm(changed?R("Сертификат изменился","Certificate changed"):R("Проверка сервера","Verify server"),
                    addr+"\nSHA-256\n"+string.Join(" ",digest.Chunk(8).Select(x=>new string(x)))+"\n\n"+
                    R("Сверь отпечаток с владельцем сервера перед подключением.","Check this fingerprint with the host before connecting."),
                    R("Доверять","Trust"),changed?addr:null,true))
                {
                    _settings.TrustedServers[addr]=digest;
                    _settings.Save();
                    await ConnectCore();
                    return;
                }
            }
            var details=Local?_server.DependencyDetails:"";
            ShowError(ex.Message+(ex.Message.EndsWith(details,StringComparison.Ordinal)?"":details));
        }
    }

#if DEBUG
    private void LoadDemo()
    {
        _editions = new() { ["Standard"] = "Demo", ["Edge Of Darkness"] = "Demo" };
        _profiles.Clear();
        _profiles.Add(new MiniProfile { Username = "kent228", Nickname = "6767", Side = "Bear", CurrentLevel = 69,
            PrevLevelExp = 1000, CurrentExp = 1640, NextLevelExp = 2000, Edition = "Edge Of Darkness", ProfileId = "demo1" });
        _profiles.Add(new MiniProfile { Username = "test", Side = "unknown", Edition = "Standard", ProfileId = "demo2" });
        SptVersionText.Text = "4.1.6";
        GameVersionText.Text = "demo";
        UpdateServerLabel();
        _ready = true;
        SetServerState(ServerState.Online);
        SelectProfile(_profiles[0], save: false);
        ShowMain();

        // для проверки вёрстки: минимальный размер окна и открытые настройки
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO_SMALL") == "1") { Width = MinWidth; Height = MinHeight; }
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO_SETTINGS") == "1") ShowSettingsPanel();
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO_HOST") == "1") OnHosting(null, new RoutedEventArgs());
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO_ADDSERVER") == "1") OnAddServer(null, new RoutedEventArgs());
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO_AVATAR") is { Length: > 0 } avatarFile)
        {
            Avatars.Set(_profiles[0], avatarFile);
            AvatarsChanged();
            if (Environment.GetEnvironmentVariable("SPTLL_DEMO_MENU") == "1")
                Avalonia.Threading.DispatcherTimer.RunOnce(() => OpenAccount(), TimeSpan.FromSeconds(1));
        }
        if (Environment.GetEnvironmentVariable("SPTLL_DEMO_MODS") is { Length: > 0 } side)
        {
            _modsSide = side == "server" ? Services.ModSide.Server : Services.ModSide.Client;
            ShowModsPanel();
        }
    }
#endif

    private async Task RefreshAsync()
    {
        if (_api is null) return;

        _serverVersion = await _api.GetVersionAsync();
        SptVersionText.Text = _serverVersion ?? "—";
        _editions = await _api.GetEditionsAsync();

        ApplyProfiles(await _api.GetProfilesAsync());
        SetStatus(StartupWarning());
        UpdatePlayButton();
    }

    private void ApplyProfiles(List<MiniProfile> list,string? preferred=null)
    {
        if(list.Any(p=>p is null || string.IsNullOrEmpty(p.Username)))
            throw new InvalidDataException(R("Повреждён список профилей","Invalid profile list"));
        var startup=_settings.StartupProfiles.GetValueOrDefault(_settings.CurrentAddress);
        var pinned=preferred==null && _current==null ? list.FirstOrDefault(p=>p.ProfileId==startup) : null;
        var wanted=preferred ?? _current?.Username ?? pinned?.Username ??
            (_settings.LastProfiles.TryGetValue(_settings.CurrentAddress,out var last)?last:
                _settings.SelectedRemote is null?_settings.LastProfile:null);
        _suppressSelection=true;
        try
        {
            _profiles.Clear();
            foreach(var p in list)_profiles.Add(p);
        }
        finally { _suppressSelection=false; }
        var chosen=_profiles.FirstOrDefault(p=>p.Username==wanted) ?? _profiles.FirstOrDefault();
        _pendingEntry=chosen!=null && !CanEnter(chosen.ProfileId)?chosen:null;
        SelectProfile(_pendingEntry==null?chosen:null, preferred!=null && chosen?.Username==preferred);
    }

    private async Task RefreshSafeAsync()
    {
        if(_refreshing)return;
        if (!_ready) { await InitAsync(); return; }
        _refreshing=true; UpdatePlayButton();
        try
        {
            await RefreshAsync();
            SetServerState(ServerState.Online);
        }
        catch (Exception ex)
        {
            OfflineState();
            SetStatus(Loc.F("errRefresh", ex.Message));
        }
        finally{_refreshing=false;UpdatePlayButton();DrawProfiles();}
    }

    // ---------------------------------------------------------------- аккаунт / меню

    private void OnProfileMenuSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection || Locked || ModalBackdrop.IsVisible) return;
        if (ProfileMenuList.SelectedItem is MiniProfile p && p != _current)
        {
            CloseAccount();
            _suppressSelection=true;ProfileMenuList.SelectedItem=_current;_suppressSelection=false;
            ChooseProfile(p);
        }
    }

    private void SelectProfile(MiniProfile? profile, bool save, bool moveMarker=false)
    {
        if(profile!=null && !CanEnter(profile.ProfileId))return;
        _activeId=profile?.ProfileId;
        _current = profile;

        _suppressSelection = true;
        ProfileMenuList.SelectedItem = profile;
        _suppressSelection = false;

        if (save && profile is not null)
        {
            _settings.LastProfile = profile.Username;
            _settings.LastProfiles[_settings.CurrentAddress] = profile.Username;
            _settings.Save();
        }

        UpdateAccount(!moveMarker);
        if(moveMarker)UpdateProfileMarker(true);
        UpdatePlayButton();
    }

    private void UpdateAccount(bool redraw=true)
    {
        AccountAccess.IsVisible=_current!=null;
        AccountName.Text = _settings.Minimal?Loc.T("profilesBtn"):_current?.DisplayName ?? Loc.T("noProfile");
        AvatarText.Text = _current?.Initial ?? "?";

        // карточка профиля в центре
        ProfileCardInitial.Text = _current?.Initial ?? "?";
        ProfileCardSide.Text = _current?.SideLabel ?? "";
        ProfileCardName.Text = _current?.DisplayName ?? Loc.T("cardProfileEmpty");
        ProfileCardSub.Text = _current is null ? Loc.T("cardProfileTitle") : $"{_current.Subtitle}  ·  {_current.Edition}";
        var progress = _current?.HasCharacter == true ? _current.LevelProgress : 0;
        ProfileCardXpBar.Value = progress;
        ProfileCardXp.Text = _current?.HasCharacter == true ? Loc.F("cardProfileXp", (int)progress) : "";

        UpdateAvatar();
        if(redraw)DrawProfiles();
    }

    private void SetServerState(ServerState state)
    {
        _serverState = state;
        UpdateIndicator();
        (StatusDot.Fill, StatusLabel.Text) = state switch
        {
            ServerState.Online => (new SolidColorBrush(Color.Parse("#5FCB4A")), Loc.T("online")),
            ServerState.Connecting => (new SolidColorBrush(Color.Parse("#E0B23A")), Loc.T("connecting")),
            _ => (new SolidColorBrush(Color.Parse("#D2462F")), Loc.T("offline")),
        };
    }

    private void OnMenuCreate(object? sender, RoutedEventArgs e)
    {
        PlayUi("newProfile");
        CloseAccount();
        ShowCreatePanel();
    }

    private void OnMenuSettings(object? sender, RoutedEventArgs e)
    {
        PlayUi("settings");
        CloseAccount();
        ShowSettingsPanel();
    }

    private void OnMenuClose(object? sender, RoutedEventArgs e)
    {
        CloseAccount();
        ExitForReal();
    }

    // ---------------------------------------------------------------- игра

    private async Task PlayAsync()
    {
        if(AcknowledgeOverlay.IsVisible || _isDismissing)return;
        if(_gameRunning)
        {
            if(CanRequestExit && !ShutdownNotice.IsVisible){_exitTask=RequestExit();await _exitTask;}
            return;
        }
        if(Locked||ModalBackdrop.IsVisible||ShutdownNotice.IsVisible||_isDismissing)return;
        CloseProfileMenu();CloseAccount();ServerButton.Flyout?.Hide();
        if(_serverState==ServerState.Offline){await InitAsync();return;}
        if (!_ready || _api is null || IsGameRunning()) return;
        if (_current is not { } profile)
        {
            SetStatus(Loc.T("errNoProfileSelected"));
            return;
        }

        if(!CanEnter(profile.ProfileId))return;
        _busy = true;
        UpdatePlayButton();
        try
        {
            if (profile.Invalid)
                throw new InvalidOperationException(Loc.T("errProfileBroken"));

            var gamePath = _settings.ResolveGamePath();
            if(!await CheckDependencies(gamePath))return;
            var mismatch = GameService.CheckVersionMismatch(gamePath, _serverVersion);
            if (mismatch is not null) throw new InvalidOperationException(mismatch);

            await RequireReady(_api,false);
            if (!await _api.LoginAsync(profile.Username))
                throw new InvalidOperationException(Loc.T("errLoginFailed"));

            var fresh = await _api.GetProfileAsync(profile.Username);
            if(fresh==null || fresh.Invalid || fresh.ProfileId!=profile.ProfileId || fresh.Username!=profile.Username)
                throw new IOException(Loc.T("errProfileBroken"));
            var manifest=await _api.GetBundlesAsync();
            var runtime=_settings.Runtime;
            bool local=Local;
            await Task.Run(()=>{
                GameReadiness.CheckInstalledFiles(gamePath,runtime);
                GameReadiness.CheckBundles(gamePath,runtime,local,manifest);
            });
            if(local && _settings.AutoBackup && !await BackupBeforePlay(fresh))return;
            PlayText.Text=R("Запуск…","Starting…");
            await RequireReady(_api,true);
            if(IsGameRunning())return;

            _settings.LastProfile = profile.Username;
            _settings.LastProfiles[_settings.CurrentAddress] = profile.Username;
            if(!_settings.Save())throw new IOException(Settings.Warning);

            using var channel=new GameExit();
            using var launched=GameService.Launch(gamePath, fresh.ProfileId, _settings.CurrentAddress,channel.Session);
            SetStatus(null);
            await FollowSession(launched,channel);
        }
        catch (Exception ex)
        {
            if (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException) OfflineState();
            SetStatus(ex.Message);
            PlayUi("warning");
            await ShowAcknowledgement(Loc.T("errTitle"),ex.Message);
        }
        finally
        {
            _gameRunning = false;
            _busy = false;
            ReturnFromGame();
            UpdatePlayButton();DrawProfiles();
        }
    }

    private async Task<bool> BackupBeforePlay(MiniProfile profile)
    {
        var vault=Vault;
        while(true)
        {
            try
            {
                await Task.Run(()=>vault.Save(profile.ProfileId,profile.Username,"auto"));
                return true;
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or KeyNotFoundException or System.Text.Json.JsonException)
            {
                bool skip=false;
                bool retry=await ShowAcknowledgement(Loc.T("autoBackupFailed"),ex.Message,ask:true,
                    acceptText:Loc.T("retry"),alternateText:Loc.T("playWithoutBackup"),alternate:()=>skip=true);
                if(!retry)return skip;
            }
        }
    }

    // ---------------------------------------------------------------- создание профиля

    private void ShowCreatePanel()
    {
        if (!_ready || _gameRunning || _external) return;
        UsernameBox.Text = CreatePassword.Text = "";
        LoginHint.Text=R("Логин · 2–24 символа, латиница, цифры, дефис или подчёркивание","Login · 2–24 English letters, digits, hyphens or underscores");
        CreatePassword.Watermark=Loc.T("optionalPassword");
        CreateRemember.Content=R("Запомнить вход","Remember me");
        CreateDefault.Content=R("Открывать при запуске","Select on startup");
        CreateRemember.IsChecked=CreateDefault.IsChecked=false;
        CreateRemember.IsEnabled=false;
        CreateError.IsVisible = false;
        EditionBox.ItemsSource = _editions.Keys.ToList();
        EditionBox.SelectedItem = _editions.Keys.FirstOrDefault(k => k.Contains("Standard")) ?? _editions.Keys.FirstOrDefault();

        ShowModal(CreatePanel);
        UsernameBox.Focus();
    }

    private async Task CreateProfileAsync()
    {
        if (_api is null || !_ready || !CreatePanel.IsVisible || Locked || _isDismissing) return;
        if (IsGameRunning()){ShowCreateError(Loc.T("exitGameRunning"));return;}

        var username = UsernameBox.Text ?? "";
        var password=CreatePassword.Text??"";
        var remember=CreateRemember.IsChecked==true;
        var pin=CreateDefault.IsChecked==true;
        if(!ProfileAccess.ValidName(username)){ShowCreateError(LoginHint.Text!);return;}
        if(password!=""&&!ProfileAccess.ValidPassword(password)){ShowCreateError(PasswordHelp);return;}
        if(_access.Damaged){ShowCreateError(AccessDamaged);return;}

        if (EditionBox.SelectedItem is not string edition) { ShowCreateError(Loc.T("errPickEdition")); return; }
        _editing=true;
        CreatePanel.IsEnabled=false;
        UpdatePlayButton();
        try
        {
            ProfileLock? protection=null;
            if(password!=""){
                _access.Preflight();
                protection=await Task.Run(()=>ProfileLock.Create(password,remember));
            }
            var result=await _api.RegisterAsync(username,edition);
            var profiles=result.Profiles ?? await _api.GetProfilesAsync();
            if(result.Response && profiles.FirstOrDefault(p=>p.Username==username) is {} created)
            {
                if(protection!=null)
                {
                    try{_access.Set(created.ProfileId,protection);}
                    catch(Exception ex)
                    {
                        ShowCreateError(R("Профиль создан, но пароль не сохранён. Задай его через «Доступ и запуск». ","Created without password. Use Access and startup. ")+ex.Message);
                        ApplyProfiles(profiles,username);
                        return;
                    }
                    _activeId=created.ProfileId;
                }
                if(pin)_settings.StartupProfiles[_settings.CurrentAddress]=created.ProfileId;
            }
            if(!result.Response || !profiles.Any(p=>p.Username==username))
            {
                ApplyProfiles(profiles);
                ShowCreateError(!result.Response && profiles.Any(p=>p.Username==username)
                    ? Loc.T("errProfileExists") : Loc.T("errRegisterFailed"));
                return;
            }
            await CloseEditionsAsync();
            await DismissAsync(()=>{
                ApplyProfiles(profiles,username);
                ShowMain();
                SetStatus(StartupWarning());
            });
        }
        catch(Exception ex)
        {
            // If the connection dropped after PUT, first reconcile without repeating the mutation.
            await RefreshSafeAsync();
            var message=password==""?ex.Message:R("Проверь, создался ли профиль. Установка пароля не подтверждена. ","Check if the profile was created. Password setup was not confirmed. ")+ex.Message;
            if(!_ready)ShowError(message);
            else ShowCreateError(message);
        }
        finally
        {
            _editing=false;
            CreatePanel.IsEnabled=true;
            UpdatePlayButton();DrawProfiles();
        }
    }

    private void ShowCreateError(string text)
    {
        CreateError.Text = text;
        CreateError.IsVisible = true;
    }

    // ---------------------------------------------------------------- настройки

    private void ShowSettingsPanel()
    {
        if(Locked || _gameRunning || _isDismissing)return;
        LanguageBox.ItemsSource = Loc.Languages.Select(l => l.Name).ToList();
        LanguageBox.SelectedIndex = Math.Max(0, Array.FindIndex(Loc.Languages, l => l.Code == Loc.Language));
        StartupLabel.Text=R("Профиль при запуске","Startup profile");
        StartupBox.ItemsSource=new[]{R("Последний выбранный","Last selected")}.Concat(_profiles.Select(p=>p.Username+(_access.Get(p.ProfileId) is {} key&&!key.Remembered()?R("  ·  нужен пароль","  ·  password required"):""))).ToList();
        StartupBox.SelectedIndex=1+_profiles.ToList().FindIndex(p=>p.ProfileId==_settings.StartupProfiles.GetValueOrDefault(_settings.CurrentAddress));
        StartupBox.IsEnabled=_ready&&_profiles.Count>0;
        _buildingLook=true;
        FillThemeBox();
        ResetBsgHint();
        SettingsHint.IsVisible=false;
        HideLoadingLogoBox.IsChecked=_settings.HideLoadingLogo;
        CenterWarningsBox.IsChecked=_settings.CenterWarningsOnWallpaper;
        ReadInterfaceScale();
        ReadAnimationOptions(); BackupBox.IsChecked=_settings.AutoBackup;
        ShowTooltipsBox.IsChecked=_settings.ShowTooltips;
        StyleBox.IsChecked=_settings.UseBsg;BsgPathBox.Text=_settings.BsgFolder??"";
        ServerAddressBox.Text = _settings.ServerAddress;
        GamePathBox.Text = _settings.GamePath ?? "";
        MinimizeBox.IsChecked = _settings.MinimizeOnLaunch;
        CloseToTrayBox.IsChecked = _settings.CloseToTray;
        ShowForgeCardBox.IsChecked = _settings.ShowForgeCard;
        ShowProfileCardBox.IsChecked = _settings.ShowProfileCard;
        ShowGithubCardBox.IsChecked = _settings.ShowGithubCard;

        ReadSounds();
        BeginAppearance();
        ShowModal(SettingsPanel);
    }

    private static bool ValidFolder(string? value)=>string.IsNullOrWhiteSpace(value) ||
        (Path.IsPathFullyQualified(value.Trim()) && Directory.Exists(value.Trim()));

    private async Task SaveSettingsAsync()
    {
        if(Locked||EditingOverlay||!SettingsPanel.IsVisible||_isDismissing||!SaveSettingsButton.IsEnabled)return;
        ResetBsgHint();
        var language = Loc.Languages[Math.Max(0, LanguageBox.SelectedIndex)].Code;
        var address = Settings.NormalizeAddress(ServerAddressBox.Text);
        if (!Settings.GoodAddress(address)){SettingsHint.Text=R("Проверь адрес и порт","Check address and port");SettingsHint.IsVisible=true;return;}
        if(!ValidFolder(GamePathBox.Text) || !ValidFolder(BsgPathBox.Text))
        {SettingsHint.Text=R("Укажи существующую папку или оставь поле пустым","Select an existing folder or leave the field empty");SettingsHint.IsVisible=true;return;}
        if(!SaveLookOptions())return;
        _settings.PlayGlow=ChosenGlow;
        _settings.Wallpaper=_draftPath;
        SaveAnimationOptions(); _settings.AutoBackup=BackupBox.IsChecked==true; _settings.UseBsg=StyleBox.IsChecked==true; _settings.BsgFolder=BsgPathBox.Text?.Trim();
        var gamePath = string.IsNullOrWhiteSpace(GamePathBox.Text) ? null : GamePathBox.Text.Trim();

        var languageChanged = language != Loc.Language;
        var addressChanged = address != _settings.ServerAddress;
        var theme = AppTheme.Codes[Math.Max(0, ThemeBox.SelectedIndex)];

        _settings.Theme = theme;
        AppTheme.Apply(theme,_settings.Brightness,_settings.TintStrength,_settings.WallBrightness,_settings.CustomColor);

        if(StartupBox.IsEnabled && StartupBox.SelectedIndex>=0)
        {
            if(StartupBox.SelectedIndex==0)_settings.StartupProfiles.Remove(_settings.CurrentAddress);
            else if(StartupBox.SelectedIndex<=_profiles.Count)_settings.StartupProfiles[_settings.CurrentAddress]=_profiles[StartupBox.SelectedIndex-1].ProfileId;
        }
        _settings.Language = language;
        _settings.HideLoadingLogo=HideLoadingLogoBox.IsChecked==true;
        _settings.CenterWarningsOnWallpaper=CenterWarningsBox.IsChecked==true;
        _settings.InterfaceScalePercent=SelectedInterfaceScale;
        _settings.ServerAddress = address;
        bool moved=_settings.GamePath!=gamePath;
        _settings.GamePath = gamePath;
        _settings.MinimizeOnLaunch = MinimizeBox.IsChecked == true;
        _settings.CloseToTray = CloseToTrayBox.IsChecked == true;
        _settings.ShowForgeCard = ShowForgeCardBox.IsChecked == true;
        _settings.ShowProfileCard = ShowProfileCardBox.IsChecked == true;
        _settings.ShowGithubCard = ShowGithubCardBox.IsChecked == true;
        _settings.ShowTooltips=ShowTooltipsBox.IsChecked==true;
        bool soundsEnabledBefore = _settings.SoundsEnabled;
        int soundVolumeBefore = _settings.SoundVolume;
        CommitSounds();
        PlayUi("save");
        if(!_settings.Save())
        {
            _settings.SoundsEnabled = soundsEnabledBefore;
            _settings.SoundVolume = soundVolumeBefore;
            SettingsHint.Text = Settings.Warning;
            SettingsHint.IsVisible = true;
            return;
        }

        ApplyVisualPreferences();
        ApplyAnimationOptions();
        _isDismissing=true;
        ModalLayer.IsHitTestVisible=false;
        try
        {
            FreezeFrame(Shell,OldHome);
            // The live image editor releases its bitmaps on commit. Retain its
            // final frame until the dimmer and the dialog have faded together.
            FreezeFrame(SettingsPanel,OldSettings);
            if(OldSettings.Source!=null)SettingsPanel.Opacity=0;
            if(moved)_=ReloadModsAsync();
            if(languageChanged)
            {
                Loc.Apply(language);
                RefreshLocalizedTexts();
            }
            ApplyInterfaceScale();
            LoadLiveStyle();ApplyCardVisibility();DrawProfiles();
            RebuildServerChoices();UpdateServerLabel();PositionWarnings();
            await Task.WhenAll(Dissolve(OldHome),Fade(ModalLayer,0,()=>SettingsPanel.IsVisible,215));
            HideOverlays();
        }
        finally
        {
            ClearFrame(OldHome);
            ClearFrame(OldSettings);
            SettingsPanel.Opacity=1;
            _isDismissing=false;
            ModalLayer.Opacity=1;
            ModalLayer.IsHitTestVisible=true;
        }

        // адрес локального сервера важен, только если сейчас выбран локальный
        if ((addressChanged && _settings.SelectedRemote is null) || !_ready)
        {
            await InitAsync();
            return;
        }

        GameVersionText.Text = GameService.GetGameVersion(_settings.ResolveGamePath()) ?? Loc.T("gameNotFound");
        SetStatus(StartupWarning());
        ShowMain();
    }

    /// <summary>Карточки Forge и GitHub можно скрыть в настройках; оставшиеся растягиваются ровно.</summary>
    private void ApplyCardVisibility()
    {
        ForgeTile.IsVisible = _settings.ShowForgeCard;
        ProfileCard.IsVisible = _settings.ShowProfileCard;
        GithubTile.IsVisible = _settings.ShowGithubCard;

        var visible = new Control[] { ForgeTile, ProfileCard, GithubTile }.Where(c => c.IsVisible).ToList();
        ArrangeHome(visible.Count);
    }

    private void FillThemeBox()
    {
        ThemeBox.ItemsSource = AppTheme.Codes
            .Select(c => Loc.T("theme" + char.ToUpperInvariant(c[0]) + c[1..]))
            .ToList();
        ThemeBox.SelectedIndex = Math.Max(0, Array.IndexOf(AppTheme.Codes, AppTheme.Current));
    }

    private void PositionWarnings()
    {
        double inset=!_settings.Minimal && _settings.CenterWarningsOnWallpaper?RailBack.Bounds.Width:0;
        ShutdownNotice.Margin=new Avalonia.Thickness(inset+28,28,28,28);
        ErrorPanel.Margin=new Avalonia.Thickness(inset+24,24,24,24);
        ConfirmPanel.Margin=new Avalonia.Thickness(inset+30,38,30,38);
        AcknowledgementBox.Margin=new Avalonia.Thickness(inset+25,25,25,25);
    }

    private void LeaveSettings()
    {
        RestoreSoundOutput();
        CancelAppearance();
        if (_ready || string.IsNullOrEmpty(_lastError)) ShowMain();
        else ShowError(_lastError);
    }

    /// <summary>Тексты, которые ставятся из кода, после смены языка надо обновить руками.</summary>
    private void RefreshLocalizedTexts()
    {
        SetServerState(_serverState);
        UpdateAccount();
        UpdatePlayButton();
        UpdateTrayTexts();
        RebuildServerChoices();
        UpdateServerLabel();

        // перерисовать подписи профилей (Subtitle считается через Loc)
        _suppressSelection = true;
        ProfileMenuList.ItemsSource = null;
        ProfileMenuList.ItemsSource = _profiles;
        ProfileMenuList.SelectedItem = _current;
        _suppressSelection = false;
    }

    // ---------------------------------------------------------------- состояние экрана

    private void HideOverlays()
    {
        ResetAcknowledgement();
        ResetBsgHint();
        ResetEditionPopup();
        EditorLayer.IsVisible=false;EditorLayer.IsHitTestVisible=true;
        ClearFrame(OldPreview);ClearFrame(OldControls);
        ResetCardEditor();CardHost.Opacity=1;
        ResetCropEditor();
        ColorLayer.IsVisible=SicPanel.IsVisible=false;ColorLayer.Opacity=1;
        CreatePassword.Text="";
        _modalEpoch++;ModalLayer.Opacity=1;ModalLayer.IsHitTestVisible=true;
        LoadingPanel.IsVisible = ErrorPanel.IsVisible =
            CreatePanel.IsVisible = SettingsPanel.IsVisible = AddServerPanel.IsVisible =
            HostPanel.IsVisible = ModsPanel.IsVisible = BackupsPanel.IsVisible = JournalPanel.IsVisible = AccessPanel.IsVisible = ConfirmPanel.IsVisible = ModalBackdrop.IsVisible = false;
    }

    /// <summary>Модальное окно поверх всего лаунчера, под ним затемнённый главный экран.</summary>
    private void ShowModal(Control panel)
    {
        CloseProfileMenu();CloseAccount();
        CenterWallpaper();
        HideOverlays();
        HomePanel.IsVisible = _ready;
        ModalBackdrop.IsVisible = true;
        panel.IsVisible = true;
        Reveal(ModalBackdrop,0);
        Reveal(panel,10);
        UpdatePlayButton();
    }

    private void ShowLoading(string title)
    {
        HideOverlays();
        PrepareConnectionContent();
        LoadingTitle.Text = title;
        LoadingDetail.Text = "";
        HomePanel.IsVisible=false;
        LoadingPanel.IsVisible = true;
    }

    private void ShowError(string text)
    {
        PlayUi("warning");
        _lastError = text;
        ErrorText.Text = text;
        ShowModal(ErrorPanel);

        // копия ошибки в файл — чтобы человек мог просто скопировать её в комментарий
        try
        {
            File.WriteAllText(Settings.ErrorLogPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  SPT Live Launcher {LauncherVersionText.Text}\n\n{text}\n");
        }
        catch { /* нет прав на запись — не страшно */ }
        UpdatePlayButton();
    }

    private void ShowMain()
    {
        HideOverlays();
        HomePanel.IsVisible = true;
        UpdatePlayButton();
    }

    private void SetStatus(string? text)
    {
        text ??= Settings.Warning;
        StatusText.Text = text;
        StatusText.IsVisible = !string.IsNullOrEmpty(text);
    }

    private void UpdatePlayButton()
    {
        bool offline=_serverState==ServerState.Offline;
        var label=_external?Loc.T("inGame"):_gameRunning ? Loc.T(_checkingExit?"checkingGame":_exitSent||_launched==null?"stopping":"stopGame") : _busy ? R("Вход…","Signing in…") :
                offline ? R("Подключиться","Reconnect") : Loc.T("play");
        PlayText.Text=label;
        PlayText.FontSize=label.Length>10?24:34;
        PlayButton.IsEnabled=CanRequestExit || (!Locked && (offline || (_ready && _current is {Invalid:false})));
        if(_trayPlay!=null){_trayPlay.Header=label;_trayPlay.IsEnabled=PlayButton.IsEnabled&&!ModalBackdrop.IsVisible;}
        bool interactive=!Locked && !ModalBackdrop.IsVisible;
        Rail.IsEnabled=TopNav.IsEnabled=CardHost.IsEnabled=AccountSheet.IsEnabled=interactive;
        NavSic.IsEnabled=AccountSic.IsEnabled=_ready;
        AccountBackup.IsEnabled=Local;
        if(_trayExit!=null)_trayExit.IsEnabled=!_ending;
        Shell.IsHitTestVisible=!ModalBackdrop.IsVisible;
        Shell.IsEnabled=!ModalBackdrop.IsVisible;
        SideAdd.IsEnabled=AccountCreate.IsEnabled=_ready;
        BackupNav.IsEnabled=Local;
        EscapeButton.IsEnabled=AccountButton.IsEnabled=ServerButton.IsEnabled=interactive;
        OpenModsButton.IsEnabled=interactive;
        PlayHalo.IsVisible=CanRequestExit || !offline && _ready && _current is {Invalid:false};
        // Dialogs already dim the entire scene. Editing blocks clicks, not the plate's brightness.
        bool available=offline || (_ready && _current is {Invalid:false});
        PlaySurface.Opacity=CanRequestExit || available && !_busy && !_starting && !_ending ? 1 : .45;
        if(!interactive) ClearHover();
        if(_external||_gameRunning)
        {
            AccountOverlay.IsHitTestVisible=ProfileOverlay.IsHitTestVisible=false;
            AccountOverlay.IsVisible=ProfileOverlay.IsVisible=false;
        }
    }

    private static Bitmap? TryLoadImage(params string[] names)
    {
        foreach (var name in names)
        {
            var path = Path.Combine(Settings.BaseDir, name);
            if (!File.Exists(path)) continue;
            try { return new Bitmap(path); }
            catch { /* битая картинка — пробуем следующую */ }
        }
        return null;
    }

    /// <summary>
    /// Текстовые файлы (.json, .log) открываем Блокнотом явно: у многих на .json
    /// висит какая-нибудь хуйня вроде Windows Media Player.
    /// </summary>
    private void OpenTextFile(string path)
    {
        if (!File.Exists(path))
        {
            SetStatus(Loc.F("fileMissing", Path.GetFileName(path)));
            return;
        }

        try
        {
            if (OperatingSystem.IsWindows())
                Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { path }, UseShellExecute = false })?.Dispose();
            else
                OpenPath(path);
        }
        catch
        {
            OpenPath(path);
        }
    }

    private void OpenUrl(string url)
    {
        PlayUi("link");
        LaunchUrl(url);
    }

    private static void LaunchUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
        catch { /* нет браузера по умолчанию — ну и ладно */ }
    }

    private static void OpenPath(string path)
    {
        try
        {
            if (File.Exists(path) || Directory.Exists(path))
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
        }
        catch
        {
            // нечем открыть — ну и хуй с ним
        }
    }
}

