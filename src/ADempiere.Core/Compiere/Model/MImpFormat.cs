using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Import format.
/// Port of <c>org.compiere.model.MImpFormat</c>.
/// </summary>
public class MImpFormat : X_AD_ImpFormat
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MImpFormat));

    /// <summary>Loads an import format by ID.</summary>
    public MImpFormat(IDictionary<string, object?> ctx, int adImpFormatId, string? trxName = null)
        : base(ctx, adImpFormatId, trxName)
    {
    }

    /// <summary>Creates an import format from the current reader row.</summary>
    public MImpFormat(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The format rows, ordered by sequence.</summary>
    public MImpFormatRow[] GetRows()
    {
        var list = new List<MImpFormatRow>();
        const string Sql = "SELECT * FROM AD_ImpFormat_Row "
                           + "WHERE AD_ImpFormat_ID=? "
                           + "ORDER BY SeqNo";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("AD_ImpFormat_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MImpFormatRow(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "getRows", ex);
        }

        return [.. list];
    }
}
