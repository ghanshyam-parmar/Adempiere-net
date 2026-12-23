using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Generate PO from Sales Order.
/// Port of <c>org.compiere.process.OrderPOCreate</c> (289 Java lines), extending
/// <c>org.compiere.process.OrderPOCreateAbstract</c> (140 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Abstract base folded in</b>: the Java class extends the generated <c>OrderPOCreateAbstract</c>, which is not on
/// disk as a separate type in the port. Following the convention of the ported <c>RfQCreatePO</c>, its parameter fields,
/// the getters the Java subclass calls, its setter and its <c>prepare()</c> parameter reads are folded into this class with
/// the same parameter names and the same accessors (<see cref="GetParameterAsTimestamp"/>, <see cref="GetParameterToAsTimestamp"/>,
/// <see cref="GetParameterAsInt"/>, <see cref="GetParameterAsString"/>). The abstract <c>ID_FOR_PROCESS</c>/
/// <c>VALUE_FOR_PROCESS</c>/<c>NAME_FOR_PROCESS</c> constants and their static getters are not reproduced because the Java
/// subclass never uses them.</para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>List&lt;Object&gt;</c> → <see cref="List{T}"/> of <see cref="object"/>?; the <c>stream().forEach</c> becomes a
/// <c>foreach</c>.</item>
/// <item><c>Query.setClient_ID().setParameters(parameters).&lt;MOrder&gt;list()</c> →
/// <see cref="Query.SetClient_ID"/>/<see cref="Query.SetParameters"/> (the Java list is spread into the port's
/// <c>params</c> array) / <see cref="Query.List{T}"/>.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; <see cref="AdempiereException"/> is used for it
/// (the same substitution as in the ported <c>CostUpdate</c>).</item>
/// <item>Generated flag accessors are string flags: <c>setIsSOTrx(false)</c> → <c>IsSOTrx = "N"</c>,
/// <c>setIsDropShip(bool)</c> → <c>IsDropShip = "Y"/"N"</c>, <c>isDropShip()</c> → <c>IsDropShip == "Y"</c>,
/// <c>setC_DocTypeTarget_ID()</c>/<c>setBPartner(...)</c>/<c>saveEx()</c> are the ported <see cref="MOrder"/> methods.</item>
/// <item><c>salesOrder.setLink_Order_ID(...)</c>: the generated <c>Link_Order_ID</c> property is getter-only in the port,
/// so the write uses <see cref="PO.Set_ValueOfColumn"/> — the public equivalent of the generated setter's
/// <c>set_ValueNoCheck</c> (the same substitution documented by <c>ImportBPartner</c>). It is called on the same instance
/// whose id was just read, never across instances.</item>
/// <item><b>Reader/connection rule</b>: Java iterates the <c>M_Product_PO</c> <c>ResultSet</c> while creating and saving
/// purchase orders. ADO.NET allows a single active reader per connection, so the vendor/product rows are materialized
/// first and then processed in the same order (the substitution documented by <c>ImportBPartner</c>).</item>
/// <item><c>MOrgInfo.get(...)</c> returns <see langword="null"/> in the port when the record does not exist; the
/// null-forgiving operator keeps Java's dereference behaviour.</item>
/// <item>The Java local <c>bPartnerId</c> in <c>createFromProductPOInfo</c> and the Java <c>counter</c> semantics
/// (<c>createPOFromSO</c> returns the running counter and <c>doIt</c> adds it again) are reproduced unchanged.</item>
/// </list>
/// </remarks>
public class OrderPOCreate : SvrProcess
{
    /// <summary>Parameter Name for Date Ordered.</summary>
    private const string DATEORDERED = "DateOrdered";

    /// <summary>Parameter Name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter Name for Vendor.</summary>
    private const string VENDOR_ID = "Vendor_ID";

    /// <summary>Parameter Name for Order.</summary>
    private const string C_ORDER_ID = "C_Order_ID";

    /// <summary>Parameter Name for Drop Shipment.</summary>
    private const string ISDROPSHIP = "IsDropShip";

    /// <summary>Parameter Value for Date Ordered.</summary>
    private DateTime? dateOrdered;

    /// <summary>Parameter Value for Date Ordered (To).</summary>
    private DateTime? dateOrderedTo;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Vendor.</summary>
    private int vendorId;

    /// <summary>Parameter Value for Order.</summary>
    private int orderId;

    /// <summary>Parameter Value for Drop Shipment.</summary>
    private string? isDropShip;

