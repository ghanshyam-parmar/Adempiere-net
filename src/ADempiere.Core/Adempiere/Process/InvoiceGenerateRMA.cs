using System.Globalization;
using System.Text;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate invoice for Vendor RMA.
/// Port of <c>org.adempiere.process.InvoiceGenerateRMA</c> (219 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into the compile-isolated staging folder <c>Adempiere\Process\Staging</c>, which is
/// excluded from <c>ADempiere.Core.csproj</c> compilation until integration.</para>
/// <para><b>Language mappings</b> (house rules): <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>PreparedStatement</c> →
/// <see cref="SqlStatement"/>; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>;
/// <c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (the sibling port substitution);
/// <c>get_ID()</c> → <see cref="PO.GetID"/>; <c>processIt</c> → <see cref="MInvoice.ProcessIt"/>.</para>
/// <para><b>Generated-column setters</b>: <c>invoice.setC_DocTypeTarget_ID(int)</c> is the generated
/// <c>C_DocTypeTarget_ID</c> property assignment (the ported <c>MInvoice</c> only overloads that name for
/// <c>String</c>/no-argument). <c>invoice.setRMA(rma)</c> and <c>invLine.setRMALine(rmaLine)</c> are the hand-written
/// <see cref="MInvoice.setRMA(X_M_RMA)"/> / <see cref="MInvoiceLine.setRMALine(X_M_RMALine)"/> methods; <c>MRMA</c> /
/// <c>MRMALine</c> derive from those generated rows, so the same values are passed. Java's
/// <c>"Y".equals(para[i].getParameter())</c> is kept as written (the Yes/No parameter value is the string "Y"/"N" in
/// both platforms).</para>
/// <para><b>Statement substitution</b>: Java binds the two <c>setInt</c> parameters after preparing; the ported
/// <see cref="SqlStatement"/> binds them when prepared, so the same values are passed to
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>. <c>rs.getInt(1)</c> is
/// <see cref="System.Data.Common.DbDataReader.GetInt32(int)"/> at ordinal 0 (JDBC columns are 1-based, the reader is
/// 0-based). The Java <c>finally</c> close (with its "Could not close prepared statement" log) is kept as
/// <see cref="IDisposable.Dispose"/> in the same block; an ADO.NET command close has no checked failure, so only the
/// logged case remains.</para>
/// <para><b>Date</b>: <c>Env.getContextAsDate(getCtx(), "#Date")</c> has no ported accessor, so the private
/// <see cref="GetContextAsDate"/> helper of the sibling ports <c>Adempiere.Process.InOutGenerateRMA</c> /
/// <c>InvoiceGenerateFromShipment</c> is reproduced (raw context entry, else parsed context string);
/// <c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</para>
/// <para><b>Nullability</b>: <c>getProcessMsg()</c> returns <see cref="string"/>? in the port and is only concatenated,
/// as in Java. <c>getDocumentNo()</c> is nullable in the port and is passed to the <see cref="StringBuilder"/>
/// constructor, which accepts a null start.</para>
/// <para><b>Unused field kept</b>: the Java field <c>m_dateinvoiced</c> is assigned in <c>prepare()</c> and never read
/// afterwards, and the same is true here. It is kept - like the unused <c>M_Warehouse_ID</c> field of the sibling port
/// <c>InOutGenerateRMA</c> - so the <c>#Date</c> context read happens at the same point; dropping it would remove that
/// read from <c>prepare()</c>.</para>
/// </remarks>
public class InvoiceGenerateRMA : SvrProcess
{
    /// <summary>Manual Selection.</summary>
    private bool p_Selection = false;

    /// <summary>Invoice Document Action.</summary>
    private string p_docAction = DocAction.ACTION_Complete;

    /// <summary>Number of Invoices.</summary>
    private int m_created = 0;

    /// <summary>Invoice Date.</summary>
    private DateTime? m_dateinvoiced = null;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("Selection".Equals(name))
            {
                p_Selection = "Y".Equals(para[i].GetParameter());
            }
            else if ("DocAction".Equals(name))
            {
                p_docAction = para[i].GetParameterAsString()!;
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        m_dateinvoiced = GetContextAsDate(GetCtx(), "#Date");
        if (m_dateinvoiced is null)
        {
            m_dateinvoiced = DateTime.Now;
        }
    }

    /// <summary>
    /// Generates the Vendor RMA invoices of the selection.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (!p_Selection)
        {
            throw new InvalidOperationException("Shipments can only be generated from selection");
        }

        var sql = "SELECT rma.M_RMA_ID FROM M_RMA rma, T_Selection "
                  + "WHERE rma.DocStatus='CO' AND rma.IsSOTrx='Y' AND rma.AD_Client_ID=? "
                  + "AND rma.M_RMA_ID = T_Selection.T_Selection_ID "
                  + "AND T_Selection.AD_PInstance_ID=? ";

