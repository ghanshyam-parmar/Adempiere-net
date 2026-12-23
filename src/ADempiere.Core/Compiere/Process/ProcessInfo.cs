using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process/execution descriptor: what to run, on which record, with which parameters, selections and logs.
/// Port of <c>org.compiere.process.ProcessInfo</c>.
/// </summary>
/// <remarks>
/// Java's <c>LinkedHashMap</c> selections map to dictionaries; insertion order is not semantically required by the
/// call sites (keys are read by id).
/// </remarks>
public class ProcessInfo
{
    /// <summary>Interface type: not set.</summary>
    public const string INTERFACE_TYPE_NOT_SET = "not set";

    /// <summary>Interface type: ZK web UI.</summary>
    public const string INTERFACE_TYPE_ZK = "zk";

    /// <summary>Interface type: Swing desktop UI.</summary>
    public const string INTERFACE_TYPE_SWING = "swing";

    private string? title;
    private int processId;
    private int tableId;
    private int recordId;
    private int tableSelectionId;
    private string? aliasTableSelection;
    private int? userId;
    private int? clientId;
    private string? className;

    // -- Optional --
    private int instanceId;
    private string? summary = "";
    private bool hadError;
    private object? serializableObject;
    private object? transientObject;
    private int estimatedSeconds = 5;
    private bool batch;
    private bool timeout;

    private List<ProcessInfoLog>? logs;
    private Dictionary<string, ProcessInfoParameter>? parameters;
    private Dictionary<int, Dictionary<string, object?>>? selection;
    private List<int>? keySelection;
    private string? transactionName;
    private bool printPreview;
    private bool reportingProcess;
    private FileInfo? pdfReportFile;
    private FileInfo? reportAsFile;
    private string? reportType;
    private string? drillSource;
    private bool managedTransaction = true;
    private bool isSelection;
    private Exception? throwable;
    private string? resultTableName;
    private string? interfaceType;
    private int? orgId = -1;
    private int windowNo;
    private string whereClause = "";

    /// <summary>Creates a process info for a record.</summary>
    public ProcessInfo(string? title, int processId, int tableId, int recordId)
    {
        SetTitle(title);
        SetAD_Process_ID(processId);
        SetTable_ID(tableId);
        SetRecord_ID(recordId);
        printPreview = Ini.IsPropertyBool(Ini.P_PRINTPREVIEW);
    }

    /// <summary>Creates a process info for a record, controlling the transaction.</summary>
    public ProcessInfo(string? title, int processId, int tableId, int recordId, bool managedTransaction)
        : this(title, processId, tableId, recordId)
    {
        this.managedTransaction = managedTransaction;
    }

    /// <summary>Creates a process info without a record.</summary>
    public ProcessInfo(string? title, int processId)
        : this(title, processId, 0, 0)
    {
    }

