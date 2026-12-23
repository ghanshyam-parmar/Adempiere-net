using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Cost;
using Compiere.Process;
using Compiere.Util;

// The generated X_C_Cash exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Cash Journal Model.
/// Port of <c>org.compiere.model.MCash</c> (860 lines).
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
/// <item><description>The Java generated <c>X_C_Cash</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are not
/// emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. The cash-journal document base type (Java <c>MDocType.DOCBASETYPE_CashJournal</c>, also used by
/// <c>MPeriodControl.DOCBASETYPE_CashJournal</c>) and the two cash-type reference values this class compares are
/// declared here with the Java values because the generator does not emit reference-list constants.</description></item>
/// <item><description><c>MCashLine</c> is not ported: its rows are loaded through <see cref="Query"/> as the generated
/// <see cref="X_C_CashLine"/> (same table, order and active filter as <c>MCash.getLines</c>). The generated
/// <c>CashType</c>/<c>Amount</c>/<c>DiscountAmt</c>/<c>WriteOffAmt</c>/<c>C_Currency_ID</c>/<c>C_Invoice_ID</c>/
/// <c>C_Payment_ID</c> properties replace the model getters. Java's <c>MCashLine.addDescription</c> is applied to
/// the generated row by <see cref="AddLineDescription"/> (same " | " join; no new model class is created).</description></item>
/// <item><description><c>MCashLine.getInvoice()</c> (absent model) is replaced by the equivalent typed load
/// <c>new MInvoice(getCtx(), line.getC_Invoice_ID(), trx)</c> when the invoice id is set (Java returns null for id 0,
/// which is preserved).</description></item>
/// <item><description>Flag columns are <c>"Y"</c>/<c>"N"</c> strings; the Java <c>setProcessed(boolean)</c> override
/// cannot override the generated property setter, so it is exposed as <see cref="SetProcessed"/>. The generated
/// getter-only columns (<c>C_Cash_ID</c>, <c>C_CashBook_ID</c>, <c>AD_Org_ID</c>) are written through the
/// <c>set_ValueNoCheck</c> equivalents <see cref="SetC_CashBook_ID"/>/<see cref="SetAD_Org_ID"/>.</description></item>
/// <item><description><c>MCashBook.get</c>/<c>MCashBook.get(ctx, org, currency)</c> are ported as
/// <see cref="MCashBook.Get(IDictionary{string, object?}, int, string?)"/> /
/// <see cref="MCashBook.Get(IDictionary{string, object?}, int, int)"/>; <c>MConversionRate</c> lives in
/// <see cref="Compiere.Model.Cost"/> (<c>convert</c> -&gt; <c>Convert</c>); <c>DB.executeUpdate</c> -&gt;
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>.</description></item>
/// <item><description>Java's <c>createPDF()</c>/<c>createPDF(File)</c> return a file, but the Java
/// <c>createPDF(File)</c> body returns <see langword="null"/> (ReportEngine is commented out); the ported
/// <see cref="DocActionInterface"/> contract returns the PDF path, so <see cref="CreatePDF"/> returns
/// <see langword="null"/> without creating a file. <c>serialVersionUID</c> is omitted.</description></item>
/// </list>
/// <para>Gaps (unported dependencies):</para>
/// <list type="bullet">
/// <item><description><c>MFactAcct.deleteEx</c> is ported as <see cref="MFactAcct.DeleteEx"/> and is called exactly
/// where Java calls it.</description></item>
/// <item><description><c>MCashLine</c>'s own before-save/before-delete logic and the cash-line model itself are not
/// reproduced (the class does not exist in the port); <c>MCash</c> only reads/writes the generated columns it
/// needs.</description></item>
/// </list>
/// </remarks>
public sealed class MCash : X_C_Cash, DocActionInterface
{
    /// <summary>Document base type of a cash journal (Java <c>MDocType.DOCBASETYPE_CashJournal</c>).</summary>
    private const string DOCBASETYPE_CashJournal = "CMC";

    /// <summary>Cash type: invoice (Java <c>X_C_CashLine.CASHTYPE_Invoice</c>).</summary>
    private const string CASHTYPE_Invoice = "I";

