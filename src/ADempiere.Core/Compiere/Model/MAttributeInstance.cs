using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Attribute instance value (value of an attribute for a set instance).
/// Port of <c>org.compiere.model.MAttributeInstance</c>.
/// </summary>
/// <remarks>
/// Java overrides the generated <c>setValueNumber</c>; in C# the generated property is not virtual, so
/// <see cref="SetValueNumber"/> is the entry point that keeps <c>Value</c> in sync (same behaviour as the override).
/// </remarks>
public class MAttributeInstance : X_M_AttributeInstance
{
    /// <summary>Creates an empty attribute instance (multi-key table).</summary>
    public MAttributeInstance(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates an attribute instance from the current reader row.</summary>
    public MAttributeInstance(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an instance with a text value.</summary>
    public MAttributeInstance(IDictionary<string, object?> ctx, int mAttributeId, int mAttributeSetInstanceId,
        string? value, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("M_Attribute_ID", mAttributeId);
        Set_ValueNoCheck("M_AttributeSetInstance_ID", mAttributeSetInstanceId);
        Value = value;
    }

    /// <summary>Creates an instance with a numeric value.</summary>
    public MAttributeInstance(IDictionary<string, object?> ctx, int mAttributeId, int mAttributeSetInstanceId,
        decimal? bdValue, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("M_Attribute_ID", mAttributeId);
        Set_ValueNoCheck("M_AttributeSetInstance_ID", mAttributeSetInstanceId);
        SetValueNumber(bdValue);
    }

    /// <summary>Creates an instance with an attribute value reference and a text value.</summary>
    public MAttributeInstance(IDictionary<string, object?> ctx, int mAttributeId, int mAttributeSetInstanceId,
        int mAttributeValueId, string? value, string? trxName = null)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("M_Attribute_ID", mAttributeId);
        Set_ValueNoCheck("M_AttributeSetInstance_ID", mAttributeSetInstanceId);
        Set_ValueNoCheck("M_AttributeValue_ID", mAttributeValueId);
        Value = value;
    }

    /// <summary>Sets the numeric value and derives the display <c>Value</c>.</summary>
    public void SetValueNumber(decimal? valueNumber)
    {
        Set_ValueNoCheck("ValueNumber", valueNumber);

        if (valueNumber is null)
        {
            Value = null;
            return;
        }

        if (valueNumber.Value == 0m)
        {
            Value = "0";
            return;
        }

        // Display the number without trailing decimal zeros.
        var chars = valueNumber.Value.ToString(System.Globalization.CultureInfo.InvariantCulture).ToCharArray();
        var display = new System.Text.StringBuilder();
        var add = false;
        for (var i = chars.Length - 1; i >= 0; i--)
        {
            var c = chars[i];
            if (add)
            {
                display.Insert(0, c);
            }
            else if (c == '0')
            {
                continue;
            }
            else if (c == '.') // Decimal point
            {
                add = true;
            }
            else
            {
                display.Insert(0, c);
                add = true;
            }
        }

        Value = display.ToString();
    }

    /// <inheritdoc />
    public override string ToString() => Value ?? "";

    /// <summary>Sets the attribute value reference.</summary>
    public void SetM_AttributeValue_ID(int value) => Set_ValueNoCheck("M_AttributeValue_ID", value);
}
