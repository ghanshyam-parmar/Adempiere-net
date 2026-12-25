using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.WZoomAcross</c> (125 J, partial): the zoom-across menu.</summary>
public class WZoomAcross
{
    /// <summary>The invoker.</summary>
    public object? invoker { get; }

    /// <summary>The table name (Java ctor 1).</summary>
    public string? tableName { get; }

    /// <summary>The window id.</summary>
    public int windowID { get; }

    /// <summary>The query.</summary>
    public Compiere.Model.MQuery? Query { get; }

    /// <summary>The PO (Java ctor 2).</summary>
    public object? PO { get; }

    /// <summary>Java ctor (table name).</summary>
    public WZoomAcross(object? invoker, string? tableName, int windowId, Compiere.Model.MQuery? query)
    {
        this.invoker = invoker;
        this.tableName = tableName;
        windowID = windowId;
        Query = query;
    }

    /// <summary>Java ctor (PO).</summary>
    public WZoomAcross(object? invoker, object? po, int windowId)
    {
        this.invoker = invoker;
        PO = po;
        windowID = windowId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
