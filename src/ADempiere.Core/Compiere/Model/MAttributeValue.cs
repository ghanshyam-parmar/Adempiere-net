using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Attribute value (allowed value of a list attribute).
/// Port of <c>org.compiere.model.MAttributeValue</c>.
/// </summary>
public class MAttributeValue : X_M_AttributeValue
{
    /// <summary>Loads an attribute value by ID.</summary>
    public MAttributeValue(IDictionary<string, object?> ctx, int mAttributeValueId, string? trxName = null)
        : base(ctx, mAttributeValueId, trxName)
    {
    }

    /// <summary>Creates an attribute value from the current reader row.</summary>
    public MAttributeValue(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => Name ?? "";
}
