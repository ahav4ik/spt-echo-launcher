# SPT Echo Launcher

SPT Echo Launcher lets you start your local SPT server, choose a profile, and launch the game from one window. You can also manage backups, view installed mods, and open the server log.

[Download the latest release](https://github.com/ahav4ik/spt-echo-launcher/releases/latest) · [Release history](https://github.com/ahav4ik/spt-echo-launcher/releases) · [Report a problem](https://github.com/ahav4ik/spt-echo-launcher/issues)

## Choose your layout

Use the classic layout for quick access to profiles, mods, files, and logs. Switch to the minimal layout for a larger wallpaper area, a movable Play button, and a compact profile menu.

- **General** — Show or hide cards and tooltips. Resize and position cards in the preview.
- **Appearance** — Pick a theme or custom color, crop a wallpaper, change the logo, and adjust interface and background brightness separately.
- **Layout** — Customize the top bar, launch panel, exit button, and Server Information Center (SIC) shortcut.
- **Animations** — Tune transitions or enable Performance mode.
- **Sounds** — Adjust the volume or mute interface sounds.

## Installation

Requires Windows x64, the .NET 10 x64 Runtime, and a working SPT 4.1.6 installation with a prepared game client.

1. Close the game, launcher, and local SPT server.
2. On the [release page](https://github.com/ahav4ik/spt-echo-launcher/releases/tag/2.0.0), under **Assets**, download **`SPT.Echo.Launcher-2.0.0-FULL-Tarkov.zip`**. The two **Source code** archives are for developers.
3. Open the ZIP and copy **both** `BepInEx` and `SPT_Runtime` into your SPT game folder, next to `EscapeFromTarkov.exe`.
4. Merge the folders, keeping their structure. Replace the older Echo files when prompted.
5. Run `SPT_Runtime\SPT.Echo.Launcher.exe`. Let Echo start the local server, then select your profile and click **Play**.

### Upgrading from 1.0.0

Follow the same steps. Version 1.0.0 used only `SPT_Runtime`. Version 2.0.0 also includes a client plugin in `BepInEx` for the **Exit game** button.

Keep your existing `SptLiveLauncher.Plus.json`, profile access file, avatars, backups, and profiles. The ZIP ships with `Echo.defaults.json` so your saved settings take priority. If you replaced the bundled `logo.png` with your own image, back it up before extracting.

A fresh installation opens in English. Echo remembers your saved language. Russian, German, and Simplified Chinese are also available.

## Check your installation

These three files should be present relative to your SPT game folder.

```text
SPT_Runtime/SPT.Echo.Launcher.exe
SPT_Runtime/user/mods/SptEcho.SaveConfirmation/SptEcho.SaveConfirmation.dll
BepInEx/plugins/Echo.ExitGuard/Echo.ExitGuard.dll
```

## Profiles and server controls

Echo supports local profile passwords and backups. The mod list is read-only. SIC lists web pages offered by the connected server and opens them in your browser.

To close the game from Echo, return to the main menu and select **Exit game**. Echo checks the game state and waits for the local server to confirm saves before and after the game closes. Use the in-game exit on remote servers or when the server was started separately.

To quit Echo completely, click the running figure beside your profile and confirm. Echo waits for a local server it started to save and shut down. Servers started separately stay under your control.

## Build from source

Use the .NET 10 x64 SDK and a local SPT 4.1.6 installation with BepInEx and the prepared game client. From the repository root, run the following PowerShell command with your own SPT runtime path.

```powershell
.\build.ps1 -SptRuntime 'D:\Games\SPT\SPT_Runtime'
```

The build writes the launcher and both modules to `dist`. The full release ZIP also includes the interface sound files and packaged defaults. For a ready-to-play installation, use the release ZIP.

## Support and credits

[Report a problem](https://github.com/ahav4ik/spt-echo-launcher/issues) with your Echo and SPT versions, steps to reproduce it, and the relevant log excerpt. Remove personal information before posting.

SPT Echo Launcher is an independent fork of [Live-style Launcher 1.5.1 by ZHSsh](https://github.com/ZhsSHBear/spt-live-launcher). Thanks to ZHSsh for sharing the source code and granting permission to publish this modified version.

This is a community project independent of the official SPT team.

The source code is licensed under the [MIT License](LICENSE).
