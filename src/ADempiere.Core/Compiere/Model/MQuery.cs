using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Query restriction container that produces SQL WHERE clauses.
/// Port of <c>org.compiere.model.MQuery</c>, including its <c>Restriction</c> helper type.
/// </summary>
/// <remarks>
/// Deviation: Java formats string/date values with the database-specific <c>DB.TO_STRING</c>/<c>DB.TO_DATE</c>; those
/// adapters are not ported yet, so the port emits standard SQL quoted literals here (single quotes doubled, dates as
/// ISO <c>yyyy-MM-dd HH:mm:ss</c>).
/// </remarks>
public class MQuery
{
    /// <summary>Equal.</summary>
    public const string EQUAL = "=";
    /// <summary>Equal index.</summary>
    public const int EQUAL_INDEX = 0;
    /// <summary>Not equal.</summary>
    public const string NOT_EQUAL = "!=";
    /// <summary>Not equal index.</summary>
    public const int NOT_EQUAL_INDEX = 1;
    /// <summary>Like.</summary>
    public const string LIKE = " LIKE ";
    /// <summary>Not like.</summary>
    public const string NOT_LIKE = " NOT LIKE ";
    /// <summary>Greater.</summary>
    public const string GREATER = ">";
    /// <summary>Greater or equal.</summary>
    public const string GREATER_EQUAL = ">=";
    /// <summary>Less.</summary>
    public const string LESS = "<";
    /// <summary>Less or equal.</summary>
    public const string LESS_EQUAL = "<=";
    /// <summary>Between.</summary>
    public const string BETWEEN = " BETWEEN ";
    /// <summary>Between index.</summary>
    public const int BETWEEN_INDEX = 8;
    /// <summary>Not null.</summary>
    public const string NOT_NULL = " IS NOT NULL ";
    /// <summary>Null.</summary>
    public const string NULL = " IS NULL ";

    /// <summary>Operators for strings.</summary>
    public static readonly ValueNamePair[] OPERATORS =
    [
        new(EQUAL, " = "),
        new(NOT_EQUAL, " != "),
        new(LIKE, " ~ "),
        new(NOT_LIKE, " !~ "),
        new(GREATER, " > "),
        new(GREATER_EQUAL, " >= "),
        new(LESS, " < "),
        new(LESS_EQUAL, " <= "),
        new(BETWEEN, " >-< "),
        new(NULL, " NULL "),
        new(NOT_NULL, " !NULL ")
    ];

    /// <summary>Operators for ids.</summary>
    public static readonly ValueNamePair[] OPERATORS_ID =
    [
        new(EQUAL, " = "),
        new(NOT_EQUAL, " != "),
        new(GREATER, " > "),
        new(GREATER_EQUAL, " >= "),
        new(LESS, " < "),
        new(LESS_EQUAL, " <= "),
        new(BETWEEN, " >-< ")
    ];

    /// <summary>Operators for booleans.</summary>
    public static readonly ValueNamePair[] OPERATORS_YN =
    [
        new(EQUAL, " = ")
    ];

