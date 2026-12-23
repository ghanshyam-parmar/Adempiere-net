using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Accounting Fact Reset.
/// Port of <c>org.compiere.process.FactAcctReset</c> (419 Java lines).
/// </summary>
/// <remarks>
/// <para>Base class: Java extends the generated <c>FactAcctResetAbstract</c>, which extends <c>SvrProcess</c> and only
/// holds the five process parameters (<c>AD_Client_ID</c>, <c>AD_Table_ID</c>, <c>DeletePosting</c>,
/// <c>DateAcct</c>, <c>DateAcct(To)</c>). That abstract class is not on disk, so its parameter values and accessors are
/// folded into this class exactly as <c>FinReport</c>/<c>M_PriceList_Create</c> fold their generated bases; if the
/// abstract class is ported later this class should derive from it again.</para>
/// <para>Java -&gt; C# mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuilder</c> stays;
/// <c>List&lt;Object&gt;</c> → <see cref="List{T}"/> of <see cref="object"/>?; <c>Query.getIDs()</c> →
/// <see cref="Query.GetIDsAsList"/>; <c>Trx.run(lambda)</c> → <see cref="Trx.Run(Action{string})"/>;
/// <c>AtomicInteger</c> → a captured <see cref="int"/> (C# closures allow the mutation Java needs the atomic holder
/// for); <c>DB.executeUpdate(sql, Object[], false, trx)</c> → <see cref="DB.ExecuteUpdate"/> (the port overload has no
/// <c>ignoreError</c> argument); <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</para>
/// <para>Substitutions and gaps:</para>
/// <list type="bullet">
/// <item><c>MClient.get(ctx, id).getAcctSchema()</c> is not ported on the port's <see cref="MClient"/>. Java's method is
/// <c>MClientInfo.get(...).getC_AcctSchema1_ID()</c> then <c>MAcctSchema.get(...)</c>, so the port calls the same two
/// ported members: <see cref="MClientInfo.Get(IDictionary{string,object?}, int, string?)"/> and
/// <see cref="MClientInfo.GetMAcctSchema1"/>. The <c>Optional.ofNullable(...).ifPresent(...)</c> becomes a null check
/// around the same loop.</item>
/// <item><c>MAcctSchema.isAutoPeriodControl()</c> is the generated <c>AutoPeriodControl</c> flag compared with
/// <c>"Y"</c>.</item>
/// <item>The <c>MPeriodControl.DOCBASETYPE_*</c> constants the Java code uses are not emitted by the port's generator
/// (they live on the generated Java <c>X_C_PeriodControl</c>), so the same AD_Reference_ID 183 values are declared as
/// private constants here. The Java code's own swapped asset mappings are kept as written.</item>
/// <item><c>MProjectIssue</c> is not ported; its table id comes from the generated <see cref="X_C_ProjectIssue"/>
/// (same <c>Table_ID</c>), as do the ids of the other document tables whose model classes are not on disk. All other
/// ids still come from the ported model classes, which inherit the generated <c>Table_ID</c>.</item>
/// <item><c>I_AD_Table</c>/<c>I_AD_Column</c> interfaces are not ported; the generated <see cref="X_AD_Table"/>/
/// <see cref="X_AD_Column"/> classes declare the same table names and column-name constants.</item>
/// <item><c>Query.firstId()</c> is not ported; <c>hasActiveColumn</c> uses <see cref="Query.First{T}"/> and tests for a
/// non-null row, which is the same "row exists" test (Java additionally used <c>&gt; 0</c> to distinguish firstId's
/// -1).</item>
/// <item><c>TimeUtil.addDays(...)</c> returns <see cref="DateTime"/>? in the port; the Java result is always non-null
/// for a non-null day, so the fallback keeps it non-null.</item>
/// <item><c>AdempiereUserError</c>/<c>AdempiereSystemError</c> are not ported as separate types; the project convention
/// uses the base <see cref="AdempiereException"/> (not needed by this class).</item>
/// </list>
/// </remarks>
public class FactAcctReset : SvrProcess
{
    //	Document base types (Java's MPeriodControl.DOCBASETYPE_*, values of AD_Reference_ID 183).
    /// <summary>Document base type: GL journal.</summary>
    private const string DOCBASETYPE_GLJournal = "GLJ";

