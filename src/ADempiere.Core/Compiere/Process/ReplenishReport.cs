using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Replenishment Report.
/// Port of <c>org.compiere.process.ReplenishReport</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>Env.ZERO</c> → <c>0m</c>.
/// <para>
/// The generated base class <c>ReplenishReportAbstract</c> is not on disk, so its used members are inlined here: the
/// parameter constants and fields, <c>prepare()</c> (which only assigns the parameters) and the four getters the Java
/// class calls (<c>getWarehouseId</c>, <c>getBPartnerId</c>, <c>getReplenishmentCreate</c>, <c>getDocTypeId</c>). The
/// generated base also reads <c>M_Product_Category_ID</c> and <c>M_Product_ID</c>, but <c>ReplenishReport.java</c> never
/// reads those two properties, so they are not carried (unused members). If <c>ReplenishReportAbstract</c> is ported
/// later, this class should derive from it again.
/// </para>
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>AdempiereUserError</c>/<c>AdempiereSystemError</c> → <see cref="AdempiereException"/> with the same message
/// text (neither error class is ported).</item>
/// <item><c>MBPartner</c> → <see cref="X_C_BPartner"/>; <c>getLocations</c>/<c>getContacts</c> →
/// <c>GetPartnerLocations</c>/<c>GetPartnerContacts</c>.</item>
/// <item><c>MOrder</c>/<c>MOrderLine</c> → <see cref="X_C_Order"/>/<see cref="X_C_OrderLine"/> in <c>CreatePO</c>;
/// <c>MOrder.setBPartner</c> → <c>SetBusinessPartner(X_C_Order, X_C_BPartner)</c>. <c>MOrderLine.setPrice()</c> and the
/// <c>MOrder</c> constructor/beforeSave defaults are not ported (no price-list/UOM engine on disk), so the created
/// purchase order lines carry quantities but no computed price.</item>
/// <item><c>MRequisition</c>/<c>MRequisitionLine</c> → <see cref="X_M_Requisition"/>/<see cref="X_M_RequisitionLine"/>;
/// <c>MRequisitionLine.setPrice()</c> is the same documented gap.</item>
/// <item><c>MMovement</c>/<c>MMovementLine</c> → <see cref="X_M_Movement"/>/<see cref="X_M_MovementLine"/>.</item>
/// <item><c>MClient.MMPOLICY_FiFo</c> → the private constant <c>MmPolicyFiFo</c> ("F", the Java value);
/// <c>MProduct.getMMPolicy()</c> is reproduced on the generated <see cref="X_M_Product_Category"/> row with the same
/// client fallback (X_M_Product does not expose <c>MMPolicy</c>). <c>MOrder</c>'s
/// <c>DELIVERYRULE_Availability</c>/<c>DELIVERYVIARULE_Delivery</c>/<c>PRIORITYRULE_Medium</c> constants are declared
/// here with the Java values.</item>
/// <item><c>Class.forName(...).newInstance()</c> → <see cref="Type.GetType(string, bool)"/> with an assembly lookup of
/// this class as fallback plus <see cref="Activator.CreateInstance(Type)"/>, as in <see cref="SvrProcess"/>.</item>
/// <item>Java's dead self-comparison of <c>replenish.getQtyToOrder()</c> in <c>CreateDO</c> is kept as a comment: the
/// C# compiler warns CS1718 on a comparison of a variable with itself (warnings are errors in this port).</item>
/// </list>
/// </para>
/// </remarks>
public class ReplenishReport : SvrProcess
{
    /// <summary>Parameter name for Warehouse.</summary>
    private const string M_WAREHOUSE_ID = "M_Warehouse_ID";

    /// <summary>Parameter name for Business Partner.</summary>
    private const string C_BPARTNER_ID = "C_BPartner_ID";

    /// <summary>Parameter name for Create.</summary>
    private const string REPLENISHMENTCREATE = "ReplenishmentCreate";

    /// <summary>Parameter name for Document Type.</summary>
    private const string C_DOCTYPE_ID = "C_DocType_ID";

    /// <summary>Replenish type "Custom" (Java's <c>X_T_Replenish.REPLENISHTYPE_Custom</c>).</summary>
    private const string ReplenishTypeCustom = "9";

    /// <summary>Material management policy "FiFo" (Java's <c>MClient.MMPOLICY_FiFo</c>).</summary>
    private const string MmPolicyFiFo = "F";

    /// <summary>Delivery rule "Availability" (Java's <c>MOrder.DELIVERYRULE_Availability</c>).</summary>
    private const string DeliveryRuleAvailability = "A";

    /// <summary>Delivery via rule "Delivery" (Java's <c>MOrder.DELIVERYVIARULE_Delivery</c>).</summary>
    private const string DeliveryViaRuleDelivery = "D";

    /// <summary>Priority rule "Medium" (Java's <c>MOrder.PRIORITYRULE_Medium</c>).</summary>
    private const string PriorityRuleMedium = "5";

    /// <summary>Return Info.</summary>
    private string m_info = "";

    /// <summary>Parameter Value for Warehouse.</summary>
    private int warehouseId;

    /// <summary>Parameter Value for Business Partner.</summary>
    private int bPartnerId;

    /// <summary>Parameter Value for Create.</summary>
    private string? replenishmentCreate;

    /// <summary>Parameter Value for Document Type.</summary>
    private int docTypeId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    /// <remarks>Inlined <c>ReplenishReportAbstract.prepare()</c>; see the type remarks.</remarks>
    protected override void Prepare()
    {
        warehouseId = GetParameterAsInt(M_WAREHOUSE_ID);
        bPartnerId = GetParameterAsInt(C_BPARTNER_ID);
        replenishmentCreate = GetParameterAsString(REPLENISHMENTCREATE);
        docTypeId = GetParameterAsInt(C_DOCTYPE_ID);
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_Warehouse_ID=" + GetWarehouseId()
                                  + ", C_BPartner_ID=" + GetBPartnerId()
                                  + " - ReplenishmentCreate=" + GetReplenishmentCreate()
                                  + ", C_DocType_ID=" + GetDocTypeId());
        if (GetReplenishmentCreate() is not null && GetDocTypeId() == 0)
        {
            throw new AdempiereException("@FillMandatory@ @C_DocType_ID@");
        }

