using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;

// The generated X_M_Inventory exposes a DocAction property (the document action value), which shadows the
// Compiere.Process.DocAction type inside the class body; the alias keeps the interface and its constants usable.
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model.Documents;

/// <summary>
/// Physical Inventory Model.
/// Port of <c>org.compiere.model.MInventory</c> (1,082 Java lines).
/// </summary>
/// <remarks>
/// <para>Java -> C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> -> <see cref="DbDataReader"/>;
/// <c>java.math.BigDecimal</c> -> <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -> <see cref="DateTime"/>?;
/// <c>StringBuffer</c> -> <see cref="StringBuilder"/>; <c>Env.ZERO</c> -> <c>0m</c>;
/// <c>System.currentTimeMillis()</c> -> <see cref="DateTime.Now"/>.</description></item>
/// <item><description>The Java generated <c>X_M_Inventory</c> constants <c>DOCACTION_*</c>/<c>DOCSTATUS_*</c> are not
/// emitted by the C# generator, so <see cref="DocActionInterface.ACTION_*"/>/<see cref="DocActionInterface.STATUS_*"/>
/// are used. <c>MDocType.DOCBASETYPE_MaterialPhysicalInventory</c> is not declared by the ported
/// <see cref="MDocType"/>, so <c>DOCBASETYPE_MaterialPhysicalInventory</c> is declared here with the Java value
/// (<c>"MMI"</c>).</description></item>
/// <item><description><c>MInventoryLine</c>, <c>MInventoryLineMA</c> and <c>MTransaction</c>'s database helpers are not
/// ported; the generated <see cref="X_M_InventoryLine"/>/<see cref="X_M_InventoryLineMA"/> records plus
/// <see cref="Query"/> are used instead (see <see cref="GetLines"/>, <see cref="GetLineMA"/>,
/// <see cref="DeleteInventoryLineMA"/> and <see cref="CreateInventoryLineMA"/>). The line helpers that Java implements
/// on <c>MInventoryLine</c> - <c>getProduct()</c>, <c>addDescription()</c>, <c>setParent()</c>, the UOM-precision
/// enforcement in <c>setQtyCount</c>/<c>setQtyInternalUse</c> and <c>beforeSave</c> - have no counterpart on the
/// generated record; they are reproduced inline where <c>MInventory</c> needs them (product loads through
/// <see cref="MProduct.Get(IDictionary{string,object?},int,string?)"/>, description through
/// <see cref="AddLineDescription"/>).</description></item>
/// <item><description><c>DB.getDocumentNo(...)</c> is not ported: <see cref="SetDefiniteDocumentNo"/> keeps Java's
/// overwrite-date behaviour but logs a warning instead of assigning the definite document number
/// (<c>IsOverwriteSeqOnComplete</c>).</description></item>
/// <item><description><c>Env.getContextAsDate(ctx, "#Date")</c> has no counterpart in the ported <see cref="Env"/>;
/// <see cref="GetContextAsDate"/> reproduces it (today when the context value is missing, as Java does).
/// <c>java.util.Optional</c> is written as a plain nullable date.</description></item>
/// <item><description>Java's <c>createPDF(File)</c> always returns <see langword="null"/> (the <c>ReportEngine</c> code
/// is commented out); <see cref="CreatePDF"/> returns <see langword="null"/> because the report engine is not
/// ported.</description></item>
/// <item><description>Java's <c>setClientOrg(int,int)</c> override only delegates to <c>PO.setClientOrg</c>; the ported
/// <see cref="PO.SetClientOrg(int,int)"/> is not virtual, so the redundant override is omitted.
/// <c>serialVersionUID</c> is omitted (no Java serialization in .NET). Java renders a <see langword="null"/> string as
/// <c>"null"</c> in concatenations, C# as an empty string; that only affects log/summary text.</description></item>
/// <item><description>Generated-column deviation: <c>X_M_InventoryLine</c> exposes <c>QtyBook</c> and the key columns as
/// getter-only properties, so the reversal line writes them through <c>Set_ValueOfColumn</c> on the new instance
/// (the public counterpart of Java's protected <c>set_ValueNoCheck</c>).</description></item>
/// </list>
/// <para>Omitted Java members: none functional. The private <c>m_lines</c> cache and the <c>m_justPrepared</c> flag are
/// kept; the Java deprecated <c>MInventory(MWarehouse)</c> constructor is kept as an overload.</para>
/// </remarks>
public class MInventory : X_M_Inventory, DocActionInterface, DocumentReversalEnabled
{
    /// <summary>Document base type of a physical inventory (Java <c>MDocType.DOCBASETYPE_MaterialPhysicalInventory</c>).</summary>
    private const string DOCBASETYPE_MaterialPhysicalInventory = "MMI";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInventory));

    /// <summary>Cache (Java <c>s_cache</c>).</summary>
    private static readonly CCache<int, MInventory> SCache = new("M_Inventory", 5, 5);

    /// <summary>Get Inventory from Cache.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mInventoryId">Inventory id.</param>
    /// <returns>The inventory.</returns>
    public static MInventory Get(IDictionary<string, object?> ctx, int mInventoryId)
    {
        var key = mInventoryId;
        var cached = SCache.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MInventory(ctx, mInventoryId, null);
        if (retValue.GetID() != 0)
        {
            SCache.Put(key, retValue);
        }

        return retValue;
    }

    /// <summary>Lines.</summary>
    private X_M_InventoryLine[]? m_lines;

    /// <summary>Process Message.</summary>
    private string? m_processMsg;

    /// <summary>Just Prepared Flag.</summary>
    private bool m_justPrepared;

    /// <summary>Reversal Flag (not a column).</summary>
    private bool m_reversal;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mInventoryId">Inventory id.</param>
    /// <param name="trxName">Transaction.</param>
    public MInventory(IDictionary<string, object?> ctx, int mInventoryId, string? trxName)
        : base(ctx, mInventoryId, trxName)
    {
        if (mInventoryId == 0)
        {
            //	setName (null);
            //	setM_Warehouse_ID (0);		//	FK
            MovementDate = DateTime.Now;
            DocAction = DocActionInterface.ACTION_Complete; //	CO
            DocStatus = DocActionInterface.STATUS_Drafted; //	DR
            IsApproved = "N";
            MovementDate = DateTime.Now; // @#Date@
            Posted = "N";
            Processed = "N";
        }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MInventory(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Warehouse Constructor.</summary>
    /// <param name="wh">Warehouse.</param>
    /// <remarks>Java annotation: <c>@deprecated since 3.5.3a</c>; use the two-argument overload.</remarks>
    public MInventory(MWarehouse wh)
        : this(wh, wh.Get_TrxName())
    {
    }

    /// <summary>Warehouse Constructor.</summary>
    /// <param name="wh">Warehouse.</param>
    /// <param name="trxName">Transaction.</param>
    public MInventory(MWarehouse wh, string? trxName)
        : this(wh.GetCtx(), 0, trxName)
    {
        SetClientOrg(wh);
        M_Warehouse_ID = wh.M_Warehouse_ID;
    }

    /// <summary>Get Lines.</summary>
    /// <param name="requery">Requery.</param>
    /// <returns>Array of lines.</returns>
    /// <remarks>Java returns <c>MInventoryLine[]</c>; the absent model class is replaced by the generated record.</remarks>
    public X_M_InventoryLine[] GetLines(bool requery)
    {
        var cachedLines = m_lines;
        if (cachedLines is not null && !requery)
        {
            foreach (var line in cachedLines)
            {
                line.Set_TrxName(Get_TrxName());
            }

            return cachedLines;
        }

        //
        m_lines = [.. new Query(GetCtx(), X_M_InventoryLine.Table_Name, "M_Inventory_ID=?", Get_TrxName())
            .SetParameters(M_Inventory_ID)
            .SetOrderBy(X_M_InventoryLine.COLUMNNAME_Line)
            .List<X_M_InventoryLine>()];
        return m_lines;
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

    /// <inheritdoc />
    public override string ToString()
        => "MInventory[" + GetID() + "-" + GetDocumentNo() + ",M_Warehouse_ID=" + M_Warehouse_ID + "]";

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
        //	Java creates a temporary .pdf file and calls createPDF(File), whose body always returns null.
        Log.Fine("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_DocType_ID == 0)
        {
            var types = MDocType.GetOfDocBaseType(GetCtx(), DOCBASETYPE_MaterialPhysicalInventory);
            if (types.Length > 0) //	get first
            {
                C_DocType_ID = types[0].C_DocType_ID;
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

        //
        const string sql = "UPDATE M_InventoryLine SET Processed=? WHERE M_Inventory_ID=?";
        var noLine = DB.ExecuteUpdateEx(sql, new object?[] { processed ? "Y" : "N", M_Inventory_ID }, Get_TrxName());
        m_lines = null;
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
        m_processMsg = null;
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
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        //	Std Period open?
        MPeriod.TestPeriodOpen(GetCtx(), MovementDate, DOCBASETYPE_MaterialPhysicalInventory, AD_Org_ID);
        var lines = GetLines(false);
        if (lines.Length == 0)
        {
            m_processMsg = "@NoLines@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	TODO: Add up Amounts
        //	setApprovalAmt();

        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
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
        if (!m_justPrepared)
        {
            var status = PrepareIt();
            if (DocActionInterface.STATUS_InProgress != status)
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

        Log.Info(ToString());

        var lines = GetLines(false);
        foreach (var line in lines)
        {
            if (line.IsActive != "Y")
            {
                continue;
            }

            //	Java: MProduct product = line.getProduct(); the absent MInventoryLine.getProduct() is replaced by a load.
            var product = MProduct.Get(GetCtx(), line.M_Product_ID);

            //	Get Quantity Internal Use
            var qtyDiff = -(line.QtyInternalUse ?? 0m);
            //	If Quantity Internal Use = Zero Then Physical Inventory Else Internal Use Inventory
            if (qtyDiff == 0m)
            {
                qtyDiff = (line.QtyCount ?? 0m) - (line.QtyBook ?? 0m);
                //	If Quantity Count minus Quantity Book = Zero, then no change in Inventory
                if (qtyDiff == 0m)
                {
                    continue;
                }
            }

            //	Ignore the Material Policy when is Reverse Correction
            if (!IsReversal())
            {
                CheckMaterialPolicy(line, qtyDiff);
            }

            //	Stock Movement - Counterpart MOrder.reserveStock
            if (product is not null && product.IsStocked == "Y")
            {
                Log.Fine("Material Transaction");
                MTransaction? mtrx = null;

                //	If AttributeSetInstance = Zero then create new  AttributeSetInstance use Inventory Line MA else use
                //	current AttributeSetInstance
                if (line.M_AttributeSetInstance_ID == 0 || qtyDiff == 0m)
                {
                    var mas = GetLineMA(line.M_InventoryLine_ID);

                    foreach (var ma in mas)
                    {
                        var qtyMA = ma.MovementQty ?? 0m;
                        var qtyNew = qtyMA + qtyDiff;
                        Log.Fine("Diff=" + qtyDiff + " - Instance OnHand=" + qtyMA + "->" + qtyNew);

                        if (!MStorage.Add(GetCtx(), M_Warehouse_ID,
                                line.M_Locator_ID,
                                line.M_Product_ID,
                                ma.M_AttributeSetInstance_ID, 0,
                                -qtyMA, 0m, 0m, Get_TrxName()))
                        {
                            m_processMsg = "Cannot correct Inventory (MA)";
                            return DocActionInterface.STATUS_Invalid;
                        }

                        //	Only Update Date Last Inventory if is a Physical Inventory
                        if ((line.QtyInternalUse ?? 0m) == 0m)
                        {
                            var storage = MStorage.Get(GetCtx(), line.M_Locator_ID,
                                line.M_Product_ID, ma.M_AttributeSetInstance_ID, Get_TrxName())!;
                            storage.DateLastInventory = MovementDate;
                            if (!storage.Save(Get_TrxName()))
                            {
                                m_processMsg = "Storage not updated(2)";
                                return DocActionInterface.STATUS_Invalid;
                            }
                        }

                        var movementType = -qtyMA > 0m
                            ? MTransaction.MOVEMENTTYPE_InventoryIn
                            : MTransaction.MOVEMENTTYPE_InventoryOut;
                        //	Transaction
                        mtrx = new MTransaction(GetCtx(), line.AD_Org_ID, movementType,
                            line.M_Locator_ID, line.M_Product_ID, ma.M_AttributeSetInstance_ID,
                            -qtyMA, MovementDate, Get_TrxName());

                        mtrx.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_InventoryLine_ID, line.M_InventoryLine_ID);
                        if (!mtrx.Save())
                        {
                            m_processMsg = "Transaction not inserted(2)";
                            return DocActionInterface.STATUS_Invalid;
                        }

                        //	Java: disabled createCostDetail(...) block.
                        qtyDiff = qtyNew;
                    }
                }

                //	sLine.getM_AttributeSetInstance_ID() != 0
                //	Fallback
                if (mtrx is null)
                {
                    //	Fallback: Update Storage - see also VMatch.createMatchRecord
                    if (!MStorage.Add(GetCtx(), M_Warehouse_ID,
                            line.M_Locator_ID,
                            line.M_Product_ID,
                            line.M_AttributeSetInstance_ID, 0,
                            qtyDiff, 0m, 0m, Get_TrxName()))
                    {
                        m_processMsg = "Cannot correct Inventory (MA)";
                        return DocActionInterface.STATUS_Invalid;
                    }

                    //	Only Update Date Last Inventory if is a Physical Inventory
                    if ((line.QtyInternalUse ?? 0m) == 0m)
                    {
                        var storage = MStorage.Get(GetCtx(), line.M_Locator_ID,
                            line.M_Product_ID, line.M_AttributeSetInstance_ID, Get_TrxName())!;

                        storage.DateLastInventory = MovementDate;
                        if (!storage.Save(Get_TrxName()))
                        {
                            m_processMsg = "Storage not updated(2)";
                            return DocActionInterface.STATUS_Invalid;
                        }
                    }

                    var movementType = qtyDiff > 0m
                        ? MTransaction.MOVEMENTTYPE_InventoryIn
                        : MTransaction.MOVEMENTTYPE_InventoryOut;
                    //	Transaction
                    mtrx = new MTransaction(GetCtx(), line.AD_Org_ID, movementType,
                        line.M_Locator_ID, line.M_Product_ID, line.M_AttributeSetInstance_ID,
                        qtyDiff, MovementDate, Get_TrxName());
                    mtrx.Set_ValueOfColumn(X_M_Transaction.COLUMNNAME_M_InventoryLine_ID, line.M_InventoryLine_ID);
                    if (!mtrx.Save())
                    {
                        m_processMsg = "Transaction not inserted(2)";
                        return DocActionInterface.STATUS_Invalid;
                    }

                    //	Java: disabled createCostDetail(...) block.
                } //	Fallback
            } //	stock movement
        } //	for all lines

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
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
            MovementDate = DateTime.Now;
        }

        if (dt.IsOverwriteSeqOnComplete == "Y")
        {
            var isOverwrite = !IsReversal() || (IsReversal() && dt.IsCopyDocNoOnReversal != "Y");
            if (isOverwrite)
            {
                // GAP: DB.getDocumentNo(C_DocType_ID, trxName, true, this) is not ported.
                Log.Warning("Definite document number not assigned - DB.getDocumentNo is not ported");
            }
        }
    }

    /// <summary>Check Material Policy.</summary>
    /// <param name="line">Inventory line.</param>
    /// <param name="qtyDiff">Quantity difference.</param>
    /// <remarks>Java's <c>MInventoryLine</c> arguments are the generated record; its methods are inlined.</remarks>
    private void CheckMaterialPolicy(X_M_InventoryLine line, decimal qtyDiff)
    {
        var no = DeleteInventoryLineMA(line.M_InventoryLine_ID, Get_TrxName());
        if (no > 0)
        {
            Log.Config("Delete old #" + no);
        }

        //	Check Line
        var needSave = false;
        //	Attribute Set Instance
        if (line.M_AttributeSetInstance_ID == 0)
        {
            var product = MProduct.Get(GetCtx(), line.M_Product_ID)!;
            if (qtyDiff > 0m) //	Incoming Trx
            {
                MAttributeSetInstance? asi = null;
                //	auto balance negative on hand
                var storages = MStorage.GetWarehouse(GetCtx(), M_Warehouse_ID, line.M_Product_ID, 0,
                    null, MProductCategory.MMPOLICY_FiFo == product.GetMMPolicy(), false, line.M_Locator_ID, Get_TrxName());
                foreach (var storage in storages)
                {
                    if ((storage.QtyOnHand ?? 0m) < 0m)
                    {
                        asi = new MAttributeSetInstance(GetCtx(), storage.M_AttributeSetInstance_ID, Get_TrxName());
                        break;
                    }
                }

                if (asi is null)
                {
                    MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_InventoryLine.Table_ID, false,
                        line.M_AttributeSetInstance_ID);
                    asi = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
                }

                line.M_AttributeSetInstance_ID = asi.M_AttributeSetInstance_ID;
                needSave = true;
            }
            else //	Outgoing Trx
            {
                var mmPolicy = product.GetMMPolicy();
                var storages = MStorage.GetWarehouse(GetCtx(), M_Warehouse_ID, line.M_Product_ID, 0,
                    null, MProductCategory.MMPOLICY_FiFo == mmPolicy, true, line.M_Locator_ID, Get_TrxName());

                var qtyToDeliver = -qtyDiff;

                foreach (var storage in storages)
                {
                    if ((storage.QtyOnHand ?? 0m) >= qtyToDeliver)
                    {
                        var ma = CreateInventoryLineMA(line, storage.M_AttributeSetInstance_ID, qtyToDeliver);
                        ma.SaveEx();
                        qtyToDeliver = 0m;
                        Log.Fine(ma + ", QtyToDeliver=" + qtyToDeliver);
                    }
                    else
                    {
                        var ma = CreateInventoryLineMA(line, storage.M_AttributeSetInstance_ID,
                            storage.QtyOnHand ?? 0m);
                        ma.SaveEx();
                        qtyToDeliver -= storage.QtyOnHand ?? 0m;
                        Log.Fine(ma + ", QtyToDeliver=" + qtyToDeliver);
                    }

                    if (qtyToDeliver == 0m)
                    {
                        break;
                    }
                }

                //	No AttributeSetInstance found for remainder
                if (qtyToDeliver != 0m)
                {
                    MAttributeSet.ValidateAttributeSetInstanceMandatory(product, X_M_InventoryLine.Table_ID, false,
                        line.M_AttributeSetInstance_ID);
                    //	deliver using new asi
                    var asi = MAttributeSetInstance.Create(GetCtx(), product, Get_TrxName());
                    var ma = CreateInventoryLineMA(line, asi.M_AttributeSetInstance_ID, qtyToDeliver);

                    ma.SaveEx();
                    Log.Fine("##: " + ma);
                }
            } //	outgoing Trx

            if (needSave)
            {
                line.SaveEx();
            }
        } //	for all lines
    }

    /// <summary>Void Document.</summary>
    /// <returns>False.</returns>
    public bool VoidIt()
    {
        Log.Info(ToString());
        // Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        if (DocActionInterface.STATUS_Closed == GetDocStatus()
            || DocActionInterface.STATUS_Reversed == GetDocStatus()
            || DocActionInterface.STATUS_Voided == GetDocStatus())
        {
            m_processMsg = "Document Closed: " + GetDocStatus();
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
                var line = lines[i];
                var oldCount = line.QtyCount ?? 0m;
                var oldInternal = line.QtyInternalUse ?? 0m;
                if (oldCount != (line.QtyBook ?? 0m)
                    || oldInternal != 0m)
                {
                    line.QtyInternalUse = 0m;
                    line.QtyCount = line.QtyBook;
                    AddLineDescription(line, "Void (" + oldCount + "/" + oldInternal + ")");
                    line.Save(Get_TrxName());
                }
            }
        }
        else
        {
            var isAccrual = false;
            try
            {
                MPeriod.TestPeriodOpen(GetCtx(), MovementDate, C_DocType_ID, AD_Org_ID);
            }
            catch (AdempiereException)
            {
                // Java catches PeriodClosedException; the ported MPeriod.TestPeriodOpen throws AdempiereException.
                isAccrual = true;
            }

            if (isAccrual)
            {
                return ReverseAccrualIt();
            }

            return ReverseCorrectIt();
        }

        // After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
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
    }

    /// <summary>Reverse the document (correct or accrual).</summary>
    /// <param name="isAccrual">Accrual reversal.</param>
    /// <returns>The reversal document, or <see langword="null"/> on failure.</returns>
    public MInventory? ReverseIt(bool isAccrual)
    {
        //	Java: Optional.of(Env.getContextAsDate(...)).orElseGet(() -> currentDate); the ported helper never
        //	returns null, so the Optional wrapper and its fallback date are not needed.
        var loginDate = GetContextAsDate(GetCtx(), "#Date");
        var reversalDate = isAccrual ? loginDate : MovementDate;
        var dt = MDocType.Get(GetCtx(), C_DocType_ID);
        MPeriod.TestPeriodOpen(GetCtx(), reversalDate, dt.DocBaseType, AD_Org_ID);

        //	Deep Copy
        var reversal = new MInventory(GetCtx(), 0, Get_TrxName());
        // Java: copyValues(this, reversal, getAD_Client_ID(), getAD_Org_ID()); the port's CopyValues does not
        // copy client/org, so they are set explicitly like Java's overload does.
        PO.CopyValues(this, reversal);
        reversal.SetClientOrg(GetAD_Client_ID(), GetAD_Org_ID());
        reversal.Set_ValueOfColumn(COLUMNNAME_DocumentNo, null);
        //	Set Document No from flag
        if (dt.IsCopyDocNoOnReversal == "Y")
        {
            reversal.DocumentNo = GetDocumentNo() + Msg.GetMsg(GetCtx(), "^");
        }

        reversal.MovementDate = reversalDate;
        reversal.DocStatus = DocActionInterface.STATUS_Drafted;
        reversal.DocAction = DocActionInterface.ACTION_Complete;
        reversal.IsApproved = "N";
        reversal.Posted = "N";
        reversal.Processed = "N";
        reversal.AddDescription("{->" + GetDocumentNo() + ")");
        reversal.Reversal_ID = M_Inventory_ID;
        reversal.SaveEx();
        reversal.SetReversal(true);

        //	Reverse Line Qty
        var oLines = GetLines(true);
        for (var i = 0; i < oLines.Length; i++)
        {
            var oLine = oLines[i];
            var rLine = new X_M_InventoryLine(GetCtx(), 0, Get_TrxName());
            PO.CopyValues(oLine, rLine);
            rLine.SetClientOrg(oLine.AD_Client_ID, oLine.AD_Org_ID);
            rLine.Set_ValueOfColumn(X_M_InventoryLine.COLUMNNAME_M_Inventory_ID, reversal.M_Inventory_ID);
            //	Java calls rLine.setParent(reversal); the generated record has no cached parent (it is loading the
            //	header on demand), so the call is omitted (no database effect in Java either).
            //AZ Goodwill
            // store original (voided/reversed) document line
            rLine.ReversalLine_ID = oLine.M_InventoryLine_ID;
            //
            rLine.Set_ValueOfColumn(X_M_InventoryLine.COLUMNNAME_QtyBook, oLine.QtyCount); //	switch
            rLine.QtyCount = oLine.QtyBook;
            rLine.QtyInternalUse = -(oLine.QtyInternalUse ?? 0m);

            rLine.SaveEx();

            //We need to copy MA
            if (rLine.M_AttributeSetInstance_ID == 0)
            {
                var mas = GetLineMA(oLines[i].M_InventoryLine_ID);
                foreach (var ma in mas)
                {
                    var lineMA = CreateInventoryLineMA(rLine,
                        ma.M_AttributeSetInstance_ID,
                        -(ma.MovementQty ?? 0m));
                    lineMA.SaveEx();
                }
            }
        }

        //
        if (!reversal.ProcessIt(DocActionInterface.ACTION_Complete))
        {
            m_processMsg = "Reversal ERROR: " + reversal.GetProcessMsg();
            return null;
        }

        reversal.CloseIt();
        reversal.DocStatus = DocActionInterface.STATUS_Reversed;
        reversal.DocAction = DocActionInterface.ACTION_None;
        reversal.SaveEx();
        m_processMsg = reversal.GetDocumentNo();

        //	Update Reversed (this)
        AddDescription("(" + reversal.GetDocumentNo() + "<-)");
        SetProcessed(true);
        Reversal_ID = reversal.M_Inventory_ID;
        DocStatus = DocActionInterface.STATUS_Reversed; //	may come from void
        DocAction = DocActionInterface.ACTION_None;
        return reversal;
    }

    /// <summary>Reverse Correction.</summary>
    /// <returns>False.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info(ToString());
        // Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(false);
        if (reversal is null)
        {
            return false;
        }

        // After reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        m_processMsg = reversal.GetDocumentNo();

        return true;
    }

    /// <summary>Reverse Accrual.</summary>
    /// <returns>False.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info(ToString());
        // Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        var reversal = ReverseIt(true);
        if (reversal is null)
        {
            return false;
        }

        // After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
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
        return m_processMsg;
    }

    /// <summary>Get Document Owner (Responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        return UpdatedBy;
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

    /// <summary>Returns the material allocations of an inventory line.</summary>
    /// <param name="mInventoryLineId">Inventory line.</param>
    /// <returns>The allocation rows.</returns>
    /// <remarks>Java <c>MInventoryLineMA.get(ctx, M_InventoryLine_ID, trxName)</c>.</remarks>
    private X_M_InventoryLineMA[] GetLineMA(int mInventoryLineId)
    {
        return [.. new Query(GetCtx(), X_M_InventoryLineMA.Table_Name, "M_InventoryLine_ID=?", Get_TrxName())
            .SetParameters(mInventoryLineId)
            .List<X_M_InventoryLineMA>()];
    }

    /// <summary>Deletes the material allocations of an inventory line.</summary>
    /// <param name="mInventoryLineId">Inventory line.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Number of rows deleted or -1 for error.</returns>
    /// <remarks>Java <c>MInventoryLineMA.deleteInventoryLineMA</c>.</remarks>
    private static int DeleteInventoryLineMA(int mInventoryLineId, string? trxName)
    {
        const string sql = "DELETE FROM M_InventoryLineMA ma WHERE EXISTS "
                           + "(SELECT * FROM M_InventoryLine l WHERE l.M_InventoryLine_ID=ma.M_InventoryLine_ID"
                           + " AND M_InventoryLine_ID=?)";
        return DB.ExecuteUpdateEx(sql, new object?[] { mInventoryLineId }, trxName);
    }

    /// <summary>Creates a material allocation for an inventory line.</summary>
    /// <param name="line">Inventory line.</param>
    /// <param name="mAttributeSetInstanceId">Attribute set instance.</param>
    /// <param name="movementQty">Quantity.</param>
    /// <returns>The saved allocation row.</returns>
    /// <remarks>Java <c>new MInventoryLineMA(line, asi, qty)</c>; the generated record writes its getter-only columns
    /// through <c>Set_ValueOfColumn</c>.</remarks>
    private X_M_InventoryLineMA CreateInventoryLineMA(X_M_InventoryLine line, int mAttributeSetInstanceId,
        decimal movementQty)
    {
        var ma = new X_M_InventoryLineMA(GetCtx(), 0, Get_TrxName());
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_AD_Client_ID, line.AD_Client_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_AD_Org_ID, line.AD_Org_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_M_InventoryLine_ID, line.M_InventoryLine_ID);
        ma.Set_ValueOfColumn(X_M_InventoryLineMA.COLUMNNAME_M_AttributeSetInstance_ID, mAttributeSetInstanceId);
        ma.MovementQty = movementQty;
        return ma;
    }

    /// <summary>Adds text to an inventory line description.</summary>
    /// <param name="line">Inventory line.</param>
    /// <param name="description">Text.</param>
    /// <remarks>Java <c>MInventoryLine.addDescription</c>.</remarks>
    private static void AddLineDescription(X_M_InventoryLine line, string? description)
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
    /// value is empty (Java logs and returns today).</summary>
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
