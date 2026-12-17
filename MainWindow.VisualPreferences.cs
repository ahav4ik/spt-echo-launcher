using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace SptLauncher;

public partial class MainWindow
{
    private static bool _showHoverTooltips = true;
    private static WeakReference<Control>? _lastTooltip;

    static MainWindow()
    {
        // Register on the source so templates, flyouts and dynamic SIC rows
        // all share the same preference, including detached popup roots.
        ToolTip.ToolTipOpeningEvent.AddClassHandler<Control>((control, e) =>
        {
            if (!_showHoverTooltips) e.Cancel = true;
            else _lastTooltip = new(e.Source as Control ?? control);
        }, RoutingStrategies.Direct);
    }

    private void ApplyVisualPreferences()
    {
        _showHoverTooltips = _settings.ShowTooltips;
        ToolTip.SetServiceEnabled(this, _showHoverTooltips);
        if (!_showHoverTooltips && _lastTooltip?.TryGetTarget(out var owner) == true)
            ToolTip.SetIsOpen(owner, false);

        bool fast = _settings.PerformanceMode;
        TransparencyLevelHint = [fast ? WindowTransparencyLevel.None : WindowTransparencyLevel.Transparent];
        Background = fast ? AppTheme.Brush("Base") : Brushes.Transparent;
        Resources["Decor.Blur"] = fast ? null : new BlurEffect { Radius = 18 };
    }
}
