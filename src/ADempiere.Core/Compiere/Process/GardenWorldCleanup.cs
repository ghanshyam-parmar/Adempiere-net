using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Acct;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// A process to change the dates in GardenWorld for all existing transactions to bring them into recent history.
/// Port of <c>org.compiere.process.GardenWorldCleanup</c> (668 lines).
/// </summary>
/// <remarks>
/// The Java class extends the generated <c>GardenWorldCleanupAbstract</c>, whose <c>prepare()</c> body is empty; the
/// abstract class is not a separate type here, so <see cref="Prepare"/> is the empty override itself.
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>Timestamp</c> →
/// <see cref="DateTime"/>?; <c>PreparedStatement</c>/<c>CPreparedStatement</c> →
/// <see cref="Compiere.Util.SqlStatement"/> from <see cref="DB.PrepareStatement(string, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>ResultSet.getString/getTimestamp</c> →
/// <see cref="JdbcRead.GetString(System.Data.Common.DbDataReader, int)"/> /
/// <see cref="JdbcRead.GetTimestamp(System.Data.Common.DbDataReader, int)"/>, which have the same JDBC null semantics.
/// </item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>log.log(Level.SEVERE, msg)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/>; <c>ex.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</item>
/// <item><c>java.sql.SQLException</c> and the checked exceptions have no checked counterpart; the affected blocks catch
/// <see cref="Exception"/>. <c>DB.close(rs, pstm)</c> in the <c>finally</c> blocks is covered by the <c>using</c>
/// declarations of the ported code.</item>
/// <item><c>TimeUtil.getDay(System.currentTimeMillis())</c> → <see cref="TimeUtil.GetDay(long)"/> with the Unix
/// millisecond value of <see cref="DateTimeOffset.Now"/>; <c>TimeUtil.getDay(int, int, int)</c> →
/// <see cref="TimeUtil.GetDay(int, int, int)"/>.</item>
/// <item><c>Timestamp.getTime() != 0L</c> in <see cref="IsTimeStampNotNullOrZero"/> is the Unix epoch, so the port
/// compares against <see cref="DateTime.UnixEpoch"/>.</item>
/// <item><c>Msg.wrapMsg</c>/<c>Msg.translate</c> → <see cref="Msg.WrapMsg"/>/
/// <see cref="Msg.Translate(IDictionary{string, object}, string)"/>; <c>new AdempiereException("", e)</c> →
/// <see cref="AdempiereException(string?, Exception?)"/>.</item>
/// <item><c>getClass().getCanonicalName()</c> → <see cref="Type.FullName"/> of the current instance.</item>
/// <item>Java keeps a set of package-private accessors (<c>getDocMonthOffset</c>, <c>getYearOffSet</c>,
/// <c>setCurrentDate</c>, <c>setDocMonthOffset</c>, <c>setYearOffSet</c>) that only the Java unit test calls; they are
/// omitted here (they have no caller in the process and would be unused private members). <c>main(String[])</c> is also
/// omitted: it starts the environment and submits the process through the <c>org.eevolution.services.dsl.ProcessBuilder</c>
/// DSL, neither of which is ported (the ported <see cref="Adempiere"/> class has no
/// <c>startupEnvironment</c>).</item>
/// </list>
/// <para>Substitutions required by the ADO.NET data access model:</para>
/// <list type="bullet">
/// <item>JDBC allows another statement on the connection while a <c>ResultSet</c> is open; ADO.NET allows a single active
/// reader per connection. <see cref="FindDocDateLimits"/>, <see cref="UpdateDates"/> and <see cref="UpdatePeriods"/>
/// therefore materialize the rows of their metadata query first and then run the dependent statements, in the same order
/// Java runs them.</item>
/// <item><c>pstm.setTimestamp(1, minPeriodDate)</c> … in <see cref="UpdateTable"/> is expressed by binding the six
/// timestamps as <c>?</c> parameters when the statement is prepared, which is what JDBC does on the wire.</item>
/// </list>
/// </remarks>
public class GardenWorldCleanup : SvrProcess
{
    /// <summary>GardenWorld client.</summary>
    private const int GARDEN_WORLD_CLIENT_ID = 11;

    /// <summary>Desired minimum year offset.</summary>
    private const int DESIRED_MIN_YEAR_OFFSET = 2;

    /// <summary>Success message.</summary>
    private const string SUCCESS_MSG = "GardenWorldCleanup:Success";

    /// <summary>No changes required message.</summary>
    private const string NO_CHANGES_MSG = "GardenWorldCleanup:No_changes_required";

