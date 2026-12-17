using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Pose=SptLauncher.Settings.CardPoint;

namespace SptLauncher;

public partial class MainWindow
{
    private Pose?[] _cardDraft=new Pose?[3],_editingPoints=new Pose?[3];
    private Rect[] _rects=new Rect[3],_origin=new Rect[3];
    private int _grab=-1;
    private Point _startDrag;
    private bool _group;
    private Viewbox[] Cards=>[ForgeTileBox,ProfileCardBox,GithubTileBox];

    void SetupCards()
    {
        HomePanel.SizeChanged+=(_,_)=>{EndCardDrag(false);PlaceCards();};
        Shell.SizeChanged+=(_,_)=>{if(CardEditor.IsVisible)SizeScene();};
        OpenCards.Click+=async (_,_)=>await EditCards();
        DiscardCards.Click+=async (_,_)=>await CloseCards(false);
        ApplyCards.Click+=async (_,_)=>await CloseCards(true);
        CenterCards.Click+=(_,_)=>{EndCardDrag(false);_editingPoints=new Pose?[3];PlaceCards();Reveal(HomePanel,0,.45);};
        DragBoard.PointerPressed+=(_,e)=>{
            if(_closingCrop||_grab>=0||!e.GetCurrentPoint(DragBoard).Properties.IsLeftButtonPressed)return;
            _startDrag=e.GetPosition(DragBoard);
            _grab=Array.FindIndex(_rects,r=>r.Width>0&&r.Contains(_startDrag));
            if(_grab<0)return;
            _origin=[.._rects];
            _group=GroupCards.IsChecked==true;
            Cards[_grab].ZIndex=3;
            e.Pointer.Capture(DragBoard);e.Handled=true;
        };
        DragBoard.PointerMoved+=(_,e)=>{if(_grab>=0)MoveCards(e.GetPosition(DragBoard)-_startDrag);};
        DragBoard.PointerReleased+=(_,e)=>{
            if(_grab<0)return;
            MoveCards(e.GetPosition(DragBoard)-_startDrag);
            EndCardDrag(true);e.Pointer.Capture(null);e.Handled=true;
        };
        DragBoard.PointerCaptureLost+=(_,_)=>EndCardDrag(false);
    }
    void PlaceCards()
    {
        bool edit=CardEditor.IsVisible;
        bool[] show=edit?[ShowForgeCardBox.IsChecked==true,ShowProfileCardBox.IsChecked==true,ShowGithubCardBox.IsChecked==true]:
            [_settings.ShowForgeCard,_settings.ShowProfileCard,_settings.ShowGithubCard];
        var poses=edit?_editingPoints:_settings.Positions;
        double w=edit?CardWidthBar.Value:_settings.CardWidth,h=edit?CardHeightBar.Value:_settings.CardHeight;
        var boxes=Cards;
        int[] visible=Enumerable.Range(0,3).Where(i=>show[i]).ToArray();
        var size=HomePanel.Bounds.Size;
        _rects=new Rect[3];
        for(int i=0;i<3;i++)
        {
            var child=boxes[i].Child!;
            boxes[i].IsVisible=child.IsVisible=show[i];
            child.Margin=default;child.Width=w;child.Height=h;
        }
        if(visible.Length==0||size.Width<=0||size.Height<=0){PositionPlay();return;}
        double scale=Math.Min(1,Math.Min(size.Height/h,size.Width/(visible.Length*(w+18)-18)));
        double cw=w*scale,ch=h*scale,pitch=(w+18)*scale;
        double dx=Math.Max(0,size.Width-cw),dy=Math.Max(0,size.Height-ch);
        double Centered(int n)=>dx/2+(n-(visible.Length-1)*.5)*pitch;
        for(int n=0;n<visible.Length;n++)
        {
            int i=visible[n];
            boxes[i].Width=cw;boxes[i].Height=ch;
            _rects[i]=new Rect(poses[i] is {} p?Math.Clamp(p.X,0,1)*dx:Centered(n),
                poses[i] is {} q?Math.Clamp(q.Y,0,1)*dy:dy/2,cw,ch);
        }
        // The saved positions remain intact when a narrow window requires temporary reflow.
        if(visible.Any(i=>visible.Any(j=>i<j&&_rects[i].Inflate(2).Intersects(_rects[j]))))
        {
            var sorted=visible.OrderBy(i=>_rects[i].X).ToArray();
            for(int n=0;n<sorted.Length;n++)
            {
                int i=sorted[n];
                _rects[i]=new Rect(Centered(n),_rects[i].Y,cw,ch);
            }
        }
        DrawCardRects();
        PositionPlay();
    }
    void DrawCardRects()
    {
        var cards=Cards;
        for(int i=0;i<3;i++)
        {
            Canvas.SetLeft(cards[i],_rects[i].Left);Canvas.SetTop(cards[i],_rects[i].Top);
        }
    }
    void MoveCards(Vector delta)
    {
        var area=HomePanel.Bounds.Size;
        var block=_origin[_grab];
        if(_group)foreach(var r in _origin)if(r.Width>0)block=block.Union(r);
        var mid=block.Center+delta;
        GuideX.IsVisible=Math.Abs(mid.X-area.Width/2)<8;
        GuideY.IsVisible=Math.Abs(mid.Y-area.Height/2)<8;
        var move=new Vector(Math.Clamp(GuideX.IsVisible?area.Width/2-block.Center.X:delta.X,-block.Left,Math.Max(-block.Left,area.Width-block.Right)),
            Math.Clamp(GuideY.IsVisible?area.Height/2-block.Center.Y:delta.Y,-block.Top,Math.Max(-block.Top,area.Height-block.Bottom)));
        for(int i=0;i<3;i++)if((_group||i==_grab)&&_origin[i].Width>0)_rects[i]=_origin[i].Translate(move);
        DrawCardRects();
    }
    void EndCardDrag(bool commit)
    {
        if(_grab<0)return;
        int pick=_grab;_grab=-1;
        Cards[pick].ZIndex=0;GuideX.IsVisible=GuideY.IsVisible=false;
        if(commit)
        {
            if(!_group)
            {
                var r=_rects[pick];
                for(int j=0;j<3;j++)
                {
                    if(j==pick||_origin[j].Width==0||!r.Inflate(2).Intersects(_origin[j]))continue;
                    var other=_origin[j];
                    if(other.Contains(r.Center))
                    {
                        _rects[pick]=other;_rects[j]=_origin[pick];break;
                    }
                    double x=r.Left<other.Left?other.Left-r.Width-6:other.Right+6;
                    double y=r.Top<other.Top?other.Top-r.Height-6:other.Bottom+6;
                    var candidates=new[]{new Rect(x,r.Top,r.Width,r.Height),new Rect(r.Left,y,r.Width,r.Height)};
                    _rects[pick]=candidates.Where(c=>new Rect(HomePanel.Bounds.Size).Contains(c) &&
                        !Enumerable.Range(0,3).Any(i=>i!=pick&&_origin[i].Width>0&&c.Inflate(2).Intersects(_origin[i])))
                        .OrderBy(c=>((Vector)(c.Center-r.Center)).Length).FirstOrDefault(_origin[pick]);
                    break;
                }
            }
            double Norm(double n,double room)=>room<.001?.5:Math.Clamp(n/room,0,1);
            for(int i=0;i<3;i++)
            {
                var r=_rects[i];if(r.Width==0)continue;
                _editingPoints[i]=new Pose(Norm(r.X,HomePanel.Bounds.Width-r.Width),Norm(r.Y,HomePanel.Bounds.Height-r.Height));
            }
        }
        PlaceCards();
    }
    void SizeScene()
    {
        bool mini=MinimalBox.IsChecked==true,bar=!mini||BarBox.IsChecked==true;
        double width=Shell.Bounds.Width,height=Shell.Bounds.Height,rail=mini?0:239;
        CardScene.Width=width;CardScene.Height=height;
        CardRail.IsVisible=!mini;CardHeader.IsVisible=bar;
        CardAccount.VerticalAlignment=mini?VerticalAlignment.Bottom:VerticalAlignment.Top;
        CardPlay.IsHitTestVisible=mini;
        EditorPlate.Background=PreviewLive.IsVisible?PreviewLive.Background:AppTheme.Brush("Plate");
        EditorPlayText.Foreground=PreviewPlay.Foreground;
        EditorPlayText.Margin=PreviewPlay.Margin;
        CardHeader.Margin=CardBackdrop.Margin=new Thickness(rail,0,0,0);
        CardWallpaper.Source=WallPreview.Source;
        CardWallpaper.Effect=BlurBar.Value>0?new BlurEffect{Radius=BlurBar.Value}:null;
        var wall=ImageRect(CardWallpaper,new Size(width-rail,height),_zoom,_cropX,_cropY,8);
        CardWallpaper.Width=wall.Width;CardWallpaper.Height=wall.Height;
        Canvas.SetLeft(CardWallpaper,wall.X);Canvas.SetTop(CardWallpaper,wall.Y);
        double footer=mini?128:Math.Max(156,LaunchFooter.Bounds.Height+44);
        if(!mini && LogoBox.SelectedIndex!=2 && LogoPreview.Source is {} logo)
            footer=Math.Max(footer,44+Math.Min(210*SizeBar.Value/100,Math.Min(510*SizeBar.Value/100,width-900)*logo.Size.Height/logo.Size.Width));
        DragBoard.Margin=new Thickness(rail+18,(bar?106:32)+8,18,footer+8);
    }
    double _oldWidth,_oldHeight;
    Pose? _priorPlay;
    bool _fromMove;
    void ResizeCards()
    {
        CardHeightValue.Text=$"{CardHeightBar.Value:0}";
        CardWidthValue.Text=$"{CardWidthBar.Value:0}";
        if(CardEditor.IsVisible)PlaceCards();
    }
    Task EditCards()=>OpenArrangement(false);
    Task OpenArrangement(bool fromMove)
    {
        bool cards=ShowForgeCardBox.IsChecked==true||ShowProfileCardBox.IsChecked==true||ShowGithubCardBox.IsChecked==true;
        bool mini=MinimalBox.IsChecked==true;
        if(!cards&&!mini)
        {SettingsHint.Text=Loc.T("pickCards");SettingsHint.IsVisible=true;return Task.CompletedTask;}
        SettingsHint.IsVisible=false;
        return OpenEditor(CardEditor,ApplyCards,()=>{
            _fromMove=fromMove;
            _oldWidth=CardWidthBar.Value;_oldHeight=CardHeightBar.Value;
            _priorPlay=_playDraft;
            ArrangeTitle.Text=Loc.T(mini?"arrangeScreen":"moveCards");
            ArrangeHint.Text=Loc.T(mini?cards?"moveBoth":"dragPlay":"dragHelp");
            CardSizing.IsVisible=GroupCards.IsVisible=CenterCards.IsVisible=cards;
            ResetPlayPosition.IsVisible=mini;
            _editingPoints=[.._cardDraft];
            CardHost.Child=null;BoardHost.Child=HomePanel;
            HomePanel.IsVisible=true;
            SizeScene();PlaceCards();
        });
    }
    Task CloseCards(bool apply)
    {
        EndCardDrag(apply);
        return CloseEditor(CardEditor,_fromMove?MovePlay:OpenCards,()=>{
            if(apply)_cardDraft=[.._editingPoints];
            else
            {
                _playDraft=_priorPlay;
                CardWidthBar.Value=_oldWidth;CardHeightBar.Value=_oldHeight;
            }
            ResetCardEditor();UpdatePlayPreview();
        });
    }
    void ResetCardEditor()
    {
        if(!CardEditor.IsVisible)return;
        EndCardDrag(false);
        _playDrag=null;
        CardEditor.IsVisible=false;
        CardWallpaper.Source=null;BoardHost.Child=null;CardHost.Child=HomePanel;
        HomePanel.IsVisible=_ready;PlaceCards();
    }
}
