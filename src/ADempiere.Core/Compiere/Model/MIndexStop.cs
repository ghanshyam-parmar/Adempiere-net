using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Index stop word.
/// Port of <c>org.compiere.model.MIndexStop</c>.
/// </summary>
public class MIndexStop : X_K_IndexStop
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MIndexStop));

    /// <summary>Loads a stop word by ID.</summary>
    public MIndexStop(IDictionary<string, object?> ctx, int kIndexStopId, string? trxName = null)
        : base(ctx, kIndexStopId, trxName)
    {
    }

    /// <summary>Creates a stop word from the current reader row.</summary>
    public MIndexStop(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the keyword, standardised; <c>"?"</c> when it cannot be standardised.</summary>
    public void SetKeyword(string? keyword)
    {
        var kw = MIndex.StandardizeKeyword(keyword) ?? "?";
        Set_ValueNoCheck("Keyword", kw);
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord || Is_ValueChanged("Keyword"))
        {
            SetKeyword(Keyword);
        }

        if (Keyword == "?")
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "Keyword"));
            return false;
        }

        return true;
    }
}
