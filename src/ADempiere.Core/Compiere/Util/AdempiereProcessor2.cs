namespace Compiere.Util;

/// <summary>Extended processor behaviour (ignoring the processing time window).</summary>
/// <remarks>Port of <c>org.compiere.model.AdempiereProcessor2</c>.</remarks>
public interface AdempiereProcessor2
{
    /// <summary>Whether processing time is ignored.</summary>
    bool IsIgnoreProcessingTime();
}
