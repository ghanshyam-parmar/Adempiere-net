using Adempiere.Core.Domains.Models;
using Adempiere.Engine;
using Compiere.Model.Documents;

namespace Compiere.Model;

/// <summary>
/// Material transaction: one row per inventory movement, with the document line that caused it.
/// Port of <c>org.compiere.model.MTransaction</c>.
/// </summary>
/// <remarks>
/// Documented substitutions:
/// <list type="bullet">
/// <item><c>MInventoryLine</c>/<c>MMovementLine</c>/<c>MProductionLine</c>/<c>MProjectIssue</c>/
/// <c>MPPCostCollector</c> are not ported, so <see cref="GetDocumentLine"/> loads the row generically and wraps it in
/// <see cref="GenericDocumentLine"/>; the shipped line (<see cref="MInOutLine"/>) is returned natively.</item>
/// <item><c>getM_InOut()/getM_Inventory()/...</c> navigation getters are absent on the generated bases, so
/// <see cref="GetDateAcct"/> reads the header date through the ported document models or generically.</item>
/// <item><c>Query.firstOnly()</c> → <c>First&lt;T&gt;()</c> (no uniqueness enforcement), as elsewhere in the port.</item>
/// <item>Generated movement columns are getter-only in this dictionary snapshot, so they are written with
/// <c>Set_ValueNoCheck</c> on this instance (exactly what Java's generated setters do internally).</item>
/// </list>
/// </remarks>
public class MTransaction : X_M_Transaction
{
    /// <summary>Movement type: customer shipment.</summary>
    public const string MOVEMENTTYPE_CustomerShipment = "C-";

    /// <summary>Movement type: customer return.</summary>
    public const string MOVEMENTTYPE_CustomerReturn = "C+";

    /// <summary>Movement type: inventory in.</summary>
    public const string MOVEMENTTYPE_InventoryIn = "I+";

    /// <summary>Movement type: inventory out.</summary>
    public const string MOVEMENTTYPE_InventoryOut = "I-";

    /// <summary>Movement type: movement from another warehouse.</summary>
    public const string MOVEMENTTYPE_MovementFrom = "M-";

    /// <summary>Movement type: movement to another warehouse.</summary>
    public const string MOVEMENTTYPE_MovementTo = "M+";

    /// <summary>Movement type: production plus.</summary>
    public const string MOVEMENTTYPE_ProductionPlus = "P+";

    /// <summary>Movement type: production minus.</summary>
    public const string MOVEMENTTYPE_ProductionMinus = "P-";

    /// <summary>Movement type: vendor receipt.</summary>
    public const string MOVEMENTTYPE_VendorReceipts = "V+";

    /// <summary>Movement type: vendor returns.</summary>
    public const string MOVEMENTTYPE_VendorReturns = "V-";

    /// <summary>Default constructor.</summary>
    public MTransaction(IDictionary<string, object?> ctx, int mTransactionId, string? trxName = null)
        : base(ctx, mTransactionId, trxName)
    {
        if (mTransactionId == 0)
        {
            // setM_Transaction_ID(0); // PK
            // setM_Locator_ID(0);
            // setM_Product_ID(0);
            Set_ValueNoCheck("MovementDate", DateTime.Now);
            Set_ValueNoCheck("MovementQty", 0m);
            // setMovementType(MOVEMENTTYPE_CustomerShipment);
        }
    }

    /// <summary>Creates a transaction from the current reader row.</summary>
    public MTransaction(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a transaction for a movement.</summary>
    public MTransaction(IDictionary<string, object?> ctx, int adOrgId, string? movementType, int mLocatorId,
        int mProductId, int mAttributeSetInstanceId, decimal? movementQty, DateTime? movementDate,
        string? trxName = null)
        : base(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_Org_ID", adOrgId);
        Set_ValueNoCheck("MovementType", movementType);
        if (mLocatorId == 0)
        {
            throw new ArgumentException("No Locator");
        }

        Set_ValueNoCheck("M_Locator_ID", mLocatorId);
        if (mProductId == 0)
        {
            throw new ArgumentException("No Product");
        }

        Set_ValueNoCheck("M_Product_ID", mProductId);
        Set_ValueNoCheck("M_AttributeSetInstance_ID", mAttributeSetInstanceId);
        //
        if (movementQty is not null) // can be 0
        {
            Set_ValueNoCheck("MovementQty", movementQty);
        }

        Set_ValueNoCheck("MovementDate", movementDate ?? DateTime.Now);
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord)
        {
            var docLine = GetDocumentLine();
            CostEngineFactory.GetCostEngine(GetAD_Client_ID()).CreateCostDetail(this, docLine);
        }

        return true;
    }

