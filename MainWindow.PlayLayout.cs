using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Pose=SptLauncher.Settings.CardPoint;
namespace SptLauncher;

public partial class MainWindow
{
    private Pose? _playDraft;
    private Point? _playDrag;

    static IBrush PanelBrush(double opacity)
    {
        var color=((ISolidColorBrush)AppTheme.Brush("Bar")).Color;
        return new SolidColorBrush(Color.FromArgb((byte)Math.Round(opacity*2.55),color.R,color.G,color.B));
    }

    private static void StyleLaunchPanel(Border fill,bool enabled,double opacity,double softness)
    {
        fill.IsVisible=enabled && opacity>0;
        fill.Background=PanelBrush(opacity);
        fill.CornerRadius=new CornerRadius(softness*.28);
        // Only the fill is blurred. Labels and the Play button are separate visuals.
        fill.Effect=fill.IsVisible && softness>0 ? new BlurEffect {Radius=softness*.13} : null;
    }

    private static void SetGlowSize(Border glow,double percent)
    {
        glow.Width=490*percent/100;
        glow.Height=194*percent/100;
        Canvas.SetLeft(glow,150-glow.Width/2);
        Canvas.SetTop(glow,43-glow.Height/2);
    }

    void DrawPreviewNav()
    {
        PopulateNavigation(PreviewNav);
        PopulateNavigation(EditorNav);
        UpdatePerformanceHeaderPreview();
    }
    void PopulateNavigation(StackPanel nav)
    {
        while(nav.Children.Count>1)nav.Children.RemoveAt(1);
        PreviewNavGame.FontFamily=FontFamily;
        foreach(var (asset,label,glyph) in new[]{
            ("icon_filecheck",Loc.T("mods"),"≡"),("icon_folder",R("Файлы","Files"),"▱"),
            ("icon_logs",R("Журнал","Logs"),"≣"),("icon_server","SIC","◎")})
        {
            if(label=="SIC"&&SicBox.IsChecked!=true)continue;
            var row=ToolRow(asset,label,glyph,false);
            row.Opacity=.71;
            row.VerticalAlignment=VerticalAlignment.Center;
            var host=new Grid{Children={row}};
            if(asset=="icon_filecheck")host.Children.Add(new Border{
                Height=2,Background=AppTheme.Brush("Accent"),VerticalAlignment=VerticalAlignment.Bottom,
                Margin=new Thickness(0,0,0,AlignBox.IsChecked==true?0:11)});
            nav.Children.Add(host);
        }
    }
    void SetupPlayOptions()
    {
        FreePlay.SizeChanged+=(_,_)=>PositionPlay();
        AccountDock.SizeChanged+=(_,_)=>PositionPlay();
        PanelAlphaBar.ValueChanged+=(_,_)=>UpdatePlayPreview();
        PanelSoftnessBar.ValueChanged+=(_,_)=>UpdatePlayPreview();
        GlowScaleBar.ValueChanged+=(_,_)=>UpdatePlayPreview();
        LaunchPanelBox.IsCheckedChanged+=(_,_)=>UpdatePlayPreview();
        AlignBox.IsCheckedChanged+=(_,_)=>{if(!_buildingLook)DrawPreviewNav();};
        MovePlay.Click+=async (_,_)=>await OpenArrangement(true);
        ResetPlayPosition.Click+=(_,_)=>{_playDraft=null;PositionPlay();};
        CardPlay.PointerPressed+=(_,e)=>{
            if(_closingCrop||MinimalBox.IsChecked!=true||!e.GetCurrentPoint(CardPlay).Properties.IsLeftButtonPressed)return;
            _playDrag=e.GetPosition(CardPlay);e.Pointer.Capture(CardPlay);e.Handled=true;
        };
        CardPlay.PointerMoved+=(_,e)=>{if(_playDrag!=null)DragPlay(e.GetPosition(CardScene));};
        CardPlay.PointerReleased+=(_,e)=>{
            if(_playDrag==null)return;
            DragPlay(e.GetPosition(CardScene));_playDrag=null;
            e.Pointer.Capture(null);e.Handled=true;
        };
        CardPlay.PointerCaptureLost+=(_,_)=>_playDrag=null;
    }
    void ReadPlayOptions()
    {
        _playDraft=_settings.PlayPosition;
        LayoutScroll.Offset=default;
        GlowScaleBar.Value=_settings.GlowScale;
        AlignBox.IsChecked=_settings.AlignNav;
        LaunchPanelBox.IsChecked=_settings.ShowLaunchPanel;
        PanelAlphaBar.Value=_settings.LaunchOpacity;
        PanelSoftnessBar.Value=_settings.LaunchSoftness;
    }
    void WritePlayOptions()
    {
        _settings.PlayPosition=_playDraft;
        _settings.GlowScale=(int)GlowScaleBar.Value;
        _settings.AlignNav=AlignBox.IsChecked==true;
        _settings.ShowLaunchPanel=LaunchPanelBox.IsChecked==true;
        _settings.LaunchOpacity=(int)PanelAlphaBar.Value;
        _settings.LaunchSoftness=(int)PanelSoftnessBar.Value;
    }
    void RehostPlay(bool mini)
    {
        if(mini && PlaySurface.Parent==LaunchContents)
        {
            LaunchContents.Children.Remove(PlaySurface);
            FreePlay.Children.Add(PlaySurface);
        }
        if(!mini && PlaySurface.Parent==FreePlay)
        {
            FreePlay.Children.Remove(PlaySurface);
            LaunchContents.Children.Add(PlaySurface);
        }
        LaunchBar.MinHeight=mini?86:0;
        FreePlay.IsVisible=mini;
        PositionPlay();
    }
    static Rect Travel(Size size,bool bar)
    {
        var top=bar?118:42;
        return new Rect(20,top,Math.Max(0,size.Width-340),Math.Max(0,size.Height-106-top));
    }
    private Point ResolvePlay(Size size,bool bar,Pose? pose,bool avoidCards)
    {
        var area=Travel(size,bar);
        double x=area.Left+area.Width*(pose?.X??.5),y=area.Top+area.Height*(pose?.Y??1);
        double reserve=(SettingsPanel.IsVisible ? ShowEscapeBox.IsChecked==true : _settings.ShowExitButton) ? 310 : 258;
        var avoid=new List<Rect>{new Rect(size.Width-reserve,size.Height-108,reserve,108)};
        if(avoidCards)
        {
            foreach(var card in _rects)
                if(card.Width>0)avoid.Add(card.Translate(new Vector(18,(bar?106:32)+8)).Inflate(6));
        }
        bool Fits(double px,double py)=>!avoid.Any(r=>r.Intersects(new Rect(px,py,300,86)));
        if(Fits(x,y))return new Point(x,y);
        var xs=new List<double>{x,area.Center.X,area.Left,area.Right};
        var ys=new List<double>{y,area.Bottom,area.Top};
        foreach(var r in avoid){xs.Add(r.Left-301);xs.Add(r.Right+1);ys.Add(r.Top-87);ys.Add(r.Bottom+1);}
        var nearest=new Point(area.Center.X,area.Bottom);
        double score=double.MaxValue;
        foreach(double left in xs)
        foreach(double top in ys)
        {
            if(left<area.Left||left>area.Right||top<area.Top||top>area.Bottom||!Fits(left,top))continue;
            var d=Math.Pow(left-x,2)+Math.Pow(top-y,2);
            if(d<score){score=d;nearest=new Point(left,top);}
        }
        return nearest;
    }
    void DragPlay(Point point)
    {
        if(_playDrag is not {} start)return;
        bool bar=BarBox.IsChecked==true;
        var size=CardScene.Bounds.Size;
        var area=Travel(size,bar);
        var x=point.X-start.X;var y=point.Y-start.Y;
        if(Math.Abs(area.Center.X-x)<8)x=area.Center.X;
        var valid=ResolvePlay(size,bar,new Pose(Math.Clamp((x-area.Left)/Math.Max(1,area.Width),0,1),
            Math.Clamp((y-area.Top)/Math.Max(1,area.Height),0,1)),true);
        _playDraft=new Pose((valid.X-area.Left)/Math.Max(1,area.Width),(valid.Y-area.Top)/Math.Max(1,area.Height));
        PositionPlay();
    }
    void PositionPlay()
    {
        if(CardEditor.IsVisible)
        {
            var pos=MinimalBox.IsChecked==true?ResolvePlay(new Size(CardScene.Width,CardScene.Height),BarBox.IsChecked==true,_playDraft,true):
                new Point(CardScene.Width-333,CardScene.Height-119);
            Canvas.SetLeft(CardPlay,pos.X);Canvas.SetTop(CardPlay,pos.Y);
        }
        else if(_settings.Minimal && FreePlay.Bounds.Width>0)
        {
            var pos=ResolvePlay(FreePlay.Bounds.Size,_settings.MinimalBar,_settings.PlayPosition,true);
            Canvas.SetLeft(PlaySurface,pos.X);Canvas.SetTop(PlaySurface,pos.Y);
        }
    }
    void UpdatePlayPreview()
    {
        GlowScaleValue.Text=$"{GlowScaleBar.Value:0}%";
        PanelAlphaValue.Text=$"{PanelAlphaBar.Value:0}%";
        PanelSoftnessValue.Text=$"{PanelSoftnessBar.Value:0}%";
        bool panelEnabled=LaunchPanelBox.IsChecked==true;
        PanelAlphaBar.IsEnabled=panelEnabled;
        PanelSoftnessBar.IsEnabled=panelEnabled;
        StyleLaunchPanel(SamplePlateFill,panelEnabled,PanelAlphaBar.Value,PanelSoftnessBar.Value);
        SetGlowSize(PreviewTint,GlowScaleBar.Value);SetGlowSize(EditorGlow,GlowScaleBar.Value);
        if(CropZone.Bounds.Width<=0 || Shell.Bounds.Width<=0)return;
        bool mini=MinimalBox.IsChecked==true;
        double k=CropZone.Bounds.Width/Shell.Bounds.Width;
        PanelSample.IsVisible=!mini;
        PanelSample.Width=583*k;PanelSample.Height=100*k;PanelSample.Margin=new Thickness(0,0,28*k,26*k);
        var p=mini?ResolvePlay(Shell.Bounds.Size,BarBox.IsChecked==true,_playDraft,false):
            new Point(Shell.Bounds.Width-333,Shell.Bounds.Height-119);
        PlayPreview.Width=300*k;PlayPreview.Height=86*k;
        PlayPreview.HorizontalAlignment=HorizontalAlignment.Left;PlayPreview.VerticalAlignment=VerticalAlignment.Top;
        PlayPreview.Margin=new Thickness(k*p.X,k*p.Y,0,0);
    }
}
