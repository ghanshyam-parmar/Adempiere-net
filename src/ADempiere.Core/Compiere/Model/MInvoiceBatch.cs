using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Invoice batch.
/// Port of <c>org.compiere.model.MInvoiceBatch</c>.
/// </summary>
public class MInvoiceBatch : X_C_InvoiceBatch
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MInvoiceBatch));

    private MInvoiceBatchLine[]? m_lines;

    /// <summary>Loads an invoice batch by ID.</summary>
    public MInvoiceBatch(IDictionary<string, object?> ctx, int cInvoiceBatchId, string? trxName = null)
        : base(ctx, cInvoiceBatchId, trxName)
    {
        if (cInvoiceBatchId == 0)
        {
            ControlAmt = 0m;
            DateDoc = DateTime.Now;
            Set_ValueNoCheck("DocumentAmt", 0m);
            IsSOTrx = "N";
            Processed = "N";
        }
    }

    /// <summary>Creates an invoice batch from the current reader row.</summary>
    public MInvoiceBatch(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The batch lines, ordered by line.</summary>
    public MInvoiceBatchLine[] GetLines(bool reload)
    {
        if (m_lines is not null && !reload)
        {
            return m_lines;
        }

        var list = new List<MInvoiceBatchLine>();
        const string Sql = "SELECT * FROM C_InvoiceBatchLine WHERE C_InvoiceBatch_ID=? ORDER BY Line";

        try
        {
            using var statement = DB.PrepareStatement(Sql,
                new object?[] { Get_ValueAsInt(GetColumnIndex("C_InvoiceBatch_ID")) }, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MInvoiceBatchLine(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
        }

        m_lines = [.. list];
        return m_lines;
    }

    /// <summary>Sets the processed flag on the batch and all its lines.</summary>
    public void SetProcessed(bool processed)
    {
        Set_ValueNoCheck("Processed", processed ? "Y" : "N");
        if (GetID() == 0)
        {
            return;
        }

        var set = "SET Processed='" + (processed ? "Y" : "N")
                  + "' WHERE C_InvoiceBatch_ID=" + Get_ValueAsInt(GetColumnIndex("C_InvoiceBatch_ID"));
        var noLine = DB.ExecuteUpdate("UPDATE C_InvoiceBatchLine " + set, parameters: null, Get_TrxName());
        m_lines = null;
        Log.Fine(processed + " - Lines=" + noLine);
    }

    /// <summary>Copies the lines from another batch, returning the number copied.</summary>
    public int CopyLinesFrom(MInvoiceBatch invoiceBatchFrom)
    {
        if (Processed == "Y")
        {
            return 0;
        }

        var fromLines = invoiceBatchFrom.GetLines(true);
        var count = 0;
        foreach (var lineFrom in fromLines)
        {
            var lineTo = new MInvoiceBatchLine(GetCtx(), 0, Get_TrxName());
            CopyValues(lineFrom, lineTo);
            lineTo.SetC_InvoiceBatch_ID(Get_ValueAsInt(GetColumnIndex("C_InvoiceBatch_ID")));
            lineTo.SetC_InvoiceBatchLine_ID(0); // new
            lineTo.SetProcessed(false);
            lineTo.SaveEx();
            count++;
        }

        if (fromLines.Length != count)
        {
            Log.Log(LogLevel.Severe, "Line difference - From=" + fromLines.Length + " <> Saved=" + count);
        }

        return count;
    }
}
