using System.Globalization;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Material transaction history controller: the grid window/tab of the material transactions, its query refresh and the zoom
/// target resolution. Port of <c>org.compiere.apps.form.TrxMaterial</c>.
/// </summary>
/// <remarks>
/// <para>Java is the non-visual half of the form (<c>VTrxMaterial</c> extends it and owns the Swing components); the port
/// keeps the same split and the same public fields (<c>m_WindowNo</c>, <c>m_mWindow</c>, <c>m_mTab</c>,
/// <c>m_staticQuery</c>, <c>AD_Window_ID</c>, <c>query</c>).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Env.getContextAsInt(ctx, windowNo, name)</c> is not declared by the ported <see cref="Env"/> (it only has the
/// global form): the window-scoped value is read through the same <c>windowNo|context</c> key that
/// <see cref="Env.SetContext(IDictionary{string,object?},int,string?,string?)"/> writes, so
/// <see cref="Env.GetContextAsInt(IDictionary{string,object?},string?)"/> is called with that composite key.</item>
/// <item><c>MQuery.deepCopy</c>/<c>getEqualQuery</c>/<c>addRestriction</c> → <see cref="MQuery.DeepCopy"/>,
/// <see cref="MQuery.GetEqualQuery(string,int)"/> and the ported <see cref="MQuery.AddRestriction(string,string,object?)"/>
/// overloads; <c>query.toString()</c> → <see cref="MQuery.GetWhereClause"/>.</item>
/// <item><c>Timestamp</c> → <see cref="DateTime"/>?; <c>PreparedStatement</c>/<c>ResultSet</c>/<c>SQLException</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>, a
/// <see cref="System.Data.Common.DbDataReader"/> and <see cref="Exception"/>.</item>
/// <item><c>AEnv.getMWindowVO</c> → <see cref="AEnv.GetMWindowVO"/>; the grid classes are the ported ones.</item>
/// </list>
/// </remarks>
public class TrxMaterial
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    public static readonly CLogger log = CLogger.GetCLogger(typeof(TrxMaterial));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    public int m_WindowNo;

    /// <summary>The grid window (Java <c>m_mWindow</c>).</summary>
    public GridWindow? m_mWindow;

    /// <summary>The grid tab (Java <c>m_mTab</c>).</summary>
    public GridTab? m_mTab;

    /// <summary>The static query of the form (Java <c>m_staticQuery</c>).</summary>
    public MQuery? m_staticQuery;

    /// <summary>The zoom target window (Java <c>AD_Window_ID</c>).</summary>
    public int AD_Window_ID;

    /// <summary>The zoom query (Java <c>query</c>).</summary>
    public MQuery? query;

    /// <summary>
    /// Creates the grid window and tab and initialises the query (Java <c>dynInit(IStatusBar)</c>).
    /// </summary>
    /// <param name="statusBar">the status bar.</param>
    public void DynInit(IStatusBar statusBar)
    {
        m_staticQuery = new MQuery();
        m_staticQuery.AddRestriction("AD_Client_ID", MQuery.EQUAL, Env.GetAD_Client_ID(Env.GetCtx()));
        const int AD_Window_ID = 223;	//	Hardcoded
        var wVO = AEnv.GetMWindowVO(m_WindowNo, AD_Window_ID, 0);
        if (wVO is null)
        {
            return;
        }

        m_mWindow = new GridWindow(wVO);
        m_mTab = m_mWindow.GetTab(0);
        m_mWindow.InitTab(0);
        //
        m_mTab?.SetQuery(MQuery.GetEqualQuery("1", "2"));
        m_mTab?.Query(false);
        statusBar.SetStatusLine(" ", false);
        statusBar.SetStatusDB(" ");
    }

    /// <summary>
    /// Refreshes the grid with the parameter query (Java <c>refresh</c>).
    /// </summary>
    /// <param name="organization">the organisation filter, or <see langword="null"/>.</param>
    /// <param name="locator">the locator filter, or <see langword="null"/>.</param>
    /// <param name="product">the product filter, or <see langword="null"/>.</param>
    /// <param name="movementType">the movement type filter, or <see langword="null"/>.</param>
    /// <param name="movementDateFrom">the first movement date, or <see langword="null"/>.</param>
    /// <param name="movementDateTo">the last movement date, or <see langword="null"/>.</param>
    /// <param name="statusBar">the status bar.</param>
    public void Refresh(object? organization, object? locator, object? product, object? movementType,
            DateTime? movementDateFrom, DateTime? movementDateTo, IStatusBar statusBar)
    {
        /**
         *  Create Where Clause
         */
        var query = m_staticQuery?.DeepCopy() ?? new MQuery();
        //  Organization
        if (organization is not null && organization.ToString()!.Length > 0)
        {
            query.AddRestriction("AD_Org_ID", MQuery.EQUAL, organization);
        }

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

        //  MovementType
        if (movementType is not null && movementType.ToString()!.Length > 0)
        {
            query.AddRestriction("MovementType", MQuery.EQUAL, movementType);
        }

        //  DateFrom
        if (movementDateFrom is not null)
        {
            query.AddRestriction("TRUNC(MovementDate, 'DD')", MQuery.GREATER_EQUAL, movementDateFrom);
        }

        //  DateTO
        if (movementDateTo is not null)
        {
            query.AddRestriction("TRUNC(MovementDate, 'DD')", MQuery.LESS_EQUAL, movementDateTo);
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
        statusBar.SetStatusDB(no.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Resolves the zoom target of the current material transaction line (Java <c>zoom</c>).
    /// </summary>
    public void Zoom()
    {
        log.Info("");
        //
        AD_Window_ID = 0;
        string? columnName = null;
        string? sql = null;
        //
        var lineID = GetWindowContextAsInt("M_InOutLine_ID");
        if (lineID != 0)
        {
            log.Fine("M_InOutLine_ID=" + lineID);
            if (Env.GetContext(Env.GetCtx(), m_WindowNo, "MovementType").StartsWith('C'))
            {
                AD_Window_ID = 169;     //  Customer
            }
            else
            {
                AD_Window_ID = 184;     //  Vendor
            }

            columnName = "M_InOut_ID";
            sql = "SELECT M_InOut_ID FROM M_InOutLine WHERE M_InOutLine_ID=?";
        }
        else
        {
            lineID = GetWindowContextAsInt("M_InventoryLine_ID");
            if (lineID != 0)
            {
                log.Fine("M_InventoryLine_ID=" + lineID);
                AD_Window_ID = 168;
                columnName = "M_Inventory_ID";
                sql = "SELECT M_Inventory_ID FROM M_InventoryLine WHERE M_InventoryLine_ID=?";
            }
            else
            {
                lineID = GetWindowContextAsInt("M_MovementLine_ID");
                if (lineID != 0)
                {
                    log.Fine("M_MovementLine_ID=" + lineID);
                    AD_Window_ID = 170;
                    columnName = "M_Movement_ID";
                    sql = "SELECT M_Movement_ID FROM M_MovementLine WHERE M_MovementLine_ID=?";
                }
                else
                {
                    lineID = GetWindowContextAsInt("M_ProductionLine_ID");
                    if (lineID != 0)
                    {
                        log.Fine("M_ProductionLine_ID=" + lineID);
                        AD_Window_ID = 191;
                        columnName = "M_Production_ID";
                        sql = "SELECT M_Production_ID FROM M_ProductionLine WHERE M_ProductionLine_ID=?";
                    }
                    else
                    {
                        lineID = GetWindowContextAsInt("C_ProjectIssue_ID");
                        if (lineID != 0)
                        {
                            log.Fine("C_ProjectIssue_ID=" + lineID);
                            AD_Window_ID = 286;
                            columnName = "C_Project_ID";
                            sql = "SELECT C_Project_ID FROM C_ProjectIssue WHERE C_ProjectIssue_ID=?";
                        }
                        else
                        {
                            log.Fine("Not found WindowNo=" + m_WindowNo);
                        }
                    }
                }
            }
        }

        if (AD_Window_ID == 0)
        {
            return;
        }

        //  Get Parent ID
        var parentID = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql!, [lineID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                parentID = JdbcRead.GetInt(rs, 1);
            }
        }
        catch (Exception e)
        {
            log.Severe(sql + " - " + e);
        }

        query = MQuery.GetEqualQuery(columnName!, parentID);
        log.Config("AD_Window_ID=" + AD_Window_ID + " - " + query.GetWhereClause());
        if (parentID == 0)
        {
            log.Severe("No ParentValue - " + sql + " - " + lineID);
        }
    }

    /// <summary>
    /// Reads a window-scoped integer context value (substitute for the unported
    /// <c>Env.getContextAsInt(ctx, windowNo, name)</c>).
    /// </summary>
    /// <param name="context">the context name.</param>
    /// <returns>the integer value, or 0.</returns>
    private int GetWindowContextAsInt(string context)
        => Env.GetContextAsInt(Env.GetCtx(), m_WindowNo + "|" + context);
}
