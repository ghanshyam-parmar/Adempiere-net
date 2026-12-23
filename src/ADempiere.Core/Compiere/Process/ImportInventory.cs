using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Physical Inventory from I_Inventory.
/// Port of <c>org.compiere.process.ImportInventory</c> (344 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>PreparedStatement</c> → <see cref="SqlStatement"/>; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>BigDecimal(int)</c> → the implicit <see cref="int"/> to <see cref="decimal"/>? conversion;
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.</para>
/// <para><c>commitEx()</c> → <see cref="SvrProcess.CommitEx"/>; <c>DB.executeUpdate</c> →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>; <c>DB.TO_DATE(ts)</c> (single
/// argument) → <see cref="DB.To_Date(DateTime)"/>; <c>TimeUtil.getDay</c> → <see cref="TimeUtil.GetDay(DateTime?)"/>;
/// <c>Msg.parseTranslation</c> → <see cref="Msg.ParseTranslation"/>; <c>log.fine/info/warning</c> →
/// <see cref="CLogger.Fine"/>/<see cref="CLogger.Info"/>/<see cref="CLogger.Warning"/>. The <c>ResultSet</c> loop
/// materializes each row with the generated <see cref="X_I_Inventory"/> reader constructor (Java's
/// <c>new X_I_Inventory(ctx, rs, trxName)</c>) and Java's explicit <c>close</c> calls become the <c>using</c>
/// declarations. The <c>SQLException</c>/<c>Throwable</c> catch is a plain <see cref="Exception"/> catch.</para>
/// <para>The Java class extends the generated <c>ImportInventoryAbstract</c>. That abstract class is not on disk as a
/// separate type: its parameter constants, fields, getters/setters and <c>prepare()</c> body are folded into this class,
/// and <see cref="Prepare"/> reads the same parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/> - the same convention as the sibling port
/// <c>Adempiere.Process.InvoiceGenerateFromShipment</c>. The generated setters the Java class never calls and the
/// <c>getProcessId</c>/<c>getProcessValue</c>/<c>getProcessName</c> helpers are omitted for the same reason.</para>
/// <para>Substitutions for model members that are not on disk:</para>
/// <list type="bullet">
/// <item><c>MAttributeSetInstance.setLot(String, int)</c> is not ported: the Java override resolves/creates the
/// <c>M_Lot</c> row and sets <c>M_Lot_ID</c> before writing <c>Lot</c>. Only the generated <c>Lot</c> column is assigned
/// here, so an import line whose lot does not exist yet gets the text but no <c>M_Lot_ID</c> link. The
/// <c>setSerNo(String)</c> and <c>setGuaranteeDate(Timestamp)</c> calls write exactly the columns of the generated
/// <see cref="X_M_AttributeSetInstance"/> and are therefore the property assignments. <c>setDescription()</c> is the
/// ported method of the same name.</item>
/// <item><c>MInventory.setIsStocktake(true)</c> / <c>setProcessed(true)</c> / <c>setI_IsImported(true)</c> write the
/// generated <c>Y</c>/<c>N</c> flags; the port compares and stores them as the <c>"Y"</c>/<c>"N"</c> strings used
/// everywhere in the port, so the flag assignments are property assignments of those literals.</item>
/// <item><c>MInventory.setClientOrg</c> is the ported <see cref="PO.SetClientOrg(int, int)"/>;
/// <c>inventory.setDescription</c>/<c>setM_Warehouse_ID</c>/<c>setMovementDate</c> are the generated settable
/// properties of <see cref="X_M_Inventory"/>, and <c>MInventoryLine.setCurrentCostPrice</c>/
/// <c>setCurrentCostPriceLL</c> are the generated settable properties of <see cref="X_M_InventoryLine"/>.</item>
/// <item><c>MProduct.get</c> and <c>MProduct.getAttributeSet</c> return <see langword="null"/> in the port, where Java
/// dereferences them (there is no product or attribute-set row for an already validated import line); the <c>!</c>
/// keeps the NullPointerException at the same place.</item>
/// </list>
/// </remarks>
public class ImportInventory : SvrProcess
{
    /// <summary>Parameter name for Client.</summary>
    private const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter name for Locator.</summary>
    private const string M_LOCATOR_ID = "M_Locator_ID";

