using System.Text;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Cost;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create PO from Requisition.
/// Port of <c>org.compiere.process.RequisitionPOCreate</c> (457 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>RequisitionPOCreateAbstract</c>. That abstract class is not on disk as
/// a separate type in the port: its parameter fields, getters and <c>prepare()</c> are folded into this class (same
/// parameter names) and <see cref="Prepare"/> reads them with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/>.</para>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?; <c>BigDecimal</c> →
/// <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>HashMap</c> →
/// <see cref="Dictionary{TKey,TValue}"/>; <c>List&lt;Integer&gt;</c> → <see cref="List{T}"/> of
/// <see cref="int"/>.</item>
/// <item><c>BigDecimal.add</c> → <c>+</c> with <c>?? 0m</c> for the nullable generated columns (Java's
/// <c>getQtyOrdered()</c>/<c>getQty()</c> are never-null in the Java models).</item>
/// <item><c>Timestamp.compareTo(...) != 0</c> → <see cref="DateTime"/> inequality; <c>X_Y.equals(...)</c> on
/// document status → status inequality.</item>
/// <item><c>Query.scroll()</c> + <c>POResultSet</c> (Java iterates a forward-only result set) →
/// <see cref="Query.List{T}"/>, which materializes the same rows with the same parameters and order and is then
/// iterated in the same order. The Java <c>DB.close(rs)</c> finally block is therefore not needed.</item>
/// <item><c>org.apache.commons.collections4.keyvalue.MultiKey</c> (the order-cache key) → a value tuple of the same three
/// components (partner, date required, price list), which has the same equality semantics.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the failure is thrown as
/// <see cref="AdempiereException"/> with the same message (the same substitution the sibling process ports use).
/// <see cref="NoVendorForProductException"/> is ported and is thrown unchanged.</item>
/// <item><c>log.info</c>/<c>log.warning</c> → <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Warning(string)"/>;
/// <c>Msg.getElement</c> → <see cref="Msg.GetElement(IDictionary{string, object?}, string?)"/>.</item>
/// </list>
/// <para>Line class: <c>MRequisitionLine</c> is ported in <c>Compiere.Model</c> (<c>MRequisitionLine : X_M_RequisitionLine</c>),
/// so the process uses the real model: <c>getParent()</c>, <c>getDateRequired()</c>, the generated column properties and
/// <c>saveEx()</c> are its members. The only adjustment is where the lines come from: the ported
/// <c>MRequisition.GetLines()</c> still materializes the generated <c>X_M_RequisitionLine</c> rows (its own staging note),
/// so the single-requisition branch issues Java's equivalent query (<c>M_Requisition.getLines</c> is
/// <c>M_Requisition_ID=?</c> ordered by <c>Line</c>) with the <see cref="MRequisitionLine"/> class. No column or filter
/// changes; the same rows are read.</para>
/// <para>Omitted Java members: the generated abstract setters (<c>setRequisitionId</c>, <c>setOrgId</c>,
/// <c>setWarehouseId</c>, <c>setDateDoc</c>, <c>setDateDocTo</c>, <c>setDateRequired</c>,
/// <c>setDateRequiredTo</c>, <c>setPriorityRule</c>, <c>setUserId</c>, <c>setProductId</c>,
/// <c>setProductCategoryId</c>, <c>setBPGroupId</c>, <c>setConsolidateDocument</c>, <c>setDocTypeId</c>) are not
/// reproduced because the Java class never calls them; the getters it does call are. <c>serialVersionUID</c> is omitted
/// (no Java serialization).</para>
/// </remarks>
public class RequisitionPOCreate : SvrProcess
{
    /// <summary>Parameter Name for Requisition.</summary>
    private const string M_REQUISITION_ID = "M_Requisition_ID";

    /// <summary>Parameter Name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Warehouse.</summary>
    private const string M_WAREHOUSE_ID = "M_Warehouse_ID";

    /// <summary>Parameter Name for Document Date.</summary>
    private const string DATEDOC = "DateDoc";

    /// <summary>Parameter Name for Date Required.</summary>
    private const string DATEREQUIRED = "DateRequired";

