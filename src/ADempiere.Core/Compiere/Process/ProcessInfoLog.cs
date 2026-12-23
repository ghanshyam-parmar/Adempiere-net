namespace Compiere.Process;

/// <summary>
/// A process log entry (id/date/number/message), numbered by a static counter.
/// Port of <c>org.compiere.process.ProcessInfoLog</c>.
/// </summary>
public class ProcessInfoLog
{
    private static int s_Log_ID;

    private int m_Log_ID;
    private int m_P_ID;
    private DateTime? m_P_Date;
    private decimal? m_P_Number;
    private string? m_P_Msg;

    /// <summary>Creates a log entry with the next sequence number.</summary>
    public ProcessInfoLog(int pId, DateTime? pDate, decimal? pNumber, string? pMsg)
        : this(++s_Log_ID, pId, pDate, pNumber, pMsg)
    {
    }

    /// <summary>Creates a log entry with an explicit number.</summary>
    public ProcessInfoLog(int logId, int pId, DateTime? pDate, decimal? pNumber, string? pMsg)
    {
        SetLog_ID(logId);
        SetP_ID(pId);
        SetP_Date(pDate);
        SetP_Number(pNumber);
        SetP_Msg(pMsg);
    }

    /// <summary>The log entry number.</summary>
    public int GetLog_ID() => m_Log_ID;

    /// <summary>Sets the log entry number.</summary>
    public void SetLog_ID(int logId) => m_Log_ID = logId;

    /// <summary>The referenced record id.</summary>
    public int GetP_ID() => m_P_ID;

    /// <summary>Sets the referenced record id.</summary>
    public void SetP_ID(int pId) => m_P_ID = pId;

    /// <summary>The log timestamp.</summary>
    public DateTime? GetP_Date() => m_P_Date;

    /// <summary>Sets the log timestamp.</summary>
    public void SetP_Date(DateTime? pDate) => m_P_Date = pDate;

    /// <summary>The numeric value.</summary>
    public decimal? GetP_Number() => m_P_Number;

    /// <summary>Sets the numeric value.</summary>
    public void SetP_Number(decimal? pNumber) => m_P_Number = pNumber;

    /// <summary>The message.</summary>
    public string? GetP_Msg() => m_P_Msg;

    /// <summary>Sets the message.</summary>
    public void SetP_Msg(string? pMsg) => m_P_Msg = pMsg;
}
