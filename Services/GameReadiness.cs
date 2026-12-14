using System.IO.Hashing;
using System.Security.Cryptography;
using SharpHDiffPatch.Core;

namespace SptLauncher.Services;

public sealed record BundleManifestItem(string FileName,string ModPath,uint Crc,long Size,long ModifiedUtcTicks);

public static class GameReadiness
{
    public static void CheckInstalledFiles(string gamePath,string runtime)
    {
        if(!File.Exists(Path.Combine(gamePath,"EscapeFromTarkov.exe")))
            throw new FileNotFoundException(Loc.F("errGameExe","EscapeFromTarkov.exe"));

        string patches=Path.Combine(runtime,"SPT_Data","Launcher","Patches");
        if(!Directory.Exists(patches))return;
        foreach(string category in Directory.EnumerateDirectories(patches))
        foreach(string delta in Directory.EnumerateFiles(category,"*.delta",SearchOption.AllDirectories))
        {
            var path=Path.GetRelativePath(category,delta);
            string target=Under(gamePath,Path.ChangeExtension(path,null));
            string original=target+".spt-bak";
            if(!File.Exists(target) || !File.Exists(original))
                throw new InvalidDataException(Loc.F("stockPatchNeeded",path));
            string temp=Path.Combine(Path.GetTempPath(),"spt-echo-"+Guid.NewGuid().ToString("N"));
            try
            {
                var patch=new HDiffPatch();
                patch.Initialize(delta);
                patch.Patch(original,temp,useBufferedPatch:false);
                if(!SameFileContent(temp,target))throw new InvalidDataException(Loc.F("stockPatchNeeded",path));
            }
            catch(Exception ex) when(ex is IOException or InvalidDataException or ArgumentException or NotSupportedException or InvalidOperationException)
            {
                throw new InvalidDataException(Loc.F("stockPatchNeeded",path),ex);
            }
            finally{ if(File.Exists(temp))File.Delete(temp); }
        }
    }

    private static bool SameFileContent(string first,string second)
    {
        using var a=File.OpenRead(first);
        using var b=File.OpenRead(second);
        return a.Length==b.Length && SHA256.HashData(a).AsSpan().SequenceEqual(SHA256.HashData(b));
    }

    public static void CheckBundles(string gamePath,string runtime,bool local,IReadOnlyList<BundleManifestItem> bundles)
    {
        var cache=Path.Combine(gamePath,"SPT_Runtime","user","cache","bundles");
        var missing=new List<string>(4);
        var totalMissing=0;
        foreach(var bundle in bundles)
        {
            if(string.IsNullOrWhiteSpace(bundle.FileName) || bundle.Size<=0)
                throw new InvalidDataException(Loc.T("invalidBundleList"));
            var cached=Under(cache,Path.Combine(bundle.Crc.ToString("X8"),bundle.FileName));
            if(HasBundle(cached,bundle,trustTimestamp:false))continue;
            if(local)
            {
                string mod=Under(runtime,Path.Combine(bundle.ModPath??string.Empty,"bundles",bundle.FileName));
                if(HasBundle(mod,bundle,trustTimestamp:true))continue;
            }
            totalMissing++;
            if(missing.Count<4)missing.Add(bundle.FileName);
        }
        if(totalMissing>0)throw new InvalidDataException(Loc.F("stockBundlesNeeded",totalMissing,string.Join(", ",missing)));
    }

    private static bool HasBundle(string path,BundleManifestItem bundle,bool trustTimestamp)
    {
        var file=new FileInfo(path);
        if(!file.Exists || file.Length!=bundle.Size)return false;
        if(trustTimestamp && file.LastWriteTimeUtc.Ticks==bundle.ModifiedUtcTicks)return true;
        using var stream=file.OpenRead();
        var checksum=new Crc32();
        checksum.Append(stream);
        return checksum.GetCurrentHashAsUInt32()==bundle.Crc;
    }

    private static string Under(string root,string relative)
    {
        if(Path.IsPathRooted(relative))throw new InvalidDataException(Loc.T("invalidBundleList"));
        string parent=Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))+Path.DirectorySeparatorChar;
        string path=Path.GetFullPath(Path.Combine(parent,relative));
        if(!path.StartsWith(parent,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Loc.T("invalidBundleList"));
        return path;
    }
}
