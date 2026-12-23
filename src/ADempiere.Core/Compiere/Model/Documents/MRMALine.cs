using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// RMA Line Model.
/// Port of <c>org.compiere.model.MRMALine</c> (574 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>Env.ZERO</c>/<c>Env.ONE</c> → <c>0m</c>/<c>1m</c> (the port has no
/// <c>Env.ZERO</c>). Generated columns expose <see cref="decimal"/>? values, so every Java <c>BigDecimal</c>
/// comparison/arithmetic uses <c>?? 0m</c> at the point where the Java value is known to be non-null.</para>
/// <para>Absent-class substitutions (the Java class itself is present in this port; the referenced classes are
/// <see cref="MInOutLine"/>, <see cref="MInvoiceLine"/>, <see cref="MOrderLine"/>, <see cref="MCharge"/> and
/// <see cref="MTax"/>, all ported in this port and used with their ported API):</para>
/// <list type="bullet">
/// <item><c>Query.firstIdOnly()</c> does not exist in this port; <see cref="Query.GetIDsAsList"/> and its first
/// element reproduce it for the single-key <c>C_InvoiceLine</c> query.</item>
/// <item><c>PO.getAllIDs(Table, where, trx)</c> (MRMALine's own static helper) is replaced by
/// <see cref="Query.GetIDsAsList"/> over the same table and where clause.</item>
/// <item><c>DB.getSQLValueBD</c> → <see cref="DB.GetSQLValueBDEx"/> (the port only has the <c>Ex</c> overload).</item>
/// <item><c>MCharge.getChargeAmt()</c> is not a method in the ported <see cref="MCharge"/>;
/// the generated <see cref="X_C_Charge.ChargeAmt"/> property is read instead.</item>
/// <item><c>MInOutLine</c>'s getters: Java's generated getters for the project phase/task, user 1-4,
/// attribute-set instance, locator, product and UOM are read through the generated <c>X_M_InOutLine</c>
/// properties, while the four overridden Java getters (<c>getC_Project_ID</c>, <c>getC_Activity_ID</c>,
/// <c>getC_Campaign_ID</c>, <c>getAD_OrgTrx_ID</c>) use the ported <see cref="MInOutLine"/> methods of the same
/// name.</item>
/// <item>The tax-exempt query uses <c>SYSDATE</c> in Java. The port substitutes <c>SYSDATE</c> on Oracle and
/// <c>CURRENT_DATE</c> (supported by both Oracle and PostgreSQL) elsewhere, so the statement also runs on the
/// PostgreSQL targets of this port.</item>
/// </list>
/// <para>Generated-base surrogates: <c>X_M_RMALine</c> exposes <c>M_RMA_ID</c> and <c>M_RMALine_ID</c> as
/// getter-only properties, so the Java <c>setM_RMA_ID</c> setter is provided here as
/// <see cref="SetM_RMA_ID"/> (writing the column through <c>Set_ValueOfColumn</c>). Java overrides
/// <c>setM_InOutLine_ID</c> to drop the cached shipment line; C# properties cannot be overridden, so the same is
/// provided as <see cref="SetM_InOutLine_ID"/> and callers must use it instead of the property setter.</para>
/// <para>Omitted Java members: none; the class has no dependency on an absent type.</para>
/// </remarks>
public class MRMALine : X_M_RMALine
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRMALine));

    /// <summary>Shipment Line.</summary>
    private MInOutLine? m_ioLine;

    /// <summary>Parent.</summary>
    private MRMA? m_parent;

    /// <summary>Currency precision of the pricing line.</summary>
    private int precision;

    /// <summary>Tax id of the pricing line (tax exempt for a charge line).</summary>
    private int taxId;

    /// <summary>Unit amount of the pricing line.</summary>
    private decimal unitAmount;

    /// <summary>Original invoiced/delivered quantity of the pricing line.</summary>
    private decimal originalQty;

    /// <summary>Standard Constructor.</summary>
    public MRMALine(IDictionary<string, object?> ctx, int M_RMALine_ID, string? trxName)
        : base(ctx, M_RMALine_ID, trxName)
    {
        if (M_RMALine_ID == 0)
        {
            Qty = 1m;
            QtyDelivered = 1m;
        }

        Init();
    }

    /// <summary>Load Constructor.</summary>
    public MRMALine(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
        Init();
    }

    /// <summary>Sets the RMA header id (Java <c>setM_RMA_ID</c>; the generated property is getter-only).</summary>
    public void SetM_RMA_ID(int mRmaId) => Set_ValueOfColumn(COLUMNNAME_M_RMA_ID, mRmaId);

    /// <summary>Initialise the parameters that are required (Java <c>init</c>).</summary>
    private void Init()
    {
        if (C_Charge_ID != 0)
        {
            // Retrieve tax Exempt
            var sql = "SELECT C_Tax_ID FROM C_Tax WHERE AD_Client_ID=? AND IsActive='Y' "
                      + "AND IsTaxExempt='Y' AND ValidFrom < " + (DB.IsOracle() ? "SYSDATE" : "CURRENT_DATE")
                      + " ORDER BY IsDefault DESC";

            // Set tax for charge as exempt
            taxId = DB.GetSQLValueEx(null, sql, Env.GetAD_Client_ID(GetCtx()));
            m_ioLine = null;
        }
        else
        {
            GetShipLine();
        }

        if (m_ioLine is not null)
        {
            // Get pricing details (Based on invoice if found, on order otherwise)
            //   --> m_ioLine.isInvoiced just work for sales orders - so it doesn't work for purchases
            if (GetInvoiceLineId() != 0)
            {
                var invoiceLine = new MInvoiceLine(GetCtx(), GetInvoiceLineId(), Get_TrxName());
                precision = invoiceLine.getPrecision();
                unitAmount = invoiceLine.PriceEntered ?? 0m;
                originalQty = invoiceLine.QtyInvoiced ?? 0m;
                taxId = invoiceLine.C_Tax_ID;
            }
            else if (m_ioLine.C_OrderLine_ID != 0)
            {
                var orderLine = new MOrderLine(GetCtx(), m_ioLine.C_OrderLine_ID, Get_TrxName());
                precision = orderLine.getPrecision();
                unitAmount = orderLine.PriceEntered ?? 0m;
                originalQty = orderLine.QtyDelivered ?? 0m;
                taxId = orderLine.C_Tax_ID;
            }
            else
            {
                throw new InvalidOperationException(
                    "No Invoice/Order line found the Shipment/Receipt line associated");
            }
        }
        else if (C_Charge_ID != 0)
        {
            var charge = MCharge.Get(GetCtx(), C_Charge_ID);
            unitAmount = charge!.ChargeAmt ?? 0m;
        }
    }

    /// <summary>Get Parent.</summary>
    public MRMA GetParent()
    {
        if (m_parent is null)
        {
            m_parent = new MRMA(GetCtx(), M_RMA_ID, Get_TrxName());
        }

        return m_parent;
    }

    /// <summary>Set M_InOutLine_ID (Java override; also drops the cached shipment line).</summary>
    public void SetM_InOutLine_ID(int M_InOutLine_ID)
    {
        this.M_InOutLine_ID = M_InOutLine_ID;
        m_ioLine = null;
    }

    /// <summary>Get Ship Line.</summary>
    public MInOutLine? GetShipLine()
    {
        if ((m_ioLine is null || Is_ValueChanged(COLUMNNAME_M_InOutLine_ID)) && M_InOutLine_ID != 0)
        {
            m_ioLine = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
        }

        return m_ioLine;
    }

    /// <summary>Retrieves the invoice line id associated with the Shipment/Receipt Line.</summary>
    private int GetInvoiceLineId()
    {
        var invoiceLineIds = new Query(GetCtx(), X_C_InvoiceLine.Table_Name, "M_InOutLine_ID=?", Get_TrxName())
            .SetParameters(M_InOutLine_ID)
            .GetIDsAsList();
        var invoiceLine_ID = invoiceLineIds.Count > 0 ? invoiceLineIds[0] : 0;
        return invoiceLine_ID <= 0 ? 0 : invoiceLine_ID;
    }

    /// <summary>Calculates the unit amount for the product/charge.</summary>
    public decimal GetUnitAmt() => unitAmount;

    /// <summary>Get Total Amt for the line including tax.</summary>
    public decimal GetTotalAmt()
    {
        var totalAmt = 0m;
        var taxAmt = 0m;

        if ((Qty ?? 0m) != 0m && (Amt ?? 0m) != 0m)
        {
            totalAmt = (Qty ?? 0m) * (Amt ?? 0m);
            if (!GetParent().IsTaxIncluded())
            {
                var tax = MTax.Get(GetCtx(), taxId);
                taxAmt = tax.CalculateTax((Qty ?? 0m) * unitAmount, GetParent().IsTaxIncluded(), precision);
            }
        }

        totalAmt += taxAmt;
        return totalAmt;
    }

    /// <summary>Get whether the Ship line has been invoiced.</summary>
    public bool IsShipLineInvoiced() => GetInvoiceLineId() != 0;

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord && GetParent().IsComplete())
        {
            Log.SaveError("ParentComplete", Msg.Translate(GetCtx(), "M_RMA"));
            return false;
        }

        if (M_InOutLine_ID == 0 && C_Charge_ID == 0)
        {
            Log.SaveError("FillShipLineOrCharge", "");
            return false;
        }

        if (M_InOutLine_ID != 0 && C_Charge_ID != 0)
        {
            Log.SaveError("JustShipLineOrCharge", "");
            return false;
        }

        Init();
        if (m_ioLine is not null)
        {
            if (!CheckQty())
            {
                Log.SaveError("AmtReturned>Shipped", "");
                return false;
            }

            if (newRecord || Is_ValueChanged(COLUMNNAME_M_InOutLine_ID))
            {
                var whereClause = "M_RMA_ID=" + M_RMA_ID + " AND M_InOutLine_ID=" + M_InOutLine_ID
                                  + " AND M_RMALine_ID!=" + M_RMALine_ID;

                var lineIds = new Query(GetCtx(), X_M_RMALine.Table_Name, whereClause, Get_TrxName())
                    .GetIDsAsList();

                if (lineIds.Count > 0)
                {
                    Log.SaveError("InOutLineAlreadyEntered", "");
                    return false;
                }
            }
        }

        // Set default amount for charge and qty
        if (C_Charge_ID != 0 && (Qty ?? 0m) <= 0m)
        {
            if ((Qty ?? 0m) == 0m)
            {
                Qty = 1m;
            }

            if ((Amt ?? 0m) == 0m)
            {
                Amt = GetUnitAmt();
            }
        }

        // Set amount for products
        if (M_InOutLine_ID != 0)
        {
            Amt = GetUnitAmt();

            if (newRecord && (Qty ?? 0m) == 0m)
            {
                Qty = originalQty;
            }
        }

        LineNetAmt = GetTotalAmt();

        return true;
    }

    /// <summary>Check the returned quantity against the shipment line and the already processed RMA lines.</summary>
    public bool CheckQty()
    {
        var movementQty = m_ioLine!.GetMovementQty() ?? 0m;
        if (movementQty < (Qty ?? 0m))
        {
            return false;
        }

        var totalQty = DB.GetSQLValueBDEx(Get_TrxName(),
                            "SELECT SUM(Qty) FROM M_RMALine rl JOIN M_RMA r ON (r.M_RMA_ID = rl.M_RMA_ID)"
                            + " WHERE M_InOutLine_ID = ? AND M_RMALine_ID != ? AND r.Processed = 'Y'"
                            + " AND r.DocStatus IN ('CO','CL')",
                            M_InOutLine_ID, M_RMALine_ID)
                        ?? 0m;
        totalQty += Qty ?? 0m;
        if (movementQty < totalQty)
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeaderAmt();
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateHeaderAmt();
    }

    /// <summary>Update Amount on Header.</summary>
    private bool UpdateHeaderAmt()
    {
        // Update header only if the document is not processed
        if (Processed == "Y" && !Is_ValueChanged(COLUMNNAME_Processed))
        {
            return true;
        }

        //	Update RMA Header
        const string Sql = "UPDATE M_RMA "
                           + " SET Amt="
                           + "(SELECT COALESCE(SUM(LineNetAmt),0) FROM M_RMALine WHERE M_RMA.M_RMA_ID=M_RMALine.M_RMA_ID) "
                           + "WHERE M_RMA_ID=?";
        var no = DB.ExecuteUpdateEx(Sql, new object?[] { M_RMA_ID }, Get_TrxName());
        if (no != 1)
        {
            Log.Warning("(1) #" + no);
        }

        m_parent = null;

        return no == 1;
    }

    /// <summary>Add to Description.</summary>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    }

    /// <summary>Get precision. Based on Invoice if the shipment was invoiced, on Order otherwise.</summary>
    public int GetPrecision() => precision;

    /// <summary>
    /// Get UOM. Based on Shipment line if present; default to Each (100) for charge.
    /// </summary>
    public int GetC_UOM_ID()
    {
        if (m_ioLine is null) // Charge
        {
            return 100; // Each
        }

        return m_ioLine.C_UOM_ID;
    }

    /// <summary>Get Product. Returns 0 for a charge-based line.</summary>
    public int GetM_Product_ID()
    {
        if (C_Charge_ID != 0)
        {
            return 0;
        }

        if (m_ioLine is null)
        {
            return 0;
        }

        return m_ioLine.M_Product_ID;
    }

    /// <summary>Get Project. Returns 0 for a charge-based line.</summary>
    public int GetC_Project_ID() => m_ioLine is null ? 0 : m_ioLine.GetC_Project_ID();

    /// <summary>Get Project Phase. Returns 0 for a charge-based line.</summary>
    public int GetC_ProjectPhase_ID() => m_ioLine is null ? 0 : m_ioLine.C_ProjectPhase_ID;

    /// <summary>Get Project Task. Returns 0 for a charge-based line.</summary>
    public int GetC_ProjectTask_ID() => m_ioLine is null ? 0 : m_ioLine.C_ProjectTask_ID;

    /// <summary>Get Activity. Returns 0 for a charge-based line.</summary>
    public int GetC_Activity_ID() => m_ioLine is null ? 0 : m_ioLine.GetC_Activity_ID();

    /// <summary>Get Campaign. Returns 0 for a charge-based line.</summary>
    public int GetC_Campaign_ID() => m_ioLine is null ? 0 : m_ioLine.GetC_Campaign_ID();

    /// <summary>Get Org Trx. Returns 0 for a charge-based line.</summary>
    public int GetAD_OrgTrx_ID() => m_ioLine is null ? 0 : m_ioLine.GetAD_OrgTrx_ID();

    /// <summary>Get User1. Returns 0 for a charge-based line.</summary>
    public int GetUser1_ID() => m_ioLine is null ? 0 : m_ioLine.User1_ID;

    /// <summary>Get User2. Returns 0 for a charge-based line.</summary>
    public int GetUser2_ID() => m_ioLine is null ? 0 : m_ioLine.User2_ID;

    /// <summary>Get User3. Returns 0 for a charge-based line.</summary>
    public int GetUser3_ID() => m_ioLine is null ? 0 : m_ioLine.User3_ID;

    /// <summary>Get User4. Returns 0 for a charge-based line.</summary>
    public int GetUser4_ID() => m_ioLine is null ? 0 : m_ioLine.User4_ID;

    /// <summary>Get Attribute Set Instance. Returns 0 for a charge-based line.</summary>
    public int GetM_AttributeSetInstance_ID() => m_ioLine is null ? 0 : m_ioLine.M_AttributeSetInstance_ID;

    /// <summary>Get Locator. Returns 0 for a charge-based line.</summary>
    public int GetM_Locator_ID() => m_ioLine is null ? 0 : m_ioLine.M_Locator_ID;

    /// <summary>Get Tax. Based on Invoice/Order line and tax exempt for a charge-based line.</summary>
    public int GetC_Tax_ID() => taxId;
}
