using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.acct;

/// <summary>Port of <c>org.adempiere.webui.acct.WAcctViewer</c> (1516 J, partial): the accounting viewer window.</summary>
public class WAcctViewer : Component.Window
{
    /// <summary>The client id.</summary>
    public int AD_Client_ID { get; }

    /// <summary>The table id.</summary>
    public int AD_Table_ID { get; }

    /// <summary>The record id.</summary>
    public int record_ID { get; }

    /// <summary>lookup mode (Java isLookup).</summary>
    public bool lookup { get; }

    /// <summary>Java <c>WAcctViewer()</c>.</summary>
    public WAcctViewer()
    {
    }

    /// <summary>Java ctor.</summary>
    public WAcctViewer(int clientId, int tableId, int recordId, bool isLookup = false)
    {
        AD_Client_ID = clientId;
        AD_Table_ID = tableId;
        record_ID = recordId;
        lookup = isLookup;
    }

    /// <summary>Java <c>isLookup()</c>.</summary>
    public bool isLookup() => lookup;

    /// <summary>Java <c>stateChanged()</c>.</summary>
    public void stateChanged()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java WAcctViewerData accountViewerData.</summary>
    private WAcctViewerData? accountViewerData;

    /// <summary>Java <c>dispose()</c>: disposes the query data and detaches the window.</summary>
    public new void dispose()
    {
        accountViewerData?.dispose();
        accountViewerData = null;
        base.dispose();
    }
}
