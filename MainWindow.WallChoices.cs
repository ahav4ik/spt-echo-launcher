using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace SptLauncher;

public partial class MainWindow
{
    private static readonly (string Path,string Title)[] Walls =
    [
        ("artwork/wallpaper.png","wallOriginal"),
        ("artwork/usec.jpg","wallCity"),
        ("artwork/mask.jpeg","wallMask"),
        ("artwork/loot.webp","wallLoot")
    ];
    private int _wallRequest;
    private bool _wallThumbsStarted, _wallClosed;
    private readonly SemaphoreSlim _wallDecoder = new(1);

    private void SetupWallChoices()
    {
        for (int i=0;i<Walls.Length;i++)
        {
            int index=i;
            var button=new Button
            {
                Content=new Image { Stretch=Stretch.UniformToFill, ClipToBounds=true },
                Padding=new Thickness(2), Margin=new Thickness(0,0,5,0), BorderThickness=new Thickness(2),
                HorizontalAlignment=HorizontalAlignment.Stretch, VerticalAlignment=VerticalAlignment.Stretch,
                HorizontalContentAlignment=HorizontalAlignment.Stretch, VerticalContentAlignment=VerticalAlignment.Stretch
            };
            button.Classes.Add("side");
            button.Click+=async (_,_)=>await SelectWall(index,false);
            WallChoices.Children.Add(button);
        }
        Closed+=(_,_)=>{
            _wallClosed=true;
            _wallRequest++;
            foreach(Button button in WallChoices.Children)
                if(button.Content is Image {Source:Bitmap image})image.Dispose();
        };
    }

    private async void LoadWallChoices()
    {
        if (_wallThumbsStarted) return;
        _wallThumbsStarted=true;
        for(int i=0;i<Walls.Length;i++)
        {
            var button=(Button)WallChoices.Children[i];
            var path=Settings.ArtPath(Walls[i].Path)!;
            try
            {
                var thumb=await Task.Run(()=>{
                    using var file=File.OpenRead(path);
                    return Bitmap.DecodeToWidth(file,220);
                });
                if(_wallClosed){thumb.Dispose();return;}
                ((Image)button.Content!).Source=thumb;
                Reveal((Image)button.Content!,0);
            }
            catch(Exception){button.IsEnabled=false;}
        }
    }

    private void MarkWall(string? path)
    {
        for (int i=0;i<Walls.Length;i++)
        {
            var button=(Button)WallChoices.Children[i];
            var title=Loc.T(Walls[i].Title);
            AutomationProperties.SetName(button,title);
            ToolTip.SetTip(button,title);
            button.BorderBrush=AppTheme.Brush(path==Walls[i].Path?"Accent":"Line");
        }
    }

    private void CancelWallLoad()
    {
        _wallRequest++;
        SetWallActions(true);
    }

    private void SetWallActions(bool enabled)
    {
        SaveSettingsButton.IsEnabled=ChooseWall.IsEnabled=OpenCropEditor.IsEnabled=enabled;
        OpenCards.IsEnabled=MovePlay.IsEnabled=ChooseButton.IsEnabled=ChooseLogo.IsEnabled=enabled;
    }

    private async Task SelectWall(int index,bool reset)
    {
        if (_isDismissing || EditingOverlay || !SettingsPanel.IsVisible) return;
        var request=++_wallRequest;
        var path=Walls[index].Path;
        if(path==_draftPath && _draftWall!=null)
        {
            CancelWallLoad();
            if(reset)ResetFraming();
            return;
        }
        SetWallActions(false);
        bool Current()=>request==_wallRequest && SettingsPanel.IsVisible && !_isDismissing && !_wallClosed;
        await _wallDecoder.WaitAsync();
        try
        {
            if(!Current())return;
            var wall=await Task.Run(()=>DecodeWallpaper(Settings.ArtPath(path)!));
            if(!Current()){wall.Dispose();return;}
            FreezeFrame(CompactPreviewHost,OldPreview);
            StageWallpaper(path,wall);
            _=Dissolve(OldPreview);
        }
        catch(Exception)
        {
            if(Current()){SettingsHint.Text=Loc.T("artMissing");SettingsHint.IsVisible=true;}
        }
        finally
        {
            _wallDecoder.Release();
            if(request==_wallRequest)CancelWallLoad();
        }
    }
}