        //
        if (!IsSelection())
        {
            var warehouse = MWarehouse.Get(GetCtx(), GetWarehouseId())!;
            if (warehouse.GetID() == 0)
            {
                throw new AdempiereException("@FillMandatory@ @M_Warehouse_ID@");
            }

            PrepareTable();
            FillTable(warehouse);
        }

        //
        if (GetReplenishmentCreate() is null)
        {
            return "OK";
        }

        //
        var documentType = MDocType.Get(GetCtx(), GetDocTypeId());
        if (documentType.DocBaseType != GetReplenishmentCreate())
        {
            throw new AdempiereException("@C_DocType_ID@=" + documentType.Name + " <> " + GetReplenishmentCreate());
        }

        //
        if (GetReplenishmentCreate() == "POO")
        {
            CreatePO();
        }
        else if (GetReplenishmentCreate() == "POR")
        {
            CreateRequisition();
        }
        else if (GetReplenishmentCreate() == "MMM")
        {
            CreateMovements();
        }
        else if (GetReplenishmentCreate() == "DOO")
        {
            CreateDO();
        }

        return m_info;
    }   //	doIt

    /// <summary>
    /// Get from Smart Browser Selection.
    /// </summary>
    /// <param name="isMandatoryBusinessPartner">Whether a business partner is mandatory.</param>
    /// <returns>The replenish records read from the selection.</returns>
    private List<X_T_Replenish> GetReplenishFromSmartBrowser(bool isMandatoryBusinessPartner)
    {
        var replenishList = new List<X_T_Replenish>();
        foreach (var key in GetSelectionKeys()!)
        {
            var qtyToOrdered = GetSelectionAsBigDecimal(key, "SBR_QtyToOrder");
            var bPartnerId = GetSelectionAsInt(key, "SBR_C_BPartner_ID");
            if (qtyToOrdered is null
                || qtyToOrdered <= 0m)
            {
                continue;
            }

            //	Validate Distribution Orders
            if (isMandatoryBusinessPartner)
            {
                if (bPartnerId <= 0)
                {
                    continue;
                }
            }

            //
            var replenish = new X_T_Replenish(GetCtx(), 0, Get_TrxName());
            replenish.Set_ValueOfColumn(X_T_Replenish.COLUMNNAME_AD_PInstance_ID, GetAD_PInstance_ID());
            replenish.Set_ValueOfColumn(X_T_Replenish.COLUMNNAME_M_Warehouse_ID, GetSelectionAsInt(key, "SBR_M_Warehouse_ID"));
            replenish.Set_ValueOfColumn(X_T_Replenish.COLUMNNAME_M_Product_ID, GetSelectionAsInt(key, "SBR_M_Product_ID"));
            replenish.Set_ValueOfColumn(X_T_Replenish.COLUMNNAME_AD_Org_ID, GetSelectionAsInt(key, "SBR_AD_Org_ID"));
            replenish.ReplenishType = GetSelectionAsString(key, "SBR_ReplenishType");
            replenish.Level_Min = GetSelectionAsBigDecimal(key, "SBR_Level_Min");
            replenish.Level_Max = GetSelectionAsBigDecimal(key, "SBR_Level_max");
            replenish.C_BPartner_ID = bPartnerId;
            replenish.Order_Min = GetSelectionAsBigDecimal(key, "SBR_Order_Min");
            replenish.Order_Pack = GetSelectionAsBigDecimal(key, "SBR_Order_Pack");
            replenish.QtyToOrder = qtyToOrdered;
            replenish.ReplenishmentCreate = GetReplenishmentCreate();
            replenish.M_WarehouseSource_ID = GetSelectionAsInt(key, "SBR_M_WarehouseSource_ID");
            replenish.C_DocType_ID = GetDocTypeId();
            replenishList.Add(replenish);
        }

        //	Default return
        return replenishList;
    }

    /// <summary>
    /// Prepare/Check Replenishment Table.
    /// </summary>
    private void PrepareTable()
    {
        //	Level_Max must be >= Level_Max
        var sql = "UPDATE M_Replenish"
                  + " SET Level_Max = Level_Min "
                  + "WHERE Level_Max < Level_Min";
        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Corrected Max_Level=" + no);
        }

        //	Minimum Order should be 1
        sql = "UPDATE M_Product_PO"
              + " SET Order_Min = 1 "
              + "WHERE Order_Min IS NULL OR Order_Min < 1";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Corrected Order Min=" + no);
        }

        //	Pack should be 1
        sql = "UPDATE M_Product_PO"
              + " SET Order_Pack = 1 "
              + "WHERE Order_Pack IS NULL OR Order_Pack < 1";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Corrected Order Pack=" + no);
        }

        //	Set Current Vendor where only one vendor
        sql = "UPDATE M_Product_PO p"
              + " SET IsCurrentVendor='Y' "
              + "WHERE IsCurrentVendor<>'Y'"
              + " AND EXISTS (SELECT pp.M_Product_ID FROM M_Product_PO pp "
              + "WHERE p.M_Product_ID=pp.M_Product_ID "
              + "GROUP BY pp.M_Product_ID "
              + "HAVING COUNT(*) = 1)";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Corrected CurrentVendor(Y)=" + no);
        }

        //	More then one current vendor
        sql = "UPDATE M_Product_PO p"
              + " SET IsCurrentVendor='N' "
              + "WHERE IsCurrentVendor = 'Y'"
              + " AND EXISTS (SELECT pp.M_Product_ID FROM M_Product_PO pp "
              + "WHERE p.M_Product_ID=pp.M_Product_ID AND pp.IsCurrentVendor='Y' "
              + "GROUP BY pp.M_Product_ID "
              + "HAVING COUNT(*) > 1)";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Corrected CurrentVendor(N)=" + no);
        }

        //	Just to be sure
        sql = "DELETE T_Replenish WHERE AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Delete Existing Temp=" + no);
        }
    }   //	prepareTable

    /// <summary>
    /// Fill Table.
    /// </summary>
    /// <param name="wh">Warehouse.</param>
    private void FillTable(MWarehouse wh)
    {
        var sql = "INSERT INTO T_Replenish "
                  + "(AD_PInstance_ID, M_Warehouse_ID, M_Product_ID, AD_Client_ID, AD_Org_ID,"
                  + " ReplenishType, Level_Min, Level_Max,"
                  + " C_BPartner_ID, Order_Min, Order_Pack, QtyToOrder, ReplenishmentCreate) "
                  + "SELECT " + GetAD_PInstance_ID()
                  + ", r.M_Warehouse_ID, r.M_Product_ID, r.AD_Client_ID, r.AD_Org_ID,"
                  + " r.ReplenishType, r.Level_Min, r.Level_Max,"
                  + " po.C_BPartner_ID, po.Order_Min, po.Order_Pack, 0, ";
        if (GetReplenishmentCreate() is null)
        {
            sql += "null";
        }
        else
        {
            sql += "'" + GetReplenishmentCreate() + "'";
        }

        sql += " FROM M_Replenish r"
               + " INNER JOIN M_Product_PO po ON (r.M_Product_ID=po.M_Product_ID) "
               + "WHERE po.IsCurrentVendor='Y'"	//	Only Current Vendor
               + " AND r.ReplenishType<>'0'"
               + " AND po.IsActive='Y' AND r.IsActive='Y'"
               + " AND r.M_Warehouse_ID=" + GetWarehouseId();
        if (GetBPartnerId() != 0)
        {
            sql += " AND po.C_BPartner_ID=" + GetBPartnerId();
        }

        var no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        log.Finest(sql);
        log.Fine("Insert (1) #" + no);

        if (GetBPartnerId() == 0)
        {
            sql = "INSERT INTO T_Replenish "
                  + "(AD_PInstance_ID, M_Warehouse_ID, M_Product_ID, AD_Client_ID, AD_Org_ID,"
                  + " ReplenishType, Level_Min, Level_Max,"
                  + " C_BPartner_ID, Order_Min, Order_Pack, QtyToOrder, ReplenishmentCreate) "
                  + "SELECT " + GetAD_PInstance_ID()
                  + ", r.M_Warehouse_ID, r.M_Product_ID, r.AD_Client_ID, r.AD_Org_ID,"
                  + " r.ReplenishType, r.Level_Min, r.Level_Max,"
                  + " 0, 1, 1, 0, ";
            if (GetReplenishmentCreate() is null)
            {
                sql += "null";
            }
            else
            {
                sql += "'" + GetReplenishmentCreate() + "'";
            }

            sql += " FROM M_Replenish r "
                   + "WHERE r.ReplenishType<>'0' AND r.IsActive='Y'"
                   + " AND r.M_Warehouse_ID=" + GetWarehouseId()
                   + " AND NOT EXISTS (SELECT * FROM T_Replenish t "
                   + "WHERE r.M_Product_ID=t.M_Product_ID"
                   + " AND AD_PInstance_ID=" + GetAD_PInstance_ID() + ")";
            no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
            log.Fine("Insert (BP) #" + no);
        }

        sql = "UPDATE T_Replenish t SET "
              + "QtyOnHand = (SELECT COALESCE(SUM(QtyOnHand),0) FROM M_Storage s, M_Locator l WHERE t.M_Product_ID=s.M_Product_ID"
              + " AND l.M_Locator_ID=s.M_Locator_ID AND l.M_Warehouse_ID=t.M_Warehouse_ID),"
              + "QtyReserved = (SELECT COALESCE(SUM(QtyReserved),0) FROM M_Storage s, M_Locator l WHERE t.M_Product_ID=s.M_Product_ID"
              + " AND l.M_Locator_ID=s.M_Locator_ID AND l.M_Warehouse_ID=t.M_Warehouse_ID),"
              + "QtyOrdered = (SELECT COALESCE(SUM(QtyOrdered),0) FROM M_Storage s, M_Locator l WHERE t.M_Product_ID=s.M_Product_ID"
              + " AND l.M_Locator_ID=s.M_Locator_ID AND l.M_Warehouse_ID=t.M_Warehouse_ID)";
        if (GetDocTypeId() != 0)
        {
            sql += ", C_DocType_ID=" + GetDocTypeId();
        }

        sql += " WHERE AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Update #" + no);
        }

        //	Delete inactive products and replenishments
        sql = "DELETE T_Replenish r "
              + "WHERE (EXISTS (SELECT * FROM M_Product p "
              + "WHERE p.M_Product_ID=r.M_Product_ID AND p.IsActive='N')"
              + " OR EXISTS (SELECT * FROM M_Replenish rr "
              + " WHERE rr.M_Product_ID=r.M_Product_ID AND rr.IsActive='N'"
              + " AND rr.M_Warehouse_ID=" + GetWarehouseId() + " ))"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Delete Inactive=" + no);
        }

        //	Ensure Data consistency
        sql = "UPDATE T_Replenish SET QtyOnHand = 0 WHERE QtyOnHand IS NULL";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        sql = "UPDATE T_Replenish SET QtyReserved = 0 WHERE QtyReserved IS NULL";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        sql = "UPDATE T_Replenish SET QtyOrdered = 0 WHERE QtyOrdered IS NULL";
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());

        //	Set Minimum / Maximum Maintain Level
        //	X_M_Replenish.REPLENISHTYPE_ReorderBelowMinimumLevel
        sql = "UPDATE T_Replenish"
              + " SET QtyToOrder = CASE WHEN QtyOnHand - QtyReserved + QtyOrdered <= Level_Min "
              + " THEN Level_Max - QtyOnHand + QtyReserved - QtyOrdered "
              + " ELSE 0 END "
              + "WHERE ReplenishType='1'"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Update Type-1=" + no);
        }

        //
        //	X_M_Replenish.REPLENISHTYPE_MaintainMaximumLevel
        sql = "UPDATE T_Replenish"
              + " SET QtyToOrder = Level_Max - QtyOnHand + QtyReserved - QtyOrdered "
              + "WHERE ReplenishType='2'"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Update Type-2=" + no);
        }

        //	Minimum Order Quantity
        sql = "UPDATE T_Replenish"
              + " SET QtyToOrder = Order_Min "
              + "WHERE QtyToOrder < Order_Min"
              + " AND QtyToOrder > 0"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set MinOrderQty=" + no);
        }

        //	Even dividable by Pack
        sql = "UPDATE T_Replenish"
              + " SET QtyToOrder = QtyToOrder - MOD(QtyToOrder, Order_Pack) + Order_Pack "
              + "WHERE MOD(QtyToOrder, Order_Pack) <> 0"
              + " AND QtyToOrder > 0"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set OrderPackQty=" + no);
        }

        //	Source from other warehouse
        if (wh.M_WarehouseSource_ID != 0)
        {
            sql = "UPDATE T_Replenish"
                  + " SET M_WarehouseSource_ID=" + wh.M_WarehouseSource_ID
                  + " WHERE AD_PInstance_ID=" + GetAD_PInstance_ID();
            no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
            if (no != 0)
            {
                log.Fine("Set Source Warehouse=" + no);
            }
        }

        //	Check Source Warehouse
        sql = "UPDATE T_Replenish"
              + " SET M_WarehouseSource_ID = NULL "
              + "WHERE M_Warehouse_ID=M_WarehouseSource_ID"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set same Source Warehouse=" + no);
        }

        //	Custom Replenishment
        var className = wh.ReplenishmentClass;
        if (!string.IsNullOrEmpty(className))
        {
            //	Get Replenishment Class
            ReplenishInterface custom;
            try
            {
                var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
                            ?? typeof(ReplenishReport).Assembly.GetType(className, false)
                            ?? throw new TypeLoadException("Class not found: " + className);
                custom = (ReplenishInterface)(Activator.CreateInstance(clazz)
                                              ?? throw new TypeLoadException("No instance for " + clazz.FullName));
            }
            catch (Exception e)
            {
                throw new AdempiereException("No custom Replenishment class "
                                             + className + " - " + e);
            }

            var replenishList = GetReplenish("ReplenishType='9'", false);
            foreach (var replenish in replenishList)
            {
                if (replenish.ReplenishType == ReplenishTypeCustom)
                {
                    decimal? qto;
                    try
                    {
                        qto = custom.GetQtyToOrder(wh, replenish);
                    }
                    catch (Exception e)
                    {
                        log.Log(LogLevel.Severe, custom.ToString() ?? "", e);
                        qto = null;
                    }

                    if (qto is null)
                    {
                        qto = 0m;
                    }

                    replenish.QtyToOrder = qto;
                    replenish.SaveEx();
                }
            }
        }

        //	Delete rows where nothing to order
        sql = "DELETE T_Replenish "
              + "WHERE QtyToOrder < 1"
              + " AND AD_PInstance_ID=" + GetAD_PInstance_ID();
        no = DB.ExecuteUpdate(sql, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Delete No QtyToOrder=" + no);
        }
    }   //	fillTable

    /// <summary>
    /// Create PO's.
    /// </summary>
    /// <remarks>
    /// Substitution: <c>MOrder</c>/<c>MOrderLine</c> → <see cref="X_C_Order"/>/<see cref="X_C_OrderLine"/>;
    /// <c>MOrder.setBPartner</c> → <c>SetBusinessPartner(X_C_Order, X_C_BPartner)</c>. Gap:
    /// <c>MOrderLine.setPrice()</c> and the <c>MOrder</c> constructor/beforeSave defaults (document numbering,
    /// organisation defaults) are not ported, so the line price is left to the model layer.
    /// </remarks>
    private void CreatePO()
    {
        var noOrders = 0;
        var info = "";
        //
        X_C_Order? order = null;
        MWarehouse? warehouse = null;
        var replenishList = GetReplenish("M_WarehouseSource_ID IS NULL", true);
        foreach (var replenish in replenishList)
        {
            if (warehouse is null || warehouse.M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                warehouse = MWarehouse.Get(GetCtx(), replenish.M_Warehouse_ID)!;
            }

            //
            if (order is null
                || order.C_BPartner_ID != replenish.C_BPartner_ID
                || order.M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                order = new X_C_Order(GetCtx(), 0, Get_TrxName());
                order.IsSOTrx = "N";
                order.C_DocTypeTarget_ID = GetDocTypeId();
                var businessPartner = new X_C_BPartner(GetCtx(), replenish.C_BPartner_ID, Get_TrxName());
                SetBusinessPartner(order, businessPartner);
                order.SalesRep_ID = GetAD_User_ID();
                order.Description = Msg.GetMsg(GetCtx(), "Replenishment");
                //	Set Org/WH
                order.AD_Org_ID = warehouse!.AD_Org_ID;
                order.M_Warehouse_ID = warehouse.M_Warehouse_ID;
                order.SaveEx();
                log.Fine(order.ToString());
                noOrders++;
                info += " - " + order.DocumentNo;
            }

            var line = new X_C_OrderLine(GetCtx(), 0, Get_TrxName());
            SetOrderLineParent(line, order!);
            line.M_Product_ID = replenish.M_Product_ID;
            line.QtyEntered = replenish.QtyToOrder;
            line.QtyOrdered = replenish.QtyToOrder;
            //	line.setPrice(); - gap: MOrderLine price-list/tax/UOM logic is not ported (see remarks).
            line.SaveEx();
        }

        m_info = "#" + noOrders + info;
        log.Info(m_info);
    }   //	createPO

    /// <summary>
    /// Create Requisition.
    /// </summary>
    /// <remarks>
    /// Substitution: <c>MRequisition</c>/<c>MRequisitionLine</c> →
    /// <see cref="X_M_Requisition"/>/<see cref="X_M_RequisitionLine"/>. Gap: <c>MRequisitionLine.setPrice()</c> (price
    /// list lookup) is not ported.
    /// </remarks>
    private void CreateRequisition()
    {
        var noReqs = 0;
        var info = "";
        //
        X_M_Requisition? requisition = null;
        MWarehouse? warehouse = null;
        var replenishList = GetReplenish("M_WarehouseSource_ID IS NULL", false);
        foreach (var replenish in replenishList)
        {
            if (warehouse is null || warehouse.M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                warehouse = MWarehouse.Get(GetCtx(), replenish.M_Warehouse_ID)!;
            }

            //
            if (requisition is null
                || requisition.M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                requisition = new X_M_Requisition(GetCtx(), 0, Get_TrxName());
                requisition.AD_User_ID = GetAD_User_ID();
                requisition.C_DocType_ID = GetDocTypeId();
                requisition.Description = Msg.GetMsg(GetCtx(), "Replenishment");
                //	Set Org/WH
                requisition.Set_ValueOfColumn(X_M_Requisition.COLUMNNAME_AD_Org_ID, warehouse!.AD_Org_ID);
                requisition.M_Warehouse_ID = warehouse.M_Warehouse_ID;
                requisition.SaveEx();
                log.Fine(requisition.ToString());
                noReqs++;
                info += " - " + requisition.DocumentNo;
            }

            //
            var line = new X_M_RequisitionLine(GetCtx(), 0, Get_TrxName());
            line.Set_ValueOfColumn(X_M_RequisitionLine.COLUMNNAME_M_Requisition_ID, requisition!.GetID());
            line.M_Product_ID = replenish.M_Product_ID;
            line.C_BPartner_ID = replenish.C_BPartner_ID;
            line.Qty = replenish.QtyToOrder;
            //	line.setPrice(); - gap: MRequisitionLine price-list logic is not ported (see remarks).
            line.SaveEx();
        }

        m_info = "#" + noReqs + info;
        log.Info(m_info);
    }   //	createRequisition

    /// <summary>
    /// Create Inventory Movements.
    /// </summary>
    /// <remarks>
    /// Substitution: <c>MMovement</c>/<c>MMovementLine</c> → <see cref="X_M_Movement"/>/<see cref="X_M_MovementLine"/>;
    /// <c>MProduct.getMMPolicy()</c> is reproduced from the generated product-category/client rows because
    /// <see cref="X_M_Product"/> does not expose <c>MMPolicy</c>.
    /// </remarks>
    private void CreateMovements()
    {
        var noMoves = 0;
        var info = "";
        //
        MClient? client = null;
        X_M_Movement? move = null;
        var M_Warehouse_ID = 0;
        var M_WarehouseSource_ID = 0;
        MWarehouse? whSource = null;
        MWarehouse? wh = null;
        var replenishList = GetReplenish("M_WarehouseSource_ID IS NOT NULL", false);
        foreach (var replenish in replenishList)
        {
            if (whSource is null || whSource.M_WarehouseSource_ID != replenish.M_WarehouseSource_ID)
            {
                whSource = MWarehouse.Get(GetCtx(), replenish.M_WarehouseSource_ID)!;
            }

            if (wh is null || wh.M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                wh = MWarehouse.Get(GetCtx(), replenish.M_Warehouse_ID)!;
            }

            if (client is null || client.AD_Client_ID != whSource.AD_Client_ID)
            {
                client = MClient.Get(GetCtx(), whSource.AD_Client_ID);
            }

            //
            if (move is null
                || M_WarehouseSource_ID != replenish.M_WarehouseSource_ID
                || M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                M_WarehouseSource_ID = replenish.M_WarehouseSource_ID;
                M_Warehouse_ID = replenish.M_Warehouse_ID;

                move = new X_M_Movement(GetCtx(), 0, Get_TrxName());
                move.C_DocType_ID = GetDocTypeId();
                move.Description = Msg.GetMsg(GetCtx(), "Replenishment")
                                   + ": " + whSource.Name + "->" + wh.Name;
                //	Set Org
                move.Set_ValueOfColumn(X_M_Movement.COLUMNNAME_AD_Org_ID, whSource.AD_Org_ID);
                move.SaveEx();
                log.Fine(move.ToString());
                noMoves++;
                info += " - " + move.DocumentNo;
            }

            //	To
            var M_LocatorTo_ID = wh.GetDefaultLocator().M_Locator_ID;
            //	From: Look-up Storage
            var product = MProduct.Get(GetCtx(), replenish.M_Product_ID)!;
            var MMPolicy = GetMMPolicy(product);
            var storages = MStorage.GetWarehouse(GetCtx(), whSource.M_Warehouse_ID, replenish.M_Product_ID,
                0, null, MmPolicyFiFo == MMPolicy, false, 0, Get_TrxName());
            //
            var target = replenish.QtyToOrder ?? 0m;
            for (var j = 0; j < storages.Length; j++)
            {
                var storage = storages[j];
                if ((storage.QtyOnHand ?? 0m) <= 0m)
                {
                    continue;
                }

                var moveQty = target;
                if ((storage.QtyOnHand ?? 0m) < moveQty)
                {
                    moveQty = storage.QtyOnHand ?? 0m;
                }

                //
                var line = new X_M_MovementLine(GetCtx(), 0, Get_TrxName());
                line.Set_ValueOfColumn(X_M_MovementLine.COLUMNNAME_M_Movement_ID, move!.GetID());
                line.M_Product_ID = replenish.M_Product_ID;
                line.MovementQty = moveQty;
                if ((replenish.QtyToOrder ?? 0m) != moveQty)
                {
                    line.Description = "Total: " + replenish.QtyToOrder;
                }

                line.M_Locator_ID = storage.M_Locator_ID;		//	from
                line.M_AttributeSetInstance_ID = storage.M_AttributeSetInstance_ID;
                line.M_LocatorTo_ID = M_LocatorTo_ID;			//	to
                line.Set_ValueOfColumn(X_M_MovementLine.COLUMNNAME_M_AttributeSetInstanceTo_ID, storage.M_AttributeSetInstance_ID);
                line.SaveEx();
                //
                target = target - moveQty;
                if (target == 0m)
                {
                    break;
                }
            }
        }

        if (replenishList.Count == 0)
        {
            m_info = "@M_WarehouseSource_ID@ @NotFound@";
            log.Warning(m_info);
        }
        else
        {
            m_info = "#" + noMoves + info;
            log.Info(m_info);
        }
    }   //	Create Inventory Movements

    /// <summary>
    /// Create Distribution Order.
    /// </summary>
    /// <remarks>
    /// Substitution: <c>X_DD_Order</c>/<c>X_DD_OrderLine</c> are generated classes and are used directly;
    /// <c>MBPartner</c> → <see cref="X_C_BPartner"/>.
    /// </remarks>
    private void CreateDO()
    {
        var noMoves = 0;
        var info = "";
        //
        MClient? client = null;
        X_DD_Order? order = null;
        var M_Warehouse_ID = 0;
        var M_WarehouseSource_ID = 0;
        MWarehouse? whSource = null;
        MWarehouse? wh = null;
        var replenishList = GetReplenish("M_WarehouseSource_ID IS NOT NULL", false);
        foreach (var replenish in replenishList)
        {
            if (whSource is null || whSource.M_WarehouseSource_ID != replenish.M_WarehouseSource_ID)
            {
                whSource = MWarehouse.Get(GetCtx(), replenish.M_WarehouseSource_ID)!;
            }

            if (wh is null || wh.M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                wh = MWarehouse.Get(GetCtx(), replenish.M_Warehouse_ID)!;
            }

            if (client is null || client.AD_Client_ID != whSource.AD_Client_ID)
            {
                client = MClient.Get(GetCtx(), whSource.AD_Client_ID);
            }

            //
            if (order is null
                || M_WarehouseSource_ID != replenish.M_WarehouseSource_ID
                || M_Warehouse_ID != replenish.M_Warehouse_ID)
            {
                M_WarehouseSource_ID = replenish.M_WarehouseSource_ID;
                M_Warehouse_ID = replenish.M_Warehouse_ID;

                order = new X_DD_Order(GetCtx(), 0, Get_TrxName());
                order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_C_DocType_ID, GetDocTypeId());
                order.Description = Msg.GetMsg(GetCtx(), "Replenishment")
                                    + ": " + whSource.Name + "->" + wh.Name;
                //	Set Org
                order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_AD_Org_ID, whSource.AD_Org_ID);
                // Set Org Trx
                var orgTrx = MOrg.Get(GetCtx(), wh.AD_Org_ID);
                order.AD_OrgTrx_ID = orgTrx.AD_Org_ID;
                var bPartnerId = orgTrx.GetLinkedC_BPartner_ID(Get_TrxName());
                if (bPartnerId == 0)
                {
                    throw new AdempiereException("@C_BPartner_ID@ @AD_Org_ID@ @FillMandatory@ ");
                }

                var bp = new X_C_BPartner(GetCtx(), bPartnerId, Get_TrxName());
                // Set BPartner Link to Org
                SetBusinessPartner(order, bp);
                order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_DateOrdered, DateTime.Now);
                order.DeliveryRule = DeliveryRuleAvailability;
                order.DeliveryViaRule = DeliveryViaRuleDelivery;
                order.PriorityRule = PriorityRuleMedium;
                order.IsInDispute = "N";
                order.IsApproved = "N";
                order.IsDropShip = "N";
                order.IsDelivered = "N";
                order.IsInTransit = "N";
                order.IsPrinted = "N";
                order.IsSelected = "N";
                order.IsSOTrx = "N";
                // Warehouse in Transit
                var whsInTransit = MWarehouse.GetForOrg(GetCtx(), whSource.AD_Org_ID);
                foreach (var whInTransit in whsInTransit)
                {
                    if (whInTransit.IsInTransit == "Y")
                    {
                        order.Set_ValueOfColumn(X_DD_Order.COLUMNNAME_M_Warehouse_ID, whInTransit.M_Warehouse_ID);
                    }
                }

                if (order.M_Warehouse_ID == 0)
                {
                    throw new AdempiereException("@M_Warehouse_ID@ @InTransit@ @FillMandatory@ ");
                }

                order.SaveEx();
                log.Fine(order.ToString());
                noMoves++;
                info += " - " + order.DocumentNo;
            }

            //	To
            var M_LocatorTo_ID = wh!.GetDefaultLocator().M_Locator_ID;
            var M_Locator_ID = whSource!.GetDefaultLocator().M_Locator_ID;
            if (M_LocatorTo_ID == 0 || M_Locator_ID == 0)
            {
                throw new AdempiereException(Msg.Translate(GetCtx(), "M_Locator_ID") + " @FillMandatory@ ");
            }

            //
            var line = GetDistributionOrderLineInstanceFromParent(order!);
            line.M_Product_ID = replenish.M_Product_ID;
            line.QtyEntered = replenish.QtyToOrder;
            line.QtyOrdered = replenish.QtyToOrder;
            //	Java compares replenish.getQtyToOrder() with itself (always false); the comparison is omitted because
            //	the C# compiler warns CS1718 on a variable compared with itself.
            line.M_Locator_ID = M_Locator_ID;		//	from
            line.M_AttributeSetInstance_ID = 0;
            line.M_LocatorTo_ID = M_LocatorTo_ID;	//	to
            line.M_AttributeSetInstanceTo_ID = 0;
            line.IsInvoiced = "N";
            line.SaveEx();
        }

        if (replenishList.Count == 0)
        {
            m_info = "No Source Warehouse";
            log.Warning(m_info);
        }
        else
        {
            m_info = "#" + noMoves + info;
            log.Info(m_info);
        }
    }   //	create Distribution Order

    /// <summary>
    /// Set Business Partner Reference.
    /// </summary>
    /// <param name="referenceToSet">Distribution order to set.</param>
    /// <param name="bp">Business partner.</param>
    /// <remarks>
    /// The Java payment-term and price-list assignments into the local <c>ii</c> are dead stores (never read again) and
    /// are omitted.
    /// </remarks>
    private void SetBusinessPartner(X_DD_Order referenceToSet, X_C_BPartner? bp)
    {
        if (bp is null)
        {
            return;
        }

        referenceToSet.C_BPartner_ID = bp.C_BPartner_ID;
        //	Default Delivery/Via Rule
        var ss = bp.DeliveryRule;
        if (ss is not null)
        {
            referenceToSet.DeliveryRule = ss;
        }

        ss = bp.DeliveryViaRule;
        if (ss is not null)
        {
            referenceToSet.DeliveryViaRule = ss;
        }

        if (referenceToSet.SalesRep_ID == 0)
        {
            var ii = Env.GetAD_User_ID(referenceToSet.GetCtx());
            if (ii != 0)
            {
                referenceToSet.SalesRep_ID = ii;
            }
        }

        var partnerLocations = GetPartnerLocations(bp);
        // search the Ship To Location - the last ship-to, else the first location
        X_C_BPartner_Location? partnerLocation = null;
        foreach (var pl in partnerLocations)
        {
            if (pl.IsShipTo == "Y")
            {
                partnerLocation = pl;
            }
        }

        if (partnerLocation is null)
        {
            if (partnerLocations.Count == 0)
            {
                throw new AdempiereException("@IsShipTo@ @NotFound@");
            }

            partnerLocation = partnerLocations[0];
        }

        referenceToSet.C_BPartner_Location_ID = partnerLocation.C_BPartner_Location_ID;
        //
        var contacts = GetPartnerContacts(bp);
        if (contacts.Count > 0)
        {
            referenceToSet.AD_User_ID = contacts[0].AD_User_ID;
        }
    }

    /// <summary>
    /// Set Business Partner Defaults &amp; Details.
    /// </summary>
    /// <param name="order">Order to set.</param>
    /// <param name="bp">Business partner.</param>
    /// <remarks>
    /// Port of <c>MOrder.setBPartner(MBPartner)</c> against the generated <see cref="X_C_Order"/> (MOrder is not on
    /// disk). Java's <c>BPartnerNoShipToAddressException</c>/<c>BPartnerNoBillToAddressException</c> take an
    /// <c>I_C_BPartner</c>, which the generated class does not implement, so the equivalent message codes are thrown as
    /// <see cref="AdempiereException"/>.
    /// </remarks>
    private void SetBusinessPartner(X_C_Order order, X_C_BPartner? bp)
    {
        if (bp is null)
        {
            return;
        }

        order.C_BPartner_ID = bp.C_BPartner_ID;
        //	Defaults Payment Term
        var ii = 0;
        if (order.IsSOTrx == "Y")
        {
            ii = bp.C_PaymentTerm_ID;
        }
        else
        {
            ii = bp.PO_PaymentTerm_ID;
        }

        if (ii != 0)
        {
            order.C_PaymentTerm_ID = ii;
        }

        //	Default Price List
        if (order.IsSOTrx == "Y")
        {
            ii = bp.M_PriceList_ID;
        }
        else
        {
            ii = bp.PO_PriceList_ID;
        }

        if (ii != 0)
        {
            order.M_PriceList_ID = ii;
        }

        //	Default Delivery/Via Rule
        var ss = bp.DeliveryRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.DeliveryRule = ss;
        }

        ss = bp.DeliveryViaRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.DeliveryViaRule = ss;
        }

        //	Default Invoice/Payment Rule
        ss = bp.InvoiceRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.InvoiceRule = ss;
        }

        ss = bp.PaymentRule;
        if (!string.IsNullOrWhiteSpace(ss))
        {
            order.PaymentRule = ss;
        }

        //	Sales Rep
        ii = bp.SalesRep_ID;
        if (ii != 0)
        {
            order.SalesRep_ID = ii;
        }

        //	Discount
        order.IsDiscountPrinted = bp.IsDiscountPrinted;
        //	Set Locations
        var locs = GetPartnerLocations(bp);
        foreach (var loc in locs)
        {
            if (loc.IsShipTo == "Y")
            {
                order.C_BPartner_Location_ID = loc.C_BPartner_Location_ID;
            }

            if (loc.IsBillTo == "Y")
            {
                order.Bill_Location_ID = loc.C_BPartner_Location_ID;
            }
        }

        //	set to first
        if (order.C_BPartner_Location_ID == 0 && locs.Count > 0)
        {
            order.C_BPartner_Location_ID = locs[0].C_BPartner_Location_ID;
        }

        if (order.Bill_Location_ID == 0 && locs.Count > 0)
        {
            order.Bill_Location_ID = locs[0].C_BPartner_Location_ID;
        }

        if (order.C_BPartner_Location_ID == 0)
        {
            throw new AdempiereException("@BPartnerNoShipToAddress@");
        }

        if (order.Bill_Location_ID == 0)
        {
            throw new AdempiereException("@BPartnerNoBillToAddress@");
        }

        //	Set Contact
        var contacts = GetPartnerContacts(bp);
        if (contacts.Count == 1)
        {
            order.AD_User_ID = contacts[0].AD_User_ID;
        }
    }

    /// <summary>
    /// Get Instance of Distribution Order Line from Distribution Order.
    /// </summary>
    /// <param name="distributionOrder">Parent distribution order.</param>
    /// <returns>The new line.</returns>
    private static X_DD_OrderLine GetDistributionOrderLineInstanceFromParent(X_DD_Order distributionOrder)
    {
        var distributionOrderLine = new X_DD_OrderLine(distributionOrder.GetCtx(), 0, distributionOrder.Get_TrxName());
        distributionOrderLine.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_DD_Order_ID, distributionOrder.GetID());
        distributionOrderLine.Set_ValueOfColumn(X_DD_OrderLine.COLUMNNAME_AD_Org_ID, distributionOrder.AD_Org_ID);
        distributionOrderLine.DateOrdered = distributionOrder.DateOrdered;
        distributionOrderLine.DatePromised = distributionOrder.DatePromised;
        return distributionOrderLine;
    }

    /// <summary>
    /// Get Replenish Records.
    /// </summary>
    /// <param name="where">Additional where clause, or <see langword="null"/>.</param>
    /// <param name="isMandatoryBusinessPartner">Whether a business partner is mandatory.</param>
    /// <returns>The replenish records.</returns>
    private List<X_T_Replenish> GetReplenish(string? where, bool isMandatoryBusinessPartner)
    {
        if (IsSelection())
        {
            return GetReplenishFromSmartBrowser(isMandatoryBusinessPartner);
        }

        //	For Standard Process
        var localWhere = new StringBuilder("AD_PInstance_ID=?");
        if (!isMandatoryBusinessPartner)
        {
            localWhere.Append(" AND ").Append(" C_BPartner_ID > 0");
        }

        if (!global::Compiere.Util.Util.IsEmpty(where))
        {
            localWhere.Append(" AND ").Append(where);
        }

        //
        return new Query(GetCtx(), X_T_Replenish.Table_Name, localWhere.ToString(), Get_TrxName())
            .SetParameters(GetAD_PInstance_ID())
            .SetOrderBy("M_Warehouse_ID, M_WarehouseSource_ID, C_BPartner_ID")
            .List<X_T_Replenish>();
    }   //	getReplenish

    /// <summary>
    /// Returns the locations of a business partner (Java's <c>MBPartner.getLocations(boolean)</c>).
    /// </summary>
    /// <param name="bp">Business partner.</param>
    /// <returns>The locations.</returns>
    private List<X_C_BPartner_Location> GetPartnerLocations(X_C_BPartner bp)
        => new Query(GetCtx(), X_C_BPartner_Location.Table_Name,
                X_C_BPartner_Location.COLUMNNAME_C_BPartner_ID + "=?", Get_TrxName())
            .SetParameters(bp.C_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_C_BPartner_Location.COLUMNNAME_C_BPartner_Location_ID)
            .List<X_C_BPartner_Location>();

    /// <summary>
    /// Returns the contacts of a business partner (Java's <c>MBPartner.getContacts(boolean)</c>).
    /// </summary>
    /// <param name="bp">Business partner.</param>
    /// <returns>The contacts.</returns>
    private List<X_AD_User> GetPartnerContacts(X_C_BPartner bp)
        => new Query(GetCtx(), X_AD_User.Table_Name,
                X_AD_User.COLUMNNAME_C_BPartner_ID + "=?", Get_TrxName())
            .SetParameters(bp.C_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_User.COLUMNNAME_AD_User_ID)
            .List<X_AD_User>();

    /// <summary>
    /// Returns the material management policy of a product (port of <c>MProduct.getMMPolicy()</c>).
    /// </summary>
    /// <param name="product">Product.</param>
    /// <returns>The policy, or <see langword="null"/> when neither the category nor the client defines one.</returns>
    private string? GetMMPolicy(MProduct product)
    {
        var pc = new Query(GetCtx(), X_M_Product_Category.Table_Name,
                X_M_Product_Category.COLUMNNAME_M_Product_Category_ID + "=?", Get_TrxName())
            .SetParameters(product.M_Product_Category_ID)
            .First<X_M_Product_Category>();
        var mmPolicy = pc?.MMPolicy;
        if (string.IsNullOrEmpty(mmPolicy))
        {
            mmPolicy = MClient.Get(GetCtx()).MMPolicy;
        }

        return mmPolicy;
    }

    /// <summary>
    /// Sets the parent references of a new order line (Java's <c>MOrderLine(MOrder)</c> constructor).
    /// </summary>
    /// <param name="line">New order line.</param>
    /// <param name="order">Parent order.</param>
    private static void SetOrderLineParent(X_C_OrderLine line, X_C_Order order)
    {
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_Order_ID, order.GetID());
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_AD_Org_ID, order.AD_Org_ID);
        line.DateOrdered = order.DateOrdered;
        line.DatePromised = order.DatePromised;
    }

    /// <summary>Parameter Value for Warehouse.</summary>
    /// <returns>The warehouse parameter.</returns>
    private int GetWarehouseId() => warehouseId;

    /// <summary>Parameter Value for Business Partner.</summary>
    /// <returns>The business-partner parameter.</returns>
    private int GetBPartnerId() => bPartnerId;

    /// <summary>Parameter Value for Create.</summary>
    /// <returns>The replenishment-create parameter, or <see langword="null"/>.</returns>
    private string? GetReplenishmentCreate() => replenishmentCreate;

    /// <summary>Parameter Value for Document Type.</summary>
    /// <returns>The document-type parameter.</returns>
    private int GetDocTypeId() => docTypeId;
}   //	ReplenishReport
