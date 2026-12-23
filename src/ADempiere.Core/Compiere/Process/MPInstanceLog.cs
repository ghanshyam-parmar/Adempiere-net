using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// A process-instance log line, persisted to <c>AD_PInstance_Log</c>.
/// Port of <c>org.compiere.process.MPInstanceLog</c>.
/// </summary>
public class MPInstanceLog
{
    private int m_AD_PInstance_ID;
    private int m_Log_ID;
    private DateTime? m_P_Date;
    private int m_P_ID;
    private decimal? m_P_Number;
    private string? m_P_Msg;

    /// <summary>Creates a log line.</summary>
    public MPInstanceLog(int adPInstanceId, int logId, DateTime? pDate, int pId, decimal? pNumber, string? pMsg)
    {
        SetAD_PInstance_ID(adPInstanceId);
        SetLog_ID(logId);
        SetP_Date(pDate);
        SetP_ID(pId);
        SetP_Number(pNumber);
        SetP_Msg(pMsg);
    }

    /// <summary>Creates a log line from the current reader row.</summary>
    public MPInstanceLog(System.Data.Common.DbDataReader reader)
    {
        SetAD_PInstance_ID(reader.GetInt32(reader.GetOrdinal("AD_PInstance_ID")));
        SetLog_ID(reader.GetInt32(reader.GetOrdinal("Log_ID")));
        SetP_Date(reader.IsDBNull(reader.GetOrdinal("P_Date"))
            ? null
            : reader.GetDateTime(reader.GetOrdinal("P_Date")));
        SetP_ID(reader.GetInt32(reader.GetOrdinal("P_ID")));
        SetP_Number(reader.IsDBNull(reader.GetOrdinal("P_Number"))
            ? null
            : reader.GetDecimal(reader.GetOrdinal("P_Number")));
        SetP_Msg(reader.IsDBNull(reader.GetOrdinal("P_Msg"))
            ? null
            : reader.GetString(reader.GetOrdinal("P_Msg")));
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("PPInstance_Log[");
        sb.Append(m_Log_ID);
        if (m_P_Date is not null)
        {
            sb.Append(",Date=").Append(m_P_Date);
        }

        if (m_P_ID != 0)
        {
            sb.Append(",ID=").Append(m_P_ID);
        }

        if (m_P_Number is not null)
        {
            sb.Append(",Number=").Append(m_P_Number);
        }

        if (m_P_Msg is not null)
        {
            sb.Append(',').Append(m_P_Msg);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Inserts the line into <c>AD_PInstance_Log</c>.</summary>
    public bool Save()
    {
        var sql = new System.Text.StringBuilder("INSERT INTO AD_PInstance_Log "
                                               + "(AD_PInstance_ID, AD_PInstance_Log_ID, P_Date, P_ID, P_Number, P_Msg)"
                                               + " VALUES (");
        sql.Append(m_AD_PInstance_ID).Append(',')
            .Append(m_Log_ID).Append(',');

        if (m_P_Date is null)
        {
            sql.Append("NULL,");
        }
        else
        {
            sql.Append(DB.To_Date(m_P_Date.Value, false)).Append(',');
        }

        if (m_P_ID == 0)
        {
            sql.Append("NULL,");
        }
        else
        {
            sql.Append(m_P_ID).Append(',');
        }

        if (m_P_Number is null)
        {
            sql.Append("NULL,");
        }
        else
        {
            sql.Append(m_P_Number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(',');
        }

        if (m_P_Msg is null)
        {
            sql.Append("NULL)");
        }
        else
        {
            sql.Append(DB.To_String(m_P_Msg, 2000)).Append(')');
        }

        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, null); // Outside of trx
        return no == 1;
    }

    /// <summary>The process instance.</summary>
    public int GetAD_PInstance_ID() => m_AD_PInstance_ID;

    /// <summary>Sets the process instance.</summary>
    public void SetAD_PInstance_ID(int adPInstanceId) => m_AD_PInstance_ID = adPInstanceId;

    /// <summary>The log line number.</summary>
    public int GetLog_ID() => m_Log_ID;

    /// <summary>Sets the log line number.</summary>
    public void SetLog_ID(int logId) => m_Log_ID = logId;

    /// <summary>The log timestamp.</summary>
    public DateTime? GetP_Date() => m_P_Date;

    /// <summary>Sets the log timestamp.</summary>
    public void SetP_Date(DateTime? pDate) => m_P_Date = pDate;

    /// <summary>The referenced record ID.</summary>
    public int GetP_ID() => m_P_ID;

    /// <summary>Sets the referenced record ID.</summary>
    public void SetP_ID(int pId) => m_P_ID = pId;

    /// <summary>The numeric value.</summary>
    public decimal? GetP_Number() => m_P_Number;

    /// <summary>Sets the numeric value.</summary>
    public void SetP_Number(decimal? pNumber) => m_P_Number = pNumber;

    /// <summary>The message.</summary>
    public string? GetP_Msg() => m_P_Msg;

    /// <summary>Sets the message.</summary>
    public void SetP_Msg(string? pMsg) => m_P_Msg = pMsg;
}
