using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Eevolution.Services.Dsl;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generate Invoices from Sales Orders process.
/// Port of <c>org.spin.process.GenerateInvoiceFromSalesOrders</c> (91 Java lines); Java package
/// <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>java.util.List&lt;PO&gt;</c> → <see cref="List{T}"/> of
/// <see cref="PO"/>; the Java <c>forEach</c> over the fetched generated instances → <c>foreach</c>;
/// <c>getSelectionKeys().stream().findFirst().get()</c> → <c>GetSelectionKeys()!.First()</c>;
/// <c>Arrays.stream(getIDs()).boxed().collect(Collectors.toList())</c> → <c>GetIDs()!.ToList()</c>;
/// <c>printDocument(documents, true)</c> → <see cref="SvrProcess.PrintDocument(List{PO},bool)"/>.</para>
/// <para><b>Substitution for the folded generated parameter constants</b>: Java references
/// <c>InvoiceGenerate.DATEINVOICED</c>, <c>InvoiceGenerate.DOCACTION</c> and
/// <c>InvoiceGenerate.CONSOLIDATEDOCUMENT</c>, inherited from the Java generated <c>InvoiceGenerateAbstract</c>. The
/// ported <see cref="InvoiceGenerate"/> folds that abstract and keeps the parameter names as <c>private const</c>
/// (<c>DATEINVOICED</c> etc.), so the names are declared privately here with the unchanged Java values — the same
/// convention documented by <see cref="InvoiceGenerate"/> for the missing generated constants.</para>
/// <para>The method/constructor names of the used collaborators follow their ports:
/// <see cref="ProcessBuilder.Create"/>/<see cref="ProcessBuilder.Process(int?)"/> and the fluent
/// <c>WithParameter</c>/<c>WithSelectedRecordsIds</c>/<c>WithoutTransactionClose</c>/<c>Execute(string?)</c>;
/// <see cref="PO.GetInstances"/>, <see cref="MInvoice.GetDocumentNo"/>.</para>
/// </remarks>
public class GenerateInvoiceFromSalesOrders : GenerateInvoiceFromSalesOrdersAbstract
{
    //	The parameter-name constants (DATEINVOICED/DOCACTION/CONSOLIDATEDOCUMENT) are inherited from
    //	GenerateInvoiceFromSalesOrdersAbstract, which is now ported; the Java concrete class only reads them.

    /// <summary>Generated documents.</summary>
    private readonly StringBuilder generatedDocuments = new();

    /// <inheritdoc />
    protected override string? DoIt()
    {
        bool isOldRMA = GetSelectionAsBoolean(GetSelectionKeys()!.First(), "DT_IsShowRMA");
        int processId = 134;  // HARDCODED    C_Invoice_Generate (manual)
        int tableId = I_C_Order.Table_ID;
        if (isOldRMA)
        {
            processId = 52002; // C_Invoice_GenerateRMA - org.adempiere.process.InvoiceGenerateRMA
            tableId = I_M_RMA.Table_ID; // HARDCODED    C_Invoice_Generate (manual)
        }
        ProcessInfo processInfo = ProcessBuilder
            .Create(GetCtx())
            .Process(processId)
            .WithParameter(DATEINVOICED, GetDateInvoiced())
            .WithParameter(DOCACTION, GetDocAction())
            .WithParameter(CONSOLIDATEDOCUMENT, IsConsolidateDocument())
            .WithParameter(C_DOCTYPETARGET_ID, GetDocTypeTargetId())
            .WithSelectedRecordsIds(tableId, GetSelectionKeys()!)
            .WithoutTransactionClose()
            .Execute(Get_TrxName());
        List<PO> documents = new();
        //	Validate Running
        if (processInfo is not null)
        {
            if (processInfo.IsError())
            {
                throw new AdempiereException(processInfo.GetSummary());
            }
            //	
            if (processInfo.GetIDs() is not null)
            {
                foreach (var invoice in PO.GetInstances(I_C_Invoice.Table_ID,
                             processInfo.GetIDs()!.ToList(), Get_TrxName()))
                {
                    documents.Add(invoice);
                    AddToMessage(((MInvoice)invoice).GetDocumentNo());
                }
                //	Print all
                PrintDocument(documents, true);
            }
        }
        //	
        return "@Created@ " + documents.Count
               + (generatedDocuments.Length > 0 ? " [" + generatedDocuments + "]" : "");
    }

    /// <summary>
    /// Add Document Info for message to return.
    /// </summary>
    /// <param name="documentInfo">Document info.</param>
    private void AddToMessage(string? documentInfo)
    {
        if (generatedDocuments.Length > 0)
        {
            generatedDocuments.Append(", ");
        }
        //	
        generatedDocuments.Append(documentInfo);
    }
}
