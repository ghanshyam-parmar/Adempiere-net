using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Print;
using Adempiere.Controller;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Controller of a process parameter view: it loads the <c>AD_Process_Para</c> rows into <see cref="GridField"/>s, exposes
/// them to the view (<see cref="ProcessPanel"/>), validates and saves the values into an <see cref="MPInstance"/>, and can
/// load, update and delete saved parameter sets. Port of <c>org.compiere.apps.ProcessController</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>SmallViewController</c> / <c>SmallViewEditable</c> (<c>org.adempiere.controller</c>) → the ported
/// <see cref="SmallViewController"/> / <see cref="SmallViewEditable"/>, which were ported alongside this class because it
/// cannot compile without them. The field/editor registry, default propagation, dynamic display and field validation all
/// stay in that base class exactly as in Java.</item>
/// <item><c>ASPUtil</c> → the ported <see cref="ASPUtil"/>; <c>getProcess</c>/<c>getProcessParameters</c> →
/// <see cref="ASPUtil.GetProcess"/>/<see cref="ASPUtil.GetProcessParameters"/>. The Java loop assumes a non-null list; the
/// port coalesces a <see langword="null"/> list to empty (the ported <c>ASPUtil</c> is documented to return
/// <see langword="null"/>), which yields the same "no fields" result.</item>
/// <item><c>I_AD_Process.COLUMNNAME_*</c> → the generated constants in <c>Adempiere.Core.Domains.Models</c>;
/// <c>process.get_Translation(...)</c> → <see cref="PO.Get_Translation(string?, string?)"/> with
/// <see cref="Env.GetAD_Language(IDictionary{string,object}?)"/>.</item>
/// <item><c>MProcess.isReport()</c>/<c>getShowHelp()</c>/<c>getProcedureName()</c>/<c>getClassname()</c>/
/// <c>getAD_ReportView_ID()</c>/<c>getAD_PrintFormat_ID()</c> → the generated <see cref="MProcess"/> members
/// <c>IsReport</c>, <c>ShowHelp</c>, <c>ProcedureName</c>, <c>Classname</c>, <c>AD_ReportView_ID</c>,
/// <c>AD_PrintFormat_ID</c> (the <c>isReport</c> predicate becomes <c>IsReport == "Y"</c>, which is what Java's
/// <c>"Y".equals(getIsReport())</c> does).</item>
/// <item><c>MPInstance.getName/setName/getParameters/saveEx</c> → the generated <see cref="MPInstance"/> members
/// <c>Name</c>, <see cref="MPInstance.GetParameters"/> and <see cref="PO.SaveEx()"/>.</item>
/// <item><c>MPInstancePara.setP_Date/setP_Number/setP_String/setInfo</c> → the generated properties
/// <c>P_Date</c>, <c>P_Number</c>, <c>P_String</c>, <c>Info</c> (and their <c>_To</c> counterparts).</item>
/// <item><c>MPInstance.getAD_PInstance_ID()</c> → the generated <see cref="MPInstance.AD_PInstance_ID"/> property, and
/// <c>MPrintFormat.getAD_Table_ID()</c> → the generated <see cref="MPrintFormat.AD_Table_ID"/> property: the port's generated
/// models expose their columns as read-only properties rather than getters.</item>
/// <item><c>AD_Process_Para.isActive()</c> (through <c>ASPUtil.getProcessParameters</c>) → <c>para.IsActive == "Y"</c>, because
/// the generated ASP model keeps <c>IsActive</c> as the <c>Y</c>/<c>N</c> string column — the same comparison the ported
/// <c>ASPUtil</c> uses.</item>
/// <item><c>Util.isEmpty(...)</c> → <see cref="Compiere.Util.Util.IsEmpty(string?)"/>: inside the <c>Compiere.*</c> namespace
/// the bare name <c>Util</c> binds to the namespace, so the helper is named in full.</item>
/// <item><c>BigDecimal</c>/<c>Timestamp</c> → <see cref="decimal"/>?/<see cref="DateTime"/>?; <c>Env.ZERO.equals(...)</c>
/// becomes a <see cref="decimal"/> comparison, where a <see langword="null"/> number is "not zero" exactly as
/// <c>ZERO.equals(null)</c> is <see langword="false"/> in Java.</item>
/// <item><c>getLastProcessInstance()</c>: the Java <c>MTable...createQuery(...).setOrderBy("Created DESC").first()</c>
/// chain has no full port (the ported <see cref="Query.First{T}()"/> is generic and the <c>PO</c> factory for
/// <c>MPInstance</c> is not wired), so the same query is issued through <see cref="DB"/> and the instance is rebuilt from
/// its primary key — same rows, same order, same "first" semantics.</item>
/// <item><c>openResult()</c>: the Java <c>MTable.getKeyColumns()[0]</c> is ported (<see cref="MTable.GetKeyColumns"/>);
/// <c>keys.toString()</c> → an explicit comma-separated list, because C# list formatting is not Java's.</item>
/// <item><c>AdempiereException</c> → the ported <see cref="AdempiereException"/>; <c>CLogger</c> →
/// <see cref="CLogger"/>.</item>
/// </list>
/// <para>All Java members are ported: the two constructors, every flag accessor, <c>loadData</c>,
/// <c>loadSavedInstances</c>, <c>getSavedInstances</c>, <c>createFieldsAndEditors</c>, <c>validateParameters</c>, both
/// <c>saveParameters</c> overloads, both <c>loadParameters</c> overloads, <c>updateInstance</c>, both
/// <c>deleteInstance</c> overloads, <c>getWindowNo</c>, <c>set/getProcessInfo</c>, <c>getLogInfo</c>,
/// <c>getReportProcess</c>, <c>listPrintFormat</c>, <c>isAllowHTMLView</c>, <c>isAllowXLSView</c>,
/// <c>getLastProcessInstance</c>, <c>validateAutoStart</c>, <c>openResult()</c> and the abstract
/// <c>openResult(MQuery)</c>/<c>afterInit</c>.</para>
/// </remarks>
public abstract class ProcessController : SmallViewController
{
    /// <summary>One column layout (Java <c>COLUMNS_1</c>).</summary>
    public const int COLUMNS_1 = 1;

