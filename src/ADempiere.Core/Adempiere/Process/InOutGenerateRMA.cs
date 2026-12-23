using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate shipment for Vendor RMA.
/// Port of <c>org.adempiere.process.InOutGenerateRMA</c> (263 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Language mappings</b> (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>PreparedStatement</c> →
/// <see cref="SqlStatement"/>; <c>ResultSet</c> → <see cref="DbDataReader"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/> (the sibling ports' substitution); <c>get_ID()</c> →
/// <see cref="Compiere.Model.PO.GetID"/>; <c>Query.firstOnly()</c> → <see cref="Query.First{T}"/>.</para>
/// <para><b>Generated-column setters</b>: the Java calls are the generated <c>X_M_InOut</c>/<c>X_M_InOutLine</c>
/// setters. Where the hand-written port model declares the same <c>Set*</c> method
/// (<c>SetAD_Org_ID</c>, <c>SetC_DocType_ID</c>, <c>SetM_Warehouse_ID</c>, <c>SetMovementType</c>,
/// <c>MInOutLine.SetC_UOM_ID</c>/<c>SetQty</c>/<c>SetM_Locator_ID</c>) it is used; otherwise the generated column
/// property setter is assigned - the same column write. <c>setIsSOTrx(boolean)</c> becomes the <c>"Y"</c>/<c>"N"</c>
/// <c>IsSOTrx</c> property assignment (house Y/N rule), and the boolean <c>rma.isSOTrx()</c> is the port's
/// <c>IsSOTrx</c> string column.</para>
/// <para><b>Statement substitution</b>: Java binds the two <c>setInt</c> parameters after preparing; the ported
/// <see cref="SqlStatement"/> binds them when prepared, so the same values are passed to
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>. <c>rs.getInt(1)</c> is
/// <see cref="System.Data.Common.DbDataReader.GetInt32(int)"/> at ordinal 0 (JDBC columns are 1-based, the reader is
/// 0-based). The Java <c>finally</c> close (with its "Could not close prepared statement" log) is kept as
/// <see cref="IDisposable.Dispose"/> in the same block; an ADO.NET command close has no checked failure, so only the
/// logged case remains.</para>
/// <para><b>Nullability</b>: <c>MRMA.getShipment()</c> returns <c>MInOut?</c> in the port; the Java code dereferences
/// the result unconditionally, so the value is taken with the null-forgiving operator at the same point (the same
/// <c>NullPointerException</c> point is preserved as an <see cref="InvalidOperationException"/> from the dereference).
/// The Java field <c>p_M_Warehouse_ID</c> is annotated <c>@SuppressWarnings("unused")</c> and is never read; it is kept
/// so the <c>M_Warehouse_ID</c> parameter is consumed exactly as in Java (the field carries the same value).</para>
/// <para><b>Date</b>: <c>Env.getContextAsDate(getCtx(), "#Date")</c> has no ported accessor, so the private
/// <see cref="GetContextAsDate"/> helper of the sibling port <c>Adempiere.Process.InvoiceGenerateFromShipment</c> is
/// reproduced (raw context entry, else parsed context string); <c>new Timestamp(System.currentTimeMillis())</c> →
/// <see cref="DateTime.Now"/>.</para>
/// </remarks>
public class InOutGenerateRMA : SvrProcess
{
    /// <summary>Manual Selection.</summary>
    private bool p_Selection = false;

    /// <summary>Warehouse (Java annotates it unused).</summary>
    private int p_M_Warehouse_ID = 0;

    /// <summary>DocAction.</summary>
    private string p_docAction = DocAction.ACTION_Complete;

    /// <summary>Number of Shipments.</summary>
    private int m_created = 0;

    /// <summary>Movement Date.</summary>
    private DateTime? m_movementDate = null;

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
            else if ("M_Warehouse_ID".Equals(name))
            {
                p_M_Warehouse_ID = para[i].GetParameterAsInt();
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

        m_movementDate = GetContextAsDate(GetCtx(), "#Date");
        if (m_movementDate is null)
        {
            m_movementDate = DateTime.Now;
        }
    }

    /// <summary>
    /// Generate the Vendor RMA shipments of the selection.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        if (!p_Selection)
        {
            throw new InvalidOperationException("Shipments can only be generated from selection");
        }

        var sql = "SELECT rma.M_RMA_ID FROM M_RMA rma, T_Selection "
                  + "WHERE rma.DocStatus='CO' AND rma.IsSOTrx='N' AND rma.AD_Client_ID=? "
                  + "AND rma.M_RMA_ID = T_Selection.T_Selection_ID "
                  + "AND T_Selection.AD_PInstance_ID=? ";

        SqlStatement? pstmt = null;

