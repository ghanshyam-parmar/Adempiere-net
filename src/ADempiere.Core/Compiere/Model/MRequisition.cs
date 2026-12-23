using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

// The generated X_M_Requisition exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Requisition Model.
/// Port of <c>org.compiere.model.MRequisition</c> (706 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently removes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Java -&gt; C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -&gt; <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?;
/// <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>Env.ZERO</c> -&gt; <c>0m</c> (the ported
/// <see cref="Env"/> declares no arithmetic constants); <c>System.currentTimeMillis()</c> -&gt;
/// <see cref="DateTime.Now"/>; <c>java.util.List</c> -&gt; <see cref="List{T}"/>;
/// <c>com.google.common/AtomicReference</c>&lt;BigDecimal&gt; and <c>AtomicInteger</c> -&gt; plain <c>decimal</c>
/// and <see cref="List{T}"/> accumulation with the same order of effects; <c>java.util.Optional</c> -&gt; a plain
/// nullable reference; <c>RoundingMode.HALF_UP</c> -&gt; <see cref="MidpointRounding.AwayFromZero"/> (the convention
/// of the ported <see cref="MTax"/>); <c>org.adempiere.exceptions.AdempiereException</c> -&gt;
/// <see cref="AdempiereException"/>; <c>java.io.File</c> (PDF creation) is not ported, so <see cref="CreatePDF"/>
/// returns <see langword="null"/>, which is what Java's <c>createPDF(File)</c> returns.</description></item>
/// <item><description>The Java generated <c>X_M_Requisition</c> constants are not emitted by the C# generator:
/// <c>PRIORITYRULE_Medium</c> is declared here with the Java value (<c>"5"</c>) and
/// <c>MDocType.DOCBASETYPE_PurchaseRequisition</c> with its generated Java value (<c>"POR"</c>). The
/// <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> constants are <see cref="DocActionInterface.ACTION_*"/>/
/// <see cref="DocActionInterface.STATUS_*"/>. <c>setPosted(false)</c> is the <c>Posted</c> column flag.</description></item>
/// <item><description>Generated columns that the C# base exposes as getter-only (<c>DocumentNo</c>,
/// the <c>M_RequisitionTax</c> id/tax/base/amount columns) are written through the public
/// <c>Set_ValueOfColumn</c>, i.e. Java's protected <c>set_ValueNoCheck</c> semantics. Flag columns are
/// <c>"Y"</c>/<c>"N"</c> strings.</description></item>
/// <item><description>Java's <c>getM_PriceList()</c> relation loader has no counterpart in the ported generated base, so
/// <see cref="GetM_PriceList"/> loads the ported <see cref="MPriceList"/> with the same id (the cache the Java relation
/// keeps is replaced by the class field <c>priceList</c>, exactly where Java caches it).</description></item>
/// </list>
/// <para>Absent classes (never invented here; their generated rows plus <see cref="Query"/> are used instead):</para>
/// <list type="bullet">
/// <item><description><c>MRequisitionLine</c>: <see cref="GetLines"/> returns
/// <see cref="X_M_RequisitionLine"/>[] (a generic <see cref="Query"/> over the same table, same
/// <c>M_Requisition_ID</c> filter and <c>Line</c> order). The only line behaviour this file needs is
/// <c>setLineNetAmt()</c>, which Java implements as <c>qty × priceActual</c> without rounding; it is reproduced
/// inline at its single call site in <see cref="CloseIt"/>. The <c>beforeSave</c> parent-complete guard of the absent
/// line model is not needed here (it is the line's own hook).</description></item>
/// <item><description><c>MRequisitionTax</c>: its row is the generated <see cref="X_M_RequisitionTax"/>. The three
/// behaviours this file needs are reproduced as helpers, documented at each site: <c>get(...)</c> is
/// <see cref="GetRequisitionTax"/>, <c>calculateTaxFromLines()</c> is
/// <see cref="CalculateTaxFromLines(X_M_RequisitionTax)"/>, <c>getParent()</c> is this requisition instance (the tax
/// row belongs to it) and <c>getTax()</c> is <see cref="GetTax"/>. Java's unused <c>precision</c> parameter of
/// <c>MRequisitionTax.get</c> is omitted from the helper signature, and the dead <c>if (taxBaseAmt == null)</c> guard
/// of <c>calculateTaxFromLines</c> (the accumulator is a never-null <c>BigDecimal</c>) is omitted — both documented
/// here.</description></item>
/// <item><description><c>DB.getDocumentNo(...)</c> is not ported (the same gap as the <see cref="MPaySelection"/>
/// port): <see cref="SetDefiniteDocumentNo"/> keeps Java's overwrite-date behaviour and logs a warning instead of
/// assigning the definite document number when <c>IsOverwriteSeqOnComplete</c> is set.</description></item>
/// </list>
/// <para>Callers may be rebased later: the requisition import and the replenish/requisition processes still create and
/// read the generated <see cref="X_M_Requisition"/>/<see cref="X_M_RequisitionLine"/> rows; now that this model class
/// exists those call sites can be rebased onto it without changing the persisted columns.</para>
/// <para>Document processing: the class implements <see cref="Compiere.Process.DocAction"/> and delegates
/// <see cref="ProcessIt"/> to the ported <see cref="DocumentEngine"/> (as <see cref="MMovement"/> does);
/// <c>ModelValidationEngine</c>/<c>ModelValidator</c>, <c>MPeriod</c>, <c>MOrderLine</c>, <c>MUser</c> and
/// <c>MCurrency</c> are ported, so those calls are the real ported calls.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization), <c>createPDF(File)</c> (folded into
/// <see cref="CreatePDF"/>, which returns <see langword="null"/> because the report engine is not ported) and the
/// never-null check of <c>MRequisitionTax.calculateTaxFromLines</c> described above.</para>
/// </remarks>
public class MRequisition : X_M_Requisition, DocActionInterface
{
    /// <summary>Priority rule: medium (Java <c>X_M_Requisition.PRIORITYRULE_Medium</c>).</summary>
    private const string PRIORITYRULE_Medium = "5";