    /// <summary>Order Counter.</summary>
    private int counter;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        //	OrderPOCreateAbstract.prepare()
        dateOrdered = GetParameterAsTimestamp(DATEORDERED);
        dateOrderedTo = GetParameterToAsTimestamp(DATEORDERED);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        vendorId = GetParameterAsInt(VENDOR_ID);
        orderId = GetParameterAsInt(C_ORDER_ID);
        isDropShip = GetParameterAsString(ISDROPSHIP);

        //	OrderPOCreate.prepare() — called from order window w/o parameters
        if (GetTable_ID() == MOrder.Table_ID && GetRecord_ID() > 0)
        {
            SetOrderId(GetRecord_ID());
        }
    }	//	prepare

    /// <summary>Getter Parameter Value for Date Ordered.</summary>
    /// <returns>Date ordered.</returns>
    private DateTime? GetDateOrdered() => dateOrdered;

    /// <summary>Getter Parameter Value for Date Ordered (To).</summary>
    /// <returns>Date ordered to.</returns>
    private DateTime? GetDateOrderedTo() => dateOrderedTo;

    /// <summary>Getter Parameter Value for Business Partner.</summary>
    /// <returns>Business partner id.</returns>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Getter Parameter Value for Vendor.</summary>
    /// <returns>Vendor id.</returns>
    private int GetVendorId() => vendorId;

    /// <summary>Getter Parameter Value for Order.</summary>
    /// <returns>Order id.</returns>
    private int GetOrderId() => orderId;

    /// <summary>Getter Parameter Value for Drop Shipment.</summary>
    /// <returns>Drop shipment flag.</returns>
    private string? GetIsDropShip() => isDropShip;

    /// <summary>Setter Parameter Value for Order.</summary>
    /// <param name="orderId">Order id.</param>
    private void SetOrderId(int orderId) => this.orderId = orderId;

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("DateOrdered=" + GetDateOrdered() + " - " + GetDateOrderedTo()
                 + " - C_BPartner_ID=" + GetBPartnerId() + " - Vendor_ID=" + GetVendorId()
                 + " - IsDropShip=" + GetIsDropShip() + " - C_Order_ID=" + GetOrderId());
        if (GetOrderId() == 0
            && GetDateOrdered() is null && GetDateOrderedTo() is null
            && GetBPartnerId() == 0 && GetVendorId() == 0)
        {
            throw new AdempiereException("@FillMandatory@ @AD_Process_Para_ID@");
        }

        //	Parameters
        var parameters = new List<object?>();
        // see https://github.com/adempiere/adempiere/issues/1649
        var whereClause = new StringBuilder("IsSOTrx = 'Y' AND DocStatus IN('IP', 'CO')");
        //	No Duplicates
        whereClause.Append(" AND NOT EXISTS (SELECT 1 FROM C_OrderLine ol WHERE ol.C_Order_ID=C_Order.C_Order_ID AND ol.Link_OrderLine_ID IS NOT NULL)");
        if (GetOrderId() != 0)
        {
            whereClause.Append(" AND C_Order.C_Order_ID=?");
            parameters.Add(GetOrderId());
        }
        else
        {
            if (GetBPartnerId() != 0)
            {
                whereClause.Append(" AND C_Order.C_BPartner_ID=?");
                parameters.Add(GetBPartnerId());
            }

            //	For vendor
            if (GetVendorId() != 0)
            {
                whereClause.Append(" AND EXISTS (SELECT 1 FROM C_OrderLine ol "
                                   + "INNER JOIN M_Product_PO po ON (ol.M_Product_ID = po.M_Product_ID) "
                                   + "WHERE C_Order.C_Order_ID = ol.C_Order_ID AND po.C_BPartner_ID=?)");
                parameters.Add(GetVendorId());
            }

            //	For Times
            if (GetDateOrdered() is not null && GetDateOrderedTo() is not null)
            {
                whereClause.Append(" AND TRUNC(C_Order.DateOrdered, 'DD') BETWEEN ? AND ?");
                parameters.Add(GetDateOrdered());
                parameters.Add(GetDateOrderedTo());
            }
            else if (GetDateOrdered() is not null && GetDateOrderedTo() is null)
            {
                whereClause.Append(" AND TRUNC(C_Order.DateOrdered, 'DD') >= ?");
                parameters.Add(GetDateOrdered());
            }
            else if (GetDateOrdered() is null && GetDateOrderedTo() is not null)
            {
                whereClause.Append(" AND TRUNC(C_Order.DateOrdered, 'DD') <= ?");
                parameters.Add(GetDateOrderedTo());
            }
        }

        //	Get from Std Query
        var orders = new Query(GetCtx(), I_C_Order.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetParameters(parameters.ToArray())
            .List<MOrder>();
        foreach (var order in orders)
        {
            counter += CreatePOFromSO(order);
        }

        //
        return "@Created@ " + counter;
    }	//	doIt

    /// <summary>
    /// Create PO From SO.
    /// </summary>
    /// <param name="salesOrder">Sales order.</param>
    /// <returns>Number of POs created.</returns>
    private int CreatePOFromSO(MOrder salesOrder)
    {
        log.Info(salesOrder.ToString());
        var salesOrderLines = salesOrder.getLines(true, null);
        if (salesOrderLines is null
            || salesOrderLines.Length == 0)
        {
            log.Warning("No Lines - " + salesOrder);
            return 0;
        }

        //
        MOrder? purchaseOrder;
        if (salesOrder.DropShip_BPartner_ID > 0)
        {
            purchaseOrder = CreateFromSOInfo(salesOrder, salesOrderLines);
        }
        else
        {
            purchaseOrder = CreateFromProductPOInfo(salesOrder, salesOrderLines);
        }

        //	Set Reference to PO
        if (counter == 1 && purchaseOrder is not null)
        {
            salesOrder.Set_ValueOfColumn(X_C_Order.COLUMNNAME_Link_Order_ID, purchaseOrder.C_Order_ID);
            salesOrder.SaveEx();
        }

        return counter;
    }	//	createPOFromSO

    /// <summary>
    /// Create from Sales Order Info.
    /// </summary>
    /// <param name="salesOrder">Sales order.</param>
    /// <param name="salesOrderLines">Sales order lines.</param>
    /// <returns>Purchase Order Generated.</returns>
    private MOrder CreateFromSOInfo(MOrder salesOrder, MOrderLine[] salesOrderLines)
    {
        var purchaseOrder = CreatePOForVendor(salesOrder.DropShip_BPartner_ID, salesOrder);
        AddLog(0, null, null, purchaseOrder.DocumentNo);
        counter++;
        CreateLines(purchaseOrder, salesOrderLines, -1);
        //	Generated
        return purchaseOrder;
    }

    /// <summary>
    /// Create from Product PO Info.
    /// </summary>
    /// <param name="salesOrder">Sales order.</param>
    /// <param name="salesOrderLines">Sales order lines.</param>
    /// <returns>Purchase Order generated.</returns>
    private MOrder? CreateFromProductPOInfo(MOrder salesOrder, MOrderLine[] salesOrderLines)
    {
        //	Order Lines with a Product which has a current vendor
        var sql = "SELECT MIN(po.C_BPartner_ID), po.M_Product_ID "
                  + "FROM M_Product_PO po"
                  + " INNER JOIN C_OrderLine ol ON (po.M_Product_ID=ol.M_Product_ID) "
                  + "WHERE ol.C_Order_ID=? AND po.IsCurrentVendor='Y' "
                  + ((GetVendorId() > 0) ? " AND po.C_BPartner_ID=? " : "")
                  + "GROUP BY po.M_Product_ID "
                  + "ORDER BY 1";
        MOrder? purchaseOrder = null;
        try
        {
            var parameters = new List<object?> { salesOrder.C_Order_ID };
            if (GetVendorId() != 0)
            {
                parameters.Add(GetVendorId());
            }

            //	Java iterates the ResultSet while creating orders; materialized first, see the type remarks.
            var vendors = new List<(int BPartnerId, int ProductId)>();
            using (var pstmt = DB.PrepareStatement(sql, parameters, Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    //	New Order
                    vendors.Add((rs.GetInt32(0), rs.GetInt32(1)));
                }
            }

            foreach (var vendor in vendors)
            {
                //	New Order
                var bPartnerId = vendor.BPartnerId;
                if (purchaseOrder is null
                    || purchaseOrder.Bill_BPartner_ID != bPartnerId)
                {
                    purchaseOrder = CreatePOForVendor(vendor.BPartnerId, salesOrder);
                    AddLog(0, null, null, purchaseOrder.DocumentNo);
                    counter++;
                }

                //	Line
                var productId = vendor.ProductId;
                CreateLines(purchaseOrder!, salesOrderLines, productId);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //	Default
        return purchaseOrder;
    }	//	createFromProductPOInfo

    /// <summary>
    /// Create PO for Vendor.
    /// </summary>
    /// <param name="bPartnerId">Vendor.</param>
    /// <param name="salesOrder">Sales order.</param>
    /// <returns>The created purchase order.</returns>
    public MOrder CreatePOForVendor(int bPartnerId, MOrder salesOrder)
    {
        var purchaseOrder = new MOrder(GetCtx(), 0, Get_TrxName());
        purchaseOrder.SetClientOrg(salesOrder.AD_Client_ID, salesOrder.AD_Org_ID);
        purchaseOrder.IsSOTrx = "N";	//	setIsSOTrx (false)
        purchaseOrder.setC_DocTypeTarget_ID();
        //
        purchaseOrder.Description = salesOrder.Description;
        purchaseOrder.POReference = salesOrder.DocumentNo;
        purchaseOrder.PriorityRule = salesOrder.PriorityRule;
        purchaseOrder.SalesRep_ID = salesOrder.SalesRep_ID;
        purchaseOrder.M_Warehouse_ID = salesOrder.M_Warehouse_ID;
        //	Set Vendor
        var vendor = new MBPartner(GetCtx(), bPartnerId, Get_TrxName());
        purchaseOrder.setBPartner(vendor);
        //	Drop Ship
        if (!global::Compiere.Util.Util.IsEmpty(GetIsDropShip()))
        {
            purchaseOrder.IsDropShip = GetIsDropShip() == "Y" ? "Y" : "N";
            if (salesOrder.IsDropShip == "Y" && salesOrder.DropShip_BPartner_ID != 0)
            {
                purchaseOrder.DropShip_BPartner_ID = salesOrder.DropShip_BPartner_ID;
                purchaseOrder.DropShip_Location_ID = salesOrder.DropShip_Location_ID;
                purchaseOrder.DropShip_User_ID = salesOrder.DropShip_User_ID;
            }
            else
            {
                purchaseOrder.DropShip_BPartner_ID = salesOrder.C_BPartner_ID;
                purchaseOrder.DropShip_Location_ID = salesOrder.C_BPartner_Location_ID;
                purchaseOrder.DropShip_User_ID = salesOrder.AD_User_ID;
            }

            // get default drop ship warehouse
            var orginfo = MOrgInfo.Get(GetCtx(), purchaseOrder.AD_Org_ID, Get_TrxName())!;
            if (orginfo.DropShip_Warehouse_ID != 0)
            {
                purchaseOrder.M_Warehouse_ID = orginfo.DropShip_Warehouse_ID;
            }
            else
            {
                log.Log(LogLevel.Severe, "Must specify drop ship warehouse in org info.");
            }
        }

        //	References
        purchaseOrder.C_Activity_ID = salesOrder.C_Activity_ID;
        purchaseOrder.C_Campaign_ID = salesOrder.C_Campaign_ID;
        purchaseOrder.C_Project_ID = salesOrder.C_Project_ID;
        purchaseOrder.User1_ID = salesOrder.User1_ID;
        purchaseOrder.User2_ID = salesOrder.User2_ID;
        purchaseOrder.User3_ID = salesOrder.User3_ID;
        purchaseOrder.User4_ID = salesOrder.User4_ID;
        //
        purchaseOrder.SaveEx();
        return purchaseOrder;
    }	//	createPOForVendor

    /// <summary>
    /// Create Lines for Purchase Order.
    /// </summary>
    /// <param name="purchaseOrder">Purchase order.</param>
    /// <param name="salesOrderLines">Sales order lines.</param>
    /// <param name="productId">Product id, or a negative value for all lines.</param>
    private void CreateLines(MOrder purchaseOrder, MOrderLine[] salesOrderLines, int productId)
    {
        foreach (var line in salesOrderLines)
        {
            if (line.M_Product_ID == productId
                || productId < 0)
            {
                var poLine = new MOrderLine(purchaseOrder);
                poLine.setLink_OrderLine_ID(line.C_OrderLine_ID);
                poLine.M_Product_ID = line.M_Product_ID;
                poLine.setC_Charge_ID(line.C_Charge_ID);
                poLine.setM_AttributeSetInstance_ID(line.M_AttributeSetInstance_ID);
                poLine.setC_UOM_ID(line.C_UOM_ID);
                poLine.setQtyEntered(line.QtyEntered);
                poLine.setQtyOrdered(line.QtyOrdered);
                poLine.Description = line.Description;
                poLine.DatePromised = line.DatePromised;
                poLine.setPrice();
                poLine.SaveEx();
                //	Set link to source
                line.setLink_OrderLine_ID(poLine.C_OrderLine_ID);
                line.SaveEx();
            }
        }
    }
}	//	OrderPOCreate
