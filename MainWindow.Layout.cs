using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
namespace SptLauncher;

public partial class MainWindow
{
    private string _themeDraft="#AF8DFF", _glowDraft="#FF9752";
    private enum ColorTarget { Theme, Glow, Exit, Header }
    private ColorTarget _colorTarget;
    private bool _syncColor,_leavingColor;

    private void ArrangeHome(int count)
    {
        bool mini=_settings.Minimal;
        bool bar=!mini || _settings.MinimalBar;
        RailBack.IsVisible=!mini;
        Shell.ColumnDefinitions[0].Width=new GridLength(mini?0:239);
        TopNav.IsVisible=bar;
        ApplyHeaderAppearance(bar,mini);
        HeaderBlur.IsVisible=bar && !_settings.PerformanceMode;
        MainArea.RowDefinitions[0].Height=new GridLength(bar?106:32);
        NavSic.IsVisible=AccountSic.IsVisible=_settings.ShowSic;
        AccountServers.IsVisible=AccountBackup.IsVisible=mini;
        BarProfile.IsVisible=bar&&mini;
        AccountName.Text=mini?Loc.T("profilesBtn"):_current?.DisplayName??Loc.T("noProfile");
        Grid.SetRow(AccountDock,0);
        Grid.SetRowSpan(AccountDock,mini?3:1);
        AccountDock.VerticalAlignment=VerticalAlignment.Bottom;
        AccountDock.Margin=mini?new Thickness(0,0,24,26):new Thickness(0,27,30,0);
        EscapeButton.IsVisible=_settings.ShowExitButton;
        EscapeButton.Height=mini?56:79;
        EscapeLine.Margin=new Thickness(0,0,0,mini || _settings.AlignNav?0:12);
        EscapeLine.Background=EscapeTint.Background=EscapeBrush(_settings.ExitHighlight,_settings.ExitColor);
        UserCaret.RenderTransform=CaretFallback.RenderTransform=new RotateTransform(mini?180:0);
        AccountPopup.VerticalAlignment=mini?VerticalAlignment.Bottom:VerticalAlignment.Top;
        AccountPopup.Margin=mini?new Thickness(0,36,24,94):new Thickness(0,100,34,10);
        LogoImage.IsVisible=!mini && LogoImage.Source!=null;
        LogoText.IsVisible=!mini && LogoImage.Source==null && _settings.LogoStyle!="hidden";
        ServerStats.IsVisible=!mini;
        StyleLaunchPanel(LaunchPanelFill, !mini && _settings.ShowLaunchPanel,
            _settings.LaunchOpacity, _settings.LaunchSoftness);
        SetGlowSize(TintGlow,_settings.GlowScale);
        RehostPlay(mini);
        LaunchContents.Margin=mini?new Thickness(0):new Thickness(20,7,5,7);
        LaunchFooter.HorizontalAlignment=mini?HorizontalAlignment.Center:HorizontalAlignment.Stretch;
        LaunchFooter.VerticalAlignment=VerticalAlignment.Bottom;
        LaunchFooter.Margin=mini?new Thickness(0,10,0,20):new Thickness(26,18,28,26);
        CardHost.IsVisible=count>0;
        PlaceCards();
        PositionWarnings();
    }
    void SetupExtras()
    {
        SetupPlayOptions();
        SetupEscape();
        SetupPerformanceHeader();
        SetupWallChoices();
        MinimalBox.IsCheckedChanged+=(_,_)=>ChangeMode();
        BarBox.IsCheckedChanged+=(_,_)=>ChangeMode();
        EditTheme.Click+=(_,_)=>OpenPicker(false);
        EditGlow.Click+=(_,_)=>OpenPicker(true);
        ColorCancel.Click+=async (_,_)=>await ClosePicker(false);
        ColorApply.Click+=async (_,_)=>await ClosePicker(true);
        foreach(var hex in new[]{"#FF8272","#FFB264","#E9DD89","#83D8A0","#41D0CE","#72ADFF","#B795FF","#F692C7","#E6E8EB"})
        {
            var b=new Button{Padding=new Thickness(3),HorizontalAlignment=HorizontalAlignment.Stretch,
                Content=new Border{Width=33,Height=25,CornerRadius=new CornerRadius(2),Background=new SolidColorBrush(Color.Parse(hex))}};
            ToolTip.SetTip(b,hex);
            b.Click+=(_,_)=>SetColor(Color.Parse(hex));
            Swatches.Children.Add(b);
        }
        foreach(var slider in new[]{RedBar,GreenBar,BlueBar})
            slider.ValueChanged+=(_,_)=>{if(!_syncColor)SetColor(Picked());};
        HexInput.TextChanged+=(_,_)=>{
            if(_syncColor)return;
            var input=(HexInput.Text??"").Trim();
            string hex=Settings.Hex(input.StartsWith('#')?input:"#"+input,"");
            ColorApply.IsEnabled=hex!="";
            if(hex!="")SetColor(Color.Parse(hex),false);
        };
        CardHeightBar.ValueChanged+=(_,_)=>ResizeCards();
        CardWidthBar.ValueChanged+=(_,_)=>ResizeCards();
        DefaultLook.Click+=(_,_)=>RestoreLook();
        SetupSic();SetupCards();
        AccountServers.Click+=(_,_)=>{
            if(Locked)return;
            CloseAccount();RebuildServerChoices();
            ServerButton.Flyout?.ShowAt(AccountButton);
        };
        SicBox.IsCheckedChanged+=(_,_)=>{if(!_buildingLook)DrawPreviewNav();};
        foreach(var box in new[]{ShowForgeCardBox,ShowProfileCardBox,ShowGithubCardBox})
            box.IsCheckedChanged+=(_,_)=>{if(!_buildingLook)PreviewLayoutMode();};
        AccountBackup.Click+=async (_,_)=>{CloseAccount();if(!Locked)await ShowBackups();};
    }
    private void BeginExtras()
    {
        ReadPlayOptions();
        ReadEscape();
        ReadPerformanceHeader();
        _cardDraft=[.._settings.Positions];
        _themeDraft=_settings.CustomColor;_glowDraft=_settings.GlowColor;
        MinimalBox.IsChecked=_settings.Minimal;
        BarBox.IsChecked=_settings.MinimalBar;
        SicBox.IsChecked=_settings.ShowSic;
        WallBar.Value=_settings.WallBrightness;
        CardHeightBar.Value=_settings.CardHeight;CardWidthBar.Value=_settings.CardWidth;
        CardWidthValue.Text=$"{CardWidthBar.Value:0}";CardHeightValue.Text=$"{CardHeightBar.Value:0}";
        StyleScroll.Offset=default;
        PreviewLayoutMode();UpdateSwatches();
    }
    private void SaveExtras()
    {
        WritePlayOptions();
        SaveEscape();
        SavePerformanceHeader();
        _settings.Positions=[.._cardDraft];
        _settings.CustomColor=_themeDraft;_settings.GlowColor=_glowDraft;
        _settings.Minimal=MinimalBox.IsChecked==true;
        _settings.MinimalBar=BarBox.IsChecked==true;
        _settings.ShowSic=SicBox.IsChecked==true;
        _settings.WallBrightness=(int)WallBar.Value;
        _settings.CardWidth=(int)CardWidthBar.Value;_settings.CardHeight=(int)CardHeightBar.Value;
    }
    private void PreviewLayoutMode()
    {
        bool mini=MinimalBox.IsChecked==true;
        DrawPreviewNav();
        PreviewRail.IsVisible=LogoPreview.IsVisible=!mini;
        PreviewBar.IsVisible=!mini||BarBox.IsChecked==true;
        MinimalOptions.IsVisible=mini;
        PanelControls.IsVisible=LogoControls.IsVisible=!mini;
        PreviewIdentity.IsVisible=!mini;
        MiniPreviewDock.IsVisible=mini;
        UpdatePlayPreview();

        ArrangeWallpaper();
    }
    private void RestoreLook()
    {
        const string wall="artwork/wallpaper.png", logo="artwork/wordmark.png";
        var w=TryArtFile(wall);var l=TryArtFile(logo);
        if(w==null||l==null){w?.Dispose();l?.Dispose();SettingsHint.IsVisible=true;SettingsHint.Text=Loc.T("artMissing");return;}
        _cardDraft=new Settings.CardPoint?[3];
        _playDraft=null;GlowScaleBar.Value=100;LaunchPanelBox.IsChecked=AlignBox.IsChecked=true;PanelAlphaBar.Value=75;
        PanelSoftnessBar.Value=0;
        ShowEscapeBox.IsChecked=true;
        EscapePalette.SelectedIndex=0;
        ResetPerformanceHeader();
        StageWallpaper(wall,w);
        AdoptLogo(logo,l);
        MinimalBox.IsChecked=BarBox.IsChecked=false;
        ThemeBox.SelectedIndex=GlowBox.SelectedIndex=ButtonBox.SelectedIndex=1;
        BrightnessBar.Value=WallBar.Value=70;SizeBar.Value=80;
        TintBar.Value=BlurBar.Value=0;
        ShowForgeCardBox.IsChecked=ShowProfileCardBox.IsChecked=ShowGithubCardBox.IsChecked=false;
        CardWidthBar.Value=344;CardHeightBar.Value=320;
        MotionBox.IsChecked=false;HideLoadingLogoBox.IsChecked=true;
        PreviewImages();UpdateColors();SetGlow(ChosenGlow);
    }
    private void AdoptLogo(string file,Avalonia.Media.Imaging.Bitmap logo)
    {
        if(_pendingLogo!=_customLogo)_pendingLogo?.Dispose();
        _pendingLogo=logo;_logoFile=file;LogoBox.SelectedIndex=1;
    }
    private void UpdateSwatches()
    {
        ThemeChip.Background=new SolidColorBrush(Color.Parse(_themeDraft));
        GlowChip.Background=new SolidColorBrush(Color.Parse(_glowDraft));
        EditGlow.IsVisible=GlowBox.SelectedIndex==5;
        EditTheme.IsVisible=ThemeBox.SelectedIndex==3;
    }
    private Color Picked()=>Color.FromRgb((byte)RedBar.Value,(byte)GreenBar.Value,(byte)BlueBar.Value);
    private void SetColor(Color c,bool write=true)
    {
        _syncColor=true;
        RedBar.Value=c.R;GreenBar.Value=c.G;BlueBar.Value=c.B;
        RedValue.Text=c.R.ToString();GreenValue.Text=c.G.ToString();BlueValue.Text=c.B.ToString();
        ColorSample.Background=new SolidColorBrush(c);
        if(write)HexInput.Text=$"#{c.R:X2}{c.G:X2}{c.B:X2}";
        ColorApply.IsEnabled=true;
        _syncColor=false;
    }
    private void OpenPicker(bool glow)=>OpenColorEditor(glow?ColorTarget.Glow:ColorTarget.Theme);
    private void OpenColorEditor(ColorTarget target)
    {
        if(ColorLayer.IsVisible || _isDismissing || _closingCrop || !SettingsPanel.IsVisible)return;
        _colorTarget=target;
        var (title,hex)=target switch
        {
            ColorTarget.Header=>(Loc.T("performanceHeaderColor"),_performanceHeaderDraft),
            ColorTarget.Exit=>(Loc.T("exitHighlight"),_escapeDraft),
            ColorTarget.Glow=>(GlowLabel.Text,_glowDraft),
            _=>(Loc.T("themeCustom"),_themeDraft)
        };
        PickerTitle.Text=title;
        SetColor(Color.Parse(hex));
        SettingsPanel.IsEnabled=false;
        ColorLayer.IsVisible=true;Reveal(ColorLayer,6);HexInput.Focus();
    }
    private async Task ClosePicker(bool apply)
    {
        if(!ColorLayer.IsVisible || _leavingColor)return;
        _leavingColor=true;
        if(apply)
        {
            var c=Picked();var hex=$"#{c.R:X2}{c.G:X2}{c.B:X2}";
            switch(_colorTarget)
            {
                case ColorTarget.Header: _performanceHeaderDraft=hex;break;
                case ColorTarget.Exit: _escapeDraft=hex;break;
                case ColorTarget.Glow: _glowDraft=hex;break;
                default: _themeDraft=hex;break;
            }
            UpdateSwatches();UpdateColors();SetGlow(ChosenGlow);
        }
        int epoch=_modalEpoch;
        await Fade(ColorLayer,0,()=>epoch==_modalEpoch,155);
        _leavingColor=false;
        if(epoch!=_modalEpoch)return;
        ColorLayer.IsVisible=false;ColorLayer.Opacity=1;SettingsPanel.IsEnabled=true;
        var editButton=_colorTarget switch
        {
            ColorTarget.Header=>EditPerformanceHeader,
            ColorTarget.Exit=>EditEscape,
            ColorTarget.Glow=>EditGlow,
            _=>EditTheme
        };
        editButton.Focus();
    }
}
