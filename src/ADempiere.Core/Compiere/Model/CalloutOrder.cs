using System.Globalization;
using System.Reflection;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Order Callouts.
/// Port of <c>org.compiere.model.CalloutOrder</c> (1,313 lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Base class</b>: Java extends <c>CalloutEngine implements Callout</c>. Neither
/// <c>org.compiere.model.Callout</c> nor <c>org.compiere.model.CalloutEngine</c> is ported (GridTab's own callout
/// dispatch documents the same gap), so this class has no base class. Its public <see cref="Start"/> reproduces
/// <c>CalloutEngine.start(Properties, String, int, GridTab, GridField, Object, Object)</c> — including the reflective
/// method lookup, the 5/6-argument contract and the exception-to-message conversion — and has exactly the signature the
/// ported <c>GridTab.ProcessCallout</c> locates by reflection
/// (<c>(IDictionary&lt;string,object?&gt;, string, int, GridTab, GridField, object?, object?)</c>).</description></item>
/// <item><description><b>Method names</b>: every ported member is PascalCase, while Java's callout names (and the
/// <c>AD_Column.Callout</c> strings, e.g. <c>org.compiere.model.CalloutOrder.docType</c>) are lowerCamelCase.
/// <see cref="Start"/> therefore tries the Java name and then its PascalCase form (<c>docType</c> →
/// <see cref="DocType"/>). <c>CalloutEngine.getMethod</c>'s "invalid no of arguments" check is kept.</description></item>
/// <item><description><b>Constants</b>: <c>MOrder.DocSubTypeSO_*</c> and <c>X_C_Order.DELIVERYRULE_*</c>/
/// <c>INVOICERULE_*</c>/<c>PAYMENTRULE_*</c> are not emitted as public constants by the port's domain generator (the
/// ported <c>MOrder</c> redeclares the same values privately for the same reason), so the values used here are
/// redeclared privately with identical strings.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, context)</c>/<c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with
/// <see cref="Env.TAB_INFO"/>, exactly the Java calls; the window-context helpers below carry the remaining Java bodies
/// (the same approach the ported <c>GridTab</c>/<c>GridField</c> take); <c>Env.isSOTrx(ctx, WindowNo)</c> is written as
/// <c>Env.GetContext(ctx, WindowNo, "IsSOTrx") == "Y"</c>, which is exactly its Java body.</description></item>
/// <item><description><b>MProduct</b>: <c>getEnvAttributeSetInstance</c> and the generated <c>getM_AttributeSetInstance()</c>
/// PO accessor are not part of the ported <c>MProduct</c>; <see cref="GetEnvAttributeSetInstance"/> reproduces the Java
/// method verbatim and the PO accessor is replaced by the <c>M_AttributeSetInstance_ID</c> column it wraps.</description></item>
/// <item><description><b>MSequence</b>: <c>MSequence.getPreliminaryNoByYear</c> is not part of the ported (static)
/// <c>MSequence</c>, which only exposes <c>GetNextID</c>; <see cref="GetPreliminaryNoByYear"/> reproduces its Java
/// body.</description></item>
/// <item><description><b>Numeric/date types</b>: <c>BigDecimal</c> → <see cref="decimal"/>? ,
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/> through
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/>, <c>Timestamp</c> → <see cref="DateTime"/>?,
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>
/// with <c>DbDataReader</c> and the JDBC-semantics accessors of <see cref="JdbcRead"/>.
/// <c>Env.ZERO</c> is written as <c>0m</c> (the ported <see cref="Env"/> declares no <c>ZERO</c>).</description></item>
/// <item><description><b>Null handling</b>: where Java's <c>BigDecimal</c>/<c>Integer</c> casts and
/// <c>.equals(...)</c> would raise an NPE on a null tab value, the port falls back to <c>0m</c>/<c>0</c> and to a
/// null-safe string comparison. Java's <c>!x.equals(Env.ZERO)</c> (which is scale-sensitive in
/// <c>BigDecimal.equals</c>) is written as a value comparison.</description></item>
/// <item><description><b>Unused Java locals</b>: the Java <c>SOCreditStatus</c> local of <c>bPartner</c> is read from the
/// result set and never used; it is omitted rather than carried as an unused variable.</description></item>
/// </list>
/// </remarks>
public class CalloutOrder
{
    /// <summary>Sales Order Sub Type - SO (Java <c>MOrder.DocSubTypeSO_Standard</c>).</summary>
    private const string DocSubTypeSO_Standard = "SO";

    /// <summary>Document sub type - WR (Java <c>MOrder.DocSubTypeSO_POS</c>).</summary>
    private const string DocSubTypeSO_POS = "WR";

    /// <summary>Document sub type - PR (Java <c>MOrder.DocSubTypeSO_Prepay</c>).</summary>
    private const string DocSubTypeSO_Prepay = "PR";

    /// <summary>Document sub type - WI (Java <c>MOrder.DocSubTypeSO_OnCredit</c>).</summary>
    private const string DocSubTypeSO_OnCredit = "WI";

    /// <summary>Document sub type - IO (Java <c>MOrder.DocSubTypeSO_InvoiceOrder</c>).</summary>
    private const string DocSubTypeSO_InvoiceOrder = "IO";

    /// <summary>Delivery rule - Availability (Java <c>X_C_Order.DELIVERYRULE_Availability</c>).</summary>
    private const string DELIVERYRULE_Availability = "A";

    /// <summary>Delivery rule - AfterReceipt (Java <c>X_C_Order.DELIVERYRULE_AfterReceipt</c>).</summary>
    private const string DELIVERYRULE_AfterReceipt = "R";

    /// <summary>Delivery rule - Force (Java <c>X_C_Order.DELIVERYRULE_Force</c>).</summary>
    private const string DELIVERYRULE_Force = "F";

    /// <summary>Invoice rule - Immediate (Java <c>X_C_Order.INVOICERULE_Immediate</c>).</summary>
    private const string INVOICERULE_Immediate = "I";

    /// <summary>Invoice rule - AfterDelivery (Java <c>X_C_Order.INVOICERULE_AfterDelivery</c>).</summary>
    private const string INVOICERULE_AfterDelivery = "D";

    /// <summary>Payment rule - OnCredit (Java <c>X_C_Order.PAYMENTRULE_OnCredit</c>).</summary>
    private const string PAYMENTRULE_OnCredit = "P";

    /// <summary>Payment rule - Cash (Java <c>X_C_Order.PAYMENTRULE_Cash</c>).</summary>
    private const string PAYMENTRULE_Cash = "B";

    /// <summary>Logger (Java <c>CalloutEngine.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CalloutOrder));

    /// <summary>Debug steps (Java field).</summary>
    private readonly bool steps = false;

    /// <summary>The tab being processed (Java <c>CalloutEngine.m_mTab</c>; only <see cref="IsCalloutActive"/> needs it).</summary>
    private GridTab? m_mTab;

