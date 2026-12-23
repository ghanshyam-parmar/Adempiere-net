using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// News Item Model.
/// Port of <c>org.compiere.model.MNewsItem</c> (140 Java lines); Java package <c>org.compiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>serialVersionUID</c> is omitted;
/// <c>get_ID()</c>/<c>get_Table_ID()</c>/<c>getAD_Client_ID()</c> → <see cref="PO.GetID"/>/
/// <see cref="PO.Get_Table_ID"/>/<see cref="PO.GetAD_Client_ID"/>; <c>getUpdated()</c> → the generated <c>Updated</c>
/// column; <c>MIndex.cleanUp</c>/<c>MIndex.reIndex</c> → <see cref="MIndex.CleanUp"/>/<see cref="MIndex.ReIndex"/>.
/// The Java-only method name <c>get_rss2ItemCode</c> is kept (the sibling ported <see cref="MNewsChannel"/> keeps the
/// matching <c>get_rss2ChannelCode</c>).</para>
/// <para><b>Null-forgiving</b>: <c>MIndex.ReIndex</c> declares its <c>string[]</c> parameter non-nullable while Java
/// passes the possibly-null generated text columns straight through; the four column reads keep that behaviour with the
/// null-forgiving operator, as the ported <c>AbstractExportFormat</c> documents at the same kind of boundary. The
/// <c>if (this != null)</c> guard is Java's own always-true check and is kept verbatim.</para>
/// </remarks>
public class MNewsItem : X_CM_NewsItem
{
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="cmNewsItemId">CM_NewsItem_ID.</param>
    /// <param name="trxName">transaction.</param>
    public MNewsItem(IDictionary<string, object?> ctx, int cmNewsItemId, string? trxName)
        : base(ctx, cmNewsItemId, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="reader">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MNewsItem(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Get News Channel.
    /// </summary>
    /// <returns>NewsChannel, or <see langword="null"/>.</returns>
    public MNewsChannel? GetNewsChannel()
    {
        int[]? thisNewsChannel = MNewsChannel.GetAllIDs("CM_NewsChannel",
            "CM_NewsChannel_ID=" + CM_NewsChannel_ID, Get_TrxName());
        if (thisNewsChannel is not null)
        {
            if (thisNewsChannel.Length == 1)
            {
                return new MNewsChannel(GetCtx(), thisNewsChannel[0], Get_TrxName());
            }
        }
        return null;
    }

    /// <summary>
    /// Get rss2 Item Code.
    /// </summary>
    /// <param name="xmlCode">xml.</param>
    /// <param name="thisChannel">channel.</param>
    /// <returns>rss item code.</returns>
    public StringBuilder Get_rss2ItemCode(StringBuilder xmlCode, MNewsChannel thisChannel)
    {
        if (this is not null)	//	never null ??
        {
            xmlCode.Append("<item>");
            xmlCode.Append("<CM_NewsItem_ID>" + GetID() + "</CM_NewsItem_ID>");
            xmlCode.Append("  <title><![CDATA["
                + Title + "]]></title>");
            xmlCode.Append("  <description><![CDATA["
                + Description
                + "]]></description>");
            xmlCode.Append("  <content><![CDATA["
                + ContentHTML
                + "]]></content>");
            xmlCode.Append("  <link>"
                + thisChannel.Link
                + "?CM_NewsItem_ID=" + GetID() + "</link>");
            xmlCode.Append("  <author><![CDATA["
                + Author + "]]></author>");
            xmlCode.Append("  <pubDate>"
                + PubDate + "</pubDate>");
            xmlCode.Append("</item>");
        }
        return xmlCode;
    }

    /// <summary>
    /// After Save. Insert - create / update index.
    /// </summary>
    /// <param name="newRecord">insert.</param>
    /// <param name="success">save success.</param>
    /// <returns>true if saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }
        if (!newRecord)
        {
            MIndex.CleanUp(Get_TrxName(), GetAD_Client_ID(), Get_Table_ID(), GetID());
        }
        ReIndex(newRecord);
        return success;
    }

    /// <summary>
    /// ReIndex.
    /// </summary>
    /// <param name="newRecord">new record.</param>
    public void ReIndex(bool newRecord)
    {
        var cmWebProjectId = 0;
        if (GetNewsChannel() is not null)
        {
            cmWebProjectId = GetNewsChannel()!.CM_WebProject_ID;
        }
        string[] toBeIndexed = new string[4];
        toBeIndexed[0] = Author!;
        toBeIndexed[1] = Description!;
        toBeIndexed[2] = Title!;
        toBeIndexed[3] = ContentHTML!;
        MIndex.ReIndex(newRecord, toBeIndexed, GetCtx(),
            GetAD_Client_ID(), Get_Table_ID(), GetID(), cmWebProjectId, Updated);
    }
}
