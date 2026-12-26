using Compiere.Model;
using Compiere.Print;
using Compiere.Util;
using org.adempiere.webui.session;
using org.adempiere.webui.window;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WPrintDocument</c> (Java 137 lines): prints a document or a document list through the
/// report engine (Java <c>implements IPrintDocument</c>).
/// </summary>
public class WPrintDocument
{
    /// <summary>Java <c>print(PO document, int printFormatId, int windowNo, boolean askPrint)</c>.</summary>
    public void print(object? document, int printFormatId, int windowNo, bool askPrint)
    {
        if (document is not PO po)
        {
            return;
        }

        if (!askPrint)
        {
            loopAndPrint(po, printFormatId, windowNo);
        }
        else if (FDialog.ask(windowNo, null, "PrintDocument", displayValue(po)))
        {
            loopAndPrint(po, printFormatId, windowNo);
        }
    }

    /// <summary>Java <c>loopAndPrint(PO, int, int)</c>: print, then ask whether to print again.</summary>
    private void loopAndPrint(PO document, int printFormatId, int windowNo)
    {
        var retValue = true;
        do
        {
            try
            {
                printDocument(document, printFormatId, windowNo);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("[WPrintDocument] " + exception.Message);
            }
            finally
            {
                retValue = FDialog.ask(windowNo, null, Msg.GetMsg(Env.GetCtx(), "PrintoutOK?"));
            }
        }
        while (!retValue);
    }

    /// <summary>Java <c>printDocument(PO, int, int)</c>: Jasper process when set, else ReportEngine + SimplePDFViewer.</summary>
    private void printDocument(PO document, int printFormatId, int windowNo)
    {
        var keyColumnName = document.Get_KeyColumns()[0];
        var format = MPrintFormat.Get(Env.GetCtx(), printFormatId, false);
        if (format is null)
        {
            return;
        }

        if (format.JasperProcess_ID != 0)
        {
            try
            {
                Adempiere.Eevolution.Services.Dsl.ProcessBuilder.Create(document.GetCtx())
                    .Process(format.JasperProcess_ID)
                    .WithRecordId(document.Get_Table_ID(), document.GetID())
                    .WithoutPrintPreview()
                    .Execute(document.Get_TrxName());
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("[WPrintDocument] jasper: " + exception.Message);
            }
        }
        else
        {
            var query = new MQuery(document.Get_TableName());
            query.AddRestriction(keyColumnName, MQuery.EQUAL, Convert.ToInt32(document.Get_Value(keyColumnName) ?? 0));

            var info = new PrintInfo(document.Get_TableName(), document.Get_Table_ID(), Convert.ToInt32(document.Get_Value(keyColumnName) ?? 0));
            var reportEngine = new ReportEngine(Env.GetCtx(), format, query, info, document.Get_TrxName());
            var pdf = reportEngine.CreatePDFData();
            if (pdf is not null && pdf.Length > 0)
            {
                var viewer = new SimplePDFViewer(format.Name, new MemoryStream(pdf));
                if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
                {
                    desktop.showWindow(viewer, "center");
                }
            }
        }
    }

    /// <summary>Java <c>print(List&lt;PO&gt; documentList, int printFormatId, int windowNo, boolean askPrint)</c>.</summary>
    public void print(List<object?>? documentList, int printFormatId, int windowNo, bool askPrint)
    {
        if (documentList is null)
        {
            return;
        }

        var documentLabels = new System.Text.StringBuilder();
        foreach (var item in documentList)
        {
            if (item is not PO document)
            {
                continue;
            }

            if (documentLabels.Length > 0)
            {
                documentLabels.Append(Env.NL);
            }

            //  Add to String
            documentLabels.Append(displayValue(document));
        }

        if (!askPrint
            || FDialog.ask(windowNo, null, "PrintAllDocuments", documentLabels.ToString()))
        {
            foreach (var item in documentList)
            {
                if (item is not PO document)
                {
                    continue;
                }

                try
                {
                    printDocument(document, printFormatId, windowNo);
                }
                catch (Exception)
                {
                }
            }
        }
    }

    /// <summary>Java <c>PO.getDisplayValue()</c>: the identifier value of the document. The ported <see cref="PO"/> has
    /// no identifier helper, so the first non-empty of the usual identifier columns (Name, DocumentNo, Value) is used,
    /// falling back to the record key.</summary>
    private static string displayValue(PO document)
    {
        foreach (var column in new[] { "Name", "DocumentNo", "Value" })
        {
            var value = document.Get_ValueAsString(document.GetColumnIndex(column));
            if (!string.IsNullOrEmpty(value))
            {
                return value;
            }
        }

        return document.GetID().ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