    private const string NEWRECORD = "2=3";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MQuery));

    private readonly List<Restriction> m_list = [];
    private string? m_TableName;
    private int m_AD_PInstance_ID;
    private int m_windowNo;
    private int m_recordCount = 999999;
    private bool m_newRecord;
    private string? m_zoomTable;
    private string? m_zoomColumn;
    private object? m_zoomValue;

    /// <summary>Creates a query without a table name.</summary>
    public MQuery()
    {
    }

    /// <summary>Creates a query for a table name.</summary>
    public MQuery(string? tableName)
    {
        m_TableName = tableName;
    }

    /// <summary>Creates a query using the table name of <paramref name="adTableId"/>.</summary>
    public MQuery(int adTableId)
    {
        m_TableName = MTable.GetTableName(Env.GetCtx(), adTableId);
    }

    /// <summary>Builds a query from the parameters of a process instance.</summary>
    public static MQuery Get(IDictionary<string, object?> ctx, int adPInstanceId, string? tableName)
    {
        Log.Info("AD_PInstance_ID=" + adPInstanceId + ", TableName=" + tableName);

        var query = new MQuery(tableName);

        // Temporary tables: add qualifier (not displayed).
        var isTemporaryTable = false;
        var table = tableName is null ? null : MTable.Get(ctx, tableName);
        var translationTableName = tableName ?? "";

        if (!Env.IsBaseLanguage(ctx, tableName) && (tableName ?? "").ToLowerInvariant().EndsWith("_v", StringComparison.Ordinal))
        {
            var hasVirtualTable = IsTableOrViewExists(translationTableName + "t");
            if (hasVirtualTable)
            {
                translationTableName += "t";
            }
        }

        if (table?.GetColumn("AD_PInstance_ID") is not null)
        {
            // BR [ 236 ]
            query.AddRestriction(translationTableName + ".AD_PInstance_ID=" + adPInstanceId, true);
            isTemporaryTable = true;
        }

        var isFinancialReport = tableName is "T_Report" or "T_ReportStatement";
        query.m_AD_PInstance_ID = adPInstanceId;

        // How many rows do we have?
        const string CountSql = "SELECT COUNT(*) FROM AD_PInstance_Para WHERE AD_PInstance_ID=?";
        var rows = DB.GetSQLValue(null, CountSql, adPInstanceId);
        if (rows < 1)
        {
            return query;
        }

        var translation = !Env.IsBaseLanguage(ctx, "AD_Process_Para");
        var sql = !translation
            ? "SELECT ip.ParameterName,ip.P_String,ip.P_String_To,"
              + "ip.P_Number,ip.P_Number_To,"
              + "ip.P_Date,ip.P_Date_To, ip.Info,ip.Info_To, "
              + "pp.Name, pp.IsRange "
              + "FROM AD_PInstance_Para ip, AD_PInstance i, AD_Process_Para pp "
              + "WHERE i.AD_PInstance_ID=ip.AD_PInstance_ID"
              + " AND pp.AD_Process_ID=i.AD_Process_ID"
              + " AND pp.ColumnName=ip.ParameterName"
              + " AND pp.IsActive='Y'"
              + " AND ip.AD_PInstance_ID=?"
            : "SELECT ip.ParameterName,ip.P_String,ip.P_String_To, ip.P_Number,ip.P_Number_To,"
              + "ip.P_Date,ip.P_Date_To, ip.Info,ip.Info_To, "
              + "ppt.Name, pp.IsRange "
              + "FROM AD_PInstance_Para ip, AD_PInstance i, AD_Process_Para pp, AD_Process_Para_Trl ppt "
              + "WHERE i.AD_PInstance_ID=ip.AD_PInstance_ID"
              + " AND pp.AD_Process_ID=i.AD_Process_ID"
              + " AND pp.ColumnName=ip.ParameterName"
              + " AND pp.IsActive='Y'"
              + " AND pp.AD_Process_Para_ID=ppt.AD_Process_Para_ID"
              + " AND ip.AD_PInstance_ID=?"
              + " AND ppt.AD_Language=?";

        var parameters = translation
            ? new object?[] { adPInstanceId, Env.GetAD_Language(ctx) }
            : new object?[] { adPInstanceId };

        try
        {
            using var statement = DB.PrepareStatement(sql, parameters);
            using var reader = statement.ExecuteReader();

            for (var row = 0; reader.Read(); row++)
            {
                if (row == rows)
                {
                    Log.Log(LogLevel.Severe, "(Parameter) - more rows than expected");
                    break;
                }

                var parameterName = reader.GetString(0);
                var pString = reader.IsDBNull(1) ? null : reader.GetString(1);
                var pStringTo = reader.IsDBNull(2) ? null : reader.GetString(2);

                double? pNumber = reader.IsDBNull(3) ? null : reader.GetDouble(3);
                double? pNumberTo = reader.IsDBNull(4) ? null : reader.GetDouble(4);

                DateTime? pDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5);
                DateTime? pDateTo = reader.IsDBNull(6) ? null : reader.GetDateTime(6);

                var info = reader.IsDBNull(7) ? null : reader.GetString(7);
                var infoTo = reader.IsDBNull(8) ? null : reader.GetString(8);

                var name = reader.IsDBNull(9) ? null : reader.GetString(9);
                var isRange = !reader.IsDBNull(10) && reader.GetString(10) == "Y";

                Log.Fine(parameterName + " S=" + pString + " N=" + pNumber + " D=" + pDate);

                // Check whether the parameter exists as a column of our table.
                // This condition applies only to temporary tables.
                if (isTemporaryTable && !isFinancialReport && table is not null
                    && table.GetColumn(parameterName) is null)
                {
                    Log.Info("Skip parameter " + parameterName + " because there is no column in table " + tableName);
                    continue;
                }

                if (table is not null && table.GetColumn(parameterName) is { } column
                    && !string.IsNullOrEmpty(column.GetColumnSQL()))
                {
                    parameterName = column.GetColumnSQL()!;
                }

                if (pString is not null)
                {
                    if (pStringTo is null)
                    {
                        if (!pString.Contains('%', StringComparison.Ordinal))
                        {
                            query.AddRestriction(parameterName, EQUAL, pString, name, info);
                        }
                        else
                        {
                            query.AddRestriction(parameterName, LIKE, pString, name, info);
                        }
                    }
                    else
                    {
                        query.AddRangeRestriction(parameterName, pString, pStringTo, name, info, infoTo);
                    }
                }
                else if (pNumber is not null || pNumberTo is not null)
                {
                    if (pNumberTo is null)
                    {
                        query.AddRestriction(parameterName, isRange ? GREATER_EQUAL : EQUAL, pNumber, name, info);
                    }
                    else if (pNumber is null)
                    {
                        query.AddRestriction("TRUNC(" + parameterName + ")", LESS_EQUAL, pNumberTo, name, info);
                    }
                    else
                    {
                        query.AddRangeRestriction(parameterName, pNumber, pNumberTo, name, info, infoTo);
                    }
                }
                else if (pDate is not null || pDateTo is not null)
                {
                    if (pDateTo is null)
                    {
                        query.AddRestriction("TRUNC(" + parameterName + ", 'DD')",
                            isRange ? GREATER_EQUAL : EQUAL, pDate, name, info);
                    }
                    else if (pDate is null)
                    {
                        query.AddRestriction("TRUNC(" + parameterName + ", 'DD')", LESS_EQUAL, pDateTo, name, info);
                    }
                    else
                    {
                        query.AddRangeRestriction("TRUNC(" + parameterName + ", 'DD')",
                            pDate, pDateTo, name, info, infoTo);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
        }

        Log.Info(query.ToString());
        return query;
    }

    /// <summary>Whether the named table or view can be queried (Java's <c>DB.isTableOrViewExists</c>).</summary>
    private static bool IsTableOrViewExists(string tableName)
    {
        try
        {
            DB.GetSQLValue(null, "SELECT COUNT(*) FROM " + tableName);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Removes all restrictions added after instantiation (BR [ 236 ]).</summary>
    public void Clear()
    {
        if (GetAD_PInstance_ID() == 0)
        {
            return;
        }

        for (var i = 0; i < m_list.Count; i++)
        {
            if (!m_list[i].orignalClause)
            {
                m_list.RemoveAt(i);
            }
        }
    }

    /// <summary>Converts column synonyms to their real name.</summary>
    public static string? GetZoomColumnName(string? columnName)
    {
        if (columnName is null)
        {
            return null;
        }

        if (columnName == "SalesRep_ID")
        {
            return "AD_User_ID";
        }

        if (columnName == "C_DocTypeTarget_ID")
        {
            return "C_DocType_ID";
        }

        if (columnName == "Bill_BPartner_ID")
        {
            return "C_BPartner_ID";
        }

        if (columnName == "Bill_Location_ID")
        {
            return "C_BPartner_Location_ID";
        }

        if (columnName == "Account_ID")
        {
            return "C_ElementValue_ID";
        }

        if (columnName is "C_LocFrom_ID" or "C_LocTo_ID")
        {
            return "C_Location_ID";
        }

        // Fix "*_To" columns.
        if (columnName.ToUpperInvariant().EndsWith("TO_ID", StringComparison.Ordinal))
        {
            return columnName[..^5] + "_ID";
        }

        if (columnName.ToUpperInvariant().EndsWith("_TO_ID", StringComparison.Ordinal))
        {
            return columnName[..^6] + "_ID";
        }

        if (columnName is "AD_OrgBP_ID" or "AD_OrgTrx_ID")
        {
            return "AD_Org_ID";
        }

        return columnName;
    }

    /// <summary>Derives the table name from a column name (drops <c>_ID</c>).</summary>
    public static string? GetZoomTableName(string? columnName)
    {
        var tableName = GetZoomColumnName(columnName);
        var index = tableName?.LastIndexOf("_ID", StringComparison.Ordinal) ?? -1;
        return index != -1 ? tableName![..index] : tableName;
    }

    /// <summary>Creates a simple equal query.</summary>
    public static MQuery GetEqualQuery(string columnName, object? value)
    {
        var query = new MQuery();
        query.AddRestriction(columnName, EQUAL, value);
        query.SetRecordCount(1); // Guess
        return query;
    }

    /// <summary>Creates a simple equal query for an id.</summary>
    public static MQuery GetEqualQuery(string columnName, int value)
    {
        var query = new MQuery();
        if (columnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            query.SetTableName(columnName[..^3]);
        }

        query.AddRestriction(columnName, EQUAL, value);
        query.SetRecordCount(1); // Guess
        return query;
    }

    /// <summary>Creates a query that matches no records.</summary>
    public static MQuery GetNoRecordQuery(string? tableName, bool newRecord)
    {
        var query = new MQuery(tableName);
        query.AddRestriction(newRecord ? NEWRECORD : "1=2");
        query.SetRecordCount(0);
        return query;
    }

    /// <summary>The record count (default 999999).</summary>
    public int GetRecordCount() => m_recordCount;

    /// <summary>Sets the record count.</summary>
    public void SetRecordCount(int count) => m_recordCount = count;

    /// <summary>Adds a typed restriction.</summary>
    public void AddRestriction(string columnName, string op, object? code, string? infoName, string? infoDisplay,
        bool andCondition, int depth)
        => m_list.Add(new Restriction(columnName, op, code, infoName, infoDisplay, andCondition, depth));

    /// <summary>Adds a typed restriction (AND).</summary>
    public void AddRestriction(string columnName, string op, object? code, string? infoName, string? infoDisplay)
        => m_list.Add(new Restriction(columnName, op, code, infoName, infoDisplay, true, 0));

    /// <summary>Adds a typed restriction.</summary>
    public void AddRestriction(string columnName, string op, object? code)
        => m_list.Add(new Restriction(columnName, op, code, null, null, true, 0));

    /// <summary>Adds a typed restriction for an id.</summary>
    public void AddRestriction(string columnName, string op, int code)
        => m_list.Add(new Restriction(columnName, op, code, null, null, true, 0));

    /// <summary>Adds a range restriction.</summary>
    public void AddRangeRestriction(string columnName, object? code, object? codeTo,
        string? infoName, string? infoDisplay, string? infoDisplayTo, bool andCondition, int depth)
        => m_list.Add(new Restriction(columnName, code, codeTo, infoName, infoDisplay, infoDisplayTo, andCondition, depth));

    /// <summary>Adds a range restriction.</summary>
    public void AddRangeRestriction(string columnName, object? code, object? codeTo,
        string? infoName, string? infoDisplay, string? infoDisplayTo)
        => m_list.Add(new Restriction(columnName, code, codeTo, infoName, infoDisplay, infoDisplayTo, true, 0));

    /// <summary>Adds a range restriction.</summary>
    public void AddRangeRestriction(string columnName, object? code, object? codeTo)
        => m_list.Add(new Restriction(columnName, code, codeTo, null, null, null, true, 0));

    /// <summary>Adds an existing restriction.</summary>
    protected void AddRestriction(Restriction restriction) => m_list.Add(restriction);

    /// <summary>Adds a raw WHERE clause.</summary>
    public void AddRestriction(string? whereClause, bool andCondition, int joinDepth)
    {
        if (string.IsNullOrWhiteSpace(whereClause))
        {
            return;
        }

        m_list.Add(new Restriction(whereClause, andCondition, joinDepth));
        m_newRecord = whereClause == NEWRECORD;
    }

    /// <summary>Adds a raw WHERE clause.</summary>
    public void AddRestriction(string? whereClause) => AddRestriction(whereClause, false);

    /// <summary>Adds a raw WHERE clause, marking it as an original parameter.</summary>
    public void AddRestriction(string? whereClause, bool originalClause)
    {
        if (string.IsNullOrWhiteSpace(whereClause))
        {
            return;
        }

        m_list.Add(new Restriction(whereClause, true, 0, originalClause));
        m_newRecord = whereClause == NEWRECORD;
    }

    /// <summary>Whether this is a new-record query.</summary>
    public bool IsNewRecordQuery() => m_newRecord;

    /// <summary>The WHERE clause.</summary>
    public string GetWhereClause() => GetWhereClause(false);

    /// <summary>The WHERE clause, optionally fully qualified with the table name.</summary>
    public string GetWhereClause(bool fullyQualified)
    {
        var currentDepth = 0;
        var qualified = fullyQualified;
        if (qualified && string.IsNullOrEmpty(m_TableName))
        {
            qualified = false;
        }

        var sb = new StringBuilder();

        // BF[2945715]
        if (!IsActive())
        {
            return sb.ToString();
        }

        sb.Append('(');
        for (var i = 0; i < m_list.Count; i++)
        {
            var r = m_list[i];
            if (i != 0)
            {
                sb.Append(r.andCondition ? " AND " : " OR ");
            }

            for (; currentDepth < r.joinDepth; currentDepth++)
            {
                sb.Append('(');
            }

            sb.Append(qualified ? r.GetSQL(m_TableName) : r.GetSQL(null));

            for (; currentDepth > r.joinDepth; currentDepth--)
            {
                sb.Append(')');
            }
        }

        // Close brackets.
        for (; currentDepth > 0; currentDepth--)
        {
            sb.Append(')');
        }

        sb.Append(')');
        return sb.ToString();
    }

    /// <summary>The printable query info.</summary>
    public string GetInfo()
    {
        var sb = new StringBuilder();
        var currentDepth = 0;
        if (m_TableName is not null)
        {
            sb.Append(m_TableName).Append(": ");
        }

        for (var i = 0; i < m_list.Count; i++)
        {
            var r = m_list[i];
            for (; currentDepth < r.joinDepth; currentDepth++)
            {
                sb.Append('(');
            }

            for (; currentDepth > r.joinDepth; currentDepth--)
            {
                sb.Append(')');
            }

            if (i != 0)
            {
                sb.Append(r.andCondition ? " AND " : " OR ");
            }

            sb.Append(r.GetInfoName()).Append(r.GetInfoOperator()).Append(r.GetInfoDisplayAll());
        }

        for (; currentDepth > 0; currentDepth--)
        {
            sb.Append(')');
        }

        return sb.ToString();
    }

    /// <summary>The WHERE clause of one restriction.</summary>
    public string GetWhereClause(int index)
        => index >= 0 && index < m_list.Count ? m_list[index].GetSQL(null) : "";

    /// <summary>The number of restrictions.</summary>
    public int GetRestrictionCount() => m_list.Count;

    /// <summary>Whether any restriction exists.</summary>
    public bool IsActive() => m_list.Count != 0;

    /// <summary>The table name.</summary>
    public string? GetTableName() => m_TableName;

    /// <summary>Sets the table name.</summary>
    public void SetTableName(string? tableName) => m_TableName = tableName;

    /// <summary>The column name of a restriction.</summary>
    public string? GetColumnName(int index)
        => index >= 0 && index < m_list.Count ? m_list[index].ColumnName : null;

    /// <summary>The code of a restriction.</summary>
    public object? GetColumnCode(int index) => GetCode(index);

    /// <summary>Sets the column name of a restriction.</summary>
    protected void SetColumnName(int index, string? columnName)
    {
        if (index < 0 || index >= m_list.Count)
        {
            return;
        }

        m_list[index].ColumnName = columnName;
    }

    /// <summary>The operator of a restriction.</summary>
    public string? GetOperator(int index) => index >= 0 && index < m_list.Count ? m_list[index].Operator : null;

    /// <summary>The code of a restriction.</summary>
    public object? GetCode(int index) => index >= 0 && index < m_list.Count ? m_list[index].Code : null;

    /// <summary>The display of a restriction.</summary>
    public string? GetInfoDisplay(int index) => index >= 0 && index < m_list.Count ? m_list[index].InfoDisplay : null;

    /// <summary>The "to" display of a range restriction.</summary>
    public string? GetInfoDisplay_To(int index) => index >= 0 && index < m_list.Count ? m_list[index].InfoDisplay_to : null;

    /// <summary>The info name of a restriction.</summary>
    public string? GetInfoName(int index) => index >= 0 && index < m_list.Count ? m_list[index].GetInfoName() : null;

    /// <summary>The printable operator of a restriction.</summary>
    public string? GetInfoOperator(int index) => index >= 0 && index < m_list.Count ? m_list[index].GetInfoOperator() : null;

    /// <summary>The display, optionally including the "to" value.</summary>
    public string? GetInfoDisplayAll(int index) => index >= 0 && index < m_list.Count ? m_list[index].GetInfoDisplayAll() : null;

    /// <inheritdoc />
    public override string ToString() => IsActive() ? GetWhereClause(true) : "MQuery[" + m_TableName + ",Restrictions=0]";

    /// <summary>The display name, translated when possible.</summary>
    public string? GetDisplayName(IDictionary<string, object?> ctx)
    {
        var keyColumn = m_TableName is not null ? m_TableName + "_ID" : GetColumnName(0);
        var retValue = keyColumn is null ? null : Msg.Translate(ctx, keyColumn);
        return !string.IsNullOrEmpty(retValue) ? retValue : m_TableName;
    }

    /// <summary>A deep copy of this query.</summary>
    public MQuery DeepCopy()
    {
        var newQuery = new MQuery(m_TableName);
        foreach (var restriction in m_list)
        {
            newQuery.m_list.Add(restriction.Copy());
        }

        return newQuery;
    }

    /// <summary>The process-instance id this query was built from.</summary>
    public int GetAD_PInstance_ID() => m_AD_PInstance_ID;

    /// <summary>Sets the zoom table name.</summary>
    public void SetZoomTableName(string? tableName) => m_zoomTable = tableName;

    /// <summary>The zoom table name.</summary>
    public string? GetZoomTableName() => m_zoomTable;

    /// <summary>Sets the zoom column name.</summary>
    public void SetZoomColumnName(string? column) => m_zoomColumn = column;

    /// <summary>The zoom column name.</summary>
    public string? GetZoomColumnName() => m_zoomColumn;

    /// <summary>Sets the zoom value.</summary>
    public void SetZoomValue(object? value) => m_zoomValue = value;

    /// <summary>The zoom value.</summary>
    public object? GetZoomValue() => m_zoomValue;

    /// <summary>The window number.</summary>
    public int GetWindowNo() => m_windowNo;

    /// <summary>Sets the window number.</summary>
    public void SetWindowNo(int windowNo) => m_windowNo = windowNo;

    /// <summary>Quotes a string literal.</summary>
    private static string ToStringLiteral(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    /// <summary>Formats a date literal.</summary>
    private static string ToDateLiteral(DateTime value)
        => ToStringLiteral(value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));

    /// <summary>
    /// SQL restriction (Java's inner <c>Restriction</c> class).
    /// </summary>
    protected class Restriction
    {
        internal string? DirectWhereClause;
        internal string? ColumnName;
        internal string? InfoName;
        internal string? Operator;
        internal object? Code;
        internal string? InfoDisplay;
        internal object? Code_to;
        internal string? InfoDisplay_to;
        internal bool andCondition = true;
        internal int joinDepth;
        internal bool orignalClause;

        internal Restriction(string columnName, string op, object? code, string? infoName, string? infoDisplay,
            bool andCondition, int depth)
        {
            ColumnName = columnName.Trim();
            InfoName = infoName ?? ColumnName;
            this.andCondition = andCondition;
            joinDepth = depth < 0 ? 0 : depth;

            Operator = op;

            // Coerce the code: booleans become Y/N, key pairs their key, value pairs their value.
            Code = code switch
            {
                bool b => b ? "Y" : "N",
                KeyNamePair knp => knp.Key,
                ValueNamePair vnp => vnp.Value,
                _ => code
            };

            // Clean code.
            if (Code is string text)
            {
                if (text.StartsWith("'", StringComparison.Ordinal))
                {
                    Code = text[1..];
                }

                if (Code is string inner && inner.EndsWith("'", StringComparison.Ordinal))
                {
                    Code = inner[..^2];
                }
            }

            InfoDisplay = infoDisplay?.Trim() ?? code?.ToString();
            orignalClause = true;
        }

        internal Restriction(string columnName, object? code, object? codeTo, string? infoName, string? infoDisplay,
            string? infoDisplayTo, bool andCondition, int depth)
            : this(columnName, BETWEEN, code, infoName, infoDisplay, andCondition, depth)
        {
            Code_to = codeTo;
            if (Code_to is string text)
            {
                if (text.StartsWith("'", StringComparison.Ordinal))
                {
                    Code_to = text[1..];
                }

                if (Code_to is string inner && inner.EndsWith("'", StringComparison.Ordinal))
                {
                    Code_to = inner[..^2];
                }
            }

            InfoDisplay_to = infoDisplayTo?.Trim() ?? Code_to?.ToString();
            orignalClause = true;
        }

        internal Restriction(string whereClause, bool andCondition, int depth, bool originalClause)
        {
            DirectWhereClause = whereClause;
            this.andCondition = andCondition;
            joinDepth = depth;
            orignalClause = originalClause;
        }

        internal Restriction(string whereClause, bool andCondition, int depth)
            : this(whereClause, andCondition, depth, false)
        {
        }

        /// <summary>A copy of this restriction.</summary>
        internal Restriction Copy() => (Restriction)MemberwiseClone();

        /// <summary>The SQL construct for this restriction.</summary>
        public string GetSQL(string? tableName)
        {
            if (DirectWhereClause is not null)
            {
                return DirectWhereClause;
            }

            var sb = new StringBuilder();
            var columnName = ColumnName ?? "";
            if (!string.IsNullOrEmpty(tableName))
            {
                // Assumes REPLACE(INITCAP(variable),'s','X') or UPPER(variable).
                var pos = columnName.LastIndexOf('(') + 1; // Including (
                var end = columnName.IndexOf(')');

                if (columnName.Contains(tableName + ".", StringComparison.Ordinal))
                {
                    sb.Append(columnName);
                }
                else if (pos != 0 && end != -1)
                {
                    sb.Append(columnName[..pos])
                        .Append(tableName).Append('.').Append(columnName[pos..end])
                        .Append(columnName[end..]);
                }
                else
                {
                    sb.Append(tableName).Append('.').Append(columnName);
                }
            }
            else
            {
                sb.Append(columnName);
            }

            // NULL operator.
            var op = Operator ?? "";
            if ((op == "=" || op == "!=")
                && (Code is null || string.Equals(Code.ToString(), "NULL", StringComparison.OrdinalIgnoreCase)))
            {
                sb.Append(op == "=" ? " IS NULL " : " IS NOT NULL ");
            }
            else
            {
                sb.Append(op);
                if (op != NULL && op != NOT_NULL)
                {
                    sb.Append(Code switch
                    {
                        string text => ToStringLiteral(text),
                        DateTime date => ToDateLiteral(date),
                        _ => Code?.ToString()
                    });

                    // Between.
                    if (op == BETWEEN)
                    {
                        sb.Append(" AND ");
                        sb.Append(Code_to switch
                        {
                            string text => ToStringLiteral(text),
                            DateTime date => ToDateLiteral(date),
                            _ => Code_to?.ToString()
                        });
                    }
                }
            }

            return sb.ToString();
        }

        /// <inheritdoc />
        public override string ToString() => GetSQL(null);

        /// <summary>The info name.</summary>
        public string? GetInfoName() => InfoName;

        /// <summary>The printable operator.</summary>
        public string GetInfoOperator()
        {
            foreach (var pair in OPERATORS)
            {
                if (pair.Value == Operator)
                {
                    return pair.Name;
                }
            }

            return Operator ?? "";
        }

        /// <summary>The display, optionally including the "to" value.</summary>
        public string? GetInfoDisplayAll()
            => InfoDisplay_to is null ? InfoDisplay : InfoDisplay + " - " + InfoDisplay_to;
    }
}
