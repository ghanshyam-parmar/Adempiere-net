using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Util;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Order model (sales and purchase orders).
/// Port of <c>org.compiere.model.MOrder</c> (2,644 lines), split over <c>MOrder.cs</c> (data access and persistence)
/// and <c>MOrder.PartB.cs</c> (document processing).
/// </summary>
/// <remarks>
/// <para>Do not set <c>DocStatus</c>/<c>C_DocType_ID</c> directly in Java either: they are set by the (unported)
/// document engine. Use <c>DocAction</c> and <c>C_DocTypeTarget_ID</c>.</para>
/// <para>Substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over <see cref="DbDataReader"/>;
/// <c>Env.ZERO</c> → <c>0m</c> (the port has no <c>Env.ZERO</c>); <c>Env.NL</c> →
/// <c>Env.NL</c>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/>; <c>java.io.File</c>/<c>ReportEngine</c> (PDF creation) is not ported.</para>
/// <para>Naming: Java's <c>get*/set*</c> names are kept for members that override or extend the generated
/// <see cref="X_C_Order"/> API, because the C# generated base exposes properties and the override has to stay a
/// distinct member. Flags are <c>Y</c>/<c>N</c> strings, as everywhere in the port; the Java boolean accessors
/// (<c>isSOTrx()</c>, <c>isTaxIncluded()</c>, <c>isProcessed()</c>, <c>isPosted()</c>) are kept as private helpers
/// because a method and the <c>string?</c> generated property can coexist (C# is case sensitive).</para>
/// <para>Classes the Java class uses that were ported separately in the same namespace
/// (<c>Compiere.Model.Documents</c>) and are used here as in Java: <c>MBPartner</c>/<c>MBPartnerLocation</c>
/// (<c>setBPartner</c>, the sales-region/sales-representative defaults, the credit check, the counter document),
/// <c>MPriceList</c> (<c>setM_PriceList_ID</c>) and <c>MConversionRate</c>/<c>MCostDetail</c>/<c>MAcctSchema</c>.</para>
/// <para>Absent classes — substitutions, each documented at the member that uses it:</para>
/// <list type="bullet">
/// <item><c>MProject</c> — the project constructor is omitted (see the gap list).</item>
/// <item>Shipment/invoice members — <c>getInvoices</c>, <c>getShipments</c>, <c>getRMA</c>, <c>createShipment</c> and
/// <c>createInvoice</c> are omitted, so <c>completeIt</c> throws <see cref="NotSupportedException"/> for the document
/// sub types whose completion creates a shipment or an invoice, and <c>createReversals</c> does so when the order has
/// linked documents. Reason: this file was ported while <c>MInOut</c>/<c>MInvoice</c> were absent and the document
/// engine (<c>DocumentEngine</c>/<c>DocAction</c>) is not ported; the shipment/invoice models have since been ported in
/// this namespace, so the members can be filled in against them without touching the rest of this file.
/// <c>getC_Invoice_ID</c> is kept because it only needs a scalar query, and the shipment/invoice document numbers used
/// by <c>voidIt</c>/<c>createReversals</c> are read with generic queries. <c>createPDF</c> is omitted as well: it needs
/// <c>ReportEngine</c> and <c>java.io.File</c>, neither of which exists in the port.</item>
/// <item><c>BPartnerNoShipToAddressException</c>/<c>BPartnerNoBillToAddressException</c> — ported, but their
/// constructor takes <c>I_C_BPartner</c>, which the ported <c>MBPartner</c> does not implement; the same message codes
/// are raised as <see cref="AdempiereException"/>.</item>
/// <item><c>MRequisitionLine</c> — the unlink calls are replaced by the same <c>UPDATE</c> that Java's static helpers
/// execute.</item>
/// <item><c>MMatchPO</c> — <c>deleteMatchPOCostDetail</c> counts the matching <c>M_MatchPO</c> rows with a scalar query;
/// the rest of the AZ-Goodwill logic (delete of the cost detail) is kept unchanged.</item>
/// <item><c>DocumentEngine</c>/<c>DocAction</c> — not ported. The <c>DocAction</c> status/action constants are
/// redeclared privately with the values of <c>org.compiere.process.DocAction</c> and <c>X_C_Order</c>; <c>processIt</c>
/// is omitted because the engine does not exist. Posting (<c>Doc</c>) is not ported either: the port never posts.
/// <c>ModelValidationEngine</c>/<c>ModelValidator</c> are ported, so the <c>fireDocValidate</c> hooks are real calls.</item>
/// <item><c>DB.getDocumentNo</c> — not ported (<c>MSequence</c> only exposes <c>GetNextID</c>); the document number
/// sequence part of <c>setDefiniteDocumentNo</c> is a documented no-op.</item>
/// <item><c>MDocType</c>'s <c>DOCSUBTYPESO_*</c> constants are not generated in the port, so the values used by this
/// class are redeclared privately (identical strings). Java's public <c>DocSubTypeSO_*</c> constants that neither
/// <c>MOrder</c> nor its ported callers use (<c>DocSubTypeSO_Quotation</c>, <c>_Proposal</c>, <c>_Prepay</c>,
/// <c>_POS</c>, <c>_Warehouse</c>, <c>_OnCredit</c>, <c>_RMA</c>, <c>_InvoiceOrder</c>) are omitted, because the port
/// rule forbids unused constants.</item>
/// </list>
/// </remarks>
public partial class MOrder : X_C_Order
{
    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MOrder));

    /// <summary>Sales Order Sub Type - SO (Java's own constant; MDocType's <c>DOCSUBTYPESO_StandardOrder</c> has the
    /// same value).</summary>
    private const string DocSubTypeSO_Standard = "SO";

    /// <summary>Document sub type - WR (Java <c>MDocType.DOCSUBTYPESO_POSOrder</c>).</summary>
    private const string DOCSUBTYPESO_POSOrder = "WR";

    /// <summary>Document sub type - WP (Java <c>MDocType.DOCSUBTYPESO_WarehouseOrder</c>).</summary>
    private const string DOCSUBTYPESO_WarehouseOrder = "WP";

    /// <summary>Document sub type - WI (Java <c>MDocType.DOCSUBTYPESO_OnCreditOrder</c>).</summary>
    private const string DOCSUBTYPESO_OnCreditOrder = "WI";

    /// <summary>Document sub type - PR (Java <c>MDocType.DOCSUBTYPESO_PrepayOrder</c>).</summary>
    private const string DOCSUBTYPESO_PrepayOrder = "PR";

    /// <summary>Document sub type - IO (Java <c>MDocType.DOCSUBTYPESO_InvoiceOrder</c>).</summary>
    private const string DOCSUBTYPESO_InvoiceOrder = "IO";

    /// <summary>Document sub type - RM (Java <c>MDocType.DOCSUBTYPESO_ReturnMaterial</c>).</summary>
    private const string DOCSUBTYPESO_ReturnMaterial = "RM";

    /// <summary>Document sub type - SO (Java <c>MDocType.DOCSUBTYPESO_StandardOrder</c>).</summary>
    private const string DOCSUBTYPESO_StandardOrder = DocSubTypeSO_Standard;

    /// <summary>Document sub type - ON (Java <c>MDocType.DOCSUBTYPESO_Proposal</c>).</summary>
    private const string DOCSUBTYPESO_Proposal = "ON";

    /// <summary>Document sub type - OB (Java <c>MDocType.DOCSUBTYPESO_Quotation</c>).</summary>
    private const string DOCSUBTYPESO_Quotation = "OB";

    /// <summary>Delivery rule - A.</summary>
    private const string DELIVERYRULE_Availability = "A";

    /// <summary>Delivery rule - O.</summary>
    private const string DELIVERYRULE_CompleteOrder = "O";

    /// <summary>Delivery rule - F.</summary>
    private const string DELIVERYRULE_Force = "F";

    /// <summary>Delivery via rule - P.</summary>
    private const string DELIVERYVIARULE_Pickup = "P";

    /// <summary>Freight cost rule - I.</summary>
    private const string FREIGHTCOSTRULE_FreightIncluded = "I";

    /// <summary>Invoice rule - I.</summary>
    private const string INVOICERULE_Immediate = "I";

    /// <summary>Invoice rule - D.</summary>
    private const string INVOICERULE_AfterDelivery = "D";

    /// <summary>Payment rule - P.</summary>
    private const string PAYMENTRULE_OnCredit = "P";

    /// <summary>Payment rule - B.</summary>
    private const string PAYMENTRULE_Cash = "B";

    /// <summary>Priority rule - 5.</summary>
    private const string PRIORITYRULE_Medium = "5";

    /// <summary>Document status - DR.</summary>
    private const string DOCSTATUS_Drafted = "DR";

    /// <summary>Document status - IP.</summary>
    private const string DOCSTATUS_InProgress = "IP";

    /// <summary>Document status - IN.</summary>
    private const string DOCSTATUS_Invalid = "IN";

    /// <summary>Document status - CO.</summary>
    private const string DOCSTATUS_Completed = "CO";

    /// <summary>Document status - CL.</summary>
    private const string DOCSTATUS_Closed = "CL";

    /// <summary>Document status - RE.</summary>
    private const string DOCSTATUS_Reversed = "RE";

    /// <summary>Document action - PR.</summary>
    private const string DOCACTION_Prepare = "PR";

    /// <summary>Document action - CO.</summary>
    private const string DOCACTION_Complete = "CO";

    /// <summary>Document action - CL.</summary>
    private const string DOCACTION_Close = "CL";

    /// <summary>Document action - VO.</summary>
    private const string DOCACTION_Void = "VO";

    /// <summary>Document action - --.</summary>
    private const string DOCACTION_None = "--";

    /// <summary>Status - IN.</summary>
    private const string STATUS_Invalid = "IN";

    /// <summary>Status - IP.</summary>
    private const string STATUS_InProgress = "IP";

    /// <summary>Status - CO.</summary>
    private const string STATUS_Completed = "CO";

    /// <summary>Status - WP.</summary>
    private const string STATUS_WaitingPayment = "WP";

    /// <summary>Order lines.</summary>
    private MOrderLine[]? m_lines;

    /// <summary>Tax lines.</summary>
    private MOrderTax[]? m_taxes;

    /// <summary>Force Creation of order.</summary>
    private bool m_forceCreation;

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>
    /// Creates a new order by copying another one.
    /// </summary>
    /// <param name="from">Source order.</param>
    /// <param name="dateDoc">Document date.</param>
    /// <param name="C_DocTypeTarget_ID">Target document type.</param>
    /// <param name="isSOTrx">Sales transaction.</param>
    /// <param name="counter">Create counter links.</param>
    /// <param name="copyASI">Copy line attribute-set instances and resource assignments.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The new order.</returns>
    public static MOrder copyFrom(MOrder from, DateTime? dateDoc,
        int C_DocTypeTarget_ID, bool isSOTrx, bool counter, bool copyASI,
        string? trxName)
    {
        var to = new MOrder(from.GetCtx(), 0, trxName);
        to.Set_TrxName(trxName);
        PO.CopyValues(from, to);
        to.SetClientOrg(from.GetAD_Client_ID(), from.GetAD_Org_ID());
        to.Set_ValueNoCheck("C_Order_ID", 0);
        to.Set_ValueNoCheck("DocumentNo", null);
        //
        to.DocStatus = DOCSTATUS_Drafted; //	Draft
        to.setDocAction(DOCACTION_Complete);
        //
        to.Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, 0);
        to.C_DocTypeTarget_ID = C_DocTypeTarget_ID;
        to.IsSOTrx = isSOTrx ? "Y" : "N";
        to.C_Opportunity_ID = from.C_Opportunity_ID;
        //
        to.IsSelected = "N";
        to.DateOrdered = dateDoc;
        to.DateAcct = dateDoc;
        to.DatePromised = dateDoc; //	assumption
        to.DatePrinted = null;
        to.Set_ValueNoCheck(COLUMNNAME_IsPrinted, "N");
        //
        to.Set_ValueNoCheck(COLUMNNAME_IsApproved, "N");
        to.Set_ValueNoCheck(COLUMNNAME_IsCreditApproved, "N");
        to.C_Payment_ID = 0;
        to.C_CashLine_ID = 0;
        //	Amounts are updated  when adding lines
        to.Set_ValueNoCheck(COLUMNNAME_GrandTotal, 0m);
        to.Set_ValueNoCheck(COLUMNNAME_TotalLines, 0m);
        //
        to.Set_ValueNoCheck(COLUMNNAME_IsDelivered, "N");
        to.Set_ValueNoCheck(COLUMNNAME_IsInvoiced, "N");
        to.IsSelfService = "N";
        to.Set_ValueNoCheck(COLUMNNAME_IsTransferred, "N");
        to.Posted = "N";
        to.setProcessed(false);
        if (counter)
        {
            to.Ref_Order_ID = from.C_Order_ID;
        }
        else
        {
            to.Ref_Order_ID = 0;
        }

        //
        to.SaveEx(trxName);
        if (counter)
        {
            from.Ref_Order_ID = to.C_Order_ID;
        }

        if (to.copyLinesFrom(from, counter, copyASI) == 0)
        {
            throw new InvalidOperationException("Could not create Order Lines");
        }

        // don't copy linked PO/SO
        to.Set_ValueNoCheck(COLUMNNAME_Link_Order_ID, 0);

        return to;
    }

    /// <summary>
    /// Creates or loads an order.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Order_ID">Order to load; 0 creates a new order with the Java defaults.</param>
    /// <param name="trxName">Transaction.</param>
    public MOrder(IDictionary<string, object?> ctx, int C_Order_ID, string? trxName = null)
        : base(ctx, C_Order_ID, trxName)
    {
        //  New
        if (C_Order_ID == 0)
        {
            DocStatus = DOCSTATUS_Drafted;
            setDocAction(DOCACTION_Prepare);
            //
            DeliveryRule = DELIVERYRULE_Availability;
            FreightCostRule = FREIGHTCOSTRULE_FreightIncluded;
            InvoiceRule = INVOICERULE_Immediate;
            PaymentRule = PAYMENTRULE_OnCredit;
            PriorityRule = PRIORITYRULE_Medium;
            DeliveryViaRule = DELIVERYVIARULE_Pickup;
            //
            IsDiscountPrinted = "N";
            IsSelected = "N";
            IsTaxIncluded = "N";
            IsSOTrx = "Y";
            IsDropShip = "N";
            SendEMail = "N";
            //
            Set_ValueNoCheck(COLUMNNAME_IsApproved, "N");
            Set_ValueNoCheck(COLUMNNAME_IsPrinted, "N");
            Set_ValueNoCheck(COLUMNNAME_IsCreditApproved, "N");
            Set_ValueNoCheck(COLUMNNAME_IsDelivered, "N");
            Set_ValueNoCheck(COLUMNNAME_IsInvoiced, "N");
            Set_ValueNoCheck(COLUMNNAME_IsTransferred, "N");
            IsSelfService = "N";
            //
            Set_ValueNoCheck(COLUMNNAME_Processed, "N");
            Processing = "N";
            Posted = "N";

            DateAcct = DateTime.Now;
            DatePromised = DateTime.Now;
            DateOrdered = DateTime.Now;

            FreightAmt = 0m;
            ChargeAmt = 0m;
            Set_ValueNoCheck(COLUMNNAME_TotalLines, 0m);
            Set_ValueNoCheck(COLUMNNAME_GrandTotal, 0m);
        }
    }

    /// <summary>Loads an order from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MOrder(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Whether this is a sales order.
    /// </summary>
    /// <returns><see langword="true"/> when <c>IsSOTrx</c> is <c>Y</c>.</returns>
    public bool isSOTrx() => Get_ValueAsBoolean(COLUMNNAME_IsSOTrx);

    /// <summary>
    /// Whether the tax is included in the amounts.
    /// </summary>
    /// <returns><see langword="true"/> when <c>IsTaxIncluded</c> is <c>Y</c>.</returns>
    private bool isTaxIncluded() => Get_ValueAsBoolean(COLUMNNAME_IsTaxIncluded);

    /// <summary>
    /// Whether the record is processed.
    /// </summary>
    /// <returns><see langword="true"/> when <c>Processed</c> is <c>Y</c>.</returns>
    private bool isProcessed() => Get_ValueAsBoolean(COLUMNNAME_Processed);

    /// <summary>
    /// Whether the record is posted.
    /// </summary>
    /// <returns><see langword="true"/> when <c>Posted</c> is <c>Y</c>.</returns>
    private bool isPosted() => Get_ValueAsBoolean(COLUMNNAME_Posted);

    /// <summary>
    /// Adds text to the description.
    /// </summary>
    /// <param name="description">Text.</param>
    public void addDescription(string? description)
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

    /// <summary>
    /// Sets the business partner (ship and bill).
    /// </summary>
    /// <remarks>Java overrides the generated setter to also set the bill-to partner.</remarks>
    /// <param name="C_BPartner_ID">Business partner.</param>
    public void setC_BPartner_ID(int C_BPartner_ID)
    {
        Set_Value(COLUMNNAME_C_BPartner_ID, C_BPartner_ID);
        Set_Value(COLUMNNAME_Bill_BPartner_ID, C_BPartner_ID);
    }

    /// <summary>
    /// Sets the business partner location (ship and bill).
    /// </summary>
    /// <remarks>Java overrides the generated setter to also set the bill-to location.</remarks>
    /// <param name="C_BPartner_Location_ID">Business partner location.</param>
    public void setC_BPartner_Location_ID(int C_BPartner_Location_ID)
    {
        Set_Value(COLUMNNAME_C_BPartner_Location_ID, C_BPartner_Location_ID);
        Set_Value(COLUMNNAME_Bill_Location_ID, C_BPartner_Location_ID);
    }

    /// <summary>
    /// Sets the contact (ship and bill).
    /// </summary>
    /// <remarks>Java overrides the generated setter to also set the bill-to user.</remarks>
    /// <param name="AD_User_ID">User.</param>
    public void setAD_User_ID(int AD_User_ID)
    {
        Set_Value(COLUMNNAME_AD_User_ID, AD_User_ID);
        Set_Value(COLUMNNAME_Bill_User_ID, AD_User_ID);
    }

    /// <summary>Sets the ship-to business partner.</summary>
    /// <param name="C_BPartner_ID">Business partner.</param>
    public void setShip_BPartner_ID(int C_BPartner_ID) => Set_Value(COLUMNNAME_C_BPartner_ID, C_BPartner_ID);

    /// <summary>Sets the ship-to business partner location.</summary>
    /// <param name="C_BPartner_Location_ID">Business partner location.</param>
    public void setShip_Location_ID(int C_BPartner_Location_ID)
        => Set_Value(COLUMNNAME_C_BPartner_Location_ID, C_BPartner_Location_ID);

    /// <summary>Sets the ship-to contact.</summary>
    /// <param name="AD_User_ID">User.</param>
    public void setShip_User_ID(int AD_User_ID) => Set_Value(COLUMNNAME_AD_User_ID, AD_User_ID);

    /// <summary>
    /// Sets the target sales document type (SO sub type).
    /// </summary>
    /// <param name="DocSubTypeSO_x">SO sub type, one of the <c>DocSubTypeSO_*</c> values.</param>
    public void setC_DocTypeTarget_ID(string? DocSubTypeSO_x)
    {
        var sql = "SELECT C_DocType_ID FROM C_DocType "
                  + "WHERE AD_Client_ID=? AND AD_Org_ID IN (0," + AD_Org_ID
                  + ") AND DocSubTypeSO=? "
                  + " AND IsActive='Y' "
                  + "ORDER BY AD_Org_ID DESC, IsDefault DESC";
        var C_DocType_ID = DB.GetSQLValue(null, sql, AD_Client_ID, DocSubTypeSO_x);
        if (C_DocType_ID <= 0)
        {
            Log.Severe("Not found for AD_Client_ID=" + AD_Client_ID + ", SubType=" + DocSubTypeSO_x);
        }
        else
        {
            Log.Fine("(SO) - " + DocSubTypeSO_x);
            C_DocTypeTarget_ID = C_DocType_ID;
            IsSOTrx = "Y";
        }
    }

    /// <summary>
    /// Sets the target document type: standard order (SO) or <c>POO</c> purchase order.
    /// </summary>
    public void setC_DocTypeTarget_ID()
    {
        if (isSOTrx()) //	SO = Std Order
        {
            setC_DocTypeTarget_ID(DocSubTypeSO_Standard);
            return;
        }

        //	PO
        var sql = "SELECT C_DocType_ID FROM C_DocType "
                  + "WHERE AD_Client_ID=? AND AD_Org_ID IN (0," + AD_Org_ID
                  + ") AND DocBaseType='POO' "
                  + "ORDER BY AD_Org_ID DESC, IsDefault DESC";
        var C_DocType_ID = DB.GetSQLValue(null, sql, AD_Client_ID);
        if (C_DocType_ID <= 0)
        {
            Log.Severe("No POO found for AD_Client_ID=" + AD_Client_ID);
        }
        else
        {
            Log.Fine("(PO) - " + C_DocType_ID);
            C_DocTypeTarget_ID = C_DocType_ID;
        }
    }

    /// <summary>
    /// Sets the business-partner defaults and locations.
    /// </summary>
    /// <remarks>Java's <c>setBPartner(MBPartner)</c>. <c>SOTrx</c> should be set first.</remarks>
    /// <param name="bp">Business partner, or <see langword="null"/> to do nothing.</param>
    public void setBPartner(MBPartner? bp)
    {
        if (bp is null)
        {
            return;
        }

        setC_BPartner_ID(bp.C_BPartner_ID);
        //	Defaults Payment Term
        var ii = 0;
        if (isSOTrx())
        {
            ii = bp.C_PaymentTerm_ID;
        }
        else
        {
            ii = bp.PO_PaymentTerm_ID;
        }

        if (ii != 0)
        {
            C_PaymentTerm_ID = ii;
        }

        //	Default Price List
        if (isSOTrx())
        {
            ii = bp.GetM_PriceList_ID();
        }
        else
        {
            ii = bp.GetPO_PriceList_ID();
        }

        if (ii != 0)
        {
            setM_PriceList_ID(ii);
        }

        //	Default Delivery/Via Rule
        var ss = bp.DeliveryRule;
        if (ss is not null && ss.Trim().Length != 0)
        {
            DeliveryRule = ss;
        }

        ss = bp.DeliveryViaRule;
        if (ss is not null && ss.Trim().Length != 0)
        {
            DeliveryViaRule = ss;
        }

        //	Default Invoice/Payment Rule
        ss = bp.InvoiceRule;
        if (ss is not null && ss.Trim().Length != 0)
        {
            InvoiceRule = ss;
        }

        ss = bp.PaymentRule;
        if (ss is not null && ss.Trim().Length != 0)
        {
            PaymentRule = ss;
        }

        //	Sales Rep
        ii = bp.SalesRep_ID;
        if (ii != 0)
        {
            SalesRep_ID = ii;
        }

        //	Discount
        IsDiscountPrinted = "Y".Equals(bp.IsDiscountPrinted, StringComparison.Ordinal) ? "Y" : "N";
        //	Set Locations
        var locs = bp.GetLocations(false);
        for (var i = 0; i < locs.Length; i++)
        {
            if ("Y".Equals(locs[i].IsShipTo, StringComparison.Ordinal))
            {
                Set_Value(COLUMNNAME_C_BPartner_Location_ID, locs[i].C_BPartner_Location_ID);
            }

            if ("Y".Equals(locs[i].IsBillTo, StringComparison.Ordinal))
            {
                Bill_Location_ID = locs[i].C_BPartner_Location_ID;
            }
        }

        //	set to first
        if (C_BPartner_Location_ID == 0 && locs.Length > 0)
        {
            Set_Value(COLUMNNAME_C_BPartner_Location_ID, locs[0].C_BPartner_Location_ID);
        }

        if (Bill_Location_ID == 0 && locs.Length > 0)
        {
            Bill_Location_ID = locs[0].C_BPartner_Location_ID;
        }

        if (C_BPartner_Location_ID == 0)
        {
            //	Java throws BPartnerNoShipToAddressException; that class takes I_C_BPartner, which the ported
            //	MBPartner does not implement, so the same message code is raised directly.
            throw new AdempiereException("@BPartnerNoShipToAddress@ - " + bp.Value + "_" + bp.Name);
        }

        if (Bill_Location_ID == 0)
        {
            throw new AdempiereException("@BPartnerNoBillToAddress@ - " + bp.Value + "_" + bp.Name);
        }

        //	Set Contact
        var contacts = bp.GetContacts(false);
        if (contacts.Length == 1)
        {
            setAD_User_ID(contacts[0].AD_User_ID);
        }
    }

    /// <summary>
    /// Copies the lines of another order.
    /// </summary>
    /// <param name="otherOrder">Source order.</param>
    /// <param name="counter">Set counter links.</param>
    /// <param name="copyASI">Copy attribute-set instances and resource assignments.</param>
    /// <returns>Number of copied lines.</returns>
    public int copyLinesFrom(MOrder? otherOrder, bool counter, bool copyASI)
    {
        if (isProcessed() || isPosted() || otherOrder is null)
        {
            return 0;
        }

        var fromLines = otherOrder.getLines(false, null);
        var count = 0;
        for (var i = 0; i < fromLines.Length; i++)
        {
            var line = new MOrderLine(this);
            PO.CopyValues(fromLines[i], line);
            line.SetClientOrg(AD_Client_ID, AD_Org_ID);
            line.setC_Order_ID(C_Order_ID);
            //
            line.setQtyDelivered(0m);
            line.setQtyInvoiced(0m);
            line.setQtyReserved(0m);
            line.setDateDelivered(null);
            line.setDateInvoiced(null);
            //
            line.setOrder(this);
            line.setC_OrderLine_ID(0); //	new
            //	References
            if (!copyASI)
            {
                line.setM_AttributeSetInstance_ID(0);
                line.S_ResourceAssignment_ID = 0;
            }

            if (counter)
            {
                line.Ref_OrderLine_ID = fromLines[i].C_OrderLine_ID;
            }
            else
            {
                line.Ref_OrderLine_ID = 0;
            }

            // don't copy linked lines
            line.setLink_OrderLine_ID(0);
            //	Tax
            if (C_BPartner_ID != otherOrder.C_BPartner_ID)
            {
                line.setTax(); //	recalculate
            }

            //
            //
            line.Processed = "N";
            line.SaveEx(Get_TrxName());
            count++;
            //	Cross Link
            if (counter)
            {
                fromLines[i].Ref_OrderLine_ID = line.C_OrderLine_ID;
                fromLines[i].SaveEx(Get_TrxName());
            }
        }

        if (fromLines.Length != count)
        {
            Log.Log(LogLevel.Severe, "Line difference - From=" + fromLines.Length + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>String representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
        => "MOrder[" + GetID() + "-" + DocumentNo + ",IsSOTrx=" + isSOTrx()
           + ",C_DocType_ID=" + C_DocType_ID + ", GrandTotal=" + GrandTotal + "]";

    /// <summary>
    /// Gets the document info.
    /// </summary>
    /// <returns>Document info (untranslated).</returns>
    public string getDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + DocumentNo;
    }

    /// <summary>
    /// Sets the price list, and its currency and tax-included flag.
    /// </summary>
    /// <param name="M_PriceList_ID">Price list.</param>
    public void setM_PriceList_ID(int M_PriceList_ID)
    {
        var pl = MPriceList.Get(GetCtx(), M_PriceList_ID, Get_TrxName());
        if (pl.GetID() == M_PriceList_ID)
        {
            base.M_PriceList_ID = M_PriceList_ID;
            Set_ValueNoCheck(COLUMNNAME_C_Currency_ID, pl.C_Currency_ID);
            IsTaxIncluded = pl.IsTaxIncluded == "Y" ? "Y" : "N";
        }
    }

    /// <summary>
    /// Gets the lines of the order.
    /// </summary>
    /// <param name="whereClause">Where clause (starting with AND), or <see langword="null"/>.</param>
    /// <param name="orderClause">Order clause; empty means <c>Line</c>.</param>
    /// <returns>Lines.</returns>
    public MOrderLine[] getLines(string? whereClause, string? orderClause)
    {
        //red1 - using new Query class from Teo / Victor's MDDOrder.java implementation
        var whereClauseFinal = new StringBuilder(MOrderLine.COLUMNNAME_C_Order_ID + "=? ");
        if (!global::Compiere.Util.Util.IsEmpty(whereClause, true))
        {
            whereClauseFinal.Append(whereClause);
        }

        if (global::Compiere.Util.Util.IsEmpty(orderClause))
        {
            orderClause = MOrderLine.COLUMNNAME_Line;
        }

        //
        var list = new Query(GetCtx(), I_C_OrderLine.Table_Name, whereClauseFinal.ToString(), Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy(orderClause)
            .List<MOrderLine>();
        foreach (var ol in list)
        {
            ol.setHeaderInfo(this);
        }

        //
        return [.. list];
    }

    /// <summary>
    /// Gets the lines of the order.
    /// </summary>
    /// <param name="requery">Requery the lines.</param>
    /// <param name="orderBy">Optional order-by column.</param>
    /// <returns>Lines.</returns>
    public MOrderLine[] getLines(bool requery, string? orderBy)
    {
        if (m_lines is { Length: > 0 } && !requery)
        {
            //	Java PO.set_TrxName(PO[], trxName) - the port sets the transaction name per line.
            foreach (var line in m_lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return m_lines;
        }

        //
        var orderClause = "";
        if (!global::Compiere.Util.Util.IsEmpty(orderBy))
        {
            orderClause += orderBy;
        }
        else
        {
            orderClause += "Line";
        }

        var lines = getLines(null, orderClause);
        m_lines = lines;
        return lines;
    }

    /// <summary>
    /// Gets the lines of the order (used by the web store).
    /// </summary>
    /// <returns>Lines.</returns>
    public MOrderLine[] getLines() => getLines(false, null);

    /// <summary>
    /// Renumbers the lines.
    /// </summary>
    /// <param name="step">Start value and step.</param>
    public void renumberLines(int step)
    {
        var number = step;
        var lines = getLines(true, null); //	Line is default
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            line.Line = number;
            line.SaveEx(Get_TrxName());
            number += step;
        }

        m_lines = null;
    }

    /// <summary>
    /// Whether the order line belongs to this order.
    /// </summary>
    /// <param name="C_OrderLine_ID">Order line.</param>
    /// <returns><see langword="true"/> when it is part of the order.</returns>
    public bool isOrderLine(int C_OrderLine_ID)
    {
        if (m_lines is null)
        {
            getLines();
        }

        for (var i = 0; i < m_lines!.Length; i++)
        {
            if (m_lines[i].C_OrderLine_ID == C_OrderLine_ID)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the taxes of the order.
    /// </summary>
    /// <param name="requery">Requery the taxes.</param>
    /// <returns>Tax lines.</returns>
    public MOrderTax[] getTaxes(bool requery)
    {
        if (m_taxes is not null && !requery)
        {
            return m_taxes;
        }

        //
        var list = new Query(GetCtx(), I_C_OrderTax.Table_Name, "C_Order_ID=?", Get_TrxName())
            .SetParameters(GetID())
            .List<MOrderTax>();
        var taxes = new MOrderTax[list.Count];
        list.CopyTo(taxes);
        m_taxes = taxes;
        return taxes;
    }

    /// <summary>
    /// Gets the id of the latest completed invoice of the order.
    /// </summary>
    /// <returns>Invoice id or 0.</returns>
    public int getC_Invoice_ID()
    {
        var sql = "SELECT C_Invoice_ID FROM C_Invoice "
                  + "WHERE C_Order_ID=? AND DocStatus IN ('CO','CL') "
                  + "ORDER BY C_Invoice_ID DESC";
        var C_Invoice_ID = DB.GetSQLValue(Get_TrxName(), sql, GetID());
        return C_Invoice_ID;
    }

    /// <summary>Gets the ISO code of the order currency.</summary>
    /// <returns>Currency ISO code.</returns>
    public string? getCurrencyISO() => MCurrency.GetISO_Code(GetCtx(), C_Currency_ID);

    /// <summary>Gets the currency precision.</summary>
    /// <returns>Precision.</returns>
    public int GetPrecision() => MCurrency.GetStdPrecision(GetCtx(), C_Currency_ID);

    /// <summary>Gets the document status as clear text.</summary>
    /// <returns>Document status name.</returns>
    public string getDocStatusName() => MRefList.GetListName(GetCtx(), 131, DocStatus);

    /// <summary>Sets the document action (without forcing creation).</summary>
    /// <param name="DocAction">Document action.</param>
    public void setDocAction(string? DocAction) => setDocAction(DocAction, false);

    /// <summary>Sets the document action.</summary>
    /// <param name="DocAction">Document action.</param>
    /// <param name="forceCreation">Force creation.</param>
    public void setDocAction(string? DocAction, bool forceCreation)
    {
        base.DocAction = DocAction;
        m_forceCreation = forceCreation;
    }

    /// <summary>
    /// Sets processed, propagating to lines and taxes.
    /// </summary>
    /// <param name="processed">Processed.</param>
    public void setProcessed(bool processed)
    {
        Set_ValueNoCheck(COLUMNNAME_Processed, processed ? "Y" : "N");
        if (GetID() == 0)
        {
            return;
        }

        var set = "SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE C_Order_ID=" + C_Order_ID;
        var noLine = DB.ExecuteUpdateEx("UPDATE C_OrderLine " + set, Get_TrxName());
        var noTax = DB.ExecuteUpdateEx("UPDATE C_OrderTax " + set, Get_TrxName());
        m_lines = null;
        m_taxes = null;
        Log.Fine("setProcessed - " + processed + " - Lines=" + noLine + ", Tax=" + noTax);
    }

    /// <summary>
    /// Before save.
    /// </summary>
    /// <param name="newRecord">Whether this is a new record.</param>
    /// <returns><see langword="true"/> when it can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Client/Org Check
        if (AD_Org_ID == 0)
        {
            var context_AD_Org_ID = Env.GetAD_Org_ID(GetCtx());
            if (context_AD_Org_ID != 0)
            {
                AD_Org_ID = context_AD_Org_ID;
                Log.Warning("Changed Org to Context=" + context_AD_Org_ID);
            }
        }

        if (AD_Client_ID == 0)
        {
            m_processMsg = "AD_Client_ID = 0";
            return false;
        }

        //	New Record Doc Type - make sure DocType set to 0
        if (newRecord && C_DocType_ID == 0)
        {
            Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, 0);
        }

        //	Default Warehouse
        if (M_Warehouse_ID == 0)
        {
            var ii = Env.GetContextAsInt(GetCtx(), "#M_Warehouse_ID");
            if (ii != 0)
            {
                M_Warehouse_ID = ii;
            }
            else
            {
                throw new FillMandatoryException(COLUMNNAME_M_Warehouse_ID);
            }
        }

        //	Warehouse Org
        if (newRecord
            || Is_ValueChanged("AD_Org_ID") || Is_ValueChanged("M_Warehouse_ID"))
        {
            var wh = MWarehouse.Get(GetCtx(), M_Warehouse_ID)!;
            if (wh.AD_Org_ID != AD_Org_ID)
            {
                Log.SaveWarning("WarehouseOrgConflict", "");
            }
        }

        //	Reservations in Warehouse
        if (!newRecord && Is_ValueChanged("M_Warehouse_ID"))
        {
            var lines = getLines(false, null);
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].canChangeWarehouse())
                {
                    return false;
                }
            }
        }

        //	No Partner Info - set Template
        if (C_BPartner_ID == 0)
        {
            setBPartner(MBPartner.GetTemplate(GetCtx(), AD_Client_ID));
        }

        if (C_BPartner_Location_ID == 0)
        {
            setBPartner(new MBPartner(GetCtx(), C_BPartner_ID, null));
        }

        //	No Bill - get from Ship
        if (Bill_BPartner_ID == 0)
        {
            Bill_BPartner_ID = C_BPartner_ID;
            Bill_Location_ID = C_BPartner_Location_ID;
        }

        if (Bill_Location_ID == 0)
        {
            Bill_Location_ID = C_BPartner_Location_ID;
        }

        //	Default Price List
        if (M_PriceList_ID == 0)
        {
            var ii = DB.GetSQLValueEx(null,
                "SELECT M_PriceList_ID FROM M_PriceList "
                + "WHERE AD_Client_ID=? AND IsSOPriceList=? AND IsActive=?"
                + "ORDER BY IsDefault DESC", AD_Client_ID, isSOTrx() ? "Y" : "N", "Y");
            if (ii != 0)
            {
                setM_PriceList_ID(ii);
            }
        }

        //	Default Currency
        if (C_Currency_ID == 0)
        {
            var sql = "SELECT C_Currency_ID FROM M_PriceList WHERE M_PriceList_ID=?";
            var ii = DB.GetSQLValue(null, sql, M_PriceList_ID);
            if (ii != 0)
            {
                Set_ValueNoCheck(COLUMNNAME_C_Currency_ID, ii);
            }
            else
            {
                Set_ValueNoCheck(COLUMNNAME_C_Currency_ID, Env.GetContextAsInt(GetCtx(), "#C_Currency_ID"));
            }
        }

        //	Set sales region
        if (C_SalesRegion_ID == 0)
        {
            var salesRegionId = 0;
            if (C_BPartner_Location_ID != 0)
            {
                var shipLocation = new MBPartnerLocation(GetCtx(), C_BPartner_Location_ID, Get_TrxName());
                if (shipLocation.C_SalesRegion_ID != 0)
                {
                    salesRegionId = shipLocation.C_SalesRegion_ID;
                }
            }

            if (Bill_Location_ID != 0)
            {
                var billLocation = new MBPartnerLocation(GetCtx(), Bill_Location_ID, Get_TrxName());
                if (billLocation.C_SalesRegion_ID != 0)
                {
                    salesRegionId = billLocation.C_SalesRegion_ID;
                }
            }

            //	Set Sales Region
            if (salesRegionId != 0)
            {
                C_SalesRegion_ID = salesRegionId;
            }
        }

        //	Default Sales Rep
        if (SalesRep_ID == 0)
        {
            var salesRepresentativeId = 0;
            var businessPartner = new MBPartner(GetCtx(), C_BPartner_ID, null);
            if (businessPartner.SalesRep_ID != 0)
            {
                salesRepresentativeId = businessPartner.SalesRep_ID;
            }

            //	for Sales Region
            if (salesRepresentativeId == 0)
            {
                if (C_SalesRegion_ID != 0)
                {
                    var salesRegion = MSalesRegion.GetById(GetCtx(), C_SalesRegion_ID, Get_TrxName())!;
                    if (salesRegion.SalesRep_ID != 0)
                    {
                        salesRepresentativeId = salesRegion.SalesRep_ID;
                    }
                }
            }

            //
            if (salesRepresentativeId == 0)
            {
                salesRepresentativeId = Env.GetContextAsInt(GetCtx(), "#SalesRep_ID");
            }

            if (salesRepresentativeId != 0)
            {
                SalesRep_ID = salesRepresentativeId;
            }
        }

        //	Default Document Type
        if (C_DocTypeTarget_ID == 0)
        {
            setC_DocTypeTarget_ID(DocSubTypeSO_Standard);
        }

        //	Default Payment Term
        if (C_PaymentTerm_ID == 0)
        {
            var ii = Env.GetContextAsInt(GetCtx(), "#C_PaymentTerm_ID");
            if (ii != 0)
            {
                C_PaymentTerm_ID = ii;
            }
            else
            {
                var sql = "SELECT C_PaymentTerm_ID FROM C_PaymentTerm WHERE AD_Client_ID=? AND IsDefault='Y'";
                ii = DB.GetSQLValue(null, sql, AD_Client_ID);
                if (ii != 0)
                {
                    C_PaymentTerm_ID = ii;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// After save.
    /// </summary>
    /// <param name="newRecord">Whether this is a new record.</param>
    /// <param name="success">Whether the save succeeded.</param>
    /// <returns>Whether the save succeeded.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success || newRecord)
        {
            return success;
        }

        // TODO: The changes here with UPDATE are not being saved on change log - audit problem

        //	Propagate Description changes
        if (Is_ValueChanged("Description") || Is_ValueChanged("POReference"))
        {
            var sql = "UPDATE C_Invoice i"
                      + " SET (Description,POReference)="
                      + "(SELECT Description,POReference "
                      + "FROM C_Order o WHERE i.C_Order_ID=o.C_Order_ID) "
                      + "WHERE DocStatus NOT IN ('RE','CL') AND C_Order_ID=" + C_Order_ID;
            var no = DB.ExecuteUpdateEx(sql, Get_TrxName());
            Log.Fine("Description -> #" + no);
        }

        //	Propagate Changes of Payment Info to existing (not reversed/closed) invoices
        if (Is_ValueChanged("PaymentRule") || Is_ValueChanged("C_PaymentTerm_ID")
            || Is_ValueChanged("C_Payment_ID")
            || Is_ValueChanged("C_CashLine_ID"))
        {
            var sql = "UPDATE C_Invoice i "
                      + "SET (PaymentRule,C_PaymentTerm_ID,C_Payment_ID,C_CashLine_ID)="
                      + "(SELECT PaymentRule,C_PaymentTerm_ID,C_Payment_ID,C_CashLine_ID "
                      + "FROM C_Order o WHERE i.C_Order_ID=o.C_Order_ID)"
                      + "WHERE DocStatus NOT IN ('RE','CL') AND C_Order_ID=" + C_Order_ID;
            //	Don't touch Closed/Reversed entries
            var no = DB.ExecuteUpdate(sql, null, Get_TrxName());
            Log.Fine("Payment -> #" + no);
        }

        //	Propagate Changes of Date Account to existing (not completed/reversed/closed) invoices
        if (Is_ValueChanged("DateAcct"))
        {
            var sql = "UPDATE C_Invoice i "
                      + "SET (DateAcct)="
                      + "(SELECT DateAcct "
                      + "FROM C_Order o WHERE i.C_Order_ID=o.C_Order_ID)"
                      + "WHERE DocStatus NOT IN ('CO','RE','CL') AND Processed='N' AND C_Order_ID=" + C_Order_ID;
            //	Don't touch Completed/Closed/Reversed entries
            var no = DB.ExecuteUpdate(sql, null, Get_TrxName());
            Log.Fine("DateAcct -> #" + no);
        }

        //	Sync Lines
        if (Is_ValueChanged("AD_Org_ID")
            || Is_ValueChanged(MOrder.COLUMNNAME_C_BPartner_ID)
            || Is_ValueChanged(MOrder.COLUMNNAME_C_BPartner_Location_ID)
            || Is_ValueChanged(MOrder.COLUMNNAME_DateOrdered)
            || Is_ValueChanged(MOrder.COLUMNNAME_DatePromised)
            || Is_ValueChanged(MOrder.COLUMNNAME_M_Warehouse_ID)
            || Is_ValueChanged(MOrder.COLUMNNAME_M_Shipper_ID)
            || Is_ValueChanged(MOrder.COLUMNNAME_C_Currency_ID))
        {
            var lines = getLines();
            foreach (var line in lines)
            {
                if (Is_ValueChanged("AD_Org_ID"))
                {
                    line.AD_Org_ID = AD_Org_ID;
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_C_BPartner_ID))
                {
                    line.setC_BPartner_ID(C_BPartner_ID);
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_C_BPartner_Location_ID))
                {
                    line.C_BPartner_Location_ID = C_BPartner_Location_ID;
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_DateOrdered))
                {
                    line.DateOrdered = DateOrdered;
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_DatePromised))
                {
                    line.DatePromised = DatePromised;
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_M_Warehouse_ID))
                {
                    line.setM_Warehouse_ID(M_Warehouse_ID);
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_M_Shipper_ID))
                {
                    line.M_Shipper_ID = M_Shipper_ID;
                }

                if (Is_ValueChanged(MOrder.COLUMNNAME_C_Currency_ID))
                {
                    line.setC_Currency_ID(C_Currency_ID);
                }

                line.SaveEx();
            }
        }

        //
        return true;
    }

    /// <summary>
    /// Before delete.
    /// </summary>
    /// <returns><see langword="true"/> when it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        if (isProcessed())
        {
            return false;
        }

        foreach (var line in getLines())
        {
            line.DeleteEx(true, null);
        }

        return true;
    }
}