    /// <summary>Parameter Name for Priority.</summary>
    private const string PRIORITYRULE = "PriorityRule";

    /// <summary>Parameter Name for User/Contact.</summary>
    private const string AD_USER_ID = "AD_User_ID";

    /// <summary>Parameter Name for Product.</summary>
    private const string M_PRODUCT_ID = "M_Product_ID";

    /// <summary>Parameter Name for Product Category.</summary>
    private const string M_PRODUCT_CATEGORY_ID = "M_Product_Category_ID";

    /// <summary>Parameter Name for Business Partner Group.</summary>
    private const string C_BP_GROUP_ID = "C_BP_Group_ID";

    /// <summary>Parameter Name for Consolidate to one Document.</summary>
    private const string CONSOLIDATEDOCUMENT = "ConsolidateDocument";

    /// <summary>Parameter Name for Document Type.</summary>
    private const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Order.</summary>
    private MOrder? purchaseOrder;

    /// <summary>Order Line.</summary>
    private MOrderLine? purcaseOrderLine;

    /// <summary>Orders Cache: (C_BPartner_ID, DateRequired, M_PriceList_ID) → MOrder.</summary>
    private readonly Dictionary<(int BPartnerId, DateTime? DateRequired, int PriceListId), MOrder> purchaseOrdersCache = [];

    /// <summary>Parameter Value for Requisition.</summary>
    private int requisitionIdParameter;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Warehouse.</summary>
    private int warehouseId;

    /// <summary>Parameter Value for Document Date.</summary>
    private DateTime? dateDoc;

    /// <summary>Parameter Value for Document Date(To).</summary>
    private DateTime? dateDocTo;

    /// <summary>Parameter Value for Date Required.</summary>
    private DateTime? dateRequired;

    /// <summary>Parameter Value for Date Required(To).</summary>
    private DateTime? dateRequiredTo;

    /// <summary>Parameter Value for Priority.</summary>
    private string? priorityRule;

    /// <summary>Parameter Value for User/Contact.</summary>
    private int userId;

    /// <summary>Parameter Value for Product.</summary>
    private int productIdParameter;

    /// <summary>Parameter Value for Product Category.</summary>
    private int productCategoryId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int bPGroupId;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool consolidateDocument;

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>Parameter Value for Requisition.</summary>
    private int GetRequisitionId() => requisitionIdParameter;

    /// <summary>Parameter Value for Organization.</summary>
    private int GetOrgId() => orgId;

    /// <summary>Parameter Value for Warehouse.</summary>
    private int GetWarehouseId() => warehouseId;

    /// <summary>Parameter Value for Document Date.</summary>
    private DateTime? GetDateDoc() => dateDoc;

    /// <summary>Parameter Value for Document Date(To).</summary>
    private DateTime? GetDateDocTo() => dateDocTo;

    /// <summary>Parameter Value for Date Required.</summary>
    private DateTime? GetDateRequired() => dateRequired;

    /// <summary>Parameter Value for Date Required(To).</summary>
    private DateTime? GetDateRequiredTo() => dateRequiredTo;

    /// <summary>Parameter Value for Priority.</summary>
    private string? GetPriorityRule() => priorityRule;

    /// <summary>Parameter Value for User/Contact.</summary>
    private int GetUserId() => userId;

    /// <summary>Parameter Value for Product.</summary>
    private int GetProductId() => productIdParameter;

    /// <summary>Parameter Value for Product Category.</summary>
    private int GetProductCategoryId() => productCategoryId;

    /// <summary>Parameter Value for Business Partner Group.</summary>
    private int GetBPGroupId() => bPGroupId;

    /// <summary>Parameter Value for Consolidate to one Document.</summary>
    private bool IsConsolidateDocument() => consolidateDocument;

    /// <summary>Parameter Value for Document Type.</summary>
    private int GetDocTypeId() => docTypeId;

    /// <summary>Requisition id being processed.</summary>
    private int requisitionId;

    /// <summary>Product id being processed.</summary>
    private int productId;

