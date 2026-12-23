namespace Compiere.Util;

/// <summary>
/// Callback over a data reader.
/// Port of <c>org.compiere.util.ResultSetRunnable</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java's <c>default void apply(ResultSet)</c> forwarding to <c>run</c> becomes the interface's
/// default method <see cref="Apply"/> over <see cref="System.Data.Common.DbDataReader"/>.
/// </remarks>
/// <typeparam name="T">The reader type.</typeparam>
public interface ResultSetRunnable<T>
{
    /// <summary>Processes one reader.</summary>
    void Run(T resultSet);

    /// <summary>Applies the callback (Java's default method).</summary>
    void Apply(T resultSet) => Run(resultSet);
}
