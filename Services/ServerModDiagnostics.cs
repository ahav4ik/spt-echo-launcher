using System.Text.Json;
using System.Text.RegularExpressions;

namespace SptLauncher.Services;

// Only report diagnostics emitted by this server run. Unrelated mod log lines
// do not determine server health. The save-channel probe remains authoritative.
internal sealed class ServerModDiagnostics
{
    private readonly List<string[]> _patterns=[];
    private readonly List<string> _lines=[];
    internal ServerModDiagnostics(string runtime)
    {
        var path=Path.Combine(runtime,"SPT_Data","database","locales","server");
        if(!Directory.Exists(path))return;
        try
        {
            foreach(var file in Directory.EnumerateFiles(path,"*.json"))
            {
                try
                {
                    using var json=JsonDocument.Parse(File.ReadAllBytes(file));
                    foreach(var key in new[]{"modloader-missing_dependency","modloader-outdated_dependency","modloader-no_mods_loaded"})
                    {
                        if(!json.RootElement.TryGetProperty(key,out var value) || value.GetString() is not {} template)continue;
                        var parts=Regex.Split(template,@"\{\{[^{}]+\}\}").Where(s=>!string.IsNullOrWhiteSpace(s)).ToArray();
                        if(parts.Sum(x=>x.Length)>8)_patterns.Add(parts);
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException){}
            }
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
    internal void Observe(string line)
    {
        foreach(var parts in _patterns)
        {
            int pos=0;
            foreach(string part in parts)
            {
                int at=line.IndexOf(part,pos,StringComparison.OrdinalIgnoreCase);
                if(at<0){pos=-1;break;}
                pos=at+part.Length;
            }
            if(pos<0)continue;
            lock(_lines)
            {
                if(_lines.Count<5 && !_lines.Contains(line))_lines.Add(line.Length>260?line[..260]+"…":line);
            }
            break;
        }
    }
    internal string Details()
    {
        lock(_lines)return _lines.Count==0?"":"\n\n"+string.Join("\n",_lines);
    }
}
