namespace Compiere.Util;

/// <summary>
/// A log entry of a background processor.
/// Port of <c>org.compiere.model.AdempiereProcessorLog</c>.
/// </summary>
public interface AdempiereProcessorLog
{
    /// <summary>The creation timestamp.</summary>
    DateTime? GetCreated();

    /// <summary>The summary.</summary>
    string? GetSummary();

    /// <summary>The description.</summary>
    string? GetDescription();

    /// <summary>Whether this is an error entry.</summary>
    bool IsError();

    /// <summary>The reference.</summary>
    string? GetReference();

    /// <summary>The message text.</summary>
    string? GetTextMsg();
}
