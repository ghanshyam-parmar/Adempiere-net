using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// A background processor (scheduler entry).
/// Port of <c>org.compiere.model.AdempiereProcessor</c>.
/// </summary>
public interface AdempiereProcessor
{
    /// <summary>The client id.</summary>
    int GetAD_Client_ID();

    /// <summary>The name.</summary>
    string? GetName();

    /// <summary>The description.</summary>
    string? GetDescription();

    /// <summary>The context.</summary>
    IDictionary<string, object?> GetCtx();

    /// <summary>The frequency type.</summary>
    string? GetFrequencyType();

    /// <summary>The frequency.</summary>
    int GetFrequency();

    /// <summary>The server id.</summary>
    string? GetServerID();

    /// <summary>The next run, optionally re-read from the database.</summary>
    DateTime? GetDateNextRun(bool requery);

    /// <summary>Sets the next run.</summary>
    void SetDateNextRun(DateTime? dateNextRun);

    /// <summary>The last run.</summary>
    DateTime? GetDateLastRun();

    /// <summary>Sets the last run.</summary>
    void SetDateLastRun(DateTime? dateLastRun);

    /// <summary>Saves the processor.</summary>
    bool Save();

    /// <summary>Saves the processor, throwing on failure.</summary>
    void SaveEx();

    /// <summary>Sets the transaction name.</summary>
    void Set_TrxName(string? trxName);

    /// <summary>The processor logs.</summary>
    AdempiereProcessorLog[]? GetLogs();
}
