using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_PaySelection exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// AP Payment Selection.
/// Port of <c>org.compiere.model.MPaySelection</c> (855 lines).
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
/// <item><description>The Java generated <c>X_C_PaySelection</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are
/// not emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used (Java's <c>DocumentEngine.STATUS_*</c>/<c>ACTION_*</c> references in <c>customizeValidActions</c> are
/// inherited from <c>DocAction</c> in Java and are the same constants). <c>DocBaseType_Standard</c> keeps its Java
/// value (<c>"APS"</c>).</description></item>
/// <item><description><c>MPaySelectionLine</c> is not ported: its rows are loaded through <see cref="Query"/> as the
/// generated <see cref="X_C_PaySelectionLine"/> (same table and order as <c>MPaySelection.getLines</c>), and
/// <c>getLines</c> returns that generated row list. The generated <c>Processed</c>/<c>C_PaySelectionLine_ID</c>
/// properties replace the model getters.</description></item>
/// <item><description><c>MBankAccount</c> is not ported: <c>beforeSave</c> reads the currency of the selected bank
/// account from the generated <see cref="X_C_BankAccount"/> row (same <c>C_Currency_ID</c> column). The Java
/// <c>setProcessed(boolean)</c> override cannot override the generated property setter and is exposed as
/// <see cref="SetProcessed"/>. <c>serialVersionUID</c> is omitted.</description></item>
/// <item><description><c>HashMap&lt;Integer, Boolean&gt;</c> -&gt; <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/>/<see cref="bool"/>; <c>KeyNamePair.getKey()/getName()</c> -&gt; <see cref="KeyNamePair.Key"/>/
/// <see cref="NamePair.Name"/>; <c>java.util.stream</c> pipelines are written as plain loops with the same order of
/// effects; <c>createPDF()</c>/<c>createPDF(File)</c> return a file in Java but the file body returns
/// <see langword="null"/> (ReportEngine is commented out), so the ported <see cref="CreatePDF"/> returns
/// <see langword="null"/>.</description></item>
/// </list>
/// <para>Gaps (unported dependencies):</para>
/// <list type="bullet">
/// <item><description><c>validateConversion()</c> is omitted: it calls <c>MPaySelectionLine.isValidConversion()</c>
/// (and <c>MBPartner.get</c> for the message), and <c>MPaySelectionLine</c> is not on disk. Reproducing that
/// per-line conversion check would invent the absent line model; <c>completeIt</c> therefore keeps Java's control
/// flow with the call removed and notes it at the call site.</description></item>
/// <item><description><c>createChecks()</c> is omitted: it creates and links <c>MPaySelectionCheck</c> records through
/// <c>MPaySelectionLine</c>/<c>MPaySelectionCheck</c>, neither of which is ported. <c>deleteChecks()</c> is omitted for
/// the same reason (its <c>MPaySelectionCheck.get</c>/<c>MPayment</c> interaction depends on the absent check model),
/// so <c>reActivateIt</c> only sets the header unprocessed.</description></item>
/// <item><description><c>DB.getDocumentNo(...)</c> is not ported: <c>setDefiniteDocumentNo</c> keeps the
/// overwrite-date behaviour but cannot assign a definite document number when <c>IsOverwriteSeqOnComplete</c> is set
/// (a warning is logged instead).</description></item>
/// </list>
/// </remarks>
public sealed class MPaySelection : X_C_PaySelection, DocActionInterface, DocOptions
{
    /// <summary>Standard documents.</summary>
    public const string DocBaseType_Standard = "APS";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MPaySelection));

    /// <summary>Default Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="paySelectionId">Id (0 creates a new selection).</param>
    /// <param name="trxName">Transaction.</param>
    public MPaySelection(IDictionary<string, object?> ctx, int paySelectionId, string? trxName)
        : base(ctx, paySelectionId, trxName)
    {
        if (paySelectionId == 0)
        {
            //	setC_BankAccount_ID (0);
            //	setName (null);	// @#Date@
            //	setPayDate (new Timestamp(System.currentTimeMillis()));	// @#Date@
            TotalAmt = 0m; //	Env.ZERO
            IsApproved = "N";
            Processed = "N";
        }
    }	//	MPaySelection

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MPaySelection(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MPaySelection

    /// <summary>Lines.</summary>
    private List<X_C_PaySelectionLine> paySelectionLines = [];

    /// <summary>Get Lines.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Lines.</returns>
    /// <remarks>Java's <c>getLines(boolean)</c> returns the (initially empty) cached list when not requerying; the same
    /// behaviour is kept.</remarks>
    public List<X_C_PaySelectionLine> GetLines(bool requery)
    {
        if (paySelectionLines is not null && !requery)
        {
            foreach (var paySelectionLine in paySelectionLines)
            {
                paySelectionLine.Set_TrxName(Get_TrxName());
            }

            return paySelectionLines;
        }

        //
        return GetLines(null, null);
    }	//	getLines

    /// <summary>Set Document Type.</summary>
    public void SetC_DocType_ID()
    {
        var sql = "SELECT C_DocType_ID FROM C_DocType "
                  + "WHERE AD_Client_ID = ? AND AD_Org_ID IN (0," + AD_Org_ID
                  + ") AND DocBaseType = ? "
                  + " AND IsActive = 'Y' "
                  + "ORDER BY AD_Org_ID, IsDefault DESC";
        var cDocTypeId = DB.GetSQLValue(null, sql, GetAD_Client_ID(), DocBaseType_Standard);
        if (cDocTypeId <= 0)
        {
            s_log.Severe("Not found for AD_Client_ID=" + GetAD_Client_ID() + ", DocBaseType=" + DocBaseType_Standard);
        }
        else
        {
            s_log.Fine("(APS) - " + DocBaseType_Standard);
            C_DocType_ID = cDocTypeId;
        }
    }	//	setC_DocTypeTarget_ID

    /// <summary>Get Lines with where clause and order by clause, re-query.</summary>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="orderClause">Order clause.</param>
    /// <returns>Lines.</returns>
    public List<X_C_PaySelectionLine> GetLines(string? whereClause, string? orderClause)
    {
        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        var whereClauseFinal = new StringBuilder("C_PaySelection_ID = ? ");
        if (!global::Compiere.Util.Util.IsEmpty(whereClause, true))
        {
            whereClauseFinal.Append(whereClause);
        }

        if (global::Compiere.Util.Util.IsEmpty(orderClause, true))
        {
            orderClause = I_C_PaySelectionLine.COLUMNNAME_Line;
        }

        paySelectionLines = new Query(GetCtx(),
                I_C_PaySelectionLine.Table_Name, whereClauseFinal.ToString(), Get_TrxName())
            .SetParameters(C_PaySelection_ID)
            .SetOrderBy(orderClause)
            .List<X_C_PaySelectionLine>();
        return paySelectionLines;
    }

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var stringBuffer = new StringBuilder("MPaySelection[");
        stringBuffer.Append(GetID()).Append(',').Append(GetDocumentInfo())
            .Append(']');
        return stringBuffer.ToString();
    }	//	toString

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        return docType.Name + " " + GetDocumentNo();
    }	//	getDocumentInfo

    /// <summary>Create PDF.</summary>
    /// <returns>File path or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out), so
    /// no file is created; the ported contract returns the path.</remarks>
    public string? CreatePDF()
    {
        return null;
    }	//	createPDF

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        processMessage = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }	//	processIt

    /// <summary>Process Message.</summary>
    private string? processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool justPrepared;

    /// <summary>Cache for validation for Lines Paid.</summary>
    private Dictionary<int, bool>? linesPaid;

    /// <summary>Cache for validation for Lines Used.</summary>
    private Dictionary<int, bool>? linesUsed;

    /// <summary>Paid completely.</summary>
    private bool isPaidCompletely;

    /// <summary>Used completely.</summary>
    private bool isUsedCompletely;

    /// <summary>Is Paid.</summary>
    private bool isPaid;

    /// <summary>Is Used.</summary>
    private bool isUsed;

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        s_log.Info("unlockIt - " + ToString());
        //	setProcessing(false);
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
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var docType = MDocType.Get(GetCtx(), C_DocType_ID);

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateDoc, docType.DocBaseType, AD_Org_ID))
        {
            processMessage = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        justPrepared = true;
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
        if (!justPrepared)
        {
            var status = PrepareIt();
            if (!DocActionInterface.STATUS_InProgress.Equals(status))
            {
                return status;
            }
        }

        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_COMPLETE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        s_log.Info(ToString());
        //	Validate Amount
        if (TotalAmt is null || TotalAmt == 0m)
        {
            processMessage = "@TotalAmt@ = 0";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Validate conversion: validateConversion() is omitted - see the type remarks (MPaySelectionLine is absent).
        //	Create Checks: createChecks() is omitted - see the type remarks (MPaySelectionCheck is absent).

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            processMessage = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        //
        //	Set Definitive Document No
        SetDefiniteDocumentNo();

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }	//	completeIt

    /// <summary>Set Processed to Line and header.</summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        //	Change Processed in line
        foreach (var paySelectionLine in GetLines(true))
        {
            if (!processed
                && (IsUsed(paySelectionLine.C_PaySelectionLine_ID) || IsPaid(paySelectionLine.C_PaySelectionLine_ID)))
            {
                continue;
            }

            //
            paySelectionLine.Processed = processed ? "Y" : "N";
            paySelectionLine.SaveEx();
        }
    }

    /// <summary>Set the definite document number after completed.</summary>
    private void SetDefiniteDocumentNo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        if (docType.IsOverwriteDateOnComplete == "Y")
        {
            DateDoc = DateTime.Now;
        }

        if (docType.IsOverwriteSeqOnComplete == "Y")
        {
            //	Java reads p_info.getColumnIndex(C_DocType_ID/C_DocTypeTarget_ID) and calls DB.getDocumentNo(...);
            //	DB.getDocumentNo is not ported, so the definite number cannot be assigned.
            s_log.Warning("IsOverwriteSeqOnComplete is set but DB.getDocumentNo is not ported - number not overwritten");
        }
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        //	Validate currency
        if (C_BankAccount_ID == 0
            && C_Currency_ID == 0)
        {
            throw new AdempiereException("@C_Currency_ID@ @NotFound@");
        }
        else if (C_BankAccount_ID != 0
                 && C_Currency_ID == 0)
        {
            //	Java: MBankAccount bankAccount = MBankAccount.get(...); setC_Currency_ID(bankAccount.getC_Currency_ID());
            //	MBankAccount is not ported - the generated row carries the same C_Currency_ID column.
            var bankAccount = new X_C_BankAccount(GetCtx(), C_BankAccount_ID, Get_TrxName());
            C_Currency_ID = bankAccount.C_Currency_ID;
        }

        //	Verify Conversion
        if (Is_ValueChanged("C_Currency_ID")
            || Is_ValueChanged("PayDate"))
        {
            var sql = "SELECT 1 "
                      + "FROM C_PaySelection s "
                      + "INNER JOIN C_PaySelectionLine l ON(l.C_PaySelection_ID = s.C_PaySelection_ID) "
                      + "WHERE s.C_PaySelection_ID = ? "
                      + "AND ("
                      + "		(l.C_Order_ID IS NOT NULL AND EXISTS(SELECT 1 FROM C_Order o WHERE o.C_Order_ID = l.C_Order_ID AND o.C_Currency_ID <> s.C_Currency_ID)) "
                      + "		OR "
                      + "		(l.C_Invoice_ID IS NOT NULL AND EXISTS(SELECT 1 FROM C_Invoice i WHERE i.C_Invoice_ID = l.C_Invoice_ID AND i.C_Currency_ID <> s.C_Currency_ID))"
                      + ")";
            var retValue = DB.GetSQLValue(Get_TrxName(), sql, C_PaySelection_ID);
            //	Validate if exists documents in other currency
            if (retValue > 0)
            {
                throw new AdempiereException("@PSDocConverted@ (@C_Currency_ID@)");
            }
        }

        //	Set Document Type
        if (C_DocType_ID == 0)
        {
            SetC_DocType_ID();
        }

        return base.BeforeSave(newRecord);
    }

    /// <summary>Void Document. Same as Close.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        s_log.Info("voidIt - " + ToString());
        //	Valid if is used
        if (IsUsed())
        {
            throw new AdempiereException("@C_PaySelection_ID@ @Processed@");
        }

        //	Valid if is paid
        if (IsPaid())
        {
            throw new AdempiereException("@C_PaySelection_ID@ @IsPaid@");
        }

        //
        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_None;
        DocStatus = DocActionInterface.STATUS_Voided;
        return CloseIt();
    }	//	voidIt

    /// <summary>Close Document. Cancel not delivered Quantities.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        s_log.Info("closeIt - " + ToString());

        //	Close Not delivered Qty
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }	//	closeIt

    /// <summary>Reverse Correction.</summary>
    /// <returns>False.</returns>
    public bool ReverseCorrectIt()
    {
        s_log.Info("reverseCorrectIt - " + ToString());
        return false;
    }	//	reverseCorrectionIt

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        s_log.Info("reverseAccrualIt - " + ToString());
        return false;
    }	//	reverseAccrualIt

    /// <summary>Re-activate.</summary>
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        s_log.Info("reActivateIt - " + ToString());
        //	Valid if is completely used
        if (IsCompletelyUsed())
        {
            throw new AdempiereException("@C_PaySelection_ID@ @Processed@");
        }

        //	Valid if is completely paid
        if (IsCompletelyPaid())
        {
            throw new AdempiereException("@C_PaySelection_ID@ @IsPaid@");
        }

        //
        SetProcessed(false);
        //	Delete check: deleteChecks() is omitted - see the type remarks (MPaySelectionCheck is absent).
        return true;
    }	//	reActivateIt

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var stringBuffer = new StringBuilder();
        stringBuffer.Append(GetDocumentNo());
        //	 - Description
        if (!global::Compiere.Util.Util.IsEmpty(Description))
        {
            stringBuffer.Append(" - ").Append(Description);
        }

        return stringBuffer.ToString();
    }	//	getSummary

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return processMessage;
    }	//	getProcessMsg

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        return CreatedBy;
    }	//	getDoc_User_ID

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt()
    {
        return TotalAmt;
    }	//	getApprovalAmt

    /// <inheritdoc />
    public int CustomizeValidActions(string? docStatus, object? processing,
        string? orderType, string? isSoTrx, int adTableId,
        string?[]? docAction, string?[]? options, int index)
    {
        //	Valid Document Action
        //	Java compares against DocumentEngine.STATUS_*/ACTION_* (inherited from DocAction); the ported interface
        //	constants are the same values.
        if (adTableId == Table_ID)
        {
            var target = options!; //	Java throws a NullPointerException when the array is null.
            if (DocActionInterface.STATUS_Drafted.Equals(docStatus)
                || DocActionInterface.STATUS_InProgress.Equals(docStatus)
                || DocActionInterface.STATUS_Invalid.Equals(docStatus))
            {
                target[index++] = DocActionInterface.ACTION_Prepare;
            }
            //	Complete                    ..  CO
            else if (DocActionInterface.STATUS_Completed.Equals(docStatus))
            {
                target[index++] = DocActionInterface.ACTION_ReActivate;
                target[index++] = DocActionInterface.ACTION_Void;
            }
        }

        //	Default
        return index;
    }

    /// <summary>Verify if is not paid.</summary>
    private void VerifyIsPaid()
    {
        if (linesPaid is not null)
        {
            return;
        }

        //	Get
        linesPaid = new Dictionary<int, bool>();
        //	Get from Validation
        var pairs = DB.GetKeyNamePairs(
            "SELECT psl.C_PaySelectionLine_ID, "
            + "(CASE "
            + "		WHEN COALESCE("
            + "					SUM(CASE "
            + "							WHEN p.DocStatus IN('CO', 'CL') "
            + "							THEN 1 "
            + "							ELSE 0 "
            + "							END"
            + "					), 0"
            + "			) > 0 "
            + "		THEN 'Y' "
            + "		ELSE 'N' "
            + "		END"
            + ") IsPaid "
            + "FROM C_PaySelectionLine psl "
            + "LEFT JOIN C_PaySelectionCheck psc ON(psc.C_PaySelectionCheck_ID = psl.C_PaySelectionCheck_ID) "
            + "LEFT JOIN C_Payment p ON(p.C_Payment_ID = psc.C_Payment_ID) "
            + "WHERE psl.C_PaySelection_ID = ? "
            + "GROUP BY psl.C_PaySelectionLine_ID", false, C_PaySelection_ID);
        //	Get Values
        var paidCompletely = true;
        var paid = false;
        foreach (var pair in pairs)
        {
            linesPaid[pair.Key] = pair.Name == "Y";
            //	Fill Use
            if (pair.Name != "Y"
                && paidCompletely)
            {
                paidCompletely = false;
            }
            else if (pair.Name == "Y"
                     && !paid)
            {
                paid = true;
            }
        }

        //
        isPaidCompletely = paidCompletely;
        isPaid = paid;
    }

    /// <summary>Verify if is used.</summary>
    private void VerifyIsUsed()
    {
        if (linesUsed is not null)
        {
            return;
        }

        //	Get
        linesUsed = new Dictionary<int, bool>();
        //	Get from Validation
        var pairs = DB.GetKeyNamePairs(
            "SELECT psl.C_PaySelectionLine_ID, "
            + "(CASE "
            + "		WHEN COALESCE("
            + "					SUM(CASE "
            + "							WHEN cps.DocStatus NOT IN('VO', 'RE') "
            + "							THEN 1 "
            + "							ELSE 0 "
            + "							END"
            + "					), 0"
            + "			) > 0 "
            + "		THEN 'Y' "
            + "		ELSE 'N' "
            + "		END"
            + ") IsUsed "
            + "FROM C_PaySelectionLine psl "
            + "LEFT JOIN C_PaySelectionLine cpsl ON(cpsl.C_PaySelectionLine_Parent_ID = psl.C_PaySelectionLine_ID) "
            + "LEFT JOIN C_PaySelection cps ON(cps.C_PaySelection_ID = cpsl.C_PaySelection_ID) "
            + "WHERE psl.C_PaySelection_ID = ? "
            + "GROUP BY psl.C_PaySelectionLine_ID", false, C_PaySelection_ID);
        //	Get Values
        var usedCompletely = true;
        var used = false;
        foreach (var pair in pairs)
        {
            linesUsed[pair.Key] = pair.Name == "Y";
            //	Fill Use
            if (pair.Name != "Y"
                && usedCompletely)
            {
                usedCompletely = false;
            }
            else if (pair.Name == "Y"
                     && !used)
            {
                used = true;
            }
        }

        //
        isUsedCompletely = usedCompletely;
        isUsed = used;
    }

    /// <summary>Verify if is completely payment.</summary>
    /// <returns>True when all lines are paid.</returns>
    public bool IsCompletelyPaid()
    {
        //	Load
        VerifyIsPaid();
        return isPaidCompletely;
    }

    /// <summary>Verify if is completely used by other payment selection.</summary>
    /// <returns>True when all lines are used.</returns>
    public bool IsCompletelyUsed()
    {
        //	Load
        VerifyIsUsed();
        return isUsedCompletely;
    }

    /// <summary>Verify if is paid.</summary>
    /// <returns>True when any line is paid.</returns>
    public bool IsPaid()
    {
        VerifyIsPaid();
        return isPaid;
    }

    /// <summary>Verify if is used.</summary>
    /// <returns>True when any line is used.</returns>
    public bool IsUsed()
    {
        VerifyIsUsed();
        return isUsed;
    }

    /// <summary>Verify if a line is paid.</summary>
    /// <param name="paySelectionLineId">Pay selection line id.</param>
    /// <returns>True when the line is paid.</returns>
    private bool IsPaid(int paySelectionLineId)
    {
        //	Load
        VerifyIsPaid();
        //	Java: Boolean isPaid = linesPaid.get(id); if (isPaid == null) return false; return isPaid;
        return linesPaid!.TryGetValue(paySelectionLineId, out var value) && value;
    }

    /// <summary>Verify if a line is used.</summary>
    /// <param name="payselectionlineId">Pay selection line id.</param>
    /// <returns>True when the line is used.</returns>
    private bool IsUsed(int payselectionlineId)
    {
        //	Load
        VerifyIsUsed();
        //	Java: Boolean isUsed = linesUsed.get(id); if (isUsed == null) return false; return isUsed;
        return linesUsed!.TryGetValue(payselectionlineId, out var value) && value;
    }

    /// <summary>Get Last line No.</summary>
    /// <returns>Last line number (0 when there is none).</returns>
    public int GetLastLineNo()
    {
        var lastLineNo = DB.GetSQLValue(Get_TrxName(),
            "SELECT MAX(psl.Line) As Line "
            + "FROM C_PaySelectionLine psl "
            + "WHERE psl.C_PaySelection_ID = ?", C_PaySelection_ID);
        if (lastLineNo == -1)
        {
            lastLineNo = 0;
        }

        //	Return
        return lastLineNo;
    }

    // ---------------------------------------------------------------- DocAction members
    // The generated Java base supplies these through PO/X_C_PaySelection; the ported bases do not, so they are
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

    /// <summary>Returns the currency (DocAction contract).</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID() => C_Currency_ID;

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
