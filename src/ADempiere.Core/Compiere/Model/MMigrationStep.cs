using System.Data.Common;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Migration step (apply/rollback of an application-dictionary or SQL migration step).
/// Port of <c>org.compiere.model.MMigrationStep</c>.
/// </summary>
/// <remarks>
/// <para><b>Absent classes and documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>MMigration</c> and <c>MMigrationData</c> are not ported. The step therefore stores its parent as the
/// generated <see cref="X_AD_Migration"/> row and its data as generated <see cref="X_AD_MigrationData"/> rows loaded
/// through <see cref="MTable.CreateQuery"/>; every <c>MMigrationData</c> accessor used by the Java code is reproduced
/// by <see cref="GetNewValue"/>, <see cref="GetOldValue"/>, <see cref="GetBackupValue"/>, <see cref="IsNewNull"/>,
/// <see cref="IsOldNull"/>, <see cref="IsBackupNull"/>, <see cref="IsDataActive"/> and
/// <see cref="GetColumnForData"/>.</item>
/// <item><c>MMigration.updateStatus()</c> has no port counterpart, so <see cref="UpdateParentStatus"/> reproduces the
/// Java algorithm (counts all/applied/failed steps and sets the parent status/apply flags) against the
/// <see cref="X_AD_Migration"/> row.</item>
/// <item><c>MMigration.syncColumn()</c> / <c>addColumnToList()</c> and <c>MColumn.syncDatabase()</c> /
/// <c>MColumn.isForSynchronizeColumn()</c> are not ported (the C# <c>MColumn</c> explicitly defers the DDL/sync
/// helpers). The calls are kept in place as commented log-only branches so the control flow stays line-for-line.</item>
/// <item><c>POInfo.removeFromCache(tableId)</c> → <see cref="POInfo.ResetPOInfoColumnList"/> (the port caches the
/// column list inside the table cache, so the reset drops and rebuilds it).</item>
/// <item><c>Env.setContext(ctx, key, value)</c> → direct writes/removals on the context dictionary (the ported
/// <c>Env</c> declares no <c>setContext</c>).</item>
/// <item><c>Env.parseVariable(defaultValue, po, trxName, false)</c> is not ported: the mandatory-column default is used
/// verbatim as the value (same substitution precedent as <c>MWFNextCondition</c>).</item>
/// <item><c>java.sql.Connection/Statement/executeBatch</c> → <see cref="DB.GetConnectionRW"/> /
/// <see cref="TransactionConnection.CreateCommand"/> with one <c>ExecuteNonQuery</c> per parsed statement. The
/// connection is committed through <see cref="TransactionConnection.Commit"/>; <c>setAutoCommit(false)</c> has no
/// equivalent because the ported connection is already transaction-managed.</item>
/// <item><c>org.w3c.dom</c> → <c>System.Xml</c> (<c>Document</c> → <see cref="XmlDocument"/>,
/// <c>Element</c> → <see cref="XmlElement"/>, <c>Node</c> → <see cref="XmlNode"/>,
/// <c>NodeList</c> → <see cref="XmlNodeList"/>).</item>
/// <item>The <c>ACTION_*</c>, <c>APPLY_*</c>, <c>DBTYPE_*</c>, <c>STATUSCODE_*</c> and <c>STEPTYPE_*</c> reference-list
/// constants live in Java's generated <c>X_AD_MigrationStep</c>; the C# generator omits them, so they are declared here
/// with the identical names and values (qualified uses such as <c>MMigrationStep.STEPTYPE_SQLStatement</c> keep
/// compiling). Exception: Java's <c>DBTYPE_MySQL</c> is not declared, because MySQL/MariaDB were dropped at the user's
/// request (Java supports them).</item>
/// <item><c>Record_ID</c> is generated as <see cref="string"/> in C# (Java: <c>int</c>); <see cref="GetRecordID"/>
/// bridges both ways.</item>
/// <item>Java's <c>apply()</c> is exposed as <see cref="ApplyStep"/> because the generated base already declares the
/// <c>Apply</c> column property.</item>
/// <item>Java's <c>toString()</c> dereferences the parent migration and therefore NPEs for a step that has no parent
/// row yet (which is exactly the state the <c>(MMigration)</c> constructor starts in). <see cref="ToString"/> emits
/// the description without the parent prefix in that state so construction and XML loading stay safe.</item>
/// <item><c>serialVersionUID</c> has no .NET counterpart and is omitted.</item>
/// </list>
/// </remarks>
public class MMigrationStep : X_AD_MigrationStep
{
    // ---------------------------------------------------------------- Java generated-constant mirror

    /// <summary>Action reference id.</summary>
    public const int ACTION_AD_Reference_ID = 53238;

    /// <summary>Insert action.</summary>
    public const string ACTION_Insert = "I";

    /// <summary>Delete action.</summary>
    public const string ACTION_Delete = "D";

    /// <summary>Update action.</summary>
    public const string ACTION_Update = "U";

    /// <summary>Apply reference id.</summary>
    public const int APPLY_AD_Reference_ID = 53312;

    /// <summary>Apply.</summary>
    public const string APPLY_Apply = "A";

    /// <summary>Rollback.</summary>
    public const string APPLY_Rollback = "R";

    /// <summary>Database type reference id.</summary>
    public const int DBTYPE_AD_Reference_ID = 50003;

    /// <summary>All database types.</summary>
    public const string DBTYPE_AllDatabaseTypes = "ALL";

    /// <summary>DB2.</summary>
    public const string DBTYPE_DB2 = "DB2";

    /// <summary>Firebird.</summary>
    public const string DBTYPE_Firebird = "Firebird";

    /// <summary>Oracle.</summary>
    public const string DBTYPE_Oracle = "Oracle";

    /// <summary>Postgres.</summary>
    public const string DBTYPE_Postgres = "Postgres";

    /// <summary>SQL Server.</summary>
    public const string DBTYPE_SQLServer = "SQL";

    /// <summary>Sybase.</summary>
    public const string DBTYPE_Sybase = "Sybase";