    /// <summary>Document base type: AP invoice.</summary>
    private const string DOCBASETYPE_APInvoice = "API";

    /// <summary>Document base type: AP credit memo.</summary>
    private const string DOCBASETYPE_APCreditMemo = "APC";

    /// <summary>Document base type: AR invoice.</summary>
    private const string DOCBASETYPE_ARInvoice = "ARI";

    /// <summary>Document base type: AR credit memo.</summary>
    private const string DOCBASETYPE_ARCreditMemo = "ARC";

    /// <summary>Document base type: AR pro-forma invoice.</summary>
    private const string DOCBASETYPE_ARProFormaInvoice = "ARF";

    /// <summary>Document base type: material delivery.</summary>
    private const string DOCBASETYPE_MaterialDelivery = "MMS";

    /// <summary>Document base type: material receipt.</summary>
    private const string DOCBASETYPE_MaterialReceipt = "MMR";

    /// <summary>Document base type: AP payment.</summary>
    private const string DOCBASETYPE_APPayment = "APP";

    /// <summary>Document base type: AR receipt.</summary>
    private const string DOCBASETYPE_ARReceipt = "ARR";

    /// <summary>Document base type: sales order.</summary>
    private const string DOCBASETYPE_SalesOrder = "SOO";

    /// <summary>Document base type: purchase order.</summary>
    private const string DOCBASETYPE_PurchaseOrder = "POO";

    /// <summary>Document base type: project issue.</summary>
    private const string DOCBASETYPE_ProjectIssue = "PJI";

    /// <summary>Document base type: bank statement.</summary>
    private const string DOCBASETYPE_BankStatement = "CMB";

    /// <summary>Document base type: cash journal.</summary>
    private const string DOCBASETYPE_CashJournal = "CMC";

    /// <summary>Document base type: payment allocation.</summary>
    private const string DOCBASETYPE_PaymentAllocation = "CMA";

    /// <summary>Document base type: material movement.</summary>
    private const string DOCBASETYPE_MaterialMovement = "MMM";

    /// <summary>Document base type: purchase requisition.</summary>
    private const string DOCBASETYPE_PurchaseRequisition = "POR";

    /// <summary>Document base type: material physical inventory.</summary>
    private const string DOCBASETYPE_MaterialPhysicalInventory = "MMI";

    /// <summary>Document base type: material production.</summary>
    private const string DOCBASETYPE_MaterialProduction = "MMP";

    /// <summary>Document base type: match invoice.</summary>
    private const string DOCBASETYPE_MatchInvoice = "MXI";

    /// <summary>Document base type: match PO.</summary>
    private const string DOCBASETYPE_MatchPO = "MXP";

    /// <summary>Document base type: manufacturing order.</summary>
    private const string DOCBASETYPE_ManufacturingOrder = "MOP";

    /// <summary>Document base type: maintenance order.</summary>
    private const string DOCBASETYPE_MaintenanceOrder = "MOF";

    /// <summary>Document base type: quality order.</summary>
    private const string DOCBASETYPE_QualityOrder = "MQO";

    /// <summary>Document base type: manufacturing cost collector.</summary>
    private const string DOCBASETYPE_ManufacturingCostCollector = "MCC";

    /// <summary>Document base type: distribution order.</summary>
    private const string DOCBASETYPE_DistributionOrder = "DOO";

    /// <summary>Document base type: payroll.</summary>
    private const string DOCBASETYPE_Payroll = "HRP";

    /// <summary>Document base type: fixed assets addition.</summary>
    private const string DOCBASETYPE_FixedAssetsAddition = "FAA";

    /// <summary>Document base type: fixed assets disposal.</summary>
    private const string DOCBASETYPE_FixedAssetsDisposal = "FAD";

    /// <summary>Document base type: fixed assets depreciation.</summary>
    private const string DOCBASETYPE_FixedAssetsDepreciation = "FDP";

