using System.Diagnostics;
using System.Text;
namespace SptLauncher.Services;

internal sealed class GameExit : IDisposable
{
    internal string Session {get;}=Guid.NewGuid().ToString("N");
    internal string Stem=>Path.Combine(Path.GetTempPath(),"spt-echo-"+Session);
    internal async Task Check(bool exit,Func<bool> current)
    {
        string request=Stem+".request",reply=Stem+".reply";
        var nonce=Guid.NewGuid().ToString("N");
        if(!current())throw new IOException(Loc.T("noClient"));
        try
        {
            var until=DateTime.UtcNow.AddSeconds(4).Ticks;
            var clock=Stopwatch.StartNew();
            SafeFile.Write(request,Encoding.ASCII.GetBytes($"{(exit?"exit":"test")}:{nonce}:{until}"));
            while(current()&&clock.ElapsedMilliseconds<4500)
            {
                if(File.Exists(reply)&&new FileInfo(reply).Length<96)
                {
                    var value=await File.ReadAllTextAsync(reply);
                    if(value==(exit?"closing:":"menu:")+nonce)return;
                    if(value=="busy:"+nonce)throw new IOException(Loc.T("menuOnly"));
                }
                await Task.Delay(90);
            }
            throw new IOException(Loc.T("noClient"));
        }
        finally{Dispose();}
    }
    public void Dispose()
    {
        foreach(var suffix in new[]{".request",".reply",".reply.tmp"})
            try{File.Delete(Stem+suffix);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
