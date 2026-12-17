using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Input;
using SptLauncher.Services;

namespace SptLauncher;

public partial class MainWindow
{
    private readonly Dictionary<string, SoundAction> _soundControls = new(StringComparer.Ordinal);
    private readonly UiAudio _uiAudio = new(
        SoundAction.All.Select(action => action.FileName),
        Path.Combine(Settings.BaseDir, "sounds", "tarkov"));
    private bool _readingSounds;
    private bool _audioEnabledForWindow;

    private void SetupSounds(bool enablePlayback)
    {
        _audioEnabledForWindow = enablePlayback;
        foreach (var action in SoundAction.All)
        {
            foreach (string name in action.Controls.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                _soundControls.Add(name, action);
                if (action.Id is "link" or "play" ||
                    name is "AccountCreate" or "AccountSettings" or "ErrorSettingsButton" or "AccountMods" or
                        "AvatarMenuButton" or "AvatarRemoveMenuButton" or "AccountAccess")
                    continue; // These actions play in their command before opening a window or browser.
                this.FindControl<Button>(name)?.AddHandler(Button.ClickEvent,
                    (_, _) => PlayUi(action.Id), RoutingStrategies.Bubble, handledEventsToo: true);
            }
        }

        SoundsTab.Click += (_, _) => SettingsPage(false, sounds: true);
        SoundVolumeBar.ValueChanged += (_, _) =>
        {
            SoundVolumeValue.Text = $"{SoundVolumeBar.Value:0}%";
            if (!_readingSounds) SetSoundOutput(SoundsEnabledBox.IsChecked == true, (int)SoundVolumeBar.Value);
        };
        SoundsEnabledBox.IsCheckedChanged += (_, _) =>
        {
            if (!_readingSounds) SetSoundOutput(SoundsEnabledBox.IsChecked == true, (int)SoundVolumeBar.Value);
        };
        AddHandler(Button.ClickEvent, SoundClick, RoutingStrategies.Bubble, handledEventsToo: true);
        SetupHoverSounds(this);
        if (ServerButton.Flyout is Flyout {Content:Control flyout}) SetupHoverSounds(flyout);
        Opened += (_, _) => RestoreSoundOutput();
        Closed += (_, _) => _uiAudio.Dispose();
    }

    private void SetupHoverSounds(Control root)
    {
        // Moving between the label, icon and underline counts as one visit.
        Avalonia.Point? previous = null;
        Control? hovered = null;
        root.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (e.Pointer.Type != PointerType.Mouse) return;
            var position = e.GetPosition(root);
            if (position == previous) return;
            previous = position;
            if (_audioEnabledForWindow && !Locked && (_ready || _serverState == ServerState.Offline))
                _uiAudio.Warm();
            Control? next=null;
            if (e.Source is Avalonia.Visual source && !Locked && !ModalBackdrop.IsVisible &&
                !e.GetCurrentPoint(root).Properties.IsLeftButtonPressed)
            {
                var b=source as Button ?? source.FindAncestorOfType<Button>();
                if(b!=null && (b==PlayButton || b==AccountButton || b==ServerButton ||
                    b.Classes.Contains("nav") || b.Classes.Contains("menu") ||
                    b.Classes.Contains("rail") || b.Classes.Contains("profileRow") || b.Classes.Contains("card"))) next=b;
                else if ((source as ListBoxItem ?? source.FindAncestorOfType<ListBoxItem>()) is {} item &&
                    item.FindAncestorOfType<ListBox>() is {} list && (list==ProfileMenuList || list==ServerList)) next=item;
            }
            if (next==hovered) return;
            hovered=next;
            if(next is {IsEffectivelyEnabled:true}) PlayUi("hoverPlay");
        }, RoutingStrategies.Bubble, handledEventsToo: true);
        root.PointerExited += (_, _) => { previous = null; hovered = null; };
    }

    private void SoundClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not Button button || button == PlayButton || button == SoundsEnabledBox ||
            button==AcknowledgeOk || button==HostEntry || button==AddServerEntry ||
            (button.Name is {} name && _soundControls.ContainsKey(name))) return;
        if (button == GeneralTab || button == AppearanceTab || button == LayoutTab || button == SoundsTab ||
            button == AnimationsTab || button == ModsClientTab || button == ModsServerTab || button == SaveSettingsButton)
            return;
        if (button.Classes.Contains("profileRow") || button.Classes.Contains("modPageLink") ||
            button.Classes.Contains("profileCommand")) return;
        PlayUi(button is CheckBox ? "toggle" : "click");
    }

    private void PlayUi(string cue)
    {
        if (!_audioEnabledForWindow) return;
        if (SoundAction.Find(cue) is {PresetClip.Length: > 0} action)
            _uiAudio.Play(action.FileName, cue == "hoverPlay", cue == "warning");
    }

    private void SetSoundOutput(bool enabled, int volume)
    {
        _uiAudio.SetVolume(enabled ? volume : 0);
        if (_audioEnabledForWindow && enabled && volume > 0) _uiAudio.Prepare();
    }

    private void RestoreSoundOutput() => SetSoundOutput(_settings.SoundsEnabled, _settings.SoundVolume);

    private void ReadSounds()
    {
        _readingSounds = true;
        try
        {
            SoundsEnabledBox.IsChecked = _settings.SoundsEnabled;
            SoundVolumeBar.Value = _settings.SoundVolume;
            SoundVolumeValue.Text = $"{SoundVolumeBar.Value:0}%";
        }
        finally { _readingSounds = false; }
        RestoreSoundOutput();
    }

    private void CommitSounds()
    {
        _settings.SoundsEnabled = SoundsEnabledBox.IsChecked == true;
        _settings.SoundVolume = (int)SoundVolumeBar.Value;
        RestoreSoundOutput();
    }
}

