using Adempiere.Exceptions;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Services.Dsl;

/// <summary>
/// Fluent DSL that defines and executes a process (builder pattern / fluent interface).
/// Port of <c>org.eevolution.services.dsl.ProcessBuilder</c> (Java package <c>org.eevolution.services.dsl</c>,
/// 554 lines) — the namespace therefore is <see cref="Adempiere.Eevolution.Services.Dsl"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>What is preserved.</b> All builder/execution logic is ported one-to-one: the three ways to define the process
/// (by Java class, by search key, by <c>AD_Process_ID</c>), the process-instance and process-info generation
/// (including the selection/batch/print-preview/system-role/report-type handling and
/// <c>ProcessInfoUtil.setParameterFromDB</c>), parameter creation with automatic and explicit sequences (including the
/// <c>"_To"</c> range parameter), record/window/client/user/selection setters, transaction management
/// (<c>execute()</c> in a new transaction, <c>execute(trxName)</c> in the given one, <c>withoutTransactionClose()</c>)
/// and the error translation contract of <c>execute</c>.
/// </para>
/// <para>
/// <b>Java → C# substitutions.</b>
/// </para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (<c>IDictionary&lt;string, object?&gt;</c>).</description></item>
/// <item><description><c>java.lang.Class&lt;?&gt;</c> → <see cref="Type"/>; the process lookup is the ported
/// <see cref="MProcess.GetUsingJavaClass(Type?)"/> (Java's <c>getCanonicalName()</c> is <see cref="Type.FullName"/> in
/// the port).</description></item>
/// <item><description><c>java.util.LinkedHashMap&lt;Integer, LinkedHashMap&lt;String, Object&gt;&gt;</c> selection →
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="int"/> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?, which is exactly what the ported
/// <see cref="ProcessInfo.SetSelectionValues(Dictionary{int, Dictionary{string, object?}}?)"/> takes.</description></item>
/// <item><description><c>java.lang.Runnable</c> → <see cref="Action"/>; Java's anonymous
/// <c>TrxRunnable</c> in <c>execute(String)</c> → the port's <see cref="Action{T}"/> overload of
/// <see cref="Trx.Run(string?, Action{string})"/> (the ported
/// <see cref="TrxRunnable"/> interface is implemented by the same helper).</description></item>
/// <item><description><c>Boolean isManagedTransaction</c>/<c>Boolean isExecuteUsingSystemRole</c> → <see cref="bool"/>:
/// Java only ever auto-unboxed them (they are initialised and reassigned to non-null values), so the nullable wrapper
/// carries no semantics; <c>ProcessInfo(…, managedTransaction)</c> takes a <see cref="bool"/> in the port.</description></item>
/// <item><description><c>Integer</c> fields/parameters that Java auto-unboxed → <see cref="int"/> fields and
/// <c>int?</c> parameters, converted with <c>?? 0</c>. Java would throw a <c>NullPointerException</c> when an
/// unboxed argument was <see langword="null"/>; the port treats <see langword="null"/> as <c>0</c> (documented at the
/// affected members).</description></item>
/// <item><description><c>MInvoice.Table_ID</c> in Java's <c>main</c> is only the test harness; see the omitted-member
/// note below.</description></item>
/// </list>
/// <para>
/// <b>Reflective controller factory (documented gap).</b> Java's private <c>processCtl(className, …)</c> loads
/// <c>org.compiere.process.ServerProcessCtl</c> (window number 0) or <c>org.compiere.apps.ProcessCtl</c> (the Swing
/// client controller) with <c>Class.forName</c> + <c>getDeclaredConstructor(...).newInstance(...)</c>. Only the server
/// controller is ported; the Swing client controller (<c>org.compiere.apps.ProcessCtl</c>) does not exist in this
/// codebase. Both Java branches therefore construct the ported <see cref="ServerProcessCtl"/>, which drives the same
/// <see cref="ProcessInfo"/> and honours the <c>ASyncProcess</c> parent (UI lock/unlock) — the Java branch structure is
/// kept so the gap is visible at the exact place where Java chose the implementation. The reflective factory method
/// itself is omitted because there is no second class to choose from.
/// </para>
/// <para>
/// <b>Omitted member.</b> Java's <c>public static void main(String[] args)</c> is a test harness: it references
/// <c>org.eevolution.process.BankTransfer</c> (an unported e-Evolution process) and the Java class literal form
/// <c>BankTransfer.class</c>, which has no meaning as a C# library entry point. The fluent API it exercises is fully
/// ported; there is no equivalent <c>Main</c> in a class library.
/// </para>
/// </remarks>
public class ProcessBuilder
{
    /// <summary>Self reference used by Java's lambdas to call <c>run</c> (Java's <c>thisBuilder</c>).</summary>
    private readonly ProcessBuilder thisBuilder;