        SqlStatement? pstmt = null;

        try
        {
            pstmt = DB.PrepareStatement(sql, [Env.GetAD_Client_ID(GetCtx()), GetAD_PInstance_ID()], Get_TrxName());
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                GenerateInvoice(rs.GetInt32(0));
            }
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, sql, ex);
        }
        finally
        {
            try
            {
                pstmt?.Dispose();
            }
            catch (Exception)
            {
                log.Log(LogLevel.Severe, "Could not close prepared statement");
            }
        }

        return "@Created@ = " + m_created;
    }

    /// <summary>
    /// Returns the invoice document type id of the RMA.
    /// </summary>
    /// <param name="M_RMA_ID">RMA id.</param>
    /// <returns>Invoice document type id.</returns>
    private int GetInvoiceDocTypeId(int M_RMA_ID)
    {
        var docTypeSQl = "SELECT dt.C_DocTypeInvoice_ID FROM C_DocType dt "
                         + "INNER JOIN M_RMA rma ON dt.C_DocType_ID=rma.C_DocType_ID "
                         + "WHERE rma.M_RMA_ID=?";

        var docTypeId = DB.GetSQLValue(null, docTypeSQl, M_RMA_ID);

        return docTypeId;
    }

    /// <summary>
    /// Creates the vendor-return invoice header of the RMA.
    /// </summary>
    /// <param name="rma">Vendor RMA.</param>
    /// <returns>The saved invoice.</returns>
    private MInvoice CreateInvoice(MRMA rma)
    {
        var docTypeId = GetInvoiceDocTypeId(rma.GetID());

        if (docTypeId == -1)
        {
            throw new InvalidOperationException("Could not get invoice document type for Vendor RMA");
        }

        var invoice = new MInvoice(GetCtx(), 0, Get_TrxName());
        invoice.setRMA(rma);

        invoice.C_DocTypeTarget_ID = docTypeId;
        if (!invoice.Save())
        {
            throw new InvalidOperationException("Could not create invoice");
        }

        return invoice;
    }

    /// <summary>
    /// Creates the invoice lines of the RMA.
    /// </summary>
    /// <param name="rma">Vendor RMA.</param>
    /// <param name="invoice">Invoice header.</param>
    /// <returns>The created invoice lines.</returns>
    private MInvoiceLine[] CreateInvoiceLines(MRMA rma, MInvoice invoice)
    {
        var invLineList = new List<MInvoiceLine>();

        var rmaLines = rma.GetLines(true);
        foreach (var rmaLine in rmaLines)
        {
            if (rmaLine.M_InOutLine_ID == 0)
            {
                throw new InvalidOperationException("No customer return line - RMA = "
                                                    + rma.GetDocumentNo() + ", Line = " + rmaLine.Line);
            }

            var invLine = new MInvoiceLine(invoice);
            invLine.setRMALine(rmaLine);

            if (!invLine.Save())
            {
                throw new InvalidOperationException("Could not create invoice line");
            }

            invLineList.Add(invLine);
        }

        MInvoiceLine[] invLines = [.. invLineList];

        return invLines;
    }

    /// <summary>
    /// Generates, processes and logs one RMA invoice.
    /// </summary>
    /// <param name="M_RMA_ID">RMA id.</param>
    private void GenerateInvoice(int M_RMA_ID)
    {
        var rma = new MRMA(GetCtx(), M_RMA_ID, Get_TrxName());

        var invoice = CreateInvoice(rma);
        var invoiceLines = CreateInvoiceLines(rma, invoice);

        if (invoiceLines.Length == 0)
        {
            log.Log(LogLevel.Warning, "No invoice lines created: M_RMA_ID="
                                      + M_RMA_ID + ", M_Invoice_ID=" + invoice.GetID());
        }

        var processMsg = new StringBuilder(invoice.GetDocumentNo());

        if (!invoice.ProcessIt(p_docAction))
        {
            processMsg.Append(" (NOT Processed)");
            log.Warning("Invoice Processing failed: " + invoice + " - " + invoice.GetProcessMsg());
        }

        if (!invoice.Save())
        {
            throw new InvalidOperationException("Could not update invoice");
        }

        // Add processing information to process log
        AddLog(invoice.C_Invoice_ID, invoice.DateInvoiced, null, processMsg.ToString());
        m_created++;
    }

    /// <summary>
    /// Java's <c>Env.getContextAsDate(ctx, context)</c>: the ported <see cref="Env"/> has no date accessor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date, or <see langword="null"/>.</returns>
    private static DateTime? GetContextAsDate(IDictionary<string, object?> ctx, string context)
    {
        if (ctx.TryGetValue(context, out var value) && value is DateTime contextDate)
        {
            return contextDate;
        }

        var stringValue = Env.GetContext(ctx, context);
        if (global::Compiere.Util.Util.IsEmpty(stringValue))
        {
            return null;
        }

        return DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }
}