    /// <summary>The transaction of a document line and movement type.</summary>
    public static MTransaction? GetByDocumentLine(IDocumentLine model, string? type)
    {
        var columnId = model.Get_TableName() + "_ID";
        var whereClause = columnId + "=? AND " + COLUMNNAME_MovementType + "=? ";
        return new Query(model.GetCtx(), I_M_Transaction.Table_Name, whereClause, model.Get_TrxName())
            .SetClient_ID()
            .SetParameters(model.GetID(), type)
            .First<MTransaction>();
    }

    /// <summary>Transactions of a product after an accounting date.</summary>
    public static List<MTransaction> GetAfterDateAcct(IDictionary<string, object?> ctx, int mProductId,
        DateTime? dateAcct, string? trxName)
    {
        var list = new List<MTransaction>();
        var whereClause = I_M_Transaction.COLUMNNAME_M_Product_ID + "=?";
        var trxs = new Query(ctx, Table_Name, whereClause, trxName)
            .SetClient_ID()
            .SetParameters(mProductId)
            .List<MTransaction>();

        foreach (var trx in trxs)
        {
            var model = trx.GetDocumentLine();
            if (model is not null && (model.GetDateAcct() ?? DateTime.MinValue) > (dateAcct ?? DateTime.MinValue))
            {
                list.Add(trx);
            }
        }

        return list;
    }

    /// <summary>Transactions of a shipment line, one per attribute-set instance.</summary>
    public static List<MTransaction> GetByInOutLine(MInOutLine line)
    {
        var transactions = new List<MTransaction>();
        var lineId = line.Get_ValueAsInt(line.GetColumnIndex("M_InOutLine_ID"));
        var lines = MInOutLineMA.Get(line.GetCtx(), lineId, line.Get_TrxName());
        if (lines is not null && lines.Count == 0)
        {
            var only = Get(line, line.Get_ValueAsInt(line.GetColumnIndex("M_AttributeSetInstance_ID")));
            if (only is not null && only.GetID() > 0)
            {
                transactions.Add(only);
            }

            return transactions;
        }

        foreach (var ma in lines!)
        {
            var transaction = Get(line, ma.M_AttributeSetInstance_ID);
            if (transaction is not null && transaction.GetID() > 0)
            {
                transactions.Add(transaction);
            }
        }

        return transactions;
    }

    /// <summary>The transaction of a shipment line and attribute-set instance.</summary>
    public static MTransaction? Get(MInOutLine line, int mAttributeSetInstanceId)
    {
        var whereClause = I_M_InOutLine.COLUMNNAME_M_Product_ID + "=? AND "
                          + I_M_InOutLine.COLUMNNAME_M_InOutLine_ID + "=? AND "
                          + I_M_InOutLine.COLUMNNAME_M_AttributeSetInstance_ID + "=?";
        return new Query(line.GetCtx(), Table_Name, whereClause, line.Get_TrxName())
            .SetClient_ID()
            .SetParameters(line.Get_ValueAsInt(line.GetColumnIndex("M_Product_ID")),
                line.Get_ValueAsInt(line.GetColumnIndex("M_InOutLine_ID")), mAttributeSetInstanceId)
            .First<MTransaction>();
    }