/// <summary>
/// Order model — document processing part.
/// Second half of the port of <c>org.compiere.model.MOrder</c> (2,644 lines); the data-access and persistence half is
/// in <c>MOrder.cs</c>. See the remarks of that file for the substitution and gap overview.
/// </summary>
/// <remarks>
/// <para>The document engine (<c>DocumentEngine</c>/<c>DocAction</c>) is not ported, and Java's shipment/invoice
/// creation members (<c>createShipment</c>/<c>createInvoice</c>) are still omitted. Consequently:</para>
/// <list type="bullet">
/// <item><c>ProcessIt</c> is omitted: it only creates a <c>DocumentEngine</c> and delegates to it. The individual
/// actions (<c>unlockIt</c>, <c>invalidateIt</c>, <c>prepareIt</c>, <c>approveIt</c>, <c>rejectIt</c>,
/// <c>completeIt</c>, <c>voidIt</c>, <c>closeIt</c>, <c>reopenIt</c>, <c>reverseCorrectIt</c>,
/// <c>reverseAccrualIt</c>, <c>reActivateIt</c>) are ported; the caller must still set <c>DocStatus</c> as the engine
/// would.</item>
/// <item><c>ModelValidationEngine.fireDocValidate</c> calls and their abort checks are ported (the engine is in
/// <c>Compiere.Model</c>); the class still cannot veto through <c>DocumentEngine</c>, only through the validator
/// message, as in Java.</item>
/// <item><c>completeIt</c> keeps all validations and calculations, but throws
/// <see cref="NotSupportedException"/> for the document sub types whose completion creates a shipment or an invoice:
/// Java's <c>createShipment</c>/<c>createInvoice</c> are omitted from this port (see <c>MOrder.cs</c>).
/// <c>voidIt</c> and <c>reActivateIt</c> call <c>createReversals</c>, which throws the same way only when the order
/// actually has linked shipments or invoices.</item>
/// <item><c>DB.getDocumentNo</c> is not ported, so <c>setDefiniteDocumentNo</c> only applies Java's overwrite-date
/// option.</item>
/// </list>
/// </remarks>
public partial class MOrder
{
    /// <summary>
    /// Unlocks the document.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool unlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N";
        return true;
    }

    /// <summary>
    /// Invalidates the document.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool invalidateIt()
    {
        Log.Info(ToString());
        setDocAction(DOCACTION_Prepare);
        return true;
    }

    /// <summary>
    /// Whether this order is a return-material authorization.
    /// </summary>
    /// <returns><see langword="true"/> for an RMA document sub type.</returns>
    public bool isReturnOrder()
    {
        //	Validate RMA
        var documentType = MDocType.Get(GetCtx(), C_DocTypeTarget_ID);
        if (C_DocTypeTarget_ID != 0)
        {
            if (!global::Compiere.Util.Util.IsEmpty(documentType.DocSubTypeSO)
                && documentType.DocSubTypeSO == DOCSUBTYPESO_ReturnMaterial)
            {
                return true;
            }
        }

        //	Default order
        return false;
    }

    /// <summary>
    /// Prepares the document.
    /// </summary>
    /// <returns>New status (in progress or invalid).</returns>
    public string prepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return STATUS_Invalid;
        }

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateAcct, getDocumentType().DocBaseType, AD_Org_ID, Get_TrxName()))
        {
            m_processMsg = "@PeriodClosed@";
            return STATUS_Invalid;
        }

        //	Lines
        var lines = getLines(true, MOrderLine.COLUMNNAME_M_Product_ID);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return STATUS_Invalid;
        }

        //	Validate RMA
        if (isReturnOrder())
        {
            DeliveryRule = DELIVERYRULE_Force;
            if (C_POS_ID != 0)
            {
                InvoiceRule = INVOICERULE_Immediate;
            }
            else
            {
                InvoiceRule = INVOICERULE_AfterDelivery;
            }
        }

        // Bug 1564431
        if (DELIVERYRULE_CompleteOrder == DeliveryRule)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var product = line.getProduct();
                if (product is not null && product.IsExcludeAutoDelivery == "Y")
                {
                    m_processMsg = "@M_Product_ID@ " + product.Value + " @IsExcludeAutoDelivery@";
                    return STATUS_Invalid;
                }
            }
        }

        //	Convert DocType to Target
        if (C_DocType_ID != C_DocTypeTarget_ID)
        {
            //	Cannot change Std to anything else if different warehouses
            if (C_DocType_ID != 0)
            {
                var dtOld = MDocType.Get(GetCtx(), C_DocType_ID);
                if (DOCSUBTYPESO_StandardOrder == dtOld.DocSubTypeSO //	From SO
                    && DOCSUBTYPESO_StandardOrder != getDocumentType().DocSubTypeSO) //	To !SO
                {
                    for (var i = 0; i < lines.Length; i++)
                    {
                        if (lines[i].M_Warehouse_ID != M_Warehouse_ID)
                        {
                            Log.Warning("different Warehouse " + lines[i]);
                            m_processMsg = "@CannotChangeDocType@";
                            return STATUS_Invalid;
                        }
                    }
                }
            }

            //	New or in Progress/Invalid
            if (DOCSTATUS_Drafted == DocStatus
                || DOCSTATUS_InProgress == DocStatus
                || DOCSTATUS_Invalid == DocStatus
                || C_DocType_ID == 0)
            {
                Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, C_DocTypeTarget_ID);
            }
            else //	convert only if offer
            {
                if (getDocumentType().IsOffer())
                {
                    Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, C_DocTypeTarget_ID);
                }
                else
                {
                    m_processMsg = "@CannotChangeDocType@";
                    return STATUS_Invalid;
                }
            }
        } //	convert DocType

        //	Lines
        if (explodeBOM())
        {
            lines = getLines(true, MOrderLine.COLUMNNAME_M_Product_ID);
        }

        if (!reserveStock(lines))
        {
            m_processMsg = "@Error@ @Qty@ @QtyNotReserved@";
            return STATUS_Invalid;
        }

        //Calculate Sizes (Weight & Volume)
        calculateOrderSizes([.. lines]);

        if (!calculateTaxTotal())
        {
            m_processMsg = "Error calculating tax";
            return STATUS_Invalid;
        }

        //	Credit Check
        if (isSOTrx())
        {
            if (DOCSUBTYPESO_POSOrder == getDocumentType().DocSubTypeSO
                && PAYMENTRULE_Cash == PaymentRule
                && !MSysConfig.GetBooleanValue("CHECK_CREDIT_ON_CASH_POS_ORDER", true, AD_Client_ID, AD_Org_ID))
            {
                // ignore -- don't validate for Cash POS Orders depending on sysconfig parameter
            }
            else if (DOCSUBTYPESO_PrepayOrder == getDocumentType().DocSubTypeSO
                     && !MSysConfig.GetBooleanValue("CHECK_CREDIT_ON_PREPAY_ORDER", true, AD_Client_ID, AD_Org_ID))
            {
                // ignore -- don't validate Prepay Orders depending on sysconfig parameter
            }
            else if (DOCSUBTYPESO_Proposal == getDocumentType().DocSubTypeSO
                     && !MSysConfig.GetBooleanValue("CHECK_CREDIT_ON_PROPOSAL", true, AD_Client_ID, AD_Org_ID))
            {
                // ignore -- don't validate Prepay Orders depending on sysconfig parameter
            }
            else
            {
                // bill bp is guaranteed on beforeSave
                var bp = new MBPartner(GetCtx(), Bill_BPartner_ID, Get_TrxName());

                if (MBPartner.SOCREDITSTATUS_CreditStop == bp.SOCreditStatus)
                {
                    m_processMsg = "@BPartnerCreditStop@ - @TotalOpenBalance@="
                                   + bp.TotalOpenBalance
                                   + ", @SO_CreditLimit@=" + bp.SO_CreditLimit;
                    return STATUS_Invalid;
                }

                if (MBPartner.SOCREDITSTATUS_CreditHold == bp.SOCreditStatus)
                {
                    m_processMsg = "@BPartnerCreditHold@ - @TotalOpenBalance@="
                                   + bp.TotalOpenBalance
                                   + ", @SO_CreditLimit@=" + bp.SO_CreditLimit;
                    return STATUS_Invalid;
                }

                var grandTotal = MConversionRate.ConvertBase(GetCtx(),
                    GrandTotal, C_Currency_ID, DateOrdered,
                    C_ConversionType_ID, AD_Client_ID, AD_Org_ID);
                if (MBPartner.SOCREDITSTATUS_CreditHold == bp.GetSOCreditStatus(grandTotal))
                {
                    m_processMsg = "@BPartnerOverOCreditHold@ - @TotalOpenBalance@="
                                   + bp.TotalOpenBalance + ", @GrandTotal@=" + grandTotal
                                   + ", @SO_CreditLimit@=" + bp.SO_CreditLimit;
                    return STATUS_Invalid;
                }
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return STATUS_Invalid;
        }

        m_justPrepared = true;
        return STATUS_InProgress;
    }

    /// <summary>
    /// Gets the target document type.
    /// </summary>
    /// <returns>Document type.</returns>
    public MDocType getDocumentType() => MDocType.Get(GetCtx(), C_DocTypeTarget_ID);

    /// <summary>
    /// Explodes non-stocked BOMs into their components.
    /// </summary>
    /// <returns><see langword="true"/> when a BOM was exploded.</returns>
    private bool explodeBOM()
    {
        var retValue = false;
        var where = "AND IsActive='Y' AND EXISTS "
                    + "(SELECT * FROM M_Product p WHERE C_OrderLine.M_Product_ID=p.M_Product_ID"
                    + " AND	p.IsBOM='Y' AND p.IsVerified='Y' AND p.IsStocked='N')";
        //
        var sql = "SELECT COUNT(*) FROM C_OrderLine "
                  + "WHERE C_Order_ID=? " + where;
        var count = DB.GetSQLValue(Get_TrxName(), sql, C_Order_ID);
        while (count != 0)
        {
            retValue = true;
            renumberLines(1000); //	max 999 bom items

            //	Order Lines with non-stocked BOMs
            var lines = getLines(where, MOrderLine.COLUMNNAME_Line);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var product = MProduct.Get(GetCtx(), line.M_Product_ID)!;
                Log.Fine(product.Name ?? "");
                //	New Lines
                var lineNumber = line.Line;
                //find default BOM with valid dates and to this product
                var bom = getProductBom(product, AD_Org_ID, DatePromised, Get_TrxName());
                if (bom is not null)
                {
                    foreach (var productBomLineId in getProductBomLines(bom.PP_Product_BOM_ID))
                    {
                        var productBomLine = new X_PP_Product_BOMLine(GetCtx(), productBomLineId, Get_TrxName());
                        //	Validate
                        if (TimeUtil.IsValid(productBomLine.ValidFrom, productBomLine.ValidTo, DatePromised))
                        {
                            var newLine = new MOrderLine(this);
                            newLine.Line = ++lineNumber;
                            newLine.M_Product_ID = productBomLine.M_Product_ID;
                            newLine.setC_UOM_ID(productBomLine.C_UOM_ID);
                            newLine.setQty((line.QtyOrdered ?? 0m) * (productBomLine.QtyBOM ?? 0m));
                            if (productBomLine.Description is not null)
                            {
                                newLine.Description = productBomLine.Description;
                            }

                            //
                            newLine.setPrice();
                            newLine.Save(Get_TrxName());
                        }
                    }
                }

                //	Convert into Comment Line
                line.M_Product_ID = 0;
                line.setM_AttributeSetInstance_ID(0);
                line.setPrice(0m);
                line.PriceLimit = 0m;
                line.PriceList = 0m;
                line.setLineNetAmt(0m);
                line.FreightAmt = 0m;
                //
                var description = product.Name ?? "";
                if (product.Description is not null)
                {
                    description += " " + product.Description;
                }

                if (line.Description is not null)
                {
                    description += " " + line.Description;
                }

                line.Description = description;
                line.Save(Get_TrxName());
            } //	for all lines with BOM

            m_lines = null; //	force requery
            count = DB.GetSQLValue(Get_TrxName(), sql, getC_Invoice_ID());
            renumberLines(10);
        } //	while count != 0

        return retValue;
    }

    /// <summary>
    /// Gets the BOM lines of a product BOM.
    /// </summary>
    /// <param name="productBomId">Product BOM.</param>
    /// <returns>BOM line ids.</returns>
    private List<int> getProductBomLines(int productBomId)
        => new Query(GetCtx(), X_PP_Product_BOMLine.Table_Name,
                X_PP_Product_BOMLine.COLUMNNAME_PP_Product_BOM_ID + "=?", Get_TrxName())
            .SetParameters(productBomId)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_PP_Product_BOMLine.COLUMNNAME_Line)
            .GetIDsAsList();

    /// <summary>Gets the BOM to explode for a product.</summary>
    /// <param name="product">Product.</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="promisedDate">Promised date (unused, as in Java).</param>
    /// <param name="transactionName">Transaction.</param>
    /// <returns>BOM or <see langword="null"/>.</returns>
    private X_PP_Product_BOM? getProductBom(MProduct product, int organizationId, DateTime? promisedDate,
        string? transactionName)
    {
        X_PP_Product_BOM? bom = null;
        var ctx = product.GetCtx();
        // find Default BOM in Product Data Planning
        if (organizationId > 0)
        {
            var pp = getProductPlanning(ctx, product.AD_Client_ID, organizationId, product.M_Product_ID,
                transactionName);
            if (pp is not null && pp.PP_Product_BOM_ID > 0)
            {
                bom = new X_PP_Product_BOM(ctx, pp.PP_Product_BOM_ID, transactionName);
            }
        }

        if (bom is null)
        {
            //Find BOM with Default Logic where product = bom product and bom value = value
            bom = getDefaultProductBom(product, transactionName);
        }

        return bom;
    }

    /// <summary>
    /// Gets the BOM with default logic (product = BOM product and BOM value = product value).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>BOM or <see langword="null"/>.</returns>
    private X_PP_Product_BOM? getDefaultProductBom(MProduct product, string? trxName)
        => new Query(product.GetCtx(), X_PP_Product_BOM.Table_Name, "M_Product_ID=? AND Value=?", trxName)
            .SetParameters(product.M_Product_ID, product.Value)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .First<X_PP_Product_BOM>();

    /// <summary>Gets the product planning of an organization.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="productId">Product.</param>
    /// <param name="transactionName">Transaction.</param>
    /// <returns>Product planning or <see langword="null"/>.</returns>
    private X_PP_Product_Planning? getProductPlanning(IDictionary<string, object?> ctx, int clientId, int organizationId,
        int productId, string? transactionName)
    {
        var warehouseId = MOrgInfo.Get(ctx, organizationId, transactionName)?.M_Warehouse_ID ?? 0;
        if (warehouseId <= 0)
        {
            return null;
        }

        var resourceId = getPlantForWarehouse(warehouseId);
        if (resourceId <= 0)
        {
            return null;
        }

        return getProductPlanning(ctx, clientId, organizationId, warehouseId, resourceId, productId, transactionName);
    }

    /// <summary>
    /// Gets the plant resource of a warehouse; the first one is used when there are several.
    /// </summary>
    /// <param name="warehouseId">Warehouse.</param>
    /// <returns>Plant id (<c>S_Resource_ID</c>), or 0.</returns>
    private int getPlantForWarehouse(int warehouseId)
    {
        var sql = "SELECT MIN(" + MResource.COLUMNNAME_S_Resource_ID + ")"
                  + " FROM " + MResource.Table_Name
                  + " WHERE " + MResource.COLUMNNAME_IsManufacturingResource + "=?"
                  + " AND " + MResource.COLUMNNAME_ManufacturingResourceType + "=?"
                  + " AND " + MResource.COLUMNNAME_M_Warehouse_ID + "=?";
        return DB.GetSQLValueEx(null, sql, "Y", MResource.MANUFACTURINGRESOURCETYPE_Plant, warehouseId);
    }

    /// <summary>Gets the product planning for client, organization, warehouse, plant and product.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="organizationId">Organization.</param>
    /// <param name="warehouseId">Warehouse.</param>
    /// <param name="resourceId">Plant resource.</param>
    /// <param name="productId">Product.</param>
    /// <param name="transactionName">Transaction.</param>
    /// <returns>Product planning or <see langword="null"/>.</returns>
    private X_PP_Product_Planning? getProductPlanning(IDictionary<string, object?> ctx, int clientId, int organizationId,
        int warehouseId, int resourceId, int productId, string? transactionName)
    {
        Log.Info("AD_Client_ID=" + clientId + " AD_Org_ID=" + organizationId + " M_Product_ID=" + productId
                 + " M_Warehouse_ID=" + warehouseId + " S_Resource_ID=" + resourceId);
        var sql_warehouse = X_PP_Product_Planning.COLUMNNAME_M_Warehouse_ID + "=?";
        if (warehouseId == 0)
        {
            sql_warehouse += " OR " + X_PP_Product_Planning.COLUMNNAME_M_Warehouse_ID + " IS NULL";
        }

        var whereClause =
            " AD_Client_ID=? AND AD_Org_ID=?"
            + " AND " + I_PP_Product_Planning.COLUMNNAME_M_Product_ID + "=?"
            + " AND (" + sql_warehouse + ")"
            + " AND " + I_PP_Product_Planning.COLUMNNAME_S_Resource_ID + "=?";

        return new Query(ctx, I_PP_Product_Planning.Table_Name, whereClause, transactionName)
            .SetParameters(clientId, organizationId, productId, warehouseId, resourceId)
            .SetOnlyActiveRecords(true)
            .First<X_PP_Product_Planning>();
    }

    /// <summary>
    /// Whether the order is binding.
    /// </summary>
    /// <returns><see langword="true"/> when it binds stock.</returns>
    public bool isBinding()
    {
        //	Binding
        var binding = !getDocumentType().IsProposal() && !isReturnOrder();
        //	Not binding - i.e. Target=0
        if (DOCACTION_Void == DocAction
            //	Closing Binding Quotation
            || (DOCSUBTYPESO_Quotation == getDocumentType().DocSubTypeSO
                && DOCACTION_Close == DocAction)
           ) // || isDropShip() )
        {
            binding = false;
        }

        return binding;
    }

    /// <summary>
    /// Forces the header warehouse (and organization) on a line, when the header has one.
    /// </summary>
    /// <param name="headerWarehouseId">Header warehouse; 0 leaves the line alone.</param>
    /// <param name="orderLine">Order line.</param>
    private void forceSameWarehouseToLine(int headerWarehouseId, MOrderLine orderLine)
    {
        //	enforce WH
        if (headerWarehouseId != 0)
        {
            if (headerWarehouseId != orderLine.M_Warehouse_ID)
            {
                orderLine.setM_Warehouse_ID(headerWarehouseId);
                orderLine.SaveEx();
            }

            if (AD_Org_ID != orderLine.AD_Org_ID)
            {
                orderLine.AD_Org_ID = AD_Org_ID;
                orderLine.SaveEx();
            }
        }
    }

    /// <summary>
    /// Calculates the order weight and volume from its lines.
    /// </summary>
    /// <param name="orderLines">Order lines.</param>
    private void calculateOrderSizes(List<MOrderLine> orderLines)
    {
        var volume = 0m;
        var weight = 0m;
        foreach (var orderLine in orderLines)
        {
            if (orderLine.M_Product_ID > 0)
            {
                var product = orderLine.getProduct()!;
                volume += (product.Volume ?? 0m) * (orderLine.QtyOrdered ?? 0m);
                weight += (product.Weight ?? 0m) * (orderLine.QtyOrdered ?? 0m);
            }
        }

        Volume = volume;
        Weight = weight;
    }

    /// <summary>
    /// Reserves (or unreserves) the inventory of the lines.
    /// </summary>
    /// <remarks>Counterpart of <c>MInOut.completeIt()</c>. Lines must be ordered by <c>M_Product_ID</c> to prevent
    /// deadlocks.</remarks>
    /// <param name="lines">Order lines.</param>
    /// <returns><see langword="true"/> when (un)reserved.</returns>
    private bool reserveStock(MOrderLine[] lines)
    {
        var orderLines = new List<MOrderLine>(lines);
        var binding = isBinding();
        //	Force same Warehouse for all but SO/PO
        var headerWarehouseId = DOCSUBTYPESO_StandardOrder == getDocumentType().DocSubTypeSO
                                || MDocType.DOCBASETYPE_PurchaseOrder == getDocumentType().DocBaseType
            ? 0
            : M_Warehouse_ID;
        Log.Fine("Binding=" + binding + " - IsSOTrx=" + isSOTrx());
        // Always check and (un) Reserve Inventory
        // Calculate Reserve Stock
        foreach (var orderLine in orderLines)
        {
            //	Force same WH for all but SO/PO
            //	Check/set WH/Org
            forceSameWarehouseToLine(headerWarehouseId, orderLine);
            //	Binding
            var target = binding ? orderLine.QtyOrdered : 0m;
            var difference = (target ?? 0m) - (orderLine.QtyReserved ?? 0m) - (orderLine.QtyDelivered ?? 0m);
            if (difference != 0m)
            {
                var product = orderLine.getProduct();
                if (product is not null)
                {
                    if ("Y".Equals(product.IsStocked, StringComparison.Ordinal))
                    {
                        orderLine.reserveStock();
                        orderLine.SaveEx();
                        Log.Fine("Line=" + orderLine.Line
                                 + " - Target=" + target + ",Difference=" + difference
                                 + " - Ordered=" + orderLine.QtyOrdered
                                 + ",Reserved=" + orderLine.QtyReserved + ",Delivered=" + orderLine.QtyDelivered);
                    }
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Calculates the tax and the total of the order.
    /// </summary>
    /// <returns><see langword="true"/> when the tax total was calculated.</returns>
    public bool calculateTaxTotal()
    {
        Log.Fine("");
        //	Delete Taxes
        DB.ExecuteUpdateEx("DELETE C_OrderTax WHERE C_Order_ID=" + C_Order_ID, Get_TrxName());
        m_taxes = null;

        //	Lines
        var totalLines = 0m;
        var taxList = new List<int>();
        var orderLines = getLines(true, null);
        foreach (var orderLine in orderLines)
        {
            if (!taxList.Contains(orderLine.C_Tax_ID))
            {
                var orderTax = MOrderTax.get(orderLine, GetPrecision(), false, Get_TrxName()); //	current Tax
                if (orderTax is not null)
                {
                    orderTax.IsTaxIncluded = isTaxIncluded() ? "Y" : "N";
                    if (!orderTax.calculateTaxFromLines())
                    {
                        return false;
                    }

                    orderTax.SaveEx();
                    taxList.Add(orderLine.C_Tax_ID);
                }
            }

            totalLines += orderLine.LineNetAmt ?? 0m;
        }

        //	Taxes
        var grandTotal = totalLines;
        foreach (var orderTax in getTaxes(true))
        {
            var tax = orderTax.getTax();
            if (tax.IsSummary == "Y")
            {
                foreach (var childrenTax in tax.GetChildTaxes(false) ?? Array.Empty<MTax>())
                {
                    var taxAmount = childrenTax.CalculateTax(orderTax.TaxBaseAmt, isTaxIncluded(), GetPrecision());
                    var newOrderTax = new MOrderTax(GetCtx(), 0, Get_TrxName());
                    newOrderTax.SetClientOrg(this);
                    newOrderTax.setC_Order_ID(C_Order_ID);
                    newOrderTax.setC_Tax_ID(childrenTax.C_Tax_ID);
                    newOrderTax.setPrecision(GetPrecision());
                    newOrderTax.IsTaxIncluded = isTaxIncluded() ? "Y" : "N";
                    newOrderTax.setTaxBaseAmt(orderTax.TaxBaseAmt);
                    newOrderTax.setTaxAmt(taxAmount);
                    newOrderTax.SaveEx();
                    if (!isTaxIncluded())
                    {
                        grandTotal += taxAmount;
                    }
                }

                orderTax.DeleteEx(true, null);
                orderTax.SaveEx();
            }
            else
            {
                if (!isTaxIncluded())
                {
                    grandTotal += orderTax.TaxAmt ?? 0m;
                }
            }
        }

        Set_ValueNoCheck(COLUMNNAME_TotalLines, totalLines);
        Set_ValueNoCheck(COLUMNNAME_GrandTotal, grandTotal);
        return true;
    }

    /// <summary>
    /// Approves the document.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool approveIt()
    {
        Log.Info("approveIt - " + ToString());
        Set_ValueNoCheck(COLUMNNAME_IsApproved, "Y");
        return true;
    }

    /// <summary>
    /// Rejects the approval.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool rejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        Set_ValueNoCheck(COLUMNNAME_IsApproved, "N");
        return true;
    }

    /// <summary>
    /// Completes the document.
    /// </summary>
    /// <returns>New status (complete, in progress, invalid, waiting, …).</returns>
    public string completeIt()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        var DocSubTypeSO = dt.DocSubTypeSO;

        //	Just prepare
        if (DOCACTION_Prepare == DocAction)
        {
            setProcessed(false);
            return STATUS_InProgress;
        }

        //	Offers
        if (DOCSUBTYPESO_Proposal == DocSubTypeSO
            || DOCSUBTYPESO_Quotation == DocSubTypeSO)
        {
            //	Binding
            if (DOCSUBTYPESO_Quotation == DocSubTypeSO)
            {
                var orderLines = getLines(true, MOrderLine.COLUMNNAME_M_Product_ID);
                reserveStock(orderLines);
                //Calculate Sizes (Weight & Volume)
                calculateOrderSizes([.. orderLines]);
            }

            m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
            if (m_processMsg is not null)
            {
                return STATUS_Invalid;
            }

            m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
            if (m_processMsg is not null)
            {
                return STATUS_Invalid;
            }

            // Set the definite document number after completed (if needed)
            setDefiniteDocumentNo();
            setProcessed(true);
            return STATUS_Completed;
        }

        //	Waiting Payment - until we have a payment
        if (!m_forceCreation
            && DOCSUBTYPESO_PrepayOrder == DocSubTypeSO
            && C_Payment_ID == 0 && C_CashLine_ID == 0)
        {
            setProcessed(true);
            return STATUS_WaitingPayment;
        }

        //	Re-Check
        if (!m_justPrepared)
        {
            var status = prepareIt();
            if (STATUS_InProgress != status)
            {
                return status;
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMsg is not null)
        {
            return STATUS_Invalid;
        }

        //	Implicit Approval
        if (!Get_ValueAsBoolean(COLUMNNAME_IsApproved))
        {
            approveIt();
        }

        getLines(true, null);
        Log.Info(ToString());
        var info = new StringBuilder();

        var realTimePOS = MSysConfig.GetBooleanValue("REAL_TIME_POS", false, GetAD_Client_ID());

        //	Create SO Shipment - Force Shipment
        MInOut? shipment = null;
        if (DOCSUBTYPESO_OnCreditOrder == DocSubTypeSO //	(W)illCall(I)nvoice
            || DOCSUBTYPESO_WarehouseOrder == DocSubTypeSO //	(W)illCall(P)ickup
            || DOCSUBTYPESO_POSOrder == DocSubTypeSO //	(W)alkIn(R)eceipt
            || DOCSUBTYPESO_PrepayOrder == DocSubTypeSO)
        {
            if (DELIVERYRULE_Force != DeliveryRule)
            {
                DeliveryRule = DELIVERYRULE_Force;
            }

            //
            shipment = createShipment(dt, realTimePOS ? null : DateOrdered);
            if (shipment is null)
            {
                return DocActionInterface.STATUS_Invalid;
            }
            info.Append("@M_InOut_ID@: ").Append(shipment.DocumentNo);
            var shipmentMsg = shipment.GetProcessMsg();
            if (!global::Compiere.Util.Util.IsEmpty(shipmentMsg))
            {
                info.Append(" (").Append(shipmentMsg).Append(')');
            }
        } //	Shipment

        //	Create SO Invoice - Always invoice complete Order
        if (DOCSUBTYPESO_POSOrder == DocSubTypeSO
            || DOCSUBTYPESO_OnCreditOrder == DocSubTypeSO
            || DOCSUBTYPESO_PrepayOrder == DocSubTypeSO
            || DOCSUBTYPESO_InvoiceOrder == DocSubTypeSO)
        {
            var invoice = createInvoice(dt, shipment, realTimePOS ? null : DateOrdered);
            if (invoice is null)
            {
                return DocActionInterface.STATUS_Invalid;
            }
            if (shipment is not null)
            {
                shipment.Set_ValueOfColumn("C_Invoice_ID", invoice.GetID());
                shipment.SaveEx();
            }
            info.Append(" - @C_Invoice_ID@: ").Append(invoice.DocumentNo);
            var invoiceMsg = invoice.GetProcessMsg();
            if (!global::Compiere.Util.Util.IsEmpty(invoiceMsg))
            {
                info.Append(" (").Append(invoiceMsg).Append(')');
            }
        } //	Invoice

        //	Counter Documents
        var counter = createCounterDoc();
        if (counter is not null)
        {
            info.Append(" - @CounterDoc@: @Order@=").Append(counter.DocumentNo);
        }

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            if (info.Length > 0)
            {
                info.Append(" - ");
            }

            info.Append(valid);
            m_processMsg = info.ToString();
            return STATUS_Invalid;
        }

        // Set the definite document number after completed (if needed)
        setDefiniteDocumentNo();

        setProcessed(true);
        m_processMsg = info.ToString();
        //
        setDocAction(DOCACTION_Close);
        return STATUS_Completed;
    }

    /// <summary>
    /// Sets the definite document number after completion.
    /// </summary>
    private void setDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        if (dt.IsOverwriteDateOnComplete == "Y")
        {
            DateOrdered = DateTime.Now;
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            //	Gap: Java DB.getDocumentNo(C_DocType_ID, trxName, true, this) is not ported (MSequence only
            //	exposes GetNextID), so the definite document number is not assigned.
            Log.Warning("setDefiniteDocumentNo - document number sequence is not ported");
        }
    }

    /// <summary>
    /// Creates the counter document of this order.
    /// </summary>
    /// <returns>Counter order or <see langword="null"/>.</returns>
    private MOrder? createCounterDoc()
    {
        //	Is this itself a counter doc ?
        if (Ref_Order_ID != 0)
        {
            return null;
        }

        //	Org Must be linked to BPartner
        var org = MOrg.Get(GetCtx(), AD_Org_ID);
        var counterC_BPartner_ID = org.GetLinkedC_BPartner_ID(Get_TrxName());
        if (counterC_BPartner_ID == 0)
        {
            return null;
        }

        //	Business Partner needs to be linked to Org
        var bp = new MBPartner(GetCtx(), C_BPartner_ID, Get_TrxName());
        var counterAD_Org_ID = bp.GetAD_OrgBP_ID_Int();
        if (counterAD_Org_ID == 0)
        {
            return null;
        }

        var counterBP = new MBPartner(GetCtx(), counterC_BPartner_ID, Get_TrxName());
        var counterOrgInfo = MOrgInfo.Get(GetCtx(), counterAD_Org_ID, Get_TrxName());
        Log.Info("Counter BP=" + counterBP.Name);

        //	Document Type
        var C_DocTypeTarget_ID = 0;
        var counterDT = MDocTypeCounter.GetCounterDocType(GetCtx(), C_DocType_ID);
        if (counterDT is not null)
        {
            Log.Fine(counterDT.ToString());
            if (counterDT.IsCreateCounter != "Y" || counterDT.IsValid != "Y")
            {
                return null;
            }

            C_DocTypeTarget_ID = counterDT.Counter_C_DocType_ID;
        }
        else //	indirect
        {
            C_DocTypeTarget_ID = MDocTypeCounter.GetCounterDocType_ID(GetCtx(), C_DocType_ID);
            Log.Fine("Indirect C_DocTypeTarget_ID=" + C_DocTypeTarget_ID);
            if (C_DocTypeTarget_ID <= 0)
            {
                return null;
            }
        }

        //	Deep Copy
        var counter = copyFrom(this, DateOrdered,
            C_DocTypeTarget_ID, !isSOTrx(), true, false, Get_TrxName());
        //
        counter.AD_Org_ID = counterAD_Org_ID;
        counter.M_Warehouse_ID = counterOrgInfo?.M_Warehouse_ID ?? 0;
        //
        counter.setBPartner(counterBP);
        counter.DatePromised = DatePromised; // default is date ordered
        //	Refernces (Should not be required
        counter.SalesRep_ID = SalesRep_ID;
        counter.SaveEx(Get_TrxName());

        //	Update copied lines
        var counterLines = counter.getLines(true, null);
        for (var i = 0; i < counterLines.Length; i++)
        {
            var counterLine = counterLines[i];
            counterLine.setOrder(counter); //	copies header values (BP, etc.)
            counterLine.setPrice();
            counterLine.setTax();
            counterLine.SaveEx(Get_TrxName());
        }

        Log.Fine(counter.ToString());

        //	Document Action
        //	Gap: DocAction/DocumentEngine is not ported, so Java's counter.processIt(counterDT.getDocAction()) and the
        //	following save are not reproduced; the counter document keeps the initial status of its target type.
        return counter;
    }

    /// <summary>
    /// Voids the document; zeroes the quantities and reverses the linked documents.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool voidIt()
    {
        Log.Info(ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	Validate if exists almost a receipt
        if (!isSOTrx())
        {
            var documentType = MDocType.Get(GetCtx(), C_DocType_ID);
            var docSubTypeSO = documentType.DocSubTypeSO;
            if (DOCSUBTYPESO_WarehouseOrder == docSubTypeSO)
            {
                createReversals(true);
            }
            else
            {
                var receipts = new StringBuilder();
                foreach (var documentNo in getShipmentDocumentNos())
                {
                    receipts.Append(Env.NL);
                    //	Add document no
                    receipts.Append(documentNo);
                }

                //	Verify
                if (receipts.Length > 0)
                {
                    m_processMsg = "@SQLErrorReferenced@ @M_InOut_ID@ " + receipts;
                    return false;
                }
            }
        }

        var lines = getLines(true, MOrderLine.COLUMNNAME_M_Product_ID);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var old = line.QtyOrdered ?? 0m;
            if (old != 0m)
            {
                line.addDescription(Msg.GetMsg(GetCtx(), "Voided") + " (" + old + ")");
                line.setQty(0m);
                line.setLineNetAmt(0m);
                line.SaveEx(Get_TrxName());
            }

            //AZ Goodwill
            if (!isSOTrx())
            {
                deleteMatchPOCostDetail(line);
            }
        }

        // update taxes
        var taxes = getTaxes(true);
        foreach (var tax in taxes)
        {
            if (!tax.calculateTaxFromLines())
            {
                return false;
            }

            //	Save
            tax.SaveEx();
        }

        addDescription(Msg.GetMsg(GetCtx(), "Voided"));
        //	Clear Reservations
        if (!reserveStock(lines))
        {
            m_processMsg = "@Error@ @Undo@ @QtyReserved@ @From@ (@Voided@)";
            return false;
        }

        //Calculate Sizes (Weight & Volume)
        calculateOrderSizes([.. lines]);
        // UnLink All Requisitions
        //	Substitution for MRequisitionLine.unlinkC_Order_ID (MRequisitionLine is not ported): Java nulls
        //	C_OrderLine_ID on the requisition lines that point at one of this order's lines.
        DB.ExecuteUpdateEx("UPDATE M_RequisitionLine SET C_OrderLine_ID=NULL"
                           + " WHERE C_OrderLine_ID IN (SELECT C_OrderLine_ID FROM C_OrderLine WHERE C_Order_ID=?)",
            [GetID()], Get_TrxName());

        if (!createReversals(false))
        {
            return false;
        }

        /* globalqss - 2317928 - Reactivating/Voiding order must reset posted */
        MFactAcct.DeleteEx(Table_ID, C_Order_ID, Get_TrxName());
        Posted = "N";

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        setProcessed(true);
        setDocAction(DOCACTION_None);
        return true;
    }

    /// <summary>
    /// Creates the shipment/invoice reversals.
    /// </summary>
    /// <param name="enforcePO">Also reverse purchase orders.</param>
    /// <returns><see langword="true"/> when successful.</returns>
    private bool createReversals(bool enforcePO)
    {
        //	Cancel only Sales
        if (!isSOTrx() && !enforcePO)
        {
            return true;
        }

        Log.Info("createReversals");

        var info = new StringBuilder();

        //	Reverse All *Shipments*
        info.Append("@M_InOut_ID@:");
        foreach (var ship in GetShipments())
        {
            //	if closed - ignore
            if (DocActionInterface.STATUS_Closed == ship.DocStatus
                || DocActionInterface.STATUS_Reversed == ship.DocStatus
                || DocActionInterface.STATUS_Voided == ship.DocStatus)
            {
                continue;
            }
            ship.Set_TrxName(Get_TrxName());

            //	If not completed - void - otherwise reverse it
            if (DocActionInterface.STATUS_Completed != ship.DocStatus)
            {
                if (ship.VoidIt())
                {
                    ship.SetDocStatus(DocActionInterface.STATUS_Voided);
                }
            }
            else if (ship.ReverseCorrectIt()) //	completed shipment
            {
                ship.SetDocStatus(DocActionInterface.STATUS_Reversed);
                info.Append(' ').Append(ship.DocumentNo);
            }
            else
            {
                m_processMsg = "Could not reverse Shipment " + ship.ToString();
                return false;
            }
            ship.SetDocAction(DocActionInterface.ACTION_None);
            ship.SaveEx(Get_TrxName());
        } //	for all shipments

        //	Reverse All *Invoices*
        info.Append(" - @C_Invoice_ID@:");
        foreach (var invoice in GetInvoices())
        {
            //	if closed - ignore
            if (DocActionInterface.STATUS_Closed == invoice.DocStatus
                || DocActionInterface.STATUS_Reversed == invoice.DocStatus
                || DocActionInterface.STATUS_Voided == invoice.DocStatus)
            {
                continue;
            }
            invoice.Set_TrxName(Get_TrxName());

            //	If not completed - void - otherwise reverse it
            if (DocActionInterface.STATUS_Completed != invoice.DocStatus)
            {
                if (invoice.VoidIt())
                {
                    invoice.SetDocStatus(DocActionInterface.STATUS_Voided);
                }
            }
            else if (invoice.ReverseCorrectIt()) //	completed invoice
            {
                invoice.SetDocStatus(DocActionInterface.STATUS_Reversed);
                info.Append(' ').Append(invoice.DocumentNo);
            }
            else
            {
                m_processMsg = "@Error@ " + invoice.ToString();
                return false;
            }
            invoice.SetDocAction(DocActionInterface.ACTION_None);
            invoice.SaveEx(Get_TrxName());
        } //	for all invoices

        m_processMsg = info.ToString();
        return true;
    }

    /// <summary>
    /// Gets the document numbers of the shipments linked to this order.
    /// </summary>
    /// <remarks>Substitution for Java's <c>getShipments()</c> (<c>MInOut</c> is not ported): the
    /// <c>M_InOutLine</c> links of the order lines are followed with a scalar query.</remarks>
    /// <returns>Document numbers.</returns>
    private List<string> getShipmentDocumentNos()
        => getLinkedDocumentNos("SELECT DISTINCT io.DocumentNo FROM M_InOut io"
                                + " INNER JOIN M_InOutLine iol ON (iol.M_InOut_ID=io.M_InOut_ID)"
                                + " INNER JOIN C_OrderLine ol ON (iol.C_OrderLine_ID=ol.C_OrderLine_ID)"
                                + " WHERE ol.C_Order_ID=? ORDER BY io.DocumentNo");

    /// <summary>
    /// Gets the document numbers of the invoices linked to this order.
    /// </summary>
    /// <remarks>Substitution for Java's <c>getInvoices()</c> (<c>MInvoice</c> is not ported).</remarks>
    /// <returns>Document numbers.</returns>
    private List<string> getInvoiceDocumentNos()
        => getLinkedDocumentNos("SELECT DISTINCT i.DocumentNo FROM C_Invoice i"
                                + " INNER JOIN C_InvoiceLine il ON (il.C_Invoice_ID=i.C_Invoice_ID)"
                                + " INNER JOIN C_OrderLine ol ON (il.C_OrderLine_ID=ol.C_OrderLine_ID)"
                                + " WHERE ol.C_Order_ID=? ORDER BY i.DocumentNo");

    /// <summary>Runs a document-number query bound to this order.</summary>
    /// <param name="sql">Query with one parameter (the order id).</param>
    /// <returns>Document numbers.</returns>
    private List<string> getLinkedDocumentNos(string sql)
    {
        var list = new List<string>();
        try
        {
            using var statement = DB.PrepareStatement(sql, [GetID()], Get_TrxName());
            using var rs = statement.ExecuteReader();
            while (rs.Read())
            {
                list.Add(rs.IsDBNull(0) ? "" : rs.GetString(0));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return list;
    }

    /// <summary>
    /// Closes the document; cancels the quantities that were not delivered.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool closeIt()
    {
        Log.Info(ToString());
        // Before Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	Close Not delivered Qty - SO/PO
        var lines = getLines(true, MOrderLine.COLUMNNAME_M_Product_ID);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var old = line.QtyOrdered ?? 0m;
            if (old != (line.QtyDelivered ?? 0m))
            {
                line.QtyLostSales = (line.QtyOrdered ?? 0m) - (line.QtyDelivered ?? 0m);
                line.setQtyOrdered(line.QtyDelivered);
                //	QtyEntered unchanged
                line.addDescription("Close (" + old + ")");
                line.SaveEx(Get_TrxName());
            }
        }

        //	Clear Reservations
        if (!reserveStock(lines))
        {
            m_processMsg = "@FailedToUpdateReservations@";
            return false;
        }

        if (!calculateTaxTotal())
        {
            m_processMsg = "@ErrorCalculatingTax@";
            return false;
        }

        //Calculate Sizes (Weight & Volume)
        calculateOrderSizes([.. lines]);

        setProcessed(true);
        setDocAction(DOCACTION_None);
        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Re-opens a closed order, reversing the steps of <see cref="closeIt"/>.
    /// </summary>
    /// <returns>Empty string on success, otherwise the reason.</returns>
    public string reopenIt()
    {
        Log.Info(ToString());
        if (DOCSTATUS_Closed != DocStatus)
        {
            return "Not closed - can't reopen";
        }

        //
        var lines = getLines(true, MOrderLine.COLUMNNAME_M_Product_ID);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if ((line.QtyLostSales ?? 0m) != 0m)
            {
                line.QtyOrdered = (line.QtyLostSales ?? 0m) + (line.QtyDelivered ?? 0m);
                line.QtyLostSales = 0m;
                //	QtyEntered unchanged

                // Strip Close() tags from description
                var desc = line.Description ?? "";
                var pattern = new Regex("( \\| )?Close \\(.*\\)");
                var parts = pattern.Split(desc);
                desc = string.Concat(parts);
                line.Description = desc;
                line.SaveEx(Get_TrxName());
            }
        }

        //	Clear Reservations
        if (!reserveStock(lines))
        {
            const string failedToUpdateReservations = "@FailedToUpdateReservations@";
            m_processMsg = failedToUpdateReservations;
            return failedToUpdateReservations;
        }

        if (!calculateTaxTotal())
        {
            const string errorCalculatingTax = "@ErrorCalculatingTax@";
            m_processMsg = errorCalculatingTax;
            return errorCalculatingTax;
        }

        //Calculate Sizes (Weight & Volume)
        calculateOrderSizes([.. lines]);

        DocStatus = DOCSTATUS_Completed;
        setDocAction(DOCACTION_Close);
        this.SaveEx(Get_TrxName());
        return "";
    }

    /// <summary>
    /// Reverse correction — the same as void.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool reverseCorrectIt()
    {
        Log.Info(ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        return voidIt();
    }

    /// <summary>
    /// Reverse accrual — none for orders.
    /// </summary>
    /// <returns>Always <see langword="false"/>.</returns>
    public bool reverseAccrualIt()
    {
        Log.Info(ToString());
        // Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>
    /// Re-activates the document.
    /// </summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool reActivateIt()
    {
        Log.Info(ToString());
        // Before reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        var DocSubTypeSO = dt.DocSubTypeSO;

        //	Replace Prepay with POS to revert all doc
        if (DOCSUBTYPESO_PrepayOrder == DocSubTypeSO)
        {
            MDocType? newDT = null;
            var dts = MDocType.GetOfClient(GetCtx());
            for (var i = 0; i < dts.Length; i++)
            {
                var type = dts[i];
                if (DOCSUBTYPESO_PrepayOrder == type.DocSubTypeSO)
                {
                    if (type.IsDefault == "Y" || newDT is null)
                    {
                        newDT = type;
                    }
                }
            }

            if (newDT is null)
            {
                return false;
            }

            Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, newDT.C_DocType_ID);
        }

        //	PO - just re-open
        if (!isSOTrx())
        {
            Log.Info("Existing documents not modified - " + dt);
        }
        //	Reverse Direct Documents
        else if (DOCSUBTYPESO_OnCreditOrder == DocSubTypeSO //	(W)illCall(I)nvoice
                 || DOCSUBTYPESO_WarehouseOrder == DocSubTypeSO //	(W)illCall(P)ickup
                 || DOCSUBTYPESO_POSOrder == DocSubTypeSO) //	(W)alkIn(R)eceipt
        {
            if (!createReversals(false))
            {
                return false;
            }
        }
        else
        {
            Log.Info("Existing documents not modified - SubType=" + DocSubTypeSO);
        }

        /* globalqss - 2317928 - Reactivating/Voiding order must reset posted */
        MFactAcct.DeleteEx(Table_ID, C_Order_ID, Get_TrxName());
        Posted = "N";

        // After reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        setDocAction(DOCACTION_Complete);
        setProcessed(false);
        return true;
    }

    /// <summary>
    /// Gets the summary of the document.
    /// </summary>
    /// <returns>Summary.</returns>
    public string getSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	: Grand Total = 123.00 (#1)
        sb.Append(": ").Append(Msg.Translate(GetCtx(), "GrandTotal")).Append("=").Append(GrandTotal);
        if (m_lines is not null)
        {
            sb.Append(" (#").Append(m_lines.Length).Append(")");
        }

        //	 - Description
        if (Description is { Length: > 0 } description)
        {
            sb.Append(" - ").Append(description);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Gets the process message.
    /// </summary>
    /// <returns>Clear text error message.</returns>
    public string? getProcessMsg() => m_processMsg;

    /// <summary>
    /// Gets the document owner (responsible).
    /// </summary>
    /// <returns><c>AD_User_ID</c>.</returns>
    public int getDoc_User_ID() => SalesRep_ID;

    /// <summary>
    /// Gets the document approval amount.
    /// </summary>
    /// <returns>Amount.</returns>
    public decimal? getApprovalAmt() => GrandTotal;

    /// <summary>
    /// Deletes the matched purchase-order cost detail of a voided purchase order line (AZ Goodwill).
    /// </summary>
    /// <remarks>Substitution for <c>MMatchPO.getOrderLine</c> (<c>MMatchPO</c> is not ported): the number of matching
    /// <c>M_MatchPO</c> rows is counted with a scalar query.</remarks>
    /// <param name="line">Order line.</param>
    /// <returns>Always an empty string (as in Java).</returns>
    private string deleteMatchPOCostDetail(MOrderLine line)
    {
        // Get Account Schemas to delete MCostDetail
        var acctschemas = MAcctSchema.GetClientAcctSchema(GetCtx(), AD_Client_ID);
        for (var asn = 0; asn < acctschemas.Length; asn++)
        {
            var acctSchema = acctschemas[asn];
            if (acctSchema.IsSkipOrg(AD_Org_ID))
            {
                continue;
            }

            // update/delete Cost Detail and recalculate Current Cost
            var matchCount = DB.GetSQLValue(Get_TrxName(),
                "SELECT COUNT(*) FROM M_MatchPO WHERE C_OrderLine_ID=?", line.C_OrderLine_ID);
            // delete Cost Detail if the Matched PO has been deleted
            if (matchCount <= 0)
            {
                var cd = MCostDetail.Get(GetCtx(), "C_OrderLine_ID=?",
                    line.C_OrderLine_ID, line.M_AttributeSetInstance_ID,
                    acctSchema.C_AcctSchema_ID, Get_TrxName());
                if (cd is not null)
                {
                    cd.Processed = "N";
                    cd.Delete(true);
                }
            }
        }

        return "";
    }

    /// <summary>
    /// Whether the document status is complete, closed or reversed.
    /// </summary>
    /// <returns><see langword="true"/> for CO, CL or RE.</returns>
    public bool isComplete()
    {
        var ds = DocStatus;
        return DOCSTATUS_Completed == ds
               || DOCSTATUS_Closed == ds
               || DOCSTATUS_Reversed == ds;
    }

    /// <summary>
    /// Updates <c>IsDelivered</c> when all ordered quantities are delivered.
    /// </summary>
    /// <remarks>Java declares <c>throws SQLException</c>; .NET has no checked exceptions, so the provider exception
    /// propagates from the statement instead.</remarks>
    public void updateIsDelivered()
    {
        var query = "SELECT COUNT(*) FROM C_OrderLine WHERE C_Order_ID=? and QtyOrdered > QtyDelivered ";
        using var statement = DB.PrepareStatement(query, [GetID()], Get_TrxName());
        using var rs = statement.ExecuteReader();
        if (rs.Read())
        {
            var delta = rs.GetInt32(0);
            Set_ValueNoCheck(COLUMNNAME_IsDelivered, delta == 0 ? "Y" : "N");
        }
    }
}

/// <summary>
/// Order model — document-action (<c>DocAction</c>) part.
/// Third part of the port of <c>org.compiere.model.MOrder</c> (2,644 Java lines); the data-access/persistence half is
/// <c>MOrder.cs</c> and the document-processing half is <c>MOrder.PartB.cs</c>.
/// </summary>
/// <remarks>
/// <para>This part closes the documented gap that prevented <see cref="MOrder"/> from being consumed as a
/// <see cref="DocActionInterface"/> (the type declaration of the other two parts does not name the interface). The
/// interface is declared on this partial declaration only; C# unions the interfaces of all partial declarations, so no
/// edit of <c>MOrder.cs</c>/<c>MOrder.PartB.cs</c> is required. The interface members that the other two parts do not
/// already provide are implemented here.</para>
/// <para>Members shared with the other parts are deliberately <b>not</b> duplicated:</para>
/// <list type="bullet">
/// <item>The Java document actions themselves — <c>unlockIt</c>, <c>invalidateIt</c>, <c>prepareIt</c>,
/// <c>approveIt</c>, <c>rejectIt</c>, <c>completeIt</c>, <c>voidIt</c>, <c>closeIt</c>, <c>reopenIt</c>,
/// <c>reverseCorrectIt</c>, <c>reverseAccrualIt</c>, <c>reActivateIt</c>, <c>getSummary</c>, <c>getProcessMsg</c>,
/// <c>getDoc_User_ID</c> and <c>getApprovalAmt</c> — are already ported in <c>MOrder.PartB.cs</c> (Java lines
/// 1191-2602). The <see cref="DocActionInterface"/> members below are thin naming adapters that call them: Java uses
/// lower-camel-case names, the interface requires Pascal case, and C# is case-sensitive, so both spellings coexist on
/// the type exactly as <c>MInvoice</c>/<c>MInOut</c> expose the interface members next to their Java-named helpers.</item>
/// <item>The document-action helpers (<c>reserveStock</c>, <c>calculateTaxTotal</c>, <c>calculateOrderSizes</c>,
/// <c>explodeBOM</c>, <c>createCounterDoc</c>, <c>createReversals</c>, <c>setDefiniteDocumentNo</c>,
/// <c>deleteMatchPOCostDetail</c>, <c>getDocumentType</c>, <c>isBinding</c>, …) already exist in PartB and are called
/// as they are.</item>
/// </list>
/// <para>Helpers that were still missing and are therefore ported here (the two creation helpers of the
/// document-action block): <c>createShipment</c> (Java lines 1908-1950) and <c>createInvoice</c> (Java lines
/// 1959-2022). In Java they are called only from <c>completeIt</c> (<c>createShipment</c> at line 1833,
/// <c>createInvoice</c> at line 1848). In this port <c>completeIt</c> lives in <c>MOrder.PartB.cs</c> and currently raises
/// <see cref="NotSupportedException"/> at those two call sites (a documented gap of that file). Since this part must not
/// edit PartB, the two helpers are ported here ready to be called and are activated by replacing those two
/// <c>throw</c> statements in PartB with
/// <c>shipment = createShipment(dt, realTimePOS ? null : DateOrdered);</c> /
/// <c>invoice = createInvoice(dt, shipment, realTimePOS ? null : DateOrdered);</c> (plus the <c>realTimePOS</c>
/// <c>MSysConfig</c> read and the document-number <c>info</c> appends that the Java code performs around them).
/// They are the only members of this part that PartB does not yet call.</para>
/// <para>Engine integration: <see cref="ProcessIt"/> is a line-for-line port of Java <c>processIt(String)</c> (lines
/// 1175-1180) and uses the ported <see cref="DocumentEngine"/> (<c>Compiere.Process</c>). The engine's action validation,
/// dispatch, status transitions, <see cref="DocActionInterface.SetDocStatus"/> call-backs and the immediate-posting
/// decision are the ported Java logic; the posting step itself (<c>org.compiere.acct.Doc</c>) is not ported and the
/// engine raises <see cref="NotSupportedException"/> there, as documented on <see cref="DocumentEngine"/>.</para>
/// <para>Other deviations, all mirroring the ported sibling classes: <c>ReportEngine</c>/<c>java.io.File</c> are not
/// ported, so <see cref="CreatePDF"/> returns <see langword="null"/> on the Java failure path (as
/// <c>MInvoice.CreatePDF</c> and <c>MInOut.CreatePDF</c> do); <c>DB.getDocumentNo</c> is not ported, as documented in
/// <c>MOrder.PartB.setDefiniteDocumentNo</c>.</para>
/// </remarks>
public partial class MOrder : DocActionInterface
{
    // ------------------------------------------------------------------
    // Java lines 1170-1185: document processing entry point
    // ------------------------------------------------------------------

    /// <summary>
    /// Processes the document through the document engine.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>processIt(String processAction)</c> (lines 1175-1180):
    /// <c>m_processMsg = null; DocumentEngine engine = new DocumentEngine(this, getDocStatus());
    /// return engine.processIt(processAction, getDocAction());</c>.
    /// </remarks>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> when the action was performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, DocStatus);
        return engine.ProcessIt(processAction, DocAction);
    }

    // ------------------------------------------------------------------
    // DocAction contract — adapters onto the PartB implementations
    // ------------------------------------------------------------------

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <remarks>
    /// <c>X_C_Order.DocStatus</c> has a setter in this port, so the generated setter is used; no
    /// <c>Set_ValueOfColumn</c> fallback is needed.
    /// </remarks>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Unlocks the document (Java <c>unlockIt</c>, lines 1191-1196).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool UnlockIt() => unlockIt();

    /// <summary>Invalidates the document (Java <c>invalidateIt</c>, lines 1202-1207).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool InvalidateIt() => invalidateIt();

    /// <summary>Prepares the document (Java <c>prepareIt</c>, lines 1230-1384).</summary>
    /// <returns>New status (in progress or invalid).</returns>
    public string? PrepareIt() => prepareIt();

    /// <summary>Approves the document (Java <c>approveIt</c>, lines 1737-1742).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ApproveIt() => approveIt();

    /// <summary>Rejects the approval (Java <c>rejectIt</c>, lines 1748-1753).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool RejectIt() => rejectIt();

    /// <summary>Completes the document (Java <c>completeIt</c>, lines 1760-1885).</summary>
    /// <returns>New status (complete, in progress, invalid, waiting, …).</returns>
    public string? CompleteIt() => completeIt();

    /// <summary>Voids the document (Java <c>voidIt</c>, lines 2109-2193).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool VoidIt() => voidIt();

    /// <summary>Closes the document (Java <c>closeIt</c>, lines 2284-2330).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool CloseIt() => closeIt();

    /// <summary>Reverse correction (Java <c>reverseCorrectIt</c>, lines 2394-2408).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ReverseCorrectIt() => reverseCorrectIt();

    /// <summary>Reverse accrual (Java <c>reverseAccrualIt</c>, lines 2414-2428).</summary>
    /// <returns>Always <see langword="false"/> for orders, as in Java.</returns>
    public bool ReverseAccrualIt() => reverseAccrualIt();

    /// <summary>Re-activates the document (Java <c>reActivateIt</c>, lines 2434-2495).</summary>
    /// <returns><see langword="true"/> when successful.</returns>
    public bool ReActivateIt() => reActivateIt();

    /// <summary>Gets the summary (Java <c>getSummary</c>, lines 2502-2515).</summary>
    /// <returns>Summary.</returns>
    public string? GetSummary() => getSummary();

    /// <summary>Gets the document info (Java <c>getDocumentInfo</c>, lines 614-618).</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo() => getDocumentInfo();

    /// <summary>Gets the process message (Java <c>getProcessMsg</c>, lines 2521-2524).</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg() => getProcessMsg();

    /// <summary>Gets the document owner (Java <c>getDoc_User_ID</c>, lines 2530-2533).</summary>
    /// <returns><c>AD_User_ID</c>.</returns>
    public int GetDoc_User_ID() => getDoc_User_ID();

    /// <summary>Gets the approval amount (Java <c>getApprovalAmt</c>, lines 2539-2542).</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt() => getApprovalAmt();

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Sets the document action (Java <c>setDocAction(String)</c>, lines 870-873).</summary>
    /// <param name="docAction">Document action.</param>
    public void SetDocAction(string? docAction) => setDocAction(docAction);

    /// <summary>Returns the order currency (DocAction contract).</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID() => C_Currency_ID;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();

    /// <summary>
    /// Creates the PDF (DocAction contract; Java <c>createPDF()</c>, lines 624-636).
    /// </summary>
    /// <remarks>
    /// GAP: Java creates a temporary file and renders it with <c>ReportEngine</c>; neither <c>ReportEngine</c> nor
    /// <c>java.io.File</c> exists in this port. The Java <c>catch</c> path is reproduced (log and return
    /// <see langword="null"/>), which is what <c>MInvoice.CreatePDF</c>/<c>MInOut.CreatePDF</c> do as well.
    /// </remarks>
    /// <returns><see langword="null"/>, see the remarks.</returns>
    public string? CreatePDF()
    {
        Log.Severe("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    // ------------------------------------------------------------------
    // Java lines 1902-2022: the two missing creation helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Creates and completes the shipment of the order.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>createShipment(MDocType, Timestamp)</c> (lines 1908-1950). The shipment is created with the
    /// document type's shipment document type, one line per ordered-but-not-delivered quantity, and completed through
    /// <see cref="MInOut.ProcessIt"/>; the Java <c>MInOut</c>/<c>MInOutLine</c> models are ported, so the Java body is
    /// reproduced as is. Substitutions: <c>Timestamp</c> → <see cref="DateTime"/>; <c>BigDecimal</c> →
    /// <see cref="decimal"/>?; <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>.
    /// <para>STAGED: in Java this helper is called only from <c>completeIt</c> (line 1833). The ported
    /// <c>completeIt</c> is in <c>MOrder.PartB.cs</c> and still raises <see cref="NotSupportedException"/> there, so this
    /// helper has no caller until that stub is replaced (see the type remarks). It is ported here so the document-action
    /// block is complete and the PartB stub can be replaced by a call without any further derivation.</para>
    /// </remarks>
    /// <param name="dt">Order document type.</param>
    /// <param name="movementDate">Optional movement date (default today).</param>
    /// <returns>The completed shipment, or <see langword="null"/>.</returns>
    private MInOut? createShipment(MDocType dt, DateTime? movementDate)
    {
        Log.Info("For " + dt);
        var shipment = new MInOut(this, dt.C_DocTypeShipment_ID, movementDate);
        shipment.SaveEx(Get_TrxName());
        //
        var oLines = getLines(true, null);
        for (var i = 0; i < oLines.Length; i++)
        {
            var oLine = oLines[i];
            //
            var ioLine = new MInOutLine(shipment);
            //	Qty = Ordered - Delivered
            var movementQty = (oLine.QtyOrdered ?? 0m) - (oLine.QtyDelivered ?? 0m);
            //	Location
            var M_Locator_ID = MStorage.GetM_Locator_ID(oLine.M_Warehouse_ID,
                oLine.M_Product_ID, oLine.M_AttributeSetInstance_ID,
                movementQty, Get_TrxName());
            if (M_Locator_ID == 0) //	Get default Location
            {
                var wh = MWarehouse.Get(GetCtx(), oLine.M_Warehouse_ID);
                M_Locator_ID = wh!.GetDefaultLocator().M_Locator_ID;
            }
            //
            ioLine.SetOrderLine(oLine, M_Locator_ID, movementQty);
            ioLine.SetQty(movementQty);
            if ((oLine.QtyEntered ?? 0m).CompareTo(oLine.QtyOrdered ?? 0m) != 0)
            {
                ioLine.SetQtyEntered(Math.Round(movementQty
                    * (oLine.QtyEntered ?? 0m)
                    / (oLine.QtyOrdered ?? 0m), 6, MidpointRounding.AwayFromZero));
            }

            ioLine.SaveEx(Get_TrxName());
        }

        //	Manually Process Shipment
        shipment.ProcessIt(DocActionInterface.ACTION_Complete);
        shipment.SaveEx(Get_TrxName());
        if (!DocActionInterface.STATUS_Completed.Equals(shipment.GetDocStatus()))
        {
            m_processMsg = "@M_InOut_ID@: " + shipment.GetProcessMsg();
            return null;
        }

        return shipment;
    }

    /// <summary>
    /// Creates and completes the invoice of the order, from the shipment when one is given.
    /// </summary>
    /// <remarks>
    /// Port of Java <c>createInvoice(MDocType, MInOut, Timestamp)</c> (lines 1959-2022). With a shipment the invoice
    /// lines are copied from the shipment lines (quantity = delivered) and the shipment lines are flagged invoiced;
    /// without one they are copied from the order lines (quantity = ordered - invoiced). The invoice is completed
    /// through <see cref="MInvoice.ProcessIt"/> and the cash line is copied back to the order, as in Java.
    /// Substitutions: <c>Timestamp</c> → <see cref="DateTime"/>; <c>BigDecimal</c> → <see cref="decimal"/>?;
    /// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>.
    /// <para>STAGED: in Java this helper is called only from <c>completeIt</c> (line 1848). The ported
    /// <c>completeIt</c> is in <c>MOrder.PartB.cs</c> and still raises <see cref="NotSupportedException"/> there, so this
    /// helper has no caller until that stub is replaced (see the type remarks).</para>
    /// </remarks>
    /// <param name="dt">Order document type.</param>
    /// <param name="shipment">Optional shipment used as the invoice base.</param>
    /// <param name="invoiceDate">Invoice date.</param>
    /// <returns>The completed invoice, or <see langword="null"/>.</returns>
    private MInvoice? createInvoice(MDocType dt, MInOut? shipment, DateTime? invoiceDate)
    {
        Log.Info(dt.ToString());
        var invoice = new MInvoice(this, dt.C_DocTypeInvoice_ID, invoiceDate);
        invoice.SaveEx(Get_TrxName());

        //	If we have a Shipment - use that as a base
        if (shipment is not null)
        {
            if (INVOICERULE_AfterDelivery != InvoiceRule)
            {
                InvoiceRule = INVOICERULE_AfterDelivery;
            }

            //
            var sLines = shipment.GetLines(false);
            for (var i = 0; i < sLines.Length; i++)
            {
                var sLine = sLines[i];
                //
                var iLine = new MInvoiceLine(invoice);
                iLine.setShipLine(sLine);
                //	Qty = Delivered
                if (sLine.SameOrderLineUOM())
                {
                    iLine.setQtyEntered(sLine.QtyEntered);
                }
                else
                {
                    iLine.setQtyEntered(sLine.GetMovementQty());
                }

                iLine.setQtyInvoiced(sLine.GetMovementQty());
                iLine.SaveEx(Get_TrxName());
                //
                sLine.IsInvoiced = "Y";
                sLine.SaveEx(Get_TrxName());
            }
        }
        else //	Create Invoice from Order
        {
            if (INVOICERULE_Immediate != InvoiceRule)
            {
                InvoiceRule = INVOICERULE_Immediate;
            }

            //
            var oLines = getLines();
            for (var i = 0; i < oLines.Length; i++)
            {
                var oLine = oLines[i];
                //
                var iLine = new MInvoiceLine(invoice);
                iLine.setOrderLine(oLine);
                //	Qty = Ordered - Invoiced
                iLine.setQtyInvoiced((oLine.QtyOrdered ?? 0m) - (oLine.QtyInvoiced ?? 0m));
                if ((oLine.QtyOrdered ?? 0m).CompareTo(oLine.QtyEntered ?? 0m) == 0)
                {
                    iLine.setQtyEntered(iLine.QtyInvoiced);
                }
                else
                {
                    iLine.setQtyEntered(Math.Round((iLine.QtyInvoiced ?? 0m)
                        * (oLine.QtyEntered ?? 0m)
                        / (oLine.QtyOrdered ?? 0m), 12, MidpointRounding.AwayFromZero));
                }

                iLine.SaveEx(Get_TrxName());
            }
        }

        //	Manually Process Invoice
        invoice.ProcessIt(DocActionInterface.ACTION_Complete);
        invoice.SaveEx(Get_TrxName());
        C_CashLine_ID = invoice.C_CashLine_ID;
        if (!DocActionInterface.STATUS_Completed.Equals(invoice.GetDocStatus()))
        {
            m_processMsg = "@C_Invoice_ID@: " + invoice.GetProcessMsg();
            return null;
        }

        return invoice;
    }

    /// <summary>
    /// Gets the invoices of the order (Java <c>getInvoices()</c>).
    /// </summary>
    /// <returns>invoices.</returns>
    public MInvoice[] GetInvoices()
    {
        const string whereClause = "EXISTS (SELECT 1 FROM C_InvoiceLine il, C_OrderLine ol"
                                   + " WHERE il.C_Invoice_ID=C_Invoice.C_Invoice_ID"
                                   + " AND il.C_OrderLine_ID=ol.C_OrderLine_ID"
                                   + " AND ol.C_Order_ID=?)";
        List<MInvoice> list = new Query(GetCtx(), I_C_Invoice.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy("C_Invoice_ID DESC")
            .List<MInvoice>();
        return [.. list];
    }

    /// <summary>
    /// Gets the shipments of the order (Java <c>getShipments()</c>).
    /// </summary>
    /// <returns>shipments.</returns>
    public MInOut[] GetShipments()
    {
        const string whereClause = "EXISTS (SELECT 1 FROM M_InOutLine iol, C_OrderLine ol"
                                   + " WHERE iol.M_InOut_ID=M_InOut.M_InOut_ID"
                                   + " AND iol.C_OrderLine_ID=ol.C_OrderLine_ID"
                                   + " AND ol.C_Order_ID=?)";
        List<MInOut> list = new Query(GetCtx(), I_M_InOut.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy("M_InOut_ID DESC")
            .List<MInOut>();
        return [.. list];
    }}