    /// <summary>Document base type of a purchase requisition (Java <c>MDocType.DOCBASETYPE_PurchaseRequisition</c>).</summary>
    private const string DOCBASETYPE_PurchaseRequisition = "POR";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRequisition));

    /// <summary>Lines.</summary>
    private X_M_RequisitionLine[]? requisitionLines;

    /// <summary>Taxes.</summary>
    private List<X_M_RequisitionTax>? taxes;

    /// <summary>Price list.</summary>
    private MPriceList? priceList;

    /// <summary>Process Message.</summary>
    private string? processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool justPrepared;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="M_Requisition_ID">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequisition(IDictionary<string, object?> ctx, int M_Requisition_ID, string? trxName)
        : base(ctx, M_Requisition_ID, trxName)
    {
        if (M_Requisition_ID == 0)
        {
            //	setDocumentNo (null);
            //	setAD_User_ID (0);
            //	setM_PriceList_ID (0);
            //	setM_Warehouse_ID(0);
            DateDoc = DateTime.Now; //	new Timestamp(System.currentTimeMillis())
            DateRequired = DateTime.Now; //	new Timestamp(System.currentTimeMillis())
            DocAction = DocActionInterface.ACTION_Complete; // CO
            DocStatus = DocActionInterface.STATUS_Drafted; // DR
            PriorityRule = PRIORITYRULE_Medium; // 5
            TotalLines = 0m; //	Env.ZERO
            IsApproved = "N"; //	setIsApproved (false)
            Posted = "N"; //	setPosted (false)
            Processed = "N"; //	setProcessed (false)
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MRequisition(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get Lines.</summary>
    /// <returns>Array of lines.</returns>
    /// <remarks>Java returns <c>MRequisitionLine</c>[]; the absent model class is replaced by the generated record of
    /// the same table (same filter and order).</remarks>
    public X_M_RequisitionLine[] GetLines()
    {
        var lines = requisitionLines;
        if (lines is not null)
        {
            foreach (var line in lines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return lines;
        }

        //red1 - FR: [ 2214883 ] Remove SQL code and Replace for Query
        const string whereClause = X_M_RequisitionLine.COLUMNNAME_M_Requisition_ID + "=?";
        var list = new Query(GetCtx(), X_M_RequisitionLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy(X_M_RequisitionLine.COLUMNNAME_Line)
            .List<X_M_RequisitionLine>();
        //  red1 - end -

        requisitionLines = [.. list];
        return requisitionLines;
    }

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRequisition[");
        sb.Append(GetID()).Append("-").Append(DocumentNo)
            .Append(",Status=").Append(DocStatus).Append(",Action=").Append(DocAction)
            .Append("]");
        return sb.ToString();
    }

    /// <summary>Get Document Info.</summary>
    /// <returns>Document info.</returns>
    public string? GetDocumentInfo()
        => Msg.GetElement(GetCtx(), "M_Requisition_ID") + " " + DocumentNo;

    /// <summary>Create PDF.</summary>
    /// <returns>Always <see langword="null"/>.</returns>
    /// <remarks>Java's <c>createPDF(File)</c> body only returns <see langword="null"/> (the report engine call is
    /// commented out); the temp-file creation of <c>createPDF()</c> is therefore omitted together with the file
    /// system side effect.</remarks>
    public string? CreatePDF()
    {
        Log.Warning("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <summary>Set default PriceList.</summary>
    public void SetM_PriceList_ID()
    {
        var defaultPL = MPriceList.GetDefault(GetCtx(), false);
        if (defaultPL is null)
        {
            defaultPL = MPriceList.GetDefault(GetCtx(), true);
        }

        if (defaultPL is not null)
        {
            M_PriceList_ID = defaultPL.M_PriceList_ID;
        }
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">New.</param>
    /// <returns>True.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (M_PriceList_ID == 0)
        {
            SetM_PriceList_ID();
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        foreach (var line in GetLines())
        {
            line.DeleteEx(true, Get_TrxName());
        }

        return true;
    }

    // ---------------------------------------------------------------- absent MRequisitionTax surrogates

    /// <summary>Loads the price list of this requisition (Java's generated <c>getM_PriceList()</c> relation).</summary>
    /// <returns>The price list (never <see langword="null"/>; an id of 0 yields an empty model instance).</returns>
    private MPriceList GetM_PriceList() => MPriceList.Get(GetCtx(), M_PriceList_ID, Get_TrxName());

    /// <summary>Java <c>MRequisitionTax.getTax()</c>.</summary>
    /// <param name="requisitionTax">Requisition tax row.</param>
    /// <returns>The tax.</returns>
    private MTax GetTax(X_M_RequisitionTax requisitionTax) => MTax.Get(GetCtx(), requisitionTax.C_Tax_ID);

    /// <summary>
    /// Reproduces the absent <c>MRequisitionTax.get(MRequisitionLine line, int precision, boolean oldTax,
    /// String trxName)</c>: finds the tax row of the requisition and the line's tax, creating it when absent.
    /// </summary>
    /// <param name="line">Requisition line.</param>
    /// <param name="oldTax">Use the old (changed) tax id.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The tax row, or <see langword="null"/> when there is none.</returns>
    /// <remarks>Java's unused <c>precision</c> parameter is omitted (see the type remarks).</remarks>
    private X_M_RequisitionTax? GetRequisitionTax(X_M_RequisitionLine line, bool oldTax, string? trxName)
    {
        if (line.M_Requisition_ID == 0)
        {
            Log.Fine("No Requisition");
            return null;
        }

        var taxId = line.C_Tax_ID;
        var isOldTax = oldTax && line.Is_ValueChanged(X_M_RequisitionTax.COLUMNNAME_C_Tax_ID);
        if (isOldTax)
        {
            var old = line.Get_ValueOld(X_M_RequisitionTax.COLUMNNAME_C_Tax_ID);
            if (old is null)
            {
                Log.Fine("No Old Tax");
                return null;
            }

            taxId = line.Get_ValueOldAsInt(X_M_RequisitionTax.COLUMNNAME_C_Tax_ID);
        }

        if (taxId == 0)
        {
            Log.Fine("No Tax");
            return null;
        }

        var requisitionTax = new Query(line.GetCtx(), X_M_RequisitionTax.Table_Name,
                "M_Requisition_ID = ? AND C_Tax_ID = ?", trxName)
            .SetClient_ID()
            .SetParameters(line.M_Requisition_ID, taxId)
            .First<X_M_RequisitionTax>();

        if (requisitionTax is not null)
        {
            requisitionTax.Set_TrxName(trxName);
            Log.Fine("(old=" + oldTax + ") " + requisitionTax);
            return requisitionTax;
        }

        if (isOldTax)
        {
            return null;
        }

        //	Create New
        requisitionTax = new X_M_RequisitionTax(line.GetCtx(), 0, trxName);
        requisitionTax.Set_TrxName(trxName);
        requisitionTax.SetClientOrg(line);
        requisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_M_Requisition_ID, line.M_Requisition_ID);
        requisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_C_Tax_ID, line.C_Tax_ID);
        Log.Fine("(new) " + requisitionTax);
        return requisitionTax;
    }

    /// <summary>
    /// Reproduces the absent <c>MRequisitionTax.calculateTaxFromLines()</c> for a tax row of this requisition.
    /// </summary>
    /// <param name="requisitionTax">Requisition tax row.</param>
    /// <returns>True when the tax was calculated.</returns>
    /// <remarks>Java's <c>getParent()</c> is this instance and the dead <c>if (taxBaseAmt == null)</c> guard is omitted
    /// (see the type remarks).</remarks>
    private bool CalculateTaxFromLines(X_M_RequisitionTax requisitionTax)
    {
        var taxBaseAmt = 0m;
        var taxAmt = 0m;
        var tax = GetTax(requisitionTax);
        var documentLevel = tax.IsDocumentLevel == "Y";

        foreach (var requisitionLine in GetLines())
        {
            taxBaseAmt += requisitionLine.LineNetAmt ?? 0m;
            if (!documentLevel) // calculate line tax
            {
                taxAmt += tax.CalculateTax(requisitionLine.LineNetAmt,
                    requisitionTax.IsTaxIncluded == "Y", GetPrecision());
            }
        }

        //	Calculate Tax
        if (documentLevel) //	document level
        {
            taxAmt = tax.CalculateTax(taxBaseAmt, requisitionTax.IsTaxIncluded == "Y", GetPrecision());
        }

        requisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_TaxAmt, taxAmt);

        //	Set Base
        if (requisitionTax.IsTaxIncluded == "Y")
        {
            requisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_TaxBaseAmt, taxBaseAmt - taxAmt);
        }
        else
        {
            requisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_TaxBaseAmt, taxBaseAmt);
        }

        Log.Fine(requisitionTax.ToString());
        return true;
    }

    // ---------------------------------------------------------------- document processing

    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        processMessage = null;
        var engine = new DocumentEngine(this, DocStatus);
        return engine.ProcessIt(processAction, DocAction);
    }

    /// <summary>Unlock Document.</summary>
    /// <returns>True if success.</returns>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        Processing = "N"; //	setProcessing(false)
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
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var lines = GetLines();

        //	Invalid
        if (AD_User_ID == 0
            || M_PriceList_ID == 0
            || M_Warehouse_ID == 0)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        if (lines.Length == 0)
        {
            throw new AdempiereException("@NoLines@");
        }

        //	Std Period open?
        MPeriod.TestPeriodOpen(GetCtx(), DateDoc, DOCBASETYPE_PurchaseRequisition, AD_Org_ID);

        //	Add up Amounts
        var precision = MPriceList.GetStandardPrecision(GetCtx(), M_PriceList_ID);
        var totalLines = 0m;
        foreach (var line in lines)
        {
            var lineNet = (line.Qty ?? 0m) * (line.PriceActual ?? 0m);
            lineNet = Math.Round(lineNet, precision, MidpointRounding.AwayFromZero);
            if (lineNet != (line.LineNetAmt ?? 0m))
            {
                line.LineNetAmt = lineNet;
                line.SaveEx();
            }

            totalLines += line.LineNetAmt ?? 0m;
        }

        if (totalLines != (TotalLines ?? 0m))
        {
            TotalLines = totalLines;
            SaveEx();
        }

        if (!CalculateTaxTotal())
        {
            processMessage = "Error calculating tax";
            return DocActionInterface.STATUS_Invalid;
        }

        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        justPrepared = true;
        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        Log.Info("approveIt - " + ToString());
        IsApproved = "Y"; //	setIsApproved(true)
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        IsApproved = "N"; //	setIsApproved(false)
        return true;
    }

    /// <summary>Complete Document.</summary>
    /// <returns>New status (Complete, In Progress, Invalid, Waiting ..).</returns>
    public string? CompleteIt()
    {
        //	Re-Check
        if (!justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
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

        Log.Info(ToString());

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            processMessage = valid;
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
            DateDoc = DateTime.Now; //	new Timestamp (System.currentTimeMillis())
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            //	Java calls DB.getDocumentNo(getC_DocType_ID(), get_TrxName(), true, this) and assigns the returned
            //	number; DB.getDocumentNo is not ported, so the definite number cannot be assigned.
            Log.Warning("IsOverwriteSeqOnComplete is set but DB.getDocumentNo is not ported - number not overwritten");
        }
    }

    /// <summary>Void Document. Same as Close.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        Log.Info("voidIt - " + ToString());
        // Before Void
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (processMessage is not null)
        {
            return false;
        }

        if (!CloseIt())
        {
            return false;
        }

        // After Void
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Close Document. Cancel not delivered Quantities.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        Log.Info("closeIt - " + ToString());
        // Before Close
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (processMessage is not null)
        {
            return false;
        }

        //	Close Not delivered Qty
        var lines = GetLines();
        var totalLines = 0m;
        foreach (var line in lines)
        {
            var finalQty = line.Qty;
            if (line.C_OrderLine_ID == 0)
            {
                finalQty = 0m;
            }
            else
            {
                var ol = new MOrderLine(GetCtx(), line.C_OrderLine_ID, Get_TrxName());
                finalQty = ol.QtyOrdered;
            }

            //	final qty is not line qty
            if ((finalQty ?? 0m) != (line.Qty ?? 0m))
            {
                var description = line.Description;
                if (description is null)
                {
                    description = "";
                }

                description += " [" + line.Qty + "]";
                line.Description = description;
                line.Qty = finalQty;
                //	Java: line.setLineNetAmt() - the absent MRequisitionLine recomputes qty * priceActual.
                line.LineNetAmt = (line.Qty ?? 0m) * (line.PriceActual ?? 0m);
                line.SaveEx();
            }

            totalLines += line.LineNetAmt ?? 0m;
        }

        if (totalLines != (TotalLines ?? 0m))
        {
            TotalLines = totalLines;
            SaveEx();
        }

        // After Close
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse Correction.</summary>
    /// <returns>True if success.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info("reverseCorrectIt - " + ToString());
        // Before reverseCorrect
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (processMessage is not null)
        {
            return false;
        }

        // After reverseCorrect
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (processMessage is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>True if success.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info("reverseAccrualIt - " + ToString());
        // Before reverseAccrual
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (processMessage is not null)
        {
            return false;
        }

        // After reverseAccrual
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (processMessage is not null)
        {
            return false;
        }

        return false;
    }

    /// <summary>Re-activate.</summary>
    /// <returns>True if success.</returns>
    public bool ReActivateIt()
    {
        Log.Info("reActivateIt - " + ToString());
        // Before reActivate
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (processMessage is not null)
        {
            return false;
        }

        Processed = "N"; //	setProcessed(false)

        // After reActivate
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    // ---------------------------------------------------------------- summary / document info

    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(DocumentNo);
        //	 - User
        sb.Append(" - ").Append(GetUserName());
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "TotalLines")).Append("=").Append(TotalLines)
            .Append(" (#").Append(GetLines().Length).Append(")");
        //	 - Description
        var description = Description;
        if (description is not null && description.Length > 0)
        {
            sb.Append(" - ").Append(description);
        }

        return sb.ToString();
    }

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg() => processMessage;

    /// <summary>Get Document Owner.</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID() => AD_User_ID;

    /// <summary>Get Document Currency.</summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        var pl = MPriceList.Get(GetCtx(), M_PriceList_ID, Get_TrxName());
        return pl.C_Currency_ID;
    }

    /// <summary>Get Document Approval Amount.</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt() => TotalLines;

    /// <summary>Get User Name.</summary>
    /// <returns>User name.</returns>
    public string? GetUserName() => MUser.Get(GetCtx(), AD_User_ID).Name;

    /// <summary>Document Status is Complete or Closed.</summary>
    /// <returns>True if CO, CL or RE.</returns>
    public bool IsComplete()
    {
        var ds = DocStatus;
        return DocActionInterface.STATUS_Completed == ds
               || DocActionInterface.STATUS_Closed == ds
               || DocActionInterface.STATUS_Reversed == ds;
    }

    /// <summary>Get Taxes.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>The tax rows of this requisition.</returns>
    /// <remarks>Java returns <c>List&lt;MRequisitionTax&gt;</c>; the absent model class is replaced by the generated
    /// record of the same table.</remarks>
    public List<X_M_RequisitionTax> GetTaxes(bool requery)
    {
        var cached = taxes;
        if (cached is not null && !requery)
        {
            return cached;
        }

        var list = new Query(GetCtx(), X_M_RequisitionTax.Table_Name, "M_Requisition_ID = ?", Get_TrxName())
            .SetParameters(GetID())
            .List<X_M_RequisitionTax>();
        taxes = list;
        return list;
    }

    /// <summary>Calculate Tax and Total.</summary>
    /// <returns>True if tax total calculated.</returns>
    public bool CalculateTaxTotal()
    {
        Log.Fine("");
        //	Delete Taxes
        DB.ExecuteUpdateEx("DELETE M_RequisitionTax WHERE M_Requisition_ID = ? ",
            new object?[] { M_Requisition_ID }, Get_TrxName());
        taxes = null;

        //	Lines
        var totalLines = 0m;
        var taxList = new List<int>();
        var requisitionLines = GetLines();
        foreach (var requisitionLine in requisitionLines)
        {
            if (!taxList.Contains(requisitionLine.C_Tax_ID))
            {
                //	current Tax (Java's Optional.ofNullable(...).isPresent() is a plain null test)
                var requisitionTax = GetRequisitionTax(requisitionLine, false, Get_TrxName());
                if (requisitionTax is not null)
                {
                    requisitionTax.IsTaxIncluded = IsTaxIncluded() ? "Y" : "N";
                    if (!CalculateTaxFromLines(requisitionTax))
                    {
                        return false;
                    }

                    requisitionTax.SaveEx();
                    taxList.Add(requisitionLine.C_Tax_ID);
                }
            }

            totalLines += requisitionLine.LineNetAmt ?? 0m;
        }

        //	Taxes
        var grandTotal = totalLines;
        foreach (var requisitionTax in GetTaxes(true))
        {
            var tax = GetTax(requisitionTax);
            if (tax.IsSummary == "Y")
            {
                var childTaxes = tax.GetChildTaxes(false);
                if (childTaxes is not null)
                {
                    foreach (var childrenTax in childTaxes)
                    {
                        var taxAmount = childrenTax.CalculateTax(requisitionTax.TaxBaseAmt,
                            IsTaxIncluded(), GetPrecision());
                        var newRequisitionTax = new X_M_RequisitionTax(GetCtx(), 0, Get_TrxName());
                        newRequisitionTax.SetClientOrg(this);
                        newRequisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_M_Requisition_ID,
                            M_Requisition_ID);
                        newRequisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_C_Tax_ID,
                            childrenTax.C_Tax_ID);
                        newRequisitionTax.IsTaxIncluded = IsTaxIncluded() ? "Y" : "N";
                        newRequisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_TaxBaseAmt,
                            requisitionTax.TaxBaseAmt);
                        newRequisitionTax.Set_ValueOfColumn(X_M_RequisitionTax.COLUMNNAME_TaxAmt, taxAmount);
                        newRequisitionTax.SaveEx();
                        if (!IsTaxIncluded())
                        {
                            grandTotal += taxAmount;
                        }
                    }
                }

                requisitionTax.DeleteEx(true, Get_TrxName());
                requisitionTax.SaveEx();
            }
            else
            {
                if (!IsTaxIncluded())
                {
                    grandTotal += requisitionTax.TaxAmt ?? 0m;
                }
            }
        }

        TotalLines = totalLines;
        GrandTotal = grandTotal;
        return true;
    }

    /// <summary>Get Currency Precision.</summary>
    /// <returns>Precision.</returns>
    public int GetPrecision() => MCurrency.GetStdPrecision(GetCtx(), GetC_Currency_ID());

    /// <summary>Is Tax Included.</summary>
    /// <returns>True when the price list includes tax.</returns>
    public bool IsTaxIncluded()
    {
        var cached = priceList;
        if (cached is not null)
        {
            return cached.IsTaxIncluded == "Y";
        }

        var loaded = GetM_PriceList();
        priceList = loaded;
        return loaded.IsTaxIncluded == "Y";
    }

    // ---------------------------------------------------------------- DocAction contract

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java <c>PO.setDocAction</c>).</summary>
    /// <param name="docAction">Document action.</param>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <summary>Returns the document action (DocAction contract).</summary>
    /// <returns>Document action.</returns>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    /// <returns>Document number.</returns>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    /// <returns>Table id.</returns>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    /// <returns>Logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();
}
