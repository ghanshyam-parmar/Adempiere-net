using System.Globalization;
using Compiere.Model.Cost;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Time &amp; Expense Report Callout.
/// Line-for-line port of <c>org.compiere.model.CalloutTimeExpense</c> (210 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file into the compiled <c>Compiere/Model</c> folder at integration.</para>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> dispatches the Java method names (<c>product</c>, <c>amount</c>) to
/// <see cref="Product"/> and <see cref="Amount"/>, and <see cref="CalloutEngine.IsCalloutActive"/> plus the inherited
/// <c>Log</c> are the Java members of the same name.</para>
/// <para><b>Type substitutions</b>: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>(Integer) value</c> → <c>value as int?</c> (Java's cast NPEs on null,
/// the Java guard treats null as "nothing selected"; the port keeps the guard without the NPE — the substitution used by
/// the other ported callouts); <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/> and
/// <c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>; <c>Env.ZERO</c> → <c>0m</c> (the ported
/// <see cref="Env"/> declares no <c>ZERO</c>); <c>mTab.setValue</c> → <see cref="GridTab.SetValue(string?,object?)"/>.</para>
/// <para><b>Env slice — private substitutes</b>: the ported <see cref="Env"/> has no
/// <c>getContextAsInt(ctx, WindowNo, …)</c> and no <c>getContextAsDate(ctx, WindowNo, …)</c> (documented on
/// <c>CalloutInvoice</c>/<c>CalloutOrder</c>/<c>CalloutMovement</c>), so <see cref="GetContextAsInt"/> and
/// <see cref="GetContextAsDate"/> reproduce the Java bodies here; delete them once <see cref="Env"/> gains the members.
/// The two-argument <c>Env.getContextAsInt(ctx, "$C_Currency_ID")</c> exists in the port and is called directly; it is the
/// only global-context read in the class.</para>
/// <para><b>JDBC substitution</b>: <c>DB.prepareStatement(sql, null)</c> + <c>setInt</c> + <c>executeQuery</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string,int)"/> with the positional parameter array and a
/// <c>DbDataReader</c>; the Java <c>finally { DB.close(rs, pstmt); }</c> becomes the <c>using</c> scopes (there is
/// intentionally no explicit <c>finally</c> — disposal is the close); <c>rs.getBigDecimal(name)</c> →
/// <c>IsDBNull(ordinal) ? null : GetDecimal(ordinal)</c> (JDBC returns <see langword="null"/> for NULL);
/// <c>rs.getDate("ValidFrom")</c> → <c>DateTime?</c> via <c>GetDateTime</c>; <c>Integer.valueOf(rs.getInt("C_Currency_ID"))</c>
/// + <c>rs.wasNull()</c> → a single <c>IsDBNull</c> guard (equivalent: the currency is only written when the column is not
/// NULL). Java's checked <c>SQLException</c> has no C# counterpart, so the block catches <see cref="Exception"/> and returns
/// <c>e.getMessage()</c> as Java's <c>getLocalizedMessage()</c> does.</para>
/// <para><b>Semantics reproduced</b>: both queries run in Java's order (current price list, then — only when no price row
/// was accepted — the base price list), the row loop stops at the first <c>ValidFrom</c> that is NULL or not after
/// <c>DateExpense</c>, the price falls back <c>PriceStd</c> → <c>PriceList</c> → <c>PriceLimit</c>, the currency is written
/// only when the row has one, and when no price is found at all <c>ExpenseAmt</c> is set to <c>0</c> (<c>Env.ZERO</c>).
/// In <see cref="Amount"/> the converted amount is the unmodified <c>ExpenseAmt</c> unless it is non-zero and the source
/// currency differs from the global <c>$C_Currency_ID</c>, in which case the ported
/// <see cref="MConversionRate.Convert(IDictionary{string,object?},decimal?,int,int,DateTime?,int,int,int)"/> is called with
/// the same arguments (<c>DateExpense</c> may be null, which Java also allows).</para>
/// <para><b>Nullability substitutions</b>: Java casts <c>ExpenseAmt</c>/<c>C_Currency_ID</c> and calls
/// <c>compareTo</c>/<c>intValue()</c>, which NPE for an empty tab cell; the port's lifted pattern checks treat null as
/// "no conversion" instead (no nullable <c>.Value</c> access is used). <c>MConversionRate.convert</c> returns
/// <see langword="null"/> when no rate exists, exactly as Java's <c>BigDecimal</c> return does.</para>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization). No other member is omitted.</para>
/// </remarks>
public class CalloutTimeExpense : CalloutEngine
{
    /// <summary>
    /// Expense Report Line - called from M_Product_ID, S_ResourceAssignment_ID - set ExpenseAmt.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="WindowNo">current Window No.</param>
    /// <param name="mTab">Grid Tab.</param>
    /// <param name="mField">Grid Field.</param>
    /// <param name="value">New Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Product(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField, object? value)
    {
        var mProductId = value as int?;
        if (mProductId is not int productId || productId == 0)
        {
            return "";
        }

        decimal? priceActual = null;

        //	get expense date - or default to today's date
        var dateExpense = GetContextAsDate(ctx, WindowNo, "DateExpense") ?? DateTime.Now;

        string? sql = null;
        try
        {
            var noPrice = true;

            //	Search Pricelist for current version
            sql = "SELECT bomPriceStd(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceStd,"
                  + "bomPriceList(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceList,"
                  + "bomPriceLimit(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceLimit,"
                  + "p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID "
                  + "FROM M_Product p, M_ProductPrice pp, M_Pricelist pl, M_PriceList_Version pv "
                  + "WHERE p.M_Product_ID=pp.M_Product_ID"
                  + " AND pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID"
                  + " AND pv.M_PriceList_ID=pl.M_PriceList_ID"
                  + " AND pv.IsActive='Y'"
                  + " AND p.M_Product_ID=?"		//	1
                  + " AND pl.M_PriceList_ID=?"	//	2
                  + " ORDER BY pv.ValidFrom DESC";
            using (var pstmt = DB.PrepareStatement(sql,
                       [productId, GetContextAsInt(ctx, WindowNo, "M_PriceList_ID")], null))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read() && noPrice)
                {
                    var validFromOrdinal = rs.GetOrdinal("ValidFrom");
                    var plDate = rs.IsDBNull(validFromOrdinal) ? (DateTime?)null : rs.GetDateTime(validFromOrdinal);
                    //	we have the price list
                    //	if order date is after or equal PriceList validFrom
                    if (plDate is null || !(dateExpense < plDate))
                    {
                        noPrice = false;
                        //	Price
                        var priceStdOrdinal = rs.GetOrdinal("PriceStd");
                        priceActual = rs.IsDBNull(priceStdOrdinal) ? null : rs.GetDecimal(priceStdOrdinal);
                        if (priceActual is null)
                        {
                            var priceListOrdinal = rs.GetOrdinal("PriceList");
                            priceActual = rs.IsDBNull(priceListOrdinal) ? null : rs.GetDecimal(priceListOrdinal);
                        }

                        if (priceActual is null)
                        {
                            var priceLimitOrdinal = rs.GetOrdinal("PriceLimit");
                            priceActual = rs.IsDBNull(priceLimitOrdinal) ? null : rs.GetDecimal(priceLimitOrdinal);
                        }

                        //	Currency
                        var currencyOrdinal = rs.GetOrdinal("C_Currency_ID");
                        if (!rs.IsDBNull(currencyOrdinal))
                        {
                            mTab.SetValue("C_Currency_ID", rs.GetInt32(currencyOrdinal));
                        }
                    }
                }
            }

