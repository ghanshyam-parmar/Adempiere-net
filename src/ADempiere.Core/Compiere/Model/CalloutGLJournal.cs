using System.Globalization;
using Compiere.Model.Acct.Core;
using Compiere.Model.Cost;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// GL Journal Callouts (Java <c>org.compiere.model.CalloutGLJournal</c>, 272 Java lines; Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the
/// <c>period</c>/<c>rate</c>/<c>amt</c>/<c>account</c>/<c>alias</c> names held by <c>AD_Column.Callout</c> dispatch to
/// <see cref="Period"/>, <see cref="Rate"/>, <see cref="Amt"/>, <see cref="Account"/> and <see cref="Alias"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><b>Env helpers</b>: the ported <see cref="Env"/> is a slice and declares no
/// <c>getContextAsInt(ctx, WindowNo, …)</c>, so <see cref="GetContextAsInt(IDictionary{string,object?},int,string)"/>
/// reproduces the Java body as a private instance helper (the same approach the ported
/// <see cref="CalloutInvoice"/>/<see cref="CalloutInOut"/> take). <c>Env.ZERO</c>/<c>Env.ONE</c> are written as
/// <c>0m</c>/<c>1m</c> (the ported <see cref="Env"/> declares neither).</description></item>
/// <item><description><b>Missing constant</b>: Java imports <c>X_C_Period.PERIODTYPE_AdjustmentPeriod</c>, which the
/// ported generated <see cref="Adempiere.Core.Domains.Models.X_C_Period"/> does not declare;
/// <see cref="PERIODTYPE_AdjustmentPeriod"/> redeclares it privately with Java's value <c>"A"</c> (the same declaration
/// the ported <c>MJournal</c>/<c>MJournalBatch</c> make). <c>MPeriod.PERIODTYPE_StandardCalendarPeriod</c> exists in the
/// port with the identical value <c>"S"</c> and is used unchanged.</description></item>
/// <item><description><b>Rows of a scalar query</b>: Java's <c>DB.runResultSetFunction</c> +
/// <c>ResultSetIterable</c> pipeline of the <c>DateAcct</c> branch is reproduced with the ported
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string,int)"/> and a <see cref="System.Data.Common.DbDataReader"/>
/// loop in the same <c>using</c> scope; the single selected column is read positionally through
/// <see cref="JdbcRead.GetInt(System.Data.Common.DbDataReader,int)"/> (Java's 1-based
/// <c>row.getInt("C_Period_ID")</c> becomes ordinal 0). The port has no <c>runResultSetFunction</c>.</description></item>
/// <item><description><b>Result-set parameters</b>: <c>List.of(clientId, dateAcct, "Y", …)</c> becomes the positional
/// parameter array of <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string,int)"/>; the Java
/// <c>io.vavr</c> containers have no counterpart and are not needed.</description></item>
/// <item><description><b>Option wrappers</b>: <c>Option.of(MPeriod.get(...))</c>/<c>Option.of(dateAcct)</c> +
/// <c>peek</c> of Java 8 Optional/Option become plain null tests; the ported <see cref="MPeriod.Get"/> already returns
/// <see cref="MPeriod"/>?. Java's <c>Timestamp.before/after</c> become the lifted (null-propagating) comparison operators
/// on <see cref="DateTime"/>?, so a <see langword="null"/> date never enters the branch — the same outcome as the Java
/// <c>Option.peek</c>, which skips a null date.</description></item>
/// <item><description><b>Numeric types</b>: <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?,
/// <c>Timestamp</c> → <see cref="DateTime"/>?, <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/> through <see cref="SetScale"/>.</description></item>
/// <item><description><b>Casts</b>: the Java <c>Integer</c>/<c>Timestamp</c> casts are written <c>value as int?</c> /
/// <c>value as DateTime?</c> and their unboxing counterpart <c>(int)value!</c> where Java auto-unboxes into
/// <see cref="MAccount"/>. The Java casts NPE/ClassCastException on a wrong type; the <c>as</c> forms yield
/// <see langword="null"/> instead, which the surrounding guards already treat as "nothing selected". Where the
/// auto-unboxing is load-bearing (<see cref="Alias"/>) the explicit unboxing cast is kept.</description></item>
/// <item><description><b>Constant tests</b>: Java's <c>colName.equals("…")</c> chains on the field's column name are
/// written as ordinal <c>==</c> comparisons and a pattern-matching <c>is … or …</c> list; the column-name literals are
/// the ones the Java source holds (the corresponding <c>MJournalLine</c>/<c>MAccount</c> constants do not all exist in
/// the port).</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutGLJournal : CalloutEngine
{
    /// <summary>Period type: adjustment period (Java <c>X_C_Period.PERIODTYPE_AdjustmentPeriod</c>, which the ported
    /// <see cref="Adempiere.Core.Domains.Models.X_C_Period"/> does not declare; the value is Java's).</summary>
    private const string PERIODTYPE_AdjustmentPeriod = "A";

    /// <summary>
    /// Journal - Period. Check that the selected period is in the DateAcct range or is an adjusting period.
    /// Called when <c>C_Period_ID</c>, <c>DateAcct</c> or <c>DateDoc</c> changes (Java <c>period</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Period(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        var colName = gridField.GetColumnName();
        if (value is null)
        {
            return "";
        }

        var clientId = GetContextAsInt(ctx, windowNo, "AD_Client_ID");
        var dateAcct = colName == "DateAcct" ? value as DateTime? : gridTab.GetValue("DateAcct") as DateTime?;
        var periodId = 0;
        if (colName == "C_Period_ID")
        {
            periodId = value as int? ?? 0;
        }

        //  When DateDoc is changed, update DateAcct
        if (colName == "DateDoc")
        {
            gridTab.SetValue("DateAcct", value);
        }
        else if (colName == "DateAcct")
        {
            //  When DateAcct is changed, set C_Period_ID
            const string Sql = "SELECT C_Period_ID "
                               + "FROM C_Period "
                               + "WHERE C_Year_ID IN "
                               + "	(SELECT C_Year_ID FROM C_Year WHERE C_Calendar_ID ="
                               + "  (SELECT C_Calendar_ID FROM AD_ClientInfo WHERE AD_Client_ID=?))"
                               + " AND ? BETWEEN StartDate AND EndDate"
                               + " AND IsActive = ?"
                               + " AND PeriodType IN ( ? , ? )";
            using var pstmt = DB.PrepareStatement(Sql,
                [clientId, dateAcct, "Y", MPeriod.PERIODTYPE_StandardCalendarPeriod, PERIODTYPE_AdjustmentPeriod],
                null);
            using var resultSet = pstmt.ExecuteReader();
            while (resultSet.Read())
            {
                var periodIdBasedOnAcctDate = JdbcRead.GetInt(resultSet, 0);
                gridTab.SetValue(MPeriod.COLUMNNAME_C_Period_ID, periodIdBasedOnAcctDate);
            }
        }
        else
        {
            //  When C_Period_ID is changed, check if in DateAcct range and set to end date if not
            var period = MPeriod.Get(ctx, periodId);
            if (period is not null)
            {
                var periodType = period.PeriodType;
                var startDate = period.StartDate;
                var endDate = period.EndDate;
                if (periodType == MPeriod.PERIODTYPE_StandardCalendarPeriod
                    || periodType == PERIODTYPE_AdjustmentPeriod)
                {
                    //  Standard Period
                    if (dateAcct < startDate || dateAcct > endDate)
                    {
                        gridTab.SetValue("DateAcct", endDate);
                    }
                }
            }
        }

        return "";
    } //  	Period

    /// <summary>
    /// Journal/Line - rate. Set <c>CurrencyRate</c> from <c>DateAcct</c>, <c>C_ConversionType_ID</c> and
    /// <c>C_Currency_ID</c> (Java <c>rate</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><c>""</c> or error message.</returns>
    public new string Rate(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (value is null)
        {
            return "";
        }

        //  Source info
        var currencyId = gridTab.GetValue("C_Currency_ID") as int? ?? 0;
        var conversionTypeId = gridTab.GetValue("C_ConversionType_ID") as int? ?? 0;
        var dateAcct = gridTab.GetValue("DateAcct") as DateTime?;
        if (dateAcct is null)
        {
            dateAcct = DateTime.Now; //	Java: new Timestamp(System.currentTimeMillis())
        }
        //
        var acctSchemaId = GetContextAsInt(ctx, windowNo, "C_AcctSchema_ID");
        var acctSchema = MAcctSchema.Get(ctx, acctSchemaId);
        var clientId = GetContextAsInt(ctx, windowNo, "AD_Client_ID");
        var orgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");

        var currencyRate = MConversionRate.GetRate(
            currencyId,
            acctSchema.C_Currency_ID,
            dateAcct,
            conversionTypeId,
            clientId,
            orgId
        );
        Log.Fine("rate = " + currencyRate);
        if (currencyRate is null)
        {
            currencyRate = 0m; //	Java: Env.ZERO
        }
        gridTab.SetValue("CurrencyRate", currencyRate);

        return "";
    } //	Rate

    /// <summary>
    /// JournalLine - Amt. Convert the source amount to the accounted amount (<c>AmtAcctDr</c>/<c>AmtAcctCr</c>).
    /// Called when the source amount (<c>AmtSourceCr</c>/<c>AmtSourceDr</c>) or the rate changes (Java <c>amt</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Amt(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (value is null || IsCalloutActive())
        {
            return "";
        }

        //  Get Target Currency & Precision from C_AcctSchema.C_Currency_ID
        var acctSchemaId = GetContextAsInt(ctx, windowNo, "C_AcctSchema_ID");
        var acctSchema = MAcctSchema.Get(ctx, acctSchemaId);
        var precision = acctSchema.GetStdPrecision();

        if (gridTab.GetValue("CurrencyRate") is not decimal currencyRate)
        {
            currencyRate = 1m; //	Java: Env.ONE
            gridTab.SetValue("CurrencyRate", currencyRate);
        }
        //  AmtAcct = AmtSource * CurrencyRate  ==> Precision
        var amtSourceDr = gridTab.GetValue("AmtSourceDr") as decimal? ?? 0m;
        var amtSourceCr = gridTab.GetValue("AmtSourceCr") as decimal? ?? 0m;

        var amtAcctDr = amtSourceDr * currencyRate;
        amtAcctDr = SetScale(amtAcctDr, precision);
        gridTab.SetValue("AmtAcctDr", amtAcctDr);
        var amtAcctCr = amtSourceCr * currencyRate;
        amtAcctCr = SetScale(amtAcctCr, precision);
        gridTab.SetValue("AmtAcctCr", amtAcctCr);

        return "";
    } //  Amt

    /// <summary>
    /// Account - clears the valid combination when one of the account dimensions changes (Java <c>account</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Account(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        var colName = gridField.GetColumnName();
        if (value is null || IsCalloutActive())
        {
            return "";
        }

        if (colName is "Account_ID"
            or "C_SubAcct_ID"
            or "M_Product_ID"
            or "C_BPartner_ID"
            or "AD_OrgTrx_ID"
            or "AD_Org_ID"
            or "C_LocFrom_ID"
            or "C_LocTo_ID"
            or "C_SalesRegion_ID"
            or "C_Project_ID"
            or "C_Campaign_ID"
            or "C_Activity_ID"
            or "User1_ID"
            or "User2_ID"
            or "User3_ID"
            or "User4_ID"
            or "UserElement1_ID"
            or "UserElement2_ID")
        {
            gridTab.SetValue("C_ValidCombination_ID", null);
            gridTab.SetValue("Alias_ValidCombination_ID", null);
        }

        return "";
    } // Account

    /// <summary>
    /// Alias - copies the selected valid combination into the account dimensions and vice versa (Java <c>alias</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value (the valid combination id).</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Alias(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        var colName = gridField.GetColumnName();
        if (value is null || IsCalloutActive())
        {
            return "";
        }

        var validCombinationId = (int)value!;
        if (colName == "Alias_ValidCombination_ID")
        {
            gridTab.SetValue("C_ValidCombination_ID", validCombinationId);
        }

        if (colName == "C_ValidCombination_ID")
        {
            gridTab.SetValue("Alias_ValidCombination_ID", validCombinationId);
        }

        if (colName == "C_ValidCombination_ID" || colName == "Alias_ValidCombination_ID")
        {
            var validCombination = new MAccount(ctx, validCombinationId, null);
            gridTab.SetValue("Account_ID", NonZero(validCombination.Account_ID));
            gridTab.SetValue("C_SubAcct_ID", NonZero(validCombination.C_SubAcct_ID));
            gridTab.SetValue("M_Product_ID", NonZero(validCombination.M_Product_ID));
            gridTab.SetValue("C_BPartner_ID", NonZero(validCombination.C_BPartner_ID));
            gridTab.SetValue("AD_OrgTrx_ID", NonZero(validCombination.AD_OrgTrx_ID));
            gridTab.SetValue("AD_Org_ID", NonZero(validCombination.AD_Org_ID));
            gridTab.SetValue("C_LocFrom_ID", NonZero(validCombination.C_LocFrom_ID));
            gridTab.SetValue("C_LocTo_ID", NonZero(validCombination.C_LocTo_ID));
            gridTab.SetValue("C_SalesRegion_ID", NonZero(validCombination.C_SalesRegion_ID));
            gridTab.SetValue("C_Project_ID", NonZero(validCombination.C_Project_ID));
            gridTab.SetValue("C_Campaign_ID", NonZero(validCombination.C_Campaign_ID));
            gridTab.SetValue("C_Activity_ID", NonZero(validCombination.C_Activity_ID));
            gridTab.SetValue("User1_ID", NonZero(validCombination.User1_ID));
            gridTab.SetValue("User2_ID", NonZero(validCombination.User2_ID));
            gridTab.SetValue("User3_ID", NonZero(validCombination.User3_ID));
            gridTab.SetValue("User4_ID", NonZero(validCombination.User4_ID));
            gridTab.SetValue("UserElement1_ID", NonZero(validCombination.UserElement1_ID));
            gridTab.SetValue("UserElement2_ID", NonZero(validCombination.UserElement2_ID));
        }

        return "";
    } // Alias

    /// <summary>Java <c>BigDecimal.setScale(scale, RoundingMode.HALF_UP)</c>.</summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">New scale.</param>
    /// <returns>The rounded value.</returns>
    private static decimal SetScale(decimal value, int scale)
        => Math.Round(value, scale, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Java's <c>getter() != 0 ? getter() : null</c> idiom used for every account dimension of <see cref="Alias"/>:
    /// a zero id is stored as <see langword="null"/>, any other id unchanged.
    /// </summary>
    /// <param name="value">Id read from the valid combination.</param>
    /// <returns>The id, or <see langword="null"/> for zero.</returns>
    private static object? NonZero(int value) => value != 0 ? value : null;

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>; the ported <see cref="Env"/> does not declare it).</summary>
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
}
