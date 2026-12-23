using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Web click (URL hit) that is matched to a click counter.
/// Port of <c>org.compiere.model.MClick</c>.
/// </summary>
public class MClick : X_W_Click
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MClick));

    /// <summary>Returns the unprocessed clicks of the current client.</summary>
    public static MClick[] GetUnprocessed(IDictionary<string, object?> ctx)
    {
        var list = new List<MClick>();
        const string Sql = "SELECT * FROM W_Click WHERE AD_Client_ID=? AND Processed = 'N'";

        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { Env.GetAD_Client_ID(ctx) });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MClick(ctx, reader, null));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        return [.. list];
    }

    /// <summary>Loads a click by ID.</summary>
    public MClick(IDictionary<string, object?> ctx, int wClickId, string? trxName = null)
        : base(ctx, wClickId, trxName)
    {
        if (wClickId == 0)
        {
            Set_ValueNoCheck("Processed", "N");
        }
    }

    /// <summary>Creates a click for a target URL.</summary>
    public MClick(IDictionary<string, object?> ctx, string? targetUrl, string? trxName = null)
        : this(ctx, 0, trxName)
    {
        SetTargetURL(targetUrl);
    }

    /// <summary>Creates a click from the current reader row.</summary>
    public MClick(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the target URL and clears the counter.</summary>
    public void SetTargetURL(string? targetUrl)
    {
        Set_ValueNoCheck("TargetURL", targetUrl);
        Set_ValueNoCheck("W_ClickCount_ID", 0);
    }

    /// <summary>Matches the target URL to a click counter and marks the click processed.</summary>
    public void SetW_ClickCount_ID()
    {
        // Clean up the URL.
        var url = TargetURL;
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        var exactUrl = url;
        // Remove everything before the first slash.
        if (url!.StartsWith("http://", StringComparison.Ordinal))
        {
            url = url[7..];
        }

        var dot = url.IndexOf('.', StringComparison.Ordinal);
        var slash = url.IndexOf('/', StringComparison.Ordinal);
        while (dot > slash && slash != -1)
        {
            url = url[(slash + 1)..];
            dot = url.IndexOf('.', StringComparison.Ordinal);
            slash = url.IndexOf('/', StringComparison.Ordinal);
        }

        // Remove everything after the slash.
        if (slash != -1)
        {
            url = url[..slash];
        }

        Log.Fine(exactUrl + " -> " + url);
        var clickCountId = Search(url, exactUrl);

        // Try the minimum.
        if (clickCountId == 0)
        {
            var lastDot = url.LastIndexOf('.');
            var firstDot = url.IndexOf('.', StringComparison.Ordinal);
            while (lastDot != firstDot)
            {
                url = url[(firstDot + 1)..];
                lastDot = url.LastIndexOf('.');
                firstDot = url.IndexOf('.', StringComparison.Ordinal);
            }

            Log.Fine(exactUrl + " -> " + url);
            clickCountId = Search(url, exactUrl);
        }

        // Not found.
        if (clickCountId == 0)
        {
            Log.Warning("Not found: " + url + " (" + exactUrl + ") Referrer=" + Referrer);
            return;
        }

        // OK.
        Set_ValueNoCheck("Processed", "Y");
        Set_ValueNoCheck("W_ClickCount_ID", clickCountId);
    }

    /// <summary>Searches the click counters for the URL.</summary>
    private int Search(string url, string? exactUrl)
    {
        const string Sql = "SELECT W_ClickCount_ID, TargetURL FROM W_ClickCount WHERE TargetURL LIKE ?";
        var clickCountId = 0;
        var exactClickCountId = 0;

        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { "%" + url + "%" });
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                clickCountId = reader.GetInt32(0);
                if (!reader.IsDBNull(1) && exactUrl == reader.GetString(1))
                {
                    exactClickCountId = clickCountId;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        // Set the click count.
        if (exactClickCountId != 0)
        {
            clickCountId = exactClickCountId;
        }

        return clickCountId;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("W_ClickCount_ID")) == 0)
        {
            SetW_ClickCount_ID();
        }

        return true;
    }
}