            //	no prices yet - look base pricelist
            if (noPrice)
            {
                //	Find if via Base Pricelist
                sql = "SELECT bomPriceStd(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceStd,"
                      + "bomPriceList(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceList,"
                      + "bomPriceLimit(p.M_Product_ID,pv.M_PriceList_Version_ID) AS PriceLimit,"
                      + "p.C_UOM_ID,pv.ValidFrom,pl.C_Currency_ID "
                      + "FROM M_Product p, M_ProductPrice pp, M_Pricelist pl, M_Pricelist bpl, M_PriceList_Version pv "
                      + "WHERE p.M_Product_ID=pp.M_Product_ID"
                      + " AND pp.M_PriceList_Version_ID=pv.M_PriceList_Version_ID"
                      + " AND pv.M_PriceList_ID=bpl.M_PriceList_ID"
                      + " AND pv.IsActive='Y'"
                      + " AND bpl.M_PriceList_ID=pl.BasePriceList_ID"	//	Base
                      + " AND p.M_Product_ID=?"		//  1
                      + " AND pl.M_PriceList_ID=?"	//	2
                      + " ORDER BY pv.ValidFrom DESC";

                //close previous statement
                using var pstmt = DB.PrepareStatement(sql,
                    [productId, GetContextAsInt(ctx, WindowNo, "M_PriceList_ID")], null);
                using var rs = pstmt.ExecuteReader();
                while (rs.Read() && noPrice)
                {
                    var validFromOrdinal = rs.GetOrdinal("ValidFrom");
                    var plDate = rs.IsDBNull(validFromOrdinal) ? (DateTime?)null : rs.GetDateTime(validFromOrdinal);
                    //	we have the price list
                    //	if order date is after or equal PriceList validFrom
                    if (plDate is null || !(dateExpense < plDate))
                    {
                        noPrice = false;
                        //	Price
                        var priceStdOrdinal = rs.GetOrdinal("PriceStd");
                        priceActual = rs.IsDBNull(priceStdOrdinal) ? null : rs.GetDecimal(priceStdOrdinal);
                        if (priceActual is null)
                        {
                            var priceListOrdinal = rs.GetOrdinal("PriceList");
                            priceActual = rs.IsDBNull(priceListOrdinal) ? null : rs.GetDecimal(priceListOrdinal);
                        }

                        if (priceActual is null)
                        {
                            var priceLimitOrdinal = rs.GetOrdinal("PriceLimit");
                            priceActual = rs.IsDBNull(priceLimitOrdinal) ? null : rs.GetDecimal(priceLimitOrdinal);
                        }

                        //	Currency
                        var currencyOrdinal = rs.GetOrdinal("C_Currency_ID");
                        if (!rs.IsDBNull(currencyOrdinal))
                        {
                            mTab.SetValue("C_Currency_ID", rs.GetInt32(currencyOrdinal));
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql!, e);
            return e.Message;
        }

        //	finish
        if (priceActual is null)
        {
            priceActual = 0m; //	Env.ZERO
        }

        mTab.SetValue("ExpenseAmt", priceActual);
        return "";
    }	//	Expense_Product

    /// <summary>
    /// Expense - Amount - called from ExpenseAmt, C_Currency_ID - calculates ConvertedAmt.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="WindowNo">current Window No.</param>
    /// <param name="mTab">Grid Tab.</param>
    /// <param name="mField">Grid Field.</param>
    /// <param name="value">New Value.</param>
    /// <returns><see langword="null"/> or error message.</returns>
    public string Amount(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField, object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        //	get values
        var expenseAmt = mTab.GetValue("ExpenseAmt") as decimal?;
        var cCurrencyFromId = mTab.GetValue("C_Currency_ID") as int?;
        var cCurrencyToId = Env.GetContextAsInt(ctx, "$C_Currency_ID");
        var dateExpense = GetContextAsDate(ctx, WindowNo, "DateExpense");
        //
        Log.Fine("Amt=" + expenseAmt + ", C_Currency_ID=" + cCurrencyFromId);
        //	Converted Amount = Unit price
        var convertedAmt = expenseAmt;
        //	convert if required
        if (convertedAmt is decimal convertedValue && convertedValue != 0m //	compareTo(Env.ZERO) != 0
            && cCurrencyFromId is int currencyFromId && cCurrencyToId != currencyFromId)
        {
            var adClientId = GetContextAsInt(ctx, WindowNo, "AD_Client_ID");
            var adOrgId = GetContextAsInt(ctx, WindowNo, "AD_Org_ID");
            convertedAmt = MConversionRate.Convert(ctx,
                convertedValue, currencyFromId, cCurrencyToId,
                dateExpense, 0, adClientId, adOrgId);
        }

        mTab.SetValue("ConvertedAmt", convertedAmt);
        Log.Fine("= ConvertedAmt=" + convertedAmt);

        return "";
    }	//	Expense_Amount

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The value, or 0.</returns>
    private int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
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
    private DateTime? GetContextAsDate(IDictionary<string, object?> ctx, int windowNo, string context)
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
}	//	CalloutTimeExpense
