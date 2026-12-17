using System.Text.Json;
using SptLauncher.Services;

namespace SptLauncher;

/// <summary>Настройки лаунчера, лежат рядом с exe в SptLiveLauncher.Plus.json.</summary>
public sealed class Settings
{
    /// <summary>Адрес сервера вместе с портом, как у официального лаунчера.</summary>
    public string ServerAddress { get; set; } = "127.0.0.1:6969";

    /// <summary>Путь к серверу (абсолютный или относительно папки лаунчера).</summary>
    public string ServerExe { get; set; } = "SPT.Server.exe";

    /// <summary>Папка игры. Пусто = родительская папка лаунчера (как у официального).</summary>
    public string? GamePath { get; set; }

    /// <summary>Гасить сервер при закрытии лаунчера, если его поднял именно лаунчер.</summary>

    public bool SoundsEnabled { get; set; } = true;
    public int SoundVolume { get; set; } = 48;

    public bool MinimizeOnLaunch { get; set; } = true;

    /// <summary>Крестик прячет лаунчер в трей вместо закрытия (сервер продолжает работать).</summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>Показывать карточки SPT Forge и GitHub на главном экране.</summary>
    /// <summary>Чужие серверы (Fika и т.п.). Локальный сервер — это ServerAddress, в список не входит.</summary>
    public List<ServerEntry> Servers { get; set; } = [];

    /// <summary>Адрес выбранного чужого сервера; пусто — локальный.</summary>
    public string? SelectedServer { get; set; }