    /// <summary>
    /// Start Callout (Java <c>CalloutEngine.start</c>, which implements <c>Callout.start</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="methodName">Method name, as listed in the callout definition.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <exception cref="ArgumentException">No method name, or the method does not exist / has a wrong argument count.</exception>
    public string? Start(IDictionary<string, object?> ctx, string methodName, int windowNo,
        GridTab mTab, GridField mField, object? value, object? oldValue)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            throw new ArgumentException("No Method Name");
        }

        m_mTab = mTab;

        //
        string? retValue = "";
        var msg = new StringBuilder(methodName).Append(" - ")
            .Append(mField.GetColumnName())
            .Append('=').Append(value)
            .Append(" (old=").Append(oldValue)
            .Append(") {active=").Append(IsCalloutActive()).Append('}');
        if (!IsCalloutActive())
        {
            Log.Info(msg.ToString());
        }

        // Find Method
        var method = GetMethod(methodName);
        if (method is null)
        {
            throw new ArgumentException("Method not found: " + methodName);
        }

        var argLength = method.GetParameters().Length;
        if (argLength is not (5 or 6))
        {
            throw new ArgumentException("Method " + methodName + " has invalid no of arguments: " + argLength);
        }

        // Call Method
        try
        {
            object?[] args = argLength == 6
                ? [ctx, windowNo, mTab, mField, value, oldValue]
                : [ctx, windowNo, mTab, mField, value];
            retValue = (string?)method.Invoke(this, args);
        }
        catch (Exception e)
        {
            var ex = e.InnerException ?? e; // Java: InvocationTargetException.getCause()
            Log.Log(LogLevel.Severe, "start: " + methodName, ex);
            // Java: retValue = ex.getLocalizedMessage(); if (retValue == null) retValue = ex.toString();
            retValue = ex.Message;
        }
        finally
        {
            m_mTab = null;
        }

        return retValue;
    }

    /// <summary>
    /// Order Header Change - DocType.
    /// <para>- InvoiceRule/DeliveryRule/PaymentRule; - temporary Document.</para>
    /// Context: DocSubTypeSO, HasCharges. (re-sets Business Partner info if required)
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string DocType(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cDocTypeId = value as int?; //	Actually C_DocTypeTarget_ID
        if (cDocTypeId is not { } docTypeId || docTypeId == 0)
        {
            return "";
        }

        //	Re-Create new DocNo, if there is a doc number already
        //	and the existing source used a different Sequence number
        var oldDocNo = mTab.GetValue("DocumentNo") as string;
        var newDocNo = oldDocNo is null;
        if (oldDocNo is not null && oldDocNo.StartsWith('<') && oldDocNo.EndsWith('>'))
        {
            newDocNo = true;
        }

        var oldCDocTypeId = mTab.GetValue("C_DocType_ID") as int?;

        var sql = "SELECT d.DocSubTypeSO,d.HasCharges,'N'," //	1..3
                  + "d.IsDocNoControlled,s.CurrentNext,s.CurrentNextSys," //  4..6
                  + "s.AD_Sequence_ID,d.IsSOTrx, " //	7..8
                  + "s.StartNewYear, s.DateColumn " //  9..10
                  + "FROM C_DocType d, AD_Sequence s "
                  + "WHERE C_DocType_ID=?" //	#1
                  + " AND d.DocNoSequence_ID=s.AD_Sequence_ID(+)";
        try
        {
            var adSequenceId = 0;

            //	Get old AD_SeqNo for comparison
            if (!newDocNo && oldCDocTypeId is { } oldType && oldType != 0)
            {
                using var oldStatement = DB.PrepareStatement(sql, [oldType], null);
                using var oldReader = oldStatement.ExecuteReader();
                if (oldReader.Read())
                {
                    adSequenceId = JdbcRead.GetInt(oldReader, 6);
                }
            }

            var docSubTypeSO = "";
            var isSOTrx = true;
            {
                using var statement = DB.PrepareStatement(sql, [docTypeId], null);
                using var rs = statement.ExecuteReader();
                if (rs.Read()) //	we found document type
                {
                    //	Set Context:	Document Sub Type for Sales Orders
                    docSubTypeSO = JdbcRead.GetString(rs, 0) ?? "--";
                    SetContext(ctx, windowNo, "OrderType", docSubTypeSO);
                    //	No Drop Ship other than Standard
                    if (!DocSubTypeSO_Standard.Equals(docSubTypeSO))
                    {
                        mTab.SetValue("IsDropShip", "N");
                    }

                    //	Delivery Rule
                    if (DocSubTypeSO_POS.Equals(docSubTypeSO))
                    {
                        mTab.SetValue("DeliveryRule", DELIVERYRULE_Force);
                    }
                    else if (DocSubTypeSO_Prepay.Equals(docSubTypeSO))
                    {
                        mTab.SetValue("DeliveryRule", DELIVERYRULE_AfterReceipt);
                    }
                    else
                    {
                        mTab.SetValue("DeliveryRule", DELIVERYRULE_Availability);
                    }

                    //	Invoice Rule
                    if (DocSubTypeSO_POS.Equals(docSubTypeSO)
                        || DocSubTypeSO_Prepay.Equals(docSubTypeSO)
                        || DocSubTypeSO_OnCredit.Equals(docSubTypeSO))
                    {
                        mTab.SetValue("InvoiceRule", INVOICERULE_Immediate);
                    }
                    else
                    {
                        mTab.SetValue("InvoiceRule", INVOICERULE_AfterDelivery);
                    }

                    //	Payment Rule - POS Order
                    if (DocSubTypeSO_POS.Equals(docSubTypeSO) || DocSubTypeSO_InvoiceOrder.Equals(docSubTypeSO))
                    {
                        mTab.SetValue("PaymentRule", PAYMENTRULE_Cash);
                    }
                    else
                    {
                        mTab.SetValue("PaymentRule", PAYMENTRULE_OnCredit);
                    }

                    //	IsSOTrx
                    if (JdbcRead.GetString(rs, 7) == "N")
                    {
                        isSOTrx = false;
                    }

                    //	Set Context:
                    SetContext(ctx, windowNo, "HasCharges", JdbcRead.GetString(rs, 1));

                    //	DocumentNo
                    if (JdbcRead.GetString(rs, 3) == "Y") //	IsDocNoControlled
                    {
                        if (!newDocNo && adSequenceId != JdbcRead.GetInt(rs, 6))
                        {
                            newDocNo = true;
                        }

                        if (newDocNo)
                        {
                            if (Ini.IsPropertyBool(Ini.P_ADEMPIERESYS)
                                && Env.GetAD_Client_ID(Env.GetCtx()) < 1000000)
                            {
                                mTab.SetValue("DocumentNo", "<" + JdbcRead.GetString(rs, 5) + ">");
                            }
                            else
                            {
                                if (JdbcRead.GetString(rs, 8) == "Y")
                                {
                                    var dateColumn = JdbcRead.GetString(rs, 9);
                                    mTab.SetValue("DocumentNo",
                                        "<" + GetPreliminaryNoByYear(mTab, JdbcRead.GetInt(rs, 6), dateColumn, null)
                                            + ">");
                                }
                                else
                                {
                                    mTab.SetValue("DocumentNo", "<" + JdbcRead.GetString(rs, 4) + ">");
                                }
                            }
                        }
                    }
                }
            }

            //  When BPartner is changed, the Rules are not set if
            //  it is a POS or Credit Order (i.e. defaults from Standard BPartner)
            //  This re-reads the Rules and applies them.
            if (DocSubTypeSO_POS.Equals(docSubTypeSO)
                || DocSubTypeSO_Prepay.Equals(docSubTypeSO)) //  not for POS/PrePay
            {
            }
            else
            {
                sql = "SELECT PaymentRule,C_PaymentTerm_ID," //  1..2
                      + "InvoiceRule,DeliveryRule," //  3..4
                      + "FreightCostRule,DeliveryViaRule, " //  5..6
                      + "PaymentRulePO,PO_PaymentTerm_ID "
                      + "FROM C_BPartner "
                      + "WHERE C_BPartner_ID=?"; //	#1
                var cBPartnerId = GetContextAsInt(ctx, windowNo, "C_BPartner_ID");
                using var pstmt = DB.PrepareStatement(sql, [cBPartnerId], null);
                //
                using var bpReader = pstmt.ExecuteReader();
                if (bpReader.Read())
                {
                    //	PaymentRule
                    var s = JdbcRead.GetString(bpReader, isSOTrx ? "PaymentRule" : "PaymentRulePO");
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (isSOTrx && (s.Equals("B", StringComparison.Ordinal)
                                        || s.Equals("S", StringComparison.Ordinal)
                                        || s.Equals("U", StringComparison.Ordinal))) //	No Cash/Check/Transfer for SO_Trx
                        {
                            s = "P"; //  Payment Term
                        }

                        if (!isSOTrx && s.Equals("B", StringComparison.Ordinal)) //	No Cash for PO_Trx
                        {
                            s = "P"; //  Payment Term
                        }

                        mTab.SetValue("PaymentRule", s);
                    }

                    //	Payment Term
                    var paymentTermColumn = isSOTrx ? "C_PaymentTerm_ID" : "PO_PaymentTerm_ID";
                    var paymentTermOrdinal = bpReader.GetOrdinal(paymentTermColumn);
                    if (!bpReader.IsDBNull(paymentTermOrdinal))
                    {
                        mTab.SetValue("C_PaymentTerm_ID", JdbcRead.GetInt(bpReader, paymentTermOrdinal));
                    }

                    //	InvoiceRule
                    s = JdbcRead.GetString(bpReader, 2);
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("InvoiceRule", s);
                    }

                    //	DeliveryRule
                    s = JdbcRead.GetString(bpReader, 3);
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("DeliveryRule", s);
                    }

                    //	FreightCostRule
                    s = JdbcRead.GetString(bpReader, 4);
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("FreightCostRule", s);
                    }

                    //	DeliveryViaRule
                    s = JdbcRead.GetString(bpReader, 5);
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("DeliveryViaRule", s);
                    }
                }
            }
            //  re-read customer rules
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            return e.Message;
        }

        return "";
    }

    /// <summary>
    /// Order Header - BPartner.
    /// <para>- M_PriceList_ID (+ Context); - C_BPartner_Location_ID; - Bill_BPartner_ID/Bill_Location_ID;
    /// - AD_User_ID; - POReference; - SO_Description; - IsDiscountPrinted;
    /// - InvoiceRule/DeliveryRule/PaymentRule/FreightCost/DeliveryViaRule; - C_PaymentTerm_ID.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string BPartner(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cBPartnerId = value as int?;
        if (cBPartnerId is not { } bPartnerId || bPartnerId == 0)
        {
            return "";
        }

        var sql = "SELECT p.AD_Language,p.C_PaymentTerm_ID,"
                  + " COALESCE(p.M_PriceList_ID,g.M_PriceList_ID) AS M_PriceList_ID, p.PaymentRule,p.POReference,"
                  + " p.SO_Description,p.IsDiscountPrinted,"
                  + " p.InvoiceRule,p.DeliveryRule,p.FreightCostRule,DeliveryViaRule,"
                  + " p.SO_CreditLimit, p.SO_CreditLimit-p.SO_CreditUsed AS CreditAvailable,"
                  + " lship.C_BPartner_Location_ID,c.AD_User_ID,"
                  + " COALESCE(p.PO_PriceList_ID,g.PO_PriceList_ID) AS PO_PriceList_ID, p.PaymentRulePO,p.PO_PaymentTerm_ID,"
                  + " lbill.C_BPartner_Location_ID AS Bill_Location_ID, p.SOCreditStatus, "
                  + " COALESCE(p.SalesRep_ID, sr.SalesRep_ID) AS SalesRep_ID, "
                  + " COALESCE(sr.C_SalesRegion_ID, bsr.C_SalesRegion_ID) AS C_SalesRegion_ID "
                  + "FROM C_BPartner p"
                  + " INNER JOIN C_BP_Group g ON (p.C_BP_Group_ID=g.C_BP_Group_ID)"
                  + " LEFT OUTER JOIN C_BPartner_Location lbill ON (p.C_BPartner_ID=lbill.C_BPartner_ID AND lbill.IsBillTo='Y' AND lbill.IsActive='Y')"
                  + " LEFT JOIN C_SalesRegion bsr ON(bsr.C_SalesRegion_ID = lbill.C_SalesRegion_ID)"
                  + " LEFT OUTER JOIN C_BPartner_Location lship ON (p.C_BPartner_ID=lship.C_BPartner_ID AND lship.IsShipTo='Y' AND lship.IsActive='Y')"
                  + " LEFT JOIN C_SalesRegion sr ON(sr.C_SalesRegion_ID = lship.C_SalesRegion_ID)"
                  + " LEFT OUTER JOIN AD_User c ON (p.C_BPartner_ID=c.C_BPartner_ID) "
                  + "WHERE p.C_BPartner_ID=? AND p.IsActive='Y'"; //	#1

        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [bPartnerId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                // Sales Rep - If BP has a default SalesRep then default it
                var salesRep = JdbcRead.GetInt(rs, "SalesRep_ID");
                if (isSOTrx && salesRep != 0)
                {
                    mTab.SetValue("SalesRep_ID", salesRep);
                }

                var salesRegionId = JdbcRead.GetInt(rs, "C_SalesRegion_ID");
                //	Validate and set
                if (isSOTrx && salesRegionId != 0)
                {
                    mTab.SetValue("C_SalesRegion_ID", salesRegionId);
                }

                //	PriceList (indirect: IsTaxIncluded & Currency)
                var priceListColumn = isSOTrx ? "M_PriceList_ID" : "PO_PriceList_ID";
                var priceListOrdinal = rs.GetOrdinal(priceListColumn);
                if (!rs.IsDBNull(priceListOrdinal))
                {
                    mTab.SetValue("M_PriceList_ID", JdbcRead.GetInt(rs, priceListOrdinal));
                }
                else
                {
                    //	get default PriceList
                    var i = Env.GetContextAsInt(ctx, "#M_PriceList_ID");
                    if (i != 0)
                    {
                        mTab.SetValue("M_PriceList_ID", i);
                    }
                }

                //	Bill-To
                mTab.SetValue("Bill_BPartner_ID", bPartnerId);
                var billLocationId = JdbcRead.GetInt(rs, "Bill_Location_ID");
                if (billLocationId == 0)
                {
                    mTab.SetValue("Bill_Location_ID", null);
                }
                else
                {
                    mTab.SetValue("Bill_Location_ID", billLocationId);
                }

                // Ship-To Location
                var shipToId = JdbcRead.GetInt(rs, "C_BPartner_Location_ID");
                //	overwritten by InfoBP selection - works only if InfoWindow
                //	was used otherwise creates error (uses last value, may belong to different BP)
                if (bPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var loc = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_Location_ID");
                    if (loc.Length > 0)
                    {
                        shipToId = int.Parse(loc, CultureInfo.InvariantCulture);
                    }
                }

                if (shipToId == 0)
                {
                    mTab.SetValue("C_BPartner_Location_ID", null);
                }
                else
                {
                    mTab.SetValue("C_BPartner_Location_ID", shipToId);
                }

                //	Contact - overwritten by InfoBP selection
                var contId = JdbcRead.GetInt(rs, "AD_User_ID");
                if (bPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var cont = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "AD_User_ID");
                    if (cont.Length > 0)
                    {
                        contId = int.Parse(cont, CultureInfo.InvariantCulture);
                    }
                }

                if (contId == 0)
                {
                    mTab.SetValue("AD_User_ID", null);
                }
                else
                {
                    mTab.SetValue("AD_User_ID", contId);
                    mTab.SetValue("Bill_User_ID", contId);
                }

                //	CreditAvailable
                if (isSOTrx)
                {
                    var creditLimit = JdbcRead.GetDecimal(rs, rs.GetOrdinal("SO_CreditLimit")) ?? 0m;
                    if (creditLimit != 0)
                    {
                        var creditAvailable = JdbcRead.GetDecimal(rs, rs.GetOrdinal("CreditAvailable"));
                        if (creditAvailable is { } available && available < 0m)
                        {
                            mTab.FireDataStatusEEvent("CreditLimitOver",
                                DisplayType.GetNumberFormat(DisplayType.Amount).Format(available), false);
                        }
                    }
                }

                //	PO Reference
                var s = JdbcRead.GetString(rs, "POReference");
                if (!string.IsNullOrEmpty(s))
                {
                    mTab.SetValue("POReference", s);
                }
                // should not be reset to null if we entered already value! VHARCQ, accepted YS makes sense that way

                //	SO Description
                s = JdbcRead.GetString(rs, "SO_Description");
                if (s is not null && s.Trim().Length != 0)
                {
                    mTab.SetValue("Description", s);
                }

                //	IsDiscountPrinted
                s = JdbcRead.GetString(rs, "IsDiscountPrinted");
                if (!string.IsNullOrEmpty(s))
                {
                    mTab.SetValue("IsDiscountPrinted", s);
                }
                else
                {
                    mTab.SetValue("IsDiscountPrinted", "N");
                }

                //	Defaults, if not Walkin Receipt or Walkin Invoice
                var orderType = Env.GetContext(ctx, windowNo, "OrderType");
                mTab.SetValue("InvoiceRule", INVOICERULE_AfterDelivery);
                mTab.SetValue("DeliveryRule", DELIVERYRULE_Availability);
                mTab.SetValue("PaymentRule", PAYMENTRULE_OnCredit);
                if (orderType == DocSubTypeSO_Prepay)
                {
                    mTab.SetValue("InvoiceRule", INVOICERULE_Immediate);
                    mTab.SetValue("DeliveryRule", DELIVERYRULE_AfterReceipt);
                }
                else if (orderType == DocSubTypeSO_POS || orderType == DocSubTypeSO_InvoiceOrder) //  for POS
                {
                    mTab.SetValue("PaymentRule", PAYMENTRULE_Cash);
                }
                else
                {
                    //	PaymentRule
                    s = JdbcRead.GetString(rs, isSOTrx ? "PaymentRule" : "PaymentRulePO");
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s == "B") //	No Cache in Non POS
                        {
                            s = "P";
                        }

                        if (isSOTrx && (s == "S" || s == "U")) //	No Check/Transfer for SO_Trx
                        {
                            s = "P"; //  Payment Term
                        }

                        mTab.SetValue("PaymentRule", s);
                    }

                    //	Payment Term
                    var paymentTermColumn = isSOTrx ? "C_PaymentTerm_ID" : "PO_PaymentTerm_ID";
                    var paymentTermOrdinal = rs.GetOrdinal(paymentTermColumn);
                    if (!rs.IsDBNull(paymentTermOrdinal))
                    {
                        mTab.SetValue("C_PaymentTerm_ID", JdbcRead.GetInt(rs, paymentTermOrdinal));
                    }

                    //	InvoiceRule
                    s = JdbcRead.GetString(rs, "InvoiceRule");
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("InvoiceRule", s);
                    }

                    //	DeliveryRule
                    s = JdbcRead.GetString(rs, "DeliveryRule");
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("DeliveryRule", s);
                    }

                    //	FreightCostRule
                    s = JdbcRead.GetString(rs, "FreightCostRule");
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("FreightCostRule", s);
                    }

                    //	DeliveryViaRule
                    s = JdbcRead.GetString(rs, "DeliveryViaRule");
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("DeliveryViaRule", s);
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            return e.Message;
        }

        return "";
    }

    /// <summary>
    /// Order Header - Invoice BPartner.
    /// <para>- M_PriceList_ID (+ Context); - Bill_Location_ID; - Bill_User_ID; - POReference; - SO_Description;
    /// - IsDiscountPrinted; - InvoiceRule/PaymentRule; - C_PaymentTerm_ID.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string BPartnerBill(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        var bill_BPartnerId = value as int?;
        if (bill_BPartnerId is not { } billBPartnerId || billBPartnerId == 0)
        {
            return "";
        }

        var sql = "SELECT p.AD_Language,p.C_PaymentTerm_ID,"
                  + "p.M_PriceList_ID,p.PaymentRule,p.POReference,"
                  + "p.SO_Description,p.IsDiscountPrinted,"
                  + "p.InvoiceRule,p.DeliveryRule,p.FreightCostRule,DeliveryViaRule,"
                  + "p.SO_CreditLimit, p.SO_CreditLimit-p.SO_CreditUsed AS CreditAvailable,"
                  + "c.AD_User_ID,"
                  + "p.PO_PriceList_ID, p.PaymentRulePO, p.PO_PaymentTerm_ID,"
                  + "lbill.C_BPartner_Location_ID AS Bill_Location_ID "
                  + "FROM C_BPartner p"
                  + " LEFT OUTER JOIN C_BPartner_Location lbill ON (p.C_BPartner_ID=lbill.C_BPartner_ID AND lbill.IsBillTo='Y' AND lbill.IsActive='Y')"
                  + " LEFT OUTER JOIN AD_User c ON (p.C_BPartner_ID=c.C_BPartner_ID) "
                  + "WHERE p.C_BPartner_ID=? AND p.IsActive='Y'"; //	#1

        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [billBPartnerId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	PriceList (indirect: IsTaxIncluded & Currency)
                var priceListColumn = isSOTrx ? "M_PriceList_ID" : "PO_PriceList_ID";
                var priceListOrdinal = rs.GetOrdinal(priceListColumn);
                if (!rs.IsDBNull(priceListOrdinal))
                {
                    mTab.SetValue("M_PriceList_ID", JdbcRead.GetInt(rs, priceListOrdinal));
                }
                else
                {
                    //	get default PriceList
                    var i = Env.GetContextAsInt(ctx, "#M_PriceList_ID");
                    if (i != 0)
                    {
                        mTab.SetValue("M_PriceList_ID", i);
                    }
                }

                var billLocationId = JdbcRead.GetInt(rs, "Bill_Location_ID");
                //	overwritten by InfoBP selection - works only if InfoWindow
                //	was used otherwise creates error (uses last value, may belong to different BP)
                if (billBPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var loc = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_Location_ID");
                    if (loc.Length > 0)
                    {
                        billLocationId = int.Parse(loc, CultureInfo.InvariantCulture);
                    }
                }

                if (billLocationId == 0)
                {
                    mTab.SetValue("Bill_Location_ID", null);
                }
                else
                {
                    mTab.SetValue("Bill_Location_ID", billLocationId);
                }

                //	Contact - overwritten by InfoBP selection
                var contId = JdbcRead.GetInt(rs, "AD_User_ID");
                if (billBPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var cont = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "AD_User_ID");
                    if (cont.Length > 0)
                    {
                        contId = int.Parse(cont, CultureInfo.InvariantCulture);
                    }
                }

                if (contId == 0)
                {
                    mTab.SetValue("Bill_User_ID", null);
                }
                else
                {
                    mTab.SetValue("Bill_User_ID", contId);
                }

                //	CreditAvailable
                if (isSOTrx)
                {
                    var creditLimit = JdbcRead.GetDecimal(rs, rs.GetOrdinal("SO_CreditLimit")) ?? 0m;
                    if (creditLimit != 0)
                    {
                        var creditAvailable = JdbcRead.GetDecimal(rs, rs.GetOrdinal("CreditAvailable"));
                        if (creditAvailable is { } available && available < 0m)
                        {
                            mTab.FireDataStatusEEvent("CreditLimitOver",
                                DisplayType.GetNumberFormat(DisplayType.Amount).Format(available), false);
                        }
                    }
                }

                //	PO Reference
                var s = JdbcRead.GetString(rs, "POReference");
                if (!string.IsNullOrEmpty(s))
                {
                    mTab.SetValue("POReference", s);
                }
                else
                {
                    mTab.SetValue("POReference", null);
                }

                //	SO Description
                s = JdbcRead.GetString(rs, "SO_Description");
                if (s is not null && s.Trim().Length != 0)
                {
                    mTab.SetValue("Description", s);
                }

                //	IsDiscountPrinted
                s = JdbcRead.GetString(rs, "IsDiscountPrinted");
                if (!string.IsNullOrEmpty(s))
                {
                    mTab.SetValue("IsDiscountPrinted", s);
                }
                else
                {
                    mTab.SetValue("IsDiscountPrinted", "N");
                }

                //	Defaults, if not Walkin Receipt or Walkin Invoice
                var orderType = Env.GetContext(ctx, windowNo, "OrderType");
                mTab.SetValue("InvoiceRule", INVOICERULE_AfterDelivery);
                mTab.SetValue("PaymentRule", PAYMENTRULE_OnCredit);
                if (orderType == DocSubTypeSO_Prepay)
                {
                    mTab.SetValue("InvoiceRule", INVOICERULE_Immediate);
                }
                else if (orderType == DocSubTypeSO_POS) //  for POS
                {
                    mTab.SetValue("PaymentRule", PAYMENTRULE_Cash);
                }
                else
                {
                    //	PaymentRule
                    s = JdbcRead.GetString(rs, isSOTrx ? "PaymentRule" : "PaymentRulePO");
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s == "B") //	No Cache in Non POS
                        {
                            s = "P";
                        }

                        if (isSOTrx && (s == "S" || s == "U")) //	No Check/Transfer for SO_Trx
                        {
                            s = "P"; //  Payment Term
                        }

                        mTab.SetValue("PaymentRule", s);
                    }

                    //	Payment Term
                    var paymentTermColumn = isSOTrx ? "C_PaymentTerm_ID" : "PO_PaymentTerm_ID";
                    var paymentTermOrdinal = rs.GetOrdinal(paymentTermColumn);
                    if (!rs.IsDBNull(paymentTermOrdinal))
                    {
                        mTab.SetValue("C_PaymentTerm_ID", JdbcRead.GetInt(rs, paymentTermOrdinal));
                    }

                    //	InvoiceRule
                    s = JdbcRead.GetString(rs, "InvoiceRule");
                    if (!string.IsNullOrEmpty(s))
                    {
                        mTab.SetValue("InvoiceRule", s);
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "bPartnerBill", e);
            return e.Message;
        }

        return "";
    }

    /// <summary>
    /// Order Header - PriceList (used also in Invoice).
    /// <para>- C_Currency_ID; - IsTaxIncluded. Window Context: EnforcePriceLimit, StdPrecision,
    /// M_PriceList_Version_ID.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="mField">Grid field.</param>
    /// <param name="value">New value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string PriceList(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var mPriceListId = mTab.GetValue("M_PriceList_ID") as int?;
        if (mPriceListId is not { } priceListId || priceListId == 0)
        {
            return "";
        }

        if (steps)
        {
            Log.Warning("init");
        }

        const string Sql = "SELECT pl.IsTaxIncluded,pl.EnforcePriceLimit,pl.C_Currency_ID,c.StdPrecision,"
                           + "plv.M_PriceList_Version_ID,plv.ValidFrom "
                           + "FROM M_PriceList pl,C_Currency c,M_PriceList_Version plv "
                           + "WHERE pl.C_Currency_ID=c.C_Currency_ID"
                           + " AND pl.M_PriceList_ID=plv.M_PriceList_ID"
                           + " AND pl.M_PriceList_ID=? " //	1
                           + " AND plv.ValidFrom <= ? "
                           + "ORDER BY plv.ValidFrom DESC";
        //	Use newest price list - may not be future
        try
        {
            var date = DateTime.Now; // Java: new Timestamp(System.currentTimeMillis())
            if (mTab.GetAD_Table_ID() == I_C_Order.Table_ID)
            {
                date = GetContextAsDate(ctx, windowNo, "DateOrdered") ?? date;
            }
            else if (mTab.GetAD_Table_ID() == I_C_Invoice.Table_ID)
            {
                date = GetContextAsDate(ctx, windowNo, "DateInvoiced") ?? date;
            }

            using var pstmt = DB.PrepareStatement(Sql, [priceListId, date], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	Tax Included
                mTab.SetValue("IsTaxIncluded", JdbcRead.GetString(rs, 0) == "Y");
                //	Currency
                mTab.SetValue("C_Currency_ID", JdbcRead.GetInt(rs, 2));
                //	PriceList Version
                SetContext(ctx, windowNo, "M_PriceList_Version_ID", JdbcRead.GetInt(rs, 4));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        if (steps)
        {
            Log.Warning("fini");
        }

        return "";
    }

    /// <summary>
    /// Order Line - Product.
    /// <para>- reset C_Charge_ID / M_AttributeSetInstance_ID; - PriceList, PriceStd, PriceLimit, C_Currency_ID,
    /// EnforcePriceLimit; - UOM. Calls Tax.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="mField">Grid field.</param>
    /// <param name="value">New value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Product(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var mProductId = value as int?;
        var mAttributeSetInstanceId = 0;
        //
        if (mProductId is not { } productId || productId == 0)
        {
            //  If the product information is deleted, zero the other items as well
            mTab.SetValue("M_AttributeSetInstance_ID", null);
            mTab.SetValue("PriceList", 0m);
            mTab.SetValue("PriceLimit", 0m);
            mTab.SetValue("PriceActual", 0m);
            mTab.SetValue("PriceEntered", 0m);
            mTab.SetValue("C_Currency_ID", null);
            mTab.SetValue("Discount", 0m);
            mTab.SetValue("C_UOM_ID", null);
            return "";
        }

        if (steps)
        {
            Log.Warning("init");
        }

        var product = MProduct.Get(ctx, productId)!;
        // Java: I_M_AttributeSetInstance asi = product.getM_AttributeSetInstance();
        //       ... asi.getM_AttributeSetInstance_ID()
        // The generated PO accessor is not emitted by the port's generator; it wraps this very column.
        var asiId = product.M_AttributeSetInstance_ID;
        //
        mTab.SetValue("C_Charge_ID", null);
        //	Set Attribute from context or, if null, from the Product
        //	Get Model and check the Attribute Set Instance from the context
        var m_product = MProduct.Get(Env.GetCtx(), productId)!;
        mTab.SetValue("M_AttributeSetInstance_ID", GetEnvAttributeSetInstance(m_product, ctx, windowNo));
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_Product_ID") == productId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID") != 0)
        {
            mTab.SetValue("M_AttributeSetInstance_ID",
                Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID"));
        }
        else
        {
            mTab.SetValue("M_AttributeSetInstance_ID", asiId);
        }

        /*****	Price Calculation see also qty	****/
        var cBPartnerId = GetContextAsInt(ctx, windowNo, "C_BPartner_ID");
        var qty = mTab.GetValue("QtyOrdered") as decimal?;
        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        var pp = new MProductPricing(productId, cBPartnerId, qty, isSOTrx, null);
        //
        var mPriceListId = GetContextAsInt(ctx, windowNo, "M_PriceList_ID");
        pp.SetM_PriceList_ID(mPriceListId);
        var orderDate = mTab.GetValue("DateOrdered") as DateTime?;
        /** PLV is only accurate if PL selected in header */
        var mPriceListVersionId = GetContextAsInt(ctx, windowNo, "M_PriceList_Version_ID");
        if (mPriceListVersionId == 0 && mPriceListId > 0)
        {
            const string Sql = "SELECT plv.M_PriceList_Version_ID "
                               + "FROM M_PriceList_Version plv "
                               + "WHERE plv.M_PriceList_ID=? " //	1
                               + " AND plv.ValidFrom <= ? "
                               + "ORDER BY plv.ValidFrom DESC";
            //	Use newest price list - may not be future

            mPriceListVersionId = DB.GetSQLValueEx(null, Sql, mPriceListId, orderDate);
            if (mPriceListVersionId > 0)
            {
                SetContext(ctx, windowNo, "M_PriceList_Version_ID", mPriceListVersionId);
            }
        }

        pp.SetM_PriceList_Version_ID(mPriceListVersionId);
        pp.SetPriceDate(orderDate);
        //
        mTab.SetValue("PriceList", pp.GetPriceList());
        mTab.SetValue("PriceLimit", pp.GetPriceLimit());
        mTab.SetValue("PriceActual", pp.GetPriceStd());
        mTab.SetValue("PriceEntered", pp.GetPriceStd());
        mTab.SetValue("C_Currency_ID", pp.GetC_Currency_ID());
        mTab.SetValue("Discount", pp.GetDiscount());
        mTab.SetValue("C_UOM_ID", pp.GetC_UOM_ID());
        mTab.SetValue("QtyOrdered", mTab.GetValue("QtyEntered"));
        SetContext(ctx, windowNo, "DiscountSchema", pp.IsDiscountSchema() ? "Y" : "N");

        //	Check/Update Warehouse Setting
        if (Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y") // Java: Env.isSOTrx(ctx, WindowNo)
        {
            if (product.IsStockedProduct())
            {
                var qtyOrdered = mTab.GetValue("QtyOrdered") as decimal?;
                var mWarehouseId = GetContextAsInt(ctx, windowNo, "M_Warehouse_ID");
                mAttributeSetInstanceId = GetContextAsInt(ctx, windowNo, "M_AttributeSetInstance_ID");
                var available = MStorage.GetQtyAvailable(mWarehouseId, productId, mAttributeSetInstanceId, null)
                                ?? 0m;
                if (available == 0m)
                {
                    mTab.FireDataStatusEEvent("NoQtyAvailable", "0", false);
                }
                else if (available < qtyOrdered)
                {
                    mTab.FireDataStatusEEvent("InsufficientQtyAvailable",
                        available.ToString(CultureInfo.InvariantCulture), false);
                }
                else
                {
                    var cOrderLineId = mTab.GetValue("C_OrderLine_ID") as int? ?? 0;
                    var notReserved = MOrderLine.getNotReserved(ctx,
                        mWarehouseId, productId, mAttributeSetInstanceId,
                        cOrderLineId) ?? 0m;
                    var total = available - notReserved;
                    if (total < qtyOrdered)
                    {
                        var info = Msg.ParseTranslation(ctx, "@QtyAvailable@=" + available
                                                              + " - @QtyNotReserved@=" + notReserved + " = " + total);
                        mTab.FireDataStatusEEvent("InsufficientQtyAvailable",
                            info, false);
                    }
                }
            }
        }
        //
        if (steps)
        {
            Log.Warning("fini");
        }

        return Tax(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Order Line - Charge.
    /// <para>- updates PriceActual from Charge; - sets PriceLimit, PriceList to zero. Calls Tax.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="mField">Grid field.</param>
    /// <param name="value">New value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Charge(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cChargeId = value as int?;
        if (cChargeId is not { } chargeId || chargeId == 0)
        {
            return "";
        }

        //	No Product defined
        if (mTab.GetValue("M_Product_ID") is not null)
        {
            mTab.SetValue("C_Charge_ID", null);
            return "ChargeExclusively";
        }

        mTab.SetValue("M_AttributeSetInstance_ID", null);
        mTab.SetValue("S_ResourceAssignment_ID", null);
        mTab.SetValue("C_UOM_ID", 100); //	EA

        SetContext(ctx, windowNo, "DiscountSchema", "N");
        const string Sql = "SELECT ChargeAmt FROM C_Charge WHERE C_Charge_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [chargeId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                mTab.SetValue("PriceEntered", JdbcRead.GetDecimal(rs, 0));
                mTab.SetValue("PriceActual", JdbcRead.GetDecimal(rs, 0));
                mTab.SetValue("PriceLimit", 0m);
                mTab.SetValue("PriceList", 0m);
                mTab.SetValue("Discount", 0m);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        //
        return Tax(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Order Line - Tax.
    /// <para>- basis: Product, Charge, BPartner Location; - sets C_Tax_ID. Calls Amount.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="mField">Grid field.</param>
    /// <param name="value">New value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Tax(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var column = mField.GetColumnName();
        if (value is null)
        {
            return "";
        }

        if (steps)
        {
            Log.Warning("init");
        }

        //	Check Product
        var mProductId = column == "M_Product_ID"
            ? value as int? ?? 0
            : GetContextAsInt(ctx, windowNo, "M_Product_ID");
        var cChargeId = column == "C_Charge_ID"
            ? value as int? ?? 0
            : GetContextAsInt(ctx, windowNo, "C_Charge_ID");
        Log.Fine("Product=" + mProductId + ", C_Charge_ID=" + cChargeId);
        if (mProductId == 0 && cChargeId == 0)
        {
            return Amt(ctx, windowNo, mTab, mField, value); //
        }

        //	Check Partner Location
        var shipCBPartnerLocationId = column == "C_BPartner_Location_ID"
            ? value as int? ?? 0
            : GetContextAsInt(ctx, windowNo, "C_BPartner_Location_ID");
        if (shipCBPartnerLocationId == 0)
        {
            return Amt(ctx, windowNo, mTab, mField, value); //
        }

        Log.Fine("Ship BP_Location=" + shipCBPartnerLocationId);

        //
        var billDate = GetContextAsDate(ctx, windowNo, "DateOrdered");
        Log.Fine("Bill Date=" + billDate);

        var shipDate = GetContextAsDate(ctx, windowNo, "DatePromised");
        Log.Fine("Ship Date=" + shipDate);

        var adOrgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");
        Log.Fine("Org=" + adOrgId);

        var mWarehouseId = GetContextAsInt(ctx, windowNo, "M_Warehouse_ID");
        Log.Fine("Warehouse=" + mWarehouseId);

        var billCBPartnerLocationId = GetContextAsInt(ctx, windowNo, "Bill_Location_ID");
        if (billCBPartnerLocationId == 0)
        {
            billCBPartnerLocationId = shipCBPartnerLocationId;
        }

        Log.Fine("Bill BP_Location=" + billCBPartnerLocationId);

        //
        // Fully qualified: this class' Tax method shadows the Tax type name.
        var cTaxId = Compiere.Model.Documents.Tax.Get(ctx, mProductId, cChargeId, billDate, shipDate,
            adOrgId, mWarehouseId, billCBPartnerLocationId, shipCBPartnerLocationId,
            Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y", null);
        Log.Info("Tax ID=" + cTaxId);
        //
        if (cTaxId == 0)
        {
            mTab.FireDataStatusEEvent(CLogger.RetrieveError());
        }
        else
        {
            mTab.SetValue("C_Tax_ID", cTaxId);
        }

        //
        if (steps)
        {
            Log.Warning("fini");
        }

        return Amt(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Order Line - Amount.
    /// <para>- called from QtyOrdered, Discount and PriceActual; - calculates Discount or Actual Amount;
    /// - calculates LineNetAmt; - enforces PriceLimit.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="mField">Grid field.</param>
    /// <param name="value">New value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Amt(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        if (steps)
        {
            Log.Warning("init");
        }

        var uOMToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
        var productId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        var priceListId = GetContextAsInt(ctx, windowNo, "M_PriceList_ID");
        var standardPrecision = MPriceList.GetStandardPrecision(ctx, priceListId);
        decimal? quantityEntered, quantityOrdered, priceEntered, priceActual, priceLimit, discount, priceList;
        //	get values
        quantityEntered = mTab.GetValue("QtyEntered") as decimal?;
        quantityOrdered = mTab.GetValue("QtyOrdered") as decimal?;
        Log.Fine("QtyEntered=" + quantityEntered + ", Ordered=" + quantityOrdered + ", UOM=" + uOMToId);
        //
        priceEntered = mTab.GetValue("PriceEntered") as decimal?;
        priceActual = mTab.GetValue("PriceActual") as decimal?;
        discount = mTab.GetValue("Discount") as decimal?;
        priceLimit = mTab.GetValue("PriceLimit") as decimal?;
        priceList = mTab.GetValue("PriceList") as decimal?;
        Log.Fine("PriceList=" + priceList + ", Limit=" + priceLimit + ", Precision=" + standardPrecision);
        Log.Fine("PriceEntered=" + priceEntered + ", Actual=" + priceActual + ", Discount=" + discount);

        //		No Product
        if (productId == 0)
        {
            // if price change sync price actual and entered, else ignore
            if (mField.GetColumnName() == "PriceActual")
            {
                priceEntered = value as decimal?;
                mTab.SetValue("PriceEntered", value);
            }
            else if (mField.GetColumnName() == "PriceEntered")
            {
                priceActual = value as decimal?;
                mTab.SetValue("PriceActual", value);
            }
        }
        //	Product Qty changed - recalc price
        else if (mField.GetColumnName() is "QtyOrdered" or "QtyEntered" or "C_UOM_ID" or "M_Product_ID"
                 && Env.GetContext(ctx, windowNo, "DiscountSchema") != "N")
        {
            var cBPartnerId = GetContextAsInt(ctx, windowNo, "C_BPartner_ID");
            if (mField.GetColumnName() == "QtyEntered")
            {
                quantityOrdered = MUOMConversion.ConvertProductFrom(ctx, productId,
                    uOMToId, quantityEntered);
            }

            quantityOrdered ??= quantityEntered;
            var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
            var pp = new MProductPricing(productId, cBPartnerId, quantityOrdered, isSOTrx, null);
            pp.SetM_PriceList_ID(priceListId);
            var priceListVersionId = GetContextAsInt(ctx, windowNo, "M_PriceList_Version_ID");
            pp.SetM_PriceList_Version_ID(priceListVersionId);
            var date = mTab.GetValue("DateOrdered") as DateTime?;
            pp.SetPriceDate(date);
            //
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, pp.GetPriceStd());
            priceEntered ??= pp.GetPriceStd();
            //
            Log.Fine("QtyChanged -> PriceActual=" + pp.GetPriceStd()
                     + ", PriceEntered=" + priceEntered + ", Discount=" + pp.GetDiscount());
            priceActual = pp.GetPriceStd();
            mTab.SetValue("PriceActual", pp.GetPriceStd());
            mTab.SetValue("Discount", pp.GetDiscount());
            mTab.SetValue("PriceEntered", priceEntered);
            SetContext(ctx, windowNo, "DiscountSchema", pp.IsDiscountSchema() ? "Y" : "N");
        }
        else if (mField.GetColumnName() == "PriceActual")
        {
            priceActual = value as decimal?;
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, priceActual);
            priceEntered ??= priceActual;
            //
            Log.Fine("PriceActual=" + priceActual
                     + " -> PriceEntered=" + priceEntered);
            mTab.SetValue("PriceEntered", priceEntered);
        }
        else if (mField.GetColumnName() == "PriceEntered")
        {
            priceEntered = value as decimal?;
            priceActual = MUOMConversion.ConvertProductTo(ctx, productId,
                uOMToId, priceEntered);
            priceActual ??= priceEntered;
            //
            Log.Fine("PriceEntered=" + priceEntered
                     + " -> PriceActual=" + priceActual);
            mTab.SetValue("PriceActual", priceActual);
        }

        //  Discount entered - Calculate Actual/Entered
        if (mField.GetColumnName() == "Discount")
        {
            if (priceList is { } priceListValue && priceListValue != 0m)
            {
                priceActual = (100.0m - (discount ?? 0m)) / 100.0m * priceListValue;
            }

            priceActual = SetScale(priceActual ?? 0m, standardPrecision);
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, priceActual);
            priceEntered ??= priceActual;
            mTab.SetValue("PriceActual", priceActual);
            mTab.SetValue("PriceEntered", priceEntered);
        }
        //	calculate Discount
        else
        {
            if ((int)(priceList ?? 0m) == 0)
            {
                discount = 0m;
            }
            else
            {
                discount = ((priceList ?? 0m) - (priceActual ?? 0m)) / (priceList ?? 0m) * 100m;
            }

            discount = SetScale(discount ?? 0m, 2);
            mTab.SetValue("Discount", discount);
        }

        Log.Fine("PriceEntered=" + priceEntered + ", Actual=" + priceActual + ", Discount=" + discount);

        //	Check Price Limit?
        if (MPriceList.IsCheckPriceLimit(priceListId) && priceLimit is { } limitValue && limitValue != 0m
            && (priceActual ?? 0m) < limitValue)
        {
            priceActual = limitValue;
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, productId,
                uOMToId, limitValue);
            priceEntered ??= limitValue;
            Log.Fine("(under) PriceEntered=" + priceEntered + ", Actual" + limitValue);
            mTab.SetValue("PriceActual", limitValue);
            mTab.SetValue("PriceEntered", priceEntered);
            mTab.FireDataStatusEEvent("UnderLimitPrice", "", false);
            //	Repeat Discount calc
            if ((int)(priceList ?? 0m) != 0)
            {
                discount = SetScale(((priceList ?? 0m) - (priceActual ?? 0m)) / (priceList ?? 0m) * 100m, 2);
                mTab.SetValue("Discount", discount);
            }
        }

        //	Line Net Amt
        decimal? lineNetAmount = null;
        if (productId != 0)
        {
            var product = MProduct.Get(ctx, productId)!;
            if (product.C_UOM_ID != uOMToId
                && priceEntered is { } enteredPrice && enteredPrice != 0m
                && quantityEntered is { } enteredQty && enteredQty != 0m)
            {
                lineNetAmount = enteredQty * enteredPrice;
            }
        }

        //	Set default
        var netAmount = lineNetAmount ?? (quantityOrdered ?? 0m) * (priceActual ?? 0m);
        netAmount = SetScale(netAmount, standardPrecision);
        Log.Info("LineNetAmt=" + netAmount);
        mTab.SetValue("LineNetAmt", netAmount);
        //
        return "";
    }

    /// <summary>
    /// Order Line - Quantity.
    /// <para>- called from C_UOM_ID, QtyEntered, QtyOrdered; - enforces qty UOM relationship.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Grid tab.</param>
    /// <param name="mField">Grid field.</param>
    /// <param name="value">New value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Qty(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var mProductId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        if (steps)
        {
            Log.Warning("init - M_Product_ID=" + mProductId + " - ");
        }

        var qtyOrdered = 0m;
        decimal? qtyEntered, priceActual, priceEntered;

        //	No Product
        if (mProductId == 0)
        {
            qtyEntered = mTab.GetValue("QtyEntered") as decimal?;
            qtyOrdered = qtyEntered ?? 0m;
            mTab.SetValue("QtyOrdered", qtyOrdered);
        }
        //	UOM Changed - convert from Entered -> Product
        else if (mField.GetColumnName() == "C_UOM_ID")
        {
            var cUOMToId = value as int? ?? 0;
            qtyEntered = mTab.GetValue("QtyEntered") as decimal?;
            var qtyEntered1 = SetScale(qtyEntered ?? 0m, MUOM.GetPrecision(ctx, cUOMToId));
            if (qtyEntered != qtyEntered1)
            {
                Log.Fine("Corrected QtyEntered Scale UOM=" + cUOMToId
                         + "; QtyEntered=" + qtyEntered + "->" + qtyEntered1);
                qtyEntered = qtyEntered1;
                mTab.SetValue("QtyEntered", qtyEntered);
            }

            qtyOrdered = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUOMToId, qtyEntered) ?? qtyEntered ?? 0m;
            var conversion = qtyEntered != qtyOrdered;
            priceActual = mTab.GetValue("PriceActual") as decimal?;
            priceEntered = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUOMToId, priceActual);
            priceEntered ??= priceActual;
            Log.Fine("UOM=" + cUOMToId
                     + ", QtyEntered/PriceActual=" + qtyEntered + "/" + priceActual
                     + " -> " + conversion
                     + " QtyOrdered/PriceEntered=" + qtyOrdered + "/" + priceEntered);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyOrdered", qtyOrdered);
            mTab.SetValue("PriceEntered", priceEntered);
        }
        //	QtyEntered changed - calculate QtyOrdered
        else if (mField.GetColumnName() == "QtyEntered")
        {
            var cUOMToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
            qtyEntered = value as decimal?;
            var qtyEntered1 = SetScale(qtyEntered ?? 0m, MUOM.GetPrecision(ctx, cUOMToId));
            if (qtyEntered != qtyEntered1)
            {
                Log.Fine("Corrected QtyEntered Scale UOM=" + cUOMToId
                         + "; QtyEntered=" + qtyEntered + "->" + qtyEntered1);
                qtyEntered = qtyEntered1;
                mTab.SetValue("QtyEntered", qtyEntered);
            }

            qtyOrdered = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUOMToId, qtyEntered) ?? qtyEntered ?? 0m;
            var conversion = qtyEntered != qtyOrdered;
            Log.Fine("UOM=" + cUOMToId
                     + ", QtyEntered=" + qtyEntered
                     + " -> " + conversion
                     + " QtyOrdered=" + qtyOrdered);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyOrdered", qtyOrdered);
        }
        //	QtyOrdered changed - calculate QtyEntered (should not happen)
        else if (mField.GetColumnName() == "QtyOrdered")
        {
            var cUOMToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
            qtyOrdered = value as decimal? ?? 0m;
            var precision = MProduct.Get(ctx, mProductId)!.GetUOMPrecision();
            var qtyOrdered1 = SetScale(qtyOrdered, precision);
            if (qtyOrdered != qtyOrdered1)
            {
                Log.Fine("Corrected QtyOrdered Scale "
                         + qtyOrdered + "->" + qtyOrdered1);
                qtyOrdered = qtyOrdered1;
                mTab.SetValue("QtyOrdered", qtyOrdered);
            }

            qtyEntered = MUOMConversion.ConvertProductTo(ctx, mProductId,
                cUOMToId, qtyOrdered);
            qtyEntered ??= qtyOrdered;
            var conversion = qtyOrdered != qtyEntered;
            Log.Fine("UOM=" + cUOMToId
                     + ", QtyOrdered=" + qtyOrdered
                     + " -> " + conversion
                     + " QtyEntered=" + qtyEntered);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyEntered", qtyEntered);
        }
        else
        {
            //	QtyEntered = (BigDecimal)mTab.getValue("QtyEntered");
            qtyOrdered = mTab.GetValue("QtyOrdered") as decimal? ?? 0m;
        }

        //	Storage
        if (mProductId != 0
            && Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y" // Java: Env.isSOTrx(ctx, WindowNo)
            && qtyOrdered > 0m) //	no negative (returns)
        {
            var product = MProduct.Get(ctx, mProductId)!;
            if (product.IsStockedProduct())
            {
                var mWarehouseId = GetContextAsInt(ctx, windowNo, "M_Warehouse_ID");
                var mAttributeSetInstanceId = GetContextAsInt(ctx, windowNo, "M_AttributeSetInstance_ID");
                var available = MStorage.GetQtyAvailable(mWarehouseId, mProductId, mAttributeSetInstanceId, null)
                                ?? 0m;
                if (available == 0m)
                {
                    mTab.FireDataStatusEEvent("NoQtyAvailable", "0", false);
                }
                else if (available < qtyOrdered)
                {
                    mTab.FireDataStatusEEvent("InsufficientQtyAvailable",
                        available.ToString(CultureInfo.InvariantCulture), false);
                }
                else
                {
                    var cOrderLineId = mTab.GetValue("C_OrderLine_ID") as int? ?? 0;
                    var notReserved = MOrderLine.getNotReserved(ctx,
                        mWarehouseId, mProductId, mAttributeSetInstanceId,
                        cOrderLineId) ?? 0m;
                    var total = available - notReserved;
                    if (total < qtyOrdered)
                    {
                        var info = Msg.ParseTranslation(ctx, "@QtyAvailable@=" + available
                                                              + "  -  @QtyNotReserved@=" + notReserved
                                                              + "  =  " + total);
                        mTab.FireDataStatusEEvent("InsufficientQtyAvailable",
                            info, false);
                    }
                }
            }
        }

        return "";
    }

    /// <summary>
    /// Is the current callout being called in the middle of another callout doing her works
    /// (Java <c>CalloutEngine.isCalloutActive</c>).
    /// </summary>
    /// <returns><see langword="true"/> if active.</returns>
    private bool IsCalloutActive()
        // greater than 1 instead of 0 to discount this callout instance
        => m_mTab is not null && m_mTab.GetActiveCallouts().Length > 1;

    /// <summary>Gets the callout method by name (Java <c>CalloutEngine.getMethod</c>).</summary>
    /// <param name="methodName">Java (lowerCamelCase) method name.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private MethodInfo? GetMethod(string methodName)
    {
        foreach (var candidate in new[] { methodName, Capitalize(methodName) })
        {
            foreach (var method in GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.Name == candidate)
                {
                    return method;
                }
            }
        }

        return null;
    }

    /// <summary>Capitalizes the first character (Java lowerCamelCase → port PascalCase).</summary>
    /// <param name="name">Name.</param>
    /// <returns>The PascalCase name.</returns>
    private static string Capitalize(string name)
        => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /**************************************************************************
     *  Helpers reproducing the unported Env / MProduct / MSequence members
     *************************************************************************/

    /// <summary>Java <c>BigDecimal.setScale(scale, RoundingMode.HALF_UP)</c>.</summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">New scale.</param>
    /// <returns>The rounded value.</returns>
    private static decimal SetScale(decimal value, int scale)
        => Math.Round(value, scale, MidpointRounding.AwayFromZero);

    /// <summary>Sets a window context value (Java <c>Env.setContext(Properties, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null/empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(windowNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + context] = value;
        }
    }

    /// <summary>Sets a window context value from an <see cref="int"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, int value)
        => SetContext(ctx, windowNo, context, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }

    /// <summary>Returns a window context value converted to a date (Java
    /// <c>Env.getContextAsDate(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date; today when the value is empty; <see langword="null"/> when it cannot be parsed.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        //	JDBC Format YYYY-MM-DD	example 2000-09-11 00:00:00.0
        if (s.Length == 0)
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        try
        {
            return DisplayType.GetTimestampFormat_Default().Parse(s);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
            return null;
        }
    }

    /// <summary>
    /// Gets the Attribute Set Instance to use, from the context or from the product
    /// (Java <c>MProduct.getEnvAttributeSetInstance</c>, not part of the ported <c>MProduct</c>).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <returns>The <c>M_AttributeSetInstance_ID</c>, or <see langword="null"/> for 0 (as Java returns null).</returns>
    private static int? GetEnvAttributeSetInstance(MProduct product, IDictionary<string, object?> ctx, int windowNo)
    {
        var mAttributeSetInstanceId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID");

        //	Get Model and check if it has a product attribute instance
        if (product.M_AttributeSetInstance_ID > 0)
        {
            //  If the product has a product instance associated with it. Use it regardless of the context.
            //  Product Attributes and Instance Attributes are exclusive
            mAttributeSetInstanceId = product.M_AttributeSetInstance_ID;
        }
        else if (product.M_AttributeSet_ID > 0 && mAttributeSetInstanceId > 0)
        {
            // Check compatibility of the instance with the product - they have to use the same set.
            var masi = MAttributeSetInstance.Get(Env.GetCtx(), mAttributeSetInstanceId, product.M_Product_ID);
            if (masi is null || masi.M_AttributeSet_ID != product.M_AttributeSet_ID)
            {
                mAttributeSetInstanceId = 0;
            }
        }

        if (mAttributeSetInstanceId != 0)
        {
            return mAttributeSetInstanceId;
        }

        return null;
    }

    /// <summary>
    /// Gets the preliminary document no by year (Java <c>MSequence.getPreliminaryNoByYear</c>, which the ported
    /// <see cref="MSequence"/> does not expose).
    /// </summary>
    /// <param name="tab">Tab.</param>
    /// <param name="adSequenceId">AD_Sequence.</param>
    /// <param name="dateColumn">Date column of the tab.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The preliminary document no.</returns>
    private static string? GetPreliminaryNoByYear(GridTab tab, int adSequenceId, string? dateColumn, string? trxName)
    {
        var value = dateColumn is null ? null : tab.GetValue(dateColumn);
        var d = value as DateTime? ?? DateTime.Now;
        var calendarYear = d.ToString("yyyy", CultureInfo.InvariantCulture);
        const string Sql = "SELECT CurrentNext FROM AD_Sequence_No WHERE AD_Sequence_ID = ? AND CalendarYear = ?";
        return DB.GetSQLValueStringEx(trxName, Sql, adSequenceId, calendarYear);
    }
}