    /// <summary>Document base type: manufacturing planned order.</summary>
    private const string DOCBASETYPE_ManufacturingPlannedOrder = "MPO";

    /// <summary>Count of records reset.</summary>
    private int countReset;

    /// <summary>Count of records deleted.</summary>
    private int countDelete;

    //	--- Inlined FactAcctResetAbstract parameter values ---
    /// <summary>Parameter value for Client.</summary>
    private int clientId;

    /// <summary>Parameter value for Table.</summary>
    private int tableId;

    /// <summary>Parameter value for Delete existing Accounting Entries.</summary>
    private bool isDeletePosting;

    /// <summary>Parameter value for Account Date.</summary>
    private DateTime? dateAcct;

    /// <summary>Parameter value for Account Date (To).</summary>
    private DateTime? dateAcctTo;

    /// <summary>Parameter value for Client (inlined <c>FactAcctResetAbstract.getClientId</c>).</summary>
    private int GetClientId() => clientId;

    /// <summary>Parameter value for Table (inlined <c>FactAcctResetAbstract.getTableId</c>).</summary>
    private int GetTableId() => tableId;

    /// <summary>Parameter value for Delete posting (inlined <c>FactAcctResetAbstract.isDeletePosting</c>).</summary>
    private bool IsDeletePosting() => isDeletePosting;

    /// <summary>Parameter value for Account Date (inlined <c>FactAcctResetAbstract.getDateAcct</c>).</summary>
    private DateTime? GetDateAcct() => dateAcct;

    /// <summary>Parameter value for Account Date (inlined <c>FactAcctResetAbstract.setDateAcct</c>).</summary>
    private void SetDateAcct(DateTime? value) => dateAcct = value;

    /// <summary>Parameter value for Account Date To (inlined <c>FactAcctResetAbstract.getDateAcctTo</c>).</summary>
    private DateTime? GetDateAcctTo() => dateAcctTo;

    /// <summary>Parameter value for Account Date To (inlined <c>FactAcctResetAbstract.setDateAcctTo</c>).</summary>
    private void SetDateAcctTo(DateTime? value) => dateAcctTo = value;

    /// <summary>Prepare - e.g., get Parameters.</summary>
    /// <remarks>Java calls <c>super.prepare()</c> (the generated <c>FactAcctResetAbstract.prepare()</c>) and has no
    /// further body; the generated assignments are folded here.</remarks>
    protected override void Prepare()
    {
        //	FactAcctResetAbstract.prepare()
        clientId = GetParameterAsInt("AD_Client_ID");
        tableId = GetParameterAsInt("AD_Table_ID");
        isDeletePosting = GetParameterAsBoolean("DeletePosting");
        dateAcct = GetParameterAsTimestamp("DateAcct");
        dateAcctTo = GetParameterToAsTimestamp("DateAcct");
    }   //	prepare

    /// <summary>Perform process.</summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        var client = MClient.Get(GetCtx(), GetAD_Client_ID());
        var accountingSchemaDefault = MClientInfo.Get(GetCtx(), client.GetID(), Get_TrxName())?.GetMAcctSchema1();
        if (accountingSchemaDefault is not null)
        {
            foreach (var accountingTableId in GetAccountingDocumentTablesIds())
            {
                var table = MTable.Get(GetCtx(), accountingTableId)!;
                if (IsDeletePosting())
                {
                    Delete(accountingSchemaDefault, table);
                    Reset(accountingSchemaDefault, table);
                }
                else
                {
                    Reset(accountingSchemaDefault, table);
                }
            }
        }

