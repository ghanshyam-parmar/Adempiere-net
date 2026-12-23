using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

// The generated X_M_Movement exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Inventory Movement Model.
/// Port of <c>org.compiere.model.MMovement</c> (1,063 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -> <see cref="DateTime"/>?;
/// <c>StringBuffer</c> -> <see cref="StringBuilder"/>; <c>Env.ZERO</c> -> <c>0m</c>;
/// <c>System.currentTimeMillis()</c> -> <see cref="DateTime.Now"/>; <c>java.util.Arrays.stream</c> pipelines are
/// written as plain <c>foreach</c> loops with the same order of effects.</description></item>
/// <item><description>The Java generated <c>X_M_Movement</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are not
/// emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. <c>MDocType.DOCBASETYPE_MaterialMovement</c> is not declared by the ported <see cref="MDocType"/>, so
/// <c>DOCBASETYPE_MaterialMovement</c> is declared here with the Java value (<c>"MMM"</c>).</description></item>
/// <item><description><c>MMovementLine</c>, <c>MMovementLineMA</c> and <c>MMovementConfirm</c> are not ported; the
/// generated <see cref="X_M_MovementLine"/>/<see cref="X_M_MovementLineMA"/>/<see cref="X_M_MovementConfirm"/>
/// records plus <see cref="Query"/> are used instead. The line helpers of <c>MMovementLine</c> -
/// <c>getProduct()</c>, <c>addDescription()</c>, <c>setMovementQty()</c>'s UOM-precision enforcement and
/// <c>beforeSave</c> - are inlined where this class needs them, and <c>getM_AttributeSetInstanceTo_ID()</c> is the
/// generated property (its Java override returns the column unchanged).</description></item>
/// <item><description><c>MMovementConfirm.create(...)</c>, <c>reverseCorrectIt()</c>, <c>getLines()</c> and the
/// <c>setM_Movement_ID</c>/<c>setIsReversal</c> writes of the confirmations cannot be ported without the absent model:
/// <see cref="PrepareIt"/> does not create the confirmation and the confirmation-reversal block of
/// <see cref="ReverseIt"/> is omitted (documented GAP at the call sites). Reading the confirmations and their
/// processed/document-number state is ported.</description></item>
/// <item><description><c>DB.getDocumentNo(...)</c> is not ported: <see cref="SetDefiniteDocumentNo"/> keeps Java's
/// overwrite-date behaviour but logs a warning instead of assigning the definite document number.
/// <c>Env.getContextAsDate(ctx, "#Date")</c> has no counterpart in the ported <see cref="Env"/>;
/// <see cref="GetContextAsDate"/> reproduces it. Java's <c>Optional</c> wrapper becomes a plain nullable date.</description></item>
/// <item><description>Java's <c>createPDF(File)</c> always returns <see langword="null"/>; <see cref="CreatePDF"/> does
/// the same because the report engine is not ported. <c>MTransaction</c> is the ported model class, so its constructor
/// and <c>Save()</c> are used; the generated <c>M_*Line_ID</c>/<c>M_MovementLine_ID</c> columns it writes are set
/// through the public <c>Set_ValueOfColumn</c> (Java's protected <c>set_ValueNoCheck</c> on another instance).
/// <c>serialVersionUID</c> is omitted.</description></item>
/// </list>
/// <para>Omitted Java members: <c>createConfirmation()</c> (returns the confirmation created by the absent
/// <c>MMovementConfirm</c>), the confirmation-reversal block of <c>reverseIt</c>, and the private, never-called
/// <c>isSameCostDimension(MAcctSchema, MTransaction, MTransaction)</c> whose only job is to decide a costing dimension
/// the ported cost engine already computes in <c>CostDimension</c>.</para>
/// </remarks>
public class MMovement : X_M_Movement, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Document base type of an inventory movement (Java <c>MDocType.DOCBASETYPE_MaterialMovement</c>).</summary>
    private const string DOCBASETYPE_MaterialMovement = "MMM";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMovement));

    /// <summary>Lines.</summary>
    private X_M_MovementLine[]? movementLines;

    /// <summary>Confirmations (Java's <c>MMovementConfirm[]</c>; the absent model is replaced by the generated record).</summary>
    private X_M_MovementConfirm[]? movementConfirms;

    /// <summary>Process Message.</summary>
    private string? processMessage;

    /// <summary>Just Prepared Flag.</summary>
    private bool justPrepared;

    /// <summary>Reversal Flag (not a column).</summary>
    private bool m_reversal;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="movementId">Id.</param>
    /// <param name="trxName">Transaction.</param>
    public MMovement(IDictionary<string, object?> ctx, int movementId, string? trxName)
        : base(ctx, movementId, trxName)
    {
        if (movementId == 0)
        {
            //	setC_DocType_ID (0);
            DocAction = DocActionInterface.ACTION_Complete; //	CO
            DocStatus = DocActionInterface.STATUS_Drafted; //	DR
            IsApproved = "N";
            IsInTransit = "N";
            MovementDate = DateTime.Now; // @#Date@
            Posted = "N";
            Processed = "N";
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MMovement(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get Lines.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Array of lines.</returns>
    /// <remarks>Java returns <c>MMovementLine[]</c>; the absent model class is replaced by the generated record.</remarks>
    public X_M_MovementLine[] GetLines(bool requery)
    {
        var cachedLines = movementLines;
        if (cachedLines is not null && !requery)
        {
            foreach (var line in cachedLines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return cachedLines;
        }

        //
        const string whereClause = "M_Movement_ID=?";
        movementLines = [.. new Query(GetCtx(), X_M_MovementLine.Table_Name, whereClause, Get_TrxName())
            .SetParameters(M_Movement_ID)
            .SetOrderBy(X_M_MovementLine.COLUMNNAME_Line)
            .List<X_M_MovementLine>()];
        return movementLines;
    }

    /// <summary>Get Confirmations.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Array of Confirmations.</returns>
    /// <remarks>Java returns <c>MMovementConfirm[]</c>; the absent model class is replaced by the generated record.</remarks>
    public X_M_MovementConfirm[] GetConfirmations(bool requery)
    {
        var cachedConfirms = movementConfirms;
        if (cachedConfirms is not null && !requery)
        {
            return cachedConfirms;
        }

        movementConfirms = [.. new Query(GetCtx(), X_M_MovementConfirm.Table_Name, "M_Movement_ID=?", Get_TrxName())
            .SetParameters(GetID())
            .List<X_M_MovementConfirm>()];
        return movementConfirms;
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

    /// <summary>Get Document Info (untranslated).</summary>
    /// <returns>Document info.</returns>
    public string? GetDocumentInfo()
    {
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        return dt.Name + " " + GetDocumentNo();
    }

    /// <summary>Create PDF.</summary>
    /// <returns>The file path, or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>ReportEngine</c> is not ported; the Java null path is returned.</remarks>
    public string? CreatePDF()
    {
        Log.Fine("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_DocType_ID == 0)
        {
            var docTypes = MDocType.GetOfDocBaseType(GetCtx(), DOCBASETYPE_MaterialMovement);
            if (docTypes.Length > 0) //	get first
            {
                C_DocType_ID = docTypes[0].C_DocType_ID;
            }
            else
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@NotFound@ @C_DocType_ID@"));
                return false;
            }
        }

        return true;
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

        const string sql = "UPDATE M_MovementLine SET Processed=? WHERE M_Movement_ID=?";
        var noLine = DB.ExecuteUpdateEx(sql, new object?[] { processed ? "Y" : "N", GetID() }, Get_TrxName());
        movementLines = null;
        Log.Fine("Processed=" + processed + " - Lines=" + noLine);
    }

    /**************************************************************************
     * 	Process document
     *	@param processAction document action
     *	@return true if performed
     */
    /// <summary>Process document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        processMessage = null;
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
        DocAction = DocActionInterface.ACTION_Prepare;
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

        var docType = MDocType.Get(GetCtx(), C_DocType_ID);

        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), MovementDate, docType.DocBaseType, AD_Org_ID))
        {
            processMessage = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        var lines = GetLines(false);
        if (lines.Length == 0)
        {
            processMessage = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Confirmation
        if (docType.IsInTransit == "Y" && !IsReversal())
        {
            // GAP: createConfirmation() is omitted - MMovementConfirm.create(move, checkExisting) is not ported.
        }

        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (processMessage is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        justPrepared = true;
        if (DocActionInterface.ACTION_Complete != GetDocAction())
        {
            DocAction = DocActionInterface.ACTION_Complete;
        }

        return DocActionInterface.STATUS_InProgress;
    }

    /// <summary>Approve Document.</summary>
    /// <returns>True if success.</returns>
    public bool ApproveIt()
    {
        Log.Info(ToString());
        IsApproved = "Y";
        return true;
    }

    /// <summary>Reject Approval.</summary>
    /// <returns>True if success.</returns>
    public bool RejectIt()
    {
        Log.Info(ToString());
        IsApproved = "N";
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

        //	Outstanding (not processed) Incoming Confirmations ?
        var confirms = GetConfirmations(true);
        foreach (var movementConfirm in confirms)
        {
            if (movementConfirm.Processed != "Y")
            {
                processMessage = "Open: @M_MovementConfirm_ID@ - " + movementConfirm.DocumentNo;
                return DocActionInterface.STATUS_InProgress;
            }
        }

        //	Implicit Approval
        if (IsApproved != "Y")
        {
            ApproveIt();
        }

        Log.Info(ToString());

        //
        var lines = GetLines(false);
        foreach (var movementLine in lines)
        {
            MTransaction? transactionFrom = null;

            //	Stock Movement - Counterpart MOrder.reserveStock
            //	Java: MProduct product = movementLine.getProduct(); the absent MMovementLine helper is replaced by a load.
            var product = MProduct.Get(GetCtx(), movementLine.M_Product_ID);
            if (product is not null && product.IsStocked == "Y")
            {
                //	Ignore the Material Policy when is Reverse Correction
                if (!IsReversal())
                {
                    CheckMaterialPolicy(movementLine);
                }

                if (movementLine.M_AttributeSetInstance_ID == 0)
                {
                    var movementLineMAS = GetMovementLineMA(movementLine.M_MovementLine_ID);
                    foreach (var movementLineMA in movementLineMAS)
                    {
                        //
                        var locator = MLocator.Get(GetCtx(), movementLine.M_Locator_ID)!;
                        var locatorTo = MLocator.Get(GetCtx(), movementLine.M_LocatorTo_ID)!;
                        //Update Storage
                        if (!MStorage.Add(GetCtx(), locator.M_Warehouse_ID,
                                movementLine.M_Locator_ID,
                                movementLine.M_Product_ID,
                                movementLineMA.M_AttributeSetInstance_ID, 0,
                                -(movementLineMA.MovementQty ?? 0m), 0m, 0m, Get_TrxName()))
                        {
                            processMessage = "Cannot correct Inventory (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }

                        var attributeSetInstanceToId = movementLine.M_AttributeSetInstanceTo_ID;
                        //only can be same asi if locator is different
                        if (attributeSetInstanceToId == 0 && movementLine.M_Locator_ID != movementLine.M_LocatorTo_ID)
                        {
                            attributeSetInstanceToId = movementLineMA.M_AttributeSetInstance_ID;
                        }

                        //Update Storage
                        if (!MStorage.Add(GetCtx(), locatorTo.M_Warehouse_ID,
                                movementLine.M_LocatorTo_ID,
                                movementLine.M_Product_ID,
                                attributeSetInstanceToId, 0,
                                movementLineMA.MovementQty ?? 0m, 0m, 0m, Get_TrxName()))
                        {
                            processMessage = "Cannot correct Inventory (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }

                        //
                        transactionFrom = new MTransaction(GetCtx(), locator.AD_Org_ID,
                            MTransaction.MOVEMENTTYPE_MovementFrom,
                            movementLine.M_Locator_ID, movementLine.M_Product_ID,
                            movementLineMA.M_AttributeSetInstance_ID,
                            -(movementLineMA.MovementQty ?? 0m), MovementDate, Get_TrxName());
                        transactionFrom.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_MovementLine_ID,
                            movementLine.M_MovementLine_ID);
                        if (!transactionFrom.Save())
                        {
                            processMessage = "Transaction From not inserted (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }

                        var transactionTo = new MTransaction(GetCtx(), locatorTo.AD_Org_ID,
                            MTransaction.MOVEMENTTYPE_MovementTo,
                            movementLine.M_LocatorTo_ID, movementLine.M_Product_ID, attributeSetInstanceToId,
                            movementLineMA.MovementQty ?? 0m, MovementDate, Get_TrxName());
                        //	Java calls transactionTo.setAD_Org_ID(locatorTo.getAD_Org_ID()) again; the constructor
                        //	already set it and AD_Org_ID is getter-only on the generated base, so the redundant call is
                        //	omitted.
                        transactionTo.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_MovementLine_ID,
                            movementLine.M_MovementLine_ID);
                        if (!transactionTo.Save())
                        {
                            processMessage = "Transaction To not inserted (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }
                    }
                }

                //	Fallback - We have ASI
                if (transactionFrom is null)
                {
                    var locator = MLocator.Get(GetCtx(), movementLine.M_Locator_ID)!;
                    var locatorTo = MLocator.Get(GetCtx(), movementLine.M_LocatorTo_ID)!;
                    //Update Storage
                    if (!MStorage.Add(GetCtx(), locator.M_Warehouse_ID,
                            movementLine.M_Locator_ID,
                            movementLine.M_Product_ID,
                            movementLine.M_AttributeSetInstance_ID, 0,
                            -(movementLine.MovementQty ?? 0m), 0m, 0m, Get_TrxName()))
                    {
                        processMessage = "Cannot correct Inventory (MA)";
                        return DocActionInterface.STATUS_Invalid;
                    }

                    //Update Storage
                    if (!MStorage.Add(GetCtx(), locatorTo.M_Warehouse_ID,
                            movementLine.M_LocatorTo_ID,
                            movementLine.M_Product_ID,
                            movementLine.M_AttributeSetInstanceTo_ID, 0,
                            movementLine.MovementQty ?? 0m, 0m, 0m, Get_TrxName()))
                    {
                        processMessage = "Cannot correct Inventory (MA)";
                        return DocActionInterface.STATUS_Invalid;
                    }

                    //
                    transactionFrom = new MTransaction(GetCtx(), locator.AD_Org_ID,
                        MTransaction.MOVEMENTTYPE_MovementFrom,
                        movementLine.M_Locator_ID, movementLine.M_Product_ID,
                        movementLine.M_AttributeSetInstance_ID,
                        -(movementLine.MovementQty ?? 0m), MovementDate, Get_TrxName());
                    transactionFrom.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_MovementLine_ID,
                        movementLine.M_MovementLine_ID);
                    if (!transactionFrom.Save())
                    {
                        processMessage = "Transaction From not inserted";
                        return DocActionInterface.STATUS_Invalid;
                    }

                    var transactionTo = new MTransaction(GetCtx(), locatorTo.AD_Org_ID,
                        MTransaction.MOVEMENTTYPE_MovementTo,
                        movementLine.M_LocatorTo_ID, movementLine.M_Product_ID,
                        movementLine.M_AttributeSetInstanceTo_ID,
                        movementLine.MovementQty ?? 0m, MovementDate, Get_TrxName());
                    transactionTo.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_MovementLine_ID,
                        movementLine.M_MovementLine_ID);
                    //	Java repeats setAD_Org_ID here as well; see the note above.
                    if (!transactionTo.Save())
                    {
                        processMessage = "Transaction To not inserted";
                        return DocActionInterface.STATUS_Invalid;
                    }
                } //	Fallback
            } // product stock
        } //	for all lines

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
        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_Close;
        return DocActionInterface.STATUS_Completed;
    }

    /// <summary>Set the definite document number after completed.</summary>
    private void SetDefiniteDocumentNo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        if (docType.IsOverwriteDateOnComplete == "Y")
        {
            MovementDate = DateTime.Now;
        }

        if (docType.IsOverwriteSeqOnComplete == "Y")
        {
            var isOverwrite = !IsReversal() || (IsReversal() && docType.IsCopyDocNoOnReversal != "Y");
            if (isOverwrite)
            {
                // GAP: DB.getDocumentNo(C_DocType_ID, trxName, true, this) is not ported.
                Log.Warning("Definite document number not assigned - DB.getDocumentNo is not ported");
            }
        }
    }

    /// <summary>Check Material Policy. Sets line ASI.</summary>
    /// <param name="line">Movement line.</param>
    private void CheckMaterialPolicy(X_M_MovementLine line)
    {
        var no = DeleteMovementLineMA(line.M_MovementLine_ID, Get_TrxName());
        if (no > 0)
        {
            Log.Config("Delete old #" + no);
        }

        var needSave = false;

        //	Attribute Set Instance
        if (line.M_AttributeSetInstance_ID == 0)
        {
            var product = MProduct.Get(GetCtx(), line.M_Product_ID)!;
            var issuePolicy = product.GetMMPolicy();
            var storages = MStorage.GetWarehouse(GetCtx(), 0, line.M_Product_ID, 0,
                null, MProductCategory.MMPOLICY_FiFo == issuePolicy, true, line.M_Locator_ID, Get_TrxName());

            var qtyToDeliver = line.MovementQty ?? 0m;

            foreach (var storage in storages)
            {
                if ((storage.QtyOnHand ?? 0m) >= qtyToDeliver)
                {
                    var movementLineMA = CreateMovementLineMA(line,
                        storage.M_AttributeSetInstance_ID,
                        qtyToDeliver);
                    movementLineMA.SaveEx();
                    qtyToDeliver = 0m;
                    Log.Fine(movementLineMA + ", QtyToDeliver=" + qtyToDeliver);
                }
                else
                {
                    var movementLineMA = CreateMovementLineMA(line,
                        storage.M_AttributeSetInstance_ID,
                        storage.QtyOnHand ?? 0m);
                    movementLineMA.SaveEx();
                    qtyToDeliver -= storage.QtyOnHand ?? 0m;
                    Log.Fine(movementLineMA + ", QtyToDeliver=" + qtyToDeliver);
                }

                if (qtyToDeliver == 0m)
                {
                    break;
                }
            }

            //	No AttributeSetInstance found for remainder
            if (qtyToDeliver != 0m)
            {
                //deliver using new asi
                MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_MovementLine.Table_ID, false,
                    line.M_AttributeSetInstance_ID);
                var attributeSetInstance = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
                var attributeSetInstanceId = attributeSetInstance.M_AttributeSetInstance_ID;
                var movementLineMA = CreateMovementLineMA(line, attributeSetInstanceId, qtyToDeliver);
                movementLineMA.SaveEx();
                Log.Fine("##: " + movementLineMA);
            }
        } //	attributeSetInstance

        if (needSave)
        {
            line.SaveEx();
        }
    }

    /// <summary>Void Document.</summary>
    /// <returns>True if success.</returns>
    public bool VoidIt()
    {
        Log.Info(ToString());
        // Before Void
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (processMessage is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed == GetDocStatus()
            || DocActionInterface.STATUS_Reversed == GetDocStatus()
            || DocActionInterface.STATUS_Voided == GetDocStatus())
        {
            processMessage = "Document Closed: " + GetDocStatus();
            return false;
        }

        //	Not Processed
        if (DocActionInterface.STATUS_Drafted == GetDocStatus()
            || DocActionInterface.STATUS_Invalid == GetDocStatus()
            || DocActionInterface.STATUS_InProgress == GetDocStatus()
            || DocActionInterface.STATUS_Approved == GetDocStatus()
            || DocActionInterface.STATUS_NotApproved == GetDocStatus())
        {
            //	Set lines to 0
            var lines = GetLines(false);
            for (var i = 0; i < lines.Length; i++)
            {
                var movementLine = lines[i];
                var oldMovementLine = movementLine.MovementQty ?? 0m;
                if (oldMovementLine != 0m)
                {
                    movementLine.MovementQty = 0m;
                    AddLineDescription(movementLine, "Void (" + oldMovementLine + ")");
                    movementLine.SaveEx();
                }
            }
        }
        else
        {
            return ReverseCorrectIt();
        }

        // After Void
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (processMessage is not null)
        {
            return false;
        }

        SetProcessed(true);
        DocAction = DocActionInterface.ACTION_None;
        return true;
    }

    /// <summary>Close Document.</summary>
    /// <returns>True if success.</returns>
    public bool CloseIt()
    {
        Log.Info(ToString());
        // Before Close
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (processMessage is not null)
        {
            return false;
        }

        //	Close Not delivered Qty
        DocAction = DocActionInterface.ACTION_None;

        // After Close
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Create reversal based on whether the reversal is accrual or not.</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal movement, or <see langword="null"/> on failure.</returns>
    public MMovement? ReverseIt(bool isAccrual)
    {
        var loginDate = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDate : MovementDate;
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, docType.DocBaseType, AD_Org_ID);
        //	Deep Copy
        var reversalMovement = new MMovement(GetCtx(), 0, Get_TrxName());
        PO.CopyValues(this, reversalMovement);
        reversalMovement.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
        reversalMovement.DocStatus = DocActionInterface.STATUS_Drafted;
        reversalMovement.DocAction = DocActionInterface.ACTION_Complete;
        reversalMovement.IsApproved = "N";
        reversalMovement.IsInTransit = "N";
        reversalMovement.Posted = "N";
        reversalMovement.Processed = "N";
        reversalMovement.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        reversalMovement.AddDescription("{->" + GetDocumentNo() + ")");
        //FR [ 1948157  ]
        reversalMovement.Reversal_ID = M_Movement_ID;
        reversalMovement.SetReversal(true);
        //	Set Document No from flag
        if (docType.IsCopyDocNoOnReversal == "Y")
        {
            reversalMovement.DocumentNo = GetDocumentNo() + Msg.GetMsg(reversalMovement.GetCtx(), "^");
        }

        //
        if (!reversalMovement.Save())
        {
            processMessage = "Could not create Movement Reversal";
            return null;
        }

        reversalMovement.SetReversal(true);

        //	Reverse Line Qty
        foreach (var movementLine in GetLines(true))
        {
            var reversalMovementLine = new X_M_MovementLine(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(movementLine, reversalMovementLine);
            reversalMovementLine.SetClientOrg(movementLine.AD_Client_ID, movementLine.AD_Org_ID);
            reversalMovementLine.Set_ValueOfColumn(X_M_MovementLine.COLUMNNAME_M_Movement_ID,
                reversalMovement.M_Movement_ID);
            // store original (voided/reversed) document line
            reversalMovementLine.ReversalLine_ID = movementLine.M_MovementLine_ID;
            reversalMovementLine.MovementQty = -(movementLine.MovementQty ?? 0m);
            reversalMovementLine.TargetQty = -(movementLine.TargetQty ?? 0m);
            reversalMovementLine.ScrappedQty = -(movementLine.ScrappedQty ?? 0m);
            reversalMovementLine.ConfirmedQty = -(movementLine.ConfirmedQty ?? 0m);
            reversalMovementLine.Processed = "N";
            reversalMovementLine.SaveEx();

            //	We need revert MA
            var mas = GetMovementLineMA(movementLine.M_MovementLine_ID);
            foreach (var lineMA in mas)
            {
                CreateMovementLineMA(reversalMovementLine, lineMA.M_AttributeSetInstance_ID,
                    -(lineMA.MovementQty ?? 0m)).SaveEx();
            }
        }

        // GAP: Java reverses the movement confirmations here (MMovementConfirm.reverseCorrectIt(), then re-links the
        // confirmation lines and sets M_Movement_ID/IsReversal on the confirmations). MMovementConfirm and
        // MMovementLineConfirm are not ported, so this block is omitted.

        if (!reversalMovement.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            processMessage = "Reversal ERROR: " + reversalMovement.GetProcessMsg();
            return null;
        }

        reversalMovement.CloseIt();
        reversalMovement.DocStatus = DocActionInterface.STATUS_Reversed;
        reversalMovement.DocAction = DocActionInterface.ACTION_None;
        reversalMovement.SaveEx();
        processMessage = reversalMovement.GetDocumentNo();

        //	Update Reversed (this)
        AddDescription("(" + reversalMovement.GetDocumentNo() + "<-)");
        Reversal_ID = reversalMovement.M_Movement_ID;
        SetProcessed(true);
        DocStatus = DocActionInterface.STATUS_Reversed; //	may come from void
        DocAction = DocActionInterface.ACTION_None;

        return reversalMovement;
    }

    /// <summary>Reverse Correction.</summary>
    /// <returns>False.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        // Before reverseCorrect
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (processMessage is not null)
        {
            return false;
        }

        var reversalMovement = ReverseIt(false);
        if (reversalMovement is null)
        {
            return false;
        }

        processMessage = reversalMovement.GetDocumentNo();

        // After reverseCorrect
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Reverse Accrual - none.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());
        // Before reverseAccrual
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (processMessage is not null)
        {
            return false;
        }

        var reversalMovement = ReverseIt(true);
        if (reversalMovement is null)
        {
            return false;
        }

        // After reverseAccrual
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (processMessage is not null)
        {
            return false;
        }

        return true;
    }

    /// <summary>Re-activate.</summary>
    /// <returns>False.</returns>
    public bool ReActivateIt()
    {
        Log.Info(ToString());
        // Before reActivate
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (processMessage is not null)
        {
            return false;
        }

        // After reActivate
        processMessage = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (processMessage is not null)
        {
            return false;
        }

        return false;
    }

    /*************************************************************************
     * 	Get Summary
     *	@return Summary of Document
     */
    /// <summary>Get Summary.</summary>
    /// <returns>Summary of Document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(GetDocumentNo());
        //	: Total Lines = 123.00 (#1)
        sb.Append(": ")
            .Append(Msg.Translate(GetCtx(), "ApprovalAmt")).Append("=").Append(GetApprovalAmt())
            .Append(" (#").Append(GetLines(false).Length).Append(")");
        //	 - Description
        if (!string.IsNullOrEmpty(Description))
        {
            sb.Append(" - ").Append(Description);
        }

        return sb.ToString();
    }

    /// <summary>Get Process Message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg()
    {
        return processMessage;
    }

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        return CreatedBy;
    }

    /// <summary>Get Document Currency.</summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        //	Java: MPriceList pl = MPriceList.get(getCtx(), getM_PriceList_ID()); return pl.getC_Currency_ID();
        return 0;
    }

    /// <summary>Set Reversal.</summary>
    /// <param name="reversal">Reversal.</param>
    public void SetReversal(bool reversal)
    {
        m_reversal = reversal;
    }

    /// <summary>Is Reversal.</summary>
    /// <returns>Reversal.</returns>
    public bool IsReversal()
    {
        return m_reversal;
    }

    /// <summary>Document Status is Complete or Closed.</summary>
    /// <returns><see langword="true"/> if CO, CL or RE.</returns>
    public bool IsComplete()
    {
        var ds = GetDocStatus();
        return DocActionInterface.STATUS_Completed == ds
               || DocActionInterface.STATUS_Closed == ds
               || DocActionInterface.STATUS_Reversed == ds;
    }

    // ---------------------------------------------------------------- generated record surrogates

    /// <summary>Returns the material allocations of a movement line.</summary>
    /// <param name="mMovementLineId">Movement line.</param>
    /// <returns>The allocation rows.</returns>
    /// <remarks>Java <c>MMovementLineMA.get(ctx, M_MovementLine_ID, trxName)</c>.</remarks>
    private X_M_MovementLineMA[] GetMovementLineMA(int mMovementLineId)
    {
        return [.. new Query(GetCtx(), X_M_MovementLineMA.Table_Name, "M_MovementLine_ID=?", Get_TrxName())
            .SetParameters(mMovementLineId)
            .List<X_M_MovementLineMA>()];
    }

    /// <summary>Deletes the material allocations of a movement line.</summary>
    /// <param name="mMovementLineId">Movement line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Number of rows deleted or -1 for error.</returns>
    /// <remarks>Java <c>MMovementLineMA.deleteMovementLineMA</c>.</remarks>
    private static int DeleteMovementLineMA(int mMovementLineId, string? trxName)
    {
        const string sql = "DELETE FROM M_MovementLineMA WHERE M_MovementLine_ID=?";
        return DB.ExecuteUpdateEx(sql, new object?[] { mMovementLineId }, trxName);
    }

    /// <summary>Creates a material allocation for a movement line.</summary>
    /// <param name="line">Movement line.</param>
    /// <param name="attributeSetInstanceId">Attribute set instance.</param>
    /// <param name="movementQty">Quantity.</param>
    /// <returns>The allocation row (not yet saved).</returns>
    /// <remarks>Java <c>new MMovementLineMA(line, asi, qty)</c>; the generated record writes its getter-only columns
    /// through <c>Set_ValueOfColumn</c>.</remarks>
    private X_M_MovementLineMA CreateMovementLineMA(X_M_MovementLine line, int attributeSetInstanceId,
        decimal movementQty)
    {
        var ma = new X_M_MovementLineMA(GetCtx(), 0, Get_TrxName());
        ma.Set_ValueOfColumn(X_M_MovementLineMA.COLUMNNAME_AD_Client_ID, line.AD_Client_ID);
        ma.Set_ValueOfColumn(X_M_MovementLineMA.COLUMNNAME_AD_Org_ID, line.AD_Org_ID);
        ma.Set_ValueOfColumn(X_M_MovementLineMA.COLUMNNAME_M_MovementLine_ID, line.M_MovementLine_ID);
        ma.Set_ValueOfColumn(X_M_MovementLineMA.COLUMNNAME_M_AttributeSetInstance_ID, attributeSetInstanceId);
        ma.MovementQty = movementQty;
        return ma;
    }

    /// <summary>Adds text to a movement line description.</summary>
    /// <param name="line">Movement line.</param>
    /// <param name="description">Text.</param>
    /// <remarks>Java <c>MMovementLine.addDescription</c>.</remarks>
    private static void AddLineDescription(X_M_MovementLine line, string? description)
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

    /// <summary>Java's <c>Env.getContextAsDate(ctx, context)</c>: the context value parsed as a date, or today when the
    /// value is empty.</summary>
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

    // ---------------------------------------------------------------- DocAction contract

    /// <summary>Sets the document status (DocAction contract).</summary>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (DocAction contract).</summary>
    public void SetDocAction(string? docAction) => DocAction = docAction;

    /// <summary>Returns the document action (DocAction contract).</summary>
    public string? GetDocAction() => DocAction;

    /// <summary>Returns the document number (DocAction contract).</summary>
    public string? GetDocumentNo() => DocumentNo;

    /// <summary>Returns the table id (DocAction contract; Java <c>get_Table_ID</c>).</summary>
    public int GetTableID() => Get_Table_ID();

    /// <summary>Returns the logger (DocAction contract; Java <c>get_Logger</c>).</summary>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    public string? GetTrxName() => Get_TrxName();

    /// <summary>Returns the approval amount (generated <c>getApprovalAmt</c>).</summary>
    public decimal? GetApprovalAmt() => ApprovalAmt;

    /// <summary>Java <c>reverseIt(boolean)</c>; the <see cref="DocumentReversalEnabled"/> contract returns
    /// <see cref="PO"/> because the reversal models are unrelated classes.</summary>
    PO? DocumentReversalEnabled.ReverseIt(bool isAccrual) => ReverseIt(isAccrual);

    /// <summary>Returns the reversal document id (DocumentReversalEnabled contract).</summary>
    public int GetReversal_ID() => Reversal_ID;

    /// <summary>Sets the reversal document id (DocumentReversalEnabled contract).</summary>
    public void SetReversal_ID(int reversalId) => Reversal_ID = reversalId;
}
