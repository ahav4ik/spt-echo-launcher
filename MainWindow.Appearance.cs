using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

namespace SptLauncher;

public partial class MainWindow
{
    private static readonly string[] Glows=["off","auto","teal","classic","midnight","custom"];
    private string ChosenGlow=>GlowBox.SelectedIndex is >=0 and <6 ? Glows[GlowBox.SelectedIndex] : "off";
    private bool _buildingLook;
    private string? _draftPath;
    private Bitmap? _draftWall;
    private Bitmap? _userWall;
    private string? _loadedPath;
    private Bitmap? _legacy;
    private Bitmap? DefaultWall(bool legacy)=> (legacy?(_legacy??=TryLoadImage("background.jpg","background.png","background.webp")):null)??Art("main_art.jpg");

    private void UpdateIndicator()
    {
        StatusImage.Source=_serverState switch{
            ServerState.Online=>Art("status_green.png"),
            ServerState.Offline=>Art("status_red.png"),
            _=>null};
        StatusDot.IsVisible=StatusImage.Source==null;
        ToolTip.SetTip(StatusLabel,_settings.CurrentAddress);
    }

    private static Bitmap DecodeWallpaper(string file)
    {
        using var stream=File.OpenRead(file);
        if(stream.Length>64*1024*1024)throw new InvalidDataException(Loc.Message("Maximum 64 MB"));
        using var decoder=SkiaSharp.SKCodec.Create(stream);
        if(decoder==null || decoder.Info.Width<1 || decoder.Info.Height<1 ||
            (long)decoder.Info.Width*decoder.Info.Height>64000000 || Math.Max(decoder.Info.Width,decoder.Info.Height)>16384)
            throw new InvalidDataException(Loc.Message("Invalid or oversized image"));
        int width=decoder.Info.Width;
        using var input=File.OpenRead(file);
        return width>3840 ? Bitmap.DecodeToWidth(input,3840) : new Bitmap(input);
    }

    private void SetWallpaper(string? path)
    {
        var old=_userWall;
        if(path!=_loadedPath||_userWall==null||(_draftWall!=null && _draftWall!=old && path==_draftPath))
        {
            _userWall=null;
            if(!string.IsNullOrWhiteSpace(path))
            {
                try { _userWall=path==_draftPath && _draftWall!=null ? _draftWall : DecodeWallpaper(Settings.ArtPath(path)!); }
                catch(Exception){ /* Missing custom wallpaper falls back to the built-in art. */ }
            }
            _loadedPath=path;
        }
        var source=_userWall??DefaultWall(path==null);
        BackgroundImage.IsVisible=BackgroundTint.IsVisible=BackgroundShade.IsVisible=source!=null;
        _=ApplyBlurAsync(source,_settings.WallBlur);
        WallPreview.Source=null;
        if(_draftWall!=_userWall && _draftWall!=old)_draftWall?.Dispose();
        _draftWall=null;
        if(old!=_userWall)old?.Dispose();
    }

    private void SetGlow(string choice)
    {
        bool editing=SettingsPanel.IsVisible || _buildingLook;
        var custom=choice=="auto"?(editing?_themeDraft:_settings.CustomColor):(editing?_glowDraft:_settings.GlowColor);
        string glow=choice=="auto"?AppTheme.Current:choice;
        var hue=glow switch { "custom"=>custom[1..], "teal"=>"65F4CA","classic"=>"FFC671","midnight"=>"82AFFF",_=>null };
        if(hue!=null && choice=="auto" && AppTheme.Current=="custom" && AppTheme.Brush("Plate") is ISolidColorBrush plate)
            hue=$"{plate.Color.R:X2}{plate.Color.G:X2}{plate.Color.B:X2}";
        IBrush? brush=hue==null?null:new RadialGradientBrush
        {
            Center=new RelativePoint(.50,.50,RelativeUnit.Relative),
            GradientOrigin=new RelativePoint(.50,.50,RelativeUnit.Relative),
            RadiusX=new RelativeScalar(.50,RelativeUnit.Relative),RadiusY=new RelativeScalar(.50,RelativeUnit.Relative),
            GradientStops={
                new GradientStop(Color.Parse("#E6"+hue),0),
                new GradientStop(Color.Parse("#A8"+hue),.43),
                new GradientStop(Color.Parse("#33"+hue),.66),
                new GradientStop(Color.Parse("#00"+hue),1)}
        };
        TintGlow.Background=PreviewTint.Background=brush;
        TintGlow.IsVisible=PreviewTint.IsVisible=brush!=null;

    }