    /// <summary>Status code reference id.</summary>
    public const int STATUSCODE_AD_Reference_ID = 53311;

    /// <summary>Applied.</summary>
    public const string STATUSCODE_Applied = "A";

    /// <summary>Unapplied.</summary>
    public const string STATUSCODE_Unapplied = "U";

    /// <summary>Failed.</summary>
    public const string STATUSCODE_Failed = "F";

    /// <summary>Partially applied.</summary>
    public const string STATUSCODE_PartiallyApplied = "P";

    /// <summary>Step type reference id.</summary>
    public const int STEPTYPE_AD_Reference_ID = 53313;

    /// <summary>Application dictionary step.</summary>
    public const string STEPTYPE_ApplicationDictionary = "AD";

    /// <summary>SQL statement step.</summary>
    public const string STEPTYPE_SQLStatement = "SQL";

    // ---------------------------------------------------------------- state

    private List<X_AD_MigrationData> m_migrationData = [];
    private X_AD_Migration? parent;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MMigrationStep));

    private bool apply = true;

    /// <summary>Is all migration for apply.</summary>
    private bool isAllMigration;

    /// <summary>Loads a migration step by ID.</summary>
    public MMigrationStep(IDictionary<string, object?> ctx, int adMigrationStepId, string? trxName = null)
        : base(ctx, adMigrationStepId, trxName)
    {
        GetData();
    }

    /// <summary>Creates a migration step from the current reader row.</summary>
    public MMigrationStep(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        GetData();
    }

    /// <summary>Creates a step for a migration (MMigration is not ported; its generated row is used).</summary>
    public MMigrationStep(X_AD_Migration migration)
        : this(migration.GetCtx(), 0, migration.Get_TrxName())
    {
        Set_Value(COLUMNNAME_AD_Migration_ID, migration.AD_Migration_ID);
        parent = migration;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        // Java: MMigration parent = (MMigration) getAD_Migration(); return parent.toString() + ...; a step that is
        // still being constructed has no parent row yet, which would NPE in Java - the description is emitted without
        // the parent prefix instead so construction is safe (see remarks).
        var migration = GetAD_Migration();
        return (migration is null ? "Migration" : MigrationToString(migration))
               + "; Step: " + SeqNo + "; Type: " + StepType + ". ";
    }

    /// <summary>
    /// Create a PO migration step from a PO event. Called from PO saveNew(), saveUpdate(), delete().
    /// </summary>
    /// <param name="migration">migration</param>
    /// <param name="po">persistent object</param>
    /// <param name="info">PO info of the object</param>
    /// <param name="eventName">event (insert, update, delete)</param>
    public MMigrationStep(X_AD_Migration migration, PO po, POInfo info, string eventName)
        : this(po.GetCtx(), 0, po.Get_TrxName())
    {
        Set_Value(COLUMNNAME_AD_Migration_ID, migration.AD_Migration_ID);
        Set_TrxName(po.Get_TrxName());
        Set_Value(COLUMNNAME_StepType, STEPTYPE_ApplicationDictionary);
        Set_Value(COLUMNNAME_Action, eventName);
        Set_Value(COLUMNNAME_AD_Table_ID, po.Get_Table_ID());
        Set_Value(COLUMNNAME_Record_ID, po.GetID()); // In a multi-key table - this will be the one of the IDs.
        Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Applied);
        Set_Value(COLUMNNAME_Apply, APPLY_Rollback);

        var sql = "SELECT COALESCE(max(SeqNo),0) + 10 FROM AD_MigrationStep"
                  + " WHERE AD_Migration_ID = " + AD_Migration_ID;
        var seqNo = DB.GetSQLValue(Get_TrxName(), sql);
        SeqNo = seqNo;

        SaveEx(po.Get_TrxName());

        var size = po.GetColumnCount();
        for (var i = 0; i < size; i++)
        {
            var value = po.Get_Value(i);

            //  Determine if the column is one of several in a multi-key table.
            //  If so, all the keys and their values have to be saved in the
            //  newValue column regardless of whether they changed or not.
            var isMultiKeyColumn = false;
            if (po.GetKeyColumns().Length > 1)
            {
                foreach (var name in po.GetKeyColumns())
                {
                    if (name.Equals(info.GetColumnName(i), StringComparison.Ordinal))
                    {
                        isMultiKeyColumn = true;
                        break;
                    }
                }
            }

            if (!info.IsEncrypted(i)     // not encrypted
                && !info.IsVirtualColumn(i)) // no virtual column
            {
                var data = NewMigrationData();
                data.AD_Column_ID = info.GetColumn(i).AD_Column_ID;
                // reference data (old value) on delete/update
                if (eventName.Equals(ACTION_Delete, StringComparison.Ordinal)
                    || (eventName.Equals(ACTION_Update, StringComparison.Ordinal) && po.Is_ValueChanged(i)
                        || isMultiKeyColumn))
                {
                    if (po.Get_ValueOld(i) is null)
                    {
                        data.IsOldNull = "Y";
                    }
                    else
                    {
                        data.OldValue = po.Get_ValueOld(i)!.ToString();
                    }

                    data.SaveEx();
                }

                // save new value
                if (eventName.Equals(ACTION_Insert, StringComparison.Ordinal)
                    || (eventName.Equals(ACTION_Update, StringComparison.Ordinal) && po.Is_ValueChanged(i))
                    || isMultiKeyColumn)
                {
                    if (value is null && info.GetDefaultLogic(i) is not null && !info.IsColumnMandatory(i))
                    {
                        // Java: Object defaultValue = po.getDefaultValue(i). The ported PO has no defaultValue
                        // evaluation yet (see PO.LoadDefaults remarks), so the value is treated as absent.
                        object? defaultValue = null;
                        if (defaultValue is not null)
                        {
                            data.NewValue = defaultValue.ToString();
                        }
                        else
                        {
                            data.NewValue = null;
                        }
                    }
                    else if (value is null)
                    {
                        data.IsNewNull = "Y";
                    }
                    else
                    {
                        data.NewValue = value.ToString();
                    }

                    data.SaveEx();
                }
            }
        }
    }

    /// <summary>
    /// Apply or rollback the migration step. If the step has been applied and the action is "Rollback", then rollback
    /// the step. Otherwise, the step will be applied. For backwards compatibility, validation checking of ID columns is
    /// turned off. The parent status is updated following the action.
    /// </summary>
    /// <remarks>
    /// Java names this method <c>apply()</c>; the name <c>Apply</c> cannot be used in C# because the generated base
    /// class already declares the <c>Apply</c> column property, so the member is exposed as <c>ApplyStep</c>.
    /// </remarks>
    /// <returns>A string indicating the results of the action.</returns>
    public string ApplyStep()
    {
        // This function can be called by the migration window, step tab for both
        // rollback and apply.  Determine if we need to apply or rollback the step
        if (STATUSCODE_Applied.Equals(StatusCode)
            && APPLY_Rollback.Equals(Apply))
        {
            apply = false;
            return Rollback();
        }

        var retval = ToString();

        if (STATUSCODE_Applied.Equals(StatusCode))
        {
            if (!APPLY_Rollback.Equals(Apply))
            {
                // Fix the control - should read rollback.
                Set_Value(COLUMNNAME_Apply, APPLY_Rollback);
                SaveEx();
            }

            log.Log(LogLevel.Config, "Migration step already applied: " + this);
            return retval + "Already applied";
        }

        // Flag that a script is in progress to shut off some validation checks
        SetContextValue("MigrationStepApplyInProgress", "Y");

        log.Log(LogLevel.Config, "Applying migration step: " + ToString());

        if (STEPTYPE_SQLStatement.Equals(StepType))
        {
            retval += ApplySQL(!apply);
        }
        else if (STEPTYPE_ApplicationDictionary.Equals(StepType))
        {
            retval += ApplyPO();
        }
        else
        {
            Bailout("Unknown step type.");
        }

        // Unset flag that a script is in progress to shut off some validation checks
        SetContextValue("MigrationStepApplyInProgress", "");

        log.Log(LogLevel.Config, retval);
        UpdateParentStatus(GetParent());
        GetParent().Save();
        return retval;
    }

    /// <summary>Bailout.</summary>
    private void Bailout(string error) => Bailout(error, null);

    /// <summary>Bailout.</summary>
    private void Bailout(string error, Exception? e)
    {
        Set_Value(COLUMNNAME_ErrorMsg, error);
        Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Failed);
        Set_Value(COLUMNNAME_Apply, apply ? APPLY_Apply : APPLY_Rollback);
        SaveEx();

        if (apply)
        {
            SetContextValue("MigrationStepApplyInProgress", "");
        }
        else
        {
            SetContextValue("MigrationStepRollbackInProgress", "");
        }

        UpdateParentStatus(GetParent());
        GetParent().Save();

        log.Warning(ToString() + " " + ErrorMsg);
        if (e is not null)
        {
            throw new AdempiereException(ToString() + ErrorMsg, e);
        }

        throw new AdempiereException(ToString() + ErrorMsg);
    }

    /// <summary>Rollback.</summary>
    public string Rollback()
    {
        var retCode = ToString();

        if (!STATUSCODE_Applied.Equals(StatusCode))
        {
            return retCode + "Not applied, no rollback required";
        }

        // Flag that a script is in progress to shut off some validation checks
        SetContextValue("MigrationStepRollbackInProgress", "Y");

        log.Log(LogLevel.Config, "Rolling back migration step: " + this);

        if (STEPTYPE_SQLStatement.Equals(StepType))
        {
            retCode += ApplySQL(true);
        }
        else if (STEPTYPE_ApplicationDictionary.Equals(StepType))
        {
            retCode += RollbackPO();
        }
        else
        {
            Bailout("Unknown step type");
        }

        // Unset the Flag that a script is in progress to shut off some validation checks
        SetContextValue("MigrationStepRollbackInProgress", "");

        log.Log(LogLevel.Config, retCode);
        UpdateParentStatus(GetParent());
        GetParent().Save();
        return retCode;
    }

    /// <summary>Apply SQL.</summary>
    private string ApplySQL(bool rollback)
    {
        var sqlStatements = rollback ? RollbackStatement : SQLStatement;
        var isParse = true;

        // For backward compatibility, check if the parse column has been added by the migration yet.
        // The parse column was added to AD_MigrationStep just prior to release 3.8.0.
        if (GetColumnIndex(COLUMNNAME_Parse) >= 0)
        {
            isParse = "Y".Equals(Parse);
        }

        var ignore = string.IsNullOrEmpty(sqlStatements?.Trim())
                     || string.Equals(sqlStatements, ";", StringComparison.Ordinal);

        // Apply the sql if the database is supported.  Otherwise, mark the step
        // applied/rolled-back but take no action.
        if ((DBTYPE_AllDatabaseTypes.Equals(DBType)
             || (DB.IsOracle() && DBTYPE_Oracle.Equals(DBType))
             || (DB.IsPostgreSQL() && DBTYPE_Postgres.Equals(DBType)))
            && !ignore)
        {
            // Synchronize column first.
            // Java: getParent().syncColumn() - MMigration.syncColumn is not ported (see remarks).
            log.Log(LogLevel.Fine, "syncColumn skipped (MMigration.syncColumn is not ported)");

            var connection = DB.GetConnectionRW();
            try
            {
                // Java: conn.setAutoCommit(false) - the ported connection is already transaction-managed.
                // Java batches the parsed statements; the port executes them in order on the same connection.
                if (isParse)
                {
                    var tokens = sqlStatements!.Split(';');
                    foreach (var token in tokens)
                    {
                        var sql = token.Trim();
                        if (sql.Length > 0)
                        {
                            using var command = connection.CreateCommand(sql);
                            command.ExecuteNonQuery();
                        }
                    }
                }
                else
                {
                    // Don't parse.  Assume its a single statement.
                    using var command = connection.CreateCommand(sqlStatements!);
                    command.ExecuteNonQuery();
                }

                connection.Commit();
                Set_Value(COLUMNNAME_StatusCode, rollback ? STATUSCODE_Unapplied : STATUSCODE_Applied);
                Set_Value(COLUMNNAME_Apply, rollback ? APPLY_Apply : APPLY_Rollback);
                Set_Value(COLUMNNAME_ErrorMsg, null);
            }
            catch (DbException e)
            {
                // Try to close the connection.  If not failing on error and there are
                // many errors, we could be left with a lot of hanging connections.
                try
                {
                    connection.Rollback();
                }
                catch (Exception se)
                {
                    log.Log(LogLevel.Finest, se.Message, se); // all out of luck
                }

                var errorMsg = rollback ? "Rollback failed. " : "Application failed. ";
                // Java prepends the JDBC next-exception; DbException has no next-exception chain, so only the
                // current exception is reported.
                errorMsg += e.ToString();
                Set_Value(COLUMNNAME_ErrorMsg, errorMsg);

                Set_Value(COLUMNNAME_Apply, rollback ? APPLY_Rollback : APPLY_Apply);
                if (!rollback)
                {
                    Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Failed);
                }

                log.Severe(ToString() + " " + ErrorMsg);
                throw new AdempiereException(ToString() + " " + ErrorMsg, e);
            }
            finally
            {
                connection.Dispose();
                SaveEx(null);
            }
        }
        else
        {
            Set_Value(COLUMNNAME_StatusCode, rollback ? STATUSCODE_Unapplied : STATUSCODE_Applied);
            Set_Value(COLUMNNAME_Apply, rollback ? APPLY_Apply : APPLY_Rollback);
            Set_Value(COLUMNNAME_ErrorMsg, null);
            SaveEx(null);
        }

        return rollback ? "successfully rolled back" : "successfully applied";
    }

    /// <summary>Convert string representation to appropriate object type for column.</summary>
    private static object? StringToObject(MColumn column, string? value)
    {
        if (value is null)
        {
            return null;
        }

        if (DisplayType.IsText(column.GetAD_Reference_ID())
            || column.GetAD_Reference_ID() == DisplayType.List
            || "EntityType".Equals(column.GetColumnName(), StringComparison.Ordinal)
            || "AD_Language".Equals(column.GetColumnName(), StringComparison.Ordinal))
        {
            return value;
        }

        if (DisplayType.IsNumeric(column.GetAD_Reference_ID()))
        {
            return decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        if (DisplayType.IsID(column.GetAD_Reference_ID()))
        {
            return int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        if (DisplayType.YesNo == column.GetAD_Reference_ID())
        {
            return "true".Equals(value, StringComparison.OrdinalIgnoreCase);
        }

        if (DisplayType.Button == column.GetAD_Reference_ID() && column.GetAD_Reference_Value_ID() == 0)
        {
            return "true".Equals(value, StringComparison.OrdinalIgnoreCase) ? "Y" : "N";
        }

        if (DisplayType.Button == column.GetAD_Reference_ID() && column.GetAD_Reference_Value_ID() != 0)
        {
            return value;
        }

        if (DisplayType.IsDate(column.GetAD_Reference_ID()))
        {
            return DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        // Binary,  Radio, RowID, Image not supported
        return null;
    }

    /// <summary>Get PO from keys.</summary>
    private PO? GetPO(MTable table)
    {
        // Get PO from key or keys
        PO? po;
        if (table.IsSingleKey() && GetRecordID() > 0)
        {
            po = table.GetPO(GetRecordID(), Get_TrxName());
        }
        else
        {
            var where = new StringBuilder();
            var parameters = new List<object?>();
            var first = true;

            var keys = GetKeyData();
            foreach (var key in keys)
            {
                if (first)
                {
                    first = false;
                }
                else
                {
                    where.Append(" AND ");
                }

                var column = GetColumnForData(key);
                if (column is null)
                {
                    continue;
                }

                where.Append(column.GetColumnName()).Append(" = ? ");

                parameters.Add(StringToObject(column, GetNewValue(key)));
            }

            // Get PO from Query
            po = table.GetPO(where.ToString(), [.. parameters], Get_TrxName());
        }

        // Return PO
        return po;
    }

    /// <summary>Apply Migration.</summary>
    private string ApplyPO()
    {
        var syncColumnImmediately = false;
        if (AD_Table_ID == 0)
        {
            Bailout("No table defined");
        }

        try
        {
            var table = MTable.Get(GetCtx(), AD_Table_ID)!;
            PO? po;
            // reset cache of persistence object
            POInfo.ResetPOInfoColumnList();
            // Get PO from table
            po = GetPO(table);
            //
            if (po is null && ACTION_Insert.Equals(Action))
            {
                po = table.GetPO(0, Get_TrxName())!;
                po.Set_ValueOfColumn(po.GetKeyColumns()[0], GetRecordID());
            }
            else if (po is null
                     && table.GetTableName()!.EndsWith("_Trl", StringComparison.Ordinal))
            {
                Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Applied);
                Set_Value(COLUMNNAME_Apply, APPLY_Rollback);
                Set_Value(COLUMNNAME_ErrorMsg, null);
                SaveEx();
                return "successfully applied";
            }
            else if (po is null) // Action other than insert
            {
                // The PO has not been set and we aren't inserting a new record - something is wrong.
                Bailout("Step " + SeqNo + ", Record " + GetRecordID() + " was not found in table "
                        + table.Get_ValueAsString(X_AD_Table.COLUMNNAME_Name)
                        + " (" + table.GetID() + ").");
            }

            // Set flag for direct load from migration
            po!.SetIsDirectLoad(true);
            var syncColumn = po.Is_New();
            var isColumn = po is MColumn;
            foreach (var data in m_migrationData)
            {
                if (!IsDataActive(data))
                {
                    continue;
                }

                var column = GetColumnForData(data);
                if (column is null)
                {
                    continue;
                }

                // TODO: option to apply only when existing value equals reference value
                var value = GetNewValue(data);
                if ("ColumnName".Equals(column.GetColumnName(), StringComparison.Ordinal) && value is not null
                    && value.Equals(X_AD_Table.COLUMNNAME_UUID, StringComparison.Ordinal))
                {
                    syncColumnImmediately = true;
                }

                if (IsNewNull(data))
                {
                    value = null;
                }

                //
                if (value is null && column.IsMandatory() && column.GetDefaultValue() is not null)
                {
                    // Java: Env.parseVariable(column.getDefaultValue(), po, po.get_TrxName(), false).
                    // Env.parseVariable is not ported; the default is used verbatim (see remarks).
                    value = column.GetDefaultValue();
                }

                // backup existing value
                if (!po.Is_New())
                {
                    var oldDataType = "";
                    if (isColumn
                        && MColumn.COLUMNNAME_AD_Reference_ID.Equals(column.GetColumnName(), StringComparison.Ordinal))
                    {
                        oldDataType = DisplayType.GetSQLDataType(
                            po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_ID)),
                            column.GetColumnName()!,
                            po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_FieldLength)),
                            po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_Value_ID)));
                    }

                    // Backup value
                    var backupValue = po.Get_Value(column.GetColumnName());
                    if (backupValue is null)
                    {
                        data.IsBackupNull = "Y";
                    }
                    else
                    {
                        data.BackupValue = backupValue.ToString();
                    }

                    //
                    data.SaveEx(Get_TrxName());
                    // Verify if is necessary synchronize column
                    if (isColumn
                        && !syncColumn)
                    {
                        if (!MColumn.COLUMNNAME_AD_Reference_ID.Equals(column.GetColumnName(),
                                StringComparison.Ordinal))
                        {
                            // Java: MColumn.isForSynchronizeColumn(column.getColumnName()). Not ported; no
                            // synchronisation is requested (see remarks).
                            syncColumn = false;
                        }
                        else
                        {
                            var newDataType = DisplayType.GetSQLDataType(
                                po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_ID)),
                                column.GetColumnName()!,
                                po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_FieldLength)),
                                po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_Value_ID)));
                            // Validate
                            syncColumn = !oldDataType.Equals(newDataType, StringComparison.Ordinal);
                        }
                    }
                }

                // apply new values
                if (ACTION_Insert.Equals(Action)
                    || ACTION_Update.Equals(Action))
                {
                    po.Set_ValueOfColumn(column.GetColumnName(), StringToObject(column, value));
                }
            }

            // For Delete
            if (ACTION_Delete.Equals(Action))
            {
                if (po is MEntityType entityType)
                {
                    entityType.SetIsDeleteForced(true);
                    entityType.Delete(true, Get_TrxName());
                }
                else
                {
                    po.DeleteEx(false, Get_TrxName());
                }
                // TODO unsync column?
            }
            else
            {
                if (po.Get_TableName()!.EndsWith("Trl", StringComparison.Ordinal)
                    && ACTION_Insert.Equals(Action))
                {
                    po.Save(Get_TrxName());
                }
                else
                {
                    po.SaveEx(Get_TrxName());
                }

                //  Synchronize the AD_Column changes with the database.
                if (po is MColumn col)
                {
                    if (!col.IsVirtualColumn()
                        && syncColumn)
                    {
                        if (col.GetAD_Table_ID() == X_AD_Table.Table_ID
                            || col.GetAD_Table_ID() == X_AD_Column.Table_ID
                            || !isAllMigration)
                        {
                            // Java: col.syncDatabase(). MColumn's DDL/synchronisation helpers are not ported; the
                            // intent is logged instead (see remarks).
                            log.Log(LogLevel.Config, "Synchronizing column: " + col
                                    + " in table: " + MTable.Get(Env.GetCtx(), col.GetAD_Table_ID()));
                        }
                        else // BR [ 425 ]
                        {
                            // Java: getParent().addColumnToList(col.getAD_Column_ID()) - MMigration is not ported.
                            log.Log(LogLevel.Config, "Deferred column sync: " + col.GetID());
                        }
                    }
                }
            }
        }
        catch (AdempiereException e)
        {
            Bailout("Application failed: " + e, e);
        }
        catch (Exception e)
        {
            Bailout("Application failed: " + e, e);
        }

        Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Applied);
        Set_Value(COLUMNNAME_Apply, APPLY_Rollback);
        Set_Value(COLUMNNAME_ErrorMsg, null);
        SaveEx();
        if (syncColumnImmediately)
        {
            // Java: getParent().syncColumn() - MMigration is not ported (see remarks).
            log.Log(LogLevel.Fine, "syncColumn skipped (MMigration.syncColumn is not ported)");
        }

        return "successfully applied";
    }

    /// <summary>Rollback PO.</summary>
    private string RollbackPO()
    {
        if (AD_Table_ID == 0)
        {
            Bailout("No table defined.");
        }

        try
        {
            var table = MTable.Get(GetCtx(), AD_Table_ID)!;

            var po = GetPO(table);
            //  If the record was deleted, po will be null.  Recreate the record.
            if (po is null && ACTION_Delete.Equals(Action))
            {
                po = table.GetPO(0, Get_TrxName())!;
                // TODO: only works for single key tables
                po.Set_ValueOfColumn(po.GetKeyColumns()[0], GetRecordID());
                po.SetIsDirectLoad(true);

                // Recover the back up values of the deleted record
                foreach (var data in m_migrationData)
                {
                    if (!IsDataActive(data))
                    {
                        continue;
                    }

                    var value = GetBackupValue(data);
                    if (IsBackupNull(data))
                    {
                        value = null;
                    }

                    var column = GetColumnForData(data);
                    if (column is null)
                    {
                        continue;
                    }

                    po.Set_ValueOfColumn(column.GetColumnName(), StringToObject(column, value));
                }

                // Save PO BR [ 440 ]
                po.SaveEx();
            }

            // If the record was inserted, delete it.
            if (ACTION_Insert.Equals(Action) && po is not null)
            {
                //  Force delete to remove processed records and entity types
                if (po is MEntityType entityType)
                {
                    entityType.SetIsDeleteForced(true);
                    entityType.Delete(true, Get_TrxName());
                }
                else
                {
                    po.DeleteEx(true, Get_TrxName());
                }
                // TODO column sync database?
            }
            // If the record was updated, set the values back to the old values.
            else if (ACTION_Update.Equals(Action) && po is not null)
            {
                var syncColumn = false;
                var isColumn = po is MColumn;
                foreach (var data in m_migrationData)
                {
                    var value = GetOldValue(data);
                    if (IsOldNull(data))
                    {
                        value = null;
                    }

                    var column = GetColumnForData(data);
                    if (column is null)
                    {
                        continue;
                    }

                    // Verify if is a column
                    var oldDataType = "";
                    if (isColumn
                        && MColumn.COLUMNNAME_AD_Reference_ID.Equals(column.GetColumnName(), StringComparison.Ordinal))
                    {
                        oldDataType = DisplayType.GetSQLDataType(
                            po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_ID)),
                            column.GetColumnName()!,
                            po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_FieldLength)),
                            po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_Value_ID)));
                    }
                    //
                    po.Set_ValueOfColumn(column.GetColumnName(), StringToObject(column, value));
                    // For column
                    if (isColumn
                        && !syncColumn)
                    {
                        if (!MColumn.COLUMNNAME_AD_Reference_ID.Equals(column.GetColumnName(),
                                StringComparison.Ordinal))
                        {
                            // Java: MColumn.isForSynchronizeColumn(...). Not ported (see remarks).
                            syncColumn = false;
                        }
                        else
                        {
                            var newDataType = DisplayType.GetSQLDataType(
                                po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_ID)),
                                column.GetColumnName()!,
                                po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_FieldLength)),
                                po.Get_ValueAsInt(po.GetColumnIndex(MColumn.COLUMNNAME_AD_Reference_Value_ID)));
                            // Validate
                            syncColumn = !oldDataType.Equals(newDataType, StringComparison.Ordinal);
                        }
                    }
                }

                po.SaveEx();

                //  Synchronize the AD_Column changes with the database.
                if (po is MColumn col)
                {
                    if (!col.IsVirtualColumn()
                        && syncColumn)
                    {
                        // Java: col.syncDatabase(). Not ported; logged instead (see remarks).
                        log.Log(LogLevel.Config, "Synchronizing column: " + col
                                + " in table: " + MTable.Get(Env.GetCtx(), col.GetAD_Table_ID()));
                    }
                }
            }
        }
        catch (AdempiereException e)
        {
            Bailout("Rollback failed. " + e, e);
        }
        catch (Exception e)
        {
            Bailout("Rollback failed. " + e, e);
        }

        Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Unapplied);
        Set_Value(COLUMNNAME_Apply, APPLY_Apply);
        Set_Value(COLUMNNAME_ErrorMsg, null);
        SaveEx();
        return "successfully rolled back";
    }

    /// <summary>Loads the migration data rows of this step.</summary>
    private void GetData()
    {
        var where = "AD_MigrationStep_ID = " + AD_MigrationStep_ID;
        m_migrationData = MTable.Get(GetCtx(), X_AD_MigrationData.Table_ID)!
            .CreateQuery(where, null) // null trx to not lock the table
            .SetOnlyActiveRecords(true)
            .List<X_AD_MigrationData>();
        if (m_migrationData.Count == 0)
        {
            log.Fine("No migration data for step: " + ToString());
        }
    }

    /// <summary>Loads the key data rows of this step.</summary>
    private List<X_AD_MigrationData> GetKeyData()
    {
        var where = "AD_MigrationStep_ID = " + AD_MigrationStep_ID;
        where += " AND EXISTS (SELECT 1 FROM AD_Column c " +
                 " WHERE c.AD_Column_ID = AD_MigrationData.AD_Column_ID" +
                 " AND (c.isKey = 'Y' OR c.isParent = 'Y'))";

        return MTable.Get(GetCtx(), X_AD_MigrationData.Table_ID)!
            .CreateQuery(where, null) // Null trx to not lock the table
            .SetOnlyActiveRecords(true)
            .List<X_AD_MigrationData>();
    }

    /// <summary>Serializes this step to an XML node.</summary>
    public XmlNode ToXmlNode(XmlDocument document)
    {
        var step = document.CreateElement("Step");
        step.SetAttribute("SeqNo", SeqNo.ToString(System.Globalization.CultureInfo.InvariantCulture));
        step.SetAttribute("StepType", StepType);
        var comments = Comments;
        if (comments is not null)
        {
            var comment = document.CreateElement("Comments");
            step.AppendChild(comment);
            comment.AppendChild(document.CreateTextNode(comments));
        }

        if (STEPTYPE_ApplicationDictionary.Equals(StepType))
        {
            var table = MTable.Get(GetCtx(), AD_Table_ID)!;
            var po = document.CreateElement("PO");
            step.AppendChild(po);
            po.SetAttribute("Table", table.GetTableName());
            po.SetAttribute("Action", Action);
            po.SetAttribute("AD_Table_ID", AD_Table_ID.ToString(System.Globalization.CultureInfo.InvariantCulture));
            po.SetAttribute("Record_ID", GetRecordID().ToString(System.Globalization.CultureInfo.InvariantCulture));

            foreach (var datum in m_migrationData)
            {
                var column = GetColumnForData(datum);
                if (column is null)
                {
                    continue;
                }

                po.AppendChild(DataToXmlNode(this, datum, document));
            }
        }
        else if (STEPTYPE_SQLStatement.Equals(StepType))
        {
            step.SetAttribute("DBType", DBType);
            step.SetAttribute("Parse", "Y".Equals(Parse) ? "Y" : "N");

            var sqlStatement = SQLStatement;
            if (sqlStatement is not null)
            {
                var sql = document.CreateElement("SQLStatement");
                step.AppendChild(sql);
                sql.AppendChild(document.CreateTextNode(sqlStatement));
            }

            var rollbackStatement = RollbackStatement;
            if (rollbackStatement is not null)
            {
                var rollback = document.CreateElement("RollbackStatement");
                step.AppendChild(rollback);
                rollback.AppendChild(document.CreateTextNode(rollbackStatement));
            }
        }

        return step;
    }

    /// <summary>Loads a step from an XML node.</summary>
    public static void FromXmlNode(X_AD_Migration parent, XmlNode stepNode)
    {
        var mstep = new MMigrationStep(parent);
        var step = (XmlElement)stepNode;
        mstep.SeqNo = int.Parse(step.GetAttribute("SeqNo"), System.Globalization.CultureInfo.InvariantCulture);
        mstep.Set_Value(COLUMNNAME_StepType, step.GetAttribute("StepType"));
        mstep.Set_Value(COLUMNNAME_StatusCode, STATUSCODE_Unapplied);
        mstep.SaveEx();

        var comment = step.GetElementsByTagName("Comments").Item(0);
        if (comment is not null)
        {
            mstep.Comments = comment.InnerText;
        }

        if (STEPTYPE_ApplicationDictionary.Equals(mstep.StepType))
        {
            var children = step.GetElementsByTagName("PO");
            for (var i = 0; i < children.Count; i++)
            {
                var element = (XmlElement)children.Item(i)!;
                mstep.Set_Value(COLUMNNAME_Action, element.GetAttribute("Action"));
                mstep.AD_Table_ID = int.Parse(element.GetAttribute("AD_Table_ID"),
                    System.Globalization.CultureInfo.InvariantCulture);
                mstep.Set_Value(COLUMNNAME_Record_ID, int.Parse(element.GetAttribute("Record_ID"),
                    System.Globalization.CultureInfo.InvariantCulture));
                var data = element.GetElementsByTagName("Data");
                for (var j = 0; j < data.Count; j++)
                {
                    DataFromXmlNode(mstep, data.Item(j)!);
                }
            }
        }
        else if (STEPTYPE_SQLStatement.Equals(mstep.StepType))
        {
            mstep.DBType = step.GetAttribute("DBType");

            // If Parse is defined, set it accordingly, else, use the default or ignore
            if (!step.GetAttribute("Parse").Equals("", StringComparison.Ordinal))
            {
                mstep.Set_Value(COLUMNNAME_Parse, "Y".Equals(step.GetAttribute("Parse")) ? "Y" : "N");
            }

            var sql = step.GetElementsByTagName("SQLStatement").Item(0);
            if (sql is not null)
            {
                mstep.SQLStatement = sql.InnerText;
            }

            sql = step.GetElementsByTagName("RollbackStatement").Item(0);
            if (sql is not null)
            {
                mstep.RollbackStatement = sql.InnerText;
            }
        }

        mstep.SaveEx();
        log.Log(LogLevel.Config,
            parent.ToString() + ": Step " + mstep.SeqNo + " loaded");
    }

    /// <summary>Get parent migration (MMigration is not ported; its generated row is used).</summary>
    public X_AD_Migration GetParent()
    {
        if (parent is null)
        {
            parent = GetAD_Migration() ?? throw new AdempiereException("AD_Migration not found for step " + GetID());
        }

        return parent;
    }

    /// <summary>Set current parent.</summary>
    public void SetParent(X_AD_Migration? parent)
    {
        // Validate Parent
        if (parent is null
            || parent.AD_Migration_ID != AD_Migration_ID)
        {
            return;
        }

        // Set Parent
        this.parent = parent;
        isAllMigration = true;
    }

    /// <summary>Before delete.</summary>
    /// <returns>true if it can be deleted</returns>
    protected override bool BeforeDelete()
    {
        foreach (var data in m_migrationData)
        {
            data.DeleteEx(true, null);
        }

        return true;
    }

    /// <summary>Before save.</summary>
    /// <param name="newRecord">new</param>
    /// <returns>true</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (GetAD_Client_ID() > 0)
        {
            Set_Value(COLUMNNAME_AD_Client_ID, 0); // Migrations are always owned by System
        }

        if (GetAD_Org_ID() > 0)
        {
            Set_Value(COLUMNNAME_AD_Org_ID, 0);
        }

        return true;
    }

    // ---------------------------------------------------------------- absent-MMigration / MMigrationData helpers

    /// <summary>Resolves the parent migration row of this step.</summary>
    private X_AD_Migration? GetAD_Migration()
        => AD_Migration_ID <= 0
            ? null
            : new Query(GetCtx(), X_AD_Migration.Table_Name, "AD_Migration_ID=?", Get_TrxName())
                .SetParameters(AD_Migration_ID)
                .First<X_AD_Migration>();

    /// <summary>Reproduces <c>MMigration.toString()</c> for the generated parent row.</summary>
    private static string MigrationToString(X_AD_Migration migration)
        => "Migration " + migration.SeqNo
           + " - " + migration.Get_ValueAsString(X_AD_Migration.COLUMNNAME_Name)
           + " - " + migration.Get_ValueAsString(X_AD_Migration.COLUMNNAME_ReleaseNo)
           + " (" + migration.Get_ValueAsString(X_AD_Migration.COLUMNNAME_EntityType) + ") ";

    /// <summary>Java <c>getRecord_ID()</c> (the generated C# <c>Record_ID</c> column is text).</summary>
    private int GetRecordID()
        => Record_ID;

    /// <summary>Creates an unsaved AD_MigrationData row owned by this step.</summary>
    private X_AD_MigrationData NewMigrationData()
    {
        var data = new X_AD_MigrationData(GetCtx(), 0, Get_TrxName());
        data.Set_ValueOfColumn(X_AD_MigrationData.COLUMNNAME_AD_MigrationStep_ID, GetID());
        return data;
    }

    /// <summary>Java <c>MMigrationData.getAD_Column()</c> (the C# data row stores the column id).</summary>
    private MColumn? GetColumnForData(X_AD_MigrationData data)
        => data.AD_Column_ID > 0 ? MColumn.Get(GetCtx(), data.AD_Column_ID) : null;

    /// <summary>Java <c>MMigrationData.isActive()</c>.</summary>
    private static bool IsDataActive(X_AD_MigrationData data) => !"N".Equals(data.IsActive);

    /// <summary>Java <c>MMigrationData.getNewValue()</c>.</summary>
    private static string? GetNewValue(X_AD_MigrationData data) => data.IsNewNull == "Y" ? null : data.NewValue;

    /// <summary>Java <c>MMigrationData.getOldValue()</c>.</summary>
    private static string? GetOldValue(X_AD_MigrationData data) => data.IsOldNull == "Y" ? null : data.OldValue;

    /// <summary>Java <c>MMigrationData.getBackupValue()</c>.</summary>
    private static string? GetBackupValue(X_AD_MigrationData data)
        => data.IsBackupNull == "Y" ? null : data.BackupValue;

    /// <summary>Java <c>MMigrationData.isNewNull()</c>.</summary>
    private static bool IsNewNull(X_AD_MigrationData data) => data.IsNewNull == "Y";

    /// <summary>Java <c>MMigrationData.isOldNull()</c>.</summary>
    private static bool IsOldNull(X_AD_MigrationData data) => data.IsOldNull == "Y";

    /// <summary>Java <c>MMigrationData.isBackupNull()</c>.</summary>
    private static bool IsBackupNull(X_AD_MigrationData data) => data.IsBackupNull == "Y";

    /// <summary>Writes the context value the way Java's <c>Env.setContext(ctx, key, value)</c> does (empty removes).</summary>
    private void SetContextValue(string key, string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            GetCtx().Remove(key);
        }
        else
        {
            GetCtx()[key] = value;
        }
    }

    /// <summary>
    /// Reproduces <c>MMigration.updateStatus()</c> for the generated parent row (MMigration is not ported).
    /// </summary>
    private static void UpdateParentStatus(X_AD_Migration migration)
    {
        // Don't update in the middle of a batch
        if ("Y".Equals(Env.GetContext(migration.GetCtx(), "MigrationScriptBatchInProgress")))
        {
            return;
        }

        var whereBase = MMigrationStep.COLUMNNAME_AD_Migration_ID + "=?";

        var total = new Query(migration.GetCtx(), MMigrationStep.Table_Name, whereBase, migration.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(migration.AD_Migration_ID)
            .Count();

        var where = whereBase + " AND " + MMigrationStep.COLUMNNAME_StatusCode + "=?";
        var applied = new Query(migration.GetCtx(), MMigrationStep.Table_Name, where, migration.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(migration.AD_Migration_ID, STATUSCODE_Applied)
            .Count();

        where = whereBase + " AND " + MMigrationStep.COLUMNNAME_StatusCode + " IN( ? , ? )";
        var unapplied = new Query(migration.GetCtx(), MMigrationStep.Table_Name, where, migration.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(migration.AD_Migration_ID, STATUSCODE_Failed, STATUSCODE_Unapplied)
            .Count();

        var status = "";

        if (applied == total && applied > 0)
        {
            migration.Set_ValueOfColumn(X_AD_Migration.COLUMNNAME_StatusCode, STATUSCODE_Applied);
            migration.Set_ValueOfColumn(X_AD_Migration.COLUMNNAME_Apply, APPLY_Rollback);
            status = "Applied";
        }
        else if (unapplied == total && unapplied > 0)
        {
            migration.Set_ValueOfColumn(X_AD_Migration.COLUMNNAME_StatusCode, STATUSCODE_Unapplied);
            migration.Set_ValueOfColumn(X_AD_Migration.COLUMNNAME_Apply, APPLY_Apply);
            status = "Unapplied";
        }
        else if (total > applied && applied > 0)
        {
            migration.Set_ValueOfColumn(X_AD_Migration.COLUMNNAME_StatusCode, STATUSCODE_PartiallyApplied);
            migration.Set_ValueOfColumn(X_AD_Migration.COLUMNNAME_Apply, APPLY_Rollback);
            status = "Partially Applied";
        }

        migration.SaveEx();
        log.Log(LogLevel.Config, migration + " ---> " + status + " (" + migration.StatusCode + ")");
    }

    /// <summary>Java <c>MMigrationData.toXmlNode(step, document)</c> (MMigrationData is not ported).</summary>
    private static XmlNode DataToXmlNode(MMigrationStep parent, X_AD_MigrationData data, XmlDocument document)
    {
        var column = parent.GetColumnForData(data)!;
        var element = document.CreateElement("Data");
        element.SetAttribute("Column", column.GetColumnName());
        element.SetAttribute("AD_Column_ID",
            data.AD_Column_ID.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!ACTION_Insert.Equals(parent.Action))
        {
            if (IsOldNull(data))
            {
                element.SetAttribute("isOldNull", "true");
            }
            else
            {
                element.SetAttribute("oldValue", data.OldValue);
            }
        }

        var newValue = data.NewValue;
        if (IsNewNull(data) || newValue is null)
        {
            element.SetAttribute("isNewNull", "true");
        }
        else
        {
            element.AppendChild(document.CreateTextNode(newValue));
        }

        return element;
    }

    /// <summary>Java <c>MMigrationData.fromXmlNode(step, node)</c> (MMigrationData is not ported).</summary>
    private static void DataFromXmlNode(MMigrationStep parent, XmlNode item)
    {
        var data = parent.NewMigrationData();
        var element = (XmlElement)item;
        data.IsOldNull = "true".Equals(element.GetAttribute("isOldNull"), StringComparison.Ordinal) ? "Y" : "N";
        data.OldValue = element.GetAttribute("oldValue");
        data.AD_Column_ID = int.Parse(element.GetAttribute("AD_Column_ID"),
            System.Globalization.CultureInfo.InvariantCulture);
        data.IsNewNull = "true".Equals(element.GetAttribute("isNewNull"), StringComparison.Ordinal) ? "Y" : "N";
        data.NewValue = element.InnerText;
        data.SaveEx();
    }
}
