using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Product Warehouse Availability and Price Model.
/// Line-for-line port of <c>org.compiere.model.MWarehousePrice</c> (249 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// <para>The ownership (client, org) is determined by the warehouse; active is determined by whether the product is
/// discontinued (the product/price/warehouse need to be active); created is determined by the price list version.</para>
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>SQL</b>: <c>DB.prepareStatement(sql, trxName)</c> plus <c>setInt</c>/<c>setString</c> and
/// <c>executeQuery</c> is the ported <see cref="DB.PrepareStatement(string, string?)"/> overload with a positional
/// parameter list and <see cref="SqlStatement.ExecuteReader"/>; the Java <c>finally</c>-style second <c>close()</c>
/// block collapses into the <c>using</c> scope (same effect).</description></item>
/// <item><description><b><c>MRole</c></b>: <c>MRole.getDefault().addAccessSQL(sql, "RV_WarehousePrice",
/// MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)</c> is the ported <see cref="MRole.GetDefault()"/> and
/// <see cref="MRole.AddAccessSQL(string, string, bool, bool)"/> with the same two constant flags.</description></item>
/// <item><description><b><c>PO.getFindParameter</c></b> is the ported protected <see cref="GetFindParameter(string?)"/>
/// (same escaping); <c>StringBuffer</c>/<c>StringBuilder</c> and Java's <c>String.length()</c>/<c>isEmpty</c> checks are
/// the C# <see cref="StringBuilder.Length"/> and <see cref="string.IsNullOrEmpty(string?)"/>.</description></item>
/// <item><description><b>Generated row</b>: <see cref="X_RV_WarehousePrice"/> supplies the column properties
/// (<c>QtyAvailable</c>, <c>M_PriceList_Version_ID</c>, ...); <c>getQtyAvailable().signum()</c> is
/// <see cref="Math.Sign(decimal)"/> over <c>(value ?? 0m)</c> so no <c>.Value</c> is taken. <c>MPriceList</c>,
/// <c>MPriceListVersion</c>, <c>MBPartner</c> and <c>MProduct</c> are the ported models (same tables).</description></item>
/// <item><description><b>Logger</b>: the static <c>s_log</c> is the same per-type <see cref="CLogger"/>.
/// <c>serialVersionUID</c> does not exist in C#.</description></item>
/// </list>
/// <para>No Java member was omitted (both <c>find</c> overloads, <c>get</c>, the load constructor and <c>isAvailable</c>
/// are ported).</para>
/// </remarks>
public class MWarehousePrice : X_RV_WarehousePrice
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MWarehousePrice));

    /// <summary>
    /// Find Products in Warehouse with Price.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_PriceList_Version_ID">mandatory price list version.</param>
    /// <param name="M_Warehouse_ID">mandatory warehouse.</param>
    /// <param name="Value">optional value.</param>
    /// <param name="Name">optional name.</param>
    /// <param name="UPC">optional full match upc.</param>
    /// <param name="SKU">optional full match sku.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>array of product prices and warehouse availability.</returns>
    public static MWarehousePrice[] Find(IDictionary<string, object?> ctx,
        int M_PriceList_Version_ID, int M_Warehouse_ID,
        string? Value, string? Name, string? UPC, string? SKU, string? trxName)
    {
        var sql = new StringBuilder("SELECT * FROM RV_WarehousePrice "
            + "WHERE M_PriceList_Version_ID=? AND M_Warehouse_ID=?");
        var sb = new StringBuilder();
        Value = GetFindParameter(Value);
        if (Value != null)
        {
            sb.Append("UPPER(Value) LIKE ?");
        }

        Name = GetFindParameter(Name);
        if (Name != null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(Name) LIKE ?");
        }

        if (UPC != null && UPC.Length > 0)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPC=?");
        }

        if (SKU != null && SKU.Length > 0)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("SKU=?");
        }

        if (sb.Length > 0)
        {
            sql.Append(" AND (").Append(sb).Append(")");
        }

        sql.Append(" ORDER BY Value");
        //
        var finalSQL = MRole.GetDefault().AddAccessSQL(sql.ToString(),
            "RV_WarehousePrice", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        s_log.Fine("find - M_PriceList_Version_ID=" + M_PriceList_Version_ID
            + ", M_Warehouse_ID=" + M_Warehouse_ID
            + " - " + finalSQL);
        var list = new List<MWarehousePrice>();
        try
        {
            var parameters = new List<object?> { M_PriceList_Version_ID, M_Warehouse_ID };
            if (Value != null)
            {
                parameters.Add(Value);
            }

            if (Name != null)
            {
                parameters.Add(Name);
            }

            if (UPC != null && UPC.Length > 0)
            {
                parameters.Add(UPC);
            }

            if (SKU != null && SKU.Length > 0)
            {
                parameters.Add(SKU);
            }

            using var pstmt = DB.PrepareStatement(finalSQL, parameters, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MWarehousePrice(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, finalSQL, e);
        }

        //
        s_log.Fine("find - #" + list.Count);
        return list.ToArray();
    }

    /// <summary>
    /// Find Products in Warehouse with Price for customer.
    /// </summary>
    /// <param name="bPartner">business partner.</param>
    /// <param name="IsSOTrx">if true SO.</param>
    /// <param name="valid">the date the price must be valid.</param>
    /// <param name="M_Warehouse_ID">mandatory warehouse.</param>
    /// <param name="Value">optional value.</param>
    /// <param name="Name">optional name.</param>
    /// <param name="UPC">optional upc.</param>
    /// <param name="SKU">optional sku.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>array of product prices and warehouse availability or null.</returns>
    public static MWarehousePrice[]? Find(MBPartner bPartner,
        bool IsSOTrx, DateTime? valid, int M_Warehouse_ID,
        string? Value, string? Name, string? UPC, string? SKU, string? trxName)
    {
        var M_PriceList_ID = IsSOTrx ? bPartner.M_PriceList_ID : bPartner.PO_PriceList_ID;
        MPriceList? pl;
        if (M_PriceList_ID == 0)
        {
            pl = MPriceList.GetDefault(bPartner.GetCtx(), IsSOTrx);
        }
        else
        {
            pl = MPriceList.Get(bPartner.GetCtx(), M_PriceList_ID, trxName);
        }

        if (pl == null)
        {
            s_log.Severe("No PriceList found");
            return null;
        }

        var plv = pl.GetPriceListVersion(valid);
        if (plv == null)
        {
            s_log.Severe("No PriceListVersion found for M_PriceList_ID=" + pl.M_PriceList_ID);
            return null;
        }

        //
        return Find(bPartner.GetCtx(), plv.M_PriceList_Version_ID, M_Warehouse_ID,
            Value, Name, UPC, SKU, trxName);
    }

    /// <summary>
    /// Get MWarehouse Price.
    /// </summary>
    /// <param name="product">product.</param>
    /// <param name="M_PriceList_Version_ID">price list version.</param>
    /// <param name="M_Warehouse_ID">warehouse.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>warehouse price or <see langword="null"/>.</returns>
    public static MWarehousePrice? Get(MProduct product,
        int M_PriceList_Version_ID, int M_Warehouse_ID, string? trxName)
    {
        MWarehousePrice? retValue = null;
        var sql = "SELECT * FROM RV_WarehousePrice "
            + "WHERE M_Product_ID=? AND M_PriceList_Version_ID=? AND M_Warehouse_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                [product.M_Product_ID, M_PriceList_Version_ID, M_Warehouse_ID], trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MWarehousePrice(product.GetCtx(), rs, trxName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return retValue;
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MWarehousePrice(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Whether the product is available.
    /// </summary>
    /// <returns>true if available qty greater than 0.</returns>
    public bool IsAvailable()
    {
        return Math.Sign(QtyAvailable ?? 0m) == 1;    //	> 0
    }
}
