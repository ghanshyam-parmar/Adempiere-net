using Compiere.Apps;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Stocktake data-entry controller: the grid window/tab of the physical-inventory stocktake, its static query and the query
/// refresh. Port of <c>org.compiere.apps.form.Stocktake</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form (<c>VStocktake</c> extends it and owns the Swing components), so the port
/// keeps the same split and the same public fields (<c>m_WindowNo</c>, <c>m_mWindow</c>, <c>m_mTab</c>,
/// <c>m_staticQuery</c>). The Java logger is created for <c>TrxMaterial.class</c> (a copy-paste in Java); the port logs under
/// <see cref="Stocktake"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Env.setAutoCommit</c>/<c>Env.isAutoCommit</c> (both unported) → the window keeps its <c>AutoCommit</c> context
/// value, read with <see cref="Env.GetContext(IDictionary{string,object?},int,string?,bool)"/> and written back with
/// <see cref="Env.SetContext(IDictionary{string,object?},int,string?,string?)"/>; the ported <c>GridController</c> resolves
/// auto-commit the same way.</item>
/// <item><c>GridWindow</c>/<c>GridTab</c>/<c>GridWindowVO</c> are the ported model classes; <c>AEnv.getMWindowVO</c> →
/// <see cref="AEnv.GetMWindowVO"/>.</item>
/// <item><c>MQuery.deepCopy</c>/<c>getEqualQuery</c>/<c>addRestriction</c> → <see cref="MQuery.DeepCopy"/>,
/// <see cref="MQuery.GetEqualQuery(string,object?)"/> and the ported <see cref="MQuery.AddRestriction(string,string,object?)"/>
/// overloads.</item>
/// <item><c>query.toString()</c> in the diagnostics → <see cref="MQuery.GetWhereClause"/> (the ported query's text form).</item>
/// <item><c>statusBar.setStatusLine(String, boolean)</c>/<c>setStatusDB</c> → the <see cref="IStatusBar"/> members.</item>
/// </list>
/// </remarks>
public class Stocktake
{
    /// <summary>Logger (Java <c>log</c>, created for <c>TrxMaterial</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(Stocktake));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int m_WindowNo;

    /// <summary>The grid window (Java <c>m_mWindow</c>).</summary>
    public GridWindow? m_mWindow;

    /// <summary>The grid tab (Java <c>m_mTab</c>).</summary>
    public GridTab? m_mTab;

    /// <summary>The static query of the form (Java <c>m_staticQuery</c>).</summary>
    public MQuery? m_staticQuery;

    /// <summary>
    /// Creates the grid window and tab and initialises the query (Java <c>dynInit(IStatusBar)</c>).
    /// </summary>
    /// <param name="statusBar">the status bar.</param>
    public void DynInit(IStatusBar statusBar)
    {
        m_staticQuery = new MQuery();
        m_staticQuery.AddRestriction("AD_Client_ID", MQuery.EQUAL, Env.GetAD_Client_ID(Env.GetCtx()));
        const int AD_Window_ID = 53278;	//	Hardcoded Window: Stocktake (Indirect Use)
        var wVO = AEnv.GetMWindowVO(m_WindowNo, AD_Window_ID, 0);
        if (wVO is null)
        {
            return;
        }

        m_mWindow = new GridWindow(wVO);
        m_mTab = m_mWindow.GetTab(0);
        m_mWindow.InitTab(0);
        //	Java: Env.setAutoCommit(ctx, wVO.WindowNo, Env.isAutoCommit(ctx)) — neither member is ported; the window keeps
        //	its own AutoCommit context value, which the ported GridController also reads.
        var autoCommit = Env.GetContext(Env.GetCtx(), wVO.WindowNo, "AutoCommit", false);
        Env.SetContext(Env.GetCtx(), wVO.WindowNo, "AutoCommit", autoCommit);
        //
        m_mTab?.SetQuery(MQuery.GetEqualQuery("1", "2"));
        m_mTab?.Query(false);
        statusBar.SetStatusLine(" ", false);
        statusBar.SetStatusDB(" ");
    }

