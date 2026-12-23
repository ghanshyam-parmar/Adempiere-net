using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Export format line.
/// Port of <c>org.compiere.model.MEXPFormatLine</c>.
/// </summary>
public class MEXPFormatLine : X_EXP_FormatLine
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MEXPFormatLine));

    /// <summary>Loads a format line by ID.</summary>
    public MEXPFormatLine(IDictionary<string, object?> ctx, int expFormatLineId, string? trxName = null)
        : base(ctx, expFormatLineId, trxName)
    {
    }

    /// <summary>Creates a format line from the current reader row.</summary>
    public MEXPFormatLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
        => "X_EXP_FormatLine[ID=" + GetID() + "; Value=" + Value + "; Type=" + Type + "]";

    /// <summary>Returns the format line with a value inside a format, or <see langword="null"/>.</summary>
    public static MEXPFormatLine? GetFormatLineByValue(IDictionary<string, object?> ctx, string? value, int expFormatId,
        string? trxName)
    {
        var sql = "SELECT * "
                  + " FROM " + Table_Name
                  + " WHERE " + X_EXP_Format.COLUMNNAME_Value + "=?"
                  + " AND " + X_EXP_Format.COLUMNNAME_EXP_Format_ID + " = ?";

        try
        {
            using var statement = DB.PrepareStatement(sql, new object?[] { value, expFormatId }, trxName);
            using var reader = statement.ExecuteReader();
            return reader.Read() ? new MEXPFormatLine(ctx, reader, trxName) : null;
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            throw;
        }
    }
}
