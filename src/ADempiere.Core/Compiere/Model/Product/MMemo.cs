using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Product;

/// <summary>
/// Memo/alert attached to any record.
/// Port of <c>org.compiere.model.MMemo</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java builds the alert history with Swing HTML elements (<c>p</c>, <c>b</c>, <c>hr</c>); the port
/// emits the equivalent HTML markup as text.
/// </remarks>
public class MMemo : X_AD_Memo
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MMemo));
    private static SimpleDateFormat? m_format;

    /// <summary>Loads a memo by ID.</summary>
    public MMemo(IDictionary<string, object?> ctx, int adMemoId, string? trxName = null)
        : base(ctx, adMemoId, trxName)
    {
    }

    /// <summary>Creates a memo from the current reader row.</summary>
    public MMemo(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a memo for a record.</summary>
    public MMemo(IDictionary<string, object?> ctx, int adUserId, int adTableId, int recordId, string? comment,
        string? trxName)
        : this(ctx, 0, trxName)
    {
        SetRecord(adTableId, recordId);
        Comments = comment;
    }

    /// <summary>Sets the referenced table and record.</summary>
    public void SetRecord(int adTableId, int recordId)
    {
        Set_ValueNoCheck("AD_Table_ID", adTableId);
        Set_ValueNoCheck("Record_ID", recordId);
    }

    /// <inheritdoc />
    public override string ToString() => "MMemo[" + GetID() + "]";

    /// <summary>The alert history of a record as HTML, or <see langword="null"/>.</summary>
    public static string? GetAlerts(IDictionary<string, object?> ctx, string? tableName, int recordId)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var list = new List<MMemo>();

        var table = MTable.Get(ctx, tableName);
        if (table is null)
        {
            return null;
        }

        //
        const string Sql = "SELECT * FROM AD_Memo "
                           + "WHERE AD_Client_ID=? AND AD_Table_ID=? AND Record_ID=? " +
                           " AND IsAlert = 'Y' AND IsActive = 'Y' ORDER BY Created DESC";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [adClientId, table.Get_ValueAsInt(table.GetColumnIndex("AD_Table_ID")), recordId]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MMemo(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }

        if (list.Count == 0)
        {
            return null;
        }

        var history = new System.Text.StringBuilder();
        var first = true;
        foreach (var memo in list)
        {
            if (first)
            {
                first = false;
            }
            else
            {
                history.Append("<hr>");
            }

            // User and date.
            history.Append("<b>");
            var user = MUser.Get(ctx, memo.Get_ValueAsInt(memo.GetColumnIndex("CreatedBy")));
            history.Append(user?.Name);
            history.Append(" \t");
            m_format ??= DisplayType.GetDateFormat(DisplayType.DateTime);
            history.Append(m_format.Format(memo.Get_ValueAsDateTime(memo.GetColumnIndex("Created")) ?? DateTime.MinValue));
            history.Append("</b>");
            // Comments.
            history.Append("<p>");
            var data = memo.Comments;
            data = Compiere.Util.Util.MaskHtml(data, true);
            history.Append(data);
            history.Append("</p>");
        }

        return history.ToString();
    }
}
