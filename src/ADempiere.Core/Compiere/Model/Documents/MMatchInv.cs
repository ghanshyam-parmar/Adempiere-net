using Adempiere.Core.Domains.Models;
using Adempiere.Engine;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model.Documents;

/// <summary>
/// Match Invoice (Receipt&lt;&gt;Invoice) Model.
/// Accounting: - Not Invoiced Receipts (relief) - IPV.
/// Line-for-line port of <c>org.compiere.model.MMatchInv</c> (586 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuilder</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>PreparedStatement</c>/<c>ResultSet</c> in <c>deleteMatchInvCostDetail</c>
/// via <c>DB.PrepareStatement</c> / <c>using</c>; <c>ArrayList</c> → <see cref="List{T}"/>.</para>
/// <para>Java implements <c>IDocumentLine</c>; the port implements the same contract. The Java overrides of generated
/// getters/setters follow the sibling document classes: the getter-only <c>X_M_MatchInv</c> columns used by this class
/// (<c>C_InvoiceLine_ID</c>, <c>M_InOutLine_ID</c>, <c>M_Product_ID</c>, <c>Qty</c>, <c>DateTrx</c>, <c>Posted</c>,
/// <c>Processed</c>) get public <c>Set…</c> methods (through <c>PO.Set_ValueOfColumn</c>), and
/// <c>M_AttributeSetInstance_ID</c> is a hiding property because <see cref="IDocumentLine"/> requires a setter.
/// <c>C_DocType_ID</c>, <c>DateAcct</c>, <c>Description</c>, <c>DocumentNo</c>, <c>Processing</c> and <c>Reversal_ID</c>
/// are writable generated properties and are used directly.</para>
/// <para>Absent classes / unported members and their substitutions:</para>
/// <list type="bullet">
/// <item><c>MDocType.DOCBASETYPE_MatchInvoice</c> is not emitted by the domain generator, so the Java value
/// <c>"MXI"</c> is declared here as a private constant (the same value <c>Adempiere.Engine.CostEngine</c> uses).</item>
/// <item><c>MTransaction</c> is not ported. <c>MTransaction.getByInOutLine(MInOutLine)</c> is reproduced by
/// <see cref="GetByInOutLine"/> + <see cref="GetTransaction"/>, which use the generated
/// <see cref="X_M_Transaction"/> together with the ported <see cref="MInOutLineMA.Get"/>; the Java M_Transaction
/// queries themselves are kept verbatim.</item>
/// <item>Java's PO navigation properties <c>getC_InvoiceLine()</c>/<c>getM_InOutLine()</c> become the private loads
/// <see cref="GetC_InvoiceLine"/> / <see cref="GetM_InOutLine"/> (null for a zero id, like <c>MTable.getPO(0)</c>).</item>
/// <item><c>MInvoice</c>/<c>MInvoiceLine</c> are used through their Java-faithful constructors
/// (<c>MInvoiceLine(ctx, id, trxName)</c>, <c>MInvoice(ctx, id, trxName)</c>) and their generated column properties
/// only. Java's <c>invoiceLine.getParent().getC_DocType().getDocBaseType()</c> is therefore written as an
/// <c>MInvoice</c> load plus <c>MDocType.Get(ctx, invoice.C_DocType_ID).DocBaseType</c>.</item>
/// <item><c>MPeriod</c>/<c>MFactAcct</c> and the costing classes used by <c>deleteMatchInvCostDetail</c>
/// (<c>MAcctSchema</c>, <c>MProduct</c>, <c>MCostElement</c>, <c>MCostType</c>, <c>MCostDetail</c>) are ported and used
/// unchanged.</item>
/// <item>In <c>deleteMatchInvCostDetail</c> Java computes the normalized <c>Org_ID</c>/<c>M_ASI_ID</c> from the
/// product's costing level and then never reads them (the only consumer is the commented-out accounting block), so
/// that dead block is kept as a comment instead of producing unused locals.</item>
/// <item>Java arithmetic on nullable <c>BigDecimal</c> columns is coalesced with <c>?? 0m</c> where Java would have
/// thrown a NullPointerException (sibling-port convention).</item>
/// <item>Flags: Java <c>setPosted(false)</c>/<c>setProcessed(false)</c>/<c>setProcessed(true)</c> become the
/// <c>"Y"</c>/<c>"N"</c> column values through <c>Set_ValueNoCheck</c> on this instance; cross-instance writes in
/// <c>reverseIt</c> use the public <c>Set_ValueOfColumn</c>.</item>
/// <item><c>MDocType.getDocType(…)</c> → <c>MDocType.GetDocType(…)</c>.</item>
/// <item>Java declares a static <c>s_log</c> logger that the Java class never references; it is omitted here because
/// the port does not allow unused members.</item>
/// </list>
/// </remarks>
public class MMatchInv : X_M_MatchInv, IDocumentLine
{
    /// <summary>Document base type MatchInvoice (Java <c>MDocType.DOCBASETYPE_MatchInvoice</c>, not emitted by the
    /// generator).</summary>
    private const string DOCBASETYPE_MatchInvoice = "MXI";

