using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// News Channel Model.
/// Line-for-line port of <c>org.compiere.model.MNewsChannel</c> (175 Java lines).
/// </summary>
/// <remarks>
/// <para>Type substitutions (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.sql.PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with
/// <see cref="SqlStatement.ExecuteReader"/>; <c>java.util.ArrayList</c> → <see cref="List{T}"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>;
/// <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>; the inherited Java <c>log</c> field → the private
/// <see cref="Log"/> logger (no instance logger on <see cref="PO"/>).</para>
/// <para>Absent class — <c>MNewsItem</c>: the news-item model is not ported, so <see cref="GetNewsItems"/> returns the
/// generated <see cref="X_CM_NewsItem"/> rows from the same table, with the same channel parameter, active filter,
/// optional where clause and <c>pubDate DESC</c> ordering as Java. <c>MNewsItem.get_rss2ItemCode(StringBuffer,
/// MNewsChannel)</c> is absent with it, so <see cref="get_rss2ChannelCode"/> appends the identical item markup through
/// the private <see cref="AppendRss2ItemCode"/> helper (same tags, <c>CDATA</c> sections, id and channel link as Java).
/// The Java generated getters used by both methods map to the generated properties (<c>Title</c>, <c>Description</c>,
/// <c>ContentHTML</c>, <c>Author</c>, <c>PubDate</c>, <c>Link</c>, <c>AD_Language</c>, <c>Created</c>).</para>
/// <para>Date rendering: Java concatenates <c>java.sql.Timestamp</c> objects (<c>getCreated()</c>/<c>getPubDate()</c>),
/// whose <c>toString</c> is a fixed <c>yyyy-mm-dd hh:mm:ss.fffffffff</c> form; the port concatenates the nullable
/// <see cref="DateTime"/>? values, whose <c>ToString</c> is culture-sensitive. That is the standard timestamp
/// substitution in this port (the RSS text is only produced for display/export).</para>
/// <para><c>MIndex.reIndex</c> is ported as <see cref="MIndex.ReIndex"/> with the same argument order; both indexed
/// texts come from the generated properties. <c>afterSave</c> maps to the <see cref="PO.AfterSave"/> override.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MNewsChannel : X_CM_NewsChannel
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MNewsChannel));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_NewsChannel_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MNewsChannel(IDictionary<string, object?> ctx, int CM_NewsChannel_ID, string? trxName)
        : base(ctx, CM_NewsChannel_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MNewsChannel(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get News Items.</summary>
    /// <param name="where">where clause.</param>
    /// <returns>array of news items.</returns>
    public X_CM_NewsItem[] GetNewsItems(string? where)
    {
        var list = new List<X_CM_NewsItem>();
        var sql = "SELECT * FROM CM_NewsItem WHERE CM_NewsChannel_ID=? AND IsActive='Y'";
        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            sql += " AND " + where;
        }

        sql += " ORDER BY pubDate DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetID()], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_CM_NewsItem(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        return [.. list];
    }

    /// <summary>Get rss2 Channel Code.</summary>
    /// <param name="xmlCode">xml.</param>
    /// <param name="showFutureItems">future.</param>
    /// <returns>channel code.</returns>
    public StringBuilder get_rss2ChannelCode(StringBuilder xmlCode, bool showFutureItems)
    {
        if (this != null) //	never null ??
        {
            xmlCode.Append("<channel>");
            xmlCode.Append("  <title><![CDATA[" + Name
                                             + "]]></title>");
            xmlCode.Append("  <link>" + Link
                                       + "</link>");
            xmlCode.Append("  <description><![CDATA["
                           + Description + "]]></description>");
            xmlCode.Append("  <language>"
                           + AD_Language + "</language>");
            xmlCode.Append("  <copyright>" + "" + "</copyright>");
            xmlCode.Append("  <pubDate>"
                           + Created + "</pubDate>");
            xmlCode.Append("  <image>");
            xmlCode.Append("    <url>" + "" + "</url>");
            xmlCode.Append("    <title><![CDATA[" + "" + "]]></title>");
            xmlCode.Append("    <link>" + "" + "</link>");
            xmlCode.Append("  </image>");

            var whereClause = "";
            if (!showFutureItems)
            {
                whereClause = "sysdate>pubdate";
            }

            var theseItems = GetNewsItems(whereClause);

            for (var i = 0; i < theseItems.Length; i++)
            {
                xmlCode = AppendRss2ItemCode(xmlCode, theseItems[i], this);
            }

            xmlCode.Append("</channel>");
        }

        return xmlCode;
    }

    /// <summary>
    /// Appends the rss2 item markup (Java <c>MNewsItem.get_rss2ItemCode</c>, inlined because the class is absent).
    /// </summary>
    /// <param name="xmlCode">xml.</param>
    /// <param name="item">news item row.</param>
    /// <param name="thisChannel">channel.</param>
    /// <returns>the builder.</returns>
    private static StringBuilder AppendRss2ItemCode(StringBuilder xmlCode, X_CM_NewsItem item,
        MNewsChannel thisChannel)
    {
        xmlCode.Append("<item>");
        xmlCode.Append("<CM_NewsItem_ID>" + item.GetID() + "</CM_NewsItem_ID>");
        xmlCode.Append("  <title><![CDATA["
                       + item.Title + "]]></title>");
        xmlCode.Append("  <description><![CDATA["
                       + item.Description
                       + "]]></description>");
        xmlCode.Append("  <content><![CDATA["
                       + item.ContentHTML
                       + "]]></content>");
        xmlCode.Append("  <link>"
                       + thisChannel.Link
                       + "?CM_NewsItem_ID=" + item.GetID() + "</link>");
        xmlCode.Append("  <author><![CDATA["
                       + item.Author + "]]></author>");
        xmlCode.Append("  <pubDate>"
                       + item.PubDate + "</pubDate>");
        xmlCode.Append("</item>");
        return xmlCode;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        ReIndex(newRecord);
        return success;
    }

    /// <summary>Re-indexes the channel texts.</summary>
    /// <param name="newRecord">new record.</param>
    public void ReIndex(bool newRecord)
    {
        var toBeIndexed = new string[2];
        toBeIndexed[0] = Name!;
        toBeIndexed[1] = Description!;
        MIndex.ReIndex(newRecord, toBeIndexed, GetCtx(), AD_Client_ID, Get_Table_ID(), GetID(), CM_WebProject_ID,
            Updated);
    }
}
