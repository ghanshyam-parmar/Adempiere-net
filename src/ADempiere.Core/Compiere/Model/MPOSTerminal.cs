using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// POS terminal.
/// Port of <c>org.compiere.model.MPOSTerminal</c>.
/// </summary>
public class MPOSTerminal : X_U_POSTerminal
{
    private static readonly CCache<int, MPOSTerminal> s_cache = new(Table_Name, 10, 60);

    /// <summary>Loads a terminal by ID.</summary>
    public MPOSTerminal(IDictionary<string, object?> ctx, int uPosTerminalId, string? trxName = null)
        : base(ctx, uPosTerminalId, trxName)
    {
    }

    /// <summary>Creates a terminal from the current reader row.</summary>
    public MPOSTerminal(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached terminal (unlocking it when its lock expired), or <see langword="null"/>.</summary>
    public static MPOSTerminal? Get(IDictionary<string, object?> ctx, int uPosTerminalId)
    {
        var cached = s_cache.Get(uPosTerminalId);
        if (cached is null)
        {
            cached = new MPOSTerminal(ctx, uPosTerminalId, null);
            if (cached.GetID() <= 0)
            {
                return null;
            }

            s_cache.Put(uPosTerminalId, cached);
        }

        CheckLock(cached);
        return cached;
    }

    /// <inheritdoc />
    protected override void LoadComplete(bool success)
    {
        if (success)
        {
            CheckLock(this);
        }
    }

    /// <summary>Unlocks the terminal when its unlock time or lock duration has passed.</summary>
    public static void CheckLock(MPOSTerminal terminal)
    {
        if (terminal.Locked == "Y")
        {
            var currentTime = DateTime.Now;
            var unlockingTime = terminal.Get_ValueAsDateTime(terminal.GetColumnIndex("UnlockingTime"));
            if (unlockingTime is not null && currentTime > unlockingTime)
            {
                terminal.Locked = "N";
            }

            var lastLockTime = terminal.LastLockTime;
            if (lastLockTime is not null && terminal.LockTime > 0)
            {
                var timeToUnlock = lastLockTime.Value.AddMinutes(terminal.LockTime);
                if (currentTime > timeToUnlock)
                {
                    terminal.Locked = "N";
                }
            }

            terminal.SaveEx();
        }
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Is_ValueChanged("Locked") && Locked == "Y")
        {
            LastLockTime = DateTime.Now;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        success = base.AfterSave(newRecord, success);

        if (success)
        {
            s_cache.Remove(GetID());
        }

        return success;
    }
}
