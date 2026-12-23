using Adempiere.Core.Domains.Models;
using Compiere.Asset.Exceptions;
using Compiere.Asset.Model;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Asset.Model.Validator;

/// <summary>
/// Fixed Assets model validator: derives the asset flags of invoice lines from the product/category, creates asset additions when a match
/// invoice is processed, creates/disposes assets from shipments and invoices, keeps the asset-group default unique and blocks reversing or
/// voiding invoices whose asset addition is already completed.
/// Port of <c>org.compiere.asset.model.validator.FixedAsset</c> (511 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Reduced port</b> (documented gap): the validator structure, registration, the invoice-line flag/validation logic
/// (<c>modelChange_InvoiceLine</c>, <c>beforeSave(MInvoiceLine, boolean)</c>), the asset-group default rules and the invoice
/// reverse/void checks are ported. The asset-record creation paths depend on reduced models (<see cref="MAssetAddition"/>,
/// <see cref="MAssetDisposed"/>, <see cref="MAsset"/>, <see cref="MAssetGroup"/>, <see cref="SetGetUtil"/>) whose lifecycle/accounting
/// logic is not in the port: <c>createAsset</c>, <c>createAssetDisposed</c>, the make-to-kit update and the asset deactivation call them and
/// the reduced methods log a warning instead of changing data.</para>
/// <para><b>Substitutions:</b> Java's <c>isA_CreateAsset()</c>/<c>isA_Processed()</c>/<c>isProcessed()</c>/<c>isSOTrx()</c>/<c>isReversal()</c>/
/// <c>isActive()</c>/<c>isStocked()</c> → the ported generated Y/N string properties compared with <c>"Y"</c>; <c>getM_Product_Category()</c> →
/// <c>MProductCategory.Get(ctx, M_Product_Category_ID, trx)</c>; <c>getM_Product()</c> → <c>getProduct()</c>; <c>getA_Asset_Group_ID()</c> on
/// the category → <c>Get_ValueAsInt(GetColumnIndex("A_Asset_Group_ID"))</c>; <c>inOut.getReversal()</c> → a new <c>MInOut</c> from
/// <c>Reversal_ID</c>; the invoice-line constants <c>A_CAPVSEXP_*</c> ("Cap"/"Exp") are declared here because the ported generated
/// <c>X_C_InvoiceLine</c> does not carry them; <c>factsValidate</c> is a TODO in Java too (not ported; the port has no FactsValidator
/// interface). Java's <c>if (isAsset) ...</c> block is mirrored including the Java operator precedence of the <c>isAsset</c> assignment.</para>
/// </remarks>
public class FixedAsset : Compiere.Util.ModelValidator
{
    /// <summary>A_CapvsExp: capital ("Cap"; Java <c>X_C_InvoiceLine.A_CAPVSEXP_Capital</c>).</summary>
    private const string A_CAPVSEXP_Capital = "Cap";

