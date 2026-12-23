using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Report view.
/// Port of <c>org.compiere.model.MReportView</c>.
/// </summary>
public class MReportView : X_AD_ReportView
{
    private static readonly CCache<int, MReportView> cache = new(Table_Name, 40, 5); // 5 minutes

    /// <summary>Loads a report view by ID.</summary>
    public MReportView(IDictionary<string, object?> ctx, int adReportViewId, string? trxName = null)
        : base(ctx, adReportViewId, trxName)
    {
    }

    /// <summary>Creates a report view from the current reader row.</summary>
    public MReportView(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached report view, or <see langword="null"/>.</summary>
    public static MReportView? Get(IDictionary<string, object?> ctx, int reportViewId)
    {
        if (reportViewId <= 0)
        {
            return null;
        }

        var cached = cache.Get(reportViewId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MReportView(ctx, reportViewId, null);
        if (retValue.GetID() != 0)
        {
            cache.Put(reportViewId, retValue);
        }

        return retValue;
    }
}
