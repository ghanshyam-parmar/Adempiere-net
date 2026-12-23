using Compiere.MiniGrid;
using Compiere.Print;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Base class of the generated custom forms: selection/transaction state shared by the "Generate" forms. Port of
/// <c>org.compiere.apps.form.GenForm</c>.
/// </summary>
/// <remarks>
/// <para>Java is a pure state holder with hooks the concrete forms override; there is no Swing code in it, so the port is
/// a straight transcription.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>ArrayList&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/>.</item>
/// <item>Java's checked <c>dynInit() throws Exception</c> has no C# counterpart: <see cref="DynInit"/> is virtual and may
/// throw, and the callers handle the failure as in Java.</item>
/// <item><c>generate()</c> returns <see langword="null"/> in Java (the concrete forms override it); the port quotes the
/// same contract with <see cref="Generate"/> returning <see cref="string"/>?.</item>
/// <item><c>MPrintFormat</c> and <c>ProcessInfo</c> are the ported <see cref="MPrintFormat"/> and
/// <see cref="ProcessInfo"/>; <c>Trx</c> is the ported <see cref="Trx"/>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java; its (implicit) constructor has no state to initialise
/// beyond the field defaults, which the port keeps inline.</para>
/// </remarks>
public abstract class GenForm
{
    /// <summary>Whether a selection is active (Java <c>m_selectionActive</c>, default <see langword="true"/>).</summary>
    private bool m_selectionActive = true;

    /// <summary>Form title (Java <c>title</c>).</summary>
    private string? m_title;

    /// <summary>Report engine type (Java <c>reportEngineType</c>).</summary>
    private int m_reportEngineType;

    /// <summary>Print format (Java <c>printFormat</c>, default <see langword="null"/>).</summary>
    private MPrintFormat? m_printFormat;

    /// <summary>Ask-print message (Java <c>askPrintMsg</c>).</summary>
    private string? m_askPrintMsg;

    /// <summary>Transaction (Java <c>trx</c>).</summary>
    private Trx? m_trx;

    /// <summary>Process info (Java <c>pi</c>).</summary>
    private ProcessInfo? m_pi;

    /// <summary>User selection (Java <c>selection</c>).</summary>
    private List<int>? m_selection;

    /// <summary>
    /// Initialises the form — empty in Java (Java <c>dynInit</c>, declared <c>throws Exception</c>).
    /// </summary>
    public virtual void DynInit()
    {
        //	Intentionally empty — Java's hook does nothing in the base class.
    }

    /// <summary>
    /// Configures the mini table's columns (Java <c>configureMiniTable</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    public abstract void ConfigureMiniTable(IMiniTable miniTable);

    /// <summary>
    /// Saves the user's selection (Java <c>saveSelection</c>).
    /// </summary>
    /// <param name="miniTable">the selection table.</param>
    public abstract void SaveSelection(IMiniTable miniTable);

    /// <summary>
    /// Validates the input — empty in Java (Java <c>validate</c>).
    /// </summary>
    public virtual void Validate()
    {
        //	Intentionally empty — Java's hook does nothing in the base class.
    }

    /// <summary>
    /// Generates the output — returns <see langword="null"/> in Java (Java <c>generate</c>).
    /// </summary>
    /// <returns>the generated file path, or <see langword="null"/>.</returns>
    public virtual string? Generate() => null;

    /// <summary>
    /// Executes the query — empty in Java (Java <c>executeQuery</c>).
    /// </summary>
    public virtual void ExecuteQuery()
    {
        //	Intentionally empty — Java's hook does nothing in the base class.
    }

    /// <summary>The transaction (Java <c>getTrx</c>).</summary>
    /// <returns>the transaction, or <see langword="null"/>.</returns>
    public Trx? GetTrx() => m_trx;

    /// <summary>Sets the transaction (Java <c>setTrx</c>).</summary>
    /// <param name="trx">the transaction, or <see langword="null"/>.</param>
    public void SetTrx(Trx? trx) => m_trx = trx;

    /// <summary>The process info (Java <c>getProcessInfo</c>).</summary>
    /// <returns>the process info, or <see langword="null"/>.</returns>
    public ProcessInfo? GetProcessInfo() => m_pi;

    /// <summary>Sets the process info (Java <c>setProcessInfo</c>).</summary>
    /// <param name="pi">the process info, or <see langword="null"/>.</param>
    public void SetProcessInfo(ProcessInfo? pi) => m_pi = pi;

    /// <summary>Whether a selection is active (Java <c>isSelectionActive</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsSelectionActive() => m_selectionActive;

    /// <summary>Sets whether a selection is active (Java <c>setSelectionActive</c>).</summary>
    /// <param name="active">the flag.</param>
    public void SetSelectionActive(bool active) => m_selectionActive = active;

    /// <summary>The user selection (Java <c>getSelection</c>).</summary>
    /// <returns>the selected record ids, or <see langword="null"/>.</returns>
    public List<int>? GetSelection() => m_selection;

    /// <summary>Sets the user selection (Java <c>setSelection</c>).</summary>
    /// <param name="selection">the selected record ids, or <see langword="null"/>.</param>
    public void SetSelection(List<int>? selection) => m_selection = selection;

    /// <summary>The form title (Java <c>getTitle</c>).</summary>
    /// <returns>the title, or <see langword="null"/>.</returns>
    public string? GetTitle() => m_title;

    /// <summary>Sets the form title (Java <c>setTitle</c>).</summary>
    /// <param name="title">the title.</param>
    public void SetTitle(string? title) => m_title = title;

    /// <summary>The report engine type (Java <c>getReportEngineType</c>).</summary>
    /// <returns>the report engine type.</returns>
    public int GetReportEngineType() => m_reportEngineType;

    /// <summary>Sets the report engine type (Java <c>setReportEngineType</c>).</summary>
    /// <param name="reportEngineType">the report engine type.</param>
    public void SetReportEngineType(int reportEngineType) => m_reportEngineType = reportEngineType;

    /// <summary>The print format (Java <c>getPrintFormat</c>).</summary>
    /// <returns>the print format, or <see langword="null"/>.</returns>
    public MPrintFormat? GetPrintFormat() => m_printFormat;

    /// <summary>Sets the print format (Java <c>setPrintFormat</c>).</summary>
    /// <param name="printFormat">the print format, or <see langword="null"/>.</param>
    public void SetPrintFormat(MPrintFormat? printFormat) => m_printFormat = printFormat;

    /// <summary>The ask-print message (Java <c>getAskPrintMsg</c>).</summary>
    /// <returns>the message, or <see langword="null"/>.</returns>
    public string? GetAskPrintMsg() => m_askPrintMsg;

    /// <summary>Sets the ask-print message (Java <c>setAskPrintMsg</c>).</summary>
    /// <param name="askPrintMsg">the message.</param>
    public void SetAskPrintMsg(string? askPrintMsg) => m_askPrintMsg = askPrintMsg;
}
