using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>Port of <c>org.adempiere.webui.WArchive</c> (171 J, partial): the archive menu action.</summary>
public class WArchive
{
    /// <summary>The invoker (ZK component).</summary>
    public object? invoker { get; }

    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID { get; }

    /// <summary>Record_ID.</summary>
    public int Record_ID { get; }

    /// <summary>Java ctor.</summary>
    public WArchive(object? invoker, int adTableId, int recordId)
    {
        this.invoker = invoker;
        AD_Table_ID = adTableId;
        Record_ID = recordId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