    private readonly IDictionary<string, object?> context;
    private ProcessInfo? processInfo;
    private string? title;
    private int processId;
    private int recordId;
    private int tableId;
    private int windowNo;
    private int seqNo;
    private int? clientId;
    private int? userId;
    private MPInstance? instance;
    private MProcess? process;
    private ASyncProcess? parent;
    private List<int> selectedRecordsIds;
    private int tableSelectionId;
    private bool isBatch;
    private bool isPrintPreview;
    private string? reportExportFormat;
    private bool isManagedTransaction = true;
    private bool isExecuteUsingSystemRole;

    /// <summary>Multi-selection parameters (Java's <c>selection</c>).</summary>
    private Dictionary<int, Dictionary<string, object?>>? selection;

    private string? aliasTableSelection;

    /// <summary>
    /// Private constructor is called when an instance is created.
    /// </summary>
    /// <param name="context">Context.</param>
    private ProcessBuilder(IDictionary<string, object?> context)
    {
        this.context = context;
        this.recordId = 0;
        this.windowNo = 0;
        this.seqNo = 0;
        this.tableId = 0;
        this.parent = null;
        this.selectedRecordsIds = [];
        this.tableSelectionId = 0;
        this.thisBuilder = this;
    }

    /// <summary>
    /// Creates a new process builder.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <returns>The builder.</returns>
    public static ProcessBuilder Create(IDictionary<string, object?> context)
        => new(context);

    /// <summary>
    /// Defines the process by its .NET class.
    /// </summary>
    /// <param name="processClass">Process class.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder Process(Type? processClass)
    {
        process = MProcess.GetUsingJavaClass(processClass);
        if (process is null)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        processId = process.AD_Process_ID;
        return this;
    }

