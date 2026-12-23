using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Inbound &amp; outbound operation order (<c>WM_InOutBound</c>).
/// Reduced port of <c>org.eevolution.wms.model.MWMInOutBound</c>: only the members the ported
/// <see cref="Compiere.Freight.Model.Validator.Freight"/> validator uses are present (the Java class is 659 lines; its document workflow
/// and line/product logic is not ported).
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> constructors (by id / from a reader row), the generated <see cref="X_WM_InOutBound"/> accessors, the freight cost rule
/// constants (Java values from <c>X_WM_InOutBound</c>: <c>DELIVERYVIARULE_Shipper</c> "S", <c>FREIGHTCOSTRULE_Line</c> "L",
/// <c>FREIGHTCOSTRULE_Calculated</c> "C", <c>FREIGHTCOSTRULE_FreightIncluded</c> "I"), <see cref="GetLines(bool, string?)"/>,
/// <see cref="GetLines(string?, string?)"/> and the <see cref="GetM_Shipper"/> navigation substitute.</para>
/// <para><b>Not ported</b> (documented gap): <c>beforeSave</c>/<c>afterSave</c>, the document actions, <c>getLines(String, String)</c>'s
/// callers, <c>getDocumentInfo</c>, <c>createPDF</c>, weight/volume and the drop-ship logic; they need the rest of the WMS module.</para>
/// </remarks>
public class MWMInOutBound : X_WM_InOutBound
{
    /// <summary>Delivery via rule: shipper (Java <c>DELIVERYVIARULE_Shipper</c>).</summary>
    public const string DELIVERYVIARULE_Shipper = "S";

    /// <summary>Delivery via rule: delivery.</summary>
    public const string DELIVERYVIARULE_Delivery = "D";

    /// <summary>Freight cost rule: line (Java <c>FREIGHTCOSTRULE_Line</c>).</summary>
    public const string FREIGHTCOSTRULE_Line = "L";

    /// <summary>Freight cost rule: calculated.</summary>
    public const string FREIGHTCOSTRULE_Calculated = "C";

    /// <summary>Freight cost rule: freight included.</summary>
    public const string FREIGHTCOSTRULE_FreightIncluded = "I";

    private List<MWMInOutBoundLine>? inOutBoundLines;

    /// <summary>Loads an inbound/outbound order by ID (Java <c>MWMInOutBound(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="WM_InOutBound_ID">the order id.</param>
    /// <param name="trxName">the transaction.</param>
    public MWMInOutBound(IDictionary<string, object?> ctx, int WM_InOutBound_ID, string? trxName = null)
        : base(ctx, WM_InOutBound_ID, trxName)
    {
    }

    /// <summary>Creates an order from the current reader row (Java <c>MWMInOutBound(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MWMInOutBound(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>The shipper, loaded from <c>M_Shipper_ID</c> (Java <c>getM_Shipper()</c> navigation).</summary>
    /// <returns>the shipper, or <see langword="null"/>.</returns>
    public X_M_Shipper? GetM_Shipper() => M_Shipper_ID > 0 ? new X_M_Shipper(GetCtx(), M_Shipper_ID, Get_TrxName()) : null;

    /// <summary>Loads the lines (Java <c>getLines(boolean, String)</c>).</summary>
    /// <param name="requery">whether to re-query.</param>
    /// <param name="orderBy">optional order by column.</param>
    /// <returns>the lines.</returns>
    public List<MWMInOutBoundLine> GetLines(bool requery, string? orderBy)
    {
        _ = requery;
        var orderClause = string.IsNullOrEmpty(orderBy) ? "Line" : orderBy!;
        inOutBoundLines = GetLines(null, orderClause);
        return inOutBoundLines;
    }

    /// <summary>Loads the lines (Java <c>getLines(String, String)</c>).</summary>
    /// <param name="where">optional where clause appended to the order filter.</param>
    /// <param name="orderClause">the order by clause.</param>
    /// <returns>the lines.</returns>
    public List<MWMInOutBoundLine> GetLines(string? where, string? orderClause)
    {
        var whereClause = new System.Text.StringBuilder(MWMInOutBoundLine.COLUMNNAME_WM_InOutBound_ID).Append("=?");
        if (!string.IsNullOrEmpty(where))
        {
            _ = whereClause.Append(where);
        }

        if (string.IsNullOrEmpty(orderClause))
        {
            orderClause = MWMInOutBoundLine.COLUMNNAME_Line;
        }

        return new Query(GetCtx(), MWMInOutBoundLine.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(WM_InOutBound_ID)
            .SetOrderBy(orderClause)
            .List<MWMInOutBoundLine>();
    }
}