    private void SetupAppearance()
    {
        AppearanceTab.Click+=(_,_)=>SettingsPage(true);
        LayoutTab.Click+=(_,_)=>SettingsPage(true,layout:true);
        AnimationsTab.Click+=(_,_)=>SettingsPage(false,animations:true);
        DisableAnimationsBox.IsCheckedChanged+=(_,_)=>UpdateAnimationOptions();
        PerformanceModeBox.IsCheckedChanged+=(_,_)=>UpdateAnimationOptions();
        SetupExtras();
        SetupImageEditor();
        OpenCropEditor.Click+=(_,_)=>_=ShowCropEditor();
        CancelCrop.Click+=async (_,_)=>await CloseCropEditor(false);
        ApplyCrop.Click+=async (_,_)=>await CloseCropEditor(true);
        foreach(var combo in new[]{LanguageBox,StartupBox,InterfaceScaleBox,ThemeBox,GlowBox,ButtonBox,LogoBox,EscapePalette,PerformanceHeaderPalette})
            combo.TemplateApplied+=(_,e)=>{
                if(e.NameScope.Find<Avalonia.Controls.Primitives.Popup>("PART_Popup") is {} popup)
                    popup.Opened+=(_,_)=>{if(popup.Child is {} child)Reveal(child,3);};
            };
        GeneralTab.Click+=(_,_)=>SettingsPage(false);
        ThemeBox.SelectionChanged+=(_,_)=>{
            if(_buildingLook||!SettingsPanel.IsVisible||ThemeBox.SelectedIndex<0)return;
            UpdateSwatches();
            UpdateColors();
            if(EditTheme.IsVisible)OpenPicker(false);
            SetGlow(ChosenGlow);
            Reveal(PlayPreview,0,.72);
        };
        GlowBox.SelectionChanged+=(_,_)=>{if(!_buildingLook&&SettingsPanel.IsVisible){UpdateSwatches();if(EditGlow.IsVisible)OpenPicker(true);SetGlow(ChosenGlow);Reveal(PlayPreview,0,.72);}};
        ChooseWall.Click+=async (_,_)=>await PickImage(0);
        ResetWall.Click+=async (_,_)=>await SelectWall(0,true);
        DetectBsg.Click+=(_,_)=>{
            var path=FindBsg(ignoreConfigured:true);
            if(path!=null){BsgPathBox.Text=BsgFolderFromContent(path);StyleBox.IsChecked=true;ApplySideIcon();}
            _=ShowBsgHint(Loc.T(path!=null?"bsgFound":"bsgMissing"));
        };
        PickBsg.Click+=async (_,_)=>await SelectBsgFolder();
    }
    private void StageWallpaper(string? path,Bitmap? wall)
    {
        CancelWallLoad();
        var previous=_draftWall;
        if(!_buildingLook)ResetFraming();
        _draftPath=path;_draftWall=wall;
        MarkWall(path);
        WallPreview.Source=wall??DefaultWall(path==null);
        if(previous!=wall && previous!=_userWall)previous?.Dispose();
        SettingsHint.IsVisible=false;
        ArrangeWallpaper();
        if(!OldPreview.IsVisible)Reveal(WallPreview,0);
    }

    private void SettingsPage(bool appearance,bool animations=false,bool layout=false, bool sounds=false)
    {
        if(!_buildingLook && (EditingOverlay||_isDismissing))return;
        Control destination = sounds ? SoundsPane : animations ? AnimationsPane : appearance ? LookPane : GeneralPane;
        bool samePage = destination.IsVisible;
        if(!_buildingLook && samePage && (!appearance||layout==LayoutScroll.IsVisible))return;
        if(appearance)LoadWallChoices();
        StyleScroll.IsVisible=!layout;LayoutScroll.IsVisible=layout;
        LayoutTab.Classes.Set("primary",layout);
        if(!appearance)ResetBsgHint();
        AnimationsPane.IsVisible=animations;
        AnimationsTab.Classes.Set("primary",animations);
        GeneralPane.IsVisible=!appearance&&!animations&&!sounds;LookPane.IsVisible=appearance;
        SoundsPane.IsVisible = sounds;
        SoundsTab.Classes.Set("primary", sounds);
        GeneralTab.Classes.Set("primary",GeneralPane.IsVisible);
        AppearanceTab.Classes.Set("primary",appearance&&!layout);
        CropZone.IsHitTestVisible=false;
        if (!_buildingLook) PlayUi("tab");
        ArrangeWallpaper();
        if(samePage&&appearance)Reveal(layout?LayoutScroll:StyleScroll,0);
        else Reveal(destination, 0);
    }

    private void BeginAppearance()
    {
        GeneralTab.Content=R("Основные","General");
        AppearanceTab.Content=R("Оформление","Appearance");
        GlowLabel.Text=R("Свечение","Button glow");
        PreviewNavGame.Text=R("ИГРА","GAME");
        DrawPreviewNav();
        WallLabel.Text=R("Фон лаунчера","Launcher background");
        GlowBox.ItemsSource=new[]{R("Выключено","Off"),R("В цвет темы","Match theme"),R("Бирюзовое","Teal"),R("Песочное","Sand"),R("Полночь","Midnight"),Loc.T("themeCustom")};
        GlowBox.SelectedIndex=Math.Max(0,Array.IndexOf(Glows,_settings.PlayGlow));
        StartImageEditor();
        StageWallpaper(_settings.Wallpaper,_userWall);
        SetGlow(ChosenGlow);
        SettingsPage(false);
        _buildingLook=false;
    }
    private void CancelAppearance()
    {
        AppTheme.Apply(_settings.Theme,_settings.Brightness,_settings.TintStrength,_settings.WallBrightness,_settings.CustomColor);
        ApplySideIcon();
        EndImageEditor();
        WallPreview.Source=null;
        if(_draftWall!=_userWall)_draftWall?.Dispose();
        _draftWall=null;
        _draftPath=null;
        _glowDraft=_settings.GlowColor;_themeDraft=_settings.CustomColor;
        SetGlow(_settings.PlayGlow);
    }
}