        return "@Updated@ = " + countReset + ", @Deleted@ = " + countDelete;
    }   //	doIt

    /// <summary>Returns the AD_Table_IDs of the posted document tables.</summary>
    /// <returns>Table ids.</returns>
    private int[] GetAccountingDocumentTablesIds()
    {
        var whereClause = new System.Text.StringBuilder();
        var parameters = new List<object?>();
        whereClause.Append(X_AD_Table.Table_Name).Append(".").Append(X_AD_Table.COLUMNNAME_IsView).Append("=? ");
        parameters.Add("N");
        if (GetTableId() > 0)
        {
            whereClause.Append(" AND ").Append(X_AD_Table.Table_Name).Append(".").Append(X_AD_Table.COLUMNNAME_AD_Table_ID).Append("=?");
            parameters.Add(GetTableId());
        }

        whereClause.Append(" AND EXISTS (SELECT 1 FROM ").Append(X_AD_Column.Table_Name)
            .Append(" WHERE ").Append(X_AD_Table.Table_Name).Append(".").Append(X_AD_Table.COLUMNNAME_AD_Table_ID).Append("=")
            .Append(X_AD_Column.Table_Name).Append(".").Append(X_AD_Column.COLUMNNAME_AD_Table_ID)
            .Append(" AND ").Append(X_AD_Column.Table_Name).Append(".").Append(X_AD_Column.COLUMNNAME_ColumnName)
            .Append("=? AND ").Append(X_AD_Column.Table_Name).Append(".").Append(X_AD_Column.COLUMNNAME_IsActive).Append("=?)");
        parameters.Add("Posted");
        parameters.Add("Y");
        return [.. new Query(GetCtx(), X_AD_Table.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters([.. parameters])
            .GetIDsAsList()];
    }

    /// <summary>
    /// Reset Accounting Table and update count.
    /// </summary>
    /// <param name="accountingSchemaDefault">Accounting schema.</param>
    /// <param name="accountingDocumentTable">Accounting document table.</param>
    private void Reset(MAcctSchema accountingSchemaDefault, MTable accountingDocumentTable)
    {
        var today = TimeUtil.Trunc(DateTime.Now, TimeUtil.TRUNC_DAY);
        if (accountingSchemaDefault.AutoPeriodControl == "Y")
        {
            var temp = TimeUtil.AddDays(today, -accountingSchemaDefault.Period_OpenHistory) ?? today;
            if (GetDateAcct() is null || GetDateAcct() < temp)
            {
                SetDateAcct(temp);
                log.Info("DateAcct From set to: " + GetDateAcct());
            }

            temp = TimeUtil.AddDays(today, accountingSchemaDefault.Period_OpenFuture) ?? today;
            if (GetDateAcctTo() is null || GetDateAcctTo() > temp)
            {
                SetDateAcctTo(temp);
                log.Info("DateAcct To set to: " + GetDateAcctTo());
            }
        }

        var docBaseType = GetDocumentBaseType(accountingDocumentTable.GetID(), accountingDocumentTable.GetTableName());
        var dateAccountingColumn = GetDateAcct(accountingDocumentTable.GetID());
        var resetProcessing = new System.Text.StringBuilder();

        //	In auto period control the deletion above is not restricted to open periods, so the
        //	reset must cover the same period scope; manual period control keeps the open-period filter.
        var periodStatusCondition = accountingSchemaDefault.AutoPeriodControl == "Y"
            ? ""
            : " AND pc.PeriodStatus = ?";

        resetProcessing.Append("UPDATE ").Append(accountingDocumentTable.GetTableName()).Append(" SET Processing=? WHERE AD_Client_ID=? AND (Processing<>? OR Processing IS NULL)");

        if (dateAccountingColumn is null)
        {
            //	The table has no accounting or business date column to scope the period filter on;
            //	only unlock the documents and leave every posted document untouched.
            Trx.Run(trxName =>
            {
                var unlockedOnly = DB.ExecuteUpdate(resetProcessing.ToString(),
                    new object?[] { "N", GetClientId(), "N" }, trxName);
                log.Fine(accountingDocumentTable.GetTableName() + " - Unlocked=" + unlockedOnly
                         + " - no date column available, posted documents left untouched");
            });
            log.Warning(accountingDocumentTable.GetTableName()
                        + " has no accounting date column; the accounting reset was skipped for this table");
            return;
        }

        //	Runtime values are bound as parameters; only structural names (table, column) and the
        //	internally generated docBaseType and period-status fragments stay in the statement text.
        var resetUpdateParameters = new List<object?>();
        var resetUpdate = new System.Text.StringBuilder();
        resetUpdate.Append("UPDATE ").Append(accountingDocumentTable.GetTableName())
            .Append(" SET Posted=? WHERE AD_Client_ID=?")
            .Append(" AND (Posted NOT IN (?,?) OR Posted IS NULL) ");
        resetUpdateParameters.Add("N");
        resetUpdateParameters.Add(GetClientId());
        resetUpdateParameters.Add("Y");
        resetUpdateParameters.Add("N");

        //	Validate that period is open for this document and document type base
        resetUpdate.Append(" AND EXISTS (SELECT 1 FROM  C_Period p INNER JOIN C_PeriodControl pc ON (p.C_Period_ID=pc.C_Period_ID) WHERE");
        resetUpdate.Append(" p.AD_Client_ID=? AND ");
        resetUpdateParameters.Add(GetClientId());
        if (accountingSchemaDefault.AutoPeriodControl != "Y")
        {
            resetUpdateParameters.Add("O");
        }

        resetUpdate.Append(dateAccountingColumn).Append(" >= p.StartDate AND ").Append(dateAccountingColumn).Append(" <= p.EndDate ");
        resetUpdate.Append(periodStatusCondition).Append(" AND pc.DocBaseType ").Append(docBaseType);
        if (GetDateAcct() is not null)
        {
            resetUpdate.Append(" AND ").Append(dateAccountingColumn).Append(" >= ?");
            resetUpdateParameters.Add(GetDateAcct());
        }

        if (GetDateAcctTo() is not null)
        {
            resetUpdate.Append(" AND ").Append(dateAccountingColumn).Append(" <= ?");
            resetUpdateParameters.Add(GetDateAcctTo());
        }

        resetUpdate.Append(")");

        //	Validate that document is posted
        var resetUpdateMarkedAsPostedParameters = new List<object?>();
        var resetUpdateMarkedAsPosted = new System.Text.StringBuilder();
        resetUpdateMarkedAsPosted.Append("UPDATE ")
            .Append(accountingDocumentTable.GetTableName()).Append(" SET Posted=? WHERE AD_Client_ID=?");
        resetUpdateMarkedAsPostedParameters.Add("N");
        resetUpdateMarkedAsPostedParameters.Add(GetClientId());
        resetUpdateMarkedAsPosted.Append(" AND Posted=? AND NOT EXISTS (SELECT 1 FROM Fact_Acct fa  WHERE AD_Table_ID=")
            .Append("? AND Record_ID=").Append(accountingDocumentTable.GetTableName()).Append(".").Append(accountingDocumentTable.GetTableName()).Append("_ID)");
        resetUpdateMarkedAsPostedParameters.Add("Y");
        resetUpdateMarkedAsPostedParameters.Add(accountingDocumentTable.GetID());
        resetUpdateMarkedAsPosted.Append(" AND EXISTS (SELECT 1 FROM  C_Period p INNER JOIN C_PeriodControl pc ON (p.C_Period_ID=pc.C_Period_ID) WHERE ");
        resetUpdateMarkedAsPosted.Append("p.AD_Client_ID=? AND ");
        resetUpdateMarkedAsPostedParameters.Add(GetClientId());
        if (accountingSchemaDefault.AutoPeriodControl != "Y")
        {
            resetUpdateMarkedAsPostedParameters.Add("O");
        }

        resetUpdateMarkedAsPosted.Append(dateAccountingColumn).Append(" >= p.StartDate AND ").Append(dateAccountingColumn).Append(" <= p.EndDate ");
        resetUpdateMarkedAsPosted.Append(periodStatusCondition).Append(" AND pc.DocBaseType ").Append(docBaseType);
        if (GetDateAcct() is not null)
        {
            resetUpdateMarkedAsPosted.Append(" AND ").Append(dateAccountingColumn).Append(" >= ?");
            resetUpdateMarkedAsPostedParameters.Add(GetDateAcct());
        }

        if (GetDateAcctTo() is not null)
        {
            resetUpdateMarkedAsPosted.Append(" AND ").Append(dateAccountingColumn).Append(" <= ?");
            resetUpdateMarkedAsPostedParameters.Add(GetDateAcctTo());
        }

        resetUpdateMarkedAsPosted.Append(")");

        var unlocked = 0;
        var invalid = 0;
        var invalidMarkedAsPosted = 0;
        Trx.Run(trxName =>
        {
            unlocked = DB.ExecuteUpdate(resetProcessing.ToString(), new object?[] { "N", GetClientId(), "N" }, trxName);
            invalid = DB.ExecuteUpdate(resetUpdate.ToString(), [.. resetUpdateParameters], trxName);
            invalidMarkedAsPosted = DB.ExecuteUpdate(resetUpdateMarkedAsPosted.ToString(),
                [.. resetUpdateMarkedAsPostedParameters], trxName);
        });

        if (unlocked + invalid + invalidMarkedAsPosted != 0)
        {
            log.Fine(accountingDocumentTable.GetTableName() + " - Unlocked=" + unlocked + " - Invalid=" + invalid
                     + " Invalid marked as posted=" + invalidMarkedAsPosted);
        }

        countReset += unlocked + invalid + invalidMarkedAsPosted;
    }   //	reset

    /// <summary>
    /// Delete Accounting Table where period status is open and update count.
    /// </summary>
    /// <param name="accountingSchemaDefault">Accounting schema.</param>
    /// <param name="accountingDocumentTable">Accounting document table.</param>
    private void Delete(MAcctSchema accountingSchemaDefault, MTable accountingDocumentTable)
    {
        var today = TimeUtil.Trunc(DateTime.Now, TimeUtil.TRUNC_DAY);
        if (accountingSchemaDefault.AutoPeriodControl == "Y")
        {
            var temp = TimeUtil.AddDays(today, -accountingSchemaDefault.Period_OpenHistory) ?? today;
            if (GetDateAcct() is null || GetDateAcct() < temp)
            {
                SetDateAcct(temp);
                log.Info("DateAcct From set to: " + GetDateAcct());
            }

            temp = TimeUtil.AddDays(today, accountingSchemaDefault.Period_OpenFuture) ?? today;
            if (GetDateAcctTo() is null || GetDateAcctTo() > temp)
            {
                SetDateAcctTo(temp);
                log.Info("DateAcct To set to: " + GetDateAcctTo());
            }
        }

        var docBaseType = GetDocumentBaseType(accountingDocumentTable.GetID(), accountingDocumentTable.GetTableName());
        if (docBaseType is null)
        {
            var s = accountingDocumentTable.GetTableName() + ": Unknown DocBaseType";
            log.Severe(s);
            AddLog(s);
            docBaseType = "";
            return;
        }

        docBaseType = " AND pc.DocBaseType " + docBaseType;

        //	Fact
        var deleteStatementParameters = new List<object?>();
        var deleteStatement = new System.Text.StringBuilder("DELETE FROM Fact_Acct ");
        deleteStatement.Append("WHERE Fact_Acct.AD_Client_ID=? AND AD_Table_ID=?");
        deleteStatementParameters.Add(GetClientId());
        deleteStatementParameters.Add(accountingDocumentTable.GetID());
        //	Do not delete facts of documents that are being posted right now; a concurrent
        //	posting committed between the deletion and the reset below would leave the document
        //	unposted with new facts, which can be accounted again and duplicate accounting.
        deleteStatement.Append(" AND NOT EXISTS (SELECT 1 FROM ").Append(accountingDocumentTable.GetTableName()).Append(" d ")
            .Append("WHERE d.").Append(accountingDocumentTable.GetTableName()).Append("_ID = Fact_Acct.Record_ID AND d.Processing=?)");
        deleteStatementParameters.Add("Y");
        if (accountingSchemaDefault.AutoPeriodControl != "Y")
        {
            deleteStatement.Append(" AND EXISTS (SELECT 1 FROM C_PeriodControl pc ")
                .Append(" WHERE pc.AD_Client_ID=? AND pc.PeriodStatus = ?").Append(docBaseType)
                .Append(" AND Fact_Acct.C_Period_ID=pc.C_Period_ID)");
        }
        else
        {
            deleteStatement.Append(" AND EXISTS (SELECT 1 FROM C_PeriodControl pc ")
                .Append(" WHERE pc.AD_Client_ID=? AND Fact_Acct.C_Period_ID=pc.C_Period_ID)");
        }

        deleteStatementParameters.Add(GetClientId());
        if (accountingSchemaDefault.AutoPeriodControl != "Y")
        {
            deleteStatementParameters.Add("O");
        }

        if (GetDateAcct() is not null)
        {
            deleteStatement.Append(" AND Fact_Acct.DateAcct >= ?");
            deleteStatementParameters.Add(GetDateAcct());
        }

        if (GetDateAcctTo() is not null)
        {
            deleteStatement.Append(" AND Fact_Acct.DateAcct <= ?");
            deleteStatementParameters.Add(GetDateAcctTo());
        }

        log.Log(LogLevel.Fine, deleteStatement.ToString());
        var deleted = 0;
        Trx.Run(trxName => deleted = DB.ExecuteUpdate(deleteStatement.ToString(), [.. deleteStatementParameters], trxName));

        //
        log.Info(accountingDocumentTable.GetTableName() + "( ID : " + accountingDocumentTable.GetID() + ") - Deleted=" + deleted);
        var s2 = "@" + accountingDocumentTable.GetTableName() + "_ID@ - @Deleted@=" + deleted;
        AddLog(s2);
        //
        countDelete += deleted;
    }   //	delete

    /// <summary>
    /// Resolves the accounting date column of a document table from AD_Column metadata.
    /// </summary>
    /// <param name="tableId">AD_Table_ID.</param>
    /// <returns>The column name, or <see langword="null"/> when the table has none.</returns>
    public string? GetDateAcct(int tableId)
    {
        //	Resolve the accounting date column from AD_Column metadata instead of reflecting over
        //	the document Doc class (Doc.getDateAcctColumnName -> Class.forName). Reflection is
        //	unreliable here: a table whose Doc class is absent (PP_Cost_Collector) or whose Doc
        //	class depends on a package that is not on the classpath (A_Asset_Disposed) makes
        //	Class.forName return null or throw a NoClassDefFoundError (a LinkageError, not a
        //	ClassNotFoundException), which would abort the reset for the whole table.
        if (HasActiveColumn(tableId, MFactAcct.COLUMNNAME_DateAcct))
        {
            return MFactAcct.COLUMNNAME_DateAcct;
        }

        //	Some posted document tables have no accounting date column (e.g. PP_Order, DD_Order,
        //	C_BankStatement). Fall back to the first business date column registered for the
        //	table that its Doc class uses as the accounting date (Doc_PPOrder/Doc_DDOrder use
        //	DateOrdered, Doc_Movement/Doc_Inventory/Doc_Production/Doc_ProductionBatch/
        //	Doc_ProjectIssue use MovementDate, Doc_Requisition uses DateDoc, Doc_BankStatement
        //	uses StatementDate). Return null when the table has none, so the caller can skip it
        //	instead of building an update against a column that does not exist.
        foreach (var candidate in new[]
                 {
                     "DateOrdered", "MvtDate", "MovementDate", "StatementDate", "DateDoc", "DatePromised",
                     "DateInvoiced"
                 })
        {
            if (HasActiveColumn(tableId, candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Whether the table has an active column with that name.</summary>
    /// <param name="tableId">AD_Table_ID.</param>
    /// <param name="columnName">AD_Column.ColumnName.</param>
    /// <returns>Whether the column exists and is active.</returns>
    private bool HasActiveColumn(int tableId, string columnName)
    {
        var whereClause = X_AD_Column.COLUMNNAME_AD_Table_ID + "=? "
                          + "AND " + X_AD_Column.COLUMNNAME_ColumnName + "=? "
                          + "AND " + X_AD_Column.COLUMNNAME_IsActive + "=?";
        //	Java Query.firstId() returns -1 (not 0) when the query matches no row, so it tests > 0.
        return new Query(GetCtx(), X_AD_Column.Table_Name, whereClause, Get_TrxName())
            .SetParameters(tableId, columnName, "Y")
            .First<X_AD_Column>() is not null;
    }

    /// <summary>Returns the document base type filter fragment for a table.</summary>
    /// <param name="tableId">AD_Table_ID.</param>
    /// <param name="tableName">Table name (only used by Java's log messages; kept for signature parity).</param>
    /// <returns>The SQL fragment used after <c>pc.DocBaseType</c>.</returns>
    public string? GetDocumentBaseType(int tableId, string? tableName)
    {
        _ = tableName;
        string docBaseType;
        if (tableId == X_C_Invoice.Table_ID)
        {
            docBaseType = "IN ('" + DOCBASETYPE_APInvoice
                          + "','" + DOCBASETYPE_APCreditMemo
                          + "','" + DOCBASETYPE_ARInvoice
                          + "','" + DOCBASETYPE_ARCreditMemo
                          + "','" + DOCBASETYPE_ARProFormaInvoice + "')";
        }
        else if (tableId == X_M_InOut.Table_ID)
        {
            docBaseType = "IN ('" + DOCBASETYPE_MaterialDelivery
                          + "','" + DOCBASETYPE_MaterialReceipt + "')";
        }
        else if (tableId == X_C_Payment.Table_ID)
        {
            docBaseType = "IN ('" + DOCBASETYPE_APPayment
                          + "','" + DOCBASETYPE_ARReceipt + "')";
        }
        else if (tableId == X_C_Order.Table_ID)
        {
            docBaseType = "IN ('" + DOCBASETYPE_SalesOrder
                          + "','" + DOCBASETYPE_PurchaseOrder + "')";
        }
        else if (tableId == X_C_ProjectIssue.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_ProjectIssue + "'";
        }
        else if (tableId == X_C_BankStatement.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_BankStatement + "'";
        }
        else if (tableId == X_C_Cash.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_CashJournal + "'";
        }
        else if (tableId == X_C_AllocationHdr.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_PaymentAllocation + "'";
        }
        else if (tableId == X_GL_Journal.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_GLJournal + "'";
        }
        //	else if (AD_Table_ID == M.Table_ID)
        //		docBaseType = "= '" + DOCBASETYPE_GLDocument + "'";
        else if (tableId == X_M_Movement.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_MaterialMovement + "'";
        }
        else if (tableId == X_M_Requisition.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_PurchaseRequisition + "'";
        }
        else if (tableId == X_M_Inventory.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_MaterialPhysicalInventory + "'";
        }
        else if (tableId == X_M_Production.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_MaterialProduction + "'";
        }
        else if (tableId == X_M_MatchInv.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_MatchInvoice + "'";
        }
        else if (tableId == X_M_MatchPO.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_MatchPO + "'";
        }
        else if (tableId == X_PP_Order.Table_ID)
        {
            docBaseType = "IN ('" + DOCBASETYPE_ManufacturingOrder
                          + "','" + DOCBASETYPE_MaintenanceOrder
                          + "','" + DOCBASETYPE_QualityOrder + "')";
        }
        else if (tableId == X_PP_Cost_Collector.Table_ID)
        {
            docBaseType = "IN ('" + DOCBASETYPE_ManufacturingCostCollector + "')";
        }
        else if (tableId == X_DD_Order.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_DistributionOrder + "'";
        }
        else if (tableId == X_HR_Process.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_Payroll + "'";
        }
        else if (tableId == X_PP_Cost_Collector.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_ManufacturingCostCollector + "'";
        }
        else if (tableId == X_A_Asset_Addition.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_FixedAssetsAddition + "'";
        }
        else if (tableId == X_A_Depreciation_Entry.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_FixedAssetsDisposal + "'";
        }
        else if (tableId == X_A_Asset_Disposed.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_FixedAssetsDepreciation + "'";
        }
        else if (tableId == X_M_ProductionBatch.Table_ID)
        {
            docBaseType = "= '" + DOCBASETYPE_ManufacturingPlannedOrder + "'";
        }
        else
        {
            docBaseType = "IS NOT NULL ";
        }

        return docBaseType;
    }
}   //	FactAcctReset
