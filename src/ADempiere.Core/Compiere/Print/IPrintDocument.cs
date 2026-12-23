using Compiere.Model;

namespace Compiere.Print;

/// <summary>Printing service contract.</summary>
/// <remarks>Port of <c>org.compiere.print.IPrintDocument</c>.</remarks>
public interface IPrintDocument
{
    /// <summary>Prints a single document.</summary>
    void Print(PO document, int printFormatId, int windowNo, bool askPrint);

    /// <summary>Prints a list of documents.</summary>
    void Print(List<PO> documentList, int printFormatId, int windowNo, bool askPrint);
}