    /// <summary>Parameter name for Movement Date.</summary>
    private const string MOVEMENTDATE = "MovementDate";

    /// <summary>Parameter name for Delete old imported records.</summary>
    private const string DELETEOLDIMPORTED = "DeleteOldImported";

    /// <summary>Parameter name for Update Costing.</summary>
    private const string ISUPDATECOSTING = "IsUpdateCosting";

    /// <summary>Parameter name for Accounting Schema.</summary>
    private const string C_ACCTSCHEMA_ID = "C_AcctSchema_ID";

    /// <summary>Parameter name for Cost Type.</summary>
    private const string M_COSTTYPE_ID = "M_CostType_ID";

    /// <summary>Parameter name for Cost Element.</summary>
    private const string M_COSTELEMENT_ID = "M_CostElement_ID";

    /// <summary>Parameter name for Trx Organization.</summary>
    private const string AD_ORGTRX_ID = "AD_OrgTrx_ID";

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Locator.</summary>
    private int locatorId;

    /// <summary>Parameter Value for Movement Date.</summary>
    private DateTime? movementDate;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    private bool isDeleteOldImported;

    /// <summary>Parameter Value for Update Costing.</summary>
    private bool isUpdateCosting;

    /// <summary>Parameter Value for Accounting Schema.</summary>
    private int acctSchemaId;

    /// <summary>Parameter Value for Cost Type.</summary>
    private int costTypeId;

    /// <summary>Parameter Value for Cost Element.</summary>
    private int costElementId;

    /// <summary>Parameter Value for Trx Organization.</summary>
    private int orgTrxId;

    /// <summary>Getter Parameter Value for Client.</summary>
    /// <returns>Client.</returns>
    private int GetClientId() => clientId;

    /// <summary>Getter Parameter Value for Organization.</summary>
    /// <returns>Organization.</returns>
    private int GetOrgId() => orgId;

    /// <summary>Getter Parameter Value for Locator.</summary>
    /// <returns>Locator.</returns>
    private int GetLocatorId() => locatorId;

    /// <summary>Getter Parameter Value for Movement Date.</summary>
    /// <returns>Movement date.</returns>
    private DateTime? GetMovementDate() => movementDate;

    /// <summary>Getter Parameter Value for Delete old imported records.</summary>
    /// <returns>Delete old imported records.</returns>
    private bool IsDeleteOldImported() => isDeleteOldImported;

    /// <summary>Getter Parameter Value for Update Costing.</summary>
    /// <returns>Update costing.</returns>
    private bool IsUpdateCosting() => isUpdateCosting;

    /// <summary>Getter Parameter Value for Accounting Schema.</summary>
    /// <returns>Accounting schema.</returns>
    private int GetAcctSchemaId() => acctSchemaId;

    /// <summary>Getter Parameter Value for Cost Type.</summary>
    /// <returns>Cost type.</returns>
    private int GetCostTypeId() => costTypeId;

    /// <summary>Getter Parameter Value for Cost Element.</summary>
    /// <returns>Cost element.</returns>
    private int GetCostElementId() => costElementId;

    /// <summary>Getter Parameter Value for Trx Organization.</summary>
    /// <returns>Trx organization.</returns>
    private int GetOrgTrxId() => orgTrxId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        //  super.prepare(): the generated ImportInventoryAbstract reads the same parameters.
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        locatorId = GetParameterAsInt(M_LOCATOR_ID);
        movementDate = GetParameterAsTimestamp(MOVEMENTDATE);
        isDeleteOldImported = GetParameterAsBoolean(DELETEOLDIMPORTED);
        isUpdateCosting = GetParameterAsBoolean(ISUPDATECOSTING);
        acctSchemaId = GetParameterAsInt(C_ACCTSCHEMA_ID);
        costTypeId = GetParameterAsInt(M_COSTTYPE_ID);
        costElementId = GetParameterAsInt(M_COSTELEMENT_ID);
        orgTrxId = GetParameterAsInt(AD_ORGTRX_ID);
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("M_Locator_ID=" + GetLocatorId() + ",MovementDate=" + GetMovementDate());