    /// <summary>Cash type: bank account transfer (Java <c>X_C_CashLine.CASHTYPE_BankAccountTransfer</c>).</summary>
    private const string CASHTYPE_BankAccountTransfer = "T";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MCash));

    /// <summary>Get Cash Journal for currency, org and date.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adOrgId">Organization.</param>
    /// <param name="dateAcct">Accounting date.</param>
    /// <param name="cCurrencyId">Currency.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Cash journal, or <see langword="null"/> when no cash book exists.</returns>
    public static MCash? Get(IDictionary<string, object?> ctx, int adOrgId, DateTime? dateAcct, int cCurrencyId,
        string? trxName)
    {
        //	Existing Journal
        const string WhereClause = "C_Cash.AD_Org_ID=?"                        //	#1
                                   + " AND TRUNC(C_Cash.StatementDate, 'DD')=?"   //	#2
                                   + " AND C_Cash.Processed='N'"
                                   + " AND EXISTS (SELECT * FROM C_CashBook cb "
                                   + "WHERE C_Cash.C_CashBook_ID=cb.C_CashBook_ID AND cb.AD_Org_ID=C_Cash.AD_Org_ID"
                                   + " AND cb.C_Currency_ID=?)";                  //	#3
        var retValue = new Query(ctx, I_C_Cash.Table_Name, WhereClause, trxName)
            .SetParameters(adOrgId, TimeUtil.GetDay(dateAcct), cCurrencyId)
            .First<MCash>();

        if (retValue is not null)
        {
            return retValue;
        }

        //	Get CashBook
        var cb = MCashBook.Get(ctx, adOrgId, cCurrencyId);
        if (cb is null)
        {
            s_log.Warning("No CashBook for AD_Org_ID=" + adOrgId + ", C_Currency_ID=" + cCurrencyId);
            return null;
        }

        //	Create New Journal
        retValue = new MCash(cb, dateAcct);
        retValue.Save(trxName);
        return retValue;
    }	//	get

    /// <summary>Get Cash Journal for CashBook and date.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCashBookId">Cash book.</param>
    /// <param name="dateAcct">Accounting date.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Cash journal, or <see langword="null"/> when the cash book is not found.</returns>
    public static MCash? Get(IDictionary<string, object?> ctx, int cCashBookId, DateTime? dateAcct, string? trxName)
    {
        const string WhereClause = "C_CashBook_ID=?"             //	#1
                                   + " AND TRUNC(StatementDate, 'DD')=?"   //	#2
                                   + " AND Processed='N'";

        var retValue = new Query(ctx, Table_Name, WhereClause, trxName)
            .SetParameters(cCashBookId, TimeUtil.GetDay(dateAcct))
            .First<MCash>();

        if (retValue is not null)
        {
            return retValue;
        }

        //	Get CashBook
        var cb = new MCashBook(ctx, cCashBookId, trxName);
        if (cb.GetID() == 0)
        {
            s_log.Warning("Not found C_CashBook_ID=" + cCashBookId);
            return null;
        }

        //	Create New Journal
        retValue = new MCash(cb, dateAcct);
        retValue.SaveEx(trxName);
        return retValue;
    }	//	get

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cCashId">Id (0 creates a new journal).</param>
    /// <param name="trxName">Transaction.</param>
    public MCash(IDictionary<string, object?> ctx, int cCashId, string? trxName)
        : base(ctx, cCashId, trxName)
    {
        if (cCashId == 0)
        {
            //	setC_CashBook_ID (0);		//	FK
            BeginningBalance = 0m; //	Env.ZERO
            EndingBalance = 0m; //	Env.ZERO
            StatementDifference = 0m; //	Env.ZERO
            DocAction = DocActionInterface.ACTION_Complete;
            DocStatus = DocActionInterface.STATUS_Drafted;
            //
            var today = TimeUtil.GetDay(DateTime.Now);
            StatementDate = today; // @#Date@
            DateAcct = today; // @#Date@
            var name = DisplayType.GetDateFormat(DisplayType.Date).Format(today)
                       + " " + MOrg.Get(ctx, AD_Org_ID).Value;
            Name = name;
            IsApproved = "N";
            Posted = "N";
            Processed = "N";
        }
    }	//	MCash

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MCash(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MCash

    /// <summary>Parent Constructor.</summary>
    /// <param name="cb">Cash book.</param>
    /// <param name="today">Date - if null the created journal keeps the constructor default.</param>
    public MCash(MCashBook cb, DateTime? today)
        : this(cb.GetCtx(), 0, cb.Get_TrxName())
    {
        SetClientOrg(cb);
        SetC_CashBook_ID(cb.C_CashBook_ID);
        if (today is DateTime date)
        {
            StatementDate = date;
            DateAcct = date;
            var name = DisplayType.GetDateFormat(DisplayType.Date).Format(date)
                       + " " + cb.Name;
            Name = name;
        }

        m_book = cb;
    }	//	MCash

    /// <summary>Lines.</summary>
    private X_C_CashLine[]? m_lines;

    /// <summary>CashBook.</summary>
    private MCashBook? m_book;

    /// <summary>Get Lines.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Lines.</returns>
    public X_C_CashLine[] GetLines(bool requery)
    {
        if (m_lines is not null && !requery)
        {
            foreach (var line in m_lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return m_lines;
        }

        const string WhereClause = "C_Cash_ID=?";
        var list = new Query(GetCtx(), I_C_CashLine.Table_Name, WhereClause, Get_TrxName())
            .SetParameters(C_Cash_ID)
            .SetOrderBy(I_C_CashLine.COLUMNNAME_Line)
            .SetOnlyActiveRecords(true)
            .List<X_C_CashLine>();

        m_lines = [.. list];
        return m_lines;
    }	//	getLines

    /// <summary>Get Cash Book.</summary>
    /// <returns>Cash book.</returns>
    public MCashBook GetCashBook()
    {
        m_book ??= MCashBook.Get(GetCtx(), C_CashBook_ID);
        return m_book;
    }	//	getCashBook

    /// <summary>Get Document No.</summary>
    /// <returns>Name.</returns>
    public string? GetDocumentNo()
    {
        return Name;
    }	//	getDocumentNo

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        return Msg.GetElement(GetCtx(), "C_Cash_ID") + " " + GetDocumentNo();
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
        SetAD_Org_ID(GetCashBook().AD_Org_ID);
        if (AD_Org_ID == 0)
        {
            s_log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@AD_Org_ID@"));
            return false;
        }

        //	Calculate End Balance
        EndingBalance = (BeginningBalance ?? 0m) + (StatementDifference ?? 0m);
        return true;
    }	//	beforeSave

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns>True if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    }	//	process

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        s_log.Info(ToString());
        Processing = "N";
        return true;
    }	//	unlockIt

    /// <summary>Invalidate Document.</summary>
    /// <returns>True if success.</returns>
    public bool InvalidateIt()
    {
        s_log.Info(ToString());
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
        if (!MPeriod.IsOpen(GetCtx(), DateAcct, DOCBASETYPE_CashJournal, AD_Org_ID))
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
        var difference = 0m; //	Env.ZERO
        var cCurrencyId = GetC_Currency_ID();
        foreach (var line in lines)
        {
            if (line.IsActive != "Y")
            {
                continue;
            }

            if (cCurrencyId == line.C_Currency_ID)
            {
                difference += line.Amount ?? 0m;
            }
            else
            {
                var amt = MConversionRate.Convert(GetCtx(), line.Amount,
                    line.C_Currency_ID, cCurrencyId, DateAcct, 0,
                    GetAD_Client_ID(), AD_Org_ID);
                if (amt is null)
                {
                    m_processMsg = "No Conversion Rate found - @C_CashLine_ID@= " + line.Line;
                    return DocActionInterface.STATUS_Invalid;
                }

                difference += amt ?? 0m;
            }
        }

        StatementDifference = difference;
        //	EndingBalance = BeginningBalance + StatementDifference (done in BeforeSave)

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
        s_log.Info(ToString());
        IsApproved = "Y";
        return true;
    }	//	approveIt

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        s_log.Info(ToString());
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

        //
        s_log.Info(ToString());

        var lines = GetLines(false);
        foreach (var line in lines)
        {
            if (CASHTYPE_Invoice.Equals(line.CashType))
            {
                // Check if the invoice is completed - teo_sarca BF [ 1894524 ]
                //	MCashLine.getInvoice() is not ported: same typed load (null when the id is 0, as Java's getter;
                //	Java would throw a NullPointerException at that point, the port reports the line as invalid).
                var invoice = line.C_Invoice_ID != 0
                    ? new MInvoice(GetCtx(), line.C_Invoice_ID, Get_TrxName())
                    : null;
                if (invoice is null
                    || (!DocActionInterface.STATUS_Completed.Equals(invoice.DocStatus)
                        && !DocActionInterface.STATUS_Closed.Equals(invoice.DocStatus)
                        && !DocActionInterface.STATUS_Reversed.Equals(invoice.DocStatus)
                        && !DocActionInterface.STATUS_Voided.Equals(invoice.DocStatus)))
                {
                    m_processMsg = "@Line@ " + line.Line + ": @InvoiceCreateDocNotCompleted@";
                    return DocActionInterface.STATUS_Invalid;
                }

                //
                var name = Msg.Translate(GetCtx(), "C_Cash_ID") + ": " + Name
                           + " - " + Msg.Translate(GetCtx(), "Line") + " " + line.Line;
                var hdr = new MAllocationHdr(GetCtx(), false,
                    DateAcct, line.C_Currency_ID,
                    name, Get_TrxName());
                hdr.Set_ValueOfColumn(X_C_AllocationHdr.COLUMNNAME_AD_Org_ID, AD_Org_ID);
                if (!hdr.Save())
                {
                    m_processMsg = CLogger.RetrieveErrorString("Could not create Allocation Hdr");
                    return DocActionInterface.STATUS_Invalid;
                }

                //	Allocation Line
                var aLine = new MAllocationLine(hdr, line.Amount,
                    line.DiscountAmt, line.WriteOffAmt, 0m); //	Env.ZERO
                aLine.SetC_Invoice_ID(line.C_Invoice_ID);
                aLine.SetC_CashLine_ID(line.C_CashLine_ID);
                if (!aLine.Save())
                {
                    m_processMsg = CLogger.RetrieveErrorString("Could not create Allocation Line");
                    return DocActionInterface.STATUS_Invalid;
                }

                //	Should start WF
                if (!hdr.ProcessIt(DocActionInterface.ACTION_Complete))
                {
                    m_processMsg = CLogger.RetrieveErrorString("Could not process Allocation");
                    return DocActionInterface.STATUS_Invalid;
                }

                if (!hdr.Save())
                {
                    m_processMsg = CLogger.RetrieveErrorString("Could not save Allocation");
                    return DocActionInterface.STATUS_Invalid;
                }
            }
            else if (CASHTYPE_BankAccountTransfer.Equals(line.CashType))
            {
                //	Payment just as intermediate info
                var pay = new MPayment(GetCtx(), 0, Get_TrxName());
                pay.SetAD_Org_ID(AD_Org_ID);
                var documentNo = Name;
                pay.DocumentNo = documentNo;
                pay.SetR_PnRef(documentNo);
                pay.TrxType = "X"; //	Transfer (Java: set_ValueNoCheck("TrxType", "X"))
                pay.TenderType = "X";
                //
                //	Modification for cash payment - Posterita
                pay.C_CashBook_ID = C_CashBook_ID;
                //	End of modification - Posterita

                pay.SetC_BankAccount_ID(line.C_BankAccount_ID);
                pay.SetC_DocType_ID(true); //	Receipt
                pay.DateTrx = StatementDate;
                pay.DateAcct = DateAcct;
                pay.SetAmount(line.C_Currency_ID, -(line.Amount ?? 0m)); //	Transfer
                pay.Description = line.Description;
                pay.DocStatus = DocActionInterface.STATUS_Closed;
                pay.DocAction = DocActionInterface.ACTION_None;
                pay.Posted = "Y";
                pay.IsAllocated = "Y"; //	Has No Allocation!
                pay.Processed = "Y";
                if (!pay.Save())
                {
                    m_processMsg = CLogger.RetrieveErrorString("Could not create Payment");
                    return DocActionInterface.STATUS_Invalid;
                }

                line.C_Payment_ID = pay.C_Payment_ID;
                if (!line.Save())
                {
                    m_processMsg = "Could not update Cash Line";
                    return DocActionInterface.STATUS_Invalid;
                }
            }
        }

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

    /// <summary>Void Document. Same as Close.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        s_log.Info(ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        //FR [ 1866214 ]
        var retValue = ReverseIt();

        if (retValue)
        {
            // After Void
            m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
            if (m_processMsg is not null)
            {
                return false;
            }

            DocAction = DocActionInterface.ACTION_None;
        }

        return retValue;
    }	//	voidIt

    //FR [ 1866214 ]
    /// <summary>Reverse Cash. Period needs to be open.</summary>
    /// <returns>True if reversed.</returns>
    private bool ReverseIt()
    {
        if (DocActionInterface.STATUS_Closed.Equals(DocStatus)
            || DocActionInterface.STATUS_Reversed.Equals(DocStatus)
            || DocActionInterface.STATUS_Voided.Equals(DocStatus))
        {
            m_processMsg = "Document Closed: " + DocStatus;
            DocAction = DocActionInterface.ACTION_None;
            return false;
        }

        //	Can we delete posting
        //	Java: MPeriodControl.DOCBASETYPE_CashJournal - the same base type value is used here.
        if (!MPeriod.IsOpen(GetCtx(), DateAcct, DOCBASETYPE_CashJournal, AD_Org_ID))
        {
            throw new InvalidOperationException("@PeriodClosed@");
        }

        //	Reverse Allocations
        var allocations = MAllocationHdr.GetOfCash(GetCtx(), C_Cash_ID, Get_TrxName());
        foreach (var allocation in allocations)
        {
            allocation.ReverseCorrectIt();
            if (!allocation.Save())
            {
                throw new InvalidOperationException("Cannot reverse allocations");
            }
        }

        var cashlines = GetLines(true);
        foreach (var cashline in cashlines)
        {
            var oldAmount = cashline.Amount;
            var oldDiscount = cashline.DiscountAmt;
            var oldWriteOff = cashline.WriteOffAmt;
            cashline.Amount = 0m; //	Env.ZERO
            cashline.DiscountAmt = 0m; //	Env.ZERO
            cashline.WriteOffAmt = 0m; //	Env.ZERO
            AddLineDescription(cashline, Msg.GetMsg(GetCtx(), "Voided")
                                         + " (Amount=" + oldAmount + ", Discount=" + oldDiscount
                                         + ", WriteOff=" + oldWriteOff + ", )");
            if (CASHTYPE_BankAccountTransfer.Equals(cashline.CashType))
            {
                if (cashline.C_Payment_ID == 0)
                {
                    throw new InvalidOperationException("Cannot reverse payment");
                }

                var payment = new MPayment(GetCtx(), cashline.C_Payment_ID, Get_TrxName());
                payment.ReverseCorrectIt();
                payment.SaveEx();
            }

            cashline.SaveEx();
        }

        Name = Name + "^";
        AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
        DocStatus = DocActionInterface.STATUS_Reversed; //	for direct calls
        SetProcessed(true);
        Posted = "Y";
        DocAction = DocActionInterface.ACTION_None;
        SaveEx();

        //	Delete Posting
        MFactAcct.DeleteEx(Table_ID, C_Cash_ID, Get_TrxName());

        return true;
    }	//	reverse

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
    /// Java <c>MCashLine.addDescription</c> applied to the generated row (the line model is not ported).
    /// </summary>
    /// <param name="line">Cash line.</param>
    /// <param name="description">Text.</param>
    private static void AddLineDescription(X_C_CashLine line, string description)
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

    /// <summary>Close Document. Cancel not delivered Quantities.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        s_log.Info(ToString());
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
    /// <returns>True if success.</returns>
    public bool ReverseCorrectIt()
    {
        s_log.Info(ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        //FR [ 1866214 ]
        var retValue = ReverseIt();

        if (retValue)
        {
            // After reverseCorrect
            m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
            if (m_processMsg is not null)
            {
                return false;
            }
        }

        return retValue;
    }	//	reverseCorrectionIt

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        s_log.Info(ToString());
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
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        s_log.Info(ToString());
        // Before reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(false);
        if (ReverseCorrectIt())
        {
            return true;
        }

        // After reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    }	//	reActivateIt

    /// <summary>Set Processed.</summary>
    /// <param name="processed">Processed.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        var sql = "UPDATE C_CashLine SET Processed='"
                  + (processed ? "Y" : "N")
                  + "' WHERE C_Cash_ID=" + C_Cash_ID;
        var noLine = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        m_lines = null;
        s_log.Fine(processed + " - Lines=" + noLine);
    }	//	setProcessed

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MCash[");
        sb.Append(GetID())
            .Append('-').Append(Name)
            .Append(", Balance=").Append(BeginningBalance)
            .Append("->").Append(EndingBalance)
            .Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(Name);
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "BeginningBalance")).Append('=').Append(BeginningBalance)
            .Append(',')
            .Append(Msg.Translate(GetCtx(), "EndingBalance")).Append('=').Append(EndingBalance)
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
        return CreatedBy;
    }	//	getDoc_User_ID

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Amount difference.</returns>
    public decimal? GetApprovalAmt()
    {
        return StatementDifference;
    }	//	getApprovalAmt

    /// <summary>Get Currency.</summary>
    /// <returns>Currency.</returns>
    public int GetC_Currency_ID()
    {
        return GetCashBook().C_Currency_ID;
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
    // The generated C# base exposes these columns as getter-only properties; Java's generated setters write the column
    // directly, so the equivalents below use set_ValueNoCheck / set_ValueOfColumn on this instance.

    /// <summary>Sets the cash book (Java generated <c>setC_CashBook_ID</c>).</summary>
    /// <param name="cCashBookId">Cash book id.</param>
    public void SetC_CashBook_ID(int cCashBookId) => Set_ValueNoCheck(COLUMNNAME_C_CashBook_ID, cCashBookId);

    /// <summary>Sets the organization (Java generated <c>setAD_Org_ID</c>).</summary>
    /// <param name="adOrgId">Organization id.</param>
    public void SetAD_Org_ID(int adOrgId) => Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, adOrgId);

    // ---------------------------------------------------------------- DocAction members
    // The generated Java base supplies these through PO/X_C_Cash; the ported bases do not, so they are provided here
    // (same block as the MAllocationHdr/MPayment ports).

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