    /// <summary>
    /// Get Match Inv list.
    /// </summary>
    /// <param name="inOutLine">Shipment/receipt line.</param>
    /// <returns>Match Inv list entities.</returns>
    public static List<MMatchInv> GetInOutLine(MInOutLine inOutLine)
    {
        return new Query(inOutLine.GetCtx(), Table_Name, COLUMNNAME_M_InOutLine_ID + "=?", inOutLine.Get_TrxName())
            .SetParameters(inOutLine.M_InOutLine_ID)
            .List<MMatchInv>();
    } //	GetInOutLine

    /// <summary>
    /// Get InOut-Invoice Matches.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_InOutLine_ID">Shipment.</param>
    /// <param name="C_InvoiceLine_ID">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    public static MMatchInv[] Get(IDictionary<string, object?> ctx, int M_InOutLine_ID, int C_InvoiceLine_ID,
        string? trxName)
    {
        if (M_InOutLine_ID <= 0 || C_InvoiceLine_ID <= 0)
        {
            return [];
        }

        //
        const string WhereClause = "M_InOutLine_ID=? AND C_InvoiceLine_ID=?";
        var list = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(M_InOutLine_ID, C_InvoiceLine_ID)
            .List<MMatchInv>();
        return [.. list];
    } //	Get

    // MZ Goodwill
    /// <summary>
    /// Get Inv Matches for InvoiceLine.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_InvoiceLine_ID">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    public static MMatchInv[] GetInvoiceLine(IDictionary<string, object?> ctx, int C_InvoiceLine_ID, string? trxName)
    {
        if (C_InvoiceLine_ID <= 0)
        {
            return [];
        }

        //
        const string WhereClause = "C_InvoiceLine_ID=?";
        var list = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(C_InvoiceLine_ID)
            .List<MMatchInv>();
        return [.. list];
    } //	GetInvoiceLine
      // end MZ

    /// <summary>
    /// Get Inv Matches for InOut.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_InOut_ID">Shipment.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    [Obsolete("Deprecated in Java.")]
    public static MMatchInv[] GetInOut(IDictionary<string, object?> ctx, int M_InOut_ID, string? trxName)
    {
        if (M_InOut_ID <= 0)
        {
            return [];
        }

        //
        const string WhereClause = "EXISTS (SELECT 1 FROM M_InOutLine l"
                                   + " WHERE M_MatchInv.M_InOutLine_ID=l.M_InOutLine_ID AND l.M_InOut_ID=?)";
        var list = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(M_InOut_ID)
            .List<MMatchInv>();
        return [.. list];
    } //	GetInOut

    /// <summary>
    /// Get Match Invoice based on InOut Id.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="inOutId">Receipt.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Matches.</returns>
    public static List<MMatchInv> GetByInOut(IDictionary<string, object?> ctx, int inOutId, string? trxName)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append(
            "Reversal_ID IS NULL AND EXISTS (SELECT 1 FROM M_InOutLine l WHERE M_MatchInv.M_InOutLine_ID=l.M_InOutLine_ID AND l.M_InOut_ID=?)");
        return new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetParameters(inOutId)
            .SetClient_ID()
            .List<MMatchInv>();
    }

    /// <summary>
    /// Get Inv Matches for Invoice.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Invoice_ID">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Array of matches.</returns>
    public static MMatchInv[] GetInvoice(IDictionary<string, object?> ctx, int C_Invoice_ID, string? trxName)
    {
        if (C_Invoice_ID == 0)
        {
            return [];
        }

        //
        const string WhereClause = " EXISTS (SELECT 1 FROM C_InvoiceLine il"
                                   + " WHERE M_MatchInv.C_InvoiceLine_ID=il.C_InvoiceLine_ID AND il.C_Invoice_ID=?)";
        var list = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(C_Invoice_ID)
            .List<MMatchInv>();
        return [.. list];
    } //	GetInvoice

    /// <summary>
    /// Get Match Invoice Based on Invoice Id.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="invoiceId">Invoice.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Matches.</returns>
    public static List<MMatchInv> GetByInvoiceId(IDictionary<string, object?> ctx, int invoiceId, string? trxName)
    {
        var whereClause = new System.Text.StringBuilder();
        whereClause.Append(
            "Reversal_ID IS NULL AND EXISTS (SELECT 1 FROM C_InvoiceLine il WHERE M_MatchInv.C_InvoiceLine_ID=il.C_InvoiceLine_ID AND il.C_Invoice_ID=?)");
        return new Query(ctx, Table_Name, whereClause.ToString(), trxName)
            .SetClient_ID()
            .SetParameters(invoiceId)
            .List<MMatchInv>();
    } //	GetInvoice

    /**************************************************************************
     * Standard Constructor.
     * @param ctx context
     * @param M_MatchInv_ID id
     * @param trxName transaction
     **************************************************************************/
    public MMatchInv(IDictionary<string, object?> ctx, int M_MatchInv_ID, string? trxName = null)
        : base(ctx, M_MatchInv_ID, trxName)
    {
        if (M_MatchInv_ID == 0)
        {
            //	setDateTrx (new Timestamp(System.currentTimeMillis()));
            //	setC_InvoiceLine_ID (0);
            //	setM_InOutLine_ID (0);
            //	setM_Product_ID (0);
            M_AttributeSetInstance_ID = 0;
            //	setQty (Env.ZERO);
            SetPosted(false);
            SetProcessed(false);
            Processing = "N";
        }
    } //	MMatchInv

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MMatchInv(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    } //	MMatchInv

    /// <summary>
    /// Invoice Line Constructor.
    /// </summary>
    /// <param name="invoiceLine">Invoice line.</param>
    /// <param name="dateTrx">Optional date.</param>
    /// <param name="qty">Matched quantity.</param>
    public MMatchInv(MInvoiceLine invoiceLine, DateTime? dateTrx, decimal? qty)
        : this(invoiceLine.GetCtx(), 0, invoiceLine.Get_TrxName())
    {
        SetClientOrg(invoiceLine);
        SetC_InvoiceLine_ID(invoiceLine.C_InvoiceLine_ID);
        SetM_InOutLine_ID(invoiceLine.M_InOutLine_ID);
        if (dateTrx is not null)
        {
            SetDateTrx(dateTrx);
            DateAcct = dateTrx;
        }

        SetM_Product_ID(invoiceLine.M_Product_ID);
        M_AttributeSetInstance_ID = invoiceLine.M_AttributeSetInstance_ID;
        SetQty(qty);
        SetProcessed(true); //	auto
    } //	MMatchInv

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_DocType_ID == 0)
        {
            C_DocType_ID = MDocType.GetDocType(DOCBASETYPE_MatchInvoice, GetAD_Org_ID());
        }

        //	Set Trx Date
        if (DateTrx is null)
        {
            SetDateTrx(DateTime.Now);
        }

        //	Set Acct Date
        if (DateAcct is null)
        {
            var ts = GetNewerDateAcct();
            if (ts is null)
            {
                ts = DateTrx;
            }

            DateAcct = ts;
        }

        if (M_AttributeSetInstance_ID == 0 && M_InOutLine_ID != 0)
        {
            var iol = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
            M_AttributeSetInstance_ID = iol.M_AttributeSetInstance_ID;
        }

        return true;
    } //	BeforeSave

    /// <summary>
    /// After Save. Set Order Qty Delivered/Invoiced.
    /// </summary>
    /// <param name="newRecord">New.</param>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (success && newRecord)
        {
            var inOutLine = GetM_InOutLine()!;
            /*MOrderLine orderLine = (MOrderLine) inOutLine.getC_OrderLine();
            if (getC_InvoiceLine_ID() != 0)                        //	first time
                orderLine.setQtyInvoiced(orderLine.getQtyInvoiced().add(getQty()));
            else //	if (getC_InvoiceLine_ID() == 0)				//	set to 0
                orderLine.setQtyInvoiced(orderLine.getQtyInvoiced().subtract(getQty()));
            orderLine.setDateInvoiced(getDateTrx());    //	overwrite=last
            orderLine.saveEx();*/
            foreach (var trx in GetByInOutLine(inOutLine))
            {
                CostEngineFactory.GetCostEngine(GetAD_Client_ID()).CreateCostDetail(trx, this);
            }
        }

        //
        return success;
    } //	AfterSave

    /// <summary>
    /// Get the Date Acct from shipment.
    /// </summary>
    /// <returns>Date or <see langword="null"/>.</returns>
    public DateTime? GetNewerDateAcct()
    {
        const string Sql = "SELECT io.DateAcct "
                           + "FROM M_InOutLine iol"
                           + " INNER JOIN M_InOut io ON (io.M_InOut_ID=iol.M_InOut_ID) "
                           + "WHERE iol.M_InOutLine_ID=?";
        var shipDate = DB.GetSQLValueTS(Get_TrxName(), Sql, new object?[] { M_InOutLine_ID });
        return shipDate;
    } //	GetNewerDateAcct

    /// <summary>
    /// Before Delete.
    /// </summary>
    /// <returns>True if acct was deleted.</returns>
    protected override bool BeforeDelete()
    {
        if (IsPosted())
        {
            MPeriod.TestPeriodOpen(GetCtx(), DateTrx, DOCBASETYPE_MatchInvoice, GetAD_Org_ID());
            SetPosted(false);
            MFactAcct.DeleteEx(Table_ID, GetID(), Get_TrxName());
        }

        return true;
    } //	BeforeDelete

    /// <summary>
    /// After Delete.
    /// </summary>
    /// <param name="success">Success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            // AZ Goodwill
            DeleteMatchInvCostDetail();
            // end AZ

            //	Get Order and decrease invoices
            var iLine = new MInvoiceLine(GetCtx(), C_InvoiceLine_ID, Get_TrxName());
            var C_OrderLine_ID = iLine.C_OrderLine_ID;
            if (C_OrderLine_ID == 0)
            {
                var ioLine = new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());
                C_OrderLine_ID = ioLine.C_OrderLine_ID;
            }

            //	No Order Found
            if (C_OrderLine_ID == 0)
            {
                return success;
            }

            //	Find MatchPO
            var mPO = MMatchPO.Get(GetCtx(), C_OrderLine_ID,
                C_InvoiceLine_ID, Get_TrxName());
            foreach (var po in mPO)
            {
                if (po.M_InOutLine_ID == 0)
                {
                    po.Delete(true);
                }
                else
                {
                    po.SetC_InvoiceLine_ID((MInvoiceLine?)null);
                    po.SetQty(0m);
                    po.SaveEx();
                }
            }
        }

        return success;
    } //	AfterDelete

    //AZ Goodwill
    private string DeleteMatchInvCostDetail()
    {
        // Get Account Schemas to delete MCostDetail
        var acctschemas = MAcctSchema.GetClientAcctSchema(GetCtx(), GetAD_Client_ID());
        foreach (var as_ in acctschemas)
        {
            if (as_.IsSkipOrg(GetAD_Org_ID()))
            {
                continue;
            }

            //	Java computes the normalized Org_ID / M_ASI_ID from the product's costing level here and then never
            //	reads them (the only consumer, the MCost adjustment block, is commented out in Java):
            //	MProduct product = new MProduct(GetCtx(), M_Product_ID, Get_TrxName());
            //	string costingLevel = product.getCostingLevel(as_);
            //	int Org_ID = GetAD_Org_ID();
            //	int M_ASI_ID = M_AttributeSetInstance_ID;
            //	if (MAcctSchema.COSTINGLEVEL_Client.equals(costingLevel)) { Org_ID = 0; M_ASI_ID = 0; }
            //	else if (MAcctSchema.COSTINGLEVEL_Organization.equals(costingLevel)) M_ASI_ID = 0;
            //	else if (MAcctSchema.COSTINGLEVEL_BatchLot.equals(costingLevel)) Org_ID = 0;

            var ces = MCostElement.GetCostElement(GetCtx(), Get_TrxName());
            var cts = MCostType.Get(GetCtx(), Get_TrxName());
            foreach (var ct in cts)
            {
                if (ct.IsActive != "Y")
                {
                    continue;
                }

                foreach (var ce in ces)
                {
                    const string WhereClause = "c_invoiceline_id =? and m_costtype_id=? and m_costelement_ID=?";
                    var cds = new Query(GetCtx(), X_M_CostDetail.Table_Name, WhereClause, Get_TrxName())
                        .SetParameters(C_InvoiceLine_ID, ct.M_CostType_ID, ce.M_CostElement_ID)
                        .List<MCostDetail>();
                    foreach (var cd in cds)
                    {
                        cd.Delete(true);
                        /*cd.setDeltaAmt(cd.getAmt().negate());
                        cd.setCostAdjustment(Env.ZERO);
                        cd.setCostAdjustmentLL(Env.ZERO);
                        cd.saveEx();
                    //	cd.setProcessed(false);
                        //

                        MInOutLine inout_line = (MInOutLine) getM_InOutLine();
                        MCost dimension = new MCost (product, M_ASI_ID,
                                as.getC_AcctSchema_ID(), Org_ID, inout_line.getM_Warehouse_ID() , cd.getM_CostType_ID(), cd.getM_CostElement_ID() , get_TrxName());

                        for (MTransaction trx: MTransaction.getByInOutLine(inout_line))
                        {
                            final ICostingMethod method = CostingMethodFactory.get().getCostingMethod(ct.getCostingMethod());
                            method.setCostingMethod(as, trx, this, dimension, Env.ZERO, Env.ZERO, false);
                            //method.processCostDetail(cd);
                        }*/
                    }
                }
            }
        }

        return "";
    }

    /// <inheritdoc />
    public int M_Locator_ID
    {
        get => -1;
        set
        {
            //	Java setM_Locator_ID is a no-op.
        }
    }

    /// <inheritdoc />
    public decimal? GetMovementQty() => Qty;

    /// <inheritdoc />
    public decimal? GetPriceActual()
    {
        var invoiceLine = GetC_InvoiceLine()!;
        var priceActual = MConversionRate.ConvertBase(GetCtx(), invoiceLine.PriceActual, C_Currency_ID,
            DateAcct, C_ConversionType_ID,
            GetAD_Client_ID(), GetAD_Org_ID());
        var invoice = new MInvoice(GetCtx(), invoiceLine.C_Invoice_ID, Get_TrxName());
        var docType = MDocType.Get(GetCtx(), invoice.C_DocType_ID);
        if (MDocType.DOCBASETYPE_APCreditMemo.Equals(docType.DocBaseType))
        {
            return -priceActual;
        }

        return priceActual;
    }

    /// <inheritdoc />
    public decimal? GetPriceActualCurrency()
    {
        var invoiceLine = GetC_InvoiceLine()!;
        return invoiceLine.PriceActual;
    }

    /// <inheritdoc />
    public IDocumentLine? GetReversalDocumentLine() => null;

    /// <inheritdoc />
    public int C_Currency_ID
        => DB.GetSQLValue(Get_TrxName(),
            "SELECT i.C_Currency_ID FROM C_InvoiceLine il INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) WHERE il.C_InvoiceLine_ID = ? ",
            C_InvoiceLine_ID);

    /// <inheritdoc />
    public int C_ConversionType_ID
        => DB.GetSQLValue(Get_TrxName(),
            "SELECT i.C_ConversionType_ID FROM C_InvoiceLine il INNER JOIN C_Invoice i ON (il.C_Invoice_ID=i.C_Invoice_ID) WHERE il.C_InvoiceLine_ID = ? ",
            C_InvoiceLine_ID);

    /// <inheritdoc />
    public bool IsSOTrx() => false;

    /// <inheritdoc />
    public int GetReversalLine_ID() => Reversal_ID;

    /// <inheritdoc />
    public int M_AttributeSetInstanceTo_ID => -1;

    /// <inheritdoc />
    public int M_LocatorTo_ID => -1;

    /// <inheritdoc />
    public string? GetDescription() => Description;

    /// <inheritdoc />
    public DateTime? GetDateAcct() => DateAcct;

    /// <summary>
    /// Reverse Match Invoice.
    /// </summary>
    /// <param name="reversalDate">Reversal date.</param>
    /// <returns>The reversal record, or <see langword="null"/> when this record is not processed or already
    /// reversed.</returns>
    public MMatchInv? ReverseIt(DateTime? reversalDate)
    {
        if (IsProcessed() && Reversal_ID == 0)
        {
            var reversal = new MMatchInv(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(this, reversal);
            if (C_InvoiceLine_ID > 0)
            {
                var reversalLineId = GetC_InvoiceLine()!.ReversalLine_ID;
                if (reversalLineId > 0)
                {
                    reversal.SetC_InvoiceLine_ID(reversalLineId);
                }
                else
                {
                    reversal.SetC_InvoiceLine_ID(C_InvoiceLine_ID);
                }
            }

            if (M_InOutLine_ID > 0)
            {
                var reversalLineId = GetM_InOutLine()!.GetReversalLine_ID();
                if (reversalLineId > 0)
                {
                    reversal.SetM_InOutLine_ID(reversalLineId);
                }
                else
                {
                    reversal.SetM_InOutLine_ID(M_InOutLine_ID);
                }
            }

            reversal.Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, GetAD_Org_ID());
            reversal.Description = "(->" + DocumentNo + ")";
            reversal.SetQty(-(Qty ?? 0m));
            reversal.DateAcct = reversalDate;
            reversal.SetDateTrx(reversalDate);
            reversal.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
            reversal.Set_ValueOfColumn(COLUMNNAME_Posted, "N");
            reversal.Reversal_ID = M_MatchInv_ID;
            reversal.SaveEx();
            Description = "(" + reversal.DocumentNo + "<-)";
            Reversal_ID = reversal.M_MatchInv_ID;
            SaveEx();
            return reversal;
        }

        return null;
    }

    /// <inheritdoc />
    public bool IsReversalParent() => false;

    // ---------------------------------------------------------------- generated-setter surrogates

    /// <summary>Sets the transaction date (Java generated setter; the property is getter-only).</summary>
    public void SetDateTrx(DateTime? dateTrx) => Set_ValueOfColumn(COLUMNNAME_DateTrx, dateTrx);

    /// <summary>Sets the quantity (Java generated setter; the property is getter-only).</summary>
    public void SetQty(decimal? qty) => Set_ValueOfColumn(COLUMNNAME_Qty, qty);

    /// <summary>Sets the invoice line (Java generated setter; the property is getter-only).</summary>
    public void SetC_InvoiceLine_ID(int invoiceLineId)
        => Set_ValueOfColumn(COLUMNNAME_C_InvoiceLine_ID, invoiceLineId);

    /// <summary>Sets the shipment line (Java generated setter; the property is getter-only).</summary>
    public void SetM_InOutLine_ID(int inOutLineId)
        => Set_ValueOfColumn(COLUMNNAME_M_InOutLine_ID, inOutLineId);

    /// <summary>Sets the product (Java generated setter; the property is getter-only).</summary>
    public void SetM_Product_ID(int productId) => Set_ValueOfColumn(COLUMNNAME_M_Product_ID, productId);

    /// <summary>Sets the attribute-set instance (Java generated setter; the property is getter-only).</summary>
    public new int M_AttributeSetInstance_ID
    {
        get => Get_ValueAsInt(GetColumnIndex(COLUMNNAME_M_AttributeSetInstance_ID));
        set => Set_ValueOfColumn(COLUMNNAME_M_AttributeSetInstance_ID, value);
    }

    private void SetPosted(bool posted) => Set_ValueNoCheck(COLUMNNAME_Posted, posted ? "Y" : "N");

    private void SetProcessed(bool processed) => Set_ValueNoCheck(COLUMNNAME_Processed, processed ? "Y" : "N");

    private bool IsPosted() => Get_ValueAsBoolean(COLUMNNAME_Posted);

    private bool IsProcessed() => Get_ValueAsBoolean(COLUMNNAME_Processed);

    // ---------------------------------------------------------------- helpers replacing absent classes

    /// <summary>Java PO navigation <c>getC_InvoiceLine()</c>: the invoice line, or null for id 0.</summary>
    private MInvoiceLine? GetC_InvoiceLine()
        => C_InvoiceLine_ID == 0 ? null : new MInvoiceLine(GetCtx(), C_InvoiceLine_ID, Get_TrxName());

    /// <summary>Java PO navigation <c>getM_InOutLine()</c>: the shipment line, or null for id 0.</summary>
    private MInOutLine? GetM_InOutLine()
        => M_InOutLine_ID == 0 ? null : new MInOutLine(GetCtx(), M_InOutLine_ID, Get_TrxName());

    /// <summary>
    /// Reproduces <c>MTransaction.getByInOutLine(MInOutLine)</c> (<c>MTransaction</c> is not ported): one generated
    /// transaction per material allocation, else the line's own attribute-set instance.
    /// </summary>
    private static List<X_M_Transaction> GetByInOutLine(MInOutLine line)
    {
        var transactions = new List<X_M_Transaction>();

        var lines = MInOutLineMA.Get(line.GetCtx(), line.M_InOutLine_ID, line.Get_TrxName());
        if (lines is not null && lines.Count == 0)
        {
            var transaction = GetTransaction(line, line.M_AttributeSetInstance_ID);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }

            return transactions;
        }

        foreach (var ma in lines!)
        {
            var transaction = GetTransaction(line, ma.M_AttributeSetInstance_ID);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }
        }

        return transactions;
    }

    /// <summary>Reproduces <c>MTransaction.get(MInOutLine, int)</c> with the generated transaction record.</summary>
    private static X_M_Transaction? GetTransaction(MInOutLine line, int mAsiId)
    {
        var whereClause = X_M_InOutLine.COLUMNNAME_M_Product_ID + "=? AND "
                          + X_M_InOutLine.COLUMNNAME_M_InOutLine_ID + "=? AND "
                          + X_M_InOutLine.COLUMNNAME_M_AttributeSetInstance_ID + "=?";

        return new Query(line.GetCtx(), X_M_Transaction.Table_Name, whereClause, line.Get_TrxName())
            .SetClient_ID()
            .SetParameters(line.M_Product_ID, line.M_InOutLine_ID, mAsiId)
            .First<X_M_Transaction>();
    }
}
