using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;

namespace SptLauncher;

public partial class MainWindow
{
    bool CanDraw=>IsVisible && WindowState!=WindowState.Minimized;
    void UpdateSpinner()
    {
        bool active=CanDraw && AnimateEntry && LoadingPanel.IsVisible;
        ConnectionSpinner.IsIndeterminate=active;
        ConnectionSpinner.IsVisible=active;
    }
    bool AnimationsEnabled=>_settings.Animations && !_settings.PerformanceMode;
    bool AnimateWindow=>AnimationsEnabled && _settings.WindowAnimations;
    bool AnimateEntry=>AnimationsEnabled && _settings.EntryAnimations;
    bool AnimateInterface=>AnimationsEnabled && _settings.InterfaceAnimations;
    bool AnimateProfile=>AnimationsEnabled && _settings.ProfileAnimations;

    void ReadAnimationOptions()
    {
        AnimationsTab.Content=R("Анимации","Animations");
        DisableAnimationsBox.Content=R("Отключить все анимации","Disable all animations");
        WindowMotionLabel.Text=R("Окно и фон","Window and background");
        InterfaceMotionLabel.Text=R("Интерфейс","Interface");
        WindowMotionBox.Content=R("Плавное открытие, сворачивание и возврат","Smooth opening, minimizing and restoring");
        EntryMotionBox.Content=R("Появление элементов после подключения","Fade in elements after connecting");
        ProfileMotionBox.Content=R("Плавная смена профиля","Smooth profile switching");
        InterfaceMotionBox.Content=R("Меню, диалоги и подсветка кнопок","Menus, dialogs and button highlights");
        WindowMotionBox.IsChecked=_settings.WindowAnimations;
        EntryMotionBox.IsChecked=_settings.EntryAnimations;
        ProfileMotionBox.IsChecked=_settings.ProfileAnimations;
        InterfaceMotionBox.IsChecked=_settings.InterfaceAnimations;
        MotionBox.IsChecked=_settings.Motion;
        DisableAnimationsBox.IsChecked=!_settings.Animations;
        PerformanceModeBox.IsChecked=_settings.PerformanceMode;
        UpdateAnimationOptions();
    }

    void UpdateAnimationOptions()
    {
        DisableAnimationsBox.IsEnabled=PerformanceModeBox.IsChecked!=true;
        bool enabled=DisableAnimationsBox.IsChecked!=true && PerformanceModeBox.IsChecked!=true;
        AnimationOptions.IsEnabled=enabled;
        AnimationOptions.Opacity=enabled?1:.45;
        UpdatePerformanceHeaderPreview();
        UpdatePlayPreview();
    }

    void SaveAnimationOptions()
    {
        _settings.Animations=DisableAnimationsBox.IsChecked!=true;
        _settings.WindowAnimations=WindowMotionBox.IsChecked==true;
        _settings.EntryAnimations=EntryMotionBox.IsChecked==true;
        _settings.ProfileAnimations=ProfileMotionBox.IsChecked==true;
        _settings.InterfaceAnimations=InterfaceMotionBox.IsChecked==true;
        _settings.Motion=MotionBox.IsChecked==true;
        _settings.PerformanceMode=PerformanceModeBox.IsChecked==true;
    }

    bool? _appliedInterface;
    void ApplyAnimationOptions()
    {
        if(!AnimationsEnabled || !_settings.Motion)
        {
            _motionTimer.Stop();
            _aimX=_aimY=_drift.X=_drift.Y=0;
        }
        UpdateSpinner();
        if(_appliedInterface==AnimateInterface)return;
        _appliedInterface=AnimateInterface;
        foreach(int ms in new[]{120,130,140,150,160,180})
        {
            var effects=new Transitions();
            if(AnimateInterface)
            {
                var duration=TimeSpan.FromMilliseconds(ms);
                if(ms is 140 or 180)
                {
                    effects.Add(new BrushTransition {Property=Border.BackgroundProperty,Duration=duration});
                    if(ms==140)effects.Add(new BrushTransition {Property=Border.BorderBrushProperty,Duration=duration});
                }
                else effects.Add(new DoubleTransition {Property=Visual.OpacityProperty,Duration=duration});
            }
            Resources["Motion"+ms/10]=effects;
        }
        PlaySurface.Transitions=AnimateInterface?new Transitions
        {
            new DoubleTransition {Property=Visual.OpacityProperty,Duration=TimeSpan.FromMilliseconds(240),Easing=new SineEaseInOut()}
        }:null;
    }

    private readonly Avalonia.Media.TranslateTransform _profileMarkerTransform=new();
    private int _profileMarkerEpoch;

    private void UpdateProfileMarker(bool animate)
    {
        for(int i=0;i<SideRows.Children.Count;i++)
            if(SideRows.Children[i] is Border {Child:Button row})
            {
                row.Classes.Set("selected",i<_profiles.Count && _profiles[i]==_current);
                (row.Tag as Action<bool>)?.Invoke(animate);
            }
        const double rowPitch=60;
        var index=_current==null?-1:_profiles.IndexOf(_current);
        var epoch=++_profileMarkerEpoch;
        var alreadyVisible=SelectedProfileMarker.IsVisible;
        SelectedProfileMarker.IsVisible=index>=0;
        if(index<0)return;
        SelectedProfileMarker.RenderTransform=_profileMarkerTransform;
        var target=index*rowPitch;
        var from=_profileMarkerTransform.Y;
        if(animate && index<SideRows.Children.Count)
        {
            var top=ProfilesPane.Offset.Y;
            var height=ProfilesPane.Viewport.Height;
            if(height>0 && target<top)
                ProfilesPane.Offset=new Vector(0,target);
            else if(height>0 && target+58>top+height)
                ProfilesPane.Offset=new Vector(0,target+58-height);
        }
        if(!animate || !AnimateProfile || !alreadyVisible || !IsVisible || Math.Abs(from-target)<.01)
        {
            _profileMarkerTransform.Y=target;
            return;
        }
        var clock=System.Diagnostics.Stopwatch.StartNew();
        void Frame(TimeSpan _)
        {
            if(epoch!=_profileMarkerEpoch)return;
            var fraction=AnimateProfile && IsVisible?Math.Min(clock.Elapsed.TotalMilliseconds/240,1):1;
            var eased=1-Math.Pow(1-fraction,3);
            _profileMarkerTransform.Y=from+(target-from)*eased;
            if(fraction<1)RequestAnimationFrame(Frame);
        }
        RequestAnimationFrame(Frame);
    }
}