    /// <summary>A_CapvsExp: expense ("Exp"; Java <c>X_C_InvoiceLine.A_CAPVSEXP_Expense</c>).</summary>
    private const string A_CAPVSEXP_Expense = "Exp";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(FixedAsset));

    /// <summary>Client (Java <c>clientId = -1</c>).</summary>
    private int clientId = -1;

    /// <summary>The event-validator codes by model-change type (Java <c>ModelValidator.tableEventValidators</c>).</summary>
    public string[] TableEventValidators { get; } =
    [
        "",
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeChange,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDelete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNew,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChange,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterDelete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNewReplication,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChangeReplication,
    ];

    /// <summary>The event-validator codes by document timing (Java <c>ModelValidator.documentEventValidators</c>).</summary>
    public string[] DocumentEventValidators { get; } =
    [
        "",
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePrepare,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeVoid,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeClose,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReactivate,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseCorrect,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseAccrual,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeComplete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPrepare,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterComplete,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterVoid,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterClose,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReactivate,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseCorrect,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseAccrual,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePost,
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPost,
    ];

    /// <summary>The client the validator monitors (Java <c>getAD_Client_ID</c>).</summary>
    /// <returns>the client id.</returns>
    public int GetAD_Client_ID() => clientId;

    /// <summary>Registers the validator on invoice lines, match invoices, asset groups and the invoice/shipment documents (Java <c>initialize</c>).</summary>
    /// <param name="modelValidationEngine">the validation engine.</param>
    /// <param name="client">the client, or <see langword="null"/>.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        if (modelValidationEngine is not ModelValidationEngine engine)
        {
            throw new InvalidCastException("ModelValidationEngine expected");
        }

        if (client is not null)
        {
            clientId = client.GetAD_Client_ID();
        }

        engine.AddModelChange(X_C_InvoiceLine.Table_Name, this);
        engine.AddModelChange(X_M_MatchInv.Table_Name, this);
        engine.AddModelChange(X_A_Asset_Group.Table_Name, this);
        engine.AddDocValidate(X_C_Invoice.Table_Name, this);
        engine.AddDocValidate(X_M_InOut.Table_Name, this);
    }

    /// <summary>No login hook (Java returns <see langword="null"/>).</summary>
    /// <param name="adOrgId">the organisation.</param>
    /// <param name="adRoleId">the role.</param>
    /// <param name="adUserId">the user.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? Login(int adOrgId, int adRoleId, int adUserId)
    {
        _ = adOrgId;
        _ = adRoleId;
        _ = adUserId;
        return null;
    }

    /// <summary>Model change hook (Java <c>modelChange</c>).</summary>
    /// <param name="po">the changed record.</param>
    /// <param name="type">the change type.</param>
    /// <returns><see langword="null"/>.</returns>
    public string? ModelChange(PO po, int type)
    {
        if (po is MMatchInv mi
            && (Compiere.Util.ModelValidator.TYPE_AFTER_NEW == type
                || (Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE == type && po.Is_ValueChanged(X_M_MatchInv.COLUMNNAME_Processed))))
        {
            if (mi.Processed == "Y")
            {
                var invoiceLine = new MInvoiceLine(mi.GetCtx(), mi.C_InvoiceLine_ID, mi.Get_TrxName());
                if (invoiceLine.A_CreateAsset == "Y" && invoiceLine.A_Processed != "Y")
                {
                    var loopQty = 1; //	Goodwill - loop counter for collective asset validation.
                    //	Goodwill - If the Invoice Line is an expense type.
                    if (A_CAPVSEXP_Expense == invoiceLine.A_CapvsExp)
                    {
                        invoiceLine.Set_ValueOfColumn("IsCollectiveAsset", false);
                    }

                    //	Goodwill - If the Invoice Line is a capital type and with an Asset_ID.
                    if (A_CAPVSEXP_Capital == invoiceLine.A_CapvsExp && invoiceLine.A_Asset_ID > 0)
                    {
                        invoiceLine.Set_ValueOfColumn("IsCollectiveAsset", false);
                    }

                    //	Goodwill - If the Invoice Line is a capital type and without Asset_ID.
                    if (A_CAPVSEXP_Capital == invoiceLine.A_CapvsExp && invoiceLine.A_Asset_ID <= 0)
                    {
                        if (!invoiceLine.Get_ValueAsBoolean("IsCollectiveAsset"))
                        {
                            loopQty = (int)(mi.Qty ?? 0m);
                        }
                    }

                    //	Goodwill - Loop for creating asset addition.
                    for (var i = 0; i < loopQty; i++)
                    {
                        _ = MAssetAddition.CreateAsset(mi);
                    }
                }
            }
        }
        //	Invoice Line.
        else if (po is MInvoiceLine il)
        {
            if (type == Compiere.Util.ModelValidator.TYPE_CHANGE || type == Compiere.Util.ModelValidator.TYPE_NEW)
            {
                _ = BeforeSave(il, type == Compiere.Util.ModelValidator.TYPE_NEW);
            }

            ModelChange_InvoiceLine(SetGetUtil.Wrap(po), type);
        }
        //	Asset Group.
        else if (po.Get_TableName() == X_A_Asset_Group.Table_Name)
        {
            var assetGroup = (MAssetGroup)po;
            if (type == Compiere.Util.ModelValidator.TYPE_NEW || type == Compiere.Util.ModelValidator.TYPE_CHANGE)
            {
                _ = BeforeSave(assetGroup, type == Compiere.Util.ModelValidator.TYPE_NEW);
            }
            else if (type == Compiere.Util.ModelValidator.TYPE_AFTER_NEW || type == Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE)
            {
                _ = AfterSave(assetGroup, type == Compiere.Util.ModelValidator.TYPE_AFTER_NEW);
            }
            else if (type == Compiere.Util.ModelValidator.TYPE_DELETE)
            {
                _ = BeforeDelete(assetGroup);
            }
        }

        return null;
    }

    /// <summary>Document validation hook (Java <c>docValidate</c>).</summary>
    /// <param name="po">the record.</param>
    /// <param name="timing">the document timing.</param>
    /// <returns><see langword="null"/>, or an error message.</returns>
    public string? DocValidate(PO po, int timing)
    {
        Log.Info(po.Get_TableName() + " Timing: " + timing);
        string? result = null;

        //	TABLE C_Invoice.
        var tableName = po.Get_TableName();
        if (tableName == X_C_Invoice.Table_Name)
        {
            if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE)
            {
                var invoice = (MInvoice)po;
                if (invoice.isSOTrx())
                {
                    foreach (var invoiceLine in invoice.getLines())
                    {
                        if (invoiceLine.A_CreateAsset == "Y" && invoiceLine.A_Processed != "Y")
                        {
                            if (invoiceLine.A_Asset_ID <= 0)
                            {
                                throw new global::Adempiere.Exceptions.AdempiereException("@A_Asset_ID@ @NotFound@");
                            }

                            _ = MAssetDisposed.CreateAssetDisposed(invoiceLine);
                        }
                    }
                }
            }

            if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_VOID)
            {
                var error = AfterVoid((MInvoice)po);
                if (error is not null)
                {
                    return error;
                }
            }

            if (timing == Compiere.Util.ModelValidator.TIMING_BEFORE_REVERSECORRECT)
            {
                var error = BeforeReverseCorrect((MInvoice)po);
                if (error is not null)
                {
                    return error;
                }
            }
        }

        if (tableName == X_M_InOut.Table_Name)
        {
            if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE)
            {
                var inOut = (MInOut)po;
                foreach (var inOutLine in inOut.GetLines())
                {
                    if (inOutLine.M_Product_ID <= 0)
                    {
                        continue;
                    }

                    var product = inOutLine.GetProduct();
                    if (product is null)
                    {
                        continue;
                    }

                    var productCategory = MProductCategory.Get(product.GetCtx(), product.M_Product_Category_ID);
                    var assetGroupId = productCategory?.Get_ValueAsInt(productCategory.GetColumnIndex("A_Asset_Group_ID")) ?? 0;
                    var assetGroup = MAssetGroup.Get(product.GetCtx(), assetGroupId);
                    //	Create Asset for SO.
                    if (inOut.IsSOTrx == "Y"
                        && product.IsCreateAsset()
                        && (assetGroup is null || !assetGroup.IsFixedAssetGroup())
                        && (inOutLine.MovementQty ?? 0m) != 0m
                        && !inOut.IsReversal())
                    {
                        Log.Fine("Asset");
                        var noAssets = (int)(inOutLine.MovementQty ?? 0m);
                        if (!product.IsOneAssetPerUOM())
                        {
                            noAssets = 1;
                        }

                        for (var i = 0; i < noAssets; i++)
                        {
                            var deliveryCount = i + 1;
                            if (!product.IsOneAssetPerUOM())
                            {
                                deliveryCount = 0;
                            }

                            var asset = new MAsset(inOut, inOutLine, deliveryCount);
                            asset.SaveEx(inOut.Get_TrxName());
                        }
                    }
                }
            }

            if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_REVERSECORRECT)
            {
                var inOut = (MInOut)po;
                //	Java: I_M_InOut inOutReversal = inOut.getReversal(); - the ported model keeps Reversal_ID.
                var inOutReversal = new MInOut(inOut.GetCtx(), inOut.Reversal_ID, inOut.Get_TrxName());
                foreach (var inOutLine in inOut.GetLines())
                {
                    //	De-Activate Asset.
                    var asset = MAsset.GetFromShipment(inOut.GetCtx(), inOutLine.M_InOutLine_ID, inOut.Get_TrxName());
                    if (asset is not null)
                    {
                        asset.IsActive = "N";
                        asset.Description = (asset.Description ?? string.Empty) + " (" + inOutReversal.DocumentNo + " #" + inOutLine.Line + "<-)";
                        asset.SaveEx();
                    }
                }
            }
        }

        return result;
    }

    /// <summary>Invoice-line model change shared with the callout (Java <c>modelChange_InvoiceLine</c>).</summary>
    /// <param name="model">the wrapped invoice line.</param>
    /// <param name="changeType">the change type (TYPE_*), or -1 when called from the callout.</param>
    public static void ModelChange_InvoiceLine(SetGetModel model, int changeType)
    {
        //	Set Asset Related Fields.
        if (-1 == changeType || Compiere.Util.ModelValidator.TYPE_BEFORE_NEW == changeType || Compiere.Util.ModelValidator.TYPE_BEFORE_CHANGE == changeType)
        {
            var isAsset = SetGetUtil.Get_AttrValueAsBoolean(model, X_C_InvoiceLine.COLUMNNAME_A_CreateAsset);
            var assetGroupId = 0;

            var productId = SetGetUtil.Get_AttrValueAsInt(model, X_C_InvoiceLine.COLUMNNAME_M_Product_ID);
            if (productId > 0)
            {
                var product = MProduct.Get(model.GetCtx(), productId, model.Get_TrxName());
                if (product is not null && product.IsCreateAsset())
                {
                    isAsset = product.GetID() > 0 && product.IsCreateAsset();
                    assetGroupId = product.GetA_Asset_Group_ID();
                }
                else
                {
                    assetGroupId = SetGetUtil.Get_AttrValueAsInt(model, X_C_InvoiceLine.COLUMNNAME_A_Asset_Group_ID);
                }
            }

            model.Set_AttrValue(X_C_InvoiceLine.COLUMNNAME_A_CreateAsset, isAsset);
            if (isAsset)
            {
                model.Set_AttrValue(X_C_InvoiceLine.COLUMNNAME_A_Asset_Group_ID, assetGroupId);
                model.Set_AttrValue("IsFixedAssetInvoice", isAsset);
                model.Set_AttrValue(X_C_InvoiceLine.COLUMNNAME_A_CreateAsset, "Y");
            }
            else
            {
                model.Set_AttrValue(X_C_InvoiceLine.COLUMNNAME_A_Asset_Group_ID, null);
                model.Set_AttrValue(X_C_InvoiceLine.COLUMNNAME_A_Asset_ID, null);
                model.Set_AttrValue("IsFixedAssetInvoice", false);
            }

            //	Validate persistent object.
            if (isAsset && model.GetPO() is MInvoiceLine invoiceLine)
            {
                //	If is expense, then asset is mandatory.
                if (A_CAPVSEXP_Expense == invoiceLine.A_CapvsExp && invoiceLine.A_Asset_ID <= 0)
                {
                    throw new global::Adempiere.Exceptions.FillMandatoryException(X_C_InvoiceLine.COLUMNNAME_A_Asset_ID);
                }

                //	Check Amounts & Qty.
                if ((invoiceLine.LineNetAmt ?? 0m) == 0m)
                {
                    throw new global::Adempiere.Exceptions.FillMandatoryException(X_C_InvoiceLine.COLUMNNAME_QtyEntered, X_C_InvoiceLine.COLUMNNAME_PriceEntered);
                }

                //	Check Product - fixed assets products shouldn't be stocked (but inventory objects are allowed).
                var product = invoiceLine.getProduct();
                if (product is not null && product.IsStocked == "Y" && invoiceLine.Get_ValueAsBoolean("IsFixedAssetInvoice"))
                {
                    throw new AssetProductStockedException(product);
                }
            }
        }

        //	Update Invoice Header.
        if (Compiere.Util.ModelValidator.TYPE_AFTER_NEW == changeType
            || Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE == changeType
            || Compiere.Util.ModelValidator.TYPE_AFTER_DELETE == changeType)
        {
            var invoiceId = SetGetUtil.Get_AttrValueAsInt(model, X_C_InvoiceLine.COLUMNNAME_C_Invoice_ID);
            const string sql = "UPDATE C_Invoice i SET IsFixedAssetInvoice"
                               + "=(SELECT COALESCE(MAX(il.IsFixedAssetInvoice),'N')"
                               + " FROM C_InvoiceLine il"
                               + " WHERE il.C_Invoice_ID=i.C_Invoice_ID"
                               + " AND il." + X_C_InvoiceLine.COLUMNNAME_IsDescription + "='N'"
                               + ")"
                               + " WHERE C_Invoice_ID=?";
            _ = DB.ExecuteUpdateEx(sql, [invoiceId], model.Get_TrxName());
        }
    }

    /// <summary>Before-save rule of an asset group: exactly one active default per client/organisation (Java <c>beforeSave(MAssetGroup, boolean)</c>).</summary>
    /// <param name="assetGroup">the group.</param>
    /// <param name="newRecord">whether the record is new.</param>
    /// <returns><see langword="null"/>.</returns>
    private string? BeforeSave(MAssetGroup assetGroup, bool newRecord)
    {
        if (assetGroup.Is_ValueChanged("IsDefault"))
        {
            var no = DB.GetSQLValue(assetGroup.Get_TrxName(),
                "SELECT count(*) FROM A_Asset_Group WHERE IsActive='Y' AND IsDefault='Y' AND Ad_Client_ID=? AND Ad_Org_ID=?",
                assetGroup.GetAD_Client_ID(), assetGroup.GetAD_Org_ID());
            if (no == 1 && !assetGroup.IsDefaultGroup() && !newRecord)
            {
                throw new InvalidOperationException("One active Default is expected");
            }
        }

        return null;
    }

    /// <summary>After-save rule of an asset group: a default group clears the other defaults (Java <c>afterSave(MAssetGroup, boolean)</c>).</summary>
    /// <param name="assetGroup">the group.</param>
    /// <param name="newRecord">whether the record is new.</param>
    /// <returns><see langword="null"/>.</returns>
    private string? AfterSave(MAssetGroup assetGroup, bool newRecord)
    {
        _ = newRecord;
        if (assetGroup.IsDefaultGroup())
        {
            _ = DB.ExecuteUpdateEx(
                "UPDATE A_Asset_Group SET IsDefault='N' WHERE IsActive='Y' AND Ad_Client_ID=? AND Ad_Org_ID=? AND A_Asset_Group_ID<>?",
                [assetGroup.GetAD_Client_ID(), assetGroup.GetAD_Org_ID(), assetGroup.A_Asset_Group_ID],
                assetGroup.Get_TrxName());
        }

        return null;
    }

    /// <summary>Before-delete rule of an asset group: the active default cannot be deleted (Java <c>beforeDelete(MAssetGroup)</c>).</summary>
    /// <param name="assetGroup">the group.</param>
    /// <returns><see langword="null"/>.</returns>
    private string? BeforeDelete(MAssetGroup assetGroup)
    {
        var no = DB.GetSQLValue(assetGroup.Get_TrxName(),
            "SELECT count(*) FROM A_Asset_Group WHERE IsActive='Y' AND IsDefault='Y' AND Ad_Client_ID=? AND Ad_Org_ID=? AND A_Asset_Group_ID=?",
            assetGroup.GetAD_Client_ID(), assetGroup.GetAD_Org_ID(), assetGroup.A_Asset_Group_ID);
        if (no == 1)
        {
            throw new InvalidOperationException("One active Default is expected");
        }

        return null;
    }

    /// <summary>Before-save rule of an invoice line (Java <c>beforeSave(MInvoiceLine, boolean)</c>): asset-group/product checks.</summary>
    /// <param name="invoiceLine">the invoice line.</param>
    /// <param name="newRecord">whether the record is new.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool BeforeSave(MInvoiceLine invoiceLine, bool newRecord)
    {
        _ = newRecord;
        //	Goodwill - Check for asset invoice.
        if (invoiceLine.A_CreateAsset == "Y")
        {
            var product = invoiceLine.getProduct();
            if (product is not null
                && A_CAPVSEXP_Capital == invoiceLine.A_CapvsExp
                && product.GetA_Asset_Group_ID() <= 0)
            {
                throw new global::Adempiere.Exceptions.AdempiereException(
                    "@A_Asset_Group_ID@ @NotFound@ @To@ @M_Product_ID@ : " + product.Name);
            }

            //	Check for asset group and product differences.
            if (product is not null && A_CAPVSEXP_Capital == invoiceLine.A_CapvsExp && invoiceLine.A_Asset_ID > 0)
            {
                var asset = MAsset.Get(invoiceLine.GetCtx(), invoiceLine.A_Asset_ID, null);
                if (asset is not null && invoiceLine.A_Asset_Group_ID != asset.A_Asset_Group_ID)
                {
                    throw new global::Adempiere.Exceptions.AdempiereException(
                        Msg.Translate(invoiceLine.GetCtx(), "Asset Group on Invoice Line is different from Asset Group on Asset"));
                }

                if (asset is not null && invoiceLine.M_Product_ID != asset.M_Product_ID)
                {
                    throw new global::Adempiere.Exceptions.AdempiereException(
                        Msg.Translate(invoiceLine.GetCtx(), "Product on Invoice Line is different from Asset Product"));
                }
            }

            //	Expense Asset_ID check.
            if (A_CAPVSEXP_Expense == invoiceLine.A_CapvsExp && invoiceLine.A_Asset_ID > 0)
            {
                var asset = MAsset.Get(invoiceLine.GetCtx(), invoiceLine.A_Asset_ID, null);
                if (asset is not null)
                {
                    invoiceLine.A_Asset_ID = asset.A_Asset_ID;
                    invoiceLine.A_Asset_Group_ID = asset.A_Asset_Group_ID;
                    invoiceLine.A_CapvsExp = A_CAPVSEXP_Expense;
                }
            }
        }

        return true;
    }

    /// <summary>Before-reverse-correct rule: a completed/closed asset addition blocks the reversal (Java <c>beforeReverseCorrect</c>).</summary>
    /// <param name="invoice">the invoice.</param>
    /// <returns>the error message, or <see langword="null"/>.</returns>
    private string? BeforeReverseCorrect(MInvoice invoice)
    {
        //	Goodwill - Check Asset Addition's status.
        if (invoice.Get_ValueAsBoolean("IsFixedAssetInvoice"))
        {
            const string sql = "SELECT A_Asset_Addition_ID FROM A_Asset_Addition WHERE C_Invoice_ID=? ";
            var assetAdditionId = DB.GetSQLValueEx(invoice.Get_TrxName(), sql, invoice.GetID());
            var assetAdd = new MAssetAddition(invoice.GetCtx(), assetAdditionId, invoice.Get_TrxName());
            if (assetAdd.GetDocStatus() == MAssetAddition.DOCSTATUS_Completed
                || assetAdd.GetDocStatus() == MAssetAddition.DOCSTATUS_Closed)
            {
                return "Can't Void or Reverse Invoice with Completed Asset Addition";
            }
        }

        //	End Check.
        return null;
    }

    /// <summary>After-void rule: voids the uncompleted asset addition (Java <c>afterVoid</c>).</summary>
    /// <param name="invoice">the invoice.</param>
    /// <returns>the error message, or <see langword="null"/>.</returns>
    private string? AfterVoid(MInvoice invoice)
    {
        //	Goodwill - check if invoice is for fixed asset.
        if (invoice.Get_ValueAsBoolean("IsFixedAssetInvoice"))
        {
            const string sql = "SELECT A_Asset_Addition_ID FROM A_Asset_Addition WHERE C_Invoice_ID=? ";
            var assetAdditionId = DB.GetSQLValueEx(invoice.Get_TrxName(), sql, invoice.GetID());
            var assetAdd = new MAssetAddition(invoice.GetCtx(), assetAdditionId, invoice.Get_TrxName());

            //	Void asset addition if it's not completed.
            if (MAssetAddition.DOCSTATUS_Drafted == assetAdd.GetDocStatus()
                || MAssetAddition.DOCSTATUS_InProgress == assetAdd.GetDocStatus()
                || MAssetAddition.DOCSTATUS_Invalid == assetAdd.GetDocStatus()
                || MAssetAddition.DOCSTATUS_Approved == assetAdd.GetDocStatus()
                || MAssetAddition.DOCSTATUS_NotApproved == assetAdd.GetDocStatus())
            {
                if (!assetAdd.ProcessIt(MAssetAddition.DOCACTION_Void))
                {
                    Log.Warning("Asset Addition Process Failed: " + assetAdd + " - " + assetAdd.GetProcessMsg());
                    throw new InvalidOperationException("Asset Addition Process Failed: " + assetAdd + " - " + assetAdd.GetProcessMsg());
                }

                assetAdd.SaveEx();
            }
        }

        return null;
    }
}
