using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WLocationDialog</c> (748 J, partial): the location dialog.</summary>
public class WLocationDialog : Component.Window
{
    /// <summary>The location (Java getValue).</summary>
    public MLocation? Value { get; private set; }

    /// <summary>changed (Java isChanged).</summary>
    public bool changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WLocationDialog(string? title, MLocation? location)
    {
        Title = title;
        Value = location;
    }

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool isChanged() => changed;

    /// <summary>Java <c>getValue()</c>.</summary>
    public MLocation? getValue() => Value;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>dispose()</c>: closes the dialog window.</summary>
    public new void dispose()
    {
        base.dispose();
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }
}
