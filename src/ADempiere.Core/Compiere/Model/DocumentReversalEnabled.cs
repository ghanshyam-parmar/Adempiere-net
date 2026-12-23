using Compiere.Model;

namespace Compiere.Model;

/// <summary>
/// Document-reversal contract shared by reversible documents.
/// Port of <c>org.compiere.model.DocumentReversalEnabled</c>.
/// </summary>
public interface DocumentReversalEnabled
{
    /// <summary>Sets the reversal document id.</summary>
    void SetReversal_ID(int reversalId);

    /// <summary>The reversal document id.</summary>
    int GetReversal_ID();

    /// <summary>Reverses the document.</summary>
    PO? ReverseIt(bool isAccrual);

    /// <summary>Performs a correct reversal.</summary>
    bool ReverseCorrectIt();

    /// <summary>Performs an accrual reversal.</summary>
    bool ReverseAccrualIt();

    /// <summary>Whether this document is a reversal.</summary>
    bool IsReversal();

    /// <summary>Sets whether this document is a reversal.</summary>
    void SetReversal(bool isReversal);
}
