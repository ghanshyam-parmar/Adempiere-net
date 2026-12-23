using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using Compiere.Util;

// The generated X_GL_Journal exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// GL Journal Model.
/// Port of <c>org.compiere.model.MJournal</c>.
/// </summary>
/// <remarks>
/// Java to C# substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>?; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?; <c>java.sql.Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>.</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONE</c> are written as <c>0m</c>/<c>1m</c> (the ported <see cref="Env"/> declares no
/// arithmetic constants); <c>Env.getContextAsDate</c> has no counterpart and is reproduced by
/// <see cref="GetContextAsDate"/> (today when the context value is missing, as Java does).</item>
/// <item>The Java generated <c>X_GL_Journal</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are not emitted by the
/// C# generator, so <c>ACTION_*</c>/<c>STATUS_*</c> are used; the
/// <c>POSTINGTYPE_*</c> reference-list constants are declared here with the Java values.
/// <c>MPeriod.PERIODTYPE_AdjustmentPeriod</c> is missing from the ported <see cref="MPeriod"/>, so it is declared here too;
/// Java's <c>MPeriod.getPeriodType()</c> is the generated <see cref="MPeriod"/>.<c>PeriodType</c> property.</item>
/// <item>The generated C# base emits getter-only properties for several columns that the Java generated class has setters
/// for (<c>C_AcctSchema_ID</c>, <c>DocumentNo</c>, <c>GL_JournalBatch_ID</c>, <c>IsApproved</c>, <c>IsPrinted</c>,
/// <c>Posted</c>, <c>TotalCr</c>, <c>TotalDr</c>). Those writes use the private helper methods below (the Java generated
/// setters' column semantics, including "0 stores NULL" for ids) and protected <c>Set_ValueNoCheck</c> on this instance.
/// The writes to <em>another</em> <see cref="MJournal"/> instance that Java performs with the protected
/// <c>set_ValueNoCheck</c> use <see cref="PO.Set_ValueOfColumn(string?, object?)"/> for the period column and the private
/// <c>SetDocumentNo</c> helper for the document number (private access is per class, not per instance in C#).</item>
/// <item>Java's <c>setClientOrg(int, int)</c> override only delegates to <c>PO.setClientOrg</c>; the ported
/// <see cref="PO.SetClientOrg(int, int)"/> is not virtual, so the redundant override is omitted.</item>
/// <item>Java's <c>serialVersionUID</c> has no C# counterpart. Java renders a <see langword="null"/> string as
/// <c>"null"</c> in concatenations, C# as an empty string; that only affects log/summary text.</item>
/// </list>
/// Gaps (unported dependencies):
/// <list type="bullet">
/// <item><c>DB.getDocumentNo(...)</c> is not ported, so <see cref="SetDefiniteDocumentNo"/> keeps Java's overwrite-date
/// behavior but cannot assign the definite document number when <c>IsOverwriteSeqOnComplete</c> is set (the call is
/// replaced by a warning).</item>
/// <item><c>org.compiere.acct.Doc</c> (the posting engine, <c>Doc_GLJournal</c>) is not ported. The ported
/// <see cref="DocumentEngine"/> performs every pre-check of the <c>Post</c> action and then throws
/// <see cref="NotSupportedException"/> where Java creates the posting document, so <c>processIt("PO")</c> retains the
/// validation path only. <see cref="ReActivateIt"/> still deletes the facts exactly as Java does.</item>
/// <item>Java's <c>createPDF(File)</c> is commented out (always returns <see langword="null"/>) and
/// <see cref="CreatePDF"/> returns a file path in the port; the temp-file creation and the unported
/// <c>ReportEngine</c> are therefore omitted and <c>null</c> is returned.</item>
/// <item>Java's <c>DB.executeUpdate(sql, params, false, trxName)</c> (the <c>ignoreError</c> overload) has no counterpart;
/// <see cref="DB.ExecuteUpdate"/> is used, which logs and returns -1 on error.</item>
/// </list>
/// </remarks>
public class MJournal : X_GL_Journal, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Period type: adjustment period (<c>MPeriod.PERIODTYPE_AdjustmentPeriod</c> in Java).</summary>
    private const string PERIODTYPE_AdjustmentPeriod = "A";

    /// <summary>Posting type: actual.</summary>
    public const string POSTINGTYPE_Actual = "A";

    /// <summary>Posting type: budget.</summary>
    public const string POSTINGTYPE_Budget = "B";

    /// <summary>Posting type: commitment.</summary>
    public const string POSTINGTYPE_Commitment = "E";

    /// <summary>Posting type: reservation.</summary>
    public const string POSTINGTYPE_Reservation = "R";

    /// <summary>Posting type: statistical.</summary>
    public const string POSTINGTYPE_Statistical = "S";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MJournal));

    /// <summary>Process Message.</summary>
    private string? m_processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Reversal Flag.</summary>
    private bool m_isReversal;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="GL_Journal_ID">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MJournal(IDictionary<string, object?> ctx, int GL_Journal_ID, string? trxName = null)
        : base(ctx, GL_Journal_ID, trxName)
    {
        if (GL_Journal_ID == 0)
        {
            //	setGL_Journal_ID (0);		//	PK
            //	setC_AcctSchema_ID (0);
            //	setC_Currency_ID (0);
            //	setC_DocType_ID (0);
            //	setC_Period_ID (0);
            //
            CurrencyRate = 1m; //	Env.ONE
            //	setC_ConversionType_ID(0);
            SetDateAcct(DateTime.Now);
            DateDoc = DateTime.Now;
            //	setDescription (null);
            DocAction = DocActionInterface.ACTION_Complete;
            DocStatus = DocActionInterface.STATUS_Drafted;
            //	setDocumentNo (null);
            //	setGL_Category_ID (0);
            PostingType = POSTINGTYPE_Actual;
            SetTotalCr(0m); //	Env.ZERO
            SetTotalDr(0m); //	Env.ZERO
            SetIsApproved(false);
            SetIsPrinted(false);
            SetPosted(false);
            SetProcessed(false);
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MJournal(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">Batch.</param>
    public MJournal(MJournalBatch parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        SetGL_JournalBatch_ID(parent.GL_JournalBatch_ID);
        C_DocType_ID = parent.C_DocType_ID;
        PostingType = parent.PostingType;
        //
        DateDoc = parent.DateDoc;
        C_Period_ID = parent.C_Period_ID;
        SetDateAcct(parent.DateAcct);
        C_Currency_ID = parent.C_Currency_ID;
    }

    /// <summary>
    /// Copy Constructor.
    /// Does not copy: Dates/Period.
    /// </summary>
    /// <param name="original">Original.</param>
    public MJournal(MJournal original)
        : this(original.GetCtx(), 0, original.Get_TrxName())
    {
        SetClientOrg(original);
        SetGL_JournalBatch_ID(original.GL_JournalBatch_ID);
        //
        SetC_AcctSchema_ID(original.C_AcctSchema_ID);
        GL_Budget_ID = original.GL_Budget_ID;
        GL_Category_ID = original.GL_Category_ID;
        PostingType = original.PostingType;
        Description = original.Description;
        C_DocType_ID = original.C_DocType_ID;
        ControlAmt = original.ControlAmt;
        //
        C_Currency_ID = original.C_Currency_ID;
        C_ConversionType_ID = original.C_ConversionType_ID;
        CurrencyRate = original.CurrencyRate;

        //	DateDoc, DateAcct and C_Period_ID are intentionally not copied (Java comments them out).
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
            Log.Warning("setDateAcct - Period not found");
        }
        else
        {
            C_Period_ID = c_Period_ID;
        }
    }

    /// <summary>Set Currency Info.</summary>
    /// <param name="C_Currency_ID">Currency.</param>
    /// <param name="C_ConversionType_ID">Type.</param>
    /// <param name="CurrencyRate">Rate.</param>
    public void SetCurrency(int C_Currency_ID, int C_ConversionType_ID, decimal? CurrencyRate)
    {
        if (C_Currency_ID != 0)
        {
            this.C_Currency_ID = C_Currency_ID;
        }

        if (C_ConversionType_ID != 0)
        {
            this.C_ConversionType_ID = C_ConversionType_ID;
        }

        if (CurrencyRate is { } rate && rate == 0m)
        {
            this.CurrencyRate = CurrencyRate;
        }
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

    /// <summary>Get Journal Lines.</summary>
    /// <param name="requery">Requery (ignored by the Java implementation as well).</param>
    /// <returns>Array of lines.</returns>
    public MJournalLine[] GetLines(bool requery)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string whereClause = "GL_Journal_ID=?";
        var list = new Query(GetCtx(), I_GL_JournalLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GL_Journal_ID)
            .SetOrderBy("Line")
            .List<MJournalLine>();
        //
        return [.. list];
    }

    /// <summary>Copy Lines from other Journal.</summary>
    /// <param name="fromJournal">Journal.</param>
    /// <param name="dateAcct">Date used - if null original.</param>
    /// <param name="typeCR">Type of copying (C)orrect = negate - (R)everse = flip dr/cr - otherwise just copy.</param>
    /// <returns>Number of lines copied.</returns>
    public int CopyLinesFrom(MJournal? fromJournal, DateTime? dateAcct, char typeCR)
    {
        if (Processed == "Y" || fromJournal is null)
        {
            return 0;
        }

        var count = 0;
        var fromLines = fromJournal.GetLines(false);
        for (var i = 0; i < fromLines.Length; i++)
        {
            var toLine = new MJournalLine(GetCtx(), 0, fromJournal.Get_TrxName());
            // Java: PO.copyValues(fromLines[i], toLine, getAD_Client_ID(), getAD_Org_ID()); the ported
            // PO.CopyValues never copies client/org, so they are set afterwards like Java's overload does.
            PO.CopyValues(fromLines[i], toLine);
            toLine.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
            toLine.SetGL_Journal_ID(GL_Journal_ID);
            //
            if (dateAcct is not null)
            {
                toLine.DateAcct = dateAcct;
            }

            //	Amounts
            if (typeCR == 'C') //	correct
            {
                toLine.AmtSourceDr = -(fromLines[i].AmtSourceDr ?? 0m);
                toLine.AmtSourceCr = -(fromLines[i].AmtSourceCr ?? 0m);
            }
            else if (typeCR == 'R') //	reverse
            {
                toLine.AmtSourceDr = fromLines[i].AmtSourceCr;
                toLine.AmtSourceCr = fromLines[i].AmtSourceDr;
            }

            toLine.SetIsGenerated(true);
            toLine.Processed = "N";
            if (toLine.Save())
            {
                count++;
            }
        }

        if (fromLines.Length != count)
        {
            Log.Log(LogLevel.Severe, "Line difference - JournalLines=" + fromLines.Length + " <> Saved=" + count);
        }

        return count;
    }

    /// <summary>
    /// Set Processed.
    /// Propagate to Lines/Taxes.
    /// </summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        if (GetID() == 0)
        {
            return;
        }

        var sql = "UPDATE GL_JournalLine SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE GL_Journal_ID=" + GL_Journal_ID;
        var noLine = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        Log.Fine(processed + " - Lines=" + noLine);
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Imported Journals may not have date
        if (DateDoc is null)
        {
            if (DateAcct is null)
            {
                DateDoc = DateTime.Now;
            }
            else
            {
                DateDoc = DateAcct;
            }
        }

        if (DateAcct is null)
        {
            SetDateAcct(DateDoc);
        }

        // Update DateAcct on lines - teo_sarca BF [ 1775358 ]
        if (Is_ValueChanged(COLUMNNAME_DateAcct))
        {
            var no = DB.ExecuteUpdate(
                "UPDATE GL_JournalLine SET " + MJournalLine.COLUMNNAME_DateAcct + "=? WHERE GL_Journal_ID=?",
                new object?[] { DateAcct, GL_Journal_ID },
                Get_TrxName());
            Log.Finest("Updated GL_JournalLine.DateAcct #" + no);
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// Update Batch Total.
    /// </summary>
    /// <param name="newRecord">True if new record.</param>
    /// <param name="success">True if success.</param>
    /// <returns>Success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateBatch();
    }

    /// <summary>After Delete.</summary>
    /// <param name="success">True if deleted.</param>
    /// <returns>True if success.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (!success)
        {
            return success;
        }

        return UpdateBatch();
    }

    /// <summary>Update Batch total.</summary>
    /// <returns>True if ok.</returns>
    private bool UpdateBatch()
    {
        if (GL_JournalBatch_ID != 0) // idempiere 344 - nmicoud
        {
            var sql = new StringBuilder("UPDATE GL_JournalBatch jb")
                .Append(" SET (TotalDr, TotalCr) = (SELECT COALESCE(SUM(TotalDr),0), COALESCE(SUM(TotalCr),0)")
                .Append(" FROM GL_Journal j WHERE j.IsActive='Y' AND jb.GL_JournalBatch_ID=j.GL_JournalBatch_ID) ")
                .Append("WHERE GL_JournalBatch_ID=").Append(GL_JournalBatch_ID);
            var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, Get_TrxName());
            if (no != 1)
            {
                Log.Warning("afterSave - Update Batch #" + no);
            }

            return no == 1;
        }

        return true;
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
        Log.Info(ToString());
        Processing = "N";
        return true;
    }

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        Log.Info(ToString());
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
                Log.Warning(currentPeriod.Name
                            + ": Not open for " + docType.DocBaseType + " (" + DateAcct + ")");
                m_processMessage = "@PeriodClosed@";
                return DocActionInterface.STATUS_Invalid;
            }
        }
        else
        {
            //	Get Period
            var period = MPeriod.Get(GetCtx(), DateAcct, AD_Org_ID, Get_TrxName());
            if (period is null)
            {
                Log.Warning("No Period for " + DateAcct);
                m_processMessage = "@PeriodNotFound@";
                return DocActionInterface.STATUS_Invalid;
            }

            //	Standard Period
            if (period.C_Period_ID != C_Period_ID && period.IsStandardPeriod())
            {
                m_processMessage = "@PeriodNotValid@";
                return DocActionInterface.STATUS_Invalid;
            }

            var open = MPeriod.IsOpen(GetCtx(), DateAcct, docType.DocBaseType, AD_Org_ID, Get_TrxName());
            if (!open)
            {
                Log.Warning(period.Name
                            + ": Not open for " + docType.DocBaseType + " (" + DateAcct + ")");
                m_processMessage = "@PeriodClosed@";
                return DocActionInterface.STATUS_Invalid;
            }
        }

        //	Lines
        var lines = GetLines(true);
        if (lines.Length == 0)
        {
            m_processMessage = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        var amountSourceDr = 0m;
        var amountSourceCr = 0m;
        foreach (var line in lines)
        {
            // Java checks the journal's isActive() here (not the line's); kept verbatim.
            if (IsActive != "Y")
            {
                continue;
            }

            // bcahya, BF [2789319] No check of Actual, Budget, Statistical attribute
            var accountElement = line.GetAccountElementValue();
            if (accountElement is null)
            {
                m_processMessage = "@C_ValidCombination_ID@ @NotFound@";
                return DocActionInterface.STATUS_Invalid;
            }

            if (accountElement.IsActive != "Y")
            {
                m_processMessage = "@InActiveAccount@ - @Line@=" + line.Line
                                   + " - " + accountElement;
                return DocActionInterface.STATUS_Invalid;
            }

            // Michael Judd (mjudd) BUG: [ 2678088 ] Allow posting to system accounts for non-actual postings
            if (currentPeriod.IsStandardPeriod())
            {
                if ((line.IsDocControlled() && POSTINGTYPE_Actual.Equals(PostingType))
                    || POSTINGTYPE_Commitment.Equals(PostingType)
                    || POSTINGTYPE_Reservation.Equals(PostingType))
                {
                    m_processMessage = "@DocControlledError@ - @Line@=" + line.Line
                                       + " - " + accountElement;
                    return DocActionInterface.STATUS_Invalid;
                }
            }
            //

            // bcahya, BF [2789319] No check of Actual, Budget, Statistical attribute
            if (POSTINGTYPE_Actual.Equals(PostingType) && accountElement.PostActual != "Y")
            {
                m_processMessage = "@PostingTypeActualError@ - @Line@=" + line.Line
                                   + " - " + accountElement;
                return DocActionInterface.STATUS_Invalid;
            }

            if (POSTINGTYPE_Budget.Equals(PostingType) && accountElement.PostBudget != "Y")
            {
                m_processMessage = "@PostingTypeBudgetError@ - @Line@=" + line.Line
                                   + " - " + accountElement;
                return DocActionInterface.STATUS_Invalid;
            }

            if (POSTINGTYPE_Statistical.Equals(PostingType) && accountElement.PostStatistical != "Y")
            {
                m_processMessage = "@PostingTypeStatisticalError@ - @Line@=" + line.Line
                                   + " - " + accountElement;
                return DocActionInterface.STATUS_Invalid;
            }
            // end BF [2789319] No check of Actual, Budget, Statistical attribute

            amountSourceDr += line.AmtSourceDr ?? 0m;
            amountSourceCr += line.AmtSourceCr ?? 0m;
        }

        SetTotalDr(amountSourceDr);
        SetTotalCr(amountSourceCr);

        //	Control Amount
        if ((ControlAmt ?? 0m) != 0m
            && ControlAmt != (TotalDr ?? 0m))
        {
            m_processMessage = "@ControlAmtError@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Unbalanced Jornal & Not Suspense
        if (amountSourceDr != amountSourceCr)
        {
            var gl = MAcctSchemaGL.Get(GetCtx(), C_AcctSchema_ID);
            if (gl is null || gl.UseSuspenseBalancing != "Y")
            {
                m_processMessage = "@UnbalancedJornal@";
                return DocActionInterface.STATUS_Invalid;
            }
        }

        if (!DocActionInterface.ACTION_Complete.Equals(DocAction))
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        Log.Info(ToString());
        SetIsApproved(true);
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        Log.Info(ToString());
        SetIsApproved(false);
        return true;
    }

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

        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (m_processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (!Get_ValueAsBoolean(COLUMNNAME_IsApproved))
        {
            ApproveIt();
        }

        Log.Info(ToString());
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
        SetProcessed(true);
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
            var isOverwrite = !IsReversal() || (IsReversal() && dt.IsCopyDocNoOnReversal != "Y");
            if (isOverwrite)
            {
                // Gap: DB.getDocumentNo(C_DocType_ID, trxName, true, this) is not ported (see the type remarks);
                // Java assigns the document number value here.
                Log.Warning("SetDefiniteDocumentNo - document number assignment is not ported");
            }
        }
    }

    /// <summary>Void Document.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        Log.Info(ToString());
        // Before Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        var ok_to_void = false;
        if (DocActionInterface.STATUS_Drafted.Equals(DocStatus)
            || DocActionInterface.STATUS_Invalid.Equals(DocStatus))
        {
            SetProcessed(true);
            DocAction = DocActionInterface.ACTION_None;
            ok_to_void = true;
        }
        else
        {
            return false;
        }

        // After Void
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMessage is not null)
        {
            return false;
        }

        return ok_to_void;
    }

    /// <summary>Close Document.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        Log.Info(ToString());
        // Before Close
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMessage is not null)
        {
            return false;
        }

        var ok_to_close = false;
        if (DocActionInterface.STATUS_Completed.Equals(DocStatus))
        {
            SetProcessed(true);
            DocAction = DocActionInterface.ACTION_None;
            ok_to_close = true;
        }
        else
        {
            return false;
        }

        // After Close
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMessage is not null)
        {
            return false;
        }

        return ok_to_close;
    }

    /// <summary>Reverse It based on is accrual or not.</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal journal.</returns>
    /// <remarks>
    /// Java returns <c>MJournal</c>; the ported <see cref="DocumentReversalEnabled.ReverseIt(bool)"/> returns
    /// <see cref="PO"/>, so callers in this class cast the result.
    /// </remarks>
    public PO? ReverseIt(bool isAccrual)
    {
        var loginDateOptional = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDateOptional : DateAcct;
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, C_DocType_ID, AD_Org_ID, Get_TrxName());

        Log.Info(ToString());
        //	Journal
        var reverse = new MJournal(this);
        reverse.SetGL_JournalBatch_ID(GL_JournalBatch_ID);
        reverse.DateDoc = reversalDate;
        reverse.Set_ValueOfColumn(COLUMNNAME_C_Period_ID, null); //	reset
        reverse.SetDateAcct(reversalDate);
        reverse.ControlAmt = -(ControlAmt ?? 0m);
        //	Reverse indicator
        reverse.AddDescription("(->" + DocumentNo + ")");
        //FR [ 1948157  ]
        reverse.SetReversal_ID(GL_Journal_ID);
        reverse.SetDocumentNo(null);
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        //	Set Document No from flag
        if (docType.IsCopyDocNoOnReversal == "Y")
        {
            reverse.SetDocumentNo(DocumentNo + Msg.GetMsg(GetCtx(), "^"));
        }

        reverse.SaveEx();

        AddDescription("(" + reverse.DocumentNo + "<-)");
        //	Lines
        reverse.CopyLinesFrom(this, reversalDate, 'R');
        //	Add support for process journal to reverse
        var sucess = reverse.ProcessIt(DocActionInterface.ACTION_Complete);
        if (!sucess)
        {
            throw new AdempiereException(reverse.GetProcessMsg());
        }

        reverse.CloseIt();
        reverse.Processing = "N";
        reverse.DocStatus = DocActionInterface.STATUS_Reversed;
        reverse.DocAction = DocActionInterface.ACTION_None;
        reverse.SaveEx(Get_TrxName());
        //
        SetProcessed(true);
        //FR [ 1948157  ]
        SetReversal_ID(reverse.GL_Journal_ID);
        DocAction = DocActionInterface.ACTION_None;
        DocStatus = DocActionInterface.STATUS_Reversed;
        return reverse;
    }

    /// <summary>
    /// Reverse Correction (in same batch).
    /// As if nothing happened - same date.
    /// </summary>
    /// <returns>True if success.</returns>
    public bool ReverseCorrectIt()
    {
        // Before reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        var reversal = (MJournal?)ReverseIt(false);
        if (reversal is null)
        {
            return false;
        }

        m_processMessage = reversal.GetDocumentInfo();

        // After reverseCorrect
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reverse Accrual (same batch).
    /// Flip Dr/Cr - Use Today's date.
    /// </summary>
    /// <returns>True if success.</returns>
    public bool ReverseAccrualIt()
    {
        // Before reverseAccrual
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        var reversal = (MJournal?)ReverseIt(true);
        if (reversal is null)
        {
            return false;
        }

        m_processMessage = reversal.GetDocumentInfo();

        // After reverseAccrual
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Set Reversal.</summary>
    /// <param name="isReversal">Reversal.</param>
    public void SetReversal(bool isReversal)
    {
        m_isReversal = isReversal;
    }

    /// <summary>Is Reversal.</summary>
    /// <returns>Is reversal.</returns>
    public bool IsReversal()
    {
        return m_isReversal;
    }

    /// <summary>
    /// Reverse Correction.
    /// As if nothing happened - same date.
    /// </summary>
    /// <param name="GL_JournalBatch_ID">Reversal batch.</param>
    /// <returns>Reversed Journal or null.</returns>
    public MJournal? ReverseCorrectIt(int GL_JournalBatch_ID)
    {
        Log.Info(ToString());
        //	Journal
        var reverse = new MJournal(this);
        reverse.SetGL_JournalBatch_ID(GL_JournalBatch_ID);
        reverse.DateDoc = DateDoc;
        reverse.C_Period_ID = C_Period_ID;
        reverse.SetDateAcct(DateAcct);
        reverse.ControlAmt = -(ControlAmt ?? 0m);
        //	Reverse indicator
        reverse.AddDescription("(->" + DocumentNo + ")");
        //FR [ 1948157  ]
        reverse.SetReversal_ID(GL_Journal_ID);
        reverse.SetDocumentNo(null);
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        //	Set Document No from flag
        if (docType.IsCopyDocNoOnReversal == "Y")
        {
            reverse.SetDocumentNo(DocumentNo + Msg.GetMsg(GetCtx(), "Cancelled"));
        }

        reverse.SaveEx();

        AddDescription("(" + reverse.DocumentNo + "<-)");
        //	Lines
        reverse.CopyLinesFrom(this, null, 'C');
        //	Add support for process journal to reverse
        var sucess = reverse.ProcessIt(DocActionInterface.ACTION_Complete);
        if (!sucess)
        {
            throw new AdempiereException(reverse.GetProcessMsg());
        }

        reverse.DocAction = DocActionInterface.ACTION_None;
        reverse.DocStatus = DocActionInterface.STATUS_Reversed;
        reverse.SaveEx();
        //
        SetProcessed(true);
        //FR [ 1948157  ]
        SetReversal_ID(reverse.GL_Journal_ID);
        DocAction = DocActionInterface.ACTION_None;
        DocStatus = DocActionInterface.STATUS_Reversed;
        return reverse;
    }

    /// <summary>
    /// Reverse Accrual.
    /// Flip Dr/Cr - Use Today's date.
    /// </summary>
    /// <param name="GL_JournalBatch_ID">Reversal batch.</param>
    /// <returns>Reversed journal or null.</returns>
    public MJournal? ReverseAccrualIt(int GL_JournalBatch_ID)
    {
        Log.Info(ToString());
        //	Journal
        var reverse = new MJournal(this);
        reverse.SetGL_JournalBatch_ID(GL_JournalBatch_ID);
        reverse.DateDoc = DateTime.Now;
        reverse.Set_ValueOfColumn(COLUMNNAME_C_Period_ID, null); //	reset
        reverse.SetDateAcct(reverse.DateDoc);
        //	Reverse indicator
        var description = reverse.Description;
        if (description is null)
        {
            description = "** " + DocumentNo + " **";
        }
        else
        {
            description += " ** " + DocumentNo + " **";
        }

        reverse.Description = description;
        if (!reverse.Save())
        {
            return null;
        }

        //	Lines
        reverse.CopyLinesFrom(this, reverse.DateAcct, 'R');
        //
        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_None;
        return reverse;
    }

    /// <summary>Re-activate.</summary>
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        Log.Info(ToString());
        // Before reActivate
        m_processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMessage is not null)
        {
            return false;
        }

        // teo_sarca - FR [ 1776045 ] Add ReActivate action to GL Journal
        MPeriod.TestPeriodOpen(GetCtx(), DateAcct, C_DocType_ID, AD_Org_ID, Get_TrxName());
        MFactAcct.DeleteEx(Table_ID, GetID(), Get_TrxName());
        SetPosted(false);
        SetProcessed(false);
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
            .Append(" (#").Append(GetLines(false).Length).Append(')');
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
        return "MJournal[" + GetID() + "," + Description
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
    /// <returns>AD_User_ID (Created).</returns>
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

    /// <summary>
    /// Document Status is Complete or Closed.
    /// </summary>
    /// <returns>True if CO, CL or RE.</returns>
    public bool IsComplete()
    {
        var ds = DocStatus;
        return DocActionInterface.STATUS_Completed.Equals(ds)
               || DocActionInterface.STATUS_Closed.Equals(ds)
               || DocActionInterface.STATUS_Reversed.Equals(ds);
    }

    // ---------------------------------------------------------------- Java inherited / generated members
    // The members below exist on the Java PO/X_GL_Journal base classes but not on the ported C# bases; they are
    // required by the ported DocAction and DocumentReversalEnabled interfaces (and by MJournalLine).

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

    /// <summary>Sets the reversal document id.</summary>
    public void SetReversal_ID(int reversalId)
        => Set_Value(COLUMNNAME_Reversal_ID, reversalId < 1 ? null : reversalId);

    /// <summary>The reversal document id.</summary>
    public int GetReversal_ID() => Reversal_ID;

    /// <summary>
    /// The accounting schema of the journal (Java generated <c>getC_AcctSchema</c>).
    /// </summary>
    /// <returns>The accounting schema, or <see langword="null"/> when none is set.</returns>
    /// <remarks>The generated Java base returns <c>I_C_AcctSchema</c>; the ported model class is returned directly.</remarks>
    public MAcctSchema? GetC_AcctSchema()
        => C_AcctSchema_ID <= 0 ? null : MAcctSchema.Get(GetCtx(), C_AcctSchema_ID, Get_TrxName());

    // ---------------------------------------------------------------- generated-setter equivalents

    /// <summary>Sets the journal batch (Java generated <c>setGL_JournalBatch_ID</c>); values below 1 store NULL.</summary>
    /// <param name="glJournalBatchId">Batch id.</param>
    public void SetGL_JournalBatch_ID(int glJournalBatchId)
        => Set_ValueNoCheck(COLUMNNAME_GL_JournalBatch_ID, glJournalBatchId < 1 ? null : glJournalBatchId);

    /// <summary>Sets the accounting schema (Java generated <c>setC_AcctSchema_ID</c>); values below 1 store NULL.</summary>
    /// <param name="cAcctSchemaId">Accounting schema id.</param>
    private void SetC_AcctSchema_ID(int cAcctSchemaId)
        => Set_ValueNoCheck(COLUMNNAME_C_AcctSchema_ID, cAcctSchemaId < 1 ? null : cAcctSchemaId);

    /// <summary>Sets the total debit (Java generated <c>setTotalDr</c>, a <c>set_ValueNoCheck</c>).</summary>
    /// <param name="totalDr">Total debit.</param>
    private void SetTotalDr(decimal? totalDr) => Set_ValueNoCheck(COLUMNNAME_TotalDr, totalDr);

    /// <summary>Sets the total credit (Java generated <c>setTotalCr</c>, a <c>set_ValueNoCheck</c>).</summary>
    /// <param name="totalCr">Total credit.</param>
    private void SetTotalCr(decimal? totalCr) => Set_ValueNoCheck(COLUMNNAME_TotalCr, totalCr);

    /// <summary>Sets the document number (Java generated <c>setDocumentNo</c>, a <c>set_ValueNoCheck</c>).</summary>
    /// <param name="documentNo">Document number.</param>
    private void SetDocumentNo(string? documentNo) => Set_ValueNoCheck(COLUMNNAME_DocumentNo, documentNo);

    /// <summary>Sets the approved flag (Java generated <c>setIsApproved</c>, storing Y/N).</summary>
    /// <param name="isApproved">Approved.</param>
    private void SetIsApproved(bool isApproved)
        => Set_ValueNoCheck(COLUMNNAME_IsApproved, isApproved ? "Y" : "N");

    /// <summary>Sets the printed flag (Java generated <c>setIsPrinted</c>, storing Y/N).</summary>
    /// <param name="isPrinted">Printed.</param>
    private void SetIsPrinted(bool isPrinted)
        => Set_ValueNoCheck(COLUMNNAME_IsPrinted, isPrinted ? "Y" : "N");

    /// <summary>Sets the posted flag (Java generated <c>setPosted</c>, storing Y/N).</summary>
    /// <param name="posted">Posted.</param>
    private void SetPosted(bool posted)
        => Set_ValueNoCheck(COLUMNNAME_Posted, posted ? "Y" : "N");

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the context value parsed as a date, or today when the value is
    /// empty (Java logs and returns today). On a parse failure Java returns <see langword="null"/> (and the caller's
    /// <c>Optional.of</c> then throws); the port falls back to today instead.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, never <see langword="null"/>.</returns>
    private static DateTime GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        var text = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(text))
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : DateTime.Now;
    }
}
