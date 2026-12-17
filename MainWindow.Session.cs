using Avalonia.Threading;
using SptLauncher.Services;
using System.Diagnostics;

namespace SptLauncher;
public partial class MainWindow
{
    private GameExit? _channel;
    private Process? _launched;
    private Task? _exitTask;
    private bool _checkingExit,_exitSent,_external,_retrySave;
    private bool CanRequestExit=>_gameRunning && !_checkingExit && !_exitSent && _launched!=null;
    private bool SessionActive()=>_gameRunning && _launched is {HasExited:false};

    private async Task<bool> CheckDependencies(string gamePath)
    {
        while(true)
        {
            var result=await Task.Run(()=>PluginDependencies.Scan(gamePath));
            bool critical=result.Critical.Count!=0;
            if(!critical && result.Warnings.Count==0)return true;
            PlayUi("warning");
            bool proceed=false;
            var details=string.Join("\n",critical?result.Critical:result.Warnings);
            bool retry=await ShowAcknowledgement(Loc.T("depTitle"),
                Loc.T(critical?"depEssential":"depWarning")+"\n\n"+details,
                ask:true,acceptText:Loc.T("checkAgain"),alternateText:Loc.T("depContinue"),
                alternate:critical?null:()=>proceed=true);
            if(!retry)return !critical && proceed;
        }
    }

    private async Task<bool> Healthy(SptApi api,bool probe=false)
    {
        try
        {
            bool local=Net.IsThisPc(api.Address);
            if(local)
            {
                if(_server.LostProcess)return false;
                ServerPorts.VerifyOwner(api.Address,_settings.ResolveServerExe());
            }
            if(!await api.PingAsync() || api!=_api)return false;
            if(probe && local && _server.StartedByUs)
            {
                if(!_server.HasChannel)return false;
                await _server.Signal(true);
            }
            var version=await api.GetVersionAsync();
            return api==_api && !string.IsNullOrWhiteSpace(version) && version==_serverVersion && (!local || !_server.LostProcess);
        }
        catch(Exception){return false;}
    }
    private async Task RequireReady(SptApi api,bool probe)
    {
        if(await Healthy(api,probe))return;
        OfflineState();
        throw new IOException(Loc.T("serverUnsafe")+(Local?_server.DependencyDetails:""));
    }
    private void WatchSessions()
    {
        var watcher=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
        int ticks=0;
        bool checking=false;
        watcher.Tick+=async (_,_)=>{
            if(checking||_ending||_starting||_editing||_refreshing)return;
            checking=true;
            try
            {
                if(!_busy)
                {
                    bool running=ModManager.GameRunning();
                    if(running!=_external)
                    {
                        _external=running;
                        if(running){CloseAccount();CloseProfileMenu();ServerButton.Flyout?.Hide();}
                        ModalLayer.IsEnabled=!running;
                        UpdatePlayButton();
                        if(!running && !ModalBackdrop.IsVisible && _ready)await RefreshSafeAsync();
                    }
                }
                if(_gameRunning && (++ticks%5==0 || _server.LostProcess) && _ready && _api is {} api && !await Healthy(api) && _gameRunning && _api==api)
                {
                    OfflineState();
                    SetStatus(Loc.T("lostServer"));
                }
            }
            finally{checking=false;}
        };
        watcher.Start();Closed+=(_,_)=>watcher.Stop();
    }
    private async Task FollowSession(Process launched,GameExit channel)
    {
        _launched=launched;_channel=channel;
        _gameRunning=true;
        UpdatePlayButton();
        try
        {
            try{await FollowGameAsync(launched);}
            catch(Exception) when(!launched.HasExited)
            {
                await launched.WaitForExitAsync();
                while(ModManager.GameRunning())await Task.Delay(500);
            }
            if(_exitTask!=null)await _exitTask;
            _launched=null;
            UpdatePlayButton();
            if(Local && (_server.HasChannel || _server.LostProcess))
            {
                _retrySave=true;
                try{await _server.Signal(false);_retrySave=false;}
                catch(Exception){OfflineState();NotifyShutdown(Loc.T("saveRetry"),true);return;}
            }
            if(_api==null||!await Healthy(_api,true)){OfflineState();NotifyShutdown(Loc.T("serverUnsafe"),true);return;}
            _gameRunning=false;
            _ready=true;
            await RefreshSafeAsync();
        }
        finally
        {
            _channel=null;_launched=null;_exitTask=null;
            _exitSent=_checkingExit=_gameRunning=false;
        }
    }
    private async Task RequestExit()
    {
        if(!CanRequestExit||_channel is not {} channel||!SessionActive())return;
        _checkingExit=true;
        UpdatePlayButton();
        try
        {
            if(!Local)throw new IOException(Loc.T("noChannel"));
            if(_server.LostProcess)throw new IOException(Loc.T("lostServer"));
            if(!_server.HasChannel)throw new IOException(Loc.T("noChannel"));
            await channel.Check(false,SessionActive);
            if(_api==null || !await Healthy(_api))throw new IOException(Loc.T("lostServer"));
            if(!SessionActive())return;
            await _server.Signal(false);
            if(!SessionActive())return;
            if(!_server.HasChannel||!await Healthy(_api))throw new IOException(Loc.T("lostServer"));
            await channel.Check(true,SessionActive);
            _exitSent=true;
            _=CheckExitTimeout(channel);
        }
        catch(Exception ex)
        {
            if(SessionActive())NotifyShutdown(ex.Message,true);
        }
        finally{_checkingExit=false;UpdatePlayButton();}
    }
    private async Task CheckExitTimeout(GameExit session)
    {
        await Task.Delay(TimeSpan.FromSeconds(25));
        if(_channel==session && _exitSent && SessionActive())NotifyShutdown(Loc.T("exitWait"),true);
    }
}
