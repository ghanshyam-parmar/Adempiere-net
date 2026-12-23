using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Process;
using Compiere.Util;

// The generated X_GL_JournalBatch exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Journal Batch Model.
/// Port of <c>org.compiere.model.MJournalBatch</c>.
/// </summary>
/// <remarks>
/// Java to C# substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> with
/// <c>using</c> declarations instead of the Java try/finally close blocks; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>.</item>
/// <item><c>Env.ZERO</c> is written as <c>0m</c> (the ported <see cref="Env"/> declares no arithmetic constants).
/// The Java generated <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants are not emitted by the C# generator, so
/// <c>ACTION_*</c>/<c>STATUS_*</c> are used; <c>POSTINGTYPE_Actual</c>
/// is declared here with the Java value. <c>MPeriod.PERIODTYPE_AdjustmentPeriod</c> is missing from the ported
/// <see cref="MPeriod"/>, so it is declared here too; Java's <c>MPeriod.getPeriodType()</c> is the generated
/// <see cref="MPeriod"/>.<c>PeriodType</c> property.</item>
/// <item>The generated C# base emits getter-only properties for <c>DocumentNo</c>, <c>GL_JournalBatch_ID</c>,
/// <c>TotalCr</c> and <c>TotalDr</c>; those are written with protected <c>Set_ValueNoCheck</c> on this instance.
/// Writes to another instance that Java performs with the protected <c>set_ValueNoCheck</c> use the public
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>; writes to the <see cref="MJournal"/> columns that the generated
/// C# base exposes as getter-only also use <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</item>
/// <item>Java's <c>copyFrom(...)</c> becomes <see cref="CopyFrom"/>; because the generated C# base also declares a
/// <c>CopyFrom</c> property (the audit column of the same name), the static method hides it (Java has no name clash
/// because of its lower-case method name).</item>
/// <item>Java's <c>setClientOrg(int, int)</c> override only delegates to <c>PO.setClientOrg</c>; the ported
/// <see cref="PO.SetClientOrg(int, int)"/> is not virtual, so the redundant override is omitted.</item>
/// <item>Java's <c>IllegalArgumentException</c>/<c>IllegalStateException</c> are <see cref="ArgumentException"/>/
/// <see cref="InvalidOperationException"/>. Java's <c>serialVersionUID</c> has no C# counterpart. Java renders a
/// <see langword="null"/> string as <c>"null"</c> in concatenations, C# as an empty string; that only affects
/// log/summary text.</item>
/// </list>
/// Gaps (unported dependencies):
/// <list type="bullet">
/// <item><c>DB.getDocumentNo(...)</c> is not ported, so <see cref="SetDefiniteDocumentNo"/> keeps Java's overwrite-date
/// behavior but cannot assign the definite document number when <c>IsOverwriteSeqOnComplete</c> is set (a warning is
/// logged instead).</item>
/// <item><c>org.compiere.acct.Doc</c> (posting engine, <c>Doc_GLJournal</c>) is not ported. The ported
/// <see cref="DocumentEngine"/> validates the <c>Post</c> action and then throws
/// <see cref="NotSupportedException"/> where Java creates the posting document, so only the validation path remains.
/// The journal batch never posts while completing: it completes the journals through <see cref="MJournal"/>, whose
/// posting gap is documented there.</item>
/// <item>Java's <c>createPDF(File)</c> is commented out (always returns <see langword="null"/>) and
/// <see cref="CreatePDF"/> returns a path in the port, so no file is created and <c>null</c> is
/// returned.</item>
/// </list>
/// </remarks>
public class MJournalBatch : X_GL_JournalBatch, DocActionInterface
{
    /// <summary>Period type: adjustment period (<c>MPeriod.PERIODTYPE_AdjustmentPeriod</c> in Java).</summary>
    private const string PERIODTYPE_AdjustmentPeriod = "A";

