using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Click Count (header).
/// Line-for-line port of <c>org.compiere.model.MClickCount</c> (189 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>java.text.SimpleDateFormat</c> →
/// <see cref="SimpleDateFormat"/>; <c>java.text.DecimalFormat</c> → <see cref="DecimalFormat"/>;
/// <c>java.util.ArrayList</c> → <see cref="List{T}"/>; <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>; <c>DB.prepareStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?,
/// string?, int)"/>; JDBC <c>getTimestamp</c>/<c>getInt</c> → <see cref="JdbcRead"/> (the same null semantics).</para>
/// <para>Absent dependency — <c>MAdvertisement</c>: the advertisement model is not ported, so the Java parent
/// constructor <c>MClickCount(MAdvertisement ad)</c> (name, <c>TargetURL="#"</c>, business partner) is omitted.
/// Documented gap: the advertisement's three values can be written through this class's generated properties
/// (<c>Name</c>, <c>TargetURL</c>, <c>C_BPartner_ID</c>) by a caller that reads them from the generated
/// <c>X_W_Advertisement</c> row.</para>
/// <para>Database notes: the Java <c>try</c>/<c>catch</c>/<c>finally</c> pair that closes the statement becomes
/// <c>using</c> declarations; the redundant second close block is therefore not reproduced. The Java
/// <c>m_dateFormat.format(rs.getTimestamp(1))</c> maps to <see cref="JdbcRead.GetTimestamp"/> with a
/// <see cref="DateTime"/> fallback (<c>Created</c> is a mandatory column, so Java would never see a null there);
/// the port passes <c>default</c> instead of throwing. <c>m_intFormat.format(rs.getInt(2))</c> maps to
/// <see cref="DecimalFormat.Format(decimal)"/>.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the inherited <c>log</c> field
/// (replaced by the private <see cref="Log"/> logger). <c>getMClicks()</c> stays the Java stub
/// (<c>@todo Clicks</c>) and always returns an empty array, as in Java.</para>
/// </remarks>
public class MClickCount : X_W_ClickCount
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MClickCount));

    /// <summary>Date formatter.</summary>
    private readonly SimpleDateFormat m_dateFormat = DisplayType.GetDateFormat(DisplayType.Date);

    /// <summary>Integer formatter.</summary>
    private readonly DecimalFormat m_intFormat = DisplayType.GetNumberFormat(DisplayType.Integer);

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="W_ClickCount_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MClickCount(IDictionary<string, object?> ctx, int W_ClickCount_ID, string? trxName)
        : base(ctx, W_ClickCount_ID, trxName)
    {
        if (W_ClickCount_ID == 0)
        {
            //	setName (null);
            //	setTargetURL (null);
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MClickCount(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get Clicks.</summary>
    /// <returns>clicks.</returns>
    public MClick[] GetMClicks()
    {
        var list = new List<MClick>();
        /** @todo Clicks */
        //
        return list.ToArray();
    }

    /// <summary>Get Count for date format.</summary>
    /// <param name="DateFormat">valid TRUNC date format.</param>
    /// <returns>count.</returns>
    protected ValueNamePair[] GetCount(string DateFormat)
    {
        var list = new List<ValueNamePair>();
        var sql = "SELECT TRUNC(Created, '" + DateFormat + "'), Count(*) "
                  + "FROM W_Click "
                  + "WHERE W_ClickCount_ID=? "
                  + "GROUP BY TRUNC(Created, '" + DateFormat + "')";
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { W_ClickCount_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var created = JdbcRead.GetTimestamp(rs, 0) ?? default(DateTime);
                var value = m_dateFormat.Format(created);
                var name = m_intFormat.Format(JdbcRead.GetInt(rs, 1));
                var pp = new ValueNamePair(value, name);
                list.Add(pp);
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        //
        return list.ToArray();
    }

    /// <summary>Get Monthly Count.</summary>
    /// <returns>quarterly count.</returns>
    public ValueNamePair[] GetCountQuarter() => GetCount("Q");

    /// <summary>Get Monthly Count.</summary>
    /// <returns>monthly count.</returns>
    public ValueNamePair[] GetCountMonth() => GetCount("MM");

    /// <summary>Get Weekly Count.</summary>
    /// <returns>weekly count.</returns>
    public ValueNamePair[] GetCountWeek() => GetCount("DY");

    /// <summary>Get Daily Count.</summary>
    /// <returns>daily count.</returns>
    public ValueNamePair[] GetCountDay() => GetCount("J");
}
