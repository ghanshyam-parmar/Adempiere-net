namespace Compiere.Process;

/// <summary>
/// Import process contract.
/// Port of <c>org.compiere.process.ImportProcess</c>.
/// </summary>
public interface ImportProcess
{
    /// <summary>The table being imported into.</summary>
    string? GetImportTableName();

    /// <summary>The where clause of the import.</summary>
    string? GetWhereClause();

    /// <summary>The context.</summary>
    IDictionary<string, object?> GetCtx();

    /// <summary>The transaction name.</summary>
    string? Get_TrxName();

    /// <summary>The process info.</summary>
    ProcessInfo GetProcessInfo();
}
