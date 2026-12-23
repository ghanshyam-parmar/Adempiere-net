using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// User preference entry.
/// Port of <c>org.compiere.model.MPreference</c>.
/// </summary>
public class MPreference : X_AD_Preference
{
    /// <summary>The "null" marker value.</summary>
    public const string NULL = "null";

    /// <summary>Loads a preference by ID.</summary>
    public MPreference(IDictionary<string, object?> ctx, int adPreferenceId, string? trxName = null)
        : base(ctx, adPreferenceId, trxName)
    {
    }

    /// <summary>Creates a preference from the current reader row.</summary>
    public MPreference(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a preference for an attribute and value.</summary>
    public MPreference(IDictionary<string, object?> ctx, string? attribute, string? value, string? trxName = null)
        : this(ctx, 0, trxName)
    {
        Attribute = attribute;
        Value = value;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        var value = Value;
        value ??= "";
        if (value == "-1")
        {
            Value = "";
        }

        return true;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MPreference[" + GetID() + "-" + Attribute + "-" + Value + "]";
}
