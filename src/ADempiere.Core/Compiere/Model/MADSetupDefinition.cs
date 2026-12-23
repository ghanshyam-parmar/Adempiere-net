using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Setup definition entry.
/// Port of <c>org.compiere.model.MADSetupDefinition</c>.
/// </summary>
public class MADSetupDefinition : X_AD_SetupDefinition
{
    /// <summary>Loads a setup definition by ID.</summary>
    public MADSetupDefinition(IDictionary<string, object?> ctx, int setupDefinitionId, string? trxName = null)
        : base(ctx, setupDefinitionId, trxName)
    {
    }

    /// <summary>Creates a setup definition from the current reader row.</summary>
    public MADSetupDefinition(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
        => "MADSetupDefinition [getAD_SetupDefinition_ID()=" + GetID()
           + ", getClassname()=" + Get_ValueAsString(GetColumnIndex("Classname"))
           + ", getName()=" + Name + "]";
}
