using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Search definition.
/// Port of <c>org.compiere.model.MSearchDefinition</c>.
/// </summary>
public class MSearchDefinition : X_AD_SearchDefinition
{
    /// <summary>Search type: table.</summary>
    public const string SEARCHTYPE_TABLE = "T";

    /// <summary>Search type: query.</summary>
    public const string SEARCHTYPE_QUERY = "Q";

    /// <summary>Data type: string.</summary>
    public const string DATATYPE_STRING = "S";

    /// <summary>Data type: integer.</summary>
    public const string DATATYPE_INTEGER = "I";

    /// <summary>Loads a search definition by ID.</summary>
    public MSearchDefinition(IDictionary<string, object?> ctx, int adSearchDefinitionId, string? trxName = null)
        : base(ctx, adSearchDefinitionId, trxName)
    {
    }

    /// <summary>Creates a search definition from the current reader row.</summary>
    public MSearchDefinition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The active search definitions for a transaction code (or the default ones).</summary>
    public static List<MSearchDefinition> GetForCode(string? transactionCode)
    {
        var list = new List<MSearchDefinition>();
        var sql = "SELECT AD_SearchDefinition_ID FROM AD_SearchDefinition WHERE IsActive = 'Y' ";

        object?[] parameters;
        if (transactionCode is not null)
        {
            sql += "AND UPPER(TransactionCode) = ?";
            parameters = [transactionCode.ToUpperInvariant()];
        }
        else
        {
            sql += "AND IsDefault = 'Y'";
            parameters = [];
        }

        using var statement = DB.PrepareStatement(sql, parameters);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var msd = new MSearchDefinition(Env.GetCtx(), reader.GetInt32(0), null);
            if (msd.IsActive == "Y")
            {
                list.Add(msd);
            }
        }

        return list;
    }

    /// <summary>Whether the transaction code exists.</summary>
    public static bool IsValidTransactionCode(string? transactionCode)
    {
        if (transactionCode is null)
        {
            return false;
        }

        const string Sql = "SELECT AD_SearchDefinition_ID FROM AD_SearchDefinition "
                           + "WHERE UPPER(TransactionCode) = ? AND IsActive = 'Y'";
        using var statement = DB.PrepareStatement(Sql, new object?[] { transactionCode.ToUpperInvariant() });
        using var reader = statement.ExecuteReader();
        return reader.Read();
    }
}
