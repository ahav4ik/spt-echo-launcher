using SemanticVersioning;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Servers;

namespace SptEcho.SaveConfirmation;

public sealed record Metadata : IModMetadata
{
    public string ModGuid {get;init;}="local.spt-echo.save-confirmation";
    public string Name {get;init;}="SPT ECHO Save Confirmation";
    public string Author {get;init;}="SPT ECHO";
    public SemanticVersioning.Version Version {get;init;}=new("1.2.0",false);
    public SemanticVersioning.Range SptVersion {get;init;}=new("~4.1.0",false);
    public List<string>? Contributors {get;init;}
    public List<string>? Incompatibilities {get;init;}
    public Dictionary<string,SemanticVersioning.Range>? ModDependencies {get;init;}
    public string? Url {get;init;}
    public bool HasPrepatcher {get;init;}
    public string License {get;init;}="MIT";
}

[Injectable(InjectionType.Singleton)]
public sealed class SaveConfirmation(SaveServer saves) : IOnUpdate
{
    private readonly string? _channel=Environment.GetEnvironmentVariable("SPT_ECHO_SAVE_CHANNEL");
    private int _saving;

    public async Task<bool> OnUpdateAsync(long secondsSinceLastRun,CancellationToken cancellationToken)
    {
        if(_channel is not {} channel || !Guid.TryParseExact(channel,"N",out _))return false;
        string directory=Path.GetFullPath(Path.Combine("user","EchoSaveConfirmation"));
        string request=Path.Combine(directory,channel+".request");
        string reply=Path.Combine(directory,channel+".reply");
        if(!File.Exists(request) || Interlocked.Exchange(ref _saving,1)!=0)return false;
        try
        {
            if(new FileInfo(request).Length is not (32 or 37))return false;
            string nonce=await File.ReadAllTextAsync(request,cancellationToken);
            bool probe=nonce.StartsWith("ping:",StringComparison.Ordinal);
            if(probe)nonce=nonce.Substring(5);
            if(!Guid.TryParseExact(nonce,"N",out _))return false;
            if(File.Exists(reply) && new FileInfo(reply).Length<=64)
            {
                string previous=await File.ReadAllTextAsync(reply,cancellationToken);
                if(previous=="ready:"+nonce || previous=="saved:"+nonce || previous=="failed:"+nonce)return false;
            }
            string verdict=probe?"ready:":"saved:";
            try {if(!probe)await saves.SaveAsync(cancellationToken);}
            catch(Exception ex) when(ex is not OperationCanceledException)
            {
                Console.Error.WriteLine("[SPT ECHO] Save confirmation failed: "+ex);
                verdict="failed:";
            }
            string temporary=reply+".tmp";
            try
            {
                await File.WriteAllTextAsync(temporary,verdict+nonce,cancellationToken);
                File.Move(temporary,reply,true);
            }
            finally{File.Delete(temporary);}
            return true;
        }
        catch(IOException ex)
        {
            Console.Error.WriteLine("[SPT ECHO] Save confirmation channel: "+ex.Message);
            return false;
        }
        finally{Volatile.Write(ref _saving,0);}
    }
}
