using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Eevolution.Process;

/// <summary>
/// Generate Surrogate Key UUID for all tables.
/// Port of <c>org.eevolution.process.GenerateSurrogateKeys</c> (167 Java lines); Java package
/// <c>org.eevolution.process</c> → C# namespace <c>Adempiere.Eevolution.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para>Companion of the already-ported generated abstract <c>GenerateSurrogateKeysAbstract</c> (its
/// <c>prepare()</c> override only delegates to <c>super.prepare()</c>).</para>
/// <para>Line-for-line port: the same <c>doIt()</c> (table list, add-column pass, conditional UUID pass, <c>@Ok@</c>),
/// the same <c>addColumn()</c> with its three sequential transactions and the same element/column create-or-update
/// branches, the same <c>generateUUIDByTable()</c> UPDATE, and the same <c>getTableList()</c> where-clause/order-by
/// query, plus the same public static <c>getElement()</c> lookup.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.util.concurrent.atomic.AtomicInteger</c> (used only because Java lambdas cannot capture a mutable
/// local) → plain captured <see cref="int"/> locals: the two ids are written in one <c>Trx.Run</c> callback and read in
/// the next, exactly as the Java <c>AtomicInteger.set/get</c> pairs do; the callbacks run in sequence, so no atomicity
/// is lost.</item>
/// <item><c>Trx.run(TrxRunnable)</c> → <see cref="Trx.Run(Action{string})"/>; the <c>trxName</c> argument keeps its Java
/// meaning.</item>
/// <item><c>MTable.getAD_Table_ID()</c> → <see cref="PO.GetID"/> (<c>MTable</c> is PO-based, so its own identity is the
/// AD_Table_ID); <c>MTable.COLUMNNAME_AD_Table_ID</c> (a Java generated constant) → the same constant from the ported
/// generated <c>X_AD_Table</c>.</item>
/// <item><c>MColumn.setXxx(...)</c>: the ported <c>MColumn</c> is PO-based and exposes no generated typed setters, so the
/// same columns are set through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> on the same instance using the
/// <c>X_AD_Column.COLUMNNAME_*</c> constants (house rule: <c>MColumn</c> PO-based, no cross-instance
/// <c>Set_ValueNoCheck</c>); <c>column.getAD_Column_ID()</c> → <see cref="PO.GetID"/>.</item>
/// <item><c>org.jfree.util.Log.info</c> (the JFreeChart logger) → the inherited <see cref="SvrProcess"/> logger
/// <c>log.Info</c>, which is what every other ported process uses for plain informational logging.</item>
/// <item><b>Documented gap</b>: <c>column.syncDatabase()</c> cannot be ported - the C# <c>MColumn</c> explicitly defers
/// its DDL/synchronisation helpers (<c>SynchronizeAllTablesAndColumns</c>, <c>PackInHandler</c>, <c>MMigration</c> and
/// <c>MMigrationStep</c> already log the same skip), so the call is replaced with a warning that names the skipped
/// method; the dictionary row is still created/updated exactly as Java does.</item>
/// <item><c>StringBuilder</c> for the where clause kept (Java uses <c>java.lang.StringBuilder</c>), and a local
/// <c>const string</c> keeps Java's <c>final String whereClause</c> in <c>getElement</c>.</item>
/// <item><c>DisplayType.String</c> → <see cref="DisplayType.StringType"/> (the port renamed the Java constant to avoid
/// colliding with <see cref="string"/>); <c>Query.setParameters(List)</c> → the port's
/// <see cref="Query.SetParameters(object?[])"/> spread; <c>firstOnly()</c> → <see cref="Query.First{T}()"/>;
/// <c>list()</c> → <see cref="Query.List{T}()"/>.</item>
/// <item><c>addLog(...)</c> → <see cref="SvrProcess.AddLog(string?)"/>; <c>DB.executeUpdate(sql, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with the same trx name; <c>Env.getCtx()</c>
/// → <see cref="Env.GetCtx"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// </list>
/// </remarks>
public class GenerateSurrogateKeys : GenerateSurrogateKeysAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var tableList = GetTableList(Get_TrxName());
        // Add columns
        foreach (var table in tableList.Where(table => table != null))
        {
            AddColumn(table.GetID());
        }

        // Generate Surrogate Keys
        if (IsGenerateUUIDforallrecords())
        {
            foreach (var table in tableList.Where(table => table != null))
            {
                GenerateUUIDByTable(table.GetTableName());
            }
        }

        return "@Ok@";
    }

    /// <summary>
    /// Creates (or refreshes) the <c>UUID</c> element and column of one table.
    /// </summary>
    /// <param name="tableId">AD_Table_ID of the table to extend.</param>
    private void AddColumn(int tableId)
    {
        try
        {
            //System.out.println("Processing Add Column UUID in tables");
            log.Info("Procesing Add Column UUID in tables");
            var elementId = 0;
            var columnId = 0;
            Trx.Run(trxName =>
            {
                var element = GetElement("UUID", trxName);
                if (element is null)
                {
                    element = new M_Element(Env.GetCtx(), 0, trxName);
                    element.ColumnName = "UUID";
                    element.PrintName = "UUID";
                    element.Name = "Immutable Universally Unique Identifier";
                    element.Description = "Immutable Universally Unique Identifier";
                    element.Help =
                        "\"A surrogate key in a database is a unique identifier for either an entity in the modeled world or an object in the database. The surrogate key is not derived from application data, unlike a natural (or business) key which is derived from application data. \" , According to Wikipedia http://en.wikipedia.org/wiki/Surrogate_key";
                    element.EntityType = "D";
                    element.SaveEx();
                    elementId = element.GetID();
                }
                else
                {
                    elementId = element.AD_Element_ID;
                }
            });

            Trx.Run(trxName =>
            {
                var table = MTable.Get(Env.GetCtx(), tableId)!;
                log.Info("Table Name: " + table.GetTableName() + " ...");
                var element = new M_Element(Env.GetCtx(), elementId, trxName);
                var column = table.GetColumn("UUID");
                if (column is null)
                {
                    column = new MColumn(Env.GetCtx(), 0, trxName);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_Name, element.Name);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_AD_Table_ID, table.GetID());
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_AD_Element_ID, element.AD_Element_ID);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_Name, element.Name);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_ColumnName, element.ColumnName);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_EntityType, element.EntityType);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_IsActive, "Y");
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_AD_Reference_ID, DisplayType.StringType);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_FieldLength, 36);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_EntityType, "D");
                    column.SaveEx();
                    columnId = column.GetID();
                }
                else
                {
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_AD_Element_ID, element.AD_Element_ID);
                    column.Set_ValueOfColumn(X_AD_Column.COLUMNNAME_FieldLength, 36);
                    column.SaveEx();
                    columnId = column.GetID();
                }
            });

            Trx.Run(trxName =>
            {
                var column = new MColumn(Env.GetCtx(), columnId, trxName);
                if (column != null && column.GetID() > 0)
                {
                    // Gap: MColumn.syncDatabase() is not ported (the C# MColumn defers the DDL/synchronisation helpers).
                    log.Warning("SyncDatabase skipped (MColumn.syncDatabase is not ported): " + column.GetColumnName());
                }
            });
        }
        catch (Exception e)
        {
            AddLog(e.Message);
        }
    }

    /// <summary>
    /// Generate UUID for Table.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    private void GenerateUUIDByTable(string? tableName)
    {
        var updated = DB.ExecuteUpdate(
            "UPDATE " + tableName + " SET UUID = getUUID() WHERE UUID IS NULL",
            parameters: null,
            trxName: Get_TrxName());
        AddLog(tableName + " @Updated@: " + updated);
    }

    /// <summary>
    /// Get Table List.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>Tables to process.</returns>
    private List<MTable> GetTableList(string? trxName)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder(MTable.COLUMNNAME_IsView + "=?");
        parameters.Add("N");
        if (GetTableId() > 0)
        {
            whereClause.Append(" AND ").Append(X_AD_Table.COLUMNNAME_AD_Table_ID).Append(" = ? ");
            parameters.Add(GetTableId());
        }

        return new Query(Env.GetCtx(), MTable.Table_Name, whereClause.ToString(), trxName)
            .SetOnlyActiveRecords(true)
            .SetParameters([.. parameters])
            .SetOrderBy(MTable.COLUMNNAME_TableName)
            .List<MTable>();
    }

    /// <summary>
    /// Returns the element with column name <paramref name="name"/>.
    /// </summary>
    /// <param name="name">Column name.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The element, or <see langword="null"/>.</returns>
    public static M_Element? GetElement(string name, string? trxName)
    {
        const string whereClause = I_AD_Element.COLUMNNAME_ColumnName + "=?";
        return new Query(Env.GetCtx(), I_AD_Element.Table_Name, whereClause, trxName)
            .SetParameters(name)
            .First<M_Element>();
    }
}