    /// <summary>Two column layout (Java <c>COLUMNS_2</c>).</summary>
    public const int COLUMNS_2 = 2;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ProcessController));

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private readonly int m_windowNo;

    /// <summary>The process info (Java <c>processInfo</c>).</summary>
    protected ProcessInfo m_processInfo;

    /// <summary>The process definition (Java <c>process</c>).</summary>
    private MProcess m_process = null!;

    /// <summary>The process id (Java <c>processId</c>).</summary>
    protected int m_processId;

    /// <summary>Whether the parameters were processed (Java <c>isProcessed</c>).</summary>
    private bool m_isProcessed;

    /// <summary>The error flag (Java <c>isError</c>; read by <see cref="IsError"/> and never set, as in Java).</summary>
    private bool m_isError = false;

    /// <summary>The column count (Java <c>columns</c>).</summary>
    private int m_columns;

    /// <summary>The fixed text message (Java <c>textMsg</c>; only ever read, as in Java).</summary>
    private string? m_textMsg = null;

    /// <summary>Whether the controller only hosts a panel (Java <c>isOnlyPanel</c>).</summary>
    private bool m_isOnlyPanel;

    /// <summary>Whether the buttons are shown (Java <c>showButtons</c>).</summary>
    private bool m_showButtons = true;

    /// <summary>Whether the description is shown (Java <c>showDescription</c>).</summary>
    private bool m_showDescription = true;

    /// <summary>Whether the process starts automatically (Java <c>autoStart</c>).</summary>
    private bool m_autoStart;

    /// <summary>Whether OK was pressed (Java <c>isOKPressed</c>).</summary>
    private bool m_isOkPressed;

    /// <summary>
    /// Information-only flags by process parameter id (Java <c>fieldsInfoOnly</c>). Java never fills the map either, so
    /// <see cref="IsInfoOnly(int)"/> always answers <see langword="false"/>; the port keeps the method and avoids Java's
    /// potential null dereference by holding an empty dictionary.
    /// </summary>
    private readonly Dictionary<int, bool> m_fieldsInfoOnly = [];

    /// <summary>The saved parameter instances (Java <c>savedParams</c>).</summary>
    private List<MPInstance>? m_savedParams;

    /// <summary>
    /// The table name of the result query last opened by <see cref="OpenResult()"/>. Port-only member: Java's
    /// <c>AEnv.zoom(MQuery)</c> reads the table name from the query, but the ported <see cref="MQuery"/> keeps its table
    /// name private, so the controller hands it to <see cref="OpenResult(MQuery)"/> through this field.
    /// </summary>
    private string? m_resultTableName;

    /// <summary>The table name of the result query last opened (port-only; see the type remarks).</summary>
    /// <returns>the table name, or <see langword="null"/>.</returns>
    protected string? GetResultTableName() => m_resultTableName;

    /// <summary>Creates the controller with the one-column layout (Java <c>ProcessController(int, ProcessInfo)</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    protected ProcessController(int windowNo, ProcessInfo pi)
        : this(windowNo, pi, COLUMNS_1)
    {
    }

    /// <summary>Creates the controller (Java <c>ProcessController(int, ProcessInfo, int)</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="pi">the process info.</param>
    /// <param name="columns">the column count.</param>
    protected ProcessController(int windowNo, ProcessInfo pi, int columns)
    {
        m_windowNo = windowNo;
        m_processInfo = pi;
        m_processId = pi.GetAD_Process_ID();
        m_columns = columns;
    }

    /// <summary>Called after the view was initialised (Java abstract <c>afterInit</c>).</summary>
    public abstract void AfterInit();

    /// <summary>Opens the query result (Java abstract <c>openResult(MQuery)</c>).</summary>
    /// <param name="query">the query.</param>
    public abstract void OpenResult(MQuery query);

    /// <summary>Whether the process starts automatically (Java <c>isAutoStart</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsAutoStart() => m_autoStart;

    /// <summary>Sets the auto-start flag (Java <c>setAutoStart</c>).</summary>
    /// <param name="autoStart">the flag.</param>
    public void SetAutoStart(bool autoStart) => m_autoStart = autoStart;

    /// <summary>Whether the parameters were already processed (Java <c>isProcessed</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsProcessed() => m_isProcessed;

    /// <summary>Sets the processed flag (Java <c>setIsProcessed</c>).</summary>
    /// <param name="isProcessed">the flag.</param>
    public void SetIsProcessed(bool isProcessed) => m_isProcessed = isProcessed;

    /// <summary>Sets whether the view shows its buttons (Java <c>setShowButtons</c>).</summary>
    /// <param name="showButtons">the flag.</param>
    public void SetShowButtons(bool showButtons) => m_showButtons = showButtons;

    /// <summary>Sets whether the view shows the description (Java <c>setShowDescription</c>).</summary>
    /// <param name="showDescription">the flag.</param>
    public void SetShowDescription(bool showDescription) => m_showDescription = showDescription;

    /// <summary>Whether the view shows the description (Java <c>isShowDescription</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsShowDescription() => m_showDescription;

    /// <summary>Whether the view shows the buttons (Java <c>isShowButtons</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsShowButtons() => m_showButtons;

    /// <summary>Whether the controller only hosts a panel (Java <c>isOnlyPanel</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOnlyPanel() => m_isOnlyPanel;

    /// <summary>Sets the panel-only flag (Java <c>setIsOnlyPanel</c>).</summary>
    /// <param name="isOnlyPanel">the flag.</param>
    public void SetIsOnlyPanel(bool isOnlyPanel) => m_isOnlyPanel = isOnlyPanel;

    /// <summary>Whether OK was pressed (Java <c>isOkPressed</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOkPressed() => m_isOkPressed;

    /// <summary>Sets the OK-pressed flag (Java <c>setIsOkPressed</c>).</summary>
    /// <param name="isOkPressed">the flag.</param>
    public void SetIsOkPressed(bool isOkPressed) => m_isOkPressed = isOkPressed;

    /// <summary>The translated process name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    public string? GetName() => m_process.Get_Translation(I_AD_Process.COLUMNNAME_Name, Env.GetAD_Language(Env.GetCtx()));

    /// <summary>The translated process description (Java <c>getDescription</c>).</summary>
    /// <returns>the description.</returns>
    public string? GetDescription()
        => m_process.Get_Translation(I_AD_Process.COLUMNNAME_Description, Env.GetAD_Language(Env.GetCtx()));

    /// <summary>The translated process help (Java <c>getHelp</c>).</summary>
    /// <returns>the help.</returns>
    public string? GetHelp() => m_process.Get_Translation(I_AD_Process.COLUMNNAME_Help, Env.GetAD_Language(Env.GetCtx()));

    /// <summary>The show-help mode of the process (Java <c>getShowHelp</c>).</summary>
    /// <returns>the mode (<c>Y</c>/<c>N</c>/<c>S</c>), or <see langword="null"/>.</returns>
    public string? GetShowHelp() => m_process.ShowHelp;

    /// <summary>Whether the process is a report (Java <c>isReport</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReport() => m_process.IsReport == "Y";

    /// <summary>
    /// The HTML message shown above the parameters: the bold description and, when present, the help paragraph
    /// (Java <c>getTextMsg</c>).
    /// </summary>
    /// <returns>the HTML text.</returns>
    public string GetTextMsg()
    {
        if (m_textMsg is not null)
        {
            return m_textMsg;
        }

        var name = GetName();
        if (name is null)
        {
            throw new AdempiereException("@NotFound@ @AD_Process_ID@=" + m_processInfo.GetAD_Process_ID()
                + ". @CheckMissingTrl@");
        }

        var description = GetDescription();
        var help = GetHelp();

        var messageText = new System.Text.StringBuilder();
        messageText.Append("<b>");
        messageText.Append(string.IsNullOrWhiteSpace(description) ? Msg.GetMsg(Env.GetCtx(), "StartProcess?") : description);
        messageText.Append("</b>");
        if (!string.IsNullOrWhiteSpace(help))
        {
            messageText.Append("<p>").Append(help).Append("</p>");
        }

        return messageText.ToString();
    }

    /// <summary>Whether a process parameter is information only (Java <c>isInfoOnly(int)</c>).</summary>
    /// <param name="processParaID">the parameter id.</param>
    /// <returns>the flag.</returns>
    public bool IsInfoOnly(int processParaID)
        => m_fieldsInfoOnly.TryGetValue(processParaID, out var isInfoOnly) && isInfoOnly;

    /// <summary>The error flag (Java <c>isError</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsError() => m_isError;

    /// <summary>The column count (Java <c>getColumns</c>).</summary>
    /// <returns>the count.</returns>
    public int GetColumns() => m_columns;

    /// <summary>Sets the column count (Java <c>setColumns</c>).</summary>
    /// <param name="columns">the count.</param>
    public void SetColumns(int columns) => m_columns = columns;

    /// <summary>
    /// Reads the process and its parameters and creates one field per parameter (Java <c>loadData</c>).
    /// </summary>
    /// <returns>whether any parameter was created.</returns>
    public override bool LoadData()
    {
        Log.Config("");

        var hasFields = false;
        var aspUtil = ASPUtil.GetInstance(Env.GetCtx());
        m_process = aspUtil.GetProcess(m_processInfo.GetAD_Process_ID());

        //	Load parameters.
        foreach (var para in aspUtil.GetProcessParameters(m_processInfo.GetAD_Process_ID()) ?? [])
        {
            if (para.IsActive != "Y")
            {
                continue;
            }

            hasFields = true;
            CreateField(para, m_windowNo);
        }

        return hasFields;
    }

    /// <summary>Loads the saved parameter instances (Java <c>loadSavedInstances</c>).</summary>
    private void LoadSavedInstances()
    {
        m_savedParams = MPInstance.Get(Env.GetCtx(), m_processInfo.GetAD_Process_ID(), m_processInfo.GetAD_User_ID());
    }

    /// <summary>Returns the saved parameter instances (Java <c>getSavedInstances</c>).</summary>
    /// <param name="reQuery">whether to re-read them from the database.</param>
    /// <returns>the instances.</returns>
    public List<MPInstance>? GetSavedInstances(bool reQuery)
    {
        if (reQuery)
        {
            LoadSavedInstances();
        }

        return m_savedParams;
    }

    /// <summary>Initialises the view and runs <see cref="AfterInit"/> (Java <c>createFieldsAndEditors</c>).</summary>
    /// <returns>whether fields were created.</returns>
    public bool CreateFieldsAndEditors()
    {
        var isOk = Init();
        AfterInit();
        return isOk;
    }

    /// <summary>Validates the fields and stores the error on the process info (Java <c>validateParameters</c>).</summary>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public new virtual string? ValidateParameters()
    {
        Log.Config("");

        var msg = ValidateFields();
        if (!string.IsNullOrEmpty(msg))
        {
            m_processInfo.SetSummary(msg);
            m_processInfo.SetError(true);
            return msg;
        }

        return null;
    }

    /// <summary>Saves the parameters without a saved name (Java <c>saveParameters()</c>).</summary>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public virtual string? SaveParameters() => SaveParameters(null);

    /// <summary>
    /// Validates the parameters, saves the process instance when it does not exist yet and writes every parameter value
    /// (Java <c>saveParameters(String)</c>).
    /// </summary>
    /// <param name="saveName">the saved parameter-set name, or <see langword="null"/>.</param>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public virtual string? SaveParameters(string? saveName)
    {
        Log.Config("");
        SetIsProcessed(false);

        //	Validate parameters.
        var validError = ValidateParameters();
        if (validError is not null)
        {
            return validError;
        }

        //	Save the process instance if it is not saved.
        if (m_processInfo.GetAD_PInstance_ID() <= 0)
        {
            //	Set to null for reload.
            m_processInfo.SetParameter(null);
            try
            {
                var instance = new MPInstance(Env.GetCtx(), m_processInfo.GetAD_Process_ID(), m_processInfo.GetRecord_ID());
                instance.Name = saveName;
                instance.SaveEx();
                m_processInfo.SetAD_PInstance_ID(instance.AD_PInstance_ID);
            }
            catch (Exception e)
            {
                m_processInfo.SetSummary(e.Message);
                m_processInfo.SetError(true);
                Log.Warning(m_processInfo.ToString());
                return m_processInfo.GetSummary();
            }
        }

        //	Save now.
        for (var i = 0; i < GetFieldSize(); i++)
        {
            var field = GetField(i);
            var fieldTo = GetFieldTo(i);

            //	FR [ 566 ] Only information.
            if (field.IsInfoOnly())
            {
                continue;
            }

            //	Validate.
            _ = field.ValidateValue();
            var result = GetValue(i);
            object? result2 = null;
            if (fieldTo is not null)
            {
                result2 = GetValueTo(i);
            }

            //	Create the parameter.
            var para = new MPInstancePara(Env.GetCtx(), m_processInfo.GetAD_PInstance_ID(), i);
            para.ParameterName = field.GetColumnName();

            if (result is DateTime || result2 is DateTime)
            {
                //	Date
                para.P_Date = result as DateTime?;
                if (fieldTo is not null && result2 is not null)
                {
                    para.P_Date_To = result2 as DateTime?;
                }
            }
            else if (result is int || result2 is int)
            {
                //	Integer
                if (result is not null)
                {
                    para.SetP_Number((int)result);
                }

                if (fieldTo is not null && result2 is not null)
                {
                    para.SetP_Number_To((int)result2);
                }
            }
            else if (result is decimal || result2 is decimal)
            {
                //	BigDecimal
                para.P_Number = result as decimal?;
                if (fieldTo is not null && result2 is not null)
                {
                    para.P_Number_To = result2 as decimal?;
                }
            }
            else if (result is bool boolean)
            {
                //	Boolean — "to" does not make sense.
                para.P_String = boolean ? "Y" : "N";
            }
            else
            {
                //	String
                if (result is not null)
                {
                    para.P_String = result.ToString();
                }

                if (fieldTo is not null && result2 is not null)
                {
                    para.P_String_To = result2.ToString();
                }
            }

            //	Info
            para.Info = GetDisplay(i);
            if (fieldTo is not null)
            {
                para.Info_To = GetDisplayTo(i);
            }

            para.SaveEx();
            Log.Fine(para.ToString());
        }

        SetIsProcessed(true);
        return null;
    }

    /// <summary>Loads the parameters of the saved set with the given name (Java <c>loadParameters(String)</c>).</summary>
    /// <param name="saveName">the saved name.</param>
    /// <returns>whether a matching set was found.</returns>
    public bool LoadParameters(string? saveName)
    {
        if (m_savedParams is null || saveName is null)
        {
            return false;
        }

        foreach (var instance in m_savedParams)
        {
            if (instance.Name == saveName)
            {
                _ = LoadParameters(instance);
                return true;
            }
        }

        return false;
    }

    /// <summary>Loads the values of a saved instance into the fields (Java <c>loadParameters(MPInstance)</c>).</summary>
    /// <param name="instance">the saved instance.</param>
    /// <returns>always <see langword="true"/>.</returns>
    public bool LoadParameters(MPInstance instance)
    {
        Log.Config("");

        var parameters = instance.GetParameters();
        for (var j = 0; j < GetFieldSize(); j++)
        {
            var field = GetField(j);
            var fieldTo = GetFieldTo(j);

            //	Set values.
            SetValue(j, null);
            if (fieldTo is not null)
            {
                SetValueTo(j, null);
            }

            foreach (var para in parameters)
            {
                if (field.GetColumnName() != para.ParameterName)
                {
                    continue;
                }

                if (para.P_Date is not null || para.P_Date_To is not null)
                {
                    SetValue(j, para.P_Date);
                    if (fieldTo is not null)
                    {
                        SetValueTo(j, para.P_Date_To);
                    }
                }
                else if (para.P_String is not null || para.P_String_To is not null)
                {
                    SetValue(j, para.P_String);
                    if (fieldTo is not null)
                    {
                        SetValueTo(j, para.P_String_To);
                    }
                }
                else if (para.P_Number != decimal.Zero || para.P_Number_To != decimal.Zero)
                {
                    SetValue(j, para.P_Number);
                    if (fieldTo is not null)
                    {
                        SetValueTo(j, para.P_Number_To);
                    }
                }

                Log.Fine(para.ToString());
                break;
            }
        }

        return true;
    }

    /// <summary>Updates the saved parameter set with the given name (Java <c>updateInstance</c>).</summary>
    /// <param name="saveName">the saved name.</param>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public string? UpdateInstance(string? saveName)
    {
        if (m_savedParams is null || saveName is null)
        {
            return null;
        }

        string? errorMsg = null;
        try
        {
            foreach (var instance in m_savedParams.ToArray())
            {
                if (instance.Name != saveName)
                {
                    continue;
                }

                //	#2062 - the current process instance must be a new one; only the saved set is updated.
                DeleteInstance(instance);

                //	Save the "updated" parameters — this uses the current instance or creates a new one.
                errorMsg = SaveParameters(saveName);
                if (errorMsg is not null)
                {
                    throw new AdempiereException(errorMsg);
                }
            }
        }
        catch (Exception ex)
        {
            errorMsg = ex.Message;
            Log.Log(LogLevel.Severe, ex.Message, ex);
        }

        return errorMsg;
    }

    /// <summary>Deletes the saved parameter set with the given name (Java <c>deleteInstance(String)</c>).</summary>
    /// <param name="saveName">the saved name.</param>
    /// <returns>the error text, or <see langword="null"/>.</returns>
    public string? DeleteInstance(string? saveName)
    {
        if (m_savedParams is null || saveName is null)
        {
            return null;
        }

        string? errorMsg = null;
        try
        {
            foreach (var instance in m_savedParams)
            {
                if (instance.Name == saveName)
                {
                    DeleteInstance(instance);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            errorMsg = ex.Message;
            Log.Log(LogLevel.Severe, ex.Message, ex);
        }

        return errorMsg;
    }

    /// <summary>Removes an instance from the saved list and clears its name (Java <c>deleteInstance(MPInstance)</c>).</summary>
    /// <param name="instance">the instance.</param>
    private void DeleteInstance(MPInstance? instance)
    {
        if (instance is null)
        {
            return;
        }

        instance.Name = null;
        instance.SaveEx();
        _ = m_savedParams?.Remove(instance);
    }

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the number.</returns>
    public int GetWindowNo() => m_windowNo;

    /// <summary>Sets the process info (Java <c>setProcessInfo</c>).</summary>
    /// <param name="processInfo">the process info.</param>
    public void SetProcessInfo(ProcessInfo processInfo) => m_processInfo = processInfo;

    /// <summary>Returns the process info (Java <c>getProcessInfo</c>).</summary>
    /// <returns>the process info.</returns>
    public ProcessInfo GetProcessInfo() => m_processInfo;

    /// <summary>
    /// The result message of the finished process as HTML (Java <c>getLogInfo</c>).
    /// </summary>
    /// <param name="reload">whether to re-read the log from the database first.</param>
    /// <returns>the HTML text.</returns>
    public string GetLogInfo(bool reload)
    {
        if (reload && !string.IsNullOrWhiteSpace(m_process.ProcedureName))
        {
            ProcessInfoUtil.SetLogFromDB(m_processInfo);
        }

        var messageText = new System.Text.StringBuilder();
        messageText.Append("<p><font color=\"")
            .Append(m_processInfo.IsError() ? "#FF0000" : "#0000FF")
            .Append("\">** ")
            .Append(m_processInfo.GetSummary())
            .Append("</font></p>");
        messageText.Append(m_processInfo.GetLogInfo(true));
        return messageText.ToString();
    }

    /// <summary>The report process definition (Java <c>getReportProcess</c>).</summary>
    /// <returns>the process.</returns>
    protected MProcess GetReportProcess() => new(Env.GetCtx(), m_processId, null);

    /// <summary>The <c>AD_PrintFormat</c> lookup for the report (Java <c>listPrintFormat</c>).</summary>
    /// <returns>the lookup, or <see langword="null"/>.</returns>
    protected Lookup? ListPrintFormat()
    {
        const int adColumnId = 0;
        var tableId = 0;
        var process = new MProcess(Env.GetCtx(), m_processId, null);
        try
        {
            if (process.AD_ReportView_ID > 0)
            {
                var reportView = new X_AD_ReportView(Env.GetCtx(), process.AD_ReportView_ID, null);
                tableId = reportView.AD_Table_ID;
            }
            else if (process.AD_PrintFormat_ID > 0)
            {
                var format = new MPrintFormat(Env.GetCtx(), process.AD_PrintFormat_ID, null);
                tableId = format.AD_Table_ID;
            }

            string? valCode = null;
            if (tableId > 0)
            {
                valCode = "AD_PrintFormat.AD_Table_ID=" + tableId;
            }

            return MLookupFactory.Get(Env.GetCtx(), m_windowNo, adColumnId, DisplayType.TableDir,
                Env.GetLanguage(Env.GetCtx()), "AD_PrintFormat_ID", 0, false, valCode);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.Message);
        }

        return null;
    }

    /// <summary>Whether the role may view reports as HTML (Java <c>isAllowHTMLView</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsAllowHtmlView()
    {
        var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        return role.Allow_HTML_View == "Y";
    }

    /// <summary>Whether the role may view reports as XLS (Java <c>isAllowXLSView</c>).</summary>
    /// <returns>the flag.</returns>
    protected bool IsAllowXlsView()
    {
        var role = MRole.Get(Env.GetCtx(), Env.GetAD_Role_ID(Env.GetCtx()));
        return role.Allow_XLS_View == "Y";
    }

    /// <summary>
    /// The last unnamed process instance of the user (Java <c>getLastProcessInstance</c>); see the type remarks for the
    /// substitution of the unported query chain.
    /// </summary>
    /// <returns>the instance, or <see langword="null"/>.</returns>
    protected MPInstance? GetLastProcessInstance()
    {
        var instanceId = DB.GetSQLValue(null,
            "SELECT AD_PInstance_ID FROM AD_PInstance"
            + " WHERE AD_Process_ID = ? AND AD_User_ID = ? AND Name IS NULL"
            + " AND IsActive = 'Y' AND AD_Client_ID IN (0,?)"
            + " ORDER BY Created DESC",
            GetReportProcess().AD_Process_ID, Env.GetContextAsInt(Env.GetCtx(), "#AD_User_ID"),
            Env.GetAD_Client_ID(Env.GetCtx()));
        return instanceId > 0 ? new MPInstance(Env.GetCtx(), instanceId, null) : null;
    }

    /// <summary>Sets auto-start when the process needs no parameters or is silent (Java <c>validateAutoStart</c>).</summary>
    public void ValidateAutoStart()
    {
        if (IsAutoStart())
        {
            return;
        }

        if (!HasParameters())
        {
            if (GetShowHelp() == "N")
            {
                SetAutoStart(true);		//	don't ask first click, but show the resulting window
            }
        }

        //	Check if the process is a silent one.
        if (GetShowHelp() == "S")
        {
            SetAutoStart(true);
        }
    }

    /// <summary>
    /// Opens the result of the process when it asked for it: the rows are selected by the returned keys
    /// (Java <c>openResult()</c>).
    /// </summary>
    public void OpenResult()
    {
        if (!m_processInfo.IsOpenResult())
        {
            return;
        }

        var keys = new List<int>();
        var keysAsArray = m_processInfo.GetIDs();
        if (keysAsArray is not null && keysAsArray.Length > 0)
        {
            keys.AddRange(keysAsArray);
        }

        var tableName = m_processInfo.GetResultTableName();
        if (Compiere.Util.Util.IsEmpty(tableName))
        {
            return;
        }

        if (keys.Count == 0)
        {
            return;
        }

        //	Not have a key column.
        var table = MTable.Get(Env.GetCtx(), tableName);
        var keyColumns = table?.GetKeyColumns();
        if (keyColumns is null || keyColumns.Length == 0)
        {
            return;
        }

        var keyColumn = keyColumns[0];
        var whereClause = keyColumn + " IN (" + string.Join(", ",
            keys.Select(k => k.ToString(System.Globalization.CultureInfo.InvariantCulture))) + ")";
        var query = new MQuery(tableName);
        query.AddRestriction(whereClause);
        m_resultTableName = tableName;
        OpenResult(query);
    }
}
