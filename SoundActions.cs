namespace SptLauncher;

internal sealed record SoundAction(string Id, string PresetClip, string Controls)
{
    internal string FileName => PresetClip.Length == 0 ? "" : PresetClip["tarkov:".Length..];
    internal static SoundAction? Find(string id) => Array.Find(All, action => action.Id == id);

    internal static readonly SoundAction[] All =
    [
        new("play", "tarkov:button_click.wav", "PlayButton"),
        new("hoverPlay", "tarkov:button_over.wav", ""),
        new("stop", "tarkov:button_click.wav", ""),
        new("reconnect", "tarkov:button_click.wav", "RetryButton"),
        new("ready", "", ""),
        new("warning", "tarkov:error_message.wav", ""),
        new("settings", "tarkov:menu_inspector_window_open.wav", "SettingsNav AccountSettings ErrorSettingsButton"),
        new("tab", "tarkov:menu_open_container.wav", ""),
        new("save", "tarkov:menu_trader_press.wav", ""),
        new("crop", "tarkov:menu_inspector_window_open.wav", "OpenCropEditor"),
        new("cards", "tarkov:menu_inspector_window_open.wav", "OpenCards"),
        new("playLayout", "tarkov:menu_inspector_window_open.wav", "MovePlay"),
        new("apply", "tarkov:button_click.wav", "ApplyCrop ApplyCards ColorApply"),
        new("profiles", "tarkov:menu_inspector_window_open.wav", "AccountButton"),
        new("profile", "tarkov:menu_checkbox.wav", ""),
        new("create", "tarkov:menu_trader_press.wav", "ConfirmCreateButton"),
        new("newProfile", "tarkov:menu_inspector_window_open.wav", "SideAdd AccountCreate"),
        new("avatar", "tarkov:menu_inspector_window_open.wav", "AvatarMenuButton"),
        new("removeAvatar", "tarkov:modificator_reset_click_button.wav", "AvatarRemoveMenuButton"),
        new("access", "tarkov:menu_inspector_window_open.wav", "AccountAccess"),
        new("servers", "tarkov:menu_inspector_window_open.wav", "ServerButton AccountServers"),
        new("backups", "tarkov:menu_inspector_window_open.wav", "BackupNav AccountBackup"),
        new("backupCreate", "tarkov:choose_mode_hover_button.wav", "BackupCreate"),
        new("backupRestore", "tarkov:choose_mode_click_button.wav", "BackupRestore"),
        new("backupDelete", "tarkov:notification_exp.wav", ""),
        new("mods", "tarkov:menu_inspector_window_open.wav", "NavMods AccountMods OpenModsButton ForgeCard ForgeFeatured ForgePopular ForgeUpdated ProfileCard GithubCard GithubSource GithubReleases GithubIssues"),
        new("files", "tarkov:menu_inspector_window_open.wav", "NavFiles OpenGameFolderButton BackupFolder OpenConfigButton"),
        new("journal", "tarkov:menu_inspector_window_open.wav", "NavHistory OpenLogButton"),
        new("sic", "tarkov:menu_inspector_window_open.wav", "NavSic AccountSic"),
        new("link", "tarkov:profile_choose_hover_button.wav", "SicOpen FikaGuideButton"),
        new("refresh", "tarkov:menu_checkbox.wav", "LogRefresh ModsRefreshButton SicRefresh"),
        new("confirm", "tarkov:button_click.wav", "ConfirmYes BackupDelete AccessAccept ConfirmAddServerButton"),
        new("cancel", "tarkov:menu_inspector_window_close.wav", "CancelSettingsButton CancelCreateButton CancelCrop DiscardCards ColorCancel AcknowledgeCancel ConfirmNo LogClose CloseModsButton BackupClose AccessCancel SicDone DismissShutdownNotice"),
        new("minimize", "", "MinimizeButton"),
        new("exit", "", "CloseButton AccountClose"),
        new("toggle", "tarkov:menu_checkbox.wav", ""),
        new("click", "tarkov:button_click.wav", ""),
    ];
}
