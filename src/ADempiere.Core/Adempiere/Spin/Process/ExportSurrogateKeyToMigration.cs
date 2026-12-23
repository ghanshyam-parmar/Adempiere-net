using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Export Surrogate Key To Migration.
/// Port of <c>org.spin.process.ExportSurrogateKeyToMigration</c> (219 lines) and of its generated parent
/// <c>org.spin.process.ExportSurrogateKeyToMigrationAbstract</c> (97 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.List</c> → <see cref="List{T}"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>Env.NL</c> → <see cref="Env.NL"/>; <c>Arrays.asList(...).forEach</c> → a
/// <c>foreach</c> with the same order of effects; <c>preparedStatement/ResultSet</c> → <see cref="DB.PrepareStatement"/>
/// / <see cref="System.Data.Common.DbDataReader"/>.</para>
/// <para>Substitutions for classes that are not on disk:</para>
/// <list type="bullet">
/// <item><c>ExportSurrogateKeyToMigrationAbstract</c> is not ported. Its generated parameter names and the three
/// values read by <see cref="Prepare"/> are reduced to the private fields/getters used by this process; the setters and
/// the unused process id/value/name accessors are not carried (the same reduction the port uses for other generated
/// parents).</item>
/// <item><c>MMigration</c> is not ported: the migration header is the generated <see cref="X_AD_Migration"/> row (the
/// same substitution the ported <see cref="MMigrationStep"/> documents). Its <c>STATUSCODE_Applied</c>/<c>APPLY_Rollback</c>
/// constants live on <see cref="MMigrationStep"/> (same reference lists and values, <c>"A"</c>/<c>"R"</c>), so they are
/// read from there; <c>setName</c>/<c>setEntityType</c>/<c>setSeqNo</c>/<c>setStatusCode</c>/<c>setApply</c> are the
/// generated column properties.</item>
/// <item><c>DB.getValueNamePairs(sql, optional, params)</c> is not ported on <see cref="DB"/>; the equivalent is
/// reproduced in <see cref="GetValueNamePairs"/> (prepared statement over the same SQL, first two columns as
/// <see cref="ValueNamePair"/>, with the optional empty entry, as Java's method does).</item>
/// <item><c>MTable.isIgnoreMigration()</c>: the ported <see cref="MTable"/> extends <see cref="PO"/> rather than the
/// generated row, so the flag is read with <see cref="PO.Get_ValueAsBoolean"/> over
/// <see cref="I_AD_Table.COLUMNNAME_IsIgnoreMigration"/> (the Java generated accessor reads the same column).</item>
/// <item>The <c>COLUMNNAME_*</c> constants are read from the generated <see cref="I_AD_Table"/>/
/// <see cref="I_AD_MigrationStep"/> interfaces, exactly as the Java source references them.</item>
/// <item><c>MMigrationStep.setStepType</c>/<c>setStatusCode</c>: the generated C# row emits those two columns
/// getter-only, so they are written with the public <see cref="PO.Set_ValueOfColumn"/> (the Java <c>set_Value</c>
/// equivalent already used by the ported migration classes); the remaining columns are generated properties.</item>
/// </list>
/// </remarks>
public class ExportSurrogateKeyToMigration : SvrProcess
{
    /// <summary>Parameter Name for Table.</summary>
    private const string AD_TABLE_ID = "AD_Table_ID";

    /// <summary>Parameter Name for Entity Type.</summary>
    private const string ENTITYTYPE = "EntityType";

    /// <summary>Parameter Name for Only UUID Missing.</summary>
    private const string ISONLYUUIDMISSING = "IsOnlyUUIDMissing";

    /// <summary>Parameter Value for Table.</summary>
    private int tableId;

    /// <summary>Parameter Value for Entity Type.</summary>
    private string? entityType;

    /// <summary>Parameter Value for Only UUID Missing.</summary>
    private bool isOnlyUUIDMissing;

    /// <summary>Update List.</summary>
    private List<string> updateList = [];

    /// <summary>Roll back List.</summary>
    private List<string> rollbackList = [];

    /// <summary>Current Migration.</summary>
    private X_AD_Migration? migration;

    /// <summary>Sequence.</summary>
    private int sequence = 10;

    /// <summary>Generated.</summary>
    private long generated;

    /// <summary>Entity Type Where clause.</summary>
    private string entityTypeWhereClause = "";

    /// <inheritdoc />
    protected override void Prepare()
    {
        tableId = GetParameterAsInt(AD_TABLE_ID);
        entityType = GetParameterAsString(ENTITYTYPE);
        isOnlyUUIDMissing = GetParameterAsBoolean(ISONLYUUIDMISSING);
    }