    /// <summary>Client not found message.</summary>
    private const string CLIENT_NOT_FOUND_MSG = "GardenWorldCleanup:Client_not_found";

    /// <summary>Current date.</summary>
    /// <remarks>Java: <c>TimeUtil.getDay(System.currentTimeMillis())</c>.</remarks>
    private DateTime currentDate = TimeUtil.GetDay(DateTimeOffset.Now.ToUnixTimeMilliseconds());

    /// <summary>Minimum period date.</summary>
    private DateTime? minPeriodDate;

    /// <summary>Maximum period date.</summary>
    private DateTime? maxPeriodDate;

    /// <summary>Period year offset.</summary>
    private int periodYearOffset;

    /// <summary>Document month offset.</summary>
    private int docMonthOffset;

    // This isn't all the date columns. There a few tables that don't have
    // AD_Client_ID
    /// <summary>Query of the date columns to adjust.</summary>
    private readonly string dateColumnSQL =
        " SELECT t.tablename,c.ColumnName FROM AD_Column c "
        + " JOIN AD_Table t ON c.AD_Table_ID=t.AD_Table_ID "
        + " JOIN AD_Reference r ON"
        + "     (c.AD_Reference_ID = r.AD_Reference_ID) "
        + " JOIN (SELECT nc.AD_Table_ID "
        + "       FROM AD_Table nc JOIN AD_Column c  "
        + "      ON (nc.AD_Table_ID = c.AD_Table_ID)"
        + "      WHERE c.ColumnName = 'AD_Client_ID') nc "
        + "   ON (nc.AD_Table_ID = t.AD_Table_ID) "
        + " WHERE r.validationtype='D'"
        + " AND r.name IN ('Date','DateTime') "
        + " AND c.columnsql IS NULL "
        + " AND c.columnName NOT IN ('Created','Updated') "
        + " AND upper(t.tableName) NOT LIKE 'I_%'"
        + " AND upper(t.tableName) NOT LIKE 'T_%' "
        + " AND upper(t.tableName) NOT LIKE 'RV%' "
        + " AND upper(t.tableName) != 'AD_SESSION' "
        + " AND t.tableName <> 'C_Period' "
        + " AND t.isview='N'"
        + " AND t.EntityType='D'";

    /// <summary>Order by clause of the date-column query.</summary>
    private readonly string sqlOrderBy = " ORDER BY t.tablename";

    /// <summary>Minimum document date.</summary>
    private DateTime? minDocDate;