    /// <summary>Attribute set instance id being processed.</summary>
    private int attributeSetInstanceId;

    /// <summary>BPartner.</summary>
    private MBPartner? businessPartner;

    /// <summary>Vendors that do not belong to the requested business partner group.</summary>
    private readonly List<int> m_excludedVendors = [];

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        requisitionIdParameter = GetParameterAsInt(M_REQUISITION_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        warehouseId = GetParameterAsInt(M_WAREHOUSE_ID);
        dateDoc = GetParameterAsTimestamp(DATEDOC);
        dateDocTo = GetParameterToAsTimestamp(DATEDOC);
        dateRequired = GetParameterAsTimestamp(DATEREQUIRED);
        dateRequiredTo = GetParameterToAsTimestamp(DATEREQUIRED);
        priorityRule = GetParameterAsString(PRIORITYRULE);
        userId = GetParameterAsInt(AD_USER_ID);
        productIdParameter = GetParameterAsInt(M_PRODUCT_ID);
        productCategoryId = GetParameterAsInt(M_PRODUCT_CATEGORY_ID);
        bPGroupId = GetParameterAsInt(C_BP_GROUP_ID);
        consolidateDocument = GetParameterAsBoolean(CONSOLIDATEDOCUMENT);
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        // Processing Requisition Lines from Smart Browser M_Requisition_Create_PO_From_Requisition
        var selectionKeys = GetSelectionKeys();
        if (selectionKeys is not null && selectionKeys.Count > 0)
        {
            foreach (var selectedRequisitionLineId in selectionKeys)
            {
                var selectedRequisitionLine = new MRequisitionLine(GetCtx(), selectedRequisitionLineId, Get_TrxName());
                Process(selectedRequisitionLine);
            }

            //Close Orders
            CloseOrder();
            return "";
        }

        //	Specific
        if (GetRequisitionId() != 0)
        {
            log.Info("M_Requisition_ID=" + GetRequisitionId());
            var requisition = new MRequisition(GetCtx(), GetRequisitionId(), Get_TrxName());
            //	Java: !MRequisition.DOCSTATUS_Completed.equals(requisition.getDocStatus())
            if (DocAction.STATUS_Completed != requisition.DocStatus)
            {
                throw new AdempiereException("@DocStatus@ = " + requisition.DocStatus);
            }

            //	Java: MRequisitionLine[] requisitionLines = requisition.getLines(); the ported
            //	MRequisition.GetLines still returns the generated X_M_RequisitionLine rows, so Java's line query
            //	(M_Requisition_ID=? ordered by Line) is issued here with the real line model.
            var orderRequisitionLines = new Query(GetCtx(), MRequisitionLine.Table_Name,
                    MRequisitionLine.COLUMNNAME_M_Requisition_ID + "=?", Get_TrxName())
                .SetParameters(requisition.GetID())
                .SetOrderBy(MRequisitionLine.COLUMNNAME_Line)
                .List<MRequisitionLine>()
                .ToArray();
            for (var i = 0; i < orderRequisitionLines.Length; i++)
            {
                if (orderRequisitionLines[i].C_OrderLine_ID == 0)
                {
                    Process(orderRequisitionLines[i]);
                }
            }

            CloseOrder();
            return "";
        }	//	single Requisition

        //
        log.Info("AD_Org_ID=" + GetOrgId()
                 + ", M_Warehouse_ID=" + GetWarehouseId()
                 + ", DateDoc=" + GetDateDoc() + "/" + GetDateDocTo()
                 + ", DateRequired=" + GetDateRequired() + "/" + GetDateRequiredTo()
                 + ", PriorityRule=" + GetPriorityRule()
                 + ", AD_User_ID=" + GetUserId()
                 + ", M_Product_ID=" + GetProductId()
                 + ", ConsolidateDocument" + IsConsolidateDocument());

        var parameters = new List<object?>();
        var whereClause = new StringBuilder("C_OrderLine_ID IS NULL");
        if (GetOrgId() > 0)
        {
            whereClause.Append(" AND AD_Org_ID=?");
            parameters.Add(GetOrgId());
        }

        if (GetProductId() > 0)
        {
            whereClause.Append(" AND M_Product_ID=?");
            parameters.Add(GetProductId());
        }
        else if (GetProductCategoryId() > 0)
        {
            whereClause.Append(" AND EXISTS (SELECT 1 FROM M_Product p WHERE M_RequisitionLine.M_Product_ID=p.M_Product_ID")
                .Append(" AND p.M_Product_Category_ID=?)");
            parameters.Add(GetProductCategoryId());
        }

        if (GetBPGroupId() > 0)
        {
            whereClause.Append(" AND (")
                .Append("M_RequisitionLine.C_BPartner_ID IS NULL")
                .Append(" OR EXISTS (SELECT 1 FROM C_BPartner bp WHERE M_RequisitionLine.C_BPartner_ID=bp.C_BPartner_ID AND bp.C_BP_Group_ID=?)")
                .Append(")");
            parameters.Add(GetBPGroupId());
        }

        //
        //	Requisition Header
        whereClause.Append(" AND EXISTS (SELECT 1 FROM M_Requisition r WHERE M_RequisitionLine.M_Requisition_ID=r.M_Requisition_ID")
            .Append(" AND r.DocStatus=?");
        parameters.Add(DocAction.STATUS_Completed);
        if (GetWarehouseId() > 0)
        {
            whereClause.Append(" AND r.M_Warehouse_ID=?");
            parameters.Add(GetWarehouseId());
        }

        if (GetDateDoc() is not null)
        {
            whereClause.Append(" AND r.DateDoc >= ?");
            parameters.Add(GetDateDoc());
        }

        if (GetDateDocTo() is not null)
        {
            whereClause.Append(" AND r.DateDoc <= ?");
            parameters.Add(GetDateDocTo());
        }

        if (GetDateRequired() is not null)
        {
            whereClause.Append(" AND r.DateRequired >= ?");
            parameters.Add(GetDateRequired());
        }

        if (GetDateRequiredTo() is not null)
        {
            whereClause.Append(" AND r.DateRequired <= ?");
            parameters.Add(GetDateRequiredTo());
        }

        if (GetPriorityRule() is not null)
        {
            whereClause.Append(" AND r.PriorityRule >= ?");
            parameters.Add(GetPriorityRule());
        }

        if (GetUserId() > 0)
        {
            whereClause.Append(" AND r.AD_User_ID=?");
            parameters.Add(GetUserId());
        }

        whereClause.Append(")"); // End Requisition Header
        //
        // ORDER BY clause
        var orderClause = new StringBuilder();
        if (!IsConsolidateDocument())
        {
            orderClause.Append("M_Requisition_ID, ");
        }

        orderClause.Append("(SELECT DateRequired FROM M_Requisition r WHERE M_RequisitionLine.M_Requisition_ID=r.M_Requisition_ID),");
        orderClause.Append("M_Product_ID, C_Charge_ID, M_AttributeSetInstance_ID");

        //	Java: new Query(...).setParameters(params).setOrderBy(...).setClient_ID().scroll(); the forward-only
        //	result set is replaced by the materialized list of the same rows.
        var poRequisitionLines = new Query(GetCtx(), MRequisitionLine.Table_Name, whereClause.ToString(),
                Get_TrxName())
            .SetParameters(parameters.ToArray())
            .SetOrderBy(orderClause.ToString())
            .SetClient_ID()
            .List<MRequisitionLine>();
        foreach (var requisitionLine in poRequisitionLines)
        {
            Process(requisitionLine);
        }

        CloseOrder();
        return "";
    }	//	doit

