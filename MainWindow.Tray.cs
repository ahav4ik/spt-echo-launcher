using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using SptLauncher.Services;

namespace SptLauncher;

/// <summary>
/// Иконка в трее. Крестик (если включено в настройках) прячет окно в трей, а не закрывает лаунчер:
/// сервер продолжает работать. По-настоящему лаунчер закрывается через «Выйти» в трее
/// или «Закрыть лаунчер» в меню аккаунта.
/// </summary>
public partial class MainWindow
{
    private TrayIcon? _tray;
    private NativeMenuItem? _trayOpen;
    private NativeMenuItem? _trayPlay;
    private NativeMenuItem? _trayExit;
    private bool _reallyClosing;

    private void SetupTray()
    {
        _trayOpen = new NativeMenuItem();
        _trayOpen.Click += (_, _) => ShowFromTray();

        _trayPlay = new NativeMenuItem();
        _trayPlay.Click += async (_, _) =>
        {
            ShowFromTray(); // чтобы было видно ошибки, если что-то пойдёт не так
            PlayUi(_gameRunning ? "stop" : _serverState == ServerState.Offline ? "reconnect" : "play");
            await PlayAsync();
        };

        _trayExit = new NativeMenuItem();
        _trayExit.Click += (_, _) => { PlayUi("exit"); ExitForReal(); };

        var menu = new NativeMenu();
        menu.Add(_trayOpen);
        menu.Add(_trayPlay);
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(_trayExit);

        using var iconStream = AssetLoader.Open(new Uri("avares://SPT.LiveLauncher/assets/icon.ico"));
        _tray = new TrayIcon
        {
            Icon = new WindowIcon(iconStream),
            ToolTipText = "SPT ECHO",
            Menu = menu,
            IsVisible = true,
        };
        _tray.Clicked += (_, _) => ShowFromTray();

        if (Application.Current is { } app)
            TrayIcon.SetIcons(app, new TrayIcons { _tray });

        UpdateTrayTexts();
    }

    private void UpdateTrayTexts()
    {
        if (_trayOpen is null || _trayPlay is null || _trayExit is null) return;
        _trayOpen.Header = Loc.T("trayOpen");
        _trayPlay.Header = Loc.T("trayPlay");
        _trayExit.Header = Loc.T("trayExit");
    }

    /// <summary>Закрыть лаунчер по-настоящему, мимо трея.</summary>
    private void ExitForReal()
    {
        if (_confirmingExit || _ending) return;
        _reallyClosing = true;
        Close();
    }

    private bool IsGameRunning() => _gameRunning || ModManager.GameRunning();
    private bool _approvedClose;
    private bool _confirmingExit;

    private int _shutdownNoticeEpoch;

    private void NotifyShutdown(string message, bool dismissible)
    {
        if (dismissible) PlayUi("warning");
        _ = RevealShutdownNotice(message, dismissible);
    }

    private async Task RevealShutdownNotice(string message,bool dismissible)
    {
        var epoch=++_shutdownNoticeEpoch;
        bool alreadyShown=ShutdownNotice.IsVisible && CanDraw;
        PositionWarnings();
        if(_gameRunning)ShutdownNotice.Margin=new Thickness((_settings.Minimal?0:RailBack.Bounds.Width)+28,28,28,28);
        ShutdownText.Text=message;
        ShutdownNotice.Opacity=alreadyShown?ShutdownNotice.Opacity:0;
        ShutdownNotice.IsVisible=true;
        if(!CanDraw)ShowFromTray();
        ShutdownBlocker.IsVisible=!dismissible;
        DismissShutdownNotice.IsVisible=dismissible;
        await Fade(ShutdownNotice,1,()=>epoch==_shutdownNoticeEpoch && ShutdownNotice.IsVisible,185);
        if(dismissible && epoch==_shutdownNoticeEpoch)DismissShutdownNotice.Focus();
    }

    private async void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        var userClose=e.CloseReason is WindowCloseReason.WindowClosing or WindowCloseReason.Undefined;
        if(userClose && !_approvedClose)
        {
            e.Cancel=true;
            if(_ending || _confirmingExit)return;
            bool escape = _escapeRequested;
            _escapeRequested = false;
            bool fullExit = _reallyClosing;
            _reallyClosing = false;
            if(IsGameRunning())
            {
                NotifyShutdown(Loc.T("exitGameRunning"),true);
                return;
            }
            if(!fullExit && _settings.CloseToTray)
            {
                ShutdownNotice.IsVisible=false;
                await FadeAwayAsync(true);
                return;
            }
            if(Locked || _isDismissing || _savingBackup)
            {
                NotifyShutdown(Loc.T("exitOperationInProgress"),true);
                return;
            }

            bool external = Local && !_server.StartedByUs && _serverState==ServerState.Online;
            if(escape || external)
            {
                _confirmingExit=true;
                try
                {
                    if(!IsVisible || WindowState==WindowState.Minimized)ShowFromTray();
                    ShutdownNotice.IsVisible=false;
                    string title=Loc.T(external?"externalExitTitle":"menuClose");
                    string body=Loc.T(external?"externalExitBody":_server.StartedByUs?"exitBoth":
                        !Local && _serverState==ServerState.Online?"exitRemote":"exitOnly");
                    if(!await Confirm(title,body,Loc.T("trayExit")))return;
                    if(Locked || IsGameRunning())
                    {
                        NotifyShutdown(Loc.T(IsGameRunning()?"exitGameRunning":"exitOperationInProgress"),true);
                        return;
                    }
                }
                finally{_confirmingExit=false;}
            }

            _ending=true;
            UpdatePlayButton();
            try
            {
                if(_server.StartedByUs)
                {
                    await RevealShutdownNotice(Loc.T("waitingForServerStop"),false);
                    await StopOwned();
                }
                if(IsVisible && AnimateWindow)
                {
                    await FadeStageAsync(0);
                    Stage.Opacity=0;
                }
                _approvedClose=true;
                Avalonia.Threading.Dispatcher.UIThread.Post(Close);
            }
            catch(Exception ex)
            {
                ShutdownNotice.IsVisible=false;
                ShutdownBlocker.IsVisible=false;
                NotifyShutdown(Loc.F("exitServerStopFailed",ex.Message),true);
            }
            finally
            {
                if(!_approvedClose){_ending=false;UpdatePlayButton();}
            }
            return;
        }
        if (_tray is not null)
        {
            _tray.IsVisible = false;
            _tray.Dispose();
            _tray = null;
        }
    }
}
