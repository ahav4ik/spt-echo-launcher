SPT ECHO 2.0.0  |  Windows x64  |  SPT 4.1.6  |  .NET 10

CLEAN INSTALL
Close the game, launcher and local server. Extract BepInEx and SPT_Runtime
into the SPT game folder next to EscapeFromTarkov.exe. Merge folders.
Start SPT_Runtime\SPT.Echo.Launcher.exe. Let Echo start the server.

UPGRADING
Keep existing Echo settings, profiles, avatars and backups. Echo opens in English on first launch, including when importing old Live Launcher settings. A language saved in Echo stays selected.

APPEARANCE
Settings > Layout controls the minimal layout, optional top bar, SIC,
underline positions and launch-panel visibility, opacity and edge softness.
In minimal mode use Position Play button to drag Play and its glow together.
Settings > Appearance controls the logo, palette, button glow size and color,
wallpaper, exposure, tint and framing. Choose
Custom color and use RGB or #RRGGBB. Click the color sample to edit again.
Select one of the four thumbnails below the preview or use the folder
button to load a custom wallpaper. The reset arrow restores the original.
Settings > Layout lets you hide the running figure beside your profile
or set the hover color to green, the theme accent or a custom color.
Click the figure to confirm a full exit even when Close to tray is on.
Echo stops only a local server it started itself.

Restore look uses the supplied artwork folder. Save to commit changes.

Settings > General lets you turn off hover tooltips. Settings > Animations
includes Performance mode, which disables animations and keeps the
wallpaper and static visual styling visible behind dialogs. Under Settings > Layout you can
match the top bar to the theme, choose a preset or custom color, or hide its
background while keeping the navigation visible.

Settings > General controls card visibility. Select Position cards
to adjust width and height in the live preview, drag cards, swap two by dropping one on another, move all together
or center them. Apply, then Save. Smaller windows scale cards to fit.

SIC
The themed panel lists pages provided by the connected SPT server.
SIC and individual mod tools open in the default browser with the server's
own authentication and language. BSG icons and fonts are read locally.

BEFORE PLAY
Echo checks core files and BepInEx plugin dependencies. Check again after
fixing a warning. Continue accepts optional issues for this launch only.
Required files, server readiness and profile checks cannot be skipped.
To exit Echo, close the game first. Echo waits for its local server to save
and stop. On timeout it stays open without forcing the server to quit.

GAME EXIT
Return to the main menu first. If Echo minimized, reopen it from the tray.
Exit game requires the bundled Echo.ExitGuard client plugin, a local server
started by Echo and its matching Save Confirmation module. Echo checks
the main menu twice, requests a server save, then asks Unity to quit.
It waits for the process to exit, confirms another save and reloads the
profile. No task killing. If a check fails, use the in-game exit.
External and remote servers support normal launch and in-game exit.

Source and support  https://github.com/ahav4ik/spt-echo-launcher

SOUNDS
Settings > Sounds controls volume and mute. Echo plays the fixed Tarkov
assignments from local WAV files in SPT_Runtime/sounds/tarkov. The launcher preloads local
clips and plays each effect once through Windows XAudio2. Separate channels
let hover effects overlap while keeping clicks responsive. Echo releases
the device after inactivity.
See NAUDIO-LICENSE.txt and AUDIO-NOTICES.txt for library licenses.
