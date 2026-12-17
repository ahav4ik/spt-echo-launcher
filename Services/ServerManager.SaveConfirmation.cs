using System.Diagnostics;
using System.Text;

namespace SptLauncher.Services;

public sealed partial class ServerManager
{
    private string? _saveRequest;
    private string? _saveReply;
    public bool SaveConfirmed {get;private set;}

    private void PrepareSaveChannel(ProcessStartInfo start)
    {
        SaveConfirmed=false;
        string runtime=start.WorkingDirectory;
        if(!File.Exists(Path.Combine(runtime,"user","mods","SptEcho.SaveConfirmation","SptEcho.SaveConfirmation.dll")))return;
        string channel=Guid.NewGuid().ToString("N");
        string folder=Path.Combine(runtime,"user","EchoSaveConfirmation");
        Directory.CreateDirectory(folder);
        _saveRequest=Path.Combine(folder,channel+".request");
        _saveReply=Path.Combine(folder,channel+".reply");
        start.Environment["SPT_ECHO_SAVE_CHANNEL"]=channel;
    }

    public bool HasChannel=>_saveRequest!=null && StartedByUs;
    public bool LostProcess=>_process is {HasExited:true};
    private readonly SemaphoreSlim _requests=new(1,1);
    public async Task Signal(bool probe)
    {
        await _requests.WaitAsync();
        try
        {
            if(!HasChannel)throw new IOException(Loc.T("noChannel"));
            await ConfirmServerSave(probe);
        }
        finally{_requests.Release();}
    }
    private async Task ConfirmServerSave(bool probe=false)
    {
        SaveConfirmed=false;
        if(_saveRequest is not {} request || _saveReply is not {} reply)return;
        string nonce=Guid.NewGuid().ToString("N");
        ClearSaveFiles();
        SafeFile.Write(request,Encoding.ASCII.GetBytes((probe?"ping:":"")+nonce));
        try
        {
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(probe?9:20));
            while(!timeout.IsCancellationRequested)
            {
                if(_process?.HasExited!=false)throw new IOException(Loc.T("saveNotConfirmed"));
                if(File.Exists(reply))
                {
                    if(new FileInfo(reply).Length>64)throw new IOException(Loc.T("saveNotConfirmed"));
                    string message=await File.ReadAllTextAsync(reply,timeout.Token);
                    if(probe && message=="ready:"+nonce)return;
                    if(!probe && message=="saved:"+nonce)
                    {
                        SaveConfirmed=true;
                        WriteLog("[SPT ECHO] SPT SaveAsync completed; write confirmed by server.");
                        return;
                    }
                    if(message=="failed:"+nonce)throw new IOException(Loc.T("saveNotConfirmed"));
                }
                await Task.Delay(150,timeout.Token);
            }
            throw new IOException(Loc.T("saveNotConfirmed"));
        }
        catch(OperationCanceledException ex){throw new IOException(Loc.T("saveNotConfirmed"),ex);}
        finally{ClearSaveFiles();}
    }

    private void ClearSaveFiles()
    {
        foreach(string? path in new[]{_saveRequest,_saveReply})
        {
            if(path==null)continue;
            try{File.Delete(path);}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
        }
    }

    private void EndSaveChannel()
    {
        ClearSaveFiles();
        _saveRequest=_saveReply=null;
    }
}
