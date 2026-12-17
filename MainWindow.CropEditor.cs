namespace SptLauncher;

public partial class MainWindow
{
    private (double Zoom,double X,double Y) _cropBeforeEdit;
    private bool _closingCrop;
    private Task ShowCropEditor()
    {
        if(!LookPane.IsVisible)return Task.CompletedTask;
        return OpenEditor(CropEditor,ApplyCrop,()=>{
            _cropBeforeEdit=(_zoom,_cropX,_cropY);
            FreezeFrame(CompactPreviewHost,OldPreview);
            CompactPreviewHost.Child=null;
            LargePreviewHost.Child=CropFrame;
            CropZone.IsHitTestVisible=true;
            ArrangeWallpaper();
        });
    }

    private Task CloseCropEditor(bool apply)=>CloseEditor(CropEditor,OpenCropEditor,()=>{
        if(!apply)(_zoom,_cropX,_cropY)=_cropBeforeEdit;
        ResetCropEditor();
        ArrangeWallpaper();
        _=Dissolve(OldPreview,145);
    });

    private void ResetCropEditor()
    {
        SettingsPanel.IsHitTestVisible=true;
        _closingCrop=false;
        if(!CropEditor.IsVisible)return;
        CropEditor.IsVisible=false;
        _drag=null;
        CropZone.IsHitTestVisible=false;
        LargePreviewHost.Child=null;
        CompactPreviewHost.Child=CropFrame;
    }
}
