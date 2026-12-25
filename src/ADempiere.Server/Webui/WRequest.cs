using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.WRequest</c> (166 J, partial): the request menu action.</summary>
public class WRequest
{
    /// <summary>The invoker.</summary>
    public object? Invoker { get; }

    /// <summary>The table id.</summary>
    public int TableId { get; }

    /// <summary>The record id.</summary>
    public int RecordId { get; }

    /// <summary>The partner id.</summary>
    public int PartnerId { get; }

    /// <summary>Java ctor.</summary>
    public WRequest(object? invoker, int tableId, int recordId, int partnerId)
    {
        Invoker = invoker;
        TableId = tableId;
        RecordId = recordId;
        PartnerId = partnerId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
