using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Web counter count.
/// Port of <c>org.compiere.model.MCounterCount</c>.
/// </summary>
public class MCounterCount : X_W_CounterCount
{
    /// <summary>Loads a counter by ID.</summary>
    public MCounterCount(IDictionary<string, object?> ctx, int wCounterCountId, string? trxName = null)
        : base(ctx, wCounterCountId, trxName)
    {
        if (wCounterCountId == 0)
        {
            // Counter is read-only in the generated class; set it directly like Java's setCounter(0).
            Set_ValueNoCheck("Counter", 0);
        }
    }

    /// <summary>Creates a counter from the current reader row.</summary>
    public MCounterCount(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
