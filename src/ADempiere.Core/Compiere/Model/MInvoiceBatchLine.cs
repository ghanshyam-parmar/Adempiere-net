using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Invoice batch line.
/// Port of <c>org.compiere.model.MInvoiceBatchLine</c>.
/// </summary>
public class MInvoiceBatchLine : X_C_InvoiceBatchLine
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInvoiceBatchLine));

    /// <summary>Loads an invoice batch line by ID.</summary>
    public MInvoiceBatchLine(IDictionary<string, object?> ctx, int cInvoiceBatchLineId, string? trxName = null)
        : base(ctx, cInvoiceBatchLineId, trxName)
    {
        if (cInvoiceBatchLineId == 0)
        {
            Set_ValueNoCheck("C_BPartner_ID", 0);
            Set_ValueNoCheck("C_BPartner_Location_ID", 0);
            Set_ValueNoCheck("C_Charge_ID", 0);
            Set_ValueNoCheck("C_DocType_ID", 0); // @C_DocType_ID@
            Set_ValueNoCheck("C_Tax_ID", 0);
            DocumentNo = null;
            Line = 0;
            Set_ValueNoCheck("DateAcct", DateTime.Now); // @DateDoc@
            Set_ValueNoCheck("DateInvoiced", DateTime.Now); // @DateDoc@
            IsTaxIncluded = "N";
            Set_ValueNoCheck("LineNetAmt", 0m);
            Set_ValueNoCheck("LineTotalAmt", 0m);
            PriceEntered = 0m;
            QtyEntered = 1m;
            TaxAmt = 0m;
            Set_ValueNoCheck("Processed", "N");
        }
    }

    /// <summary>Creates an invoice batch line from the current reader row.</summary>
    public MInvoiceBatchLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Amount.
        if (PriceEntered is null || PriceEntered.Value == 0m)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "PriceEntered"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (success)
        {
            var sql = "UPDATE C_InvoiceBatch h "
                      + "SET DocumentAmt = COALESCE((SELECT SUM(LineTotalAmt) FROM C_InvoiceBatchLine l "
                      + "WHERE h.C_InvoiceBatch_ID=l.C_InvoiceBatch_ID AND l.IsActive='Y'),0) "
                      + "WHERE C_InvoiceBatch_ID=" + Get_ValueAsInt(GetColumnIndex("C_InvoiceBatch_ID"));
            DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        }

        return success;
    }

    /// <summary>Sets the batch reference.</summary>
    public void SetC_InvoiceBatch_ID(int value) => Set_ValueNoCheck("C_InvoiceBatch_ID", value);

    /// <summary>Sets the line key (0 for a new record).</summary>
    public void SetC_InvoiceBatchLine_ID(int value) => Set_ValueNoCheck("C_InvoiceBatchLine_ID", value);

    /// <summary>Sets the processed flag.</summary>
    public void SetProcessed(bool value) => Set_ValueNoCheck("Processed", value ? "Y" : "N");
}
