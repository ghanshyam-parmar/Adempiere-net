using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Dunning (collections) configuration.
/// Port of <c>org.compiere.model.MDunning</c>.
/// </summary>
public class MDunning : X_C_Dunning
{
    /// <summary>Loads a dunning configuration by ID.</summary>
    public MDunning(IDictionary<string, object?> ctx, int cDunningId, string? trxName = null)
        : base(ctx, cDunningId, trxName)
    {
    }

    /// <summary>Creates a dunning configuration from the current reader row.</summary>
    public MDunning(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => "MDunning[" + GetID() + "-" + Name + "]";
}
