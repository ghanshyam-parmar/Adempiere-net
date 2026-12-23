using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Topic Model.
/// Port of <c>org.compiere.model.MRfQTopic</c> (106 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>PreparedStatement</c>/<c>ResultSet</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over <see cref="DbDataReader"/> (Java's
/// explicit closes are the <c>using</c> declarations); <c>java.util.logging.Level.SEVERE</c> -&gt;
/// <see cref="LogLevel.Severe"/>.</para>
/// <para><b>Dependencies now ported:</b> <see cref="MRfQTopicSubscriber"/> exists in this model set, so
/// <see cref="GetSubscribers"/> returns real subscriber records (Java's SQL, active filter and ordering kept; Java logs
/// with the literal <c>"getSubscribers"</c> tag, kept here).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQTopic : X_C_RfQ_Topic
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQTopic));

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQ_Topic_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQTopic(IDictionary<string, object?> ctx, int C_RfQ_Topic_ID, string? trxName)
        : base(ctx, C_RfQ_Topic_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQTopic(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get Current Topic Subscribers.
    /// </summary>
    /// <returns>array subscribers.</returns>
    public MRfQTopicSubscriber[] GetSubscribers()
    {
        var list = new List<MRfQTopicSubscriber>();
        const string Sql = "SELECT * FROM C_RfQ_TopicSubscriber "
                           + "WHERE C_RfQ_Topic_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_RfQ_Topic_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRfQTopicSubscriber(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "getSubscribers", e);
        }

        return [.. list];
    }
}
