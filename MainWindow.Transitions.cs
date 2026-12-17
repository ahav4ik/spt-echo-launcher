using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
namespace SptLauncher;
public partial class MainWindow
{
    // Keep the live visual at full opacity. Only its previous frame dissolves.
    private void FreezeFrame(Control source,Image cover)
    {
        ClearFrame(cover);
        if(!AnimateInterface || !CanDraw || !source.IsEffectivelyVisible || source.Bounds.Width<1 || source.Bounds.Height<1)return;
        var size=source.Bounds.Size;
        var scale=Math.Min(1,1920/size.Width);
        RenderTargetBitmap? snapshot=null;
        try
        {
            snapshot=new RenderTargetBitmap(new PixelSize((int)Math.Ceiling(size.Width*scale),(int)Math.Ceiling(size.Height*scale)),new Vector(96*scale,96*scale));
            snapshot.Render(source);
            cover.Source=snapshot;
            cover.Opacity=1;
            cover.IsVisible=true;
        }
        catch(Exception){snapshot?.Dispose();cover.Source=null;cover.IsVisible=false;}
    }
    static void ClearFrame(Image cover)
    {
        var previous=cover.Source as RenderTargetBitmap;
        cover.Source=null;cover.IsVisible=false;
        previous?.Dispose();
    }
    private async Task Dissolve(Image cover,int duration=220)
    {
        if(cover.Source is not {} shot)return;
        await Fade(cover,0,()=>ReferenceEquals(shot,cover.Source),duration);
        if(ReferenceEquals(shot,cover.Source))ClearFrame(cover);
    }
    private void ChangeMode()
    {
        if(_buildingLook)return;
        FreezeFrame(CompactPreviewHost,OldPreview);
        FreezeFrame(LayoutScroll,OldControls);
        PreviewLayoutMode();
        if(LayoutScroll.IsEffectivelyVisible)
        {
            Reveal(MinimalBox.IsChecked==true?MinimalOptions:PanelControls,0);
        }
        _=Dissolve(OldPreview);
        _=Dissolve(OldControls);
    }
    bool EditingOverlay=>CardEditor.IsVisible || CropEditor.IsVisible || ColorLayer.IsVisible || _closingCrop;
    private async Task OpenEditor(Control editor,Button focus,Action prepare)
    {
        if(EditingOverlay || _isDismissing || !SettingsPanel.IsVisible)return;
        var id=_modalEpoch;
        _closingCrop=true;
        SettingsPanel.IsHitTestVisible=false;
        EditorLayer.Opacity=0;
        EditorLayer.IsVisible=editor.IsVisible=true;
        EditorLayer.IsHitTestVisible=false;
        prepare();
        await Fade(EditorLayer,1,()=>id==_modalEpoch,210);
        if(id!=_modalEpoch)return;
        EditorLayer.IsHitTestVisible=true;
        _closingCrop=false;focus.Focus();
    }
    private async Task CloseEditor(Control editor,Button focus,Action restore)
    {
        if(!editor.IsVisible || _closingCrop)return;
        int id=_modalEpoch;
        _closingCrop=true;EditorLayer.IsHitTestVisible=false;
        await Fade(EditorLayer,0,()=>id==_modalEpoch,185);
        if(id!=_modalEpoch)return;
        restore();
        EditorLayer.IsVisible=false;
        SettingsPanel.IsHitTestVisible=true;
        _closingCrop=false;
        if(focus.IsEffectivelyVisible)focus.Focus();
    }
}
