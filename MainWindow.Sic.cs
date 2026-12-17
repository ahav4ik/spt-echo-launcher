using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
namespace SptLauncher;

public sealed record ModPage(string Name,string HomePage,string? Description)
{
    public static Uri? Target(string address,string? path)
    {
        if(!Settings.GoodAddress(address)||string.IsNullOrWhiteSpace(path)||path.Length>2048 ||
           path[0]!='/'||path.StartsWith("//")||path.Any(c=>c=='\\'||char.IsControl(c)))return null;
        var root=new Uri("https://"+address+"/");
        return Uri.TryCreate(root,path,out var uri)&&uri.Scheme==root.Scheme&&uri.Authority==root.Authority&&uri.UserInfo.Length==0?uri:null;
    }
}
public partial class MainWindow
{
    void SetupSic()
    {
        NavSic.Click+=(_,_)=>ShowSic();
        AccountSic.Click+=(_,_)=>ShowSic();
        SicDone.Click+=(_,_)=>Dismiss(ShowMain);
        SicOpen.Click+=(_,_)=>BrowseSic("/");
        SicRefresh.Click+=async (_,_)=>await ReadPages();
    }
    void BrowseSic(string path)
    {
        if(!SicPanel.IsVisible||!_ready||Locked||_isDismissing||_api==null)return;
        if(ModPage.Target(_api.Address,path) is {} target)OpenUrl(target.AbsoluteUri);
    }
    void ShowSic()
    {
        if(Locked||!_ready||_api==null||!_settings.ShowSic||ModalBackdrop.IsVisible)return;
        ShowModal(SicPanel);
        SicAddress.Text=$"{_api.Address}    ·    SPT {_serverVersion}";
        _=ReadPages();
    }
    async Task ReadPages()
    {
        var epoch=_modalEpoch;
        if(_api is not {} api||Locked||!SicPanel.IsVisible)return;
        bool Active()=>epoch==_modalEpoch && api==_api && SicPanel.IsVisible;
        SicNote.Text=Loc.T("pagesLoading");SicNote.IsVisible=true;
        PageList.Children.Clear();SicRefresh.IsEnabled=false;
        try
        {
            var pages=await api.GetPagesAsync();
            if(!Active())return;
            DrawPages(pages,api.Address);
        }
        catch(Exception){if(Active())SicNote.Text=Loc.T("pagesError");}
        finally{if(Active())SicRefresh.IsEnabled=true;}
    }
    void DrawPages(IEnumerable<ModPage> pages,string address)
    {
        PageList.Children.Clear();
        foreach(var p in pages.Where(p=>p!=null && !string.IsNullOrWhiteSpace(p.Name) && ModPage.Target(address,p.HomePage)!=null)
                  .DistinctBy(p=>p.HomePage).OrderBy(p=>p.Name).Take(512))
        {
            var row=new Grid{ColumnDefinitions=new ColumnDefinitions("48,*,24"),ColumnSpacing=12};
            row.Children.Add(new Border{Background=AppTheme.Brush("Active"),Width=44,Height=44,
                Child=new TextBlock{Text=string.Concat(p.Name.Trim().EnumerateRunes().Take(2)).ToUpperInvariant(),FontWeight=FontWeight.Bold,
                Foreground=AppTheme.Brush("Highlight"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
            var details=new StackPanel{Spacing=4,VerticalAlignment=VerticalAlignment.Center};
            details.Children.Add(new TextBlock{Text=p.Name,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=17,Foreground=AppTheme.Brush("Heading")});
            if(!string.IsNullOrWhiteSpace(p.Description))
                details.Children.Add(new TextBlock{Text=p.Description,FontSize=14,Foreground=AppTheme.Brush("Muted"),
                    MaxLines=2,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis});
            Grid.SetColumn(details,1);row.Children.Add(details);
            var arrow=new TextBlock{Text="↗",FontFamily=FontFamily.Default,FontSize=19,Foreground=AppTheme.Brush("Accent"),VerticalAlignment=VerticalAlignment.Center};
            Grid.SetColumn(arrow,2);row.Children.Add(arrow);
            var button=new Button{Content=row,Padding=new Thickness(12,9),HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch};
            button.Classes.Add("side");
            button.Classes.Add("modPageLink");
            button.Click+=(_,_)=>{if(_api?.Address==address)BrowseSic(p.HomePage);};
            ToolTip.SetTip(button,p.HomePage);PageList.Children.Add(button);
        }
        SicNote.Text=Loc.T("pagesEmpty");SicNote.IsVisible=PageList.Children.Count==0;
        Reveal(PageList,6);
    }
}