    /// <summary>
    /// Process Line.
    /// </summary>
    /// <param name="requisitionLine">Request line.</param>
    private void Process(MRequisitionLine requisitionLine)
    {
        if (requisitionLine.M_Product_ID == 0 && requisitionLine.C_Charge_ID == 0)
        {
            log.Warning("Ignored Line" + requisitionLine.Line
                        + " " + requisitionLine.Description
                        + " - " + requisitionLine.LineNetAmt);
            return;
        }

        if (!IsConsolidateDocument() && requisitionLine.M_Requisition_ID != requisitionId)
        {
            CloseOrder();
        }

        var lineDateRequired = requisitionLine.GetDateRequired();
        if (purcaseOrderLine is null
            || requisitionLine.M_Product_ID != productId
            || requisitionLine.M_AttributeSetInstance_ID != attributeSetInstanceId
            || requisitionLine.C_Charge_ID != 0		//	single line per charge
            || purchaseOrder is null
            || purchaseOrder.DatePromised != lineDateRequired
           )
        {
            NewLine(requisitionLine);
            // No Order Line was produced (vendor was not valid/allowed) => SKIP
            if (purcaseOrderLine is null)
            {
                return;
            }
        }

        //	Update Order Line
        //	Java: purcaseOrderLine.setQty(purcaseOrderLine.getQtyOrdered().add(requisitionLine.getQty()));
        //	Java would throw if newLine() had not produced the order line; the null-forgiving assignment expresses
        //	that invariant once, so the two following reads need no further suppression.
        var orderLine = purcaseOrderLine!;
        orderLine.setQty((orderLine.QtyOrdered ?? 0m) + (requisitionLine.Qty ?? 0m));
        //	Update Requisition Line
        requisitionLine.C_OrderLine_ID = orderLine.C_OrderLine_ID;
        requisitionLine.SaveEx();
    }	//	process

