namespace Compiere.Model;

/// <summary>Implemented by records that can be reversed through a reversal line.</summary>
public interface DocumentReversalLineEnable
{
    /// <summary>Sets the reversal line id.</summary>
    void SetReversalLine_ID(int reversalLineId);

    /// <summary>The reversal line id.</summary>
    int GetReversalLine_ID();
}