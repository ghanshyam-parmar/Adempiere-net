using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Model.
/// Port of <c>org.compiere.model.MRfQ</c> (268 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>? (<c>System.currentTimeMillis()</c>
/// -&gt; <see cref="DateTime.Now"/>); <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>PreparedStatement</c>/
/// <c>ResultSet</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over
/// <see cref="DbDataReader"/> (Java's explicit closes are the <c>using</c> declarations);
/// <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; <c>TimeUtil.addDays</c>/
/// <c>TimeUtil.getDaysBetween</c> -&gt; <see cref="TimeUtil.AddDays(DateTime?, int)"/>/
/// <see cref="TimeUtil.GetDaysBetween(DateTime?, DateTime?)"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_RfQ"/> cannot be edited): its reference-list
/// constants are not emitted by the C# generator, so the <c>QUOTETYPE_*</c> values this class uses are declared here with
/// the identical Java names and values (<c>"T"</c>, <c>"A"</c>, <c>"S"</c>) — the substitution
/// <see cref="MRfQResponse"/> documents. Flag columns are <c>"Y"</c>/<c>"N"</c> strings, so Java's
/// <c>setIsInvitedVendorsOnly(false)</c>/<c>setIsQuoteAllQty(false)</c>/<c>setIsQuoteTotalAmt(false)</c>/
/// <c>setIsRfQResponseAccepted(true)</c>/<c>setIsSelfService(true)</c>/<c>setProcessed(false)</c> are the generated
/// property setters with <c>"N"</c>/<c>"Y"</c>, and <c>getC_RfQ_ID()</c> is the generated getter-only
/// <c>C_RfQ_ID</c> property.</para>
/// <para><b>Dependencies now ported:</b> <see cref="MRfQLine"/> and <see cref="MRfQResponse"/> exist in this model set,
/// so <see cref="GetLines()"/> returns real <see cref="MRfQLine"/> records and <see cref="GetResponses(bool, bool)"/>
/// returns real <see cref="MRfQResponse"/> records (Java's own SQL, filters and ordering; the <c>CCache</c> values are
/// the ported model instances).</para>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Process.RfQResponseRank</c> (its <c>new X_C_RfQ</c> load,
/// its private quote-type predicates / <c>CheckQuoteTotalAmtOnly</c> / <c>GetLines</c> / <c>GetResponses</c> substitutes),
/// <c>Compiere.Process.RfQCreatePO</c> (its <c>new X_C_RfQ</c>, <c>RfqToString</c> and <c>GetResponses</c> substitutes),
/// <c>Compiere.Model.MRfQResponse</c> (<see cref="MRfQResponse.GetRfQ"/> and its private quote-type/check substitutes) and
/// <c>Compiere.Util.WebInfo</c> (<see cref="GetRfQs"/> / the <c>C_RfQ</c> row of <c>GetRfQResponse</c>, whose "not
/// ported" gap note is now obsolete).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQ : X_C_RfQ
{
    /// <summary>Quote type: quote selected lines.</summary>
    private const string QUOTETYPE_QuoteSelectedLines = "S";

    /// <summary>Quote type: total amount only.</summary>
    private const string QUOTETYPE_QuoteTotalOnly = "T";

    /// <summary>Quote type: quote all lines.</summary>
    private const string QUOTETYPE_QuoteAllLines = "A";

    /// <summary>Cache (Java's <c>s_cache</c>).</summary>
    private static readonly CCache<int, MRfQ> s_cache = new("C_RfQ", 10);

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQ));

    /// <summary>
    /// Get MRfQ from Cache.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQ_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>MRfQ.</returns>
    public static MRfQ Get(IDictionary<string, object?> ctx, int C_RfQ_ID, string? trxName)
    {
        var retValue = s_cache.Get(C_RfQ_ID);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MRfQ(ctx, C_RfQ_ID, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(C_RfQ_ID, retValue);
        }

        return retValue;
    }

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQ_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQ(IDictionary<string, object?> ctx, int C_RfQ_ID, string? trxName)
        : base(ctx, C_RfQ_ID, trxName)
    {
        if (C_RfQ_ID == 0)
        {
            //	setDateResponse/setDateWorkStart (new Timestamp(System.currentTimeMillis()))
            DateResponse = DateTime.Now;
            DateWorkStart = DateTime.Now;
            IsInvitedVendorsOnly = "N"; //	setIsInvitedVendorsOnly (false)
            QuoteType = QUOTETYPE_QuoteSelectedLines; //	setQuoteType (QUOTETYPE_QuoteSelectedLines)
            IsQuoteAllQty = "N"; //	setIsQuoteAllQty (false)
            IsQuoteTotalAmt = "N"; //	setIsQuoteTotalAmt (false)
            IsRfQResponseAccepted = "Y"; //	setIsRfQResponseAccepted (true)
            IsSelfService = "Y"; //	setIsSelfService (true)
            Processed = "N"; //	setProcessed (false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQ(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get active Lines.
    /// </summary>
    /// <returns>array of lines.</returns>
    public MRfQLine[] GetLines()
    {
        var list = new List<MRfQLine>();
        const string Sql = "SELECT * FROM C_RfQLine "
                           + "WHERE C_RfQ_ID=? AND IsActive='Y' "
                           + "ORDER BY Line";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_RfQ_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRfQLine(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>
    /// Get RfQ Responses.
    /// </summary>
    /// <param name="activeOnly">active responses only.</param>
    /// <param name="completedOnly">complete responses only.</param>
    /// <returns>array of responses.</returns>
    public MRfQResponse[] GetResponses(bool activeOnly, bool completedOnly)
    {
        var list = new List<MRfQResponse>();
        var sql = new StringBuilder("SELECT * FROM C_RfQResponse ")
            .Append("WHERE C_RfQ_ID=?");
        if (activeOnly)
        {
            sql.Append(" AND IsActive='Y'");
        }

        if (completedOnly)
        {
            sql.Append(" AND IsComplete='Y'");
        }

        sql.Append(" ORDER BY Price");
        var statement = sql.ToString();
        try
        {
            using var pstmt = DB.PrepareStatement(statement, [C_RfQ_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRfQResponse(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, statement, e);
        }

        return [.. list];
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRfQ[");
        sb.Append(GetID()).Append(",Name=").Append(Name)
            .Append(",QuoteType=").Append(QuoteType)
            .Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Is Quote Total Amt Only.
    /// </summary>
    /// <returns>true if total amount only.</returns>
    public bool IsQuoteTotalAmtOnly()
        => string.Equals(QUOTETYPE_QuoteTotalOnly, QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is Quote Selected Lines.
    /// </summary>
    /// <returns>true if quote selected lines.</returns>
    public bool IsQuoteSelectedLines()
        => string.Equals(QUOTETYPE_QuoteSelectedLines, QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is Quote All Lines.
    /// </summary>
    /// <returns>true if quote all lines.</returns>
    public bool IsQuoteAllLines()
        => string.Equals(QUOTETYPE_QuoteAllLines, QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is "Quote Total Amt Only" Valid.
    /// </summary>
    /// <returns>null or error message.</returns>
    public string? CheckQuoteTotalAmtOnly()
    {
        if (!IsQuoteTotalAmtOnly())
        {
            return null;
        }

        //	Need to check Line Qty
        var lines = GetLines();
        foreach (var line in lines)
        {
            var qtys = line.GetQtys();
            if (qtys.Length > 1)
            {
                Log.Warning("isQuoteTotalAmtOnlyValid - #" + qtys.Length + " - " + line);
                return "@Line@ " + line.Line
                       + ": #@C_RfQLineQty@=" + qtys.Length + " - @IsQuoteTotalAmt@";
            }
        }

        return null;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	Calculate Complete Date (also used to verify)
        if (DateWorkStart is not null && DeliveryDays != 0)
        {
            DateWorkComplete = TimeUtil.AddDays(DateWorkStart, DeliveryDays);
        }
        //	Calculate Delivery Days
        else if (DateWorkStart is not null && DeliveryDays == 0 && DateWorkComplete is not null)
        {
            DeliveryDays = TimeUtil.GetDaysBetween(DateWorkStart, DateWorkComplete);
        }
        //	Calculate Start Date
        else if (DateWorkStart is null && DeliveryDays != 0 && DateWorkComplete is not null)
        {
            DateWorkStart = TimeUtil.AddDays(DateWorkComplete, DeliveryDays * -1);
        }

        return true;
    }
}
