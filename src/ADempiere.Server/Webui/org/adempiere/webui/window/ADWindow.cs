using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.ADWindow</c> (101 J, partial): the UI window wrapper (adWindowId, windowNo, title, query,
/// windowPanel). ZK component creation not ported; the fields/ctors only.
/// </summary>
public class ADWindow
{
    /// <summary>AD_Window_ID.</summary>
    public int adWindowId { get; }

    /// <summary>The window number.</summary>
    public int windowNo { get; set; }

    /// <summary>The title.</summary>
    public string? Title { get; set; }

    /// <summary>The query.</summary>
    public MQuery? Query { get; set; }

    /// <summary>The window panel (ADWindowPanel).</summary>
    public object? windowPanel { get; private set; }

    /// <summary>Java ctor.</summary>
    public ADWindow(IDictionary<string, object?> ctx, int adWindowId) : this(ctx, adWindowId, null)
    {
    }

    /// <summary>Java windowPanelComponent (the ZK component of the window panel).</summary>
    private object? windowPanelComponent;

    /// <summary>Java ctor: registers the window and creates the window panel.</summary>
    public ADWindow(IDictionary<string, object?> ctx, int adWindowId, MQuery? query)
    {
        if (adWindowId <= 0)
        {
            throw new ArgumentException("Window Id is invalid");
        }

        this.adWindowId = adWindowId;
        Query = query;
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            windowNo = desktop.registerWindow(this);
        }

        windowPanel = new org.adempiere.webui.panel.ADWindowPanel(ctx, windowNo);
    }

    /// <summary>Java <c>getTitle()</c>.</summary>
    public string? getTitle() => Title;

    /// <summary>Java <c>getADWindowPanel()</c>.</summary>
    public object? getADWindowPanel() => windowPanel;

    /// <summary>Java <c>getComponent()</c>: the window panel component.</summary>
    public object? getComponent() => windowPanelComponent;

    /// <summary>Java <c>doCreatePart(Component parent)</c>: creates the window panel part and initialises the panel.</summary>
    protected object? doCreatePart(object? parent)
    {
        if (windowPanel is not org.adempiere.webui.panel.ADWindowPanel panel)
        {
            return null;
        }

        windowPanelComponent = panel.createPart(parent);
        if (windowPanelComponent is Component.Borderlayout borderlayout)
        {
            borderlayout.setAttribute("ADWindow", this);
            borderlayout.setAttribute(org.adempiere.webui.desktop.IDesktop.WINDOWNO_ATTRIBUTE, windowNo);
        }

        if (panel.initPanel(adWindowId, Query))
        {
            Title = panel.getTitle();
            return windowPanelComponent;
        }

        if (windowPanelComponent is Component.Borderlayout detached)
        {
            detached.detach();
        }

        return null;
    }
}
