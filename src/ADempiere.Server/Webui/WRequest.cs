using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.WRequest</c> (166 J, partial): the request menu action.</summary>
public class WRequest
{
    /// <summary>The invoker.</summary>
    public object? invoker { get; }

    /// <summary>The table id.</summary>
    public int tableId { get; }

    /// <summary>The record id.</summary>
    public int recordId { get; }

    /// <summary>The partner id.</summary>
    public int partnerId { get; }

    /// <summary>Java ctor.</summary>
    public WRequest(object? invoker, int tableId, int recordId, int partnerId)
    {
        this.invoker = invoker;
        this.tableId = tableId;
        this.recordId = recordId;
        this.partnerId = partnerId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
