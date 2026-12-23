using Compiere.Process;

namespace Compiere.Process;

/// <summary>
/// Import validation hooks with timing constants.
/// Port of <c>org.compiere.process.ImportValidator</c>.
/// </summary>
public interface ImportValidator
{
    /// <summary>Timing: before validate.</summary>
    public const int TIMING_BEFORE_VALIDATE = 10;

    /// <summary>Timing: after validate.</summary>
    public const int TIMING_AFTER_VALIDATE = 20;

    /// <summary>Timing: before import.</summary>
    public const int TIMING_BEFORE_IMPORT = 30;

    /// <summary>Timing: after import.</summary>
    public const int TIMING_AFTER_IMPORT = 40;

    /// <summary>Validates an import at the given timing.</summary>
    void Validate(ImportProcess process, object? importModel, object? targetModel, int timing);
}
