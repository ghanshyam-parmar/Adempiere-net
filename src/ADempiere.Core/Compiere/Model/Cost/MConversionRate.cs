using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Cost;

/// <summary>
/// Currency Conversion Rate Model.
/// Port of <c>org.compiere.model.MConversionRate</c> (502 lines).
/// </summary>
/// <remarks>
/// <para>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Cost</c> with the rest of the costing staging folder, and <c>ADempiere.Core.csproj</c> currently
/// excludes <c>Compiere/Model/Cost/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Type substitutions: <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> and
/// <c>java.util.Date</c> → <see cref="DateTime"/>?; <c>java.util.Calendar</c> → <see cref="DateTime"/>; <c>java.util.Properties</c>
/// → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>PreparedStatement</c>/<c>ResultSet</c>
/// → the provider-neutral <see cref="DbDataReader"/> used by the load constructor; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>;
/// <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/> (house convention); <c>Env.ZERO</c>/<c>Env.ONE</c> →
/// <c>0m</c>/<c>1m</c> (the port's <c>Env</c> declares neither constant).</para>
/// <para>BigDecimal semantics: <c>MathContext.DECIMAL128</c> division becomes plain <see cref="decimal"/> division
/// (<c>1m / rate</c>), so the reciprocal has the 28–29 significant digits of <see cref="decimal"/> instead of Java's 34;
/// <c>scale()</c>/<c>setScale(n, RoundingMode.HALF_UP)</c> are reproduced with a scale probe and
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/>.</para>
/// <para>Gaps and deviations:</para>
/// <list type="bullet">
/// <item>Java's <c>setMultiplyRate</c>/<c>setDivideRate</c> override the generated setters, so <em>every</em> assignment
/// through the generated setter recomputes the companion rate. The generated <see cref="X_C_Conversion_Rate"/>
/// properties cannot be overridden without editing the generated file, so the port keeps the Java methods as
/// <see cref="SetMultiplyRate"/> and <see cref="SetDivideRate"/>: assigning the <c>MultiplyRate</c>/<c>DivideRate</c>
/// property directly only writes that column. Callers that need the paired rate must use the methods.</item>
/// <item>The generated <c>AD_Client_ID</c>/<c>AD_Org_ID</c> properties are getter-only, so the writes that Java performs
/// through <c>setAD_Client_ID</c>/<c>setAD_Org_ID</c> go through <c>PO.Set_ValueNoCheck</c> with the generated
/// <c>COLUMNNAME_*</c> constants — exactly the call the Java generated setters make.</item>
/// <item>Java saves errors through the inherited <c>PO</c> logger (<c>log.saveError</c>); the port's <see cref="PO"/>
/// exposes only a private static logger, so the class logger <c>s_log</c> is used instead (the same substitution as the
/// already-ported <c>MTax</c>/<c>MUOMConversion</c>/<c>MStorage</c>).</item>
/// <item>Java's <c>DB.getSQLValueBD</c> logs and returns <see langword="null"/> on error; the port has only
/// <c>DB.GetSQLValueBDEx</c>, so <see cref="GetRate(int, int, DateTime?, int, int, int)"/> keeps Java's behaviour with an
/// explicit catch (the pattern already used by <c>MStorage.GetQtyAvailable</c>).</item>
/// <item><see cref="ConvertBase"/> calls <c>MClientInfo.GetC_Currency_ID()</c> in place of Java's
/// <c>MClient.get(ctx).getC_Currency_ID()</c>: the port's <c>MClient</c> slice does not expose that member, and
/// <c>MClientInfo</c> is the next hop of the Java chain. That member is itself a documented gap in the port and returns
/// 0 until the <c>MAcctSchema</c> wiring lands, so <see cref="ConvertBase"/> bases on currency 0 for now.</item>
/// <item><c>Trx.get(trxName, true)</c> returns <c>Trx?</c> here; the null-forgiving operator keeps Java's assumption that
/// the transaction was created.</item>
/// <item><c>setRate(...) throws Exception</c> and the two currency checks throw a plain <see cref="Exception"/>, because
/// C# has no checked-exception declaration; the required-amount check of <c>convert</c> is an
/// <see cref="ArgumentException"/>.</item>
/// <item>Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule).</item>
/// <item>A <see langword="null"/> rate column is treated as 0 in <c>beforeSave</c> and a <see langword="null"/> amount is
/// rejected in <c>Convert</c>, as in Java; the remaining nullable reads are guarded so a missing row cannot throw
/// <see cref="NullReferenceException"/> where Java would <c>NullPointerException</c>.</item>
/// </list>
/// </remarks>
public class MConversionRate : X_C_Conversion_Rate
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MConversionRate));

    /// <summary>Cache (5 minutes).</summary>
    private static readonly CCache<int, MConversionRate> s_cache = new(Table_Name, 40, 5); //	5 minutes

    /// <summary>
    /// Convert an amount to base Currency.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="amt">Amount to be converted.</param>
    /// <param name="curFromId">The <c>C_Currency_ID</c> FROM.</param>
    /// <param name="convDate">Conversion date — if null — use current date.</param>
    /// <param name="cConversionTypeId">Conversion rate type — if 0 — use Default.</param>
    /// <param name="adClientId">Client.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <returns>Converted amount.</returns>
    public static decimal? ConvertBase(IDictionary<string, object?> ctx,
        decimal? amt, int curFromId,
        DateTime? convDate, int cConversionTypeId,
        int adClientId, int adOrgId)
    {
        return Convert(ctx, amt, curFromId, MClientInfo.Get(ctx).GetC_Currency_ID(),
            convDate, cConversionTypeId, adClientId, adOrgId);
    } //	convertBase

    /// <summary>
    /// Convert an amount with today's default rate.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="amt">Amount to be converted.</param>
    /// <param name="curFromId">The <c>C_Currency_ID</c> FROM.</param>
    /// <param name="curToId">The <c>C_Currency_ID</c> TO.</param>
    /// <param name="adClientId">Client.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <returns>Converted amount.</returns>
    public static decimal? Convert(IDictionary<string, object?> ctx,
        decimal? amt, int curFromId, int curToId,
        int adClientId, int adOrgId)
    {
        return Convert(ctx, amt, curFromId, curToId, null, 0, adClientId, adOrgId);
    } //  convert

    /// <summary>
    /// Convert an amount.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="amt">Amount to be converted.</param>
    /// <param name="curFromId">The <c>C_Currency_ID</c> FROM.</param>
    /// <param name="curToId">The <c>C_Currency_ID</c> TO.</param>
    /// <param name="convDate">Conversion date — if null — use current date.</param>
    /// <param name="cConversionTypeId">Conversion rate type — if 0 — use Default.</param>
    /// <param name="adClientId">Client.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <returns>Converted amount or <see langword="null"/> if no rate.</returns>
    /// <exception cref="ArgumentException">The amount is <see langword="null"/>.</exception>
    public static decimal? Convert(IDictionary<string, object?> ctx,
        decimal? amt, int curFromId, int curToId,
        DateTime? convDate, int cConversionTypeId,
        int adClientId, int adOrgId)
    {
        if (amt is null)
        {
            throw new ArgumentException("Required parameter missing - Amt");
        }

        if (curFromId == curToId || amt.Value == 0m)
        {
            return amt;
        }

        //	Get Rate
        var retValue = GetRate(curFromId, curToId,
            convDate, cConversionTypeId,
            adClientId, adOrgId);
        if (retValue is null)
        {
            return null;
        }

        //	Get Amount in Currency Precision
        var value = retValue.Value * amt.Value;
        var stdPrecision = MCurrency.GetStdPrecision(ctx, curToId);
        if (DecimalScale(value) > stdPrecision)
        {
            value = Math.Round(value, stdPrecision, MidpointRounding.AwayFromZero);
        }

        return value;
    } //	convert

    /// <summary>
    /// Sets system spot conversion rate for a single day. Checks for overlaps of spot rate is made. If an overlap is
    /// found, the overlapping rate is removed.
    /// </summary>
    /// <param name="curFromISO">Currency from ISO code.</param>
    /// <param name="curToISO">Currency to ISO code.</param>
    /// <param name="spotDate">If null, today's date is used.</param>
    /// <param name="multiplyRate"><c>CurFrom_ISO * MultiplyRate = amount in CurTo_ISO</c>.</param>
    /// <exception cref="Exception">A currency ISO code is unknown.</exception>
    public static void SetRate(string curFromISO, string curToISO, DateTime? spotDate,
        decimal? multiplyRate)
    {
        var trxName = Trx.CreateTrxName();
        var trx = Trx.Get(trxName, true)!;
        var ctx = Env.GetCtx();
        var curFrom = MCurrency.Get(ctx, curFromISO);
        if (curFrom is null)
        {
            throw new Exception("Invalid currency " + curFromISO);
        }

        var curTo = MCurrency.Get(ctx, curToISO);
        if (curTo is null)
        {
            throw new Exception("Invalid currency " + curToISO);
        }

        //	Java clears HOUR_OF_DAY/MINUTE/SECOND/MILLISECOND of the spot date; DateTime.Date is the same truncation.
        var startTs = (spotDate ?? DateTime.Now).Date;
        const string WhereClause = "C_Currency_ID=? and C_Currency_ID_To=? and ValidFrom>=? and ValidTo<=? and C_ConversionType_ID=?";
        MConversionRate? updateRate = null;
        var rates = new Query(ctx, I_C_Conversion_Rate.Table_Name, WhereClause, trxName)
            .SetParameters(curFrom.GetID(), curTo.GetID(), startTs, startTs, MConversionType.TYPE_SPOT)
            .List<MConversionRate>();

        if (rates.Count > 0)
        {
            foreach (var rate in rates)
            {
                if (rate.ValidFrom != rate.ValidTo)
                {
                    // Remove this since it's for more than one day
                    rate.DeleteEx(true, trxName);
                }
                else
                {
                    updateRate = rate;
                }
            }
        }

        if (updateRate is null)
        {
            updateRate = new MConversionRate(ctx, 0, trxName);
            updateRate.Set_ValueNoCheck(COLUMNNAME_AD_Client_ID, 0);
            updateRate.Set_ValueNoCheck(COLUMNNAME_AD_Org_ID, 0);
            updateRate.C_Currency_ID = curFrom.GetID();
            updateRate.C_Currency_ID_To = curTo.GetID();
            updateRate.ValidFrom = startTs;
            updateRate.ValidTo = startTs;
            updateRate.C_ConversionType_ID = MConversionType.TYPE_SPOT;
        }

        updateRate.SetMultiplyRate(multiplyRate);
        updateRate.SaveEx(trxName);
        trx.Commit(true);
        trx.Close();
    }

    /// <summary>
    /// Get Currency Conversion Rate.
    /// </summary>
    /// <param name="currencyFromId">The <c>C_Currency_ID</c> FROM.</param>
    /// <param name="currencyToId">The <c>C_Currency_ID</c> TO.</param>
    /// <param name="conversionDate">The conversion date — if null — use current date.</param>
    /// <param name="conversionTypeId">Conversion rate type — if 0 — use Default.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="organizationId">Organization.</param>
    /// <returns>Currency rate or <see langword="null"/>.</returns>
    public static decimal? GetRate(int currencyFromId, int currencyToId,
        DateTime? conversionDate, int conversionTypeId, int clientId, int organizationId)
    {
        if (currencyFromId == currencyToId)
        {
            return 1m;
        }

        //	Conversion Type
        var cConversionTypeId = conversionTypeId;
        if (cConversionTypeId == 0)
        {
            cConversionTypeId = MConversionType.GetDefault(clientId);
        }

        //	Conversion Date
        if (conversionDate is null)
        {
            conversionDate = DateTime.Now;
        }

        //	Get Rate
        const string Sql = "SELECT MultiplyRate "
            + "FROM C_Conversion_Rate "
            + "WHERE C_Currency_ID=?"                                 //	#1
            + " AND C_Currency_ID_To=?"                               //	#2
            + " AND	C_ConversionType_ID=?"                            //	#3
            + " AND	? >= ValidFrom"                                   //	#4
            + " AND	? <= ValidTo"                                     //	#5
            + " AND AD_Client_ID IN (0,?)"                            //	#6
            + " AND AD_Org_ID IN (0,?) "                              //	#7
            + " AND IsActive='Y' "                                    //	#6
            + "ORDER BY AD_Client_ID DESC, AD_Org_ID DESC, ValidFrom DESC";
        decimal? retValue;
        try
        {
            retValue = DB.GetSQLValueBDEx(null, Sql, currencyFromId, currencyToId, cConversionTypeId, conversionDate,
                conversionDate, clientId, organizationId);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
            retValue = null;
        }

        if (retValue is null)
        {
            s_log.Info("getRate - not found - CurFrom=" + currencyFromId
                + ", CurTo=" + currencyToId
                + ", " + conversionDate
                + ", Type=" + conversionTypeId
                + (conversionTypeId == cConversionTypeId ? "" : "->" + cConversionTypeId)
                + ", Client=" + clientId
                + ", Org=" + organizationId);
        }

        return retValue;
    } //	getRate

    /// <summary>
    /// Get Conversion Rate ID from Currency.
    /// </summary>
    /// <param name="currencyFromId">The <c>C_Currency_ID</c> FROM.</param>
    /// <param name="currencyToId">The <c>C_Currency_ID</c> TO.</param>
    /// <param name="conversionDate">The conversion date — if null — use current date.</param>
    /// <param name="conversionTypeId">Conversion rate type — if 0 — use Default.</param>
    /// <param name="clientId">Client.</param>
    /// <param name="organizationId">Organization.</param>
    /// <returns>The <c>C_Conversion_Rate_ID</c>, or 0 when the currencies are equal.</returns>
    public static int GetConversionRateId(int currencyFromId, int currencyToId, DateTime? conversionDate,
        int conversionTypeId, int clientId, int organizationId)
    {
        if (currencyFromId == currencyToId)
        {
            return 0;
        }

        //	Conversion Type
        var internalConversionTypeId = conversionTypeId;
        if (internalConversionTypeId == 0)
        {
            internalConversionTypeId = MConversionType.GetDefault(clientId);
        }

        //	Conversion Date
        if (conversionDate is null)
        {
            conversionDate = DateTime.Now;
        }

        //	Get Rate
        const string Sql = "SELECT C_Conversion_Rate_ID "
            + "FROM C_Conversion_Rate "
            + "WHERE C_Currency_ID=?"                                  //	#1
            + " AND C_Currency_ID_To=?"                                //	#2
            + " AND	C_ConversionType_ID=?"                             //	#3
            + " AND	? >= ValidFrom"                                    //	#4
            + " AND	? <= ValidTo"                                      //	#5
            + " AND AD_Client_ID IN (0,?)"                             //	#6
            + " AND AD_Org_ID IN (0,?) "                               //	#7
            + " AND IsActive = 'Y' "                                   //	#8
            + "ORDER BY AD_Client_ID DESC, AD_Org_ID DESC, ValidFrom DESC";
        //	Get
        var conversionRateId = DB.GetSQLValue(null, Sql, currencyFromId, currencyToId, internalConversionTypeId,
            conversionDate, conversionDate, clientId, organizationId);
        //	Show Log
        if (conversionRateId == -1)
        {
            s_log.Info("getRate - not found - CurFrom=" + currencyFromId
                + ", CurTo=" + currencyToId
                + ", " + conversionDate
                + ", Type=" + conversionTypeId
                + (conversionTypeId == internalConversionTypeId ? "" : "->" + internalConversionTypeId)
                + ", Client=" + clientId
                + ", Org=" + organizationId);
        }

        //	Return
        return conversionRateId;
    } //	getConversionRateId

    /// <summary>
    /// Get Rate from Conversion ID.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cConversionRateId">The <c>C_Conversion_Rate_ID</c>.</param>
    /// <returns>The multiply rate, or <see langword="null"/> when the conversion does not exist.</returns>
    public static decimal? GetRate(IDictionary<string, object?> ctx, int cConversionRateId)
    {
        var conversion = Get(ctx, cConversionRateId);
        //	Valid conversion
        if (conversion is null)
        {
            return null;
        }

        // Default Return
        return conversion.MultiplyRate;
    }

    /// <summary>
    /// Get <see cref="MConversionRate"/> from Cache.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cConversionRateId">Id.</param>
    /// <returns><see cref="MConversionRate"/> or <see langword="null"/>.</returns>
    public static MConversionRate? Get(IDictionary<string, object?> ctx, int cConversionRateId)
    {
        if (cConversionRateId <= 0)
        {
            return null;
        }

        var key = cConversionRateId;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MConversionRate(ctx, cConversionRateId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }

        return retValue;
    } //	get

    /**************************************************************************
     * 	Standard Constructor
     *	@param ctx context
     *	@param C_Conversion_Rate_ID id
     *	@param trxName transaction
     */
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cConversionRateId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MConversionRate(IDictionary<string, object?> ctx, int cConversionRateId, string? trxName = null)
        : base(ctx, cConversionRateId, trxName)
    {
        if (cConversionRateId == 0)
        {
            //	setC_Conversion_Rate_ID (0);
            //	setC_Currency_ID (0);
            //	setC_Currency_ID_To (null);
            base.DivideRate = 0m;
            base.MultiplyRate = 0m;
            ValidFrom = DateTime.Now;
        }
    } //	MConversionRate

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MConversionRate(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MConversionRate

    /// <summary>
    /// New Constructor.
    /// </summary>
    /// <param name="po">Parent.</param>
    /// <param name="cConversionTypeId">Conversion type.</param>
    /// <param name="cCurrencyId">Currency.</param>
    /// <param name="cCurrencyIdTo">Currency to.</param>
    /// <param name="multiplyRate">Multiply rate.</param>
    /// <param name="validFrom">Valid from.</param>
    public MConversionRate(PO po,
        int cConversionTypeId,
        int cCurrencyId, int cCurrencyIdTo,
        decimal? multiplyRate, DateTime? validFrom)
        : this(po.GetCtx(), 0, po.Get_TrxName())
    {
        SetClientOrg(po);
        C_ConversionType_ID = cConversionTypeId;
        C_Currency_ID = cCurrencyId;
        C_Currency_ID_To = cCurrencyIdTo;
        //
        SetMultiplyRate(multiplyRate);
        ValidFrom = validFrom;
    } //	MConversionRate

    /// <summary>
    /// Set Multiply Rate. Sets also Divide Rate.
    /// </summary>
    /// <param name="multiplyRate">Multiply rate.</param>
    public void SetMultiplyRate(decimal? multiplyRate)
    {
        if (multiplyRate is null
            || multiplyRate.Value == 0m
            || multiplyRate.Value == 1m)
        {
            base.DivideRate = 1m;
            base.MultiplyRate = 1m;
        }
        else
        {
            base.MultiplyRate = multiplyRate;
            base.DivideRate = 1m / multiplyRate.Value;
        }
    } //	setMultiplyRate

    /// <summary>
    /// Set Divide Rate. Sets also Multiply Rate.
    /// </summary>
    /// <param name="divideRate">Divide rate.</param>
    public void SetDivideRate(decimal? divideRate)
    {
        if (divideRate is null
            || divideRate.Value == 0m
            || divideRate.Value == 1m)
        {
            base.DivideRate = 1m;
            base.MultiplyRate = 1m;
        }
        else
        {
            base.DivideRate = divideRate;
            base.MultiplyRate = 1m / divideRate.Value;
        }
    } //	setDivideRate

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MConversionRate[");
        sb.Append(GetID())
            .Append(",Currency=").Append(C_Currency_ID)
            .Append(",To=").Append(C_Currency_ID_To)
            .Append(", Multiply=").Append(MultiplyRate)
            .Append(",Divide=").Append(DivideRate)
            .Append(", ValidFrom=").Append(ValidFrom);
        sb.Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Before Save. — Same Currency — Date Range Check — Set To date to 2056.
    /// </summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True if OK to save.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	From - To is the same
        if (C_Currency_ID == C_Currency_ID_To)
        {
            s_log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@C_Currency_ID@ = @C_Currency_ID@"));
            return false;
        }

        //	Nothing to convert
        if ((MultiplyRate ?? 0m) <= 0m)
        {
            s_log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@MultiplyRate@ <= 0"));
            return false;
        }

        //	Date Range Check
        var from = ValidFrom;
        if (ValidTo is null)
        {
            ValidTo = TimeUtil.GetDay(2056, 1, 29); //	 no exchange rates after my 100th birthday
        }

        var to = ValidTo;

        if (to < from)
        {
            var df = DisplayType.GetDateFormat(DisplayType.Date);
            s_log.SaveError("Error", df.Format(to.Value) + " < " + df.Format(from.Value));
            return false;
        }

        return true;
    } //	beforeSave

    /// <summary>
    /// Return the message to show when no exchange rate is found.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adMessage">Message name.</param>
    /// <param name="currencyFromId">The <c>C_Currency_ID</c> FROM.</param>
    /// <param name="currencyToId">The <c>C_Currency_ID</c> TO.</param>
    /// <param name="convertionTypeId">Conversion type — if 0 — use Default.</param>
    /// <param name="date">Conversion date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The translated message.</returns>
    public static string GetErrorMessage(IDictionary<string, object?> ctx, string? adMessage, int currencyFromId,
        int currencyToId, int convertionTypeId, DateTime? date, string? trxName)
    {
        var conversionTypeId = convertionTypeId;
        if (conversionTypeId == 0)
        {
            conversionTypeId = MConversionType.GetDefault(Env.GetAD_Client_ID(ctx));
        }

        var retValue = Msg.GetMsg(ctx, adMessage,
            new object?[]
            {
                MCurrency.Get(ctx, currencyFromId).ISO_Code,
                MCurrency.Get(ctx, currencyToId).ISO_Code,
                new MConversionType(ctx, conversionTypeId, trxName).Name, date
            });
        return retValue;
    }

    /// <summary>Returns the scale (digits after the decimal point) of a <see cref="decimal"/>.</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
} //	MConversionRate
