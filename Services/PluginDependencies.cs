using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace SptLauncher.Services;

// Read declarations only. Never load mod code into the launcher.
internal sealed class PluginDependencies
{
    internal readonly List<string> Critical = [];
    internal readonly List<string> Warnings = [];
    private readonly Dictionary<string,Version?> _plugins=new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Owner,string Id,string? Minimum)> _requires=[];
    internal static PluginDependencies Scan(string root)
    {
        var scan=new PluginDependencies();
        foreach(string relative in new[]{"EscapeFromTarkov.exe","BepInEx/core/BepInEx.dll","BepInEx/plugins/spt/spt-core.dll","BepInEx/plugins/spt/spt-singleplayer.dll"})
            if(!File.Exists(Path.Combine(root,relative)))scan.Critical.Add(relative);
        if(scan.Critical.Count>0)return scan;
        var options=new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=false,AttributesToSkip=FileAttributes.ReparsePoint};
        foreach(var path in Directory.EnumerateFiles(Path.Combine(root,"BepInEx","plugins"),"*.dll",options))
        {
            try{scan.ReadLibrary(path);}
            catch(Exception ex) when(ex is IOException or BadImageFormatException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
            {scan.Warnings.Add(Loc.F("cannotInspect",Path.GetFileName(path)));}
        }
        if(!scan._plugins.ContainsKey("local.spt-echo.exitguard"))scan.Warnings.Add(Loc.T("guardMissing"));
        foreach(var (owner,id,min) in scan._requires.Distinct())
        {
            if(scan._plugins.TryGetValue(id,out var actual) &&
               (min==null || Version.TryParse(min,out var needed) && actual>=needed))continue;
            scan.Warnings.Add(owner+"  →  "+id+(min==null?"":" ≥ "+min));
        }
        return scan;
    }

    private void ReadLibrary(string path)
    {
        using var stream=File.OpenRead(path);
        using var pe=new PEReader(stream);
        if(!pe.HasMetadata)return;
        var reader=pe.GetMetadataReader();
        var plugins=new Dictionary<EntityHandle,string>();
        var dependencies=new List<(EntityHandle Owner,string Id,string? Minimum)>();
        foreach(var handle in reader.CustomAttributes)
        {
            var attr=reader.GetCustomAttribute(handle);
            if(attr.Parent.Kind!=HandleKind.TypeDefinition || attr.Constructor.Kind!=HandleKind.MemberReference)continue;
            var member=reader.GetMemberReference((MemberReferenceHandle)attr.Constructor);
            if(member.Parent.Kind!=HandleKind.TypeReference)continue;
            var type=reader.GetTypeReference((TypeReferenceHandle)member.Parent);
            if(!reader.StringComparer.Equals(type.Namespace,"BepInEx"))continue;
            string kind=reader.GetString(type.Name);
            if(kind is not ("BepInPlugin" or "BepInDependency"))continue;
            var blob=reader.GetBlobReader(attr.Value);
            if(blob.ReadUInt16()!=1 || blob.ReadSerializedString() is not {} id)continue;
            if(kind=="BepInPlugin")
            {
                plugins[attr.Parent]=blob.ReadSerializedString()??id;
                Version.TryParse(blob.ReadSerializedString(),out var version);
                _plugins[id]=version;
                continue;
            }
            var sig=reader.GetBlobReader(member.Signature);
            sig.ReadSignatureHeader();
            int count=sig.ReadCompressedInteger();
            sig.ReadSignatureTypeCode(); // void
            sig.ReadSignatureTypeCode(); // dependency GUID
            string? min=null;
            if(count>1)
            {
                if(sig.ReadSignatureTypeCode()==SignatureTypeCode.String)min=blob.ReadSerializedString();
                else if((blob.ReadInt32()&1)==0)continue; // SoftDependency
            }
            dependencies.Add((attr.Parent,id,min));
        }
        foreach(var (handle,id,min) in dependencies)
            if(plugins.TryGetValue(handle,out var name))_requires.Add((name,id,min));
    }
}
