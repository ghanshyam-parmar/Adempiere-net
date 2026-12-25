using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WImageDialog</c> (253 J, partial): the image dialog.</summary>
public class WImageDialog : Component.Window
{
    /// <summary>The image.</summary>
    public MImage? Image { get; }

    /// <summary>Cancel flag (Java isCancel).</summary>
    public bool Cancel { get; private set; }

    /// <summary>The AD_Image_ID (Java getAD_Image_ID).</summary>
    public int ImageId { get; private set; }

    /// <summary>Java ctor.</summary>
    public WImageDialog(MImage? mImage)
    {
        Image = mImage;
        ImageId = mImage?.AD_Image_ID ?? 0;
    }

    /// <summary>Java <c>isCancel()</c>.</summary>
    public bool isCancel() => Cancel;

    /// <summary>Java <c>getAD_Image_ID()</c>.</summary>
    public int getAD_Image_ID() => ImageId;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
