using Compiere.Util;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WBrowser</c> (Java 910 lines, partial/structural): the browser window (CustomForm) with its
/// search panel, table and status line. ZK widgets are substituted by the port's Component types.
/// </summary>
public class WBrowser : CustomForm
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; private set; }

    /// <summary>Java browser.keyColumnIndex: the key column index set by the browser table.</summary>
    public int keyColumnIndex { get; set; }

    /// <summary>Java <c>getWindowNo()</c>.</summary>
    public new int getWindowNo() => WindowNo;

    /// <summary>The browser id.</summary>
    public int AD_Browse_ID { get; private set; }

    /// <summary>Java <c>openBrowse(int windowNo, int browserId, String whereClause, Boolean isSOTrx)</c>.</summary>
    public static CustomForm? openBrowse(int windowNo, int browserId, string? whereClause, bool? isSOTrx)
    {
        //	Java: modal when windowNo > 0, multi selection, ASPUtil.getBrowse(browserId); the ctor registers the window and calls init()
        var modal = windowNo > 0;
        var browser = new WBrowser
        {
            WindowNo = windowNo,
            AD_Browse_ID = browserId,
            Modal = modal,
            MultiSelection = true,
            WhereClause = whereClause,
            IsSOTrx = isSOTrx ?? false,
        };
        browser.init();
        return browser;
    }

    /// <summary>The modal flag (Java modal).</summary>
    public bool Modal { get; private set; }

    /// <summary>Multi selection (Java multiSelection).</summary>
    public bool MultiSelection { get; private set; }

    /// <summary>The where clause (Java whereClause / setContextWhere).</summary>
    public string? WhereClause { get; private set; }

    /// <summary>The IsSOTrx flag (Java ctor context "IsSOTrx").</summary>
    public bool IsSOTrx { get; private set; }

    /// <summary>The status line text (Java statusBar).</summary>
    public string? StatusLineText { get; private set; }

    /// <summary>The status DB text (Java statusBar).</summary>
    public string? StatusDBText { get; private set; }

    /// <summary>Java <c>init()</c>: initComponents + statInit + row count status + statusDB (+ executeQuery by default).</summary>
    public void init()
    {
        //	Java initComponents()/statInit() build the ZK search panel and the detail table (not ported).
        var no = 0;
        setStatusLine(no + " " + Msg.GetMsg(Env.GetCtx(), "SearchRows_EnterQuery"), false);
        setStatusDB(no.ToString());
    }

    /// <summary>Java <c>onClose()</c>: Env.clearWinContext(getWindowNo()) then super.onClose().</summary>
    public void onClose()
    {
        Env.ClearWinContext(Env.GetCtx(), WindowNo);
    }

    /// <summary>Java <c>setStatusLine(String, boolean)</c>: statusBar.setStatusLine.</summary>
    public void setStatusLine(string? text, bool error) => StatusLineText = text;

    /// <summary>Java <c>setStatusDB(String)</c>: statusBar.setStatusDB.</summary>
    public void setStatusDB(string? text) => StatusDBText = text;

    /// <summary>Java <c>getSelectedRowKeys()</c>.</summary>
    public List<int> getSelectedRowKeys() => [];

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public override void onEvent(object? evt)
    {
    }
}
