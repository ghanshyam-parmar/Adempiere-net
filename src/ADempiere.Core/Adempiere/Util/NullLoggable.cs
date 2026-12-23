namespace Adempiere.Util;

/// <summary>
/// An <see cref="ILoggable"/> that discards every message.
/// Port of <c>org.adempiere.util.NullLoggable</c>.
/// </summary>
public sealed class NullLoggable : ILoggable
{
    /// <summary>The shared no-op instance (Java's public static <c>instance</c> field).</summary>
    public static readonly NullLoggable Instance = new();

    private NullLoggable()
    {
    }

    /// <inheritdoc />
    public void AddLog(string? msg)
    {
        // nothing
    }
}
