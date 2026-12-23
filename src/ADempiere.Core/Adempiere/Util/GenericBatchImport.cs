namespace Adempiere.Util;

/// <summary>
/// A batch import that yields no data; used as a no-op placeholder.
/// Port of <c>org.adempiere.util.GenericBatchImport</c>.
/// </summary>
public class GenericBatchImport : AbstractBatchImport
{
    /// <summary>Creates the importer.</summary>
    /// <param name="ctx">ADempiere context; unused by this implementation (the Java original ignores it, too).</param>
    public GenericBatchImport(IDictionary<string, object?> ctx)
    {
        ArgumentNullException.ThrowIfNull(ctx);
    }

    /// <inheritdoc />
    public override string? TestConnection() => null;

    /// <inheritdoc />
    public override IList<string>? GetData() => null;
}
