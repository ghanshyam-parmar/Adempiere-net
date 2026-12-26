using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WAccountDialog</c> (1186 J, partial): the account dialog.</summary>
public class WAccountDialog : Component.Window
{
    /// <summary>The value (Java getValue).</summary>
    public int? Value { get; private set; }

    /// <summary>changed (Java m_changed).</summary>
    protected bool m_changed;

    /// <summary>Java ctor.</summary>
    public WAccountDialog(string? title)
    {
        Title = title;
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public int? getValue() => Value;

    /// <summary>Java <c>dataStatusChanged(DataStatusEvent)</c>.</summary>
    public void dataStatusChanged(object? e)
    {
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
    public void valueChange(object? evt)
    {
    }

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
