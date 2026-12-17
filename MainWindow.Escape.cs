using Avalonia.Media;

namespace SptLauncher;

public partial class MainWindow
{
    private bool _escapeRequested;
    private string _escapeDraft = "#6EE7A0";
    private static readonly string[] EscapeModes = ["green","theme","custom"];
    private string EscapeMode => EscapeModes[Math.Max(0,EscapePalette.SelectedIndex)];

    private static IBrush EscapeBrush(string mode,string hex) => mode switch
    {
        "theme" => AppTheme.Brush("Accent"),
        "custom" => Ink(hex),
        _ => Ink("#6EE7A0")
    };

    private void SetupEscape()
    {
        EscapeButton.Click += (_,_) =>
        {
            if (_confirmingExit || _ending || ModalBackdrop.IsVisible || _isDismissing) return;
            _escapeRequested = true;
            ExitForReal();
        };
        ShowEscapeBox.IsCheckedChanged += (_,_) =>
        {
            if (!_buildingLook) { UpdateEscapeSample(); UpdatePlayPreview(); }
        };
        EscapePalette.SelectionChanged += (_,_) =>
        {
            if (_buildingLook || !SettingsPanel.IsVisible || EscapePalette.SelectedIndex < 0) return;
            UpdateEscapeSample();
            if (EscapeMode == "custom") OpenColorEditor(ColorTarget.Exit);
        };
        EditEscape.Click += (_,_) => OpenColorEditor(ColorTarget.Exit);
    }

    private void ReadEscape()
    {
        _escapeDraft = _settings.ExitColor;
        ShowEscapeBox.IsChecked = _settings.ShowExitButton;
        EscapePalette.ItemsSource = new[]{Loc.T("exitGreen"),Loc.T("exitTheme"),Loc.T("themeCustom")};
        EscapePalette.SelectedIndex = Array.IndexOf(EscapeModes,_settings.ExitHighlight);
        UpdateEscapeSample();
    }

    private void UpdateEscapeSample()
    {
        EscapeOptions.IsVisible = ShowEscapeBox.IsChecked == true;
        EditEscape.IsVisible = EscapeMode == "custom";
        EscapeChip.Background = Ink(_escapeDraft);
        var highlight = EscapeBrush(EscapeMode,_escapeDraft);
        EscapeSample.Background = highlight;
        PreviewEscape.Foreground = MiniPreviewEscape.Foreground = CardPreviewEscape.Foreground = highlight;
    }

    private void SaveEscape()
    {
        _settings.ShowExitButton = ShowEscapeBox.IsChecked == true;
        _settings.ExitHighlight = EscapeMode;
        _settings.ExitColor = _escapeDraft;
    }
}
