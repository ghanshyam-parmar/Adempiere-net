namespace Compiere.Db;

/// <summary>
/// Marker interface for the connection-dialog resource bundles.
/// Stands in for Java's <c>java.util.ListResourceBundle</c> extension used by the <c>DBRes*</c> classes.
/// </summary>
public interface IDbRes
{
    /// <summary>The key/value pairs of the bundle.</summary>
    string[,] GetContents();
}