    /// <summary>Posting type: actual.</summary>
    public const string POSTINGTYPE_Actual = "A";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MJournalBatch));

    /// <summary>Process Message.</summary>
    private string? m_processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Create new Journal Batch by copying.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="GL_JournalBatch_ID">Journal batch.</param>
    /// <param name="dateDoc">Date of the document date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Journal Batch.</returns>
    public new static MJournalBatch CopyFrom(IDictionary<string, object?> ctx, int GL_JournalBatch_ID,
        DateTime? dateDoc, string? trxName)
    {
        var from = new MJournalBatch(ctx, GL_JournalBatch_ID, trxName);
        if (from.GL_JournalBatch_ID == 0)
        {
            throw new ArgumentException("From Journal Batch not found GL_JournalBatch_ID=" + GL_JournalBatch_ID);
        }

        //
        var to = new MJournalBatch(ctx, 0, trxName);
        // Java: PO.copyValues(from, to, from.getAD_Client_ID(), from.getAD_Org_ID()); the ported PO.CopyValues never
        // copies client/org, so they are set afterwards like Java's overload does.
        PO.CopyValues(from, to);
        to.SetClientOrg(from.GetAD_Client_ID(), from.GetAD_Org_ID());
        to.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        to.Set_ValueOfColumn(COLUMNNAME_C_Period_ID, null);
        to.SetDateAcct(dateDoc);
        to.DateDoc = dateDoc;
        to.DocStatus = DocActionInterface.STATUS_Drafted;
        to.DocAction = DocActionInterface.ACTION_Complete;
        to.IsApproved = "N";
        to.Processed = "N";
        //
        to.SaveEx();

        if (to.CopyDetailsFrom(from) == 0)
        {
            throw new InvalidOperationException("Could not create Journal Batch Details");
        }

        return to;
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="GL_JournalBatch_ID">Id if 0 - create actual batch.</param>
    /// <param name="trxName">Transaction.</param>
    public MJournalBatch(IDictionary<string, object?> ctx, int GL_JournalBatch_ID, string? trxName = null)
        : base(ctx, GL_JournalBatch_ID, trxName)
    {
        if (GL_JournalBatch_ID == 0)
        {
            //	setGL_JournalBatch_ID (0);	PK
            //	setDescription (null);
            //	setDocumentNo (null);
            //	setC_DocType_ID (0);
            PostingType = POSTINGTYPE_Actual;
            DocAction = DocActionInterface.ACTION_Complete;
            DocStatus = DocActionInterface.STATUS_Drafted;
            Set_ValueNoCheck(COLUMNNAME_TotalCr, 0m); //	Env.ZERO
            Set_ValueNoCheck(COLUMNNAME_TotalDr, 0m); //	Env.ZERO
            Processed = "N";
            Processing = "N";
            IsApproved = "N";
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MJournalBatch(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Copy Constructor.
    /// Does not copy: Dates/Period.
    /// </summary>
    /// <param name="original">Original.</param>
    public MJournalBatch(MJournalBatch original)
        : this(original.GetCtx(), 0, original.Get_TrxName())
    {
        SetClientOrg(original);
        //
        //	C_AcctSchema_ID and GL_Budget_ID are not copied (Java comments them out).
        GL_Category_ID = original.GL_Category_ID;
        PostingType = original.PostingType;
        Description = original.Description;
        C_DocType_ID = original.C_DocType_ID;
        ControlAmt = original.ControlAmt;
        //
        C_Currency_ID = original.C_Currency_ID;
        //	C_ConversionType_ID and CurrencyRate are not copied (Java comments them out).
        //	DateDoc, DateAcct and C_Period_ID are not copied (Java comments them out).
    }

    /// <summary>
    /// Set Accounting Date.
    /// Set also Period if not set earlier.
    /// </summary>
    /// <param name="DateAcct">Date.</param>
    public void SetDateAcct(DateTime? DateAcct)
    {
        this.DateAcct = DateAcct;
        if (DateAcct is null)
        {
            return;
        }

        if (C_Period_ID != 0)
        {
            return;
        }

        var c_Period_ID = MPeriod.GetC_Period_ID(GetCtx(), DateAcct, AD_Org_ID);
        if (c_Period_ID == 0)
        {
            Log.Warning("Period not found");
        }
        else
        {
            C_Period_ID = c_Period_ID;
        }
    }

    /// <summary>Get Journal Lines.</summary>
    /// <param name="requery">Requery (ignored by the Java implementation as well).</param>
    /// <returns>Array of journals.</returns>
    public MJournal[] GetJournals(bool requery)
    {
        var list = new List<MJournal>();
        const string Sql = "SELECT * FROM GL_Journal WHERE GL_JournalBatch_ID=? ORDER BY DocumentNo";
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, new object?[] { GL_JournalBatch_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MJournal(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        //
        return [.. list];
    }

    /// <summary>Copy Journal/Lines from other Journal Batch.</summary>
    /// <param name="jb">Journal Batch.</param>
    /// <returns>Number of journals + lines copied.</returns>
    public int CopyDetailsFrom(MJournalBatch? jb)
    {
        if (Processed == "Y" || jb is null)
        {
            return 0;
        }

        var count = 0;
        var lineCount = 0;
        var fromJournals = jb.GetJournals(false);
        for (var i = 0; i < fromJournals.Length; i++)
        {
            var toJournal = new MJournal(GetCtx(), 0, jb.Get_TrxName());
            // Java: PO.copyValues(fromJournals[i], toJournal, getAD_Client_ID(), getAD_Org_ID()).
            PO.CopyValues(fromJournals[i], toJournal);
            toJournal.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            toJournal.SetGL_JournalBatch_ID(GL_JournalBatch_ID);
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_DocumentNo, null); //	create new
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_C_Period_ID, null);
            toJournal.DateDoc = DateDoc; //	dates from this Batch
            toJournal.SetDateAcct(DateAcct);
            toJournal.DocStatus = DocActionInterface.STATUS_Drafted;
            toJournal.DocAction = DocActionInterface.ACTION_Complete;
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_TotalCr, 0m); //	Env.ZERO
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_TotalDr, 0m); //	Env.ZERO
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_IsApproved, "N");
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_IsPrinted, "N");
            toJournal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_Posted, "N");
            toJournal.Processed = "N";
            if (toJournal.Save())
            {
                count++;
                lineCount += toJournal.CopyLinesFrom(fromJournals[i], DateAcct, 'x');
            }
        }

        if (fromJournals.Length != count)
        {
            Log.Log(LogLevel.Severe, "Line difference - Journals=" + fromJournals.Length + " <> Saved=" + count);
        }

        return count + lineCount;
    }

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMessage = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        Log.Info("invalidateIt - " + ToString());
        return true;
    }

    /// <summary>Prepare Document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        var currentPeriod = MPeriod.Get(GetCtx(), C_Period_ID)!;
        if (PERIODTYPE_AdjustmentPeriod.Equals(currentPeriod.PeriodType))
        {
            var open = currentPeriod.IsOpen(docType.DocBaseType, DateAcct);
            if (!open)
            {
                Log.Warning(currentPeriod.Name + ": Not open for " + docType.DocBaseType + " (" + DateAcct + ")");
                m_processMessage = "@PeriodClosed@";
                return DocActionInterface.STATUS_Invalid;
            }
        }
        else if (!MPeriod.IsOpen(GetCtx(), DateAcct, docType.DocBaseType, AD_Org_ID, Get_TrxName())) //	Std Period open?
        {
            m_processMessage = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts & prepare them
        var journals = GetJournals(false);
        if (journals.Length == 0)
        {
            m_processMessage = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        var totalDr = 0m;
        var totalCr = 0m;
        foreach (var journal in journals)
        {
            if (journal.IsActive != "Y")
            {
                continue;
            }

            //	Prepare if not closed
            if (DocActionInterface.STATUS_Closed.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Voided.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Reversed.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Completed.Equals(journal.DocStatus))
            {
                // Java has an empty statement here.
            }
            else
            {
                var status = journal.PrepareIt();
                if (!DocActionInterface.STATUS_InProgress.Equals(status))
                {
                    journal.DocStatus = status;
                    journal.SaveEx();
                    m_processMessage = journal.GetProcessMsg();
                    return status;
                }

                journal.DocStatus = DocActionInterface.STATUS_InProgress;
                journal.SaveEx();
            }

            //
            totalDr += journal.TotalDr ?? 0m;
            totalCr += journal.TotalCr ?? 0m;
        }

        Set_ValueNoCheck(COLUMNNAME_TotalDr, totalDr);
        Set_ValueNoCheck(COLUMNNAME_TotalCr, totalCr);

        //	Control Amount
        if ((ControlAmt ?? 0m) != 0m
            && ControlAmt != (TotalDr ?? 0m))
        {
            m_processMessage = "@ControlAmtError@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	 Bug 1353695 Currency Rate and COnbversion Type should get copied from journal to lines
        foreach (var journal in journals)
        {
            var journalLines = journal.GetLines(true);
            if (journal.CurrencyRate is { } rate && rate != 0m)
            {
                foreach (var journalLine in journalLines)
                {
                    journalLine.SetCurrencyRate(rate);
                    journalLine.SaveEx();
                }
            }

            if (journal.C_ConversionType_ID > 0)
            {
                foreach (var journalLine in journalLines)
                {
                    journalLine.C_ConversionType_ID = journal.C_ConversionType_ID;
                    journalLine.SaveEx();
                }
            }
        }

        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        m_justPrepared = true;
        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        Log.Info("approveIt - " + ToString());
        IsApproved = "Y";
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        IsApproved = "N";
        return true;
    }

    /// <summary>Complete Document.</summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        Log.Info("completeIt - " + ToString());
        //	Re-Check
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (!DocActionInterface.STATUS_InProgress.Equals(status))
            {
                return status;
            }
        }

        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        ApproveIt();

        //	Add up Amounts & complete them
        var journals = GetJournals(true);
        var TotalDr = 0m;
        var TotalCr = 0m;
        for (var i = 0; i < journals.Length; i++)
        {
            var journal = journals[i];
            if (journal.IsActive != "Y")
            {
                journal.SetProcessed(true);
                journal.DocStatus = DocActionInterface.STATUS_Voided;
                journal.DocAction = DocActionInterface.ACTION_None;
                journal.SaveEx();
                continue;
            }

            //	Complete if not closed
            if (DocActionInterface.STATUS_Closed.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Voided.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Reversed.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Completed.Equals(journal.DocStatus))
            {
                // Java has an empty statement here.
            }
            else
            {
                journal.ProcessIt(DocActionInterface.ACTION_Complete);
                journal.SaveEx();
                if (!DocActionInterface.STATUS_Completed.Equals(journal.DocStatus))
                {
                    m_processMessage = journal.GetProcessMsg();
                    return journal.DocStatus;
                }
            }

            //
            TotalDr += journal.TotalDr ?? 0m;
            TotalCr += journal.TotalCr ?? 0m;
        }

        Set_ValueNoCheck(COLUMNNAME_TotalDr, TotalDr);
        Set_ValueNoCheck(COLUMNNAME_TotalCr, TotalCr);

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMessage = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        // Set the definite document number after completed (if needed)
        SetDefiniteDocumentNo();

        //
        Processed = "Y";
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Set the definite document number after completed.</summary>
    private void SetDefiniteDocumentNo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        if (dt.IsOverwriteDateOnComplete == "Y")
        {
            DateDoc = DateTime.Now;
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            // Gap: DB.getDocumentNo(C_DocType_ID, trxName, true, this) is not ported (see the type remarks);
            // Java assigns the document number value here.
            Log.Warning("SetDefiniteDocumentNo - document number assignment is not ported");
        }
    }

    /// <summary>Void Document.</summary>
    /// <returns>False.</returns>
    public bool VoidIt()
    {
        Log.Info("voidIt - " + ToString());
        // Before Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        // After Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Close Document.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        Log.Info("closeIt - " + ToString());
        // Before Close
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMessage is not null)
        {
            return false;
        }

        var journals = GetJournals(true);
        for (var i = 0; i < journals.Length; i++)
        {
            var journal = journals[i];
            if (journal.IsActive != "Y" && journal.Processed != "Y")
            {
                journal.SetProcessed(true);
                journal.DocStatus = DocActionInterface.STATUS_Voided;
                journal.DocAction = DocActionInterface.ACTION_None;
                journal.SaveEx();
                continue;
            }

            if (DocActionInterface.STATUS_Drafted.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_InProgress.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Invalid.Equals(journal.DocStatus))
            {
                m_processMessage = "Journal not Completed: " + journal.GetSummary();
                return false;
            }

            //	Close if not closed
            if (DocActionInterface.STATUS_Closed.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Voided.Equals(journal.DocStatus)
                || DocActionInterface.STATUS_Reversed.Equals(journal.DocStatus))
            {
                // Java has an empty statement here.
            }
            else
            {
                if (!journal.CloseIt())
                {
                    m_processMessage = "Cannot close: " + journal.GetSummary();
                    return false;
                }

                journal.SaveEx();
            }
        }

        // After Close
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reverse Correction.
    /// As if nothing happened - same date.
    /// </summary>
    /// <returns>True if success.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info("reverseCorrectIt - " + ToString());
        // Before reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        var isOk = ReverseBatch(false);
        if (!isOk)
        {
            return false;
        }

        // After reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        //
        return true;
    }

    /// <summary>Reverse Journal Batch.</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>True if success.</returns>
    private bool ReverseBatch(bool isAccrual)
    {
        var journals = GetJournals(true);
        //	check prerequisites
        foreach (var journal in journals)
        {
            if (journal.IsActive != "Y")
            {
                continue;
            }

            //	All need to be closed/Completed
            if (DocActionInterface.STATUS_Completed.Equals(journal.DocStatus))
            {
                // Java has an empty statement here.
            }
            else
            {
                m_processMessage = "All Journals need to be Completed: " + journal.GetSummary();
                return false;
            }
        }

        //	Reverse it
        var reverse = new MJournalBatch(this);
        if (isAccrual)
        {
            reverse.Set_ValueOfColumn(COLUMNNAME_C_Period_ID, null); //	setC_Period_ID(0)
            reverse.DateDoc = DateTime.Now;
            reverse.SetDateAcct(reverse.DateDoc);
        }
        else
        {
            reverse.DateDoc = DateDoc;
            reverse.Set_ValueOfColumn(COLUMNNAME_C_Period_ID, C_Period_ID < 1 ? null : C_Period_ID);
            reverse.SetDateAcct(DateAcct);
        }

        reverse.AddDescription("** (->" + DocumentNo + ") **");
        //[ 1948157  ]
        reverse.Reversal_ID = GL_JournalBatch_ID;
        reverse.ControlAmt = -(ControlAmt ?? 0m);
        reverse.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        //	Set Document No from flag
        if (docType.IsCopyDocNoOnReversal == "Y")
        {
            reverse.Set_ValueOfColumn(COLUMNNAME_DocumentNo, DocumentNo + Msg.GetMsg(reverse.GetCtx(), "^"));
        }

        reverse.SaveEx();
        //

        //	Reverse Journals
        for (var i = 0; i < journals.Length; i++)
        {
            var journal = journals[i];
            if (journal.IsActive != "Y")
            {
                continue;
            }

            if (isAccrual)
            {
                if (journal.ReverseAccrualIt(reverse.GL_JournalBatch_ID) is null)
                {
                    m_processMessage = "Could not reverse " + journal;
                    return false;
                }
            }
            else
            {
                if (journal.ReverseCorrectIt(reverse.GL_JournalBatch_ID) is null)
                {
                    m_processMessage = "Could not reverse " + journal;
                    return false;
                }
            }

            //	Save if is ok
            journal.SaveEx();
        }

        //[ 1948157  ]
        reverse.DocAction = DocActionInterface.ACTION_None;
        reverse.DocStatus = DocActionInterface.STATUS_Reversed;
        reverse.Processed = "Y";
        reverse.SaveEx();
        AddDescription("** (" + reverse.DocumentNo + "<-) **");
        //
        Reversal_ID = reverse.GL_JournalBatch_ID;
        DocAction = DocActionInterface.ACTION_None;
        SaveEx();
        //	Is Ok
        return true;
    }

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
    }

    /// <summary>
    /// Reverse Accrual.
    /// Flip Dr/Cr - Use Today's date.
    /// </summary>
    /// <returns>True if success.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info("reverseAccrualIt - " + ToString());
        // Before reverseAccrual
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        var isOk = ReverseBatch(true);
        if (!isOk)
        {
            return false;
        }

        // After reverseAccrual
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Re-activate - same as reverse correct.</summary>
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        Log.Info("reActivateIt - " + ToString());

        // Before reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        foreach (var journal in GetJournals(true))
        {
            if (DocActionInterface.STATUS_Completed.Equals(journal.DocStatus))
            {
                if (journal.ProcessIt(DocActionInterface.ACTION_ReActivate))
                {
                    journal.SaveEx();
                }
                else
                {
                    throw new AdempiereException(journal.GetProcessMsg());
                }
            }
        }

        Processed = "N";
        DocAction = DocActionInterface.ACTION_Complete;

        // After reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "TotalDr")).Append('=').Append(TotalDr)
            .Append(' ')
            .Append(Msg.Translate(GetCtx(), "TotalCR")).Append('=').Append(TotalCr)
            .Append(" (#").Append(GetJournals(false).Length).Append(')');
        //	 - Description
        if (!global::Compiere.Util.Util.IsEmpty(Description))
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        return "MJournalBatch[" + GetID() + "," + Description
               + ",DR=" + TotalDr
               + ",CR=" + TotalCr
               + "]";
    }

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + DocumentNo;
    }

    /// <summary>Create PDF.</summary>
    /// <returns>File path or null.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body is commented out and always returns <see langword="null"/>; the
    /// ported <see cref="CreatePDF"/> returns a path, so no file is created here.</remarks>
    public string? CreatePDF()
    {
        //	ReportEngine is not ported; Java's createPDF(File) returns null anyway.
        return null;
    }

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return m_processMessage;
    }

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID (Created By).</returns>
    public int GetDoc_User_ID()
    {
        return CreatedBy;
    }

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>DR amount.</returns>
    public decimal? GetApprovalAmt()
    {
        return TotalDr;
    }

    // ---------------------------------------------------------------- Java inherited / generated members
    // The members below exist on the Java PO/X_GL_JournalBatch base classes but not on the ported C# bases; they are
    // required by the ported DocAction interface.

    /// <summary>The document status (Java <c>PO.getDocStatus</c>).</summary>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document status (Java <c>PO.setDocStatus</c>).</summary>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>The document action (Java <c>PO.getDocAction</c>).</summary>
    public string? GetDocAction() => DocAction;

    /// <summary>The document number.</summary>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>The currency.</summary>
    public int GetC_Currency_ID() => C_Currency_ID;

    /// <summary>The AD_Table_ID.</summary>
    public int GetTableID() => Get_Table_ID();

    /// <summary>The logger.</summary>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>The transaction name (Java <c>PO.get_TrxName</c>).</summary>
    public string? GetTrxName() => Get_TrxName();
}