    /// <summary>
    /// Refreshes the grid with the parameter query (Java <c>refresh</c>).
    /// </summary>
    /// <param name="inventory">the physical inventory, required.</param>
    /// <param name="locator">the locator filter, or <see langword="null"/>.</param>
    /// <param name="product">the product filter, or <see langword="null"/>.</param>
    /// <param name="aislex">the aisle (X) filter, or <see langword="null"/>.</param>
    /// <param name="lineFrom">the first line, or <see langword="null"/>.</param>
    /// <param name="lineTo">the last line, or <see langword="null"/>.</param>
    /// <param name="statusBar">the status bar.</param>
    /// <param name="isSecondCount">whether the second-count restriction applies.</param>
    public void Refresh(object? inventory, object? locator, object? product, object? aislex,
            object? lineFrom, object? lineTo, IStatusBar statusBar, bool isSecondCount)
    {
        m_mTab?.DataSave(true);
        /**
         *  Create Where Clause
         */
        var query = m_staticQuery?.DeepCopy() ?? new MQuery();
        //  Physical Inventory
        if (inventory is null || inventory.ToString()!.Length == 0)
        {
            return;
        }

        query.AddRestriction("M_Inventory_ID", MQuery.EQUAL, inventory);
        //  Locator
        if (locator is not null && locator.ToString()!.Length > 0)
        {
            query.AddRestriction("M_Locator_ID", MQuery.EQUAL, locator);
        }

        //  Product
        if (product is not null && product.ToString()!.Length > 0)
        {
            query.AddRestriction("M_Product_ID", MQuery.EQUAL, product);
        }

        //  aislex
        if (aislex is not null && aislex.ToString()!.Length > 0)
        {
            query.AddRestriction("M_Locator_ID IN (SELECT M_Locator_ID FROM M_Locator WHERE X='" + aislex + "')");
        }

        //  DateFrom
        if (lineFrom is not null)
        {
            query.AddRestriction("Line", MQuery.GREATER_EQUAL, lineFrom);
        }

        //  DateTO
        if (lineTo is not null)
        {
            query.AddRestriction("Line", MQuery.LESS_EQUAL, lineTo);
        }

        if (isSecondCount)
        {
            const int AD_Window_ID = 168;	//	Hardcoded Window: Physical Inventory
            var wVO = AEnv.GetMWindowVO(m_WindowNo, AD_Window_ID, 0);
            if (wVO is null)
            {
                return;
            }

            var m_mWindow2 = new GridWindow(wVO);
            var m_mTab2 = m_mWindow2.GetTab(3);  //second count tab
            var sql = m_mTab2?.GetWhereClause();
            if (sql is not null)
            {
                query.AddRestriction(sql);
            }
        }

        log.Info("VTrxMaterial.refresh query=" + query.GetWhereClause());

        /**
         *  Refresh/Requery
         */
        statusBar.SetStatusLine(Msg.GetMsg(Env.GetCtx(), "StartSearch"), false);
        //
        m_mTab?.SetQuery(query);
        m_mTab?.Query(false);
        //

        var no = m_mTab?.GetRowCount() ?? 0;
        statusBar.SetStatusLine(" ", false);
        statusBar.SetStatusDB(no.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Marks every row as counted and saves (Java <c>set_counted</c>).
    /// </summary>
    public void SetCounted()
    {
        log.Info("");
        //
        if (m_mTab is null)
        {
            return;
        }

        var rows = m_mTab.GetRowCount();
        for (var i = 0; i < rows; i++)
        {
            m_mTab.SetCurrentRow(i);
            m_mTab.SetValue("CountEntered", "Y");
        }

        m_mTab.DataSave(true);
    }
}