    /// <summary>
    /// Create new Order.
    /// </summary>
    /// <param name="requisitionLine">Request line.</param>
    /// <param name="partnerId">BPartner.</param>
    private void NewOrder(MRequisitionLine requisitionLine, int partnerId)
    {
        if (purchaseOrder is not null)
        {
            CloseOrder();
        }

        //	BPartner
        if (businessPartner is null || partnerId != businessPartner.GetID())
        {
            businessPartner = MBPartner.Get(GetCtx(), partnerId);
        }

        //	Order
        var orderDateRequired = requisitionLine.GetDateRequired();
        var priceListId = requisitionLine.GetParent().M_PriceList_ID;
        var key = (partnerId, orderDateRequired, priceListId);
        if (!purchaseOrdersCache.TryGetValue(key, out var order))
        {
            order = new MOrder(GetCtx(), 0, Get_TrxName());
            order.AD_Org_ID = requisitionLine.AD_Org_ID;
            order.M_Warehouse_ID = requisitionLine.GetParent().M_Warehouse_ID;
            order.DatePromised = orderDateRequired;
            order.IsSOTrx = "N"; //	setIsSOTrx(false)
            if (GetDocTypeId() > 0)
            {
                order.C_DocTypeTarget_ID = GetDocTypeId();
            }
            else
            {
                order.setC_DocTypeTarget_ID();
            }

            order.setBPartner(businessPartner);
            order.setM_PriceList_ID(priceListId);
            //	default po document type
            if (!IsConsolidateDocument())
            {
                order.Description = Msg.GetElement(GetCtx(), "M_Requisition_ID")
                                    + ": " + requisitionLine.GetParent().DocumentNo;
            }

            //	Prepare Save
            order.SaveEx();
            // Put to cache
            purchaseOrdersCache[key] = order;
        }

        purchaseOrder = order;
        requisitionId = requisitionLine.M_Requisition_ID;
    }	//	newOrder

    /// <summary>
    /// Close Order.
    /// </summary>
    private void CloseOrder()
    {
        if (purcaseOrderLine is not null)
        {
            purcaseOrderLine.SaveEx();
        }

        if (purchaseOrder is not null)
        {
            var order = purchaseOrder;
            order.Load(Get_TrxName());
            AddLog(0, null, order.GrandTotal, order.DocumentNo);
        }

        purchaseOrder = null;
        purcaseOrderLine = null;
    }	//	closeOrder

