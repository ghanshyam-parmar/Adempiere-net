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

    /// <summary>Java ctor.</summary>
    public ADWindow(IDictionary<string, object?> ctx, int adWindowId, MQuery? query)
    {
        this.adWindowId = adWindowId;
        Query = query;
    }
}
