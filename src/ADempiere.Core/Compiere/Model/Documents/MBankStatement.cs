using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_BankStatement exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Bank Statement Model.
/// Port of <c>org.compiere.model.MBankStatement</c> (770 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>Env.ZERO</c> -&gt; <c>0m</c>; <c>System.currentTimeMillis()</c> -&gt; <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The Java generated <c>X_C_BankStatement</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are
/// not emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. The bank-statement document base type (Java <c>MDocType.DOCBASETYPE_BankStatement</c>, also used by
/// <c>MPeriodControl</c>) is declared here with the Java value because the generator does not emit reference-list
/// constants.</description></item>
/// <item><description><c>MBankStatementLine</c> is not ported: its rows are loaded through <see cref="Query"/> as the
/// generated <see cref="X_C_BankStatementLine"/> (same table and <c>Line</c> order as <c>MBankStatement.getLines</c>).
/// The generated <c>StmtAmt</c>/<c>TrxAmt</c>/<c>ChargeAmt</c>/<c>InterestAmt</c>/<c>C_Payment_ID</c>/<c>DateAcct</c>/
/// <c>ReferenceNo</c>/<c>Memo</c>/<c>EftCheckNo</c>/<c>EftMemo</c> properties replace the model getters, and Java's
/// <c>MBankStatementLine.addDescription</c> is applied to the generated row by <see cref="AddLineDescription"/>
/// (same " | " join; no new model class is created).</description></item>
/// <item><description><c>MBankAccount</c> is not ported: the same <c>C_BankAccount</c> row is loaded with the generated
/// <see cref="X_C_BankAccount"/> (<see cref="GetBankAccount"/>), whose <c>CurrentBalance</c> property replaces
/// <c>MBankAccount.getCurrentBalance</c>/<c>setCurrentBalance</c>, and the bank name used by
/// <c>getDocumentInfo</c> (Java <c>MBankAccount.getName</c> = bank name + account no) is composed from
/// <see cref="MBank.Get"/> and the account number. The <c>MBankAccount</c> parent constructors are therefore ported
/// against <see cref="X_C_BankAccount"/>. <c>setProcessed(boolean)</c> is exposed as <see cref="SetProcessed"/>
/// because the generated <c>Processed</c> property setter cannot be overridden; the generated getter-only
/// <c>C_DocType_ID</c> is written through <see cref="SetC_DocType_ID"/>.</description></item>
/// <item><description><c>java.util.Optional</c>/<c>java.util.stream</c> pipelines (default doc type, lines without
/// payment reference) are written as plain loops with the same order of effects. The generated Java
/// <c>Timestamp.toString()</c> used for the default statement name has no <see cref="DateTime"/> counterpart; the
/// invariant-culture rendering is used instead (documented deviation).</description></item>
/// <item><description><c>createPDF()</c>/<c>createPDF(File)</c> return a file in Java, but the Java
/// <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out); the ported
/// <see cref="DocActionInterface"/> contract returns the PDF path, so <see cref="CreatePDF"/> returns
/// <see langword="null"/> without creating a file. <c>serialVersionUID</c> is omitted.</description></item>
/// </list>
/// <para>Gaps (unported dependencies):</para>
/// <list type="bullet">
/// <item><description><c>MBankStatement.addPayment(MPayment)</c> is omitted: it needs <c>MBankStatementLine</c>
/// (<c>new MBankStatementLine(statement)</c> and its <c>setPayment(MPayment)</c>, which derives the line's partner,
/// invoice, currency and statement amounts from the payment). Re-implementing that line model here would invent the
/// absent class, and no ported caller invokes it (<c>MPayment</c>'s cash-journal booking is already documented as a
/// gap).</description></item>
/// <item><description><c>MBankStatementLine</c>'s own before-save logic (statement-line date/amount derivation and
/// automatic bank-statement assignment) is not reproduced; this class only reads/writes the generated columns it
/// needs.</description></item>
/// </list>
/// </remarks>
public sealed class MBankStatement : X_C_BankStatement, DocActionInterface
{
    /// <summary>Document base type of a bank statement (Java <c>MDocType.DOCBASETYPE_BankStatement</c>).</summary>
    private const string DOCBASETYPE_BankStatement = "CMB";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBankStatement));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBankStatementId">Id (0 creates a new statement).</param>
    /// <param name="trxName">Transaction.</param>
    public MBankStatement(IDictionary<string, object?> ctx, int cBankStatementId, string? trxName)
        : base(ctx, cBankStatementId, trxName)
    {
        if (cBankStatementId == 0)
        {
            //	setC_BankAccount_ID (0);	//	parent
            StatementDate = DateTime.Now; // @Date@
            DocAction = DocActionInterface.ACTION_Complete; // CO
            DocStatus = DocActionInterface.STATUS_Drafted; // DR
            BeginningBalance = 0m; //	Env.ZERO
            StatementDifference = 0m; //	Env.ZERO
            EndingBalance = 0m; //	Env.ZERO
            IsApproved = "N";
            IsManual = "Y";
            Posted = "N";
            Processed = "N"; //	super.setProcessed (false)
        }
    }	//	MBankStatement

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MBankStatement(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MBankStatement

    /// <summary>Parent Constructor.</summary>
    /// <param name="account">Bank account (generated row; <c>MBankAccount</c> is not ported).</param>
    /// <param name="isManual">Manual statement.</param>
    public MBankStatement(X_C_BankAccount account, bool isManual)
        : this(account.GetCtx(), 0, account.Get_TrxName())
    {
        SetClientOrg(account);
        C_BankAccount_ID = account.C_BankAccount_ID;
        var statementDate = DateTime.Now;
        StatementDate = statementDate;
        BeginningBalance = account.CurrentBalance;
        //	Java: setStatementDate(new Timestamp(...)); setName(getStatementDate().toString());
        //	Timestamp.toString has no DateTime counterpart; the invariant-culture rendering is used instead.
        Name = statementDate.ToString(CultureInfo.InvariantCulture);
        IsManual = isManual ? "Y" : "N";
    }	//	MBankStatement

    /// <summary>Create a new Bank Statement.</summary>
    /// <param name="account">Bank account (generated row; <c>MBankAccount</c> is not ported).</param>
    public MBankStatement(X_C_BankAccount account)
        : this(account, false)
    {
    }	//	MBankStatement

    /// <summary>Lines.</summary>
    private X_C_BankStatementLine[]? m_lines;

    /// <summary>Get Bank Statement Lines.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Line array.</returns>
    public X_C_BankStatementLine[] GetLines(bool requery)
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
        const string WhereClause = "C_BankStatement_ID=?";
        var list = new Query(GetCtx(), I_C_BankStatementLine.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_BankStatement_ID)
            .SetOrderBy("Line")
            .List<X_C_BankStatementLine>();
        return [.. list];
    }	//	getLines

    /// <summary>Add to Description.</summary>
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
    }	//	addDescription

    /// <summary>
    /// Java <c>MBankStatementLine.addDescription</c> applied to the generated row (the line model is not ported).
    /// </summary>
    /// <param name="line">Statement line.</param>
    /// <param name="description">Text.</param>
    private static void AddLineDescription(X_C_BankStatementLine line, string description)
    {
        var desc = line.Description;
        if (desc is null)
        {
            line.Description = description;
        }
        else
        {
            line.Description = desc + " | " + description;
        }
    }

    /// <summary>Set Processed. Propagate to Lines/Taxes.</summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        if (GetID() == 0)
        {
            return;
        }

        var sql = "UPDATE C_BankStatementLine SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE C_BankStatement_ID=" + C_BankStatement_ID;
        var noLine = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        m_lines = null;
        s_log.Fine("setProcessed - " + processed + " - Lines=" + noLine);
    }	//	setProcessed

    /// <summary>Get Bank Account.</summary>
    /// <returns>Bank account.</returns>
    /// <remarks>Java returns <c>MBankAccount</c>, which is not ported; the same row is returned as the generated
    /// <see cref="X_C_BankAccount"/>.</remarks>
    public X_C_BankAccount GetBankAccount()
    {
        return new X_C_BankAccount(GetCtx(), C_BankAccount_ID, Get_TrxName());
    }	//	getBankAccount

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        //	Java: MBankAccount.getName() = bank name + " " + account no.
        var bankAccount = GetBankAccount();
        var bank = MBank.Get(GetCtx(), bankAccount.C_Bank_ID);
        return bank.Name + " " + bankAccount.AccountNo + " " + GetDocumentNo();
    }	//	getDocumentInfo

    /// <summary>Create PDF.</summary>
    /// <returns>File path or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out), so
    /// no file is created; the ported contract returns the path.</remarks>
    public string? CreatePDF()
    {
        return null;
    }	//	createPDF

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>Whether the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_DocType_ID <= 0)
        {
            //	Java: stream of MDocType.getOfDocBaseType(...) sorted by isDefault descending, then findFirst.
            MDocType? defaultDocType = null;
            MDocType? firstDocType = null;
            foreach (var docType in MDocType.GetOfDocBaseType(GetCtx(), DOCBASETYPE_BankStatement))
            {
                firstDocType ??= docType;
                if (docType.IsDefault == "Y")
                {
                    defaultDocType = docType;
                    break;
                }
            }

            var selectedDocType = defaultDocType ?? firstDocType;
            if (selectedDocType is not null)
            {
                SetC_DocType_ID(selectedDocType.C_DocType_ID);
            }

            if (C_DocType_ID <= 0)
            {
                throw new AdempiereException("@C_DocType_ID@ @FillMandatory@");
            }
        }

        if (Processed != "Y" && (BeginningBalance ?? 0m) == 0m)
        {
            //	Java: MBankAccount ba = getBankAccount(); ba.load(get_TrxName()); the generated row is loaded by its
            //	constructor, so no additional Load call is needed.
            var ba = GetBankAccount();
            BeginningBalance = ba.CurrentBalance;
        }

        EndingBalance = (BeginningBalance ?? 0m) + (StatementDifference ?? 0m);
        return true;
    }	//	beforeSave

    /// <summary>After Save.</summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>True if it can be saved.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (global::Compiere.Util.Util.IsEmpty(DocumentNo))
        {
            DocumentNo = C_BankStatement_ID.ToString(CultureInfo.InvariantCulture);
            SaveEx();
        }

        return true;
    }

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }	//	processIt

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        s_log.Info("unlockIt - " + ToString());
        Processing = "N";
        return true;
    }	//	unlockIt

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        s_log.Info("invalidateIt - " + ToString());
        DocAction = DocActionInterface.ACTION_Prepare;
        return true;
    }	//	invalidateIt

    /// <summary>Prepare Document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        s_log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Std Period open?
        MPeriod.TestPeriodOpen(GetCtx(), StatementDate, DOCBASETYPE_BankStatement, AD_Org_ID);
        var lines = GetLines(true);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Lines
        var total = 0m; //	Env.ZERO
        var minDate = StatementDate;
        var maxDate = minDate;
        foreach (var line in lines)
        {
            total += line.StmtAmt ?? 0m;
            if (line.DateAcct < minDate)
            {
                minDate = line.DateAcct;
            }

            if (line.DateAcct > maxDate)
            {
                maxDate = line.DateAcct;
            }
        }

        StatementDifference = total;
        EndingBalance = (BeginningBalance ?? 0m) + total;
        MPeriod.TestPeriodOpen(GetCtx(), minDate, DOCBASETYPE_BankStatement, 0);
        MPeriod.TestPeriodOpen(GetCtx(), maxDate, DOCBASETYPE_BankStatement, 0);

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        if (!DocActionInterface.ACTION_Complete.Equals(DocAction))
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }	//	prepareIt

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        s_log.Info("approveIt - " + ToString());
        IsApproved = "Y";
        return true;
    }	//	approveIt

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        s_log.Info("rejectIt - " + ToString());
        IsApproved = "N";
        return true;
    }	//	rejectIt

    /// <summary>Complete Document.</summary>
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
        var linesWithoutReference = new StringBuilder();
        foreach (var statementLine in GetLines(true))
        {
            if (statementLine.C_Payment_ID != 0)
            {
                continue;
            }

            if (linesWithoutReference.Length > 0)
            {
                linesWithoutReference.Append(Env.NL);
            }

            //	Add
            var displayValue = new StringBuilder();
            displayValue.Append(statementLine.Line);
            //	Reference No
            if (!global::Compiere.Util.Util.IsEmpty(statementLine.ReferenceNo))
            {
                displayValue.Append(" - @ReferenceNo@: ").Append(statementLine.ReferenceNo);
            }

            //	Memo
            if (!global::Compiere.Util.Util.IsEmpty(statementLine.Memo))
            {
                displayValue.Append(" - @Memo@: ").Append(statementLine.Memo);
            }

            //	EFT Check No
            if (!global::Compiere.Util.Util.IsEmpty(statementLine.EftCheckNo))
            {
                displayValue.Append(" - @EftCheckNo@: ").Append(statementLine.EftCheckNo);
            }

            if (!global::Compiere.Util.Util.IsEmpty(statementLine.EftMemo))
            {
                displayValue.Append(" - @EftMemo@: ").Append(statementLine.EftMemo);
            }

            //	Add amount
            if ((statementLine.TrxAmt ?? 0m) != 0m)
            {
                displayValue.Append(" - @TrxAmt@: ")
                    .Append(DisplayType.GetNumberFormat(DisplayType.Amount).Format(statementLine.TrxAmt ?? 0m));
            }

            if ((statementLine.ChargeAmt ?? 0m) != 0m)
            {
                displayValue.Append(" - @ChargeAmt@: ")
                    .Append(DisplayType.GetNumberFormat(DisplayType.Amount).Format(statementLine.ChargeAmt ?? 0m));
            }

            if ((statementLine.InterestAmt ?? 0m) != 0m)
            {
                displayValue.Append(" - @InterestAmt@: ")
                    .Append(DisplayType.GetNumberFormat(DisplayType.Amount).Format(statementLine.InterestAmt ?? 0m));
            }

            //	Add info
            linesWithoutReference.Append(displayValue);
        }

        //	Validate
        if (linesWithoutReference.Length > 0)
        {
            throw new AdempiereException("@Error@" + Env.NL + " @C_Payment_ID@ @NotFound@ " + Env.NL
                                         + linesWithoutReference);
        }

        //	Set Payment reconciled
        var lines = GetLines(false);
        foreach (var line in lines)
        {
            if (line.C_Payment_ID != 0)
            {
                var payment = new MPayment(GetCtx(), line.C_Payment_ID, Get_TrxName());
                payment.IsReconciled = "Y";
                payment.Save(Get_TrxName());
            }
        }

        //	Update Bank Account
        var ba = GetBankAccount();
        //BF 1933645
        ba.CurrentBalance = (ba.CurrentBalance ?? 0m) + (StatementDifference ?? 0m);
        ba.Save(Get_TrxName());

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        //
        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }	//	completeIt

    /// <summary>Void Document.</summary>
    /// <returns>False.</returns>
    public bool VoidIt()
    {
        s_log.Info(ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed.Equals(DocStatus)
            || DocActionInterface.STATUS_Reversed.Equals(DocStatus)
            || DocActionInterface.STATUS_Voided.Equals(DocStatus))
        {
            m_processMsg = "Document Closed: " + DocStatus;
            DocAction = DocActionInterface.ACTION_None;
            return false;
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted.Equals(DocStatus)
            || DocActionInterface.STATUS_Invalid.Equals(DocStatus)
            || DocActionInterface.STATUS_InProgress.Equals(DocStatus)
            || DocActionInterface.STATUS_Approved.Equals(DocStatus)
            || DocActionInterface.STATUS_NotApproved.Equals(DocStatus))
        {
            //	Java has an empty statement here.
        }
        //	Std Period open?
        else
        {
            MPeriod.TestPeriodOpen(GetCtx(), StatementDate, DOCBASETYPE_BankStatement, AD_Org_ID);
            MFactAcct.DeleteEx(Table_ID, C_BankStatement_ID, Get_TrxName());
        }

        //Added Lines by AZ Goodwill
        //Restore Bank Account Balance
        if (Processed == "Y")
        {
            var bankAccount = GetBankAccount();
            bankAccount.CurrentBalance = (bankAccount.CurrentBalance ?? 0m) - (StatementDifference ?? 0m);
            bankAccount.SaveEx();
        }
        //End of Added Lines

        //	Set lines to 0
        var lines = GetLines(true);
        foreach (var line in lines)
        {
            if ((line.StmtAmt ?? 0m) != 0m)
            {
                var description = Msg.GetMsg(GetCtx(), "Voided") + " ("
                                  + Msg.Translate(GetCtx(), "StmtAmt") + "=" + line.StmtAmt;
                if ((line.TrxAmt ?? 0m) != 0m)
                {
                    description += ", " + Msg.Translate(GetCtx(), "TrxAmt") + "=" + line.TrxAmt;
                }

                if ((line.ChargeAmt ?? 0m) != 0m)
                {
                    description += ", " + Msg.Translate(GetCtx(), "ChargeAmt") + "=" + line.ChargeAmt;
                }

                if ((line.InterestAmt ?? 0m) != 0m)
                {
                    description += ", " + Msg.Translate(GetCtx(), "InterestAmt") + "=" + line.InterestAmt;
                }

                description += ")";
                AddLineDescription(line, description);
                //
                line.StmtAmt = 0m; //	Env.ZERO
                line.TrxAmt = 0m; //	Env.ZERO
                line.ChargeAmt = 0m; //	Env.ZERO
                line.InterestAmt = 0m; //	Env.ZERO
                if (line.C_Payment_ID != 0)
                {
                    var payment = new MPayment(GetCtx(), line.C_Payment_ID, Get_TrxName());
                    payment.IsReconciled = "N";
                    payment.SaveEx();
                    line.C_Payment_ID = 0;
                }

                line.SaveEx();
            }
        }

        AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
        StatementDifference = 0m; //	Env.ZERO

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }	//	voidIt

    /// <summary>Close Document.</summary>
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

        DocAction = DocActionInterface.ACTION_None;

        // After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    }	//	closeIt

    /// <summary>Reverse Correction.</summary>
    /// <returns>False.</returns>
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
    }	//	reverseCorrectionIt

    /// <summary>Reverse Accrual.</summary>
    /// <returns>False.</returns>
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
    }	//	reverseAccrualIt

    /// <summary>Re-activate.</summary>
    /// <returns>False.</returns>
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

        return false;
    }	//	reActivateIt

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(Name);
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "StatementDifference")).Append('=').Append(StatementDifference)
            .Append(" (#").Append(GetLines(false).Length).Append(')');
        //	 - Description
        if (!global::Compiere.Util.Util.IsEmpty(Description))
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }	//	getSummary

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return m_processMsg;
    }	//	getProcessMsg

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        return UpdatedBy;
    }	//	getDoc_User_ID

    /// <summary>Get Document Approval Amount. Statement Difference.</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt()
    {
        return StatementDifference;
    }	//	getApprovalAmt

    /// <summary>Get Document Currency.</summary>
    /// <returns><c>C_Currency_ID</c>, always 0 as in Java (the method body is commented out there).</returns>
    public int GetC_Currency_ID()
    {
        //	MPriceList pl = MPriceList.get(getCtx(), getM_PriceList_ID());
        //	return pl.getC_Currency_ID();
        return 0;
    }	//	getC_Currency_ID

    /// <summary>Document Status is Complete or Closed.</summary>
    /// <returns>True if CO, CL or RE.</returns>
    public bool IsComplete()
    {
        var ds = DocStatus;
        return DocActionInterface.STATUS_Completed.Equals(ds)
               || DocActionInterface.STATUS_Closed.Equals(ds)
               || DocActionInterface.STATUS_Reversed.Equals(ds);
    }	//	isComplete

    // ---------------------------------------------------------------- generated-setter equivalents
    // The generated C# base exposes C_DocType_ID as a getter-only property; Java's generated setter writes the column
    // directly, so the equivalent below uses set_ValueNoCheck on this instance.

    /// <summary>Sets the document type (Java generated <c>setC_DocType_ID</c>).</summary>
    /// <param name="cDocTypeId">Document type id.</param>
    public void SetC_DocType_ID(int cDocTypeId) => Set_ValueNoCheck(COLUMNNAME_C_DocType_ID, cDocTypeId);

    // ---------------------------------------------------------------- DocAction members
    // The generated Java base supplies these through PO/X_C_BankStatement; the ported bases do not, so they are
    // provided here (same block as the MAllocationHdr/MPayment ports).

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

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the value logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
}