    /// <summary>
    /// New Order Line (different Product).
    /// </summary>
    /// <param name="requisitionLine">Request line.</param>
    private void NewLine(MRequisitionLine requisitionLine)
    {
        if (purcaseOrderLine is not null)
        {
            purcaseOrderLine.SaveEx();
        }

        purcaseOrderLine = null;
        var product = MProduct.Get(GetCtx(), requisitionLine.M_Product_ID);

        //	Get Business Partner
        var partnerId = requisitionLine.C_BPartner_ID;
        if (partnerId != 0)
        {
            //	Java: empty branch
        }
        else if (requisitionLine.C_Charge_ID != 0)
        {
            //	Java would throw if the charge did not load; the null-forgiving assignment expresses that.
            var charge = MCharge.Get(GetCtx(), requisitionLine.C_Charge_ID)!;
            partnerId = charge.C_BPartner_ID;
            if (partnerId == 0)
            {
                //	Java: throw new AdempiereUserError("No Vendor for Charge " + charge.getName());
                throw new AdempiereException("No Vendor for Charge " + charge.Name);
            }
        }
        else
        {
            // Find Strategic Vendor for Product
            // TODO: refactor
            var pproductPurchaseInfo = MProductPO.GetOfProduct(GetCtx(), product!.M_Product_ID, null);
            for (var i = 0; i < pproductPurchaseInfo.Length; i++)
            {
                //	Java: pproductPurchaseInfo[i].isCurrentVendor()
                if (pproductPurchaseInfo[i].IsCurrentVendor == "Y"
                    && pproductPurchaseInfo[i].C_BPartner_ID != 0)
                {
                    partnerId = pproductPurchaseInfo[i].C_BPartner_ID;
                    break;
                }
            }

            if (partnerId == 0 && pproductPurchaseInfo.Length > 0)
            {
                partnerId = pproductPurchaseInfo[0].C_BPartner_ID;
            }

            if (partnerId == 0)
            {
                throw new NoVendorForProductException(product?.Name);
            }
        }

        if (!IsGenerateForVendor(partnerId))
        {
            log.Info("Skip for partner " + partnerId);
            return;
        }

        //	New Order - Different Vendor
        if (purchaseOrder is null
            || purchaseOrder.C_BPartner_ID != partnerId)
        {
            NewOrder(requisitionLine, partnerId);
        }

        //	No Order Line
        //	Java creates the line from the (non-null) order it has just obtained; the null-forgiving assignment
        //	expresses that invariant.
        var newOrderLine = new MOrderLine(purchaseOrder!);
        purcaseOrderLine = newOrderLine;
        newOrderLine.DatePromised = requisitionLine.GetDateRequired();
        if (product is not null)
        {
            newOrderLine.setProduct(product);
            newOrderLine.setM_AttributeSetInstance_ID(requisitionLine.M_AttributeSetInstance_ID);
        }
        else
        {
            newOrderLine.setC_Charge_ID(requisitionLine.C_Charge_ID);
            newOrderLine.setPriceActual(requisitionLine.PriceActual);
        }

        newOrderLine.AD_Org_ID = requisitionLine.AD_Org_ID;
        if (requisitionLine.C_Tax_ID > 0)
        {
            newOrderLine.C_Tax_ID = requisitionLine.C_Tax_ID;
        }

        //	Prepare Save
        productId = requisitionLine.M_Product_ID;
        attributeSetInstanceId = requisitionLine.M_AttributeSetInstance_ID;
        newOrderLine.SaveEx();
    }	//	newLine

    /// <summary>
    /// Do we need to generate Purchase Orders for given Vendor.
    /// </summary>
    /// <param name="partnerId">Business partner.</param>
    /// <returns><see langword="true"/> if it's allowed.</returns>
    private bool IsGenerateForVendor(int partnerId)
    {
        // No filter group was set => generate for all vendors
        if (GetBPGroupId() <= 0)
        {
            return true;
        }

        if (m_excludedVendors.Contains(partnerId))
        {
            return false;
        }

        //
        var match = new Query(GetCtx(), MBPartner.Table_Name, "C_BPartner_ID=? AND C_BP_Group_ID=?", Get_TrxName())
            .SetParameters(partnerId, GetBPGroupId())
            .Match();
        if (!match)
        {
            m_excludedVendors.Add(partnerId);
        }

        return match;
    }
}	//	RequisitionPOCreate
