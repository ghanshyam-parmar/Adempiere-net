using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Topic Subscriber Model.
/// Port of <c>org.compiere.model.MRfQTopicSubscriber</c> (139 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt;
/// <see cref="DbDataReader"/>; <c>PreparedStatement</c>/<c>ResultSet</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over <see cref="DbDataReader"/> (Java's
/// explicit closes are the <c>using</c> declarations); <c>java.util.logging.Level.SEVERE</c> -&gt;
/// <see cref="LogLevel.Severe"/>; <c>MProductCategory.isCategory(categoryId, productId)</c> -&gt;
/// <see cref="MProductCategory.IsCategory(int, int)"/>; Java's <c>PO.isActive()</c> -&gt; the generated
/// <c>IsActive</c> flag string compared to <c>"Y"</c>.</para>
/// <para><b>Dependencies now ported:</b> <see cref="MRfQTopicSubscriberOnly"/> is already ported in this model set, so
/// <see cref="GetRestrictions(bool)"/> returns real restriction records (Java's SQL and transaction names kept; Java
/// caches the array in <c>m_restrictions</c>, reproduced as the same field). <see cref="IsIncluded(int)"/> walks that
/// array with the same <c>continue</c> on inactive rows and the same product / product-category matches.</para>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Model.MRfQResponse</c>'s omitted parent constructor
/// <c>MRfQResponse(MRfQ, MRfQTopicSubscriber)</c> now has this class and <see cref="MRfQ"/>; it still cannot be ported
/// until <c>MRfQResponseLine</c> (the absent response-line model it creates) exists.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQTopicSubscriber : X_C_RfQ_TopicSubscriber
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQTopicSubscriber));

    /// <summary>Restrictions (Java's <c>m_restrictions</c>).</summary>
    private MRfQTopicSubscriberOnly[]? m_restrictions;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQ_TopicSubscriber_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQTopicSubscriber(IDictionary<string, object?> ctx, int C_RfQ_TopicSubscriber_ID, string? trxName)
        : base(ctx, C_RfQ_TopicSubscriber_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQTopicSubscriber(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get Restriction Records.
    /// </summary>
    /// <param name="requery">requery.</param>
    /// <returns>array of onlys.</returns>
    public MRfQTopicSubscriberOnly[] GetRestrictions(bool requery)
    {
        if (m_restrictions is not null && !requery)
        {
            return m_restrictions;
        }

        var list = new List<MRfQTopicSubscriberOnly>();
        const string Sql = "SELECT * FROM C_RfQ_TopicSubscriberOnly WHERE C_RfQ_TopicSubscriber_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [C_RfQ_TopicSubscriber_ID], Get_TrxName());
            using var reader = pstmt.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRfQTopicSubscriberOnly(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        m_restrictions = [.. list];
        return m_restrictions;
    }

    /// <summary>
    /// Is the product included?
    /// </summary>
    /// <param name="M_Product_ID">product.</param>
    /// <returns>true if no restrictions or included in "positive" only list.</returns>
    public bool IsIncluded(int M_Product_ID)
    {
        //	No restrictions
        var restrictions = GetRestrictions(false);
        if (restrictions.Length == 0)
        {
            return true;
        }

        //	Java walks its cached m_restrictions array here; the local is the same cached array returned above.
        foreach (var restriction in restrictions)
        {
            if (restriction.IsActive != "Y")
            {
                continue;
            }

            //	Product
            if (restriction.M_Product_ID == M_Product_ID)
            {
                return true;
            }

            //	Product Category
            if (MProductCategory.IsCategory(restriction.M_Product_Category_ID, M_Product_ID))
            {
                return true;
            }
        }

        //	must be on "positive" list
        return false;
    }
}