    /// <summary>Getter Parameter Value for Table.</summary>
    private int GetTableId() => tableId;

    /// <summary>Getter Parameter Value for Entity Type.</summary>
    private string? GetEntityType() => entityType;

    /// <summary>Getter Parameter Value for Only UUID Missing.</summary>
    private bool IsOnlyUUIDMissing() => isOnlyUUIDMissing;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var tableList = GetTableList(Get_TrxName());
        //	Add columns
        foreach (var table in tableList)
        {
            if (table is null)
            {
                continue;
            }
            if (table.GetTableName()!.EndsWith("_Trl", StringComparison.Ordinal))
            {
                continue;
            }
            if (table.GetColumn(I_AD_Table.COLUMNNAME_UUID) is null)
            {
                continue;
            }
            if (table.GetColumn(I_AD_Table.COLUMNNAME_AD_Client_ID) is null)
            {
                continue;
            }
            if (table.Get_ValueAsBoolean(I_AD_Table.COLUMNNAME_IsIgnoreMigration))
            {
                continue;
            }
            AddTableToUpdate(table.GetTableName()!);
        }
        if (migration is not null)
        {
            return "@AD_Migration_ID@: " + migration.SeqNo + " - " + migration.Name + " (" + generated + ")";
        }
        return "@Created@: " + generated;
    }

    /// <summary>Adds the collected statements as migration steps.</summary>
    private void AddMigration()
    {
        var updateBuffer = new StringBuilder();
        var rollbackBuffer = new StringBuilder();
        if (updateList.Count == 0)
        {
            return;
        }
        //	Create new Migration
        CreateMigration();
        //	Add Steps
        var sqlColumn = MTable.Get(GetCtx(), I_AD_MigrationStep.Table_Name)!
            .GetColumn(I_AD_MigrationStep.COLUMNNAME_SQLStatement)!;
        //	Get length
        var length = sqlColumn.GetFieldLength();
        for (var i = 0; i < updateList.Count; i++)
        {
            if (updateBuffer.Length >= (length - 200))
            {
                AddStep(updateBuffer.ToString(), rollbackBuffer.ToString());
                updateBuffer = new StringBuilder();
                rollbackBuffer = new StringBuilder();
            }
            //
            if (updateBuffer.Length > 0)
            {
                updateBuffer.Append(Env.NL);
                rollbackBuffer.Append(Env.NL);
            }
            //
            updateBuffer.Append(updateList[i]);
            rollbackBuffer.Append(rollbackList[i]);
        }
        //	For Last
        if (updateBuffer.Length > 0)
        {
            AddStep(updateBuffer.ToString(), rollbackBuffer.ToString());
        }
        //	Clear list
        generated += updateList.Count;
        updateList = [];
        rollbackList = [];
    }

    /// <summary>
    /// Add Step.
    /// </summary>
    /// <param name="updateStatement">Update statement.</param>
    /// <param name="rollbackStatement">Rollback statement.</param>
    private void AddStep(string updateStatement, string rollbackStatement)
    {
        var step = new MMigrationStep(migration!);
        step.Set_TrxName(Get_TrxName());
        step.Set_ValueOfColumn(X_AD_MigrationStep.COLUMNNAME_StepType, MMigrationStep.STEPTYPE_SQLStatement);
        step.DBType = MMigrationStep.DBTYPE_AllDatabaseTypes;
        step.Set_ValueOfColumn(X_AD_MigrationStep.COLUMNNAME_StatusCode, MMigrationStep.STATUSCODE_Applied);
        step.Apply = MMigrationStep.APPLY_Rollback;
        step.SeqNo = sequence;
        //	Add statements
        step.SQLStatement = updateStatement;
        step.RollbackStatement = rollbackStatement;
        step.SaveEx();
        sequence += 10;
    }

    /// <summary>
    /// Create Migration header.
    /// </summary>
    private void CreateMigration()
    {
        if (migration is not null)
        {
            return;
        }
        migration = new X_AD_Migration(GetCtx(), 0, null);
        migration.Name = MSysConfig.GetValue("DICTIONARY_ID_COMMENTS");
        var dict = Ini.IsPropertyBool(Ini.P_ADEMPIERESYS);
        migration.EntityType = dict ? "D" : "U";
        var sql = "SELECT max(SeqNo)+10 FROM AD_Migration";
        var seqNo = DB.GetSQLValue(null, sql);
        migration.SeqNo = seqNo;
        migration.StatusCode = MMigrationStep.STATUSCODE_Applied;
        migration.Apply = MMigrationStep.APPLY_Rollback;
        migration.SaveEx();
        AddLog(migration.AD_Migration_ID, null, null, "Ok");
    }

    /// <summary>
    /// Add table to update.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    private void AddTableToUpdate(string tableName)
    {
        var keyColumnNames = new StringBuilder();
        var uuidKey = I_AD_Table.COLUMNNAME_UUID;
        var uuidWhereClause = uuidKey + " IS NOT NULL";
        if (IsOnlyUUIDMissing())
        {
            uuidKey = "getUUID()";
            uuidWhereClause = I_AD_Table.COLUMNNAME_UUID + " IS NULL";
        }
        var table = MTable.Get(GetCtx(), tableName)!;
        //	Validate multiple key
        var keyColumn = table.GetKeyColumns();
        if (keyColumn is not null)
        {
            foreach (var columnName in keyColumn)
            {
                if (keyColumnNames.Length > 0)
                {
                    keyColumnNames.Append(" || ' AND ' || ");
                }
                keyColumnNames.Append("'").Append(columnName).Append(" = ' || ").Append(columnName);
            }
        }
        //	Only for key columns
        if (keyColumnNames.Length > 0)
        {
            var parameters = new List<object?> { GetAD_Client_ID() };
            //	Get
            var uuidValuesPair = GetValueNamePairs(
                "SELECT " + keyColumnNames + ", " + uuidKey + " FROM " + tableName + " WHERE AD_Client_ID = ? AND "
                + uuidWhereClause + entityTypeWhereClause, false, parameters);
            //	Get all UUID
            foreach (var value in uuidValuesPair)
            {
                updateList.Add("UPDATE " + tableName + " SET " + I_AD_Table.COLUMNNAME_UUID + " = '" + value.Name
                               + "' WHERE " + value.Value + ";");
                rollbackList.Add("UPDATE " + tableName + " SET " + I_AD_Table.COLUMNNAME_UUID + " = NULL WHERE "
                                 + value.Value + ";");
            }
            //	Add
            AddMigration();
        }
    }

    /// <summary>
    /// Get Table List.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The tables to export.</returns>
    private List<MTable> GetTableList(string? trxName)
    {
        var parameters = new List<object?>();
        var whereClause = new StringBuilder(MTable.COLUMNNAME_IsView + "=?");
        parameters.Add("N");
        if (GetTableId() > 0)
        {
            whereClause.Append(" AND ").Append(I_AD_Table.COLUMNNAME_AD_Table_ID).Append(" = ? ");
            parameters.Add(GetTableId());
        }
        //	Support to Entity Type
        if (!global::Compiere.Util.Util.IsEmpty(GetEntityType()))
        {
            whereClause.Append(" AND EXISTS(SELECT 1 FROM AD_Column c WHERE c.AD_Table_ID = AD_Table.AD_Table_ID AND c.ColumnName = ?)");
            parameters.Add(ENTITYTYPE);
            entityTypeWhereClause = " AND EntityType = '" + GetEntityType() + "'";
        }

        return new Query(Env.GetCtx(), MTable.Table_Name, whereClause.ToString(), trxName)
            .SetOnlyActiveRecords(true)
            .SetParameters([.. parameters])
            .SetOrderBy(MTable.COLUMNNAME_TableName)
            .List<MTable>();
    }

    /// <summary>
    /// Reproduces <c>DB.getValueNamePairs(sql, optional, params)</c> (not ported on <see cref="DB"/>).
    /// </summary>
    /// <param name="sql">SELECT value_column, name_column FROM ...</param>
    /// <param name="optional">Whether <see cref="ValueNamePair.EMPTY"/> is added.</param>
    /// <param name="parameters">Query parameters.</param>
    /// <returns>Array of <see cref="ValueNamePair"/>.</returns>
    /// <remarks>
    /// Java wraps a <c>SQLException</c> in <c>DBException</c>; the ported prepared statement propagates the provider
    /// exception instead.
    /// </remarks>
    private static ValueNamePair[] GetValueNamePairs(string sql, bool optional, IReadOnlyList<object?> parameters)
    {
        var list = new List<ValueNamePair>();
        if (optional)
        {
            list.Add(ValueNamePair.EMPTY);
        }
        using var preparedStatement = DB.PrepareStatement(sql, parameters, null);
        using var resultSet = preparedStatement.ExecuteReader();
        while (resultSet.Read())
        {
            list.Add(new ValueNamePair(
                resultSet.IsDBNull(0) ? null : resultSet.GetString(0),
                resultSet.IsDBNull(1) ? null : resultSet.GetString(1)));
        }
        return [.. list];
    }
}
