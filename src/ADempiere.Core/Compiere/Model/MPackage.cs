using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Model;

/// <summary>
/// Package model.
/// Port of <c>org.compiere.model.MPackage</c> (656 Java lines).
/// </summary>
/// <remarks>
/// <para>Staged: written into <c>Compiere.Model.Stage6</c>; <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Stage6/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Type substitutions (house rules): <c>Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.io.File</c> → the PDF path (<see cref="string"/>), and
/// <c>java.util.Optional</c> chains → <c>is { }</c> pattern checks; <c>System.currentTimeMillis()</c> →
/// <see cref="DateTime.Now"/>.</para>
/// <para>Contracts: the Java class implements <c>org.compiere.process.DocAction</c> and
/// <c>org.compiere.process.DocOptions</c>; both exist in this port and are implemented. The alias
/// <c>DocActionInterface</c> is used because the generated <c>X_M_Package</c> property <c>DocAction</c> shadows the type
/// name inside the class. <c>processIt</c> delegates to the ported <see cref="DocumentEngine"/> exactly as Java does
/// (Java passes no transaction to the engine; neither does the port).</para>
/// <para>Generated-column deviations: <c>X_M_Package</c> exposes <c>M_InOut_ID</c>, <c>M_Movement_ID</c>,
/// <c>M_Package_ID</c>, <c>DocumentNo</c> and <c>AD_Org_ID</c> as getter-only properties, so the Java generated
/// setters are provided here as <see cref="SetM_InOut_ID"/>, <see cref="SetM_Movement_ID"/> and
/// <see cref="SetAD_Org_ID"/> plus the <see cref="GetM_Package_ID"/> getter, which write/read the same columns through
/// <c>PO.Set_ValueOfColumn</c> (protected <c>set_ValueNoCheck</c> on another instance is not used). The Java
/// <c>setProcessed(boolean)</c> override is exposed as <see cref="SetProcessed"/> (the generated <c>Processed</c>
/// property cannot be overridden). Flag columns are "Y"/"N" strings.</para>
/// <para>Substituted classes: the absent <c>MPackageLine</c> is replaced by generated
/// <see cref="X_M_PackageLine"/> rows built through the public column API — <c>setInOutLine</c>/<c>setMovementLine</c>
/// are inlined (line id + <c>Qty</c>) and <c>getLines</c> returns the generated rows. Consequence (documented gap):
/// <c>MPackageLine.afterSave</c> is not ported, so the package header's <c>Weight</c>/<c>Volume</c>/<c>Width</c>/
/// <c>Height</c>/<c>Depth</c> totals are not rolled up from the lines by the line model.</para>
/// <para><c>MDocType.DOCBASETYPE_Package</c> is only declared by Java's generated <c>X_C_DocType</c>, which the C#
/// generator does not emit; the value ("MMK") is declared here.</para>
/// <para>Gaps (unported members and their reasons):</para>
/// <list type="bullet">
/// <item><c>createPDF()</c>/<c>createPDF(File)</c>: Java returns <see langword="null"/> in this version (the
/// <c>ReportEngine</c> call is commented out in the Java source); the port keeps the <see cref="CreatePDF"/> null path
/// and omits the <c>java.io.File</c> overload.</item>
/// <item><c>getM_InOut()</c>/<c>getM_Movement()</c>: Java's PO convenience loaders are not ported, so
/// <see cref="GetC_Currency_ID"/> constructs the ported <see cref="MInOut"/>/<see cref="MMovement"/> explicitly and
/// reads the order currency through the generated <see cref="X_C_Order"/> (the ported <see cref="MInOut"/> has no
/// <c>getC_Order()</c>).</item>
/// <item><c>setDefiniteDocumentNo()</c>: the overwrite-date part is ported; the sequence part needs
/// <c>DB.getDocumentNo</c>, which is not ported, so it logs a warning instead of renumbering the document (the same
/// gap as <see cref="Compiere.Model.Documents.MInOut"/>).</item>
/// <item><c>processIt()</c>: the ported <see cref="DocumentEngine"/> is used as in Java, so the engine's posting and
/// role/document-action access checks follow the engine's own documented gaps.</item>
/// </list>
/// </remarks>
public class MPackage : X_M_Package, DocActionInterface, DocOptions
{
    /// <summary>Document base type: package ("MMK"); Java's generated <c>X_C_DocType</c> declares it.</summary>
    private const string DOCBASETYPE_Package = "MMK";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPackage));

    /// <summary>Process message.</summary>
    private string? m_processMsg;

    /// <summary>Just prepared flag.</summary>
    private bool m_justPrepared;

    /// <summary>Lines (lazy; Java's <c>List&lt;MPackageLine&gt;</c> is replaced by the generated record).</summary>
    private List<X_M_PackageLine>? linesList;

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mPackageId">Package id or 0 for a new one.</param>
    /// <param name="trxName">Transaction.</param>
    public MPackage(IDictionary<string, object?> ctx, int mPackageId, string? trxName = null)
        : base(ctx, mPackageId, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Current row.</param>
    /// <param name="trxName">Transaction.</param>
    public MPackage(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Shipment constructor.</summary>
    /// <param name="shipment">Shipment.</param>
    /// <param name="shipper">Shipper.</param>
    public MPackage(MInOut shipment, MShipper shipper)
        : this(shipment.GetCtx(), 0, shipment.Get_TrxName())
    {
        SetClientOrg(shipment);
        SetM_InOut_ID(shipment.GetM_InOut_ID());
        M_Shipper_ID = shipper.M_Shipper_ID;
        //	Set default values for references
        C_BPartner_ID = shipment.C_BPartner_ID;
        C_BPartner_Location_ID = shipment.C_BPartner_Location_ID;
        M_Warehouse_ID = shipment.M_Warehouse_ID;
        DeliveryViaRule = shipment.DeliveryViaRule;
        var maybeFreightCostRule = shipment.FreightCostRule;
        var maybeFreightAmt = shipment.FreightAmt;
        var maybeFreightCategoryId = shipment.M_FreightCategory_ID;
        var maybeDocumentType = MDocType.GetDocType(DOCBASETYPE_Package, GetAD_Org_ID());
        C_DocType_ID = maybeDocumentType;
        //	Set Freight cost rule
        if (maybeFreightCostRule is not null)
        {
            FreightCostRule = maybeFreightCostRule;
        }

        if (maybeFreightAmt is not null)
        {
            FreightAmt = maybeFreightAmt;
        }

        if (maybeFreightCategoryId > 0)
        {
            M_FreightCategory_ID = maybeFreightCategoryId;
        }
    } //	MPackage

    /// <summary>Movement constructor.</summary>
    /// <param name="movement">Movement.</param>
    /// <param name="shipper">Shipper.</param>
    public MPackage(MMovement movement, MShipper shipper)
        : this(movement.GetCtx(), 0, movement.Get_TrxName())
    {
        SetClientOrg(movement);
        SetM_Movement_ID(movement.M_Movement_ID);
        M_Shipper_ID = shipper.M_Shipper_ID;
        //	Set default values for references
        C_BPartner_ID = movement.C_BPartner_ID;
        C_BPartner_Location_ID = movement.C_BPartner_Location_ID;
        var maybeWarehouse = MWarehouse.GetForOrg(GetCtx(), movement.AD_Org_ID);
        var maybeFreightCostRule = movement.FreightCostRule;
        var maybeFreightAmt = movement.FreightAmt;
        var maybeDocumentType = MDocType.GetDocType(DOCBASETYPE_Package, GetAD_Org_ID());
        if (maybeWarehouse.Length > 0)
        {
            M_Warehouse_ID = maybeWarehouse[0].M_Warehouse_ID;
        }

        if (maybeFreightCostRule is not null)
        {
            FreightCostRule = maybeFreightCostRule;
        }

        if (maybeFreightAmt is not null)
        {
            FreightAmt = maybeFreightAmt;
        }

        C_DocType_ID = maybeDocumentType;
    } //	MPackage

    /// <summary>Create one package for a shipment.</summary>
    /// <param name="shipment">Shipment.</param>
    /// <param name="shipper">Shipper.</param>
    /// <param name="shipDate"><see langword="null"/> for today.</param>
    /// <returns>The package.</returns>
    public static MPackage Create(MInOut shipment, MShipper shipper, DateTime? shipDate)
    {
        var pack = new MPackage(shipment, shipper);
        if (shipDate is { } date)
        {
            pack.ShipDate = date;
        }

        pack.SaveEx();
        //	Lines
        foreach (var inOutLine in shipment.GetLines(false))
        {
            var packageLine = NewLine(pack);
            packageLine.Set_ValueOfColumn(X_M_PackageLine.COLUMNNAME_M_InOutLine_ID, inOutLine.GetID());
            packageLine.Qty = inOutLine.MovementQty;
            if (inOutLine.M_Product_ID > 0)
            {
                var product = MProduct.Get(shipment.GetCtx(), inOutLine.M_Product_ID);
                if (product is not null)
                {
                    var totalWeight = (inOutLine.MovementQty ?? 0m) * (product.Weight ?? 0m);
                    var totalVolume = (inOutLine.MovementQty ?? 0m) * (product.Volume ?? 0m);
                    packageLine.Weight = totalWeight;
                    packageLine.Volume = totalVolume;
                }
            }

            packageLine.SaveEx();
        }

        return pack;
    } //	create

    /// <summary>Create one package for a movement.</summary>
    /// <param name="movement">Movement.</param>
    /// <param name="shipper">Shipper.</param>
    /// <param name="shipDate"><see langword="null"/> for today.</param>
    /// <returns>The package.</returns>
    public static MPackage Create(MMovement movement, MShipper shipper, DateTime? shipDate)
    {
        var pack = new MPackage(movement, shipper);
        if (shipDate is { } date)
        {
            pack.ShipDate = date;
        }

        pack.SaveEx();
        //	Lines
        foreach (var movementLine in movement.GetLines(false))
        {
            var packageLine = NewLine(pack);
            packageLine.Set_ValueOfColumn(X_M_PackageLine.COLUMNNAME_M_MovementLine_ID, movementLine.GetID());
            packageLine.Qty = movementLine.MovementQty;
            if (movementLine.M_Product_ID > 0)
            {
                var product = MProduct.Get(movement.GetCtx(), movementLine.M_Product_ID);
                if (product is not null)
                {
                    var totalWeight = (movementLine.MovementQty ?? 0m) * (product.Weight ?? 0m);
                    var totalVolume = (movementLine.MovementQty ?? 0m) * (product.Volume ?? 0m);
                    packageLine.Weight = totalWeight;
                    packageLine.Volume = totalVolume;
                }

                //	Java quirk kept verbatim: the movement branch saves the line only inside the Product branch.
                packageLine.SaveEx();
            }
        }

        return pack;
    } //	create

    /// <summary>
    /// Creates an unsaved package line for <paramref name="pack"/> (replacement for <c>new MPackageLine(MPackage)</c>).
    /// </summary>
    /// <param name="pack">Package.</param>
    /// <returns>The package line.</returns>
    private static X_M_PackageLine NewLine(MPackage pack)
    {
        var packageLine = new X_M_PackageLine(pack.GetCtx(), 0, pack.Get_TrxName());
        packageLine.SetClientOrg(pack);
        packageLine.Set_ValueOfColumn(X_M_PackageLine.COLUMNNAME_M_Package_ID, pack.GetM_Package_ID());
        packageLine.Qty = 0m;
        return packageLine;
    }

    /// <summary>Get the package id (Java <c>getM_Package_ID</c>; the generated property is getter-only).</summary>
    /// <returns>The package id.</returns>
    public int GetM_Package_ID() => M_Package_ID;

    /// <summary>Sets the shipment id (Java <c>setM_InOut_ID</c>; the property is getter-only).</summary>
    /// <param name="mInOutId">Shipment id.</param>
    public void SetM_InOut_ID(int mInOutId) => Set_ValueOfColumn(COLUMNNAME_M_InOut_ID, mInOutId);

    /// <summary>Sets the movement id (Java <c>setM_Movement_ID</c>; the property is getter-only).</summary>
    /// <param name="mMovementId">Movement id.</param>
    public void SetM_Movement_ID(int mMovementId) => Set_ValueOfColumn(COLUMNNAME_M_Movement_ID, mMovementId);

    /// <summary>Sets the organization (Java generated setter; the property is getter-only).</summary>
    /// <param name="adOrgId">Organization id.</param>
    public void SetAD_Org_ID(int adOrgId) => Set_ValueOfColumn(COLUMNNAME_AD_Org_ID, adOrgId);

    /// <summary>Sets the document status (DocAction contract).</summary>
    /// <param name="newStatus">New status.</param>
    public void SetDocStatus(string? newStatus) => DocStatus = newStatus;

    /// <summary>Returns the document status (DocAction contract).</summary>
    /// <returns>Document status.</returns>
    public string? GetDocStatus() => DocStatus;

    /// <summary>Sets the document action (Java generated <c>setDocAction</c>).</summary>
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
    /// <returns>The logger.</returns>
    public CLogger GetLogger() => Get_Logger();

    /// <summary>Returns the transaction name (DocAction contract; Java <c>get_TrxName</c>).</summary>
    /// <returns>Transaction name.</returns>
    public string? GetTrxName() => Get_TrxName();

    /// <summary>Get document info.</summary>
    /// <returns>Document info (untranslated).</returns>
    public string? GetDocumentInfo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        return docType.Name + " " + GetDocumentNo();
    } //	getDocumentInfo

    /// <summary>Create PDF.</summary>
    /// <returns>File path, or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>ReportEngine</c> is not ported; the Java null/failure path is returned.</remarks>
    public string? CreatePDF()
    {
        Log.Severe("Could not create PDF - org.compiere.print.ReportEngine is not ported");
        return null;
    } //	getPDF

    /// <summary>Process the document.</summary>
    /// <param name="processAction">Document action.</param>
    /// <returns><see langword="true"/> if performed.</returns>
    public bool ProcessIt(string processAction)
    {
        m_processMsg = null;
        var engine = new DocumentEngine(this, GetDocStatus());
        return engine.ProcessIt(processAction, GetDocAction());
    } //	processIt

    /// <summary>Get the lines of the package.</summary>
    /// <param name="requery">Re-query the lines.</param>
    /// <returns>The lines.</returns>
    public List<X_M_PackageLine> GetLines(bool requery)
    {
        if (linesList is null
            || requery)
        {
            linesList = new Query(GetCtx(), X_M_PackageLine.Table_Name,
                    X_M_PackageLine.COLUMNNAME_M_Package_ID + " = ?", Get_TrxName())
                .SetParameters(GetM_Package_ID())
                .List<X_M_PackageLine>();
        }

        //	Return list
        return linesList;
    }

    /// <summary>Get the lines without re-query.</summary>
    /// <returns>The lines.</returns>
    public List<X_M_PackageLine> GetLines() => GetLines(false);

    /// <summary>Unlock the document.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool UnlockIt()
    {
        Log.Info("unlockIt - " + ToString());
        //	setProcessing(false);
        return true;
    } //	unlockIt

    /// <summary>Invalidate the document.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool InvalidateIt()
    {
        Log.Info("invalidateIt - " + ToString());
        SetDocAction(DocActionInterface.ACTION_Prepare);
        return true;
    } //	invalidateIt

    /// <summary>Prepare the document.</summary>
    /// <returns>New status (In Progress or Invalid).</returns>
    public string? PrepareIt()
    {
        Log.Info(ToString());
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        //	Std Period open?
        if (!MPeriod.IsOpen(GetCtx(), DateDoc, docType.DocBaseType, GetAD_Org_ID()))
        {
            m_processMsg = "@PeriodClosed@";
            return DocActionInterface.STATUS_Invalid;
        }

        //	Add up Amounts
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_PREPARE);
        if (m_processMsg is not null)
        {
            return DocActionInterface.STATUS_Invalid;
        }

        m_justPrepared = true;
        if (DocActionInterface.ACTION_Complete != GetDocAction())
        {
            SetDocAction(DocActionInterface.ACTION_Complete);
        }

        return DocActionInterface.STATUS_InProgress;
    } //	prepareIt

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord
            || Is_ValueChanged(COLUMNNAME_M_Warehouse_ID)
            || Is_ValueChanged(COLUMNNAME_C_BPartner_ID)
            || Is_ValueChanged(COLUMNNAME_C_BPartner_Location_ID))
        {
            //	Validate Business Partner and Warehouse
            if (M_InOut_ID == 0
                && M_Movement_ID == 0)
            {
                //	Warehouse
                if (M_Warehouse_ID == 0)
                {
                    throw new AdempiereException("@M_Warehouse_ID@ @IsMandatory@");
                }

                //	Business Partner
                if (C_BPartner_ID == 0)
                {
                    throw new AdempiereException("@C_BPartner_ID@ @IsMandatory@");
                }

                //	Business Partner Location
                if (C_BPartner_Location_ID == 0)
                {
                    throw new AdempiereException("@C_BPartner_Location_ID@ @IsMandatory@");
                }
            }
        }

        //	When Freight category is changed
        if (newRecord
            || Is_ValueChanged(COLUMNNAME_M_FreightCategory_ID))
        {
            //	Freight category
            if (M_FreightCategory_ID != 0)
            {
                var freightCategory = MFreightCategory.GetById(GetCtx(), M_FreightCategory_ID, Get_TrxName());
                if (freightCategory is not null)
                {
                    //	Java: setIsInvoiced(freightCategory.isInvoiced()) - the generated getter round-trip of the flag.
                    IsInvoiced = freightCategory.IsInvoiced == "Y" ? "Y" : "N";
                }
            }
        }

        return base.BeforeSave(newRecord);
    }

    /// <summary>Approve the document.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool ApproveIt()
    {
        Log.Info("approveIt - " + ToString());
        IsApproved = "Y";
        return true;
    } //	approveIt

    /// <summary>Reject approval.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool RejectIt()
    {
        Log.Info("rejectIt - " + ToString());
        IsApproved = "N";
        return true;
    } //	rejectIt

    /// <summary>Complete the document.</summary>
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
        //

        //	User Validation
        var valid = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_COMPLETE);
        if (valid is not null)
        {
            m_processMsg = valid;
            return DocActionInterface.STATUS_Invalid;
        }

        //	Set Definitive Document No
        SetDefiniteDocumentNo();

        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_Close);
        return DocActionInterface.STATUS_Completed;
    } //	completeIt

    /// <summary>Set the definite document number after completion.</summary>
    /// <remarks>
    /// The sequence part of the Java method needs <c>DB.getDocumentNo</c>, which is not ported; it logs a warning
    /// instead of renumbering (see the type remarks).
    /// </remarks>
    private void SetDefiniteDocumentNo()
    {
        var docType = MDocType.Get(GetCtx(), C_DocType_ID);
        if (docType.IsOverwriteDateOnComplete == "Y")
        {
            DateDoc = DateTime.Now;
        }

        if (docType.IsOverwriteSeqOnComplete == "Y")
        {
            Log.Warning("C_DocType_ID=" + C_DocType_ID
                        + " - DB.getDocumentNo is not ported; DocumentNo not overwritten");
        }
    }

    /// <inheritdoc />
    public int CustomizeValidActions(string? docStatus, object? processing,
        string? orderType, string? isSoTrx, int adTableId,
        string?[]? docAction, string?[]? options, int index)
    {
        //	Valid Document Action
        if (Table_ID == adTableId)
        {
            if (docStatus == DocActionInterface.STATUS_Drafted
                || docStatus == DocActionInterface.STATUS_InProgress
                || docStatus == DocActionInterface.STATUS_Invalid)
            {
                options![index++] = DocActionInterface.ACTION_Prepare;
            }
            //	Complete                    ..  CO
            else if (docStatus == DocActionInterface.STATUS_Completed)
            {
                options![index++] = DocActionInterface.ACTION_Void;
                options![index++] = DocActionInterface.ACTION_ReActivate;
                options![index++] = DocActionInterface.ACTION_Close;
            }
            else if (docStatus == DocActionInterface.STATUS_Closed)
            {
                options![index++] = DocActionInterface.ACTION_None;
            }
        }

        return index;
    }

    /// <summary>Void the document. Same as Close.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool VoidIt()
    {
        Log.Info("voidIt - " + ToString());
        //	Before Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        AddDescription(Msg.GetMsg(GetCtx(), "Voided"));
        //	After Void
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_VOID);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_None);
        return true;
    } //	voidIt

    /// <summary>Set Processed; propagates to the lines.</summary>
    /// <param name="processed">Processed flag.</param>
    public void SetProcessed(bool processed)
    {
        Processed = processed ? "Y" : "N";
        //	For lines
        GetLines(true);
        if (linesList is not null)
        {
            foreach (var line in linesList)
            {
                line.Processed = processed ? "Y" : "N";
                line.SaveEx();
            }
        }
    }

    /// <summary>Add to the description.</summary>
    /// <param name="description">Text.</param>
    public void AddDescription(string? description)
    {
        var current = Description;
        if (current is null)
        {
            Description = description;
        }
        else
        {
            Description = current + " | " + description;
        }
    } //	addDescription

    /// <summary>Close the document.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool CloseIt()
    {
        Log.Info("closeIt - " + ToString());
        //	Before Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetProcessed(true);
        SetDocAction(DocActionInterface.ACTION_None);

        //	After Close
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_CLOSE);
        if (m_processMsg is not null)
        {
            return false;
        }

        return true;
    } //	closeIt

    /// <summary>Reverse correction.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool ReverseCorrectIt()
    {
        Log.Info("reverseCorrectIt - " + ToString());
        //	Before reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	Void It
        VoidIt();
        //	After reverseCorrect
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSECORRECT);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    } //	reverseCorrectionIt

    /// <summary>Reverse accrual - none.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool ReverseAccrualIt()
    {
        Log.Info("reverseAccrualIt - " + ToString());
        //	Before reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	Void It
        VoidIt();
        //	After reverseAccrual
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REVERSEACCRUAL);
        if (m_processMsg is not null)
        {
            return false;
        }

        return false;
    } //	reverseAccrualIt

    /// <summary>Re-activate.</summary>
    /// <returns><see langword="true"/> if successful.</returns>
    public bool ReActivateIt()
    {
        Log.Info("reActivateIt - " + ToString());
        //	Before reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_BEFORE_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        //	After reActivate
        m_processMsg = ModelValidationEngine.Get().FireDocValidate(this, ModelValidator.TIMING_AFTER_REACTIVATE);
        if (m_processMsg is not null)
        {
            return false;
        }

        SetDocAction(DocActionInterface.ACTION_Complete);
        SetProcessed(false);
        return true;
    } //	reActivateIt

    /// <summary>Get the summary.</summary>
    /// <returns>Summary of the document.</returns>
    public string? GetSummary()
    {
        var sb = new StringBuilder();
        sb.Append(GetDocumentNo());
        //	sb.append(": ")
        //		.append(Msg.translate(getCtx(),"TotalLines")).append("=").append(getTotalLines())
        //		.append(" (#").append(getLines(false).length).append(")");
        //	 - Description
        if (Description is { Length: > 0 } description)
        {
            sb.Append(" - ").Append(description);
        }

        return sb.ToString();
    } //	getSummary

    /// <summary>Get the process message.</summary>
    /// <returns>Clear text error message.</returns>
    public string? GetProcessMsg() => m_processMsg; //	getProcessMsg

    /// <summary>Get the document owner (responsible).</summary>
    /// <returns>AD_User_ID.</returns>
    public int GetDoc_User_ID()
    {
        //	return getSalesRep_ID();
        return 0;
    } //	getDoc_User_ID

    /// <summary>Get the document approval amount.</summary>
    /// <returns>Amount.</returns>
    public decimal? GetApprovalAmt() => null; //	getApprovalAmt

    /// <summary>Get the document currency.</summary>
    /// <returns>C_Currency_ID.</returns>
    public int GetC_Currency_ID()
    {
        var currencyId = 0;
        if (M_InOut_ID != 0)
        {
            var delivery = new MInOut(GetCtx(), M_InOut_ID, Get_TrxName());
            var order = new X_C_Order(GetCtx(), delivery.C_Order_ID, Get_TrxName());
            return order.C_Currency_ID;
        }
        else if (M_Movement_ID != 0)
        {
            var movement = new MMovement(GetCtx(), M_Movement_ID, Get_TrxName());
            return movement.GetC_Currency_ID();
        }

        //	Default
        if (currencyId == 0)
        {
            currencyId = Env.GetContextAsInt(GetCtx(), "$C_Currency_ID");
        }

        return currencyId;
    } //	getC_Currency_ID

    /// <inheritdoc />
    public override string ToString() => "MMPackage[" + GetSummary() + "]";

    /// <summary>
    /// The shipper of the package, loaded from <c>M_Shipper_ID</c> (Java <c>getM_Shipper()</c> navigation; used by the freight validator).
    /// </summary>
    /// <returns>the shipper, or <see langword="null"/>.</returns>
    public X_M_Shipper? GetM_Shipper() => M_Shipper_ID > 0 ? new X_M_Shipper(GetCtx(), M_Shipper_ID, Get_TrxName()) : null;

    /// <summary>
    /// The business partner location, loaded from <c>C_BPartner_Location_ID</c> (Java <c>getC_BPartner_Location()</c> navigation; used by
    /// the freight validator).
    /// </summary>
    /// <returns>the location, or <see langword="null"/>.</returns>
    public Compiere.Model.Documents.MBPartnerLocation? GetC_BPartner_Location()
        => C_BPartner_Location_ID > 0 ? new Compiere.Model.Documents.MBPartnerLocation(GetCtx(), C_BPartner_Location_ID, Get_TrxName()) : null;
}
