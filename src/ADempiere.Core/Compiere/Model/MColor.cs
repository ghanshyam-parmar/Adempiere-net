using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Colour definition.
/// Port of <c>org.compiere.model.MColor</c>.
/// </summary>
/// <remarks>
/// Java overrides <c>loadSpecial</c>/<c>saveNewSpecial</c> for the custom <c>ColorType</c> column. The port carries the
/// same overrides (the hooks exist on <see cref="PO"/>), but <see cref="PO"/> does not yet call them — the wiring is a
/// documented pending item, not a stub in this class.
/// </remarks>
public class MColor : X_AD_Color
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MColor));

    /// <summary>Loads a colour by ID.</summary>
    public MColor(IDictionary<string, object?> ctx, int adColorId, string? trxName = null)
        : base(ctx, adColorId, trxName)
    {
        if (adColorId == 0)
        {
            Name = "-/-";
        }
    }

    /// <summary>Creates a colour from the current reader row.</summary>
    public MColor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString() => "MColor[ID=" + GetID() + " - " + Name + "]";

    /// <inheritdoc />
    protected override object? LoadSpecial(System.Data.Common.DbDataReader reader, int index)
    {
        Log.Config(p_info?.GetColumnName(index) ?? "");
        if (index == GetColumnIndex("ColorType"))
        {
            return reader.GetString(index + 1);
        }

        return null;
    }

    /// <inheritdoc />
    protected override string SaveNewSpecial(object? value, int index)
    {
        var colName = p_info?.GetColumnName(index) ?? "";
        var colValue = value?.GetType().ToString();
        Log.Fine(colName + "=" + colValue);

        if (value is null)
        {
            return "NULL";
        }

        return value.ToString() ?? "NULL";
    }
}
