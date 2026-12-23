using Compiere.Model;
using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// Describes the deletion of the entities linked to a record (mandatory links are deleted, optional ones nulled).
/// Port of <c>org.compiere.util.DeleteEntitiesModel</c>.
/// </summary>
public class DeleteEntitiesModel
{
    private bool isMandatoryLink;
    private int clientId;
    private int tableId;
    private int parentTableId = 0;
    private int count;
    private string? tableName;
    private string? keyColumn = null;
    private string? joinColumn;
    private string? parentTableName = null;
    private string? parentColumn = null;
    private string? whereClause;

    /// <summary>Creates an empty model.</summary>
    public DeleteEntitiesModel()
    {
        count = -1;
    }

    /// <summary>Creates the model for a table.</summary>
    public DeleteEntitiesModel(int clientId, int tableId)
    {
        if (tableId > 0)
        {
            var table = MTable.Get(Env.GetCtx(), tableId);
            this.clientId = clientId;
            this.tableId = tableId;
            this.tableName = table?.GetTableName();
            this.isMandatoryLink = true;
            var keyColumns = table?.GetKeyColumns();
            this.joinColumn = keyColumns is { Length: > 0 } ? keyColumns[0] : "";
            CreateWhereClause(null);
        }

        count = -1;
    }

    /// <summary>Creates the model for a child table.</summary>
    public DeleteEntitiesModel(int clientId, int tableId, string? tableName, string? joinColumn, bool isMandatoryLink,
        DeleteEntitiesModel? parentNode)
    {
        this.clientId = clientId;
        this.tableId = tableId;
        this.tableName = tableName;
        this.joinColumn = joinColumn;
        this.isMandatoryLink = isMandatoryLink;
        CreateWhereClause(parentNode);
        count = -1;
    }

    /// <summary>Builds the WHERE clause, optionally scoped to a parent node.</summary>
    private void CreateWhereClause(DeleteEntitiesModel? parentNode)
    {
        if (parentNode is not null)
        {
            whereClause = "EXISTS (SELECT 1 FROM " + parentNode.GetTableName()
                          + " WHERE " + parentNode.GetTableName() + "." + parentNode.GetTableName() + "_ID"
                          + " = " + GetTableName() + "." + GetJoinColumn() + " AND "
                          + parentNode.GetWhereClause() + ") ";
        }
        else
        {
            // Add client criteria.
            whereClause = GetTableName() + ".AD_Client_ID = " + GetClientId();

            // For users, exclude business partners that are employees or sales reps.
            if (GetTableName() == "AD_User")
            {
                AppendWhereClause("NOT EXISTS (SELECT 1 FROM C_BPartner bp "
                                  + "WHERE AD_User.Link_BPartner_ID = bp.C_BPartner_ID "
                                  + "AND (bp.IsEmployee='Y' OR bp.IsSalesRep='Y'))");
            }
        }
    }

    /// <summary>Appends an additional condition to the WHERE clause.</summary>
    public void AppendWhereClause(string? condition)
    {
        if (condition is null)
        {
            return;
        }

        whereClause = whereClause + " AND " + condition;
    }

    /// <summary>The client.</summary>
    public int GetClientId() => clientId;

    /// <summary>The table ID.</summary>
    public int GetTableId() => tableId;

    /// <summary>The table name.</summary>
    public string? GetTableName() => tableName;

    /// <summary>The key column.</summary>
    public string? GetKeyColumn() => keyColumn;

    /// <summary>The join column.</summary>
    public string? GetJoinColumn() => joinColumn;

    /// <summary>The parent table name.</summary>
    public string? GetParentTableName() => parentTableName;

    /// <summary>The parent table ID.</summary>
    public int GetParentTableId() => parentTableId;

    /// <summary>The parent column.</summary>
    public string? GetParentColumn() => parentColumn;

    /// <summary>The WHERE clause.</summary>
    public string? GetWhereClause() => whereClause;

    /// <summary>Whether the link is mandatory (delete instead of null).</summary>
    public bool IsMandatoryLink() => isMandatoryLink;

    /// <summary>The key column name of the table.</summary>
    public string GetKeyColumnForTable() => tableName + "_ID";

    /// <summary>The number of affected records (cached).</summary>
    public int GetCount()
    {
        if (count == -1)
        {
            count = DB.GetSQLValue(null, "SELECT COUNT(*) FROM " + tableName + " WHERE " + whereClause);
        }

        return count;
    }

    /// <summary>Deletes (mandatory) or nulls (optional) the linked records.</summary>
    public int Delete(Trx trx)
    {
        string sql;
        if (isMandatoryLink)
        {
            sql = "DELETE FROM " + tableName + " WHERE " + whereClause;
        }
        else
        {
            sql = "UPDATE " + tableName + " SET " + joinColumn + " = NULL WHERE " + whereClause;
        }

        return DB.ExecuteUpdateEx(sql, parameters: null, trx.TrxName);
    }

    /// <inheritdoc />
    public override string ToString()
        => (tableName ?? "") + (joinColumn is null ? "" : "." + joinColumn) + " (" + GetCount() + ")";

    /// <inheritdoc />
    public override int GetHashCode() => 31 + (tableName?.GetHashCode() ?? 0);

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj is not DeleteEntitiesModel other)
        {
            return false;
        }

        return string.Equals(tableName, other.tableName, StringComparison.Ordinal);
    }
}
