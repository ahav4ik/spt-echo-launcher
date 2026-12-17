using System.Diagnostics;
using Microsoft.Win32;

namespace SptLauncher.Services;

/// <summary>Всё, что касается клиента игры: проверка копии, версия, запуск.</summary>
public static class GameService
{
    private const string GameExe = "EscapeFromTarkov.exe";

    // ключи установки EFT: BSG-лаунчер и Steam (ключи из Paths.cs официального лаунчера + варианты)
    private static readonly string[] OwnershipKeys =
    [
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\EscapeFromTarkov",
        @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall\EscapeFromTarkov",
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 3932890",
        @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 3932890",
        @"Software\Valve\Steam\Apps\3932890",
    ];

    /// <summary>
    /// Нашлась ли в реестре установленная EFT (BSG-лаунчер или Steam).
    /// Ищем во всех местах, куда установщики пишут ключ: HKLM и HKCU, 64- и 32-битный реестр.
    /// Это только подсказка: официальный лаунчер SPT реестр не проверяет вовсе,
    /// покупку проверяет установщик SPT, поэтому «не нашли» не блокирует запуск.
    /// </summary>
    public static bool HasLegalCopy()
    {
        if (!OperatingSystem.IsWindows()) return true;

        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                foreach (var path in OwnershipKeys)
                {
                    using var key = root.OpenSubKey(path);
                    if (key is not null) return true;
                }
            }
            catch
            {
                // нет доступа к разделу — смотрим следующий
            }
        }
        return false;
    }

    public static string? GetGameVersion(string gamePath)
    {
        var exe = Path.Combine(gamePath, GameExe);
        return File.Exists(exe) ? FileVersionInfo.GetVersionInfo(exe).FileVersion : null;
    }

    public static string? GetSptCoreVersion(string gamePath)
    {
        var dll = Path.Combine(gamePath, "BepInEx", "plugins", "spt", "spt-core.dll");
        return File.Exists(dll) ? FileVersionInfo.GetVersionInfo(dll).FileVersion : null;
    }

    /// <summary>Проверка как у официального лаунчера: версия сервера должна совпадать со spt-core.dll.</summary>
    public static string? CheckVersionMismatch(string gamePath, string? serverVersion)
    {
        var core = GetSptCoreVersion(gamePath);
        if (core is null) return Loc.T("errNoSptCore");
        return Compatible(core,serverVersion) ? null : Loc.F("errVersionMismatch",serverVersion ?? "?",core);
    }

    public static bool Compatible(string core,string? server)
    {
        return Version.TryParse(core.Trim(),out var c) &&
            Version.TryParse(server?.Split('-', '+')[0].Trim(),out var s) &&
            s.Build>=0 && (s.Major,s.Minor,s.Build)==(c.Major,c.Minor,c.Build);
    }

    public static Process Launch(string gamePath, string profileId, string serverAddress,string session)
    {
        var exe = Path.Combine(gamePath, GameExe);
        if (!File.Exists(exe))
            throw new FileNotFoundException(Loc.F("errGameExe", exe));

        // ровно такой формат строки собирает официальный лаунчер (одинарные кавычки — так и надо)
        if (!System.Text.RegularExpressions.Regex.IsMatch(profileId,@"\A[0-9A-Fa-f]{24}\z") || !Settings.GoodAddress(serverAddress))
            throw new InvalidDataException(Loc.Message("Invalid profile ID or address."));
        var args = $"-force-gfx-jobs native -token={profileId} " +
                   $"-config={{'BackendUrl':'https://{serverAddress}','Version':'live','MatchingVersion':'live'}}";

        var start=new ProcessStartInfo(exe,args)
        {
            UseShellExecute = false,
            WorkingDirectory = gamePath,
        };
        start.Environment["SPT_ECHO_GAME"]=session;
        return Process.Start(start) ?? throw new InvalidOperationException(Loc.Message("Cannot start EFT."));
    }
}
