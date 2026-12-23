using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model.Process;

/// <summary>
/// Process instance model (<c>AD_PInstance</c>).
/// Port of <c>org.compiere.model.MPInstance</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>Timestamp</c> →
/// <see cref="DateTime"/>; <c>BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item><c>MSession.get(ctx, false)</c> is not ported; the new-record constructor reads the session ID from the
/// <c>#AD_Session_ID</c> context value instead, which is the value <c>MSession.get</c> itself uses.</item>
/// <item><c>setAD_Process_ID</c> is a Java method override of the generated setter. C# cannot override a non-virtual
/// property, so the class both hides <c>AD_Process_ID</c> with <see cref="AD_Process_ID"/> (routing every set through
/// the role check) and exposes <see cref="SetAD_Process_ID"/> as the direct Java-named call. Calls through an
/// <c>X_AD_PInstance</c> reference still bypass the check.</item>
/// <item>The generator emits <c>Record_ID</c> as a getter-only property, so <see cref="SetRecord_ID"/> writes it with
/// <c>Set_ValueNoCheck</c> on this instance — the Java method does the same.</item>
/// <item><c>IllegalAccessError</c> in the role check has no .NET counterpart and becomes
/// <see cref="AdempiereException"/>; <c>IllegalArgumentException</c> becomes <see cref="ArgumentException"/>.</item>
/// <item><c>afterSave</c>: Java's <c>System.currentTimeMillis()</c> becomes <see cref="DateTime.Now"/>, and the
/// subtraction is done on <see cref="DateTime"/> values (UTC kind differences between the provider and
/// <see cref="DateTime.Now"/> are not normalised, as elsewhere in the port).</item>
/// <item><c>createParameter</c>: Java's <c>instanceof BigDecimal/Integer/Timestamp/Boolean</c> become C# type
/// patterns for <see cref="decimal"/>/<see cref="int"/>/<see cref="DateTime"/>/<see cref="bool"/>; any other value is
/// stored as text, as in Java.</item>
/// <item>Placement: the Java class lives in <c>org.compiere.model</c>; it is placed in
/// <c>Compiere.Model.Process</c> as requested. Because <c>MTable.GetClass</c> resolves the conventional
/// <c>Compiere.Model.M&lt;Table&gt;</c> name, this class is not found by table-name resolution (the code therefore
/// loads <c>AD_PInstance</c> rows generically where Java used the generated relational getters).</item>
/// </list>
/// </remarks>
public class MPInstance : X_AD_PInstance
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MPInstance));

    /// <summary>Result OK = 1.</summary>
    public const int RESULT_OK = 1;

    /// <summary>Result FALSE = 0.</summary>
    public const int RESULT_ERROR = 0;

    /// <summary>Parameters of this instance, loaded on first access.</summary>
    private MPInstancePara[]? m_parameters;

    /// <summary>Log entries of this instance.</summary>
    private readonly List<MPInstanceLog> m_log = [];

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adPInstanceId">AD_PInstance_ID, or 0 for a new instance.</param>
    /// <param name="ignored">Ignored; the Java constructor does not support a transaction here.</param>
    public MPInstance(IDictionary<string, object?> ctx, int adPInstanceId, string? ignored)
        : base(ctx, adPInstanceId, null)
    {
        // New Process.
        if (adPInstanceId == 0)
        {
            IsProcessing = "N";
            // MSession.get(getCtx(), false): the current session comes from the context.
            var adSessionId = Env.GetContextAsInt(GetCtx(), "#AD_Session_ID");
            if (adSessionId > 0)
            {
                AD_Session_ID = adSessionId;
            }
        }
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row.</param>
    /// <param name="ignored">Ignored; the Java constructor does not support a transaction here.</param>
    public MPInstance(IDictionary<string, object?> ctx, DbDataReader reader, string? ignored)
        : base(ctx, reader, null)
    {
    }

    /// <summary>Creates a process instance from a process and creates its parameters.</summary>
    /// <param name="process">The process.</param>
    /// <param name="recordId">Record ID.</param>
    /// <exception cref="ArgumentException">When the instance cannot be saved.</exception>
    public MPInstance(MProcess process, int recordId)
        : this(process.GetCtx(), 0, null)
    {
        AD_Process_ID = process.AD_Process_ID;
        SetRecord_ID(recordId);
        AD_User_ID = Env.GetAD_User_ID(process.GetCtx());
        if (!Save()) // Need to save for parameters
        {
            throw new ArgumentException("Cannot Save");
        }

        // Set parameter base info.
        foreach (var para in process.GetParameters())
        {
            var pip = new MPInstancePara(this, para.SeqNo);
            pip.ParameterName = para.ColumnName;
            pip.Info = para.Name;
            pip.SaveEx();
        }
    }

    /// <summary>Creates a new process instance for a process and record.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adProcessId">AD_Process_ID.</param>
    /// <param name="recordId">Record ID.</param>
    public MPInstance(IDictionary<string, object?> ctx, int adProcessId, int recordId)
        : this(ctx, 0, null)
    {
        AD_Process_ID = adProcessId;
        SetRecord_ID(recordId);
        AD_User_ID = Env.GetAD_User_ID(ctx);
        IsProcessing = "N";
    }

    /// <summary>
    /// AD_Process_ID, routed through the role check when set.
    /// </summary>
    /// <remarks>
    /// Hides the generated property because C# properties are not virtual; see the type remarks.
    /// </remarks>
    public new int AD_Process_ID
    {
        get => base.AD_Process_ID;
        set => SetAD_Process_ID(value);
    }

    /// <summary>Returns the parameters of this instance.</summary>
    /// <returns>The parameter array (cached).</returns>
    public MPInstancePara[] GetParameters()
    {
        if (m_parameters is not null)
        {
            return m_parameters;
        }

        const string whereClause = "AD_PInstance_ID=?";
        // @TODO: Review implications of using transaction.
        var list = new Query(GetCtx(), I_AD_PInstance_Para.Table_Name, whereClause, null)
            .SetParameters(AD_PInstance_ID)
            .List<MPInstancePara>();

        var retValue = list.ToArray();
        m_parameters = retValue;
        return retValue;
    }

    /// <summary>Returns the log entries of this instance, loading them from the database.</summary>
    /// <returns>The log entries.</returns>
    public MPInstanceLog[] GetLog()
    {
        // Load it from the database.
        m_log.Clear();
        const string sql = "SELECT * FROM AD_PInstance_Log WHERE AD_PInstance_ID=? ORDER BY AD_PInstance_Log_ID";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_PInstance_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                m_log.Add(new MPInstanceLog(rs));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return [.. m_log];
    }

    /// <summary>Adds a log entry in memory (not saved to the database).</summary>
    /// <param name="pDate">Date.</param>
    /// <param name="pId">ID.</param>
    /// <param name="pNumber">Number.</param>
    /// <param name="pMsg">Message.</param>
    public void AddLog(DateTime? pDate, int pId, decimal? pNumber, string? pMsg)
    {
        var logEntry = new MPInstanceLog(AD_PInstance_ID, m_log.Count + 1, pDate, pId, pNumber, pMsg);
        m_log.Add(logEntry);
        // Save it to DB? log.saveEx();
    }

    /// <summary>Sets AD_Process_ID, checking the role's process access first.</summary>
    /// <param name="adProcessId">AD_Process_ID.</param>
    /// <exception cref="AdempiereException">When the current role cannot run the process.</exception>
    public void SetAD_Process_ID(int adProcessId)
    {
        var roleId = Env.GetAD_Role_ID(GetCtx());
        if (roleId != 0)
        {
            var role = MRole.Get(GetCtx(), roleId);
            var access = role.GetProcessAccess(adProcessId);
            if (access is null || !access.Value)
            {
                throw new AdempiereException(
                    "Cannot access Process " + adProcessId + " with role: " + role.Name);
            }
        }

        base.AD_Process_ID = adProcessId;
    }

    /// <summary>Sets the record ID; negative values become 0.</summary>
    /// <param name="recordId">Record ID.</param>
    public void SetRecord_ID(int recordId)
    {
        if (recordId < 0)
        {
            s_log.Info("Set to 0 from " + recordId);
            recordId = 0;
        }

        Set_ValueNoCheck(COLUMNNAME_Record_ID, recordId);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MPInstance[")
            .Append(GetID())
            .Append(",OK=").Append(IsOK());
        var msg = ErrorMsg;
        if (!string.IsNullOrEmpty(msg))
        {
            sb.Append(msg);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Writes this instance and its log entries to the logger.</summary>
    public void Log()
    {
        s_log.Info(ToString());
        var pil = GetLog();
        for (var i = 0; i < pil.Length; i++)
        {
            s_log.Info(i + "=" + pil[i]);
        }
    }

    /// <summary>Whether the instance completed successfully.</summary>
    /// <returns><c>Result == RESULT_OK</c>.</returns>
    public bool IsOK() => Result == RESULT_OK;

    /// <summary>Sets the result from a boolean.</summary>
    /// <param name="ok">Whether processing succeeded.</param>
    public void SetResult(bool ok) => Result = ok ? RESULT_OK : RESULT_ERROR;

    /// <summary>Updates the process statistics when processing finished.</summary>
    /// <param name="newRecord">Whether this is a new record.</param>
    /// <param name="success">Save success so far.</param>
    /// <returns>The save success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // Update statistics.
        if (!newRecord
            && !Get_ValueAsBoolean(COLUMNNAME_IsProcessing)
            && Is_ValueChanged(COLUMNNAME_IsProcessing))
        {
            var created = Created ?? DateTime.Now;
            var ms = (long)(DateTime.Now - created).TotalMilliseconds;
            var seconds = (int)(ms / 1000);
            if (seconds < 1)
            {
                seconds = 1;
            }

            var process = new MProcess(GetCtx(), AD_Process_ID, Get_TrxName());
            process.AddStatistics(seconds);
            process.SaveEx();
        }

        return success;
    }

    /// <summary>Creates a process-instance parameter and saves it to the database.</summary>
    /// <param name="sequence">Parameter sequence number.</param>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="value">Parameter value.</param>
    /// <returns>The saved instance parameter.</returns>
    public MPInstancePara CreateParameter(int sequence, string parameterName, object? value)
    {
        var process = MProcess.Get(GetCtx(), AD_Process_ID);
        var parameter = process.GetParameter(parameterName);
        MPInstancePara instanceParameter;
        if (parameter is null && parameterName.EndsWith("_To", StringComparison.Ordinal))
        {
            var originalParameterName = parameterName.Replace("_To", "", StringComparison.Ordinal);
            MPInstancePara? optionalSavedParameter = null;
            foreach (var savedParameter in GetParameters())
            {
                if (string.Equals(savedParameter.ParameterName, originalParameterName, StringComparison.Ordinal))
                {
                    optionalSavedParameter = savedParameter;
                    break;
                }
            }

            // Instance it.
            instanceParameter = optionalSavedParameter ?? new MPInstancePara(this, sequence);
            if (value is null)
            {
                instanceParameter.SetParameter(originalParameterName, (string?)null, true);
            }
            else if (value is decimal bdValue)
            {
                instanceParameter.SetParameter(originalParameterName, bdValue, true);
            }
            else if (value is int intValue)
            {
                instanceParameter.SetParameter(originalParameterName, intValue, true);
            }
            else if (value is DateTime tsValue)
            {
                instanceParameter.SetParameter(originalParameterName, tsValue, true);
            }
            else if (value is bool boolValue)
            {
                instanceParameter.SetParameter(originalParameterName, boolValue, true);
            }
            else
            {
                instanceParameter.SetParameter(originalParameterName, value!.ToString(), true);
            }
        }
        else
        {
            instanceParameter = new MPInstancePara(this, sequence);
            if (value is null)
            {
                instanceParameter.SetParameter(parameterName, (string?)null);
            }
            else if (value is decimal bdValueTo)
            {
                instanceParameter.SetParameter(parameterName, bdValueTo);
            }
            else if (value is int intValueTo)
            {
                instanceParameter.SetParameter(parameterName, intValueTo);
            }
            else if (value is DateTime tsValueTo)
            {
                instanceParameter.SetParameter(parameterName, tsValueTo);
            }
            else if (value is bool boolValueTo)
            {
                instanceParameter.SetParameter(parameterName, boolValueTo);
            }
            else
            {
                instanceParameter.SetParameter(parameterName, value!.ToString());
            }
        }

        instanceParameter.SaveEx();
        return instanceParameter;
    }

    /// <summary>Returns the named process instances of a user, followed by the last (unnamed) run.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adProcessId">AD_Process_ID.</param>
    /// <param name="adUserId">AD_User_ID.</param>
    /// <returns>The instances; the last run is named "** LastRun **".</returns>
    public static List<MPInstance> Get(IDictionary<string, object?> ctx, int adProcessId, int adUserId)
    {
        var where = "AD_Process_ID = ? AND AD_User_ID = ? AND Name IS NOT NULL ";
        var table = MTable.Get(ctx, Table_Name)
                    ?? throw new ArgumentException("Table Not Found - " + Table_Name);
        var list = table.CreateQuery(where, null).SetOnlyActiveRecords(true)
            .SetClient_ID().SetParameters(adProcessId, adUserId).SetOrderBy("Name").List<MPInstance>();

        where = "AD_Process_ID = ? AND AD_User_ID = ? AND Name IS NULL ";
        var lastrun = table.CreateQuery(where, null).SetOnlyActiveRecords(true)
            .SetClient_ID().SetParameters(adProcessId, adUserId).SetOrderBy("Created DESC").First<MPInstance>();

        if (lastrun is not null)
        {
            lastrun.Name = "** " + Msg.GetMsg(ctx, "LastRun") + " **";
            list.Add(lastrun);
        }

        return list;
    }
}