    /// <summary>Последний профиль на каждом сервере (ключ — адрес).</summary>
    public Dictionary<string,string> StartupProfiles {get;set;}=[];
    public Dictionary<string, string> LastProfiles { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public ServerEntry? SelectedRemote =>
        SelectedServer is { } a ? Servers.FirstOrDefault(s => s.Address == a) : null;

    /// <summary>Куда сейчас подключаемся: выбранный чужой сервер или локальный.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string CurrentAddress => SelectedRemote?.Address ?? ServerAddress;

    public bool ShowForgeCard { get; set; } = false;
    public bool ShowProfileCard { get; set; } = false;
    public bool ShowGithubCard { get; set; } = false;

    public string? LastProfile { get; set; }

    /// <summary>First launch uses English. Echo saves later language choices here.</summary>
    public string? Language { get; set; } = "en";
    public bool HideLoadingLogo { get; set; } = true;
    public bool CenterWarningsOnWallpaper { get; set; } = true;
    public int InterfaceScalePercent { get; set; } = 100;

    /// <summary>Цветовая тема: "teal" / "classic" / "midnight".</summary>
    public string Theme { get; set; } = "teal";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string BaseDir => AppContext.BaseDirectory;
    public static string FilePath => Path.Combine(BaseDir, "SptLiveLauncher.Plus.json");
    public static string ServerLogPath => Path.Combine(BaseDir, "SptLiveLauncher.Plus-server.log");
    public static string ErrorLogPath => Path.Combine(BaseDir, "SptLiveLauncher.Plus-error.log");

    public string ResolveGamePath() =>
        !string.IsNullOrWhiteSpace(GamePath)
            ? GamePath
            : Directory.GetParent(BaseDir.TrimEnd(Path.DirectorySeparatorChar))!.FullName;

    public string ResolveServerExe()
    {
        if (Path.IsPathRooted(ServerExe)) return ServerExe;
        var local = Path.Combine(BaseDir, ServerExe);
        if (File.Exists(local)) return local;
        // запасные варианты: <игра>/SPT_Runtime/ или <игра>/SPT/
        foreach (var folder in new[] { "SPT_Runtime", "SPT" })
        {
            var inGame = Path.Combine(ResolveGamePath(), folder, ServerExe);
            if (File.Exists(inGame)) return inGame;
        }
        return local;
    }

    public const string DefaultAddress = "127.0.0.1:6969";

    /// <summary>
    /// Приводит адрес к виду «хост:порт»: убирает https:// и слэши, без порта добавляет 6969.
    /// Иначе «127.0.0.1» превращается в https://127.0.0.1 (порт 443), и сервер не находится.
    /// </summary>
    public static string NormalizeAddress(string? address)
    {
        var a = (address ?? "").Trim();
        foreach (var scheme in new[] { "https://", "http://" })
            if (a.StartsWith(scheme, StringComparison.OrdinalIgnoreCase)) a = a[scheme.Length..];
        a = a.TrimEnd('/');
        if (a.Length == 0) return DefaultAddress;

        var hasPort = a.StartsWith('[')
            ? a.Contains("]:")                       // IPv6 в скобках: [::1]:6969
            : a.Count(c => c == ':') == 1;           // host:port
        return hasPort ? a : a + ":6969";
    }

    public string PlayGlow { get; set; } = "off";
    public string PlayStyle { get; set; } = "live";
    public string? PlayArt { get; set; }
    public string LogoStyle { get; set; } = "spt";
    public string? LogoPath { get; set; }
    public int Brightness { get; set; } = 100;
    public bool Minimal {get;set;}
    public int GlowScale {get;set;}=100;
    public CardPoint? PlayPosition {get;set;}
    public bool AlignNav {get;set;}=true;
    public bool ShowLaunchPanel {get;set;}=true;
    public int LaunchOpacity {get;set;}=75;
    public int LaunchSoftness {get;set;}
    public bool MinimalBar {get;set;}
    public bool ShowExitButton {get;set;} = true;
    public string ExitHighlight {get;set;} = "green";
    public string ExitColor {get;set;} = "#6EE7A0";
    public bool ShowSic {get;set;}=true;
    public sealed record CardPoint(double X,double Y);
    public CardPoint?[] Positions {get;set;}=new CardPoint?[3];
    public int CardWidth {get;set;}=344;
    public int CardHeight {get;set;}=320;
    public int WallBrightness {get;set;}=100;
    public string CustomColor {get;set;}="#AF8DFF";
    public string GlowColor {get;set;}="#FF9752";
    public static string? ArtPath(string? path) => path is "artwork/wallpaper.png" or "artwork/wordmark.png" or "artwork/usec.jpg" or "artwork/mask.jpeg" or "artwork/loot.webp" ? Path.Combine(BaseDir,path) : path;
    public static string Hex(string? value,string fallback) =>
        value is {Length:7} && value[0]=='#' && value.Skip(1).All(Uri.IsHexDigit) ? value.ToUpperInvariant() : fallback;
    public int TintStrength { get; set; }
    public double Zoom {get;set;}=1;
    public double CropX {get;set;}
    public double CropY {get;set;}
    public int WallBlur { get; set; }
    public int LogoSize { get; set; } = 100;
    public string? Wallpaper { get; set; }
    public bool UseBsg {get;set;}=true;
    public bool Animations {get;set;}=true;
    public bool PerformanceMode {get;set;}
    public bool ShowPerformanceHeader {get;set;}=true;
    public string PerformanceHeaderStyle {get;set;}="theme";
    public string PerformanceHeaderColor {get;set;}="#241F1A";
    public bool ShowTooltips {get;set;}=true;
    public bool WindowAnimations {get;set;}=true;
    public bool EntryAnimations {get;set;}=true;
    public bool InterfaceAnimations {get;set;}=true;
    public bool ProfileAnimations {get;set;}=true;
    public bool Motion {get;set;}=true;
    public bool AutoBackup {get;set;}=true;
    public string? BsgFolder {get;set;}
    public Dictionary<string,string> TrustedServers {get;set;}=new();
    public static string? Warning {get;private set;}
    static bool _cannotSave;
    [System.Text.Json.Serialization.JsonIgnore]
    public string Runtime => Path.GetDirectoryName(ResolveServerExe())!;
    public static bool GoodAddress(string a) =>
        Uri.TryCreate("https://"+a,UriKind.Absolute,out var u) && u.UserInfo.Length==0 &&
        u.AbsolutePath=="/" && u.Fragment.Length==0 && u.Query.Length==0 && u.Port>0 &&
        !a.Any(c=>char.IsWhiteSpace(c) || "'\"\\/@?#".Contains(c)) && !a.EndsWith(':');

    public static Settings Load()
    {
        string legacy=Path.Combine(BaseDir,"SptLiveLauncher.json");
        var file=File.Exists(FilePath) ? FilePath :
            File.Exists(legacy) ? legacy : Path.Combine(BaseDir,"Echo.defaults.json");
        if (File.Exists(file))
        {
            try
            {
                var data=File.ReadAllBytes(file);
                var model=JsonSerializer.Deserialize<Settings>(data) ?? throw new JsonException();
                if(file==legacy || !Loc.Languages.Any(language=>language.Code==model.Language))
                    model.Language="en";
                model.SoundVolume = Math.Clamp(model.SoundVolume, 0, 100);
                model.ServerAddress=NormalizeAddress(model.ServerAddress);
                model.Servers ??= [];
                model.Servers.RemoveAll(item=>item is null || string.IsNullOrEmpty(item.Address)||!GoodAddress(item.Address));
                model.LastProfiles ??= [];
                model.StartupProfiles ??= [];
                if(model.LogoStyle=="bsg")model.LogoStyle="spt";
                if(model.PlayGlow=="original")model.PlayGlow="off";
                model.InterfaceScalePercent=Math.Clamp(model.InterfaceScalePercent,60,150);
                model.Brightness=Math.Clamp(model.Brightness,50,150);
                if(data.AsSpan().IndexOf("\"WallBrightness\""u8)<0)model.WallBrightness=model.Brightness;
                model.WallBrightness=Math.Clamp(model.WallBrightness,0,150);
                if(model.Positions?.Length!=3)model.Positions=new CardPoint?[3];
                model.GlowScale=Math.Clamp(model.GlowScale,40,220);
                model.LaunchOpacity=Math.Clamp(model.LaunchOpacity,0,100);
                model.LaunchSoftness=Math.Clamp(model.LaunchSoftness,0,100);
                if(model.PlayPosition is {} play)model.PlayPosition=new(Math.Clamp(play.X,0,1),Math.Clamp(play.Y,0,1));
                model.CardWidth=Math.Clamp(model.CardWidth,250,500);
                model.CardHeight=Math.Clamp(model.CardHeight,270,460);
                model.ExitColor=Hex(model.ExitColor,"#6EE7A0");
                model.PerformanceHeaderColor=Hex(model.PerformanceHeaderColor,"#241F1A");
                if(model.PerformanceHeaderStyle is not ("theme" or "classic" or "midnight" or "teal" or "custom"))
                    model.PerformanceHeaderStyle="theme";
                if(model.ExitHighlight is not ("theme" or "custom" or "green"))model.ExitHighlight="green";
                model.CustomColor=Hex(model.CustomColor,"#AF8DFF");
                model.GlowColor=Hex(model.GlowColor,"#FF9752");
                model.TintStrength=Math.Clamp(model.TintStrength,0,100);
                model.Zoom=Math.Clamp(model.Zoom,1,4);
                model.CropX=Math.Clamp(model.CropX,-1,1);
                model.CropY=Math.Clamp(model.CropY,-1,1);
                model.WallBlur=Math.Clamp(model.WallBlur,0,30);
                model.LogoSize=Math.Clamp(model.LogoSize,45,125);
                model.TrustedServers ??= [];
                if (!GoodAddress(model.ServerAddress) || string.IsNullOrWhiteSpace(model.ServerExe)) throw new JsonException();
                return model;
            }
            catch (Exception ex)
            {
                Warning=Loc.Message("Settings error. Original file preserved. ")+ex.Message;
                if(file==FilePath)
                {
                    try { File.Copy(file, file+"."+DateTime.UtcNow.Ticks+".broken"); }
                    catch { _cannotSave=true; }
                }
            }
        }
        return new Settings();
    }

    public bool Save()
    {
        try
        {
            if(_cannotSave) throw new IOException(Loc.Message("Saving is blocked until the settings file is recovered."));
            SafeFile.Write(FilePath,JsonSerializer.SerializeToUtf8Bytes(this,Json),FilePath+".bak");
            return true;
        }
        catch(Exception ex){Warning=Loc.Message("Could not save settings. ")+ex.Message;return false;}
    }
}

