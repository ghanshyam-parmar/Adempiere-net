using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Distribution list.
/// Port of <c>org.compiere.model.MDistributionList</c>.
/// </summary>
public class MDistributionList : X_M_DistributionList
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDistributionList));

    /// <summary>Loads a distribution list by ID.</summary>
    public MDistributionList(IDictionary<string, object?> ctx, int mDistributionListId, string? trxName = null)
        : base(ctx, mDistributionListId, trxName)
    {
    }

    /// <summary>Creates a distribution list from the current reader row.</summary>
    public MDistributionList(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The lines of the list; also refreshes the stored ratio total.</summary>
    public MDistributionListLine[] GetLines()
    {
        var list = new List<MDistributionListLine>();
        var ratioTotal = 0m;

        const string Sql = "SELECT * FROM M_DistributionListLine WHERE M_DistributionList_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("M_DistributionList_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var line = new MDistributionListLine(GetCtx(), reader, Get_TrxName());
                list.Add(line);
                var ratio = line.GetRatio();
                if (ratio is not null)
                {
                    ratioTotal += ratio.Value;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "getLines", ex);
        }

        // Update ratio total.
        if (ratioTotal != (RatioTotal ?? 0m))
        {
            Log.Info("getLines - Set RatioTotal from " + RatioTotal + " to " + ratioTotal);
            RatioTotal = ratioTotal;
            Save();
        }

        return [.. list];
    }
}