        try
        {
            pstmt = DB.PrepareStatement(sql, [Env.GetAD_Client_ID(GetCtx()), GetAD_PInstance_ID()], Get_TrxName());
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                GenerateShipment(rs.GetInt32(0));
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
    /// Returns the shipment document type id of the RMA.
    /// </summary>
    /// <param name="M_RMA_ID">RMA id.</param>
    /// <returns>Shipment document type id.</returns>
    private int GetShipmentDocTypeId(int M_RMA_ID)
    {
        var docTypeSQl = "SELECT dt.C_DocTypeShipment_ID FROM C_DocType dt "
                         + "INNER JOIN M_RMA rma ON dt.C_DocType_ID=rma.C_DocType_ID "
                         + "WHERE rma.M_RMA_ID=?";

        var docTypeId = DB.GetSQLValue(null, docTypeSQl, M_RMA_ID);

        return docTypeId;
    }

    /// <summary>
    /// Creates the vendor-return shipment header of the RMA.
    /// </summary>
    /// <param name="rma">Vendor RMA.</param>
    /// <returns>The saved shipment.</returns>
    private MInOut CreateShipment(MRMA rma)
    {
        var docTypeId = GetShipmentDocTypeId(rma.GetID());

        if (docTypeId == -1)
        {
            throw new InvalidOperationException("Could not get invoice document type for Vendor RMA");
        }

        var originalReceipt = rma.GetShipment()!;

        var shipment = new MInOut(GetCtx(), 0, Get_TrxName());
        shipment.M_RMA_ID = rma.GetID();
        shipment.SetAD_Org_ID(rma.AD_Org_ID);
        shipment.AD_OrgTrx_ID = originalReceipt.AD_OrgTrx_ID;
        shipment.Description = rma.Description;
        shipment.C_BPartner_ID = rma.C_BPartner_ID;
        shipment.C_BPartner_Location_ID = originalReceipt.C_BPartner_Location_ID;
        shipment.IsSOTrx = rma.IsSOTrx;
        shipment.SetC_DocType_ID(docTypeId);
        shipment.SetM_Warehouse_ID(originalReceipt.M_Warehouse_ID);
        shipment.SetMovementType(MInOut.MOVEMENTTYPE_VendorReturns);
        shipment.C_Project_ID = originalReceipt.C_Project_ID;
        shipment.C_Campaign_ID = originalReceipt.C_Campaign_ID;
        shipment.C_Activity_ID = originalReceipt.C_Activity_ID;
        shipment.User1_ID = originalReceipt.User1_ID;
        shipment.User2_ID = originalReceipt.User2_ID;
        shipment.User3_ID = originalReceipt.User3_ID;
        shipment.User4_ID = originalReceipt.User4_ID;

        if (!shipment.Save())
        {
            throw new InvalidOperationException("Could not create Shipment");
        }

        return shipment;
    }

    /// <summary>
    /// Creates the shipment lines of the RMA and links the matching invoice lines.
    /// </summary>
    /// <param name="rma">Vendor RMA.</param>
    /// <param name="shipment">Shipment header.</param>
    /// <returns>The created shipment lines.</returns>
    private MInOutLine[] CreateShipmentLines(MRMA rma, MInOut shipment)
    {
        var shipLineList = new List<MInOutLine>();

        var rmaLines = rma.GetLines(true);
        foreach (var rmaLine in rmaLines)
        {
            if (rmaLine.M_InOutLine_ID != 0)
            {
                var shipLine = new MInOutLine(shipment);
                shipLine.M_RMALine_ID = rmaLine.GetID();
                shipLine.Line = rmaLine.Line;
                shipLine.Description = rmaLine.Description;
                shipLine.M_Product_ID = rmaLine.GetM_Product_ID();
                shipLine.M_AttributeSetInstance_ID = rmaLine.GetM_AttributeSetInstance_ID();
                shipLine.SetC_UOM_ID(rmaLine.GetC_UOM_ID());
                shipLine.SetQty(rmaLine.Qty);
                shipLine.SetM_Locator_ID(rmaLine.GetM_Locator_ID());
                shipLine.C_Project_ID = rmaLine.GetC_Project_ID();
                shipLine.C_Campaign_ID = rmaLine.GetC_Campaign_ID();
                shipLine.C_Activity_ID = rmaLine.GetC_Activity_ID();
                shipLine.C_ProjectPhase_ID = rmaLine.GetC_ProjectPhase_ID();
                shipLine.C_ProjectTask_ID = rmaLine.GetC_ProjectTask_ID();
                shipLine.User1_ID = rmaLine.GetUser1_ID();
                shipLine.User2_ID = rmaLine.GetUser2_ID();
                shipLine.User3_ID = rmaLine.GetUser3_ID();
                shipLine.User4_ID = rmaLine.GetUser4_ID();
                shipLine.SaveEx();
                shipLineList.Add(shipLine);
                //
                // Link to corresponding Invoice Line (if any) - teo_sarca [ 2818523 ]
                // The MMatchInv records will be automatically generated on MInOut.completeIt()
                var invoiceLine = new Query(shipment.GetCtx(), I_C_InvoiceLine.Table_Name,
                        I_C_InvoiceLine.COLUMNNAME_M_RMALine_ID + "=?",
                        shipment.Get_TrxName())
                    .SetParameters(rmaLine.M_RMALine_ID)
                    .First<MInvoiceLine>();
                if (invoiceLine is not null)
                {
                    invoiceLine.setM_InOutLine_ID(shipLine.GetM_InOutLine_ID());
                    invoiceLine.SaveEx();
                }
            }
        }

        MInOutLine[] shipLines = [.. shipLineList];

        return shipLines;
    }

    /// <summary>
    /// Generates, processes and logs one RMA shipment.
    /// </summary>
    /// <param name="M_RMA_ID">RMA id.</param>
    private void GenerateShipment(int M_RMA_ID)
    {
        var rma = new MRMA(GetCtx(), M_RMA_ID, Get_TrxName());

        var shipment = CreateShipment(rma);
        var shipmentLines = CreateShipmentLines(rma, shipment);

        if (shipmentLines.Length == 0)
        {
            log.Log(LogLevel.Warning, "No shipment lines created: M_RMA_ID="
                                      + M_RMA_ID + ", M_InOut_ID=" + shipment.GetID());
        }

        var processMsg = new StringBuilder(shipment.GetDocumentNo());

        if (!shipment.ProcessIt(p_docAction))
        {
            processMsg.Append(" (NOT Processed)");
            log.Warning("Shipment Processing failed: " + shipment + " - " + shipment.GetProcessMsg());
        }

        if (!shipment.Save())
        {
            throw new InvalidOperationException("Could not update shipment");
        }

        // Add processing information to process log
        AddLog(shipment.GetM_InOut_ID(), shipment.MovementDate, null, processMsg.ToString());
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
