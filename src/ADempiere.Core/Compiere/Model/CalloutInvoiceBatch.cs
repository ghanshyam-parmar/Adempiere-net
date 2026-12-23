using System.Globalization;
using System.Reflection;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Callouts for Invoice Batch.
/// Line-for-line port of <c>org.compiere.model.CalloutInvoiceBatch</c> (408 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Stage9</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage9/**</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Documented substitutions</b> (the same ones <see cref="CalloutOrder"/>/<c>CalloutInvoice</c> document):</para>
/// <list type="bullet">
/// <item><description><b>Base class</b>: Java extends <c>CalloutEngine implements Callout</c>. Neither
/// <c>org.compiere.model.Callout</c> nor <c>org.compiere.model.CalloutEngine</c> is ported, so this class has no base
/// class. Its public <see cref="Start"/> reproduces <c>CalloutEngine.start</c> (reflective lookup, 5/6-argument
/// contract, exception-to-message conversion) with exactly the signature the ported <c>GridTab.ProcessCallout</c>
/// locates by reflection.</description></item>
/// <item><description><b>Method names</b>: port members are PascalCase; <see cref="Start"/> maps the Java
/// lowerCamelCase callout names (<c>date</c>, <c>bPartner</c>, <c>docType</c>, <c>charge</c>, <c>tax</c>, <c>amt</c>) to
/// them.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java calls; the
/// window-context helpers below carry the remaining Java bodies (same approach as the ported
/// <c>GridTab</c>/<c>GridField</c>). <c>Env.getContextAsInt(ctx, "#M_Warehouse_ID")</c> exists in the port and is used
/// as-is.</description></item>
/// <item><description><b>Numeric/date types</b>: <c>BigDecimal</c> → <see cref="decimal"/>?,
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/>,
/// <c>Timestamp</c> → <see cref="DateTime"/>?, <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> with <see cref="System.Data.Common.DbDataReader"/> and the
/// JDBC-semantics accessors of <see cref="JdbcRead"/>; <c>Env.ZERO</c> → <c>0m</c>. <c>BigDecimal.scale()</c> has no
/// <see cref="decimal"/> counterpart, so <see cref="DecimalScale"/> reads the CLR scale from
/// <see cref="decimal.GetBits(decimal)"/> (the same helper the ported <c>Doc_Invoice</c>/<c>FactLine</c> use).</description></item>
/// <item><description><b>Dead Java code / unused locals</b>: Java's <c>amt</c> declares <c>boolean IsSOTrx</c> and never
/// reads it; it is omitted rather than carried as an unused local (same treatment <see cref="CalloutOrder"/> gives its
/// unused <c>SOCreditStatus</c> local). Java's commented-out <c>mTab.setValue("PaymentRule", s)</c> in <c>bPartner</c>
/// is not carried over.</description></item>
/// <item><description><b>Null handling</b>: where Java's <c>Integer</c>/<c>BigDecimal</c> casts or
/// <c>.equals(...)</c> would raise a <c>NullPointerException</c> on a null tab/JDBC value, the port falls back to
/// <c>0</c>/<c>0m</c> and to null-safe string comparisons. Java's <c>!rs.wasNull()</c> checks are
/// <see cref="System.Data.Common.DbDataReader.IsDBNull(int)"/> tests on the same ordinal.</description></item>
/// <item><description><b>SQLExceptions</b>: Java catches <c>SQLException</c> (checked) only; the ported JDBC layer raises
/// provider exceptions, so <c>catch (Exception e)</c> is used, exactly as in the ported <c>CalloutInvoice</c>.</description></item>
/// <item><description><b>Tax type shadowing</b>: the class' own <see cref="Tax"/> method shadows the
/// <c>Tax</c> document type, so the fully qualified <c>Compiere.Model.Documents.Tax.Get(...)</c> is used (same as
/// <c>CalloutInvoice</c>).</description></item>
/// <item><description><b>Ported dependencies</b>: <c>MInvoiceBatchLine</c>, <c>MTax</c>, <c>Tax</c>, <c>DisplayType</c>
/// and <c>CLogger</c> all exist in the port; no member of this callout was omitted.</description></item>
/// </list>
/// </remarks>
public class CalloutInvoiceBatch
{
    /// <summary>Logger (Java <c>CalloutEngine.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CalloutInvoiceBatch));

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
    /// Invoice Batch Line - DateInvoiced.
    /// <para>- updates DateAcct.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Date(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (value is null)
        {
            return "";
        }

