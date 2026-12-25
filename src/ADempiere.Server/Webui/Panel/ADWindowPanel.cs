using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.ADWindowPanel</c> (289 J, partial): the concrete window panel.</summary>
public class ADWindowPanel : AbstractADWindowPanel
{
    /// <summary>The grid window (Java GridWindow).</summary>
    public object? GridWindow { get; }

    /// <summary>Java ctor.</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo)
    {
        Ctx = ctx;
        WindowNo = windowNo;
    }

    /// <summary>Java ctor (with grid window).</summary>
    public ADWindowPanel(IDictionary<string, object?> ctx, int windowNo, object? gridWindow, object? tabPanel)
        : this(ctx, windowNo)
    {
        GridWindow = gridWindow;
    }

    /// <summary>Java <c>initPanel(int adWindowId, MQuery query)</c>.</summary>
    public override bool InitPanel(int adWindowId, MQuery? query) => true;

    /// <summary>Java <c>onSelect()</c>.</summary>
    public void OnSelect()
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? getComponent() => this;

    /// <inheritdoc />
    protected override object? CreateADTab() => null;

    /// <summary>Java <c>onClose(Tabpanel)</c>.</summary>
    public void OnClose(object? tabPanel)
    {
    }
}

