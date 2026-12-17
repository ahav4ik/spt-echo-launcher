using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SptLauncher;

public partial class MainWindow
{
    private const string DefaultHeaderColor = "#241F1A";
    private static readonly string[] HeaderStyles = ["theme","classic","midnight","teal","custom"];
    private string _performanceHeaderDraft = DefaultHeaderColor;

    private string HeaderStyle => HeaderStyles[Math.Max(0,PerformanceHeaderPalette.SelectedIndex)];

    private void SetupPerformanceHeader()
    {
        ShowPerformanceHeaderBox.IsCheckedChanged += (_,_) => UpdatePerformanceHeaderPreview();
        PerformanceHeaderPalette.SelectionChanged += (_,_) => UpdatePerformanceHeaderPreview();
        EditPerformanceHeader.Click += (_,_) => OpenColorEditor(ColorTarget.Header);
    }

    private void ReadPerformanceHeader()
    {
        _performanceHeaderDraft = _settings.PerformanceHeaderColor;
        PerformanceHeaderPalette.ItemsSource = new[]{
            Loc.T("exitTheme"),Loc.T("themeClassic"),Loc.T("themeMidnight"),Loc.T("themeTeal"),Loc.T("themeCustom")
        };
        PerformanceHeaderPalette.SelectedIndex = Math.Max(0,Array.IndexOf(HeaderStyles,_settings.PerformanceHeaderStyle));
        ShowPerformanceHeaderBox.IsChecked = _settings.ShowPerformanceHeader;
    }

    private void SavePerformanceHeader()
    {
        _settings.ShowPerformanceHeader = ShowPerformanceHeaderBox.IsChecked == true;
        _settings.PerformanceHeaderStyle = HeaderStyle;
        _settings.PerformanceHeaderColor = _performanceHeaderDraft;
    }

    private void ResetPerformanceHeader()
    {
        _performanceHeaderDraft = DefaultHeaderColor;
        PerformanceHeaderPalette.SelectedIndex = 0;
        ShowPerformanceHeaderBox.IsChecked = true;
        UpdatePerformanceHeaderPreview();
    }

    private static Color HeaderColor(string style,string custom,int brightness) =>
        style == "custom" ? Color.Parse(custom) : AppTheme.PerformanceHeaderColor(style,brightness);

    private static bool UseDarkHeaderText(Color color)
    {
        static double Linear(byte channel)
        {
            double value = channel / 255d;
            return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055,2.4);
        }
        return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B) > .179;
    }

    private static void SetNavigationInk(Panel navigation, IBrush ink)
    {
        foreach (var host in navigation.Children.OfType<Grid>())
        foreach (var row in host.Children.OfType<StackPanel>())
        foreach (var label in row.Children.OfType<TextBlock>())
            label.Foreground = ink;
    }

    private void ApplyHeaderAppearance(bool navigationVisible,bool minimal)
    {
        bool fast = _settings.PerformanceMode;
        bool visible = navigationVisible && (!fast || _settings.ShowPerformanceHeader);
        HeaderBar.IsVisible = visible;
        Color color = fast ? HeaderColor(_settings.PerformanceHeaderStyle,_settings.PerformanceHeaderColor,_settings.Brightness) :
            Color.Parse("#6E080B0F");
        HeaderBar.Background = new SolidColorBrush(color);
        bool darkInk = fast && visible && UseDarkHeaderText(color);
        MarkTitle.Foreground = darkInk ? Brushes.Black : Brushes.White;
        BarProfile.Foreground = darkInk ? Brushes.Black : AppTheme.Brush("Heading");
        AccountName.Foreground = StatusLabel.Foreground = darkInk && !minimal ? Brushes.Black : AppTheme.Brush("Heading");
        foreach (var button in new[]{NavMods,NavFiles,NavHistory,NavSic})
            if (button.Content is Grid host)
            {
                foreach (var row in host.Children.OfType<StackPanel>())
                foreach (var label in row.Children.OfType<TextBlock>())
                    label.Foreground = darkInk ? Brushes.Black : AppTheme.Brush("Text");
            }
    }

    private void UpdatePerformanceHeaderPreview()
    {
        bool fast = PerformanceModeBox.IsChecked == true;
        bool fill = ShowPerformanceHeaderBox.IsChecked == true;
        PerformanceHeaderOptions.IsVisible = fast;
        PerformanceHeaderColors.IsEnabled = fill;
        EditPerformanceHeader.IsVisible = HeaderStyle == "custom";
        var color = HeaderColor(HeaderStyle,_performanceHeaderDraft,(int)BrightnessBar.Value);
        PerformanceHeaderChip.Background = new SolidColorBrush(color);
        var background = !fast ? AppTheme.Brush("Bar") : fill ? new SolidColorBrush(color) : Brushes.Transparent;
        PreviewBar.Background = CardHeader.Background = background;
        PreviewBar.BorderThickness = fast && !fill ? default : new Thickness(0,0,0,1);
        bool darkInk = fast && fill && UseDarkHeaderText(color);
        PreviewNavGame.Foreground = EditorNavGame.Foreground = darkInk ? Brushes.Black : Brushes.White;
        PreviewProfileName.Foreground = darkInk ? Brushes.Black : AppTheme.Brush("Heading");
        SetNavigationInk(PreviewNav,darkInk ? Brushes.Black : AppTheme.Brush("Text"));
        SetNavigationInk(EditorNav,darkInk ? Brushes.Black : AppTheme.Brush("Text"));
    }
}
