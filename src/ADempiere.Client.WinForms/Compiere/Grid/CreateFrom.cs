using System.Text;
using Compiere.Db.Core;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Grid;

//	Base interface of the hierarchy is [Obsolete] in Java (@Deprecated); implementing it is required by the Java contract.
#pragma warning disable CS0618

/// <summary>
/// Base class of the "Create From" dialogs: keeps the tab, the loaded order/RMA, the init state and the shared order/RMA
/// loaders. Port of <c>org.compiere.grid.CreateFrom</c>.
/// </summary>
/// <remarks>
/// <para>Java is an abstract class implementing <see cref="ICreateFrom"/> and marks it <c>@Deprecated</c> (FR [ 114 ]:
/// the Create-From UI became a form/dialog like the window-less dialogs), so the port keeps it and marks it
/// <see cref="ObsoleteAttribute"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vector&lt;Vector&lt;Object&gt;&gt;</c> → <see cref="List{T}"/> of <see cref="List{T}"/> of
/// <see cref="object"/>?; <c>ArrayList&lt;KeyNamePair&gt;</c> → <see cref="List{T}"/> of
/// <see cref="KeyNamePair"/>.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → the port's <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// (positional <c>?</c> parameters, <see cref="System.Data.Common.DbDataReader"/> results); Java's
/// <c>pstmt.setInt(1, …)</c> becomes the parameter list and Java's 1-based <c>ResultSet</c> ordinals become 0-based reader
/// ordinals. <c>DB.close(rs, pstmt)</c> → the C# <c>using</c> scopes (the port's statement/reader are disposable).</item>
/// <item><c>DB.TO_CHAR(column, displayType, AD_Language)</c> is not declared by the ported <see cref="DB"/>; the local
/// <see cref="ToChar"/> helper delegates to the configured database, exactly like the port's other SQL builders (see
/// <c>MSystem.ToChar</c>).</item>
/// <item><c>Env.getContextAsInt(ctx, windowNo, "M_Warehouse_ID")</c>: the ported <see cref="Env"/> has no window-number
/// overload, so <see cref="GetContextAsInt"/> resolves it through
/// <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/> — the same local helper the ported callout classes
/// declare.</item>
/// <item><c>MOrder</c>/<c>MRMA</c> constructors, <c>Env.isBaseLanguage</c> and <c>log.log(Level.SEVERE, sql, e)</c> map
/// directly (<see cref="MOrder"/>, <see cref="MRMA"/>, <see cref="Env.IsBaseLanguage(IDictionary{string,object?},string?)"/>,
/// <see cref="CLogger.Log(LogLevel,string,Exception?)"/>).</item>
/// <item>Java's <c>log</c> is created with <c>getCLogger(getClass())</c>, i.e. for the concrete subclass; the port keeps
/// that with <see cref="object.GetType"/>.</item>
/// <item><c>showWindow</c>/<c>closeWindow</c> are empty in Java (the concrete dialog shows itself), and are kept empty
/// here; the concrete <c>VCreateFrom*</c> dialogs are <b>not ported yet</b>, so no implementation is invented.</item>
/// <item>Java's checked <c>throws Exception</c> on <c>dynInit</c> has no C# counterpart: the abstract method can throw,
/// and callers are expected to handle it.</item>
/// </list>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 114 ] - Create From UI replaced by a form dialog).")]
public abstract class CreateFrom : ICreateFrom
#pragma warning restore CS0618
{
    /// <summary>Logger (Java <c>log</c>); the concrete subclass's logger is resolved in the constructor.</summary>
    protected readonly CLogger log;

    /// <summary>Loaded order (Java <c>p_order</c>).</summary>
    protected MOrder? p_order = null;

    /// <summary>Loaded RMA (Java <c>m_rma</c>).</summary>
    protected MRMA? m_rma = null;

    /// <summary>The tab this dialog belongs to (Java <c>gridTab</c>).</summary>
    private readonly GridTab m_gridTab;

    /// <summary>Dialog title (Java <c>title</c>).</summary>
    private string? m_title;

    /// <summary>Whether initialisation succeeded (Java <c>initOK</c>).</summary>
    private bool m_initOK;

    /// <summary>
    /// Creates the dialog for a tab (Java <c>CreateFrom(GridTab gridTab)</c>).
    /// </summary>
    /// <param name="gridTab">the model tab.</param>
    protected CreateFrom(GridTab gridTab)
    {
        m_gridTab = gridTab;
        //	Java resolves the logger through getClass(), i.e. the concrete subclass.
        log = CLogger.GetCLogger(GetType());
    }

    /// <summary>
    /// Initialises the dialog, loading the data it lets the user select (Java <c>dynInit()</c>).
    /// </summary>
    /// <returns>whether the initialisation succeeded.</returns>
    public abstract bool DynInit();

    /// <summary>
    /// Displays the selection totals/status (Java <c>info()</c>).
    /// </summary>
    public abstract void Info();

    /// <summary>
    /// Saves the selected mini-table rows into the transaction (Java <c>save(IMiniTable, String)</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>whether the save succeeded.</returns>
    public abstract bool Save(IMiniTable miniTable, string? trxName);

    /// <summary>
    /// Whether the initialisation succeeded, so changes can be made (Java <c>isInitOK</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsInitOK() => m_initOK;

    /// <summary>Sets the initialisation state (Java <c>setInitOK</c>).</summary>
    /// <param name="initOK">the flag.</param>
    public void SetInitOK(bool initOK) => m_initOK = initOK;

    /// <summary>
    /// Loads the business partner's open orders or receipts (Java
    /// <c>loadOrderData(int, boolean, boolean)</c>).
    /// </summary>
    /// <param name="cBPartnerId">the business partner.</param>
    /// <param name="forInvoice">whether to use the invoiced quantity instead of the delivered one.</param>
    /// <param name="sameWarehouseOnly">whether only orders of the tab's warehouse are listed.</param>
    /// <returns>the order id/display pairs.</returns>
    protected List<KeyNamePair> LoadOrderData(int cBPartnerId, bool forInvoice, bool sameWarehouseOnly)
    {
        var list = new List<KeyNamePair>();

        //	Display
        var display = new StringBuilder("o.DocumentNo||' - ' ||")
            .Append(ToChar("o.DateOrdered", DisplayType.Date, Env.GetAD_Language(Env.GetCtx())))
            .Append("||' - '||")
            .Append(ToChar("o.GrandTotal", DisplayType.Amount, Env.GetAD_Language(Env.GetCtx())));
        //
        var column = "ol.QtyDelivered";
        if (forInvoice)
        {
            column = "ol.QtyInvoiced";
        }

        var sql = new StringBuilder("SELECT o.C_Order_ID,").Append(display)
            .Append(" FROM C_Order o "
                + "WHERE o.C_BPartner_ID=? AND o.IsSOTrx='N' AND o.DocStatus IN ('CL','CO')"
                + " AND o.C_Order_ID IN "
                + "(SELECT ol.C_Order_ID FROM C_OrderLine ol"
                + " WHERE ol.QtyOrdered - ").Append(column).Append(" != 0) ");
        if (sameWarehouseOnly)
        {
            sql = sql.Append(" AND o.M_Warehouse_ID=? ");
        }

        sql = sql.Append("ORDER BY o.DateOrdered");
        //
        var parameters = new List<object?> { cBPartnerId };
        if (sameWarehouseOnly)
        {
            //	only active for material receipts
            parameters.Add(GetM_Warehouse_ID());
        }

        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), parameters);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new KeyNamePair(
                    reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                    reader.IsDBNull(1) ? "" : reader.GetString(1)));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return list;
    }

    /// <summary>
    /// Loads the lines of an order for the selection table (Java <c>getOrderData(int, boolean)</c>).
    /// </summary>
    /// <param name="cOrderId">the order.</param>
    /// <param name="forInvoice">whether the shipment or the invoice line is matched.</param>
    /// <returns>the rows: selected, qty, UOM, product, vendor product no, order line, shipment line, invoice line.</returns>
    protected List<List<object?>> GetOrderData(int cOrderId, bool forInvoice)
    {
        /*
         *  Selected        - 0
         *  Qty             - 1
         *  C_UOM_ID        - 2
         *  M_Product_ID    - 3
         *  VendorProductNo - 4
         *  OrderLine       - 5
         *  ShipmentLine    - 6
         *  InvoiceLine     - 7
         */
        log.Config("C_Order_ID=" + cOrderId);
        p_order = new MOrder(Env.GetCtx(), cOrderId, null);

        var data = new List<List<object?>>();
        var sql = new StringBuilder("SELECT "
            + "l.QtyOrdered-SUM(COALESCE(m.Qty,0)),"                                 //	1
            + "CASE WHEN l.QtyOrdered=0 THEN 0 ELSE l.QtyEntered/l.QtyOrdered END," //	2
            + " l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name),"                       //	3..4
            + " COALESCE(l.M_Product_ID,0),COALESCE(p.Name,c.Name),po.VendorProductNo," //	5..7
            + " l.C_OrderLine_ID,l.Line "                                           //	8..9
            + "FROM C_OrderLine l"
            + " LEFT OUTER JOIN M_Product_PO po ON (l.M_Product_ID = po.M_Product_ID AND l.C_BPartner_ID = po.C_BPartner_ID) "
            + " LEFT OUTER JOIN M_MatchPO m ON (l.C_OrderLine_ID=m.C_OrderLine_ID AND ");
        sql.Append(forInvoice ? "m.C_InvoiceLine_ID" : "m.M_InOutLine_ID");
        sql.Append(" IS NOT NULL)")
            .Append(" LEFT OUTER JOIN M_Product p ON (l.M_Product_ID=p.M_Product_ID)"
                + " LEFT OUTER JOIN C_Charge c ON (l.C_Charge_ID=c.C_Charge_ID)");
        if (Env.IsBaseLanguage(Env.GetCtx(), "C_UOM"))
        {
            sql.Append(" LEFT OUTER JOIN C_UOM uom ON (l.C_UOM_ID=uom.C_UOM_ID)");
        }
        else
        {
            sql.Append(" LEFT OUTER JOIN C_UOM_Trl uom ON (l.C_UOM_ID=uom.C_UOM_ID AND uom.AD_Language='")
                .Append(Env.GetAD_Language(Env.GetCtx())).Append("')");
        }

        //
        sql.Append(" WHERE l.C_Order_ID=? "                          //	#1
            + "GROUP BY l.QtyOrdered,CASE WHEN l.QtyOrdered=0 THEN 0 ELSE l.QtyEntered/l.QtyOrdered END, "
            + "l.C_UOM_ID,COALESCE(uom.UOMSymbol,uom.Name),po.VendorProductNo, "
            + "l.M_Product_ID,COALESCE(p.Name,c.Name), l.Line,l.C_OrderLine_ID "
            + "ORDER BY l.Line");
        //
        log.Finer(sql.ToString());
        try
        {
            using var statement = DB.PrepareStatement(sql.ToString(), new object?[] { cOrderId });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var line = new List<object?>();
                line.Add(false);                                    //	0-Selection
                var qtyOrdered = reader.GetDecimal(0);
                var multiplier = reader.GetDecimal(1);
                var qtyEntered = qtyOrdered * multiplier;
                line.Add(qtyEntered);                               //	1-Qty
                var pp = new KeyNamePair(
                    reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                    reader.IsDBNull(3) ? "" : reader.GetString(3).Trim());
                line.Add(pp);                                       //	2-UOM
                pp = new KeyNamePair(
                    reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                    reader.IsDBNull(5) ? "" : reader.GetString(5));
                line.Add(pp);                                       //	3-Product
                line.Add(reader.IsDBNull(6) ? null : reader.GetString(6)); //	4-VendorProductNo
                pp = new KeyNamePair(
                    reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                    reader.IsDBNull(8) ? "" : reader.GetString(8));
                line.Add(pp);                                       //	5-OrderLine
                line.Add(null);                                     //	6-Ship
                line.Add(null);                                     //	7-Invoice
                data.Add(line);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return data;
    }

    /// <summary>
    /// Shows the dialog — empty in Java (the concrete dialog shows itself) (Java <c>showWindow</c>).
    /// </summary>
    public void ShowWindow()
    {
    }

    /// <summary>
    /// Closes the dialog — empty in Java (Java <c>closeWindow</c>).
    /// </summary>
    public void CloseWindow()
    {
    }

    /// <summary>The tab of the dialog (Java <c>getGridTab</c>).</summary>
    /// <returns>the tab.</returns>
    public GridTab GetGridTab() => m_gridTab;

    /// <summary>
    /// The warehouse of the window's context (Java <c>getM_Warehouse_ID</c>).
    /// </summary>
    /// <returns>the warehouse id, or 0.</returns>
    public int GetM_Warehouse_ID() => GetContextAsInt(Env.GetCtx(), m_gridTab.GetWindowNo(), "M_Warehouse_ID");

    /// <summary>The dialog title (Java <c>getTitle</c>).</summary>
    /// <returns>the title, or <see langword="null"/>.</returns>
    public string? GetTitle() => m_title;

    /// <summary>Sets the dialog title (Java <c>setTitle</c>).</summary>
    /// <param name="title">the title.</param>
    public void SetTitle(string? title) => m_title = title;

    /// <summary>
    /// Builds a <c>TO_CHAR</c> expression for a column (the unported <c>DB.TO_CHAR</c>; Java throws
    /// <c>IllegalArgumentException</c> when a required parameter is missing, then delegates to the database).
    /// </summary>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="adLanguage">the language.</param>
    /// <returns>the SQL expression.</returns>
    private static string ToChar(string columnName, int displayType, string? adLanguage)
    {
        if (columnName.Length == 0 || adLanguage is null)
        {
            throw new ArgumentException("Required parameter missing");
        }

        //	Java: DB.TO_CHAR -> s_cc.getDatabase().TO_CHAR (a NullReferenceException when no connection is configured).
        return CConnection.Get().GetDatabase()!.TO_CHAR(columnName, displayType, adLanguage);
    }

    /// <summary>
    /// Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>, which the ported <see cref="Env"/> does not declare).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0.</returns>
    private int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }
}

#pragma warning restore CS0618
