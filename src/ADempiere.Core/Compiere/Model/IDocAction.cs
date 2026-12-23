namespace Compiere.Model;

/// <summary>
/// Document action helper contract (line table and amount column of a document type).
/// Port of <c>org.compiere.model.IDocAction</c>.
/// </summary>
public interface IDocAction
{
    /// <summary>The line table name.</summary>
    string? GetLineTableName();

    /// <summary>The amount column name.</summary>
    string? GetAmtColumnName();
}