        if (IsUpdateCosting())
        {
            if (GetAcctSchemaId() <= 0)
            {
                throw new ArgumentException("Accounting Schema required!");
            }

            if (GetCostTypeId() <= 0)
            {
                throw new ArgumentException("Cost Type required!");
            }

            if (GetCostElementId() <= 0)
            {
                throw new ArgumentException("Cost Element required!");
            }

            if (GetOrgTrxId() < 0)
            {
                throw new ArgumentException("AD_OrgTrx required!");
            }
        }

        StringBuilder sql;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + GetClientId();

        //	****	Prepare	****

        //	Delete Old Imported
        if (IsDeleteOldImported())
        {
            sql = new StringBuilder("DELETE I_Inventory "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
            log.Fine("Delete Old Imported=" + no);
        }

        //	Set Client, Org, Location, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(GetClientId()).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID,").Append(GetOrgId()).Append("),");
        if (GetMovementDate() is { } movementDateValue)
        {
            sql.Append(" MovementDate = COALESCE (MovementDate,").Append(DB.To_Date(movementDateValue)).Append("),");
        }

        sql.Append(" IsActive = COALESCE (IsActive, 'Y'),"
                   + " Created = COALESCE (Created, SysDate),"
                   + " CreatedBy = COALESCE (CreatedBy, 0),"
                   + " Updated = COALESCE (Updated, SysDate),"
                   + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                   + " I_ErrorMsg = ' ',"
                   + " M_Warehouse_ID = NULL,"	//	reset
                   + " I_IsImported = 'N' "
                   + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Info("Reset=" + no);

        sql = new StringBuilder("UPDATE I_Inventory o "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                                + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0"
                                + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Org=" + no);
        }

        //	Location
        sql = new StringBuilder("UPDATE I_Inventory i "
                                + "SET M_Locator_ID=(SELECT MAX(M_Locator_ID) FROM M_Locator l"
                                + " WHERE i.LocatorValue=l.Value AND i.AD_Client_ID=l.AD_Client_ID) "
                                + "WHERE M_Locator_ID IS NULL AND LocatorValue IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Locator from Value =" + no);
        sql = new StringBuilder("UPDATE I_Inventory i "
                                + "SET M_Locator_ID=(SELECT MAX(M_Locator_ID) FROM M_Locator l"
                                + " WHERE i.X=l.X AND i.Y=l.Y AND i.Z=l.Z AND i.AD_Client_ID=l.AD_Client_ID) "
                                + "WHERE M_Locator_ID IS NULL AND X IS NOT NULL AND Y IS NOT NULL AND Z IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Locator from X,Y,Z =" + no);
        if (GetLocatorId() != 0)
        {
            sql = new StringBuilder("UPDATE I_Inventory "
                                    + "SET M_Locator_ID = ").Append(GetLocatorId()).Append(
                " WHERE M_Locator_ID IS NULL"
                + " AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
            log.Fine("Set Locator from Parameter=" + no);
        }

        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Location, ' "
                                + "WHERE M_Locator_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Location=" + no);
        }

        //	Set M_Warehouse_ID
        sql = new StringBuilder("UPDATE I_Inventory i "
                                + "SET M_Warehouse_ID=(SELECT M_Warehouse_ID FROM M_Locator l WHERE i.M_Locator_ID=l.M_Locator_ID) "
                                + "WHERE M_Locator_ID IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Warehouse from Locator =" + no);
        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Warehouse, ' "
                                + "WHERE M_Warehouse_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Warehouse=" + no);
        }

        //	Product
        sql = new StringBuilder("UPDATE I_Inventory i "
                                + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                + " WHERE i.Value=p.Value AND i.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_Product_ID IS NULL AND Value IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Product from Value=" + no);
        sql = new StringBuilder("UPDATE I_Inventory i "
                                + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                + " WHERE i.UPC=p.UPC AND i.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_Product_ID IS NULL AND UPC IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Product from UPC=" + no);
        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Product, ' "
                                + "WHERE M_Product_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Product=" + no);
        }

        //	Attribute Set Instance
        sql = new StringBuilder("UPDATE I_Inventory i "
                                + "SET M_AttributeSetInstance_ID=(SELECT MAX(M_AttributeSetInstance_ID) "
                                + "FROM M_AttributeSetInstance ai "
                                + "WHERE (TRIM(ai.Description)=TRIM(i.AttributeSetInstanceValue) OR TRIM(ai.Lot) LIKE TRIM(i.AttributeSetInstanceValue) OR TRIM(ai.SerNo) LIKE TRIM(i.SerNo))"
                                + "AND ai.IsActive = 'Y' "
                                + "AND ai.AD_Client_ID IN(0, i.AD_Client_ID) "
                                + "AND EXISTS(SELECT 1 FROM M_Product p WHERE p.M_Product_ID = i.M_Product_ID AND (p.M_AttributeSet_ID = ai.M_AttributeSet_ID OR (p.M_AttributeSet_ID IS NULL AND ai.M_AttributeSet_ID = 0)))) "
                                + "WHERE AttributeSetInstanceValue IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        log.Fine("Set Attribute Set =" + no);
        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'" +
                                Msg.ParseTranslation(GetCtx(), "@Error@ @M_AttributeSetInstance_ID@ @NotFound@") +
                                "' "
                                + "WHERE AttributeSetInstanceValue IS NOT NULL AND M_AttributeSetInstance_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Attribute set instance=" + no);
        }

        //	No QtyCount
        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Qty Count, ' "
                                + "WHERE QtyCount IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No QtyCount=" + no);
        }

        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=" +
                                Msg.ParseTranslation(GetCtx(),
                                    "@SQLErrorNotUnique@ (@M_Inventory_ID@, @M_Locator_ID@, @M_Product_ID@) @Qty@ = ")
                                + " ' || (SELECT COUNT(i.I_Inventory_ID) "
                                + "FROM I_Inventory i "
                                + "INNER JOIN M_Product p ON (i.M_Product_ID = p.M_Product_ID) "
                                + "LEFT JOIN M_AttributeSet a ON (a.M_AttributeSet_ID = p.M_AttributeSet_ID) "
                                + "WHERE i.M_Product_ID = I_Inventory.M_Product_ID "
                                + "AND i.M_Locator_ID = I_Inventory.M_Locator_ID "
                                + "AND i.I_IsImported<>'Y' "
                                + "AND ((COALESCE(a.IsInstanceAttribute, 'N') = 'Y' "
                                + "AND (COALESCE(i.M_AttributeSetInstance_ID,0) = COALESCE(I_Inventory.M_AttributeSetInstance_ID,0)) "
                                + "AND (COALESCE(i.Lot, '') = COALESCE(I_Inventory.Lot, '')) "
                                + "AND (COALESCE(i.SerNo, '') = COALESCE(I_Inventory.SerNo, ''))"
                                + ")OR COALESCE(a.IsInstanceAttribute, 'N') = 'N')"
                                + "GROUP BY i.M_Locator_ID, i.M_Product_ID) "
                                + "WHERE EXISTS(SELECT 1 "
                                + "FROM I_Inventory i "
                                + "INNER JOIN M_Product p ON (i.M_Product_ID = p.M_Product_ID) "
                                + "LEFT JOIN M_AttributeSet a ON (a.M_AttributeSet_ID = p.M_AttributeSet_ID) "
                                + "WHERE i.M_Product_ID = I_Inventory.M_Product_ID AND i.M_Locator_ID = I_Inventory.M_Locator_ID AND i.I_IsImported<>'Y' "
                                + "AND ((COALESCE(a.IsInstanceAttribute, 'N') = 'Y' "
                                + "AND (COALESCE(i.M_AttributeSetInstance_ID,0) = COALESCE(I_Inventory.M_AttributeSetInstance_ID,0)) "
                                + "AND (COALESCE(i.Lot, '') = COALESCE(I_Inventory.Lot, '')) "
                                + "AND (COALESCE(i.SerNo, '') = COALESCE(I_Inventory.SerNo, ''))"
                                + ")OR COALESCE(a.IsInstanceAttribute, 'N') = 'N')"
                                + "HAVING(COUNT(i.I_Inventory_ID) > 1)) "
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Duplicated lines=" + no);
        }

        CommitEx();

        /*********************************************************************/

        MInventory? inventory = null;

        var noInsert = 0;
        var noInsertLine = 0;
        //	Go through Inventory Records
        sql = new StringBuilder("SELECT * FROM I_Inventory "
                                + "WHERE I_IsImported='N'").Append(clientCheck)
            .Append(" ORDER BY M_Warehouse_ID, TRUNC(MovementDate), I_Inventory_ID");
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql.ToString(), Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            //
            var warehouseId = -1;
            DateTime? lastMovementDate = null;
            while (resultSet.Read())
            {
                var importInventory = new X_I_Inventory(GetCtx(), resultSet, Get_TrxName());
                var lineMovementDate = TimeUtil.GetDay(importInventory.MovementDate);

                if (inventory is null
                    || importInventory.M_Warehouse_ID != warehouseId
                    || lineMovementDate != lastMovementDate)
                {
                    inventory = new MInventory(GetCtx(), 0, Get_TrxName());
                    inventory.SetClientOrg(importInventory.AD_Client_ID, importInventory.AD_Org_ID);
                    inventory.Description = "I " + importInventory.M_Warehouse_ID + " " + lineMovementDate;
                    inventory.M_Warehouse_ID = importInventory.M_Warehouse_ID;
                    inventory.MovementDate = lineMovementDate;
                    inventory.IsStocktake = "Y";
                    //
                    inventory.SaveEx();
                    warehouseId = importInventory.M_Warehouse_ID;
                    lastMovementDate = lineMovementDate;
                    noInsert++;
                }

                //	Line
                var attributeSetInstanceId = 0;
                if (importInventory.M_AttributeSetInstance_ID != 0)
                {
                    attributeSetInstanceId = importInventory.M_AttributeSetInstance_ID;
                }
                else if (importInventory.Lot is not null || importInventory.SerNo is not null)
                {
                    //  Java dereferences the product and its attribute set (see the type remarks).
                    var product = MProduct.Get(GetCtx(), importInventory.M_Product_ID)!;
                    if (product.IsInstanceAttribute())
                    {
                        var attributeSet = product.GetAttributeSet()!;
                        var attributeSetInstance = new MAttributeSetInstance(GetCtx(), 0,
                            attributeSet.M_AttributeSet_ID, Get_TrxName());
                        if (attributeSet.IsLot == "Y" && importInventory.Lot is not null)
                        {
                            //  Java: setLot(Lot, M_Product_ID) also resolves/creates the M_Lot row (see remarks).
                            attributeSetInstance.Lot = importInventory.Lot;
                        }

                        if (attributeSet.IsSerNo == "Y" && importInventory.SerNo is not null)
                        {
                            attributeSetInstance.SerNo = importInventory.SerNo;
                        }

                        if (attributeSet.IsGuaranteeDate == "Y")
                        {
                            attributeSetInstance.GuaranteeDate = importInventory.GuaranteeDate;
                        }

                        attributeSetInstance.SetDescription();
                        attributeSetInstance.SaveEx();
                        attributeSetInstanceId = attributeSetInstance.M_AttributeSetInstance_ID;
                    }
                }

                //
                //  Java uses the (always assigned) inventory field without a null check; the ! keeps that.
                var inventoryLine = new MInventoryLine(inventory!,
                    importInventory.M_Locator_ID, importInventory.M_Product_ID, attributeSetInstanceId,
                    importInventory.QtyBook, importInventory.QtyCount);
                inventoryLine.SaveEx();

                importInventory.I_IsImported = "Y";
                importInventory.M_Inventory_ID = inventoryLine.M_Inventory_ID;
                importInventory.M_InventoryLine_ID = inventoryLine.M_InventoryLine_ID;
                importInventory.Processed = "Y";
                importInventory.SaveEx();

                noInsertLine++;
                //@Trifon update Product cost record if Update costing is enabled
                if (IsUpdateCosting())
                {
                    inventoryLine.CurrentCostPrice = importInventory.CurrentCostPrice;
                    inventoryLine.CurrentCostPriceLL = importInventory.CurrentCostPriceLL;
                    inventoryLine.SaveEx();
                }
            }
        }
        catch (Exception e)
        {
            AddLog(e.Message);
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_Inventory "
                                + "SET I_IsImported='N', Updated=SysDate "
                                + "WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        //
        AddLog(0, null, noInsert, "@M_Inventory_ID@: @Inserted@");
        AddLog(0, null, noInsertLine, "@M_InventoryLine_ID@: @Inserted@");
        return "";
    }	//	doIt
}	//	ImportInventory