        mTab.SetValue("DateAcct", value);
        //
        SetDocumentNo(ctx, windowNo, mTab);
        return "";
    }

    /// <summary>
    /// Invoice Batch Line - BPartner.
    /// <para>- C_BPartner_Location_ID; - AD_User_ID; - PaymentRule; - C_PaymentTerm_ID.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string BPartner(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cBPartnerId = value as int?;
        if (cBPartnerId is not { } bPartnerId || bPartnerId == 0)
        {
            return "";
        }

        const string Sql = "SELECT p.AD_Language,p.C_PaymentTerm_ID,"
                           + " COALESCE(p.M_PriceList_ID,g.M_PriceList_ID) AS M_PriceList_ID, p.PaymentRule,p.POReference,"
                           + " p.SO_Description,p.IsDiscountPrinted,"
                           + " p.SO_CreditLimit, p.SO_CreditLimit-p.SO_CreditUsed AS CreditAvailable,"
                           + " l.C_BPartner_Location_ID,c.AD_User_ID,"
                           + " COALESCE(p.PO_PriceList_ID,g.PO_PriceList_ID) AS PO_PriceList_ID, p.PaymentRulePO,p.PO_PaymentTerm_ID "
                           + "FROM C_BPartner p"
                           + " INNER JOIN C_BP_Group g ON (p.C_BP_Group_ID=g.C_BP_Group_ID)"
                           + " LEFT OUTER JOIN C_BPartner_Location l ON (p.C_BPartner_ID=l.C_BPartner_ID AND l.IsBillTo='Y' AND l.IsActive='Y')"
                           + " LEFT OUTER JOIN AD_User c ON (p.C_BPartner_ID=c.C_BPartner_ID) "
                           + "WHERE p.C_BPartner_ID=? AND p.IsActive='Y'"; //	#1

        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [bPartnerId], null);
            using var rs = pstmt.ExecuteReader();
            //
            if (rs.Read())
            {
                //	PaymentRule
                var s = JdbcRead.GetString(rs, isSOTrx ? "PaymentRule" : "PaymentRulePO");
                if (!string.IsNullOrEmpty(s))
                {
                    if (Env.GetContext(ctx, windowNo, "DocBaseType").EndsWith("C", StringComparison.Ordinal)) //	Credits are Payment Term
                    {
                        s = "P";
                    }
                    else if (isSOTrx && (s == "S" || s == "U")) //	No Check/Transfer for SO_Trx
                    {
                        s = "P"; //  Payment Term
                    }

                    //	Java: mTab.setValue("PaymentRule", s) is commented out.
                }

                //  Payment Term
                var paymentTermColumn = isSOTrx ? "C_PaymentTerm_ID" : "PO_PaymentTerm_ID";
                var paymentTermOrdinal = rs.GetOrdinal(paymentTermColumn);
                if (!rs.IsDBNull(paymentTermOrdinal))
                {
                    mTab.SetValue("C_PaymentTerm_ID", JdbcRead.GetInt(rs, paymentTermOrdinal));
                }

                //	Location
                var locId = JdbcRead.GetInt(rs, "C_BPartner_Location_ID");
                //	overwritten by InfoBP selection - works only if InfoWindow
                //	was used otherwise creates error (uses last value, may belong to differnt BP)
                if (bPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var loc = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_Location_ID");
                    if (loc.Length > 0)
                    {
                        locId = int.Parse(loc, CultureInfo.InvariantCulture);
                    }
                }

                if (locId == 0)
                {
                    mTab.SetValue("C_BPartner_Location_ID", null);
                }
                else
                {
                    mTab.SetValue("C_BPartner_Location_ID", locId);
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
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        //
        SetDocumentNo(ctx, windowNo, mTab);
        return Tax(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Document Type.
    /// <para>- called from DocType.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string DocType(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        SetDocumentNo(ctx, windowNo, mTab);
        return "";
    }

    /// <summary>
    /// Set Document No (increase existing).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">current window no.</param>
    /// <param name="mTab">model tab.</param>
    private void SetDocumentNo(IDictionary<string, object?> ctx, int windowNo, GridTab mTab)
    {
        //	Get last line
        var cInvoiceBatchId = GetContextAsInt(ctx, windowNo, "C_InvoiceBatch_ID");
        const string Sql = "SELECT COALESCE(MAX(C_InvoiceBatchLine_ID),0) FROM C_InvoiceBatchLine WHERE C_InvoiceBatch_ID=?";
        var cInvoiceBatchLineId = DB.GetSQLValue(null, Sql, cInvoiceBatchId);
        if (cInvoiceBatchLineId == 0)
        {
            return;
        }

        var last = new MInvoiceBatchLine(Env.GetCtx(), cInvoiceBatchLineId, null);

        //	Need to Increase when different DocType or BP
        var cDocTypeId = GetContextAsInt(ctx, windowNo, "C_DocType_ID");
        var cBPartnerId = GetContextAsInt(ctx, windowNo, "C_BPartner_ID");
        if (cDocTypeId == last.C_DocType_ID
            && cBPartnerId == last.C_BPartner_ID)
        {
            return;
        }

        //	New Number
        var oldDocNo = last.DocumentNo;
        if (oldDocNo is null)
        {
            return;
        }

        var docNo = 0;
        try
        {
            docNo = int.Parse(oldDocNo, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            //	Java: catch (Exception e) { } - non-numeric document numbers are ignored.
        }

        if (docNo == 0)
        {
            return;
        }

        var newDocNo = (docNo + 1).ToString(CultureInfo.InvariantCulture);
        mTab.SetValue("DocumentNo", newDocNo);
    }

    /// <summary>
    /// Invoice Batch Line - Charge.
    /// <para>- updates PriceEntered from Charge. Calls tax.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Charge(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cChargeId = value as int?;
        if (cChargeId is not { } chargeId || chargeId == 0)
        {
            return "";
        }

        const string Sql = "SELECT ChargeAmt FROM C_Charge WHERE C_Charge_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [chargeId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                mTab.SetValue("PriceEntered", JdbcRead.GetDecimal(rs, 0));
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
    /// Invoice Line - Tax.
    /// <para>- basis: Charge, BPartner Location; - sets C_Tax_ID. Calls Amount.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Tax(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var column = mField.GetColumnName();
        if (value is null)
        {
            return "";
        }

        var cChargeId = column == "C_Charge_ID"
            ? (value as int? ?? 0)
            : GetContextAsInt(ctx, windowNo, "C_Charge_ID");
        Log.Fine("C_Charge_ID=" + cChargeId);
        if (cChargeId == 0)
        {
            return Amt(ctx, windowNo, mTab, mField, value); //
        }

        //	Check Partner Location
        var cBPartnerLocationId = GetContextAsInt(ctx, windowNo, "C_BPartner_Location_ID");
        if (cBPartnerLocationId == 0)
        {
            return Amt(ctx, windowNo, mTab, mField, value); //
        }

        Log.Fine("BP_Location=" + cBPartnerLocationId);

        //	Dates
        var billDate = GetContextAsDate(ctx, windowNo, "DateInvoiced");
        Log.Fine("Bill Date=" + billDate);
        var shipDate = billDate;
        Log.Fine("Ship Date=" + shipDate);

        var adOrgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");
        Log.Fine("Org=" + adOrgId);

        var mWarehouseId = Env.GetContextAsInt(ctx, "#M_Warehouse_ID");
        Log.Fine("Warehouse=" + mWarehouseId);

        //
        // Fully qualified: this class' Tax method shadows the Tax type name.
        var cTaxId = Compiere.Model.Documents.Tax.Get(ctx, 0, cChargeId, billDate, shipDate,
            adOrgId, mWarehouseId, cBPartnerLocationId, cBPartnerLocationId,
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
        return Amt(ctx, windowNo, mTab, mField, value);
    }

    /// <summary>
    /// Invoice - Amount.
    /// <para>- called from QtyEntered, PriceEntered; - calculates LineNetAmt.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Amt(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        const int StdPrecision = 2; //	temporary

        //	get values
        decimal? qtyEntered = mTab.GetValue("QtyEntered") as decimal?;
        decimal? priceEntered = mTab.GetValue("PriceEntered") as decimal?;
        Log.Fine("QtyEntered=" + qtyEntered + ", PriceEntered=" + priceEntered);
        var qty = qtyEntered ?? 0m;
        var price = priceEntered ?? 0m;

        //	Line Net Amt
        var lineNetAmt = qty * price;
        if (DecimalScale(lineNetAmt) > StdPrecision)
        {
            lineNetAmt = Math.Round(lineNetAmt, StdPrecision, MidpointRounding.AwayFromZero);
        }

        //	Calculate Tax Amount
        var isTaxIncluded = Env.GetContext(Env.GetCtx(), windowNo, "IsTaxIncluded") == "Y";

        decimal? taxAmt = null;
        if (mField.GetColumnName() == "TaxAmt")
        {
            taxAmt = mTab.GetValue("TaxAmt") as decimal?;
        }
        else
        {
            var taxId = mTab.GetValue("C_Tax_ID") as int?;
            if (taxId is { } cTaxId)
            {
                var tax = new MTax(ctx, cTaxId, null);
                taxAmt = tax.CalculateTax(lineNetAmt, isTaxIncluded, StdPrecision);
                mTab.SetValue("TaxAmt", taxAmt);
            }
        }

        //
        if (isTaxIncluded)
        {
            mTab.SetValue("LineTotalAmt", lineNetAmt);
            mTab.SetValue("LineNetAmt", lineNetAmt - (taxAmt ?? 0m));
        }
        else
        {
            mTab.SetValue("LineNetAmt", lineNetAmt);
            mTab.SetValue("LineTotalAmt", lineNetAmt + (taxAmt ?? 0m));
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

    /// <summary>Java <c>BigDecimal.scale()</c> for the CLR <see cref="decimal"/>.</summary>
    /// <param name="value">Value.</param>
    /// <returns>The scale (number of decimal places, 0-28).</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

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
}
