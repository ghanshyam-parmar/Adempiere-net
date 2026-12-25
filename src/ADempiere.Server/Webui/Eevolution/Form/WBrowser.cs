using org.adempiere.webui.panel;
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

    /// <summary>The browser id.</summary>
    public int AD_Browse_ID { get; private set; }

    /// <summary>Java <c>openBrowse(int windowNo, int browserId, String whereClause, Boolean isSOTrx)</c>.</summary>
    public static CustomForm? openBrowse(int windowNo, int browserId, string? whereClause, bool? isSOTrx)
    {
        var browser = new WBrowser { WindowNo = windowNo, AD_Browse_ID = browserId };
        browser.init();
        return browser;
    }

    /// <summary>Java <c>init()</c>.</summary>
    public void init()
    {
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void onClose()
    {
    }

    /// <summary>Java <c>setStatusLine(String, boolean)</c>.</summary>
    public void setStatusLine(string? text, bool error)
    {
    }

    /// <summary>Java <c>setStatusDB(String)</c>.</summary>
    public void setStatusDB(string? text)
    {
    }

    /// <summary>Java <c>getSelectedRowKeys()</c>.</summary>
    public List<int> getSelectedRowKeys() => [];

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? evt)
    {
    }
}
