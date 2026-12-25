using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WMediaDialog</c> (375 J, partial): the media dialog.</summary>
public class WMediaDialog : Component.Window
{
    /// <summary>The data (Java getData).</summary>
    public object? Data { get; private set; }

    /// <summary>Cancel (Java isCancel).</summary>
    public bool Cancel { get; private set; }

    /// <summary>Change (Java isChange).</summary>
    public bool Change { get; private set; }

    /// <summary>Java ctor.</summary>
    public WMediaDialog(string? title, object? data)
    {
        Title = title;
        Data = data;
    }

    /// <summary>Java <c>dispose()</c>.</summary>
    public new void dispose()
    {
    }

    /// <summary>Java <c>isCancel()</c>.</summary>
    public bool isCancel() => Cancel;

    /// <summary>Java <c>isChange()</c>.</summary>
    public bool isChange() => Change;

    /// <summary>Java <c>getData()</c>.</summary>
    public object? getData() => Data;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}


