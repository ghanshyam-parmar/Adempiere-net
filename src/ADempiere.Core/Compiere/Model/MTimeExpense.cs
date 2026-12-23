using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

// The generated X_S_TimeExpense exposes DocAction/DocStatus properties, which shadow the Compiere.Process.DocAction
// type inside the class body; the alias keeps the interface and its constants usable (same approach as MCash).
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Time + Expense Model.
/// Port of <c>org.compiere.model.MTimeExpense</c> (597 lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.sql.PreparedStatement</c> -&gt; <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>;
/// <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>.</description></item>
/// <item><description>The generated Java <c>X_S_TimeExpense</c> <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants are not
/// emitted by the C# generator, so the equivalent <see cref="DocActionInterface.ACTION_*"/>/
/// <see cref="DocActionInterface.STATUS_*"/> constants are used (same approach as <c>MCash</c>/<c>MOrder</c>).
/// Java's generated setters cannot be overridden, so the flag writes go through the generated
/// <c>Y</c>/<c>N</c> properties and the document-action members are provided explicitly (the ported
/// <see cref="PO"/> does not supply them).</description></item>
/// <item><description><c>setProcessed(boolean)</c> overrides the generated setter in Java; C# properties cannot be
/// overridden, so it is exposed as <see cref="SetProcessed"/> and the internal call site uses it.</description></item>
/// <item><description>Java's <c>createPDF()</c>/<c>createPDF(File)</c> return a file, but the body of
/// <c>createPDF(File)</c> returns <see langword="null"/> (ReportEngine is commented out); the ported
/// <see cref="DocActionInterface"/> contract returns the PDF path, so <see cref="CreatePDF"/> returns
/// <see langword="null"/> without creating a file.</description></item>
/// </list>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><description><c>MTimeExpenseLine</c> is not ported: <c>getLines</c> returns the generated
/// <see cref="X_S_TimeExpenseLine"/> rows of the same table (same SQL filter and order as Java) and the line-level
/// helpers used by <c>prepareIt</c> are reproduced inline from the generated columns:
/// <c>getApprovalAmt()</c> is Java's <c>getQty().multiply(getConvertedAmt())</c> (<see cref="GetLineApprovalAmt"/>),
/// <c>isInvoiced()</c> is the <c>IsInvoiced</c> flag and <c>getLine()</c> is the <c>Line</c> column.</description></item>
/// <item><description><c>MTimeExpenseLine.setC_Currency_Report_ID(int)</c> is a transient field on the absent line
/// model, so the currency-report assignment inside <c>getLines</c> is omitted; the generated line row has no such
/// column and the <c>ConvertedAmt</c> that Java recalculates in <c>MTimeExpenseLine.beforeSave</c> is therefore taken
/// from the stored column.</description></item>
/// <item><description><c>MTimeExpenseLine</c>'s own before-save/before-delete logic (parent-completed check, converted
/// amount recalculation) is not reproduced, because that class is not on disk.</description></item>
/// <item><description><c>serialVersionUID</c> is omitted (no Java serialization in the port).</description></item>
/// </list>
/// </remarks>
public class MTimeExpense : X_S_TimeExpense, DocActionInterface
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MTimeExpense));

    /// <summary>Default locator.</summary>
    private int m_M_Locator_ID;

    /// <summary>Lines.</summary>
    private X_S_TimeExpenseLine[]? m_lines;

    /// <summary>Cached user.</summary>
    private int m_AD_User_ID;

    /// <summary>Process message.</summary>
    private string? m_processMsg;

    /// <summary>Just prepared flag.</summary>
    private bool m_justPrepared;

    /// <summary>Default constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="sTimeExpenseId">Time+expense id.</param>
    /// <param name="trxName">Transaction.</param>
    public MTimeExpense(IDictionary<string, object?> ctx, int sTimeExpenseId, string? trxName = null)
        : base(ctx, sTimeExpenseId, trxName)
    {
        if (sTimeExpenseId == 0)
        {
            //	setC_BPartner_ID (0);
            DateReport = DateTime.Now;
            //	setDocumentNo (null);
            IsApproved = "N";
            //	setM_PriceList_ID (0);
            //	setM_Warehouse_ID (0);
            Processed = "N";
            Processing = "N";
        }
    } //	MTimeExpense

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current reader row.</param>
    /// <param name="trxName">Transaction.</param>
    public MTimeExpense(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } //	MTimeExpense

    /// <summary>Gets the lines (convenience wrapper).</summary>
    /// <returns>The lines.</returns>
    public X_S_TimeExpenseLine[] GetLines()
    {
        return GetLines(true);
    }

    /// <summary>Gets the lines.</summary>
    /// <param name="requery">Whether to re-query.</param>
    /// <returns>The lines.</returns>
    public X_S_TimeExpenseLine[] GetLines(bool requery)
    {
        if (m_lines is not null && !requery)
        {
            foreach (var line in m_lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return m_lines;
        }

        //
        var list = new Query(GetCtx(), X_S_TimeExpenseLine.Table_Name, "S_TimeExpense_ID=?", Get_TrxName())
            .SetParameters(S_TimeExpense_ID)
            .SetOrderBy(X_S_TimeExpenseLine.COLUMNNAME_Line)
            .List<X_S_TimeExpenseLine>();
        //
        m_lines = [.. list];
        return m_lines;
    } //	getLines

    /// <summary>Adds to the description.</summary>
    /// <param name="description">Text.</param>
    public void AddDescription(string? description)
    {
        var desc = Description;
        if (desc is null)
        {
            Description = description;
        }
        else
        {
            Description = desc + " | " + description;
        }
    } //	addDescription

    /// <summary>Gets the default locator (from the warehouse).</summary>
    /// <returns>Locator id, or <c>0</c>.</returns>
    public int GetM_Locator_ID()
    {
        if (m_M_Locator_ID != 0)
        {
            return m_M_Locator_ID;
        }

        //
        const string Sql = "SELECT M_Locator_ID FROM M_Locator "
                           + "WHERE M_Warehouse_ID=? AND IsActive='Y' ORDER BY IsDefault DESC, Created";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [M_Warehouse_ID], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_M_Locator_ID = reader.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "getM_Locator_ID", e);
        }

        //
        return m_M_Locator_ID;
    } //	getM_Locator_ID

    /// <summary>Sets processed and propagates it to the lines.</summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        if (GetID() == 0)
        {
            return;
        }

        var sql = "UPDATE S_TimeExpenseLine SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE S_TimeExpense_ID=" + S_TimeExpense_ID;
        var noLine = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        m_lines = null;
        s_log.Fine(processed + " - Lines=" + noLine);
    } //	setProcessed

    /// <summary>Gets the document info.</summary>
    /// <returns>Document info.</returns>
    public string? GetDocumentInfo()
    {
        return Msg.GetElement(GetCtx(), "S_TimeExpense_ID") + " " + DocumentNo;
    } //	getDocumentInfo

    /// <summary>Creates the PDF (returns the file path, which is <see langword="null"/> in this port).</summary>
    /// <returns>File path or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out), so
    /// no file is created; the ported contract returns the path.</remarks>
    public string? CreatePDF()
    {
        return null;
    } //	createPDF

    /// <summary>Processes the document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    } //	processIt

    /// <summary>Unlocks the document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        s_log.Info("unlockIt - " + ToString());
        Processing = "N";
        return true;
    } //	unlockIt

    /// <summary>Invalidates the document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        s_log.Info("invalidateIt - " + ToString());
        SetDocAction(DocActionInterface.ACTION_Prepare);
        return true;
    } //	invalidateIt

    /// <summary>Prepares the document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        s_log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Std Period open? - AP (Reimbursement) Invoice
        if (!MPeriod.IsOpen(GetCtx(), DateReport, MDocType.DOCBASETYPE_APInvoice, GetAD_Org_ID()))
        {
            m_processMsg = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        var lines = GetLines(false);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        var amt = 0m;
        foreach (var line in lines)
        {
            amt += GetLineApprovalAmt(line);
        }

        ApprovalAmt = amt;

        //	Invoiced but no BP
        foreach (var line in lines)
        {
            if (line.IsInvoiced == "Y" && line.C_BPartner_ID == 0)
            {
                m_processMsg = "@Line@ " + line.Line + ": Invoiced, but no Business Partner";
                return DocActionInterface.STATUS_Invalid;
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        if (!DocActionInterface.ACTION_Complete.Equals(GetDocAction()))
        {
            SetDocAction(DocActionInterface.ACTION_Complete);
        }

        return DocActionInterface.STATUS_InProgress;
    } //	prepareIt

    /// <summary>Approves the document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        s_log.Info("approveIt - " + ToString());
        IsApproved = "Y";
        return true;
    } //	approveIt

    /// <summary>Rejects the approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        s_log.Info("rejectIt - " + ToString());
        IsApproved = "N";
        return true;
    } //	rejectIt

    /// <summary>Completes the document.</summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (!DocActionInterface.STATUS_InProgress.Equals(status))
            {
                return status;
            }
        }

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        s_log.Info("completeIt - " + ToString());

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        //
        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_Close);
        return DocActionInterface.STATUS_Completed;
    } //	completeIt

    /// <summary>Voids the document (same as close).</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        s_log.Info("voidIt - " + ToString());

        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        if (!CloseIt())
        {
            return false;
        }

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    } //	voidIt

    /// <summary>Closes the document.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        s_log.Info("closeIt - " + ToString());
        // Before Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	Close Not delivered Qty
        //	setDocAction(DOCACTION_None);
        return true;
    } //	closeIt

    /// <summary>Reverses the document (correction).</summary>
    /// <returns>False (Java returns false).</returns>
    public bool ReverseCorrectIt()
    {
        s_log.Info("reverseCorrectIt - " + ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    } //	reverseCorrectionIt

    /// <summary>Reverses the document (accrual - none).</summary>
    /// <returns>False (Java returns false).</returns>
    public bool ReverseAccrualIt()
    {
        s_log.Info("reverseAccrualIt - " + ToString());
        // Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    } //	reverseAccrualIt

    /// <summary>Re-activates the document.</summary>
    /// <returns>False (Java returns false).</returns>
    public bool ReActivateIt()
    {
        s_log.Info("reActivateIt - " + ToString());
        // Before reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        // After reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	setProcessed(false);
        return false;
    } //	reActivateIt

    /// <summary>Gets the summary.</summary>
    /// <returns>Summary of the document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "ApprovalAmt")).Append('=').Append(ApprovalAmt)
            .Append(" (#").Append(GetLines(false).Length).Append(')');
        //	 - Description
        if (!global::Compiere.Util.Util.IsEmpty(Description))
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    } //	getSummary

    /// <summary>Gets the process message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return m_processMsg;
    } //	getProcessMsg

    /// <summary>Gets the document owner (responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        if (m_AD_User_ID != 0)
        {
            return m_AD_User_ID;
        }

        if (C_BPartner_ID != 0)
        {
            var users = MUser.GetOfBPartner(GetCtx(), C_BPartner_ID);
            if (users.Length > 0)
            {
                m_AD_User_ID = users[0].AD_User_ID;
                return m_AD_User_ID;
            }
        }

        return CreatedBy;
    } //	getDoc_User_ID

    /// <summary>Gets the document currency.</summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        var pl = MPriceList.Get(GetCtx(), M_PriceList_ID, Get_TrxName());
        return pl.C_Currency_ID;
    } //	getC_Currency_ID

    /// <summary>Whether the document status is complete or closed.</summary>
    /// <returns>True for CO, CL or RE.</returns>
    public bool IsComplete()
    {
        var ds = GetDocStatus();
        return DocActionInterface.STATUS_Completed.Equals(ds)
               || DocActionInterface.STATUS_Closed.Equals(ds)
               || DocActionInterface.STATUS_Reversed.Equals(ds);
    } //	isComplete

    /// <summary>
    /// Approval amount of a time+expense line (Java <c>MTimeExpenseLine.getApprovalAmt()</c>:
    /// <c>getQty().multiply(getConvertedAmt())</c>). <c>MTimeExpenseLine</c> is not ported, so the same computation is
    /// applied to the generated line row.
    /// </summary>
    /// <param name="line">Line.</param>
    /// <returns>Approval amount.</returns>
    private static decimal GetLineApprovalAmt(X_S_TimeExpenseLine line)
    {
        return (line.Qty ?? 0m) * (line.ConvertedAmt ?? 0m);
    }

    // ---------------------------------------------------------------- DocAction members
    // The generated Java base supplies these through PO/X_S_TimeExpense; the ported bases do not, so they are provided
    // here (same block as the MCash/MAllocationHdr ports).

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docActionValue">Document action.</param>
    public void SetDocAction(string? docActionValue) => DocAction = docActionValue;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the approval amount (DocAction contract).</summary>
    /// <returns>Approval amount.</returns>
    public decimal? GetApprovalAmt() => ApprovalAmt;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the value logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Transaction name (Java's <c>get_TrxName</c>).</summary>
    /// <returns>The transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
} //	MTimeExpense