    /// <summary>Creates a process info without a record, controlling the transaction.</summary>
    public ProcessInfo(string? title, int processId, bool managedTransaction)
        : this(title, processId)
    {
        this.managedTransaction = managedTransaction;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("ProcessInfo[");
        sb.Append(title).Append(",Process_ID=").Append(processId);
        if (instanceId != 0)
        {
            sb.Append(",AD_PInstance_ID=").Append(instanceId);
        }

        if (recordId != 0)
        {
            sb.Append(",Record_ID=").Append(recordId);
        }

        if (className is not null)
        {
            sb.Append(",ClassName=").Append(className);
        }

        sb.Append(",Error=").Append(IsError());
        if (transientObject is not null)
        {
            sb.Append(",Transient=").Append(transientObject);
        }

        if (serializableObject is not null)
        {
            sb.Append(",Serializable=").Append(serializableObject);
        }

        sb.Append(",Summary=").Append(GetSummary())
            .Append(",Log=").Append(logs?.Count ?? 0);
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Sets the selection flag.</summary>
    public void SetIsSelection(bool selection) => isSelection = selection;

    /// <summary>Whether this process has a selection.</summary>
    public bool IsSelection() => isSelection;

    /// <summary>Sets the summary.</summary>
    public void SetSummary(string? summary) => this.summary = summary;

    /// <summary>The summary (ampersands cleaned for display).</summary>
    public string? GetSummary() => Compiere.Util.Util.CleanAmp(summary);

    /// <summary>Sets the summary and the error flag.</summary>
    public void SetSummary(string? translatedSummary, bool error)
    {
        SetSummary(translatedSummary);
        SetError(error);
    }

    /// <summary>Appends to the summary.</summary>
    public void AddSummary(string? additionalSummary) => summary += additionalSummary;

    /// <summary>Sets the error flag.</summary>
    public void SetError(bool error) => hadError = error;

    /// <summary>Whether the process failed.</summary>
    public bool IsError() => hadError;

    /// <summary>Sets the batch flag.</summary>
    public void SetIsBatch(bool value) => batch = value;

    /// <summary>Whether this runs in batch.</summary>
    public bool IsBatch() => batch;

    /// <summary>Sets the timeout flag.</summary>
    public void SetIsTimeout(bool value) => timeout = value;

    /// <summary>Whether the process timed out.</summary>
    public bool IsTimeout() => timeout;

    /// <summary>The log rendered as text or an HTML table.</summary>
    public string GetLogInfo(bool html)
    {
        if (logs is null)
        {
            return "";
        }

        var sb = new System.Text.StringBuilder();
        var dateFormat = DisplayType.GetDateFormat(DisplayType.DateTime);
        if (html)
        {
            sb.Append("<table width=\"100%\" border=\"1\" cellspacing=\"0\" cellpadding=\"2\">");
        }

        for (var i = 0; i < logs.Count; i++)
        {
            if (html)
            {
                sb.Append("<tr>");
            }
            else if (i > 0)
            {
                sb.Append('\n');
            }

            var log = logs[i];
            if (log.GetP_Date() is not null)
            {
                sb.Append(html ? "<td>" : "")
                    .Append(dateFormat.Format(log.GetP_Date()!.Value))
                    .Append(html ? "</td>" : " \t");
            }

            if (log.GetP_Number() is not null)
            {
                sb.Append(html ? "<td>" : "")
                    .Append(log.GetP_Number())
                    .Append(html ? "</td>" : " \t");
            }

            if (log.GetP_Msg() is not null)
            {
                sb.Append(html ? "<td>" : "")
                    .Append(Msg.ParseTranslation(Env.GetCtx(), log.GetP_Msg()))
                    .Append(html ? "</td>" : "");
            }

            if (html)
            {
                sb.Append("</tr>");
            }
        }

        if (html)
        {
            sb.Append("</table>");
        }

        return sb.ToString();
    }

    /// <summary>The log rendered as text.</summary>
    public string GetLogInfo() => GetLogInfo(false);

    /// <summary>The process instance id.</summary>
    public int GetAD_PInstance_ID() => instanceId;

    /// <summary>Sets the process instance id.</summary>
    public void SetAD_PInstance_ID(int value) => instanceId = value;

    /// <summary>The process id.</summary>
    public int GetAD_Process_ID() => processId;

    /// <summary>Sets the process id.</summary>
    public void SetAD_Process_ID(int value) => processId = value;

    /// <summary>The process class name.</summary>
    public string? GetClassName() => className;

    /// <summary>Sets the process class name (empty becomes <see langword="null"/>).</summary>
    public void SetClassName(string? value)
    {
        className = value;
        if (className is not null && className.Length == 0)
        {
            className = null;
        }
    }

    /// <summary>The transient result object.</summary>
    public object? GetTransientObject() => transientObject;

    /// <summary>Sets the transient result object.</summary>
    public void SetTransientObject(object? value) => transientObject = value;

    /// <summary>The serializable result object.</summary>
    public object? GetSerializableObject() => serializableObject;

    /// <summary>Sets the serializable result object.</summary>
    public void SetSerializableObject(object? value) => serializableObject = value;

    /// <summary>The estimated duration in seconds.</summary>
    public int GetEstSeconds() => estimatedSeconds;

    /// <summary>Sets the estimated duration in seconds.</summary>
    public void SetEstSeconds(int value) => estimatedSeconds = value;

    /// <summary>The table id.</summary>
    public int GetTable_ID() => tableId;

    /// <summary>Sets the table id.</summary>
    public void SetTable_ID(int value) => tableId = value;

    /// <summary>Sets the alias of the table selection.</summary>
    public void SetAliasForTableSelection(string? value) => aliasTableSelection = value;

    /// <summary>The alias of the table selection.</summary>
    public string? GetAliasForTableSelection() => aliasTableSelection;

    /// <summary>The upper-case alias prefix used in selection SQL.</summary>
    public string? GetPrefixAliasForTableSelection() => aliasTableSelection?.ToUpperInvariant() + "_";

    /// <summary>Sets the table selection id.</summary>
    public void SetTableSelectionId(int value) => tableSelectionId = value;

    /// <summary>The table selection id.</summary>
    public int GetTableSelectionId() => tableSelectionId;

    /// <summary>The record id.</summary>
    public int GetRecord_ID() => recordId;

    /// <summary>Sets the record id.</summary>
    public void SetRecord_ID(int value) => recordId = value;

    /// <summary>The title.</summary>
    public string? GetTitle() => title;

    /// <summary>Sets the title.</summary>
    public void SetTitle(string? value) => title = value;

    /// <summary>Sets the client id.</summary>
    public void SetAD_Client_ID(int value) => clientId = value;

    /// <summary>The client id; throws when unset.</summary>
    public int GetAD_Client_ID()
        => clientId ?? throw new AdempiereException("@AD_Client_ID@ @NotFound@");


    /// <summary>The client id without the not-found exception (Java''s nullable <c>getAD_Client_ID()</c>).</summary>
    public int? GetAD_Client_IDOrNull() => clientId;
    /// <summary>Sets the user id.</summary>
    public void SetAD_User_ID(int value) => userId = value;

    /// <summary>The user id; throws when unset.</summary>
    public int GetAD_User_ID()
        => userId ?? throw new AdempiereException("@AD_User_ID@ @NotFound@");


    /// <summary>The user id without the not-found exception (Java''s nullable <c>getAD_User_ID()</c>).</summary>
    public int? GetAD_User_IDOrNull() => userId;
    /// <summary>The parameters as an array, or <see langword="null"/>.</summary>
    public ProcessInfoParameter[]? GetParameter()
        => parameters?.Values.ToArray();

    /// <summary>Sets the parameters (null clears them; unnamed parameters are skipped).</summary>
    public void SetParameter(ProcessInfoParameter[]? values)
    {
        if (values is null)
        {
            parameters = null;
            return;
        }

        parameters = [];
        foreach (var parameter in values)
        {
            if (parameter.GetParameterName() is null)
            {
                continue;
            }

            parameters[parameter.GetParameterName()!] = parameter;
        }
    }

    /// <summary>Sets the selection keys and persists them.</summary>
    public void SetSelectionKeys(List<int>? keys)
    {
        keySelection = keys;
        SetIsSelection(keys is not null && keys.Count > 0);
        SaveSelection();
    }

    /// <summary>The selection keys.</summary>
    public List<int>? GetSelectionKeys() => keySelection;

    /// <summary>Sets the selection values and derives/persists the keys.</summary>
    public void SetSelectionValues(Dictionary<int, Dictionary<string, object?>>? values)
    {
        selection = values;
        SetIsSelection((values is not null && values.Count > 0)
                       || (GetSelectionKeys() is not null && GetSelectionKeys()!.Count > 0));

        // Fill key.
        if (values is not null)
        {
            var keys = new List<int>();
            foreach (var recordId2 in values.Keys)
            {
                keys.Add(recordId2);
            }

            // Set selections.
            if (GetSelectionKeys() is null || GetSelectionKeys()!.Count == 0)
            {
                SetSelectionKeys(keys);
            }
        }

        // Save it for DB.
        SaveSelectionValues();
    }

    private void SaveSelection()
    {
        if (IsSelection() && GetAD_PInstance_ID() > 0 && GetSelectionKeys() is not null)
        {
            DB.CreateT_Selection(GetAD_PInstance_ID(), GetSelectionKeys(), GetTransactionName());
        }
    }

    private void SaveSelectionValues()
    {
        if (IsSelection() && GetAD_PInstance_ID() > 0 && GetSelectionKeys() is not null
            && GetSelectionValues() is not null)
        {
            DB.CreateT_Selection_Browse(GetAD_PInstance_ID(), GetSelectionValues(), GetTransactionName());
        }
    }

    /// <summary>The POs of the selected records.</summary>
    public List<PO> GetInstancesForSelection(string? trxName)
        => PO.GetInstances(GetTableSelectionId(), GetSelectionKeys(), trxName);

    /// <summary>The PO of the current record; throws when the table or record is missing.</summary>
    public PO? GetInstance(string? trxName)
    {
        if (tableId <= 0)
        {
            throw new AdempiereException("@AD_Table_ID@  @NotFound@");
        }

        if (GetRecord_ID() <= 0)
        {
            throw new AdempiereException("@NoRecordID@");
        }

        var table = MTable.Get(Env.GetCtx(), tableId);
        return table?.GetPO(GetRecord_ID(), trxName);
    }

    /// <summary>The selection values.</summary>
    public Dictionary<int, Dictionary<string, object?>>? GetSelectionValues() => selection;

    /// <summary>Adds a log entry with an explicit number.</summary>
    public void AddLog(int logId, int pId, DateTime? pDate, decimal? pNumber, string? pMsg)
        => AddLog(new ProcessInfoLog(logId, pId, pDate, pNumber, pMsg));

    /// <summary>Adds a log entry.</summary>
    public void AddLog(int pId, DateTime? pDate, decimal? pNumber, string? pMsg)
        => AddLog(new ProcessInfoLog(pId, pDate, pNumber, pMsg));

    /// <summary>Adds a log entry.</summary>
    public void AddLog(ProcessInfoLog? logEntry)
    {
        if (logEntry is null)
        {
            return;
        }

        logs ??= [];
        logs.Add(logEntry);
    }

    /// <summary>The log entries, or <see langword="null"/>.</summary>
    public ProcessInfoLog[]? GetLogs() => logs?.ToArray();

    /// <summary>The record ids of the log entries, or <see langword="null"/>.</summary>
    public int[]? GetIDs()
    {
        if (logs is null)
        {
            return null;
        }

        var ids = new int[logs.Count];
        for (var i = 0; i < logs.Count; i++)
        {
            ids[i] = logs[i].GetP_ID();
        }

        return ids;
    }

    /// <summary>The mutable log list.</summary>
    public List<ProcessInfoLog>? GetLogList() => logs;

    /// <summary>Sets the log list.</summary>
    public void SetLogList(List<ProcessInfoLog>? value) => logs = value;

    /// <summary>The transaction name.</summary>
    public string? GetTransactionName() => transactionName;

    /// <summary>Sets the transaction name.</summary>
    public void SetTransactionName(string? trxName) => transactionName = trxName;

    /// <summary>Sets the print-preview flag.</summary>
    public void SetPrintPreview(bool value) => printPreview = value;

    /// <summary>Whether print preview is requested.</summary>
    public bool IsPrintPreview() => printPreview;

    /// <summary>Whether this is a reporting process.</summary>
    public bool IsReportingProcess() => reportingProcess;

    /// <summary>Sets the reporting-process flag.</summary>
    public void SetReportingProcess(bool value) => reportingProcess = value;

    /// <summary>Sets the PDF report file.</summary>
    public void SetPDFReport(FileInfo? pdfFile) => pdfReportFile = pdfFile;

    /// <summary>The PDF report file.</summary>
    public FileInfo? GetPDFReport() => pdfReportFile;

    /// <summary>Sets the report-as-file (PDFs also become the PDF report).</summary>
    public void SetReportAsFile(FileInfo? file)
    {
        reportAsFile = file;
        if (file is not null && file.Name.LastIndexOf(".pdf", StringComparison.Ordinal) > 0)
        {
            pdfReportFile = file;
        }
    }

    /// <summary>The report-as-file.</summary>
    public FileInfo? GetReportAsFile() => reportAsFile;

    /// <summary>Adds a parameter when the value is set and non-empty.</summary>
    public void AddParameter(string name, object? value, string? info)
    {
        if (value is null)
        {
            return;
        }

        if (value is string s && Compiere.Util.Util.IsEmpty(s))
        {
            return;
        }

        parameters ??= [];
        parameters[name] = new ProcessInfoParameter(name, value, null, info, null);
    }

    /// <summary>The organization id (context default when unset).</summary>
    public int GetAD_Org_ID()
        => orgId == -1 ? Env.GetAD_Org_ID(Env.GetCtx()) : orgId ?? -1;

    /// <summary>Sets the organization id.</summary>
    public void SetAD_Org_ID(int value) => orgId = value;

    /// <summary>The exception raised by the process.</summary>
    public Exception? GetThrowable() => throwable;

    /// <summary>Sets the exception raised by the process.</summary>
    public void SetThrowable(Exception? value) => throwable = value;

    /// <summary>The window number.</summary>
    public int GetWindowNo() => windowNo;

    /// <summary>Sets the window number.</summary>
    public void SetWindowNo(int value) => windowNo = value;

    /// <summary>The where clause.</summary>
    public string GetWhereClause() => whereClause;

    /// <summary>Sets the where clause.</summary>
    public void SetWhereClause(string? value) => whereClause = value ?? "";

    /// <summary>Sets whether the process manages its transaction.</summary>
    public void SetManagedTransaction(bool value) => managedTransaction = value;

    /// <summary>Whether the process manages its transaction.</summary>
    public bool IsManagedTransaction() => managedTransaction;

    /// <summary>The parameter descriptor with the given name, or <see langword="null"/>.</summary>
    public ProcessInfoParameter? GetInfoParameter(string parameterName)
        => parameters?.GetValueOrDefault(parameterName);

    /// <summary>The parameter value with the given name.</summary>
    public object? GetParameter(string parameterName) => GetInfoParameter(parameterName)?.GetParameter();

    /// <summary>The parameter value as a decimal.</summary>
    public decimal? GetParameterAsBigDecimal(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterAsBigDecimal();

    /// <summary>The parameter value as a boolean.</summary>
    public bool GetParameterAsBoolean(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterAsBoolean() ?? false;

    /// <summary>The parameter value as an integer.</summary>
    public int GetParameterAsInt(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterAsInt() ?? 0;

    /// <summary>The parameter value as a string.</summary>
    public string? GetParameterAsString(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterAsString();

    /// <summary>The parameter value as a timestamp.</summary>
    public DateTime? GetParameterAsTimestamp(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterAsTimestamp();

    /// <summary>The "to" parameter value.</summary>
    public object? GetParameterTo(string parameterName) => GetInfoParameter(parameterName)?.GetParameter_To();

    /// <summary>The "to" parameter value as a decimal.</summary>
    public decimal? GetParameterToAsBigDecimal(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterToAsBigDecimal();

    /// <summary>The "to" parameter value as a boolean.</summary>
    public bool GetParameterToAsBoolean(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameter_ToAsBoolean() ?? false;

    /// <summary>The "to" parameter value as an integer.</summary>
    public int GetParameterToAsInt(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameter_ToAsInt() ?? 0;

    /// <summary>The "to" parameter value as a string.</summary>
    public string? GetParameterToAsString(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterToAsString();

    /// <summary>The "to" parameter value as a timestamp.</summary>
    public DateTime? GetParameterToAsTimestamp(string parameterName)
        => GetInfoParameter(parameterName)?.GetParameterToAsTimestamp();

    /// <summary>A selection value by record id and column.</summary>
    public object? GetSelection(int key, string columnName)
        => selection?.GetValueOrDefault(key)?.GetValueOrDefault(columnName);

    /// <summary>A selection value as a decimal.</summary>
    public decimal? GetSelectionAsBigDecimal(int key, string columnName)
        => GetSelection(key, columnName) as decimal?;

    /// <summary>A selection value as a boolean.</summary>
    public bool GetSelectionAsBoolean(int key, string columnName)
        => GetSelection(key, columnName) switch
        {
            bool b => b,
            string s => s == "Y",
            _ => false
        };

    /// <summary>A selection value as an integer.</summary>
    public int GetSelectionAsInt(int key, string columnName)
        => GetSelection(key, columnName) is IConvertible c
            ? Convert.ToInt32(c, System.Globalization.CultureInfo.InvariantCulture)
            : 0;

    /// <summary>A selection value as a string.</summary>
    public string? GetSelectionAsString(int key, string columnName) => GetSelection(key, columnName) as string;

    /// <summary>A selection value as a timestamp.</summary>
    public DateTime? GetSelectionAsTimestamp(int key, string columnName)
        => GetSelection(key, columnName) as DateTime?;

    /// <summary>The table name of the process table.</summary>
    public string? GetTableName() => MTable.GetTableName(Env.GetCtx(), GetTable_ID());

    /// <summary>The table name of the selection table.</summary>
    public string? GetTableNameSelection() => MTable.GetTableName(Env.GetCtx(), GetTableSelectionId());

    /// <summary>Sets the report type.</summary>
    public void SetReportType(string? type) => reportType = type;

    /// <summary>The report type.</summary>
    public string? GetReportType() => reportType;

    /// <summary>The drill source.</summary>
    public string? GetDrillSource() => drillSource;

    /// <summary>Sets the drill source.</summary>
    public void SetDrillSource(string? value) => drillSource = value;

    /// <summary>Requests opening a result table.</summary>
    public void OpenResult(string? tableName) => resultTableName = tableName;

    /// <summary>The result table name.</summary>
    public string? GetResultTableName() => resultTableName;

    /// <summary>Whether a result table is requested.</summary>
    public bool IsOpenResult() => !Compiere.Util.Util.IsEmpty(GetResultTableName());

    /// <summary>The UI interface type (defaults to "not set").</summary>
    public string GetInterfaceType()
    {
        if (string.IsNullOrEmpty(interfaceType))
        {
            interfaceType = INTERFACE_TYPE_NOT_SET;
        }

        return interfaceType;
    }

    /// <summary>Sets the UI interface type (must be a known type).</summary>
    public void SetInterfaceType(string uiType)
    {
        if (uiType == INTERFACE_TYPE_NOT_SET || uiType == INTERFACE_TYPE_ZK || uiType == INTERFACE_TYPE_SWING)
        {
            interfaceType = uiType;
        }
        else
        {
            throw new ArgumentException("Unknown interface type " + uiType);
        }
    }
}
