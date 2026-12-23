namespace Compiere.Util;

/// <summary>
/// Value object describing a database savepoint.
/// Port of <c>org.compiere.util.SavepointVO</c>.
/// </summary>
/// <remarks>
/// Java implements <c>java.sql.Savepoint</c>; ADO.NET has no named savepoints (only <c>DbTransaction.Save</c> with an
/// arbitrary name), so the port keeps the same immutable pair of id and name.
/// </remarks>
public class SavepointVO
{
    private readonly int savePointId = -1;
    private readonly string? savePointName;

    /// <summary>Creates the value object from a transaction savepoint name.</summary>
    public SavepointVO(System.Data.Common.DbTransaction? transaction, string? savePointName = null)
    {
        _ = transaction;
        this.savePointName = savePointName;
    }

    /// <summary>The savepoint id.</summary>
    public int GetSavepointId() => savePointId;

    /// <summary>The savepoint name.</summary>
    public string? GetSavepointName() => savePointName;
}