    /// <summary>The reversing transaction of a transaction, or <see langword="null"/>.</summary>
    public static MTransaction? GetByDocumentLine(MTransaction trx)
    {
        var reversal = trx.GetDocumentLine()?.GetReversalDocumentLine();
        if (reversal is null)
        {
            return null;
        }

        var parameters = new List<object?>();
        var columnName = reversal.Get_TableName() + "_ID";
        var whereClause = new System.Text.StringBuilder(I_M_Transaction.COLUMNNAME_M_Product_ID);
        whereClause.Append("=? AND ");
        parameters.Add(reversal.M_Product_ID);
        whereClause.Append(columnName).Append("=? AND ");
        parameters.Add(reversal.GetID());

        var asiId = trx.Get_ValueAsInt(trx.GetColumnIndex("M_AttributeSetInstance_ID"));
        if (asiId > 0)
        {
            whereClause.Append(I_M_Transaction.COLUMNNAME_M_AttributeSetInstance_ID).Append("=? AND ");
            parameters.Add(asiId);
        }

        whereClause.Append(I_M_Transaction.COLUMNNAME_MovementType).Append("=? AND ");
        var movementType = trx.MovementType;
        if (MOVEMENTTYPE_InventoryIn.Equals(movementType))
        {
            parameters.Add(MOVEMENTTYPE_InventoryOut);
        }
        else if (MOVEMENTTYPE_InventoryOut.Equals(movementType))
        {
            parameters.Add(MOVEMENTTYPE_InventoryIn);
        }
        else
        {
            parameters.Add(movementType);
        }

        whereClause.Append(I_M_Transaction.COLUMNNAME_M_Transaction_ID).Append("<>?");
        parameters.Add(trx.Get_ValueAsInt(trx.GetColumnIndex("M_Transaction_ID")));
        return new Query(trx.GetCtx(), Table_Name, whereClause.ToString(), trx.Get_TrxName())
            .SetClient_ID()
            .SetParameters(parameters.ToArray())
            .First<MTransaction>();
    }

    /// <summary>The document line that caused the transaction, or <see langword="null"/>.</summary>
    public IDocumentLine? GetDocumentLine()
    {
        var inOutLineId = Get_ValueAsInt(GetColumnIndex("M_InOutLine_ID"));
        if (inOutLineId > 0)
        {
            return new MInOutLine(GetCtx(), inOutLineId, Get_TrxName());
        }

        return GenericLine("M_InventoryLine")
               ?? GenericLine("M_MovementLine")
               ?? GenericLine("M_ProductionLine")
               ?? GenericLine("PP_Cost_Collector")
               ?? GenericLine("C_ProjectIssue");

        IDocumentLine? GenericLine(string tableName)
        {
            var id = Get_ValueAsInt(GetColumnIndex(tableName + "_ID"));
            if (id <= 0)
            {
                return null;
            }

            var table = MTable.Get(GetCtx(), tableName);
            var po = table?.GetPO(id, Get_TrxName());
            return po is null ? null : new GenericDocumentLine(po);
        }
    }

    /// <summary>The warehouse of the transaction locator.</summary>
    public int GetM_Warehouse_ID()
    {
        var locatorId = Get_ValueAsInt(GetColumnIndex("M_Locator_ID"));
        if (locatorId <= 0)
        {
            return 0;
        }

        var locator = MLocator.Get(GetCtx(), locatorId);
        return locator?.Get_ValueAsInt(locator.GetColumnIndex("M_Warehouse_ID")) ?? 0;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MTransaction[" + GetID() + "," + MovementType
           + ",MovementDate=" + MovementDate
           + ",Qty=" + MovementQty
           + ",M_Product_ID=" + M_Product_ID
           + ",ASI=" + M_AttributeSetInstance_ID
           + "]";

    /// <summary>The accounting date of the transaction's document.</summary>
    public DateTime? GetDateAcct()
    {
        var inOutLineId = Get_ValueAsInt(GetColumnIndex("M_InOutLine_ID"));
        if (inOutLineId != 0)
        {
            var line = new MInOutLine(GetCtx(), inOutLineId, Get_TrxName());
            var headerId = line.Get_ValueAsInt(line.GetColumnIndex("M_InOut_ID"));
            var header = headerId > 0 ? new MInOut(GetCtx(), headerId, Get_TrxName()) : null;
            return header?.DateAcct ?? GetDocumentLine()?.GetDateAcct();
        }

        return GetDocumentLine()?.GetDateAcct();
    }
}
