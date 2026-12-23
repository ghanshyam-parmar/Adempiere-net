using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// Resolves which columns of a (access) table reference other tables, and their column IDs.
/// Port of <c>org.compiere.util.DependentRecordAccess</c>.
/// </summary>
public class DependentRecordAccess
{
    private readonly IDictionary<string, object?> context;
    private readonly Dictionary<string, List<KeyNamePair>> referencedColumnsMap = [];

    /// <summary>Creates the resolver for a context.</summary>
    public DependentRecordAccess(IDictionary<string, object?> context)
    {
        this.context = context;
    }

    /// <summary>Loads (once) the referenced tables of an access table.</summary>
    private void LoadReferencedTables(string tableName)
    {
        if (referencedColumnsMap.ContainsKey(tableName))
        {
            return;
        }

        var referencedColumns = new List<KeyNamePair>();
        const string WhereClause = "AD_Column.ColumnSQL IS NULL "
                                   + "AND EXISTS(SELECT 1 FROM AD_Column c "
                                   + " LEFT JOIN AD_Ref_Table rt ON(rt.AD_Reference_ID = c.AD_Reference_Value_ID) "
                                   + " LEFT JOIN AD_Column rc ON(rc.AD_Column_ID = rt.AD_Key) "
                                   + " LEFT JOIN AD_Table rrt ON(rrt.TableName || '_ID' = c.ColumnName) "
                                   + " LEFT JOIN AD_Column dtc ON(dtc.AD_Table_ID = COALESCE(rrt.AD_Table_ID, rc.AD_Table_ID) AND dtc.ColumnSQL IS NULL) "
                                   + " LEFT JOIN AD_Ref_Table rrrt ON(rrrt.AD_Reference_ID = dtc.AD_Reference_Value_ID) "
                                   + " LEFT JOIN AD_Column rrc ON(rrc.AD_Column_ID = rrrt.AD_Key) "
                                   + " LEFT JOIN AD_Table errt ON(errt.TableName || '_ID' = dtc.ColumnName) "
                                   + " WHERE c.AD_Column_ID = AD_Column.AD_Column_ID "
                                   + " AND (errt.TableName = ? OR errt.AD_Table_ID = ?)"
                                   + ") "
                                   + "AND EXISTS(SELECT 1 FROM AD_Table t "
                                   + " WHERE t.AD_Table_ID = AD_Column.AD_Table_ID"
                                   + " AND t.TableName || '_ID' <> AD_Column.ColumnName"
                                   + " AND ? || '_ID' <> AD_Column.ColumnName)";

        foreach (var columnId in new Query(context, I_AD_Column.Table_Name, WhereClause, null)
                     .SetParameters(tableName, MTable.GetTableID(tableName), tableName)
                     .GetIDsAsList())
        {
            var column = MColumn.Get(context, columnId);
            if (column is not null)
            {
                referencedColumns.Add(new KeyNamePair(column.GetID(),
                    MTable.GetTableName(context, column.Get_ValueAsInt(column.GetColumnIndex("AD_Table_ID"))) ?? ""));
            }
        }

        // Put values.
        referencedColumnsMap[tableName] = referencedColumns;
    }

    /// <summary>Whether the access table references the given table.</summary>
    public bool IsMatchedForTable(string accessTableName, string tableName)
    {
        LoadReferencedTables(accessTableName);
        if (!referencedColumnsMap.TryGetValue(accessTableName, out var columns))
        {
            return false;
        }

        return columns.Any(column => column.Name == tableName);
    }

    /// <summary>The column IDs of the access table that reference the given table, or <see langword="null"/>.</summary>
    public List<int>? GetColumnIds(string accessTableName, string tableName)
    {
        LoadReferencedTables(accessTableName);
        if (!referencedColumnsMap.TryGetValue(accessTableName, out var columns))
        {
            return null;
        }

        return [.. columns.Where(column => column.Name == tableName).Select(column => column.Key)];
    }
}
