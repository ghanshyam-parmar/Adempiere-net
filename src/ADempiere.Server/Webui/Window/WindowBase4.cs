using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.WTextEditorDialog</c> (231 J, partial): the text editor dialog.</summary>
public class WTextEditorDialog : Component.Window
{
    /// <summary>The text.</summary>
    public string? Text { get; private set; }

    /// <summary>Editable.</summary>
    public bool Editable { get; }

    /// <summary>Max size.</summary>
    public int MaxSize { get; }

    /// <summary>Whether the HTML tab is shown.</summary>
    public bool ShowHtmlTab { get; }

    /// <summary>Cancelled flag.</summary>
    public bool Cancelled { get; private set; }

    /// <summary>Java ctor (with the HTML tab flag).</summary>
    public WTextEditorDialog(string? title, string? text, bool editable, int maxSize, bool isShowHtmlTab)
    {
        Title = title;
        Text = text;
        Editable = editable;
        MaxSize = maxSize;
        ShowHtmlTab = isShowHtmlTab;
    }

    /// <summary>Java ctor (without the HTML tab flag).</summary>
    public WTextEditorDialog(string? title, string? text, bool editable, int maxSize)
        : this(title, text, editable, maxSize, false)
    {
    }

    /// <summary>Java <c>isCancelled()</c>.</summary>
    public bool IsCancelled() => Cancelled;

    /// <summary>Java <c>getText()</c>.</summary>
    public string? GetText() => Text;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.LoginWindow</c> (243 J, partial): the login window.</summary>
public class LoginWindow : Component.FWindow
{
    /// <summary>The typed password.</summary>
    public string? TypedPassword { get; set; }

    /// <summary>Java <c>LoginWindow()</c>.</summary>
    public LoginWindow()
    {
    }

    /// <summary>Java <c>loginOk(String, String)</c>.</summary>
    public void LoginOk(string? userName, string? password)
    {
        TypedPassword = password;
    }

    /// <summary>Java <c>loginOk(MUser)</c>.</summary>
    public void LoginOk(MUser user)
    {
    }

    /// <summary>Java <c>resetPassword()</c>.</summary>
    public void ResetPassword()
    {
    }

    /// <summary>Java <c>newPassword()</c>.</summary>
    public void NewPassword()
    {
    }

    /// <summary>Java <c>loginCompleted()</c>.</summary>
    public void LoginCompleted()
    {
    }

    /// <summary>Java <c>loginCancelled()</c>.</summary>
    public void LoginCancelled()
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WAutoCompleterCity</c> (245 J, partial): the city autocompleter.</summary>
public class WAutoCompleterCity : Component.AutoComplete
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public WAutoCompleterCity(int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>getC_City_ID()</c>.</summary>
    public int GetC_City_ID() => 0;

    /// <summary>Java <c>getAD_Client_ID()</c>.</summary>
    public int GetAD_Client_ID() => 0;

    /// <summary>Java <c>getC_Country_ID()</c>.</summary>
    public int GetC_Country_ID() => 0;

    /// <summary>Java <c>getC_Region_ID()</c>.</summary>
    public int GetC_Region_ID() => 0;

    /// <summary>Java <c>refreshData(String)</c>.</summary>
    public void RefreshData(string? value)
    {
    }

    /// <summary>Java <c>fillList()</c>.</summary>
    public void FillList()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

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
    public bool IsCancel() => Cancel;

    /// <summary>Java <c>getAD_Image_ID()</c>.</summary>
    public int GetAD_Image_ID() => ImageId;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