    /// <summary>
    /// Defines the process by its search key.
    /// </summary>
    /// <param name="value">Process search key.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder Process(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        process = MProcess.Get(context, MProcess.GetProcess_ID(value, null));
        if (process is null)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        processId = process.AD_Process_ID;
        return this;
    }

    /// <summary>
    /// Defines the process by its <c>AD_Process_ID</c>.
    /// </summary>
    /// <param name="processId">Process ID.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder Process(int? processId)
    {
        if (processId is null || processId == 0)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        process = MProcess.Get(context, processId ?? 0);
        if (process is null)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        this.processId = process.AD_Process_ID;
        return this;
    }

    /// <summary>
    /// Generates the process instance.
    /// </summary>
    private void GenerateProcessInstance()
    {
        if (processId == 0)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }

        instance = new MPInstance(context, processId, recordId);
        instance.SaveEx();
    }

    /// <summary>
    /// Generates the process info of this process.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    private void GenerateProcessInfo(string? trxName)
    {
        if (instance is null)
        {
            GenerateProcessInstance();
        }

        // Java dereferenced the field without a check; the port keeps that contract.
        var currentInstance = instance!;

        // FR [ 244 ].
        var isSelection = selectedRecordsIds.Count > 0;
        var info = new ProcessInfo(title, processId, tableId, recordId, isManagedTransaction);
        processInfo = info;
        info.SetAD_PInstance_ID(currentInstance.AD_PInstance_ID);
        info.SetClassName(MProcess.Get(context, processId).Classname);
        info.SetTransactionName(trxName);
        info.SetIsSelection(isSelection);
        info.SetPrintPreview(IsPrintPreview());
        info.SetAliasForTableSelection(aliasTableSelection);
        if (clientId is int selectedClientId)
        {
            info.SetAD_Client_ID(selectedClientId);
        }

        if (userId is int selectedUserId)
        {
            info.SetAD_User_ID(selectedUserId);
        }

        if (!global::Compiere.Util.Util.IsEmpty(GetReportExportFormat()))
        {
            info.SetReportType(GetReportExportFormat());
        }
        else
        {
            info.SetReportType(currentInstance.ReportType);
        }

        info.SetIsBatch(IsBatch());
        if (isExecuteUsingSystemRole)
        {
            info.SetAD_Client_ID(0);
            info.SetAD_User_ID(100);
        }
        else
        {
            info.SetAD_Client_ID(currentInstance.AD_Client_ID);
            info.SetAD_User_ID(currentInstance.AD_User_ID);
        }

        ProcessInfoUtil.SetParameterFromDB(info);

        // FR [ 352 ].
        if (isSelection)
        {
            info.SetSelectionKeys(selectedRecordsIds);
            info.SetTableSelectionId(tableSelectionId);
            info.SetSelectionValues(selection);
        }
    }

    /// <summary>
    /// Runs the process through the process controller.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    private void Run(string trxName)
    {
        Action processCtl;
        if (windowNo == 0)
        {
            // Java: org.compiere.process.ServerProcessCtl.
            processCtl = new ServerProcessCtl(parent, processInfo!, Trx.Get(trxName, false)).Run;
        }
        else
        {
            // Java: org.compiere.apps.ProcessCtl (the Swing client controller), which is not ported; the ported
            // server controller drives the same ProcessInfo and honours the ASyncProcess parent.
            processCtl = new ServerProcessCtl(parent, processInfo!, Trx.Get(trxName, false)).Run;
        }

        processCtl();
    }

    /// <summary>
    /// Executes the process using the system role.
    /// </summary>
    /// <returns>The process info.</returns>
    public ProcessInfo ExecuteUsingSystemRole()
    {
        isExecuteUsingSystemRole = true;
        return Execute();
    }

    /// <summary>
    /// Executes the process with a new transaction.
    /// </summary>
    /// <returns>The process info.</returns>
    public ProcessInfo Execute()
    {
        try
        {
            Trx.Run((string trxName) =>
            {
                GenerateProcessInfo(trxName);
                thisBuilder.Run(trxName);
                var info = processInfo!;
                if (info.IsError())
                {
                    throw new AdempiereException("@ProcessRunError@ @Error@ " + info.GetSummary());
                }
            });
        }
        catch (AdempiereException e)
        {
            if (processInfo!.IsError())
            {
                throw new AdempiereException(e.Message);
            }

            processInfo!.SetError(true);
            throw new AdempiereException("@ProcessRunError@ @Error@ " + e.Message);
        }

        return processInfo!;
    }

    /// <summary>
    /// Gets the process information for the result.
    /// </summary>
    /// <returns>The process info, or <see langword="null"/> before the first execution.</returns>
    public ProcessInfo? GetProcessInfo() => processInfo;

    /// <summary>
    /// Executes the process in the given transaction.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The process info.</returns>
    public ProcessInfo Execute(string? trxName)
    {
        try
        {
            Trx.Run(trxName, (string currentTrxName) =>
            {
                GenerateProcessInfo(currentTrxName);
                thisBuilder.Run(currentTrxName);
                var info = processInfo!;
                if (info.IsError())
                {
                    throw new AdempiereException("@ProcessRunError@ @Error@ " + info.GetSummary());
                }
            });
        }
        catch (AdempiereException e)
        {
            if (processInfo!.IsError())
            {
                throw new AdempiereException(e.Message);
            }

            processInfo!.SetError(true);
            throw new AdempiereException("@ProcessRunError@ @Error@ " + e.Message);
        }

        return processInfo!;
    }

    /// <summary>
    /// Defines the table and record the process runs on.
    /// </summary>
    /// <param name="tableId">Table ID.</param>
    /// <param name="recordId">Record ID.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithRecordId(int? tableId, int? recordId)
    {
        if (instance is null)
        {
            GenerateProcessInstance();
        }

        // Java auto-unboxed both arguments (NullPointerException on null); the port treats null as 0.
        var newTableId = tableId ?? 0;
        var newRecordId = recordId ?? 0;
        this.tableId = newTableId;
        this.recordId = newRecordId;
        // Java dereferenced the field without a check; the port keeps that contract.
        var currentInstance = instance!;
        currentInstance.SetRecord_ID(newRecordId);
        currentInstance.SaveEx();
        return this;
    }

    /// <summary>
    /// Defines the window number when the process is called from a UI.
    /// </summary>
    /// <param name="windowNo">Window number.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithWindowNo(int? windowNo)
    {
        this.windowNo = windowNo ?? 0;
        return this;
    }

    /// <summary>
    /// Defines a specific client ID.
    /// </summary>
    /// <param name="clientId">Client ID.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithClientId(int? clientId)
    {
        this.clientId = clientId;
        return this;
    }

    /// <summary>
    /// Defines the user for the process.
    /// </summary>
    /// <param name="userId">User ID.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithUserId(int? userId)
    {
        this.userId = userId;
        return this;
    }

    /// <summary>
    /// Defines the multiple selected record IDs to be processed.
    /// </summary>
    /// <param name="tableSelectionId">Table selection ID.</param>
    /// <param name="selectedRecordsIds">Selected record IDs.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithSelectedRecordsIds(int tableSelectionId, List<int> selectedRecordsIds)
        => WithSelectedRecordsIds(tableSelectionId, null, selectedRecordsIds);

    /// <summary>
    /// Defines the multiple selected record IDs to be processed, with an alias for the selection table.
    /// </summary>
    /// <param name="tableSelectionId">Table selection ID.</param>
    /// <param name="aliasTableSelection">Alias for the selection table.</param>
    /// <param name="selectedRecordsIds">Selected record IDs.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithSelectedRecordsIds(int tableSelectionId, string? aliasTableSelection,
        List<int> selectedRecordsIds)
    {
        this.selectedRecordsIds = selectedRecordsIds;
        this.tableSelectionId = tableSelectionId;
        this.aliasTableSelection = aliasTableSelection;
        return this;
    }

    /// <summary>
    /// Defines the selected record IDs, and their values.
    /// </summary>
    /// <param name="tableSelectionId">Table selection ID.</param>
    /// <param name="selectedRecordsIds">Selected record IDs.</param>
    /// <param name="selection">Multi-selection parameters.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithSelectedRecordsIds(int tableSelectionId, List<int> selectedRecordsIds,
        Dictionary<int, Dictionary<string, object?>>? selection)
    {
        this.selectedRecordsIds = selectedRecordsIds;
        this.selection = selection;
        this.tableSelectionId = tableSelectionId;
        return this;
    }

    /// <summary>
    /// Keeps the transaction open after the process finished.
    /// </summary>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithoutTransactionClose()
    {
        this.isManagedTransaction = false;
        return this;
    }

    /// <summary>
    /// Defines a parameter with an automatic sequence.
    /// </summary>
    /// <param name="name">Parameter name.</param>
    /// <param name="value">Parameter value.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithParameter(string name, object? value)
        => WithParameter(name, value, (object?)null);

    /// <summary>
    /// Defines a parameter with an automatic sequence and a "to" value.
    /// </summary>
    /// <param name="name">Parameter name.</param>
    /// <param name="value">Parameter value.</param>
    /// <param name="valueTo">Parameter "to" value.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithParameter(string name, object? value, object? valueTo)
        => WithParameter(name, value, valueTo, seqNo + 10);

    /// <summary>
    /// Defines a parameter without a "to" value.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="value">Parameter value.</param>
    /// <param name="sequence">Parameter sequence.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithParameter(string parameterName, object? value, int? sequence)
        => WithParameter(parameterName, value, null, sequence);

    /// <summary>
    /// Defines a parameter and its sequence.
    /// </summary>
    /// <param name="parameterName">Parameter name.</param>
    /// <param name="value">Parameter value.</param>
    /// <param name="valueTo">Parameter "to" value.</param>
    /// <param name="sequence">Parameter sequence.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithParameter(string parameterName, object? value, object? valueTo, int? sequence)
    {
        if (global::Compiere.Util.Util.IsEmpty(parameterName))
        {
            return this;
        }

        if (instance is null)
        {
            GenerateProcessInstance();
        }

        // Java auto-unboxed the Integer sequence (NullPointerException on null); the port treats null as 0.
        seqNo = sequence ?? 0;
        // Java dereferenced the field without a check; the port keeps that contract.
        var currentInstance = instance!;
        currentInstance.CreateParameter(seqNo, parameterName, value);
        if (valueTo is not null)
        {
            currentInstance.CreateParameter(seqNo, parameterName + "_To", valueTo);
        }

        return this;
    }

    /// <summary>
    /// Defines the execution title of the process.
    /// </summary>
    /// <param name="title">Title.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithTitle(string? title)
    {
        this.title = title;
        return this;
    }

    /// <summary>
    /// Defines the parent process execution.
    /// </summary>
    /// <param name="parent">Parent process.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithParentProcess(ASyncProcess? parent)
    {
        this.parent = parent;
        return this;
    }

    /// <summary>
    /// Runs without print preview.
    /// </summary>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithoutPrintPreview()
    {
        this.isPrintPreview = false;
        return this;
    }

    /// <summary>
    /// Runs with print preview.
    /// </summary>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithPrintPreview()
    {
        this.isPrintPreview = true;
        return this;
    }

    /// <summary>
    /// Whether the process runs with print preview.
    /// </summary>
    /// <returns>Print preview flag.</returns>
    public bool IsPrintPreview() => isPrintPreview;

    /// <summary>
    /// Runs without batch mode.
    /// </summary>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithoutBatchMode()
    {
        this.isBatch = false;
        return this;
    }

    /// <summary>
    /// Runs in batch mode.
    /// </summary>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithBatchMode()
    {
        this.isBatch = true;
        return this;
    }

    /// <summary>
    /// Whether the process runs in batch mode.
    /// </summary>
    /// <returns>Batch mode flag.</returns>
    public bool IsBatch() => isBatch;

    /// <summary>
    /// Sets the report export format.
    /// </summary>
    /// <param name="reportExportFormat">Report export format.</param>
    /// <returns>This builder.</returns>
    public ProcessBuilder WithReportExportFormat(string? reportExportFormat)
    {
        this.reportExportFormat = reportExportFormat;
        return this;
    }

    /// <summary>
    /// Gets the report export format.
    /// </summary>
    /// <returns>Report export format.</returns>
    public string? GetReportExportFormat() => reportExportFormat;
}
