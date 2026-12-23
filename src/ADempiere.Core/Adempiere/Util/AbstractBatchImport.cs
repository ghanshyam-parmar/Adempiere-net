namespace Adempiere.Util;

/// <summary>
/// Base class for the pluggable batch import of data files (issue 1295).
/// Port of <c>org.adempiere.util.AbstractBatchImport</c>.
/// </summary>
public abstract class AbstractBatchImport
{
    /// <summary>
    /// Tests the connection.
    /// </summary>
    /// <returns><see langword="null"/> when the connection is fine, otherwise the error message.</returns>
    /// <remarks>The Java method is spelled <c>testConnetion</c>; the port fixes the typo.</remarks>
    public abstract string? TestConnection();

    /// <summary>Returns the imported data as a list of strings.</summary>
    public abstract IList<string>? GetData();
}