    /// <summary>Maximum document date.</summary>
    private DateTime? maxDocDate;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        //  Java's generated GardenWorldCleanupAbstract.prepare() is empty.
    }

    /// <summary>Closes the prepared statement.</summary>
    /// <param name="pstm">Statement.</param>
    private void ClosePreparedStatement(SqlStatement? pstm)
    {
        pstm?.Dispose();
    }

    /// <summary>Finds the date column associated with the period of a table.</summary>
    /// <param name="table">Table.</param>
    /// <returns>The column name, or <see langword="null"/>.</returns>
    private string? FindDateColumnAssociatedWithPeriod(MTable table)
    {
        var tableName = table.GetTableName() ?? "";
        if (IsTableKnownToHavePeriodButNoDate(tableName))
        {
            return null;
        }

        var dateAcctColumn = GetDateAcctColumnName(tableName);

        if (dateAcctColumn is null)
        {
            var column = table.GetColumn("DateAcct");
            if (column is not null)
            {
                dateAcctColumn = "DateAcct";
            }
        }

        if (dateAcctColumn is null)
        {
            log.Warning(tableName
                        + " has C_Period_ID but the date field associated with it "
                        + "is unknown. Check the table to see if there is a spefic "
                        + "date and update the "
                        + GetType().FullName + " class to be able "
                        + "to find it");
        }

        return dateAcctColumn;
    }

    /// <summary>Finds the date limits of a document table.</summary>
    /// <param name="tableName">Table name.</param>
    private void FindDateLimitsForDocument(string tableName)
    {
        var dateAcctColumn = GetDateAcctColumnName(tableName);
        if (dateAcctColumn is not null)
        {
            SetMinMaxDocDate(tableName, dateAcctColumn);
        }
    }

    /// <summary>Finds the document date limits of all tables.</summary>
    private void FindDocDateLimits()
    {
        minDocDate = null;
        maxDocDate = null;

        try
        {
            //  ADO.NET allows one active reader per connection, so the table names are materialized before the
            //  per-table queries run (see the type remarks).
            var tableNames = new List<string>();
            using (var preparedStatement = GetPreparedStatement(dateColumnSQL + sqlOrderBy, Get_TrxName()))
            using (var resultSet = preparedStatement.ExecuteReader())
            {
                while (resultSet.Read())
                {
                    tableNames.Add(JdbcRead.GetString(resultSet, 0) ?? "");
                }
            }

            foreach (var tableName in tableNames)
            {
                FindDateLimitsForDocument(tableName);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message);
            throw new AdempiereException("", e);
        }
    }

    /// <summary>Gets the DateAcct column name of a table.</summary>
    /// <param name="tableName">Table name.</param>
    /// <returns>The column name, or <see langword="null"/>.</returns>
    private string? GetDateAcctColumnName(string? tableName)
    {
        return Doc.GetDateAcctColumnName(tableName);
    }

    /// <summary>Gets a prepared statement.</summary>
    /// <param name="sql">SQL.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The statement.</returns>
    private SqlStatement GetPreparedStatement(string sql, string? trxName)
    {
        return DB.PrepareStatement(sql, trxName);
    }

    /// <summary>Gets a query.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The query.</returns>
    private Query GetQuery(IDictionary<string, object?> ctx, string tableName, string? whereClause,
        string? trxName)
    {
        return new Query(ctx, tableName, whereClause, trxName);
    }

    /// <summary>Gets the maximum period end date.</summary>
    /// <returns>The date, or <see langword="null"/>.</returns>
    private DateTime? GetMaxPeriodEndDate()
    {
        return MPeriod.GetMaxPeriodEndDate(GetCtx(), GARDEN_WORLD_CLIENT_ID, 0, Get_TrxName());
    }

    /// <summary>Gets the minimum period start date.</summary>
    /// <returns>The date, or <see langword="null"/>.</returns>
    private DateTime? GetMinPeriodStartDate()
    {
        return MPeriod.GetMinPeriodStartDate(GetCtx(), GARDEN_WORLD_CLIENT_ID, 0, Get_TrxName());
    }

    /// <summary>Gets the target earliest period start date.</summary>
    /// <returns>The date.</returns>
    private DateTime GetTargetEarliestPeriodStartDate()
    {
        return TimeUtil.GetDay(GetTargetStartYear(), 1, 1);
    }

    /// <summary>Gets the target start year.</summary>
    /// <returns>The year.</returns>
    private int GetTargetStartYear()
    {
        var date = currentDate;
        var year = TimeUtil.GetYearFromTimestamp(date);
        return year - DESIRED_MIN_YEAR_OFFSET;
    }

    /// <summary>Whether the table is known to have a period but no date.</summary>
    /// <param name="tableName">Table name.</param>
    /// <returns><see langword="true"/> if known.</returns>
    private bool IsTableKnownToHavePeriodButNoDate(string tableName)
    {
        return tableName == I_M_ForecastLine.Table_Name;
    }

    /// <summary>Whether the timestamp is not null and not zero.</summary>
    /// <param name="ts">Timestamp.</param>
    /// <returns><see langword="true"/> if not null and not the epoch.</returns>
    private bool IsTimeStampNotNullOrZero(DateTime? ts)
    {
        return ts is { } value && value != DateTime.UnixEpoch;
    }

    /// <summary>Sets the min/max document dates from a table.</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="dateAcctColumn">Date column.</param>
    private void SetMinMaxDocDate(string tableName, string dateAcctColumn)
    {
        var sql = "SELECT MIN(" + dateAcctColumn + "), MAX(" + dateAcctColumn
                  + ") from " + tableName
                  + " WHERE AD_Client_ID=11 ";

        log.Fine("Looking at table/column "
                 + tableName + "/" + dateAcctColumn);
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, Get_TrxName());
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var minDateValue = JdbcRead.GetTimestamp(resultSet, 0);
                var maxDateValue = JdbcRead.GetTimestamp(resultSet, 1);

                if (minDocDate is null)
                {
                    minDocDate = minDateValue;
                }

                if (maxDocDate is null)
                {
                    maxDocDate = maxDateValue;
                }

                if (IsTimeStampNotNullOrZero(minDateValue)
                    && minDocDate is { } currentMinDocDate
                    && minDateValue is { } candidateMinDate
                    && currentMinDocDate > candidateMinDate)
                {
                    minDocDate = minDateValue;
                }

                if (IsTimeStampNotNullOrZero(maxDateValue)
                    && maxDateValue is { } candidateMaxDate
                    && candidateMaxDate <= currentDate
                    && maxDocDate is { } currentMaxDocDate
                    && currentMaxDocDate < candidateMaxDate)
                {
                    maxDocDate = maxDateValue;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message);
            throw new AdempiereException("Problem finding the date limits", e);
        }
    }

    /// <summary>Translates a message.</summary>
    /// <param name="message">Message.</param>
    /// <returns>The translated message.</returns>
    private string Translate(string message)
    {
        return Msg.Translate(GetCtx(), message);
    }

    /// <summary>Cleans up the bank statement names.</summary>
    private void CleanupBankStatement()
    {
        var updateBankStatementSQL =
            "UPDATE C_BankStatement "
            + "SET NAME = to_char(StatementDate, 'YYYY-MM-DD') "
            + "where AD_Client_ID=" + GARDEN_WORLD_CLIENT_ID;
        DB.ExecuteUpdate(updateBankStatementSQL, trxName: Get_TrxName());
    }

    /// <summary>Cleans up the discount schema names.</summary>
    private void CleanupDiscountSchema()
    {
        foreach (var schema in new Query(GetCtx(), I_M_DiscountSchema.Table_Name, null, Get_TrxName())
                     .SetClient_ID()
                     .List<Compiere.Model.MDiscountSchema>())
        {
            //  Java dereferences getName() directly, so a null name is a NullPointerException there too.
            var name = schema.Name!;
            schema.Name = name.Substring(0, name.IndexOf(' '))
                          + " "
                          + TimeUtil.GetYearFromTimestamp(schema.ValidFrom);
            schema.SaveEx(Get_TrxName());
        }
    }

    /// <summary>Cleans up the price list version names.</summary>
    private void CleanupPriceListVersions()
    {
        foreach (var plVersion in new Query(GetCtx(), I_M_PriceList_Version.Table_Name, null, Get_TrxName())
                     .SetClient_ID()
                     .List<MPriceListVersion>())
        {
            //  Java dereferences getName() directly, so a null name is a NullPointerException there too.
            var name = plVersion.Name!;
            plVersion.Name = name.Substring(0, name.IndexOf(' '))
                             + " "
                             + TimeUtil.GetYearFromTimestamp(plVersion.ValidFrom);
            plVersion.SaveEx(Get_TrxName());
        }
    }

    /// <summary>Updates the period fields to match the dates of a table.</summary>
    /// <param name="tableName">Table name.</param>
    private void UpdatePeriodFieldsToMatchDates(string tableName)
    {
        var table = MTable.Get(GetCtx(), tableName)
                    ?? throw new AdempiereException("@AD_Table_ID@ @NotFound@");
        var periodColumn = table.GetColumn("C_Period_ID");
        if (periodColumn is not null)
        {
            var dateAcctColumn = FindDateColumnAssociatedWithPeriod(table);

            if (dateAcctColumn is not null)
            {
                log.Fine("Table: " + tableName + " dateAcctColumn: "
                         + dateAcctColumn);
                var updatePeriodSql = "update " + tableName + " set "
                                      + " C_Period_ID=(SELECT C_Period_ID from C_Period WHERE "
                                      + dateAcctColumn
                                      + " BETWEEN StartDate and EndDate and AD_Client_ID="
                                      + GARDEN_WORLD_CLIENT_ID
                                      + ") WHERE AD_Client_ID=" + GARDEN_WORLD_CLIENT_ID
                                      + " AND EXISTS (SELECT C_Period_ID from C_Period WHERE "
                                      + dateAcctColumn
                                      + " BETWEEN StartDate and EndDate and AD_Client_ID="
                                      + GARDEN_WORLD_CLIENT_ID
                                      + ")";

                try
                {
                    var preparedStatement = GetPreparedStatement(updatePeriodSql, Get_TrxName());
                    try
                    {
                        preparedStatement.ExecuteUpdate();
                    }
                    finally
                    {
                        ClosePreparedStatement(preparedStatement);
                    }
                }
                catch (Exception e)
                {
                    log.Severe(e.Message);
                    throw new AdempiereException(
                        "Problem in updating periods according to new accounting values."
                        + " Table: " + tableName
                        + ", DateAcct Column: " + dateAcctColumn,
                        e);
                }
            }
        }
    }

    /// <summary>Updates a date column of a table.</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="columnName">Column name.</param>
    private void UpdateTable(string tableName, string columnName)
    {
        if (docMonthOffset == 0 || tableName.Length == 0
                                || columnName.Length == 0)
        {
            return;
        }

        var sql = "UPDATE " + tableName + " SET  " + columnName
                  + " = trunc(("
                  + " CASE WHEN add_months(" + columnName + ", "
                  + docMonthOffset + ") >= ?"
                  + "         AND add_months(" + columnName + ", "
                  + docMonthOffset + ") <= ?"
                  + "         THEN add_months(" + columnName + ", "
                  + docMonthOffset + ") "
                  + "     WHEN add_months(" + columnName + ", "
                  + docMonthOffset + ") < ?"
                  + "         THEN ?"
                  + "     WHEN add_months(" + columnName + ", "
                  + docMonthOffset + ") > ?"
                  + "         THEN ?"
                  + " ELSE " + columnName
                  + " END ), 'DD') "
                  + " WHERE " + columnName + " IS NOT NULL "
                  + " AND AD_Client_ID=" + GARDEN_WORLD_CLIENT_ID;

        //  Java prepares the statement and then sets the six timestamps; the ported statement binds them when prepared.
        var parameters = new object?[]
        {
            minPeriodDate, maxPeriodDate, minPeriodDate, minPeriodDate, maxPeriodDate, maxPeriodDate,
        };
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, parameters, Get_TrxName());
            preparedStatement.ExecuteUpdate();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message);
            throw new AdempiereException(
                "Problem in adding years to date columns", e);
        }
    }

    /// <summary>Whether the GardenWorld client does not exist.</summary>
    /// <returns><see langword="true"/> if it does not exist.</returns>
    private bool GardenWorldDoesNotExist()
    {
        const string whereClause = "AD_Client_ID=?";
        var gwClient = GetQuery(GetCtx(), I_AD_Client.Table_Name,
                whereClause, null)
            .SetParameters(GARDEN_WORLD_CLIENT_ID)
            .First<MClient>();

        if (gwClient is null)
        {
            log.Severe("GardenWorld Client not found!");
        }

        return gwClient is null;
    }

    /// <summary>Clears the session log.</summary>
    private void ClearSessionLog()
    {
        var whereClientID =
            " WHERE AD_Client_ID=" + GARDEN_WORLD_CLIENT_ID;
        DB.ExecuteUpdateEx("DELETE FROM AD_PInstance"
                           + whereClientID, Get_TrxName());

        DB.ExecuteUpdateEx("DELETE FROM AD_ChangeLog cl"
                           + " WHERE cl.AD_SESSION_ID IN (SELECT AD_SESSION_ID FROM AD_Session"
                           + whereClientID + ")", Get_TrxName());
    }

    /// <summary>Determines the period offset.</summary>
    private void DeterminePeriodOffset()
    {
        var targetPeriodStart = GetTargetEarliestPeriodStartDate();
        var earliestPeriodStart = GetMinPeriodStartDate();

        periodYearOffset = TimeUtil.GetYearsBetween(earliestPeriodStart,
            targetPeriodStart);

        minPeriodDate = targetPeriodStart;
        //  Java passes getMaxPeriodEndDate() straight to addDuration and would throw a NullPointerException on a null;
        //  the port reports the same condition as an exception.
        maxPeriodDate = TimeUtil.AddDuration(GetMaxPeriodEndDate()
                                            ?? throw new AdempiereException("No period end date"),
            TimeUtil.DURATIONUNIT_Year, periodYearOffset);
    }

    /// <summary>Determines the document date offset.</summary>
    private void DetermineDocDateOffset()
    {
        FindDocDateLimits();

        //  Java dereferences both fields, so a missing limit is a NullPointerException there.
        if (minDocDate is not { } docMinDate)
        {
            throw new AdempiereException("No document date limits");
        }

        if (minPeriodDate is not { } periodMinDate)
        {
            throw new AdempiereException("No period date limits");
        }

        if (docMinDate > periodMinDate)
        {
            docMonthOffset = 0;
        }
        else
        {
            docMonthOffset =
                TimeUtil.GetMonthsBetween(docMinDate, periodMinDate) + 1;
        }
    }

    /// <summary>Whether the data is sufficiently up to date.</summary>
    /// <returns><see langword="true"/> if no offset is needed.</returns>
    /// <remarks>Java spells the name <c>isSufficentlyUpToDate</c>; the misspelling is preserved.</remarks>
    private bool IsSufficentlyUpToDate()
    {
        return periodYearOffset == 0 && docMonthOffset == 0;
    }

    /// <summary>Adjusts the calendar year and periods.</summary>
    private void AdjustCalendarYearAndPeriods()
    {
        if (periodYearOffset == 0)
        {
            return; // nothing to do
        }

        // Move the calendars by a year offset
        var monthOffset = periodYearOffset * 12;

        // Offset the periods
        var whereADClientIDClause =
            " WHERE ad_client_id=" + GARDEN_WORLD_CLIENT_ID;
        var updatePeriod =
            "UPDATE C_Period SET StartDate = add_months(Startdate, "
            + monthOffset + "), "
            + "   EndDate = add_months(Enddate, " + monthOffset
            + "), "
            + "   Name = to_char(add_months(Enddate, " + monthOffset
            + "),'YYYY-MM') "
            + whereADClientIDClause;
        DB.ExecuteUpdate(updatePeriod, trxName: Get_TrxName());

        // Offset the year - have to do this twice to avoid a constraint.
        var updateYear =
            "UPDATE C_Year SET fiscalyear=("
            + "SELECT max(to_char(p.enddate,'YYYY-MM')) "
            + " FROM c_period p where p.c_year_id=c_year.c_year_id) "
            + whereADClientIDClause;
        DB.ExecuteUpdate(updateYear, trxName: Get_TrxName());

        updateYear =
            "UPDATE C_Year SET fiscalyear=("
            + "SELECT max(to_char(p.enddate,'YYYY')) "
            + " FROM c_period p where p.c_year_id=c_year.c_year_id) "
            + whereADClientIDClause;

        DB.ExecuteUpdate(updateYear, trxName: Get_TrxName());
    }

    /// <summary>Updates the date columns.</summary>
    private void UpdateDates()
    {
        // Update the date columns
        try
        {
            //  ADO.NET allows one active reader per connection, so the rows are materialized before the updates run.
            var dateColumns = new List<(string TableName, string ColumnName)>();
            using (var preparedStatement = GetPreparedStatement(dateColumnSQL + sqlOrderBy, Get_TrxName()))
            using (var resultSet = preparedStatement.ExecuteReader())
            {
                while (resultSet.Read())
                {
                    dateColumns.Add((JdbcRead.GetString(resultSet, 0) ?? "",
                        JdbcRead.GetString(resultSet, 1) ?? ""));
                }
            }

            foreach (var (tableName, columnName) in dateColumns)
            {
                UpdateTable(tableName, columnName);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message);
            throw new AdempiereException("", e);
        }
    }

    /// <summary>Updates the periods.</summary>
    private void UpdatePeriods()
    {
        // Update the date columns
        try
        {
            //  ADO.NET allows one active reader per connection, so the table names are materialized before the updates
            //  run.
            var tableNames = new List<string>();
            using (var preparedStatement = DB.PrepareStatement(dateColumnSQL + sqlOrderBy, Get_TrxName()))
            using (var resultSet = preparedStatement.ExecuteReader())
            {
                while (resultSet.Read())
                {
                    tableNames.Add(JdbcRead.GetString(resultSet, 0) ?? "");
                }
            }

            foreach (var tableName in tableNames)
            {
                UpdatePeriodFieldsToMatchDates(tableName);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message);
            throw new AdempiereException("", e);
        }
    }

    /// <summary>Cleans up the names.</summary>
    private void CleanUp()
    {
        CleanupPriceListVersions();
        CleanupBankStatement();
        CleanupDiscountSchema();
    }

    /// <summary>Reports the results.</summary>
    /// <param name="message">Message.</param>
    /// <returns>The wrapped message.</returns>
    private string ReportResults(string message)
    {
        FindDocDateLimits();
        log.Info("Document Dates min/max = " + minDocDate + "/" + maxDocDate);
        log.Info("Period dates min/max =" + GetMinPeriodStartDate() + "/"
                 + GetMaxPeriodEndDate());
        log.Info(Translate(message));

        return Msg.WrapMsg(message);
    }

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        if (GardenWorldDoesNotExist())
        {
            return Msg.WrapMsg("ERROR") + " " + Msg.WrapMsg(CLIENT_NOT_FOUND_MSG);
        }

        ClearSessionLog();
        DeterminePeriodOffset();
        DetermineDocDateOffset();

        if (IsSufficentlyUpToDate())
        {
            return ReportResults(NO_CHANGES_MSG);
        }

        AdjustCalendarYearAndPeriods();
        UpdateDates();
        UpdatePeriods();
        CleanUp();

        return ReportResults(SUCCESS_MSG);
    }
}
