using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Adempiere.Eevolution.Model;

/// <summary>
/// Distribution order (<c>DD_Order</c>).
/// Reduced port of <c>org.eevolution.distribution.model.MDDOrder</c>: only the members the ported
/// <see cref="Compiere.Freight.Model.Validator.Freight"/> validator uses are present (the Java class is 1181 lines: document workflow,
/// drop-ship, copy, PDF and reservation logic are not ported).
/// </summary>
/// <remarks>
/// <para><b>Ported:</b> constructors (by id / from a reader row), the generated <see cref="X_DD_Order"/> accessors, the freight cost rule
/// constants (<c>DELIVERYVIARULE_Shipper</c> "S", <c>FREIGHTCOSTRULE_Line</c> "L", <c>FREIGHTCOSTRULE_Calculated</c> "C",
/// <c>FREIGHTCOSTRULE_FreightIncluded</c> "I" - Java values from <c>X_C_Order</c>/<c>X_DD_Order</c>), <see cref="GetLines()"/>,
/// <see cref="GetLines(bool, string?)"/>, the navigation substitutes (<see cref="GetM_Shipper"/>, <see cref="GetC_BPartner_Location"/>),
/// and <c>GetC_Currency_ID()</c> which returns 0 exactly like Java's TODO stub (line 1164).</para>
/// <para><b>Not ported</b> (documented gap): <c>copyFrom</c>, <c>copyLinesFrom</c>, <c>beforeSave</c>/<c>afterSave</c>/<c>beforeDelete</c>,
/// <c>prepareIt</c>/<c>completeIt</c>/<c>voidIt</c>/<c>closeIt</c>/<c>reverseCorrectIt</c>/<c>reActivateIt</c> (the document actions),
/// <c>reserveStock</c>, <c>updateWeight</c>/<c>updateVolume</c>, <c>createDropShip</c>, <c>getDocumentInfo</c>, <c>createPDF</c>,
/// <c>renumberLines</c>, <c>getMovement</c> and the setters; they need the rest of the distribution module.</para>
/// </remarks>
public class MDDOrder : X_DD_Order
{
    /// <summary>Delivery via rule: shipper (Java <c>X_WM_InOutBound.DELIVERYVIARULE_Shipper</c>).</summary>
    public const string DELIVERYVIARULE_Shipper = "S";

    /// <summary>Freight cost rule: line (Java <c>FREIGHTCOSTRULE_Line</c>).</summary>
    public const string FREIGHTCOSTRULE_Line = "L";

    /// <summary>Freight cost rule: calculated (Java <c>FREIGHTCOSTRULE_Calculated</c>).</summary>
    public const string FREIGHTCOSTRULE_Calculated = "C";

    /// <summary>Freight cost rule: freight included (Java <c>FREIGHTCOSTRULE_FreightIncluded</c>).</summary>
    public const string FREIGHTCOSTRULE_FreightIncluded = "I";

    private List<MDDOrderLine>? orderLines;

    /// <summary>Loads a distribution order by ID (Java <c>MDDOrder(Properties, int, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="DD_Order_ID">the order id.</param>
    /// <param name="trxName">the transaction.</param>
    public MDDOrder(IDictionary<string, object?> ctx, int DD_Order_ID, string? trxName = null)
        : base(ctx, DD_Order_ID, trxName)
    {
    }

    /// <summary>Creates an order from the current reader row (Java <c>MDDOrder(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="rs">the reader row.</param>
    /// <param name="trxName">the transaction.</param>
    public MDDOrder(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Java's <c>getC_Currency_ID()</c> is a TODO stub that returns 0 (MDDOrder.java line 1164).</summary>
    /// <returns>0.</returns>
    public int GetC_Currency_ID() => 0;

    /// <summary>The shipper of the order, loaded from <c>M_Shipper_ID</c> (Java <c>getM_Shipper()</c> navigation).</summary>
    /// <returns>the shipper, or <see langword="null"/>.</returns>
    public X_M_Shipper? GetM_Shipper() => M_Shipper_ID > 0 ? new X_M_Shipper(GetCtx(), M_Shipper_ID, Get_TrxName()) : null;

    /// <summary>The business partner location, loaded from <c>C_BPartner_Location_ID</c> (Java <c>getC_BPartner_Location()</c>).</summary>
    /// <returns>the location, or <see langword="null"/>.</returns>
    public MBPartnerLocation? GetC_BPartner_Location()
        => C_BPartner_Location_ID > 0 ? new MBPartnerLocation(GetCtx(), C_BPartner_Location_ID, Get_TrxName()) : null;

    /// <summary>Loads the lines (Java <c>getLines(String, String)</c>).</summary>
    /// <param name="whereClause">the optional where clause.</param>
    /// <param name="orderClause">the order by clause.</param>
    /// <returns>the lines.</returns>
    public List<MDDOrderLine> GetLines(string? whereClause, string? orderClause)
    {
        var whereClauseFinal = new System.Text.StringBuilder(MDDOrderLine.COLUMNNAME_DD_Order_ID).Append("=?");
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = whereClauseFinal.Append(" AND (").Append(whereClause).Append(')');
        }

        return new Query(GetCtx(), MDDOrderLine.Table_Name, whereClauseFinal.ToString(), Get_TrxName())
            .SetParameters(DD_Order_ID)
            .SetOrderBy(orderClause)
            .List<MDDOrderLine>();
    }

    /// <summary>Loads the lines, optionally re-querying (Java <c>getLines(boolean, String)</c>).</summary>
    /// <param name="requery">whether to re-query.</param>
    /// <param name="orderBy">optional order by column.</param>
    /// <returns>the lines.</returns>
    public List<MDDOrderLine> GetLines(bool requery, string? orderBy)
    {
        if (orderLines is not null && !requery)
        {
            return orderLines;
        }

        var orderClause = string.IsNullOrEmpty(orderBy) ? "Line" : orderBy!;
        orderLines = GetLines(null, orderClause);
        return orderLines;
    }

    /// <summary>The lines of the order (Java <c>getLines()</c>).</summary>
    /// <returns>the lines.</returns>
    public List<MDDOrderLine> GetLines() => GetLines(false, null);
}
