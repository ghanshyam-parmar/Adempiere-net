using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WRecordAccessDialog</c> (394 J, partial): the record-access dialog.</summary>
public class WRecordAccessDialog : Component.Window
{
    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID { get; }

    /// <summary>Record_ID.</summary>
    public int Record_ID { get; }

    /// <summary>Java ctor.</summary>
    public WRecordAccessDialog(object? parent, int adTableId, int recordId)
    {
        AD_Table_ID = adTableId;
        Record_ID = recordId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }
}
