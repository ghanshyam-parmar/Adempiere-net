using System.Data.Common;
using System.Globalization;
using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using System.Reflection;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Print;

/// <summary>
/// Data engine: creates the SQL for a print format and loads the rows into <see cref="PrintData"/>
/// (including break and total rows).
/// Port of <c>org.compiere.print.DataEngine</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in
/// this port.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> â†’ <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// and <see cref="DbDataReader"/>, disposed with <c>using</c> instead of <c>DB.close(rs, pstmt)</c>.</item>
/// <item><c>ResultSet.wasNull()</c> â†’ <see cref="DbDataReader.IsDBNull(int)"/>; <c>java.sql.Timestamp</c> â†’ <see cref="DateTime"/>;
/// <c>java.io.Serializable</c> â†’ <see cref="object"/>; <c>Clob</c> â†’ the column value read through <see cref="DbDataReader.GetValue(int)"/>
/// (a CLR string when the provider maps text/CLOB to one).</item>
/// <item><c>ResultSet.getMetaData().getColumnClassName()</c> â†’ <see cref="DbDataReader.GetFieldType(int)"/> compared with
/// <see cref="string"/>.</item>
/// <item><c>ResultSet.isAfterLast()</c> â†’ a <see langword="null"/> reader argument, because <c>isAfterLast</c> differs from
/// <c>false</c> only once the rows are exhausted.</item>
/// <item><c>System.currentTimeMillis()</c> â†’ <see cref="Environment.TickCount64"/> (only differences are measured).</item>
/// <item><c>CLogMgt.isLevelFine()</c>/<c>isLevelFiner()</c> â†’ <c>CLogMgt.IsEnabled(LogLevel.Fine)</c>/<c>(LogLevel.Finer)</c>
/// (the port's <see cref="CLogMgt"/> has no dedicated predicates, as in <c>MCostQueue</c>).</item>
/// <item><c>java.util.TreeMap&lt;Integer, PrintDataColumn&gt;</c> with <c>higherKey</c>/<c>lowerKey</c>/<c>firstKey</c>/
/// <c>lastKey</c> â†’ a list of the column indexes sorted with the same comparator plus ordered scans
/// (<see cref="SortedDictionary{TKey,TValue}"/> neither has the navigation methods nor tolerates a comparator tie,
/// which Java's <c>TreeMap</c> absorbs by replacing a value).</item>
/// <item>The unused Java locals <c>isParent</c> (getPrintDataInfo) and <c>table</c> in the TableDir branch (computed and
/// never read), the unused field <c>m_runningTotalString</c> and the unused local in the SHIPMENT branch of the report
/// engine are omitted; the <c>Msg.GetMsg</c> call that initialized <c>m_runningTotalString</c> is kept for its
/// translation-cache side effect.</item>
/// <item><c>DB.isTableOrViewExists()</c> is not part of the ported <see cref="DB"/> slice; the private
/// <see cref="IsTableOrViewExists"/> helper is the same query used by <c>MQuery</c> (behaviour-verbatim).</item>
/// <item>The static <c>main()</c> test harness is omitted: it boots the unported <c>org.compiere.Adempiere</c> startup
/// and only exercises the constructor/query.</item>
/// </list>
/// </remarks>
public partial class DataEngine
{
    /// <summary>Key indicator in Report.</summary>
    public const string KEY = "*";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DataEngine));

    private const string REPORT_DISPLAY_YES_NO = "REPORT_DISPLAY_YES_NO";

    /// <summary>Synonym.</summary>
    private string m_synonym = "A";

    /// <summary>Default language.</summary>
    private Language m_language = Language.GetLoginLanguage();

    /// <summary>Break and column functions.</summary>
    private PrintDataGroup group = new();

    /// <summary>The print data being printed.</summary>
    private PrintData? printData;

    /// <summary>Start time.</summary>
    private long m_startTime = Environment.TickCount64;

    /// <summary>Running total after .. lines.</summary>
    private int runningTotalLines = -1;

    /// <summary>TrxName string.</summary>
    private string? m_trxName;

    /// <summary>Report summary (FR [ 2011569 ]).</summary>
    private bool m_summary;

    // The group-order index (TreeMap<Integer, PrintDataColumn> in Java) lives in DataEngine.PartB.cs.

    /// <summary>Creates a data engine for a language.</summary>
    /// <param name="language">Language of the data (for translation).</param>
    public DataEngine(Language? language)
        : this(language, null)
    {
    }

    /// <summary>Creates a data engine for a language and transaction.</summary>
    /// <param name="language">Language of the data (for translation).</param>
    /// <param name="trxName">Transaction name.</param>
    public DataEngine(Language? language, string? trxName)
    {
        if (language is not null)
        {
            m_language = language;
        }

        m_trxName = trxName;
    }

    /// <summary>Loads the data for a print format and query.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="format">Print format.</param>
    /// <param name="query">Query.</param>
    /// <returns>Print data, or <see langword="null"/>.</returns>
    public PrintData? GetPrintData(IDictionary<string, object?> ctx, MPrintFormat format, MQuery query)
        => GetPrintData(ctx, format, query, false, 0);

    /// <summary>Loads the data for a print format and query.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="format">Print format.</param>
    /// <param name="query">Query.</param>
    /// <param name="summary">Whether the rows are summarized.</param>
    /// <param name="p_AD_ReportView_ID">Optional report view.</param>
    /// <returns>Print data, or <see langword="null"/>.</returns>
    public PrintData? GetPrintData(IDictionary<string, object?> ctx, MPrintFormat format, MQuery query,
        bool summary, int p_AD_ReportView_ID)
    {
        if (format is null)
        {
            throw new InvalidOperationException("No print format");
        }

        // Report Summary FR [ 2011569 ].
        m_summary = format.IsForm != "Y" && summary;
        string? tableName = null;
        var reportName = format.Name;
        // Yamel Senih BR [ 236 ] Clear Query before add new restrictions.
        query.Clear();
        // FR [ 237 ].
        if (p_AD_ReportView_ID == 0)
        {
            p_AD_ReportView_ID = format.AD_ReportView_ID;
        }

        if (p_AD_ReportView_ID > 0)
        {
            const string Sql = "SELECT t.AD_Table_ID, t.TableName, rv.Name, rv.WhereClause "
                               + "FROM AD_Table t"
                               + " INNER JOIN AD_ReportView rv ON (t.AD_Table_ID=rv.AD_Table_ID) "
                               + "WHERE rv.AD_ReportView_ID=?"; // 1
            try
            {
                using var statement = DB.PrepareStatement(Sql, [p_AD_ReportView_ID], m_trxName);
                using var reader = statement.ExecuteReader();
                if (reader.Read())
                {
                    tableName = GetString(reader, 1); // TableName
                    reportName = GetString(reader, 2);
                    // Add WhereClause restriction from AD_ReportView - teo_sarca BF [ 1761891 ].
                    var whereClause = GetString(reader, 3);
                    if (!global::Compiere.Util.Util.IsEmpty(whereClause))
                    {
                        query.AddRestriction(whereClause);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, Sql, e);
                return null;
            }
        }
        else
        {
            tableName = MTable.GetTableName(ctx, format.AD_Table_ID);
        }

        if (tableName is null)
        {
            Log.Log(LogLevel.Severe, "Not found Format=" + format);
            return null;
        }

        if (format.IsTranslationView() && tableName.ToLowerInvariant().EndsWith("_v", StringComparison.Ordinal))
        {
            var hasVT = IsTableOrViewExists(tableName + "t");
            if (hasVT)
            {
                tableName += "t";
                format.SetTranslationViewQuery(query);
            }
        }

        var pd = GetPrintDataInfo(ctx, format, query, reportName, tableName);
        if (pd is null)
        {
            return null;
        }

        LoadPrintData(pd, format);
        return pd;
    }

    /// <summary>Creates the load SQL and updates the print data info.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="format">Print format.</param>
    /// <param name="query">Query.</param>
    /// <param name="reportName">Report name.</param>
    /// <param name="tableName">Table name.</param>
    /// <returns>Print data, or <see langword="null"/>.</returns>
    private PrintData? GetPrintDataInfo(IDictionary<string, object?> ctx, MPrintFormat format, MQuery query,
        string? reportName, string tableName)
    {
        m_startTime = Environment.TickCount64;
        Log.Info(reportName + " - " + m_language.GetAD_Language());
        Log.Fine("TableName=" + tableName + ", Query=" + query);
        Log.Fine("Format=" + format);
        var columns = new List<PrintDataColumn>();
        group = new PrintDataGroup();

        // Order Columns (identified by non zero/null SortNo).
        var orderAD_Column_IDs = format.GetOrderAD_Column_IDs();
        var orderColumns = new List<string>(orderAD_Column_IDs.Length);
        for (var i = 0; i < orderAD_Column_IDs.Length; i++)
        {
            Log.Finest("Order AD_Column_ID=" + orderAD_Column_IDs[i]);
            orderColumns.Add(""); // initial value overwritten with fully qualified name
        }

        // Direct SQL w/o Reference Info.
        var sqlSELECT = new StringBuilder("SELECT ");
        var sqlFROM = new StringBuilder(" FROM ").Append(tableName);
        var groupByColumns = new List<string>();

        // Activate when Line_ID or Record_ID is present.
        var isTableIDRequired = false;
        var isTableIDPresent = false;
        //
        var isGroupedBy = false;
        //
        var sql = "SELECT c.AD_Column_ID,c.ColumnName," // 1..2
                  + "c.AD_Reference_ID,c.AD_Reference_Value_ID," // 3..4
                  + "c.FieldLength,c.IsMandatory,c.IsKey,c.IsParent," // 5..8
                  + "COALESCE(rvc.IsGroupFunction,'N') AS IsGroupFunction, rvc.FunctionColumn," // 9..10
                  + "pfi.IsGroupBy,pfi.IsSummarized,pfi.IsAveraged,pfi.IsCounted, " // 11..14
                  + "pfi.IsPrinted,pfi.SortNo,pfi.IsPageBreak, " // 15..17
                  + "pfi.IsMinCalc,pfi.IsMaxCalc, " // 18..19
                  + "pfi.isRunningTotal,pfi.RunningTotalLines, " // 20..21
                  + "pfi.IsVarianceCalc, pfi.IsDeviationCalc, " // 22..23
                  + "c.ColumnSQL, COALESCE(pfi.FormatPattern, c.FormatPattern) AS FormatPattern " // 24, 25
                  + " , pfi.isDesc " // 26
                  + " , pfi.SeqNo " // 27
                  + ", pfi.AD_PrintFormatItem_ID, pfi.IsHideGrandTotal " // 28
                  + "FROM AD_PrintFormat pf"
                  + " INNER JOIN AD_PrintFormatItem pfi ON (pf.AD_PrintFormat_ID=pfi.AD_PrintFormat_ID)"
                  + " INNER JOIN AD_Column c ON (pfi.AD_Column_ID=c.AD_Column_ID)"
                  + " LEFT OUTER JOIN AD_ReportView_Col rvc ON (pf.AD_ReportView_ID=rvc.AD_ReportView_ID AND c.AD_Column_ID=rvc.AD_Column_ID) "
                  + "WHERE pf.AD_PrintFormat_ID=?" // #1
                  + " AND pfi.IsActive='Y' AND (pfi.IsPrinted='Y' OR c.IsKey='Y' OR pfi.SortNo > 0) "
                  + " AND pfi.PrintFormatType IN ('"
                  + MPrintFormatItem.PRINTFORMATTYPE_Field
                  + "','"
                  + MPrintFormatItem.PRINTFORMATTYPE_Image
                  + "','"
                  + MPrintFormatItem.PRINTFORMATTYPE_PrintFormat
                  + "') "
                  + "ORDER BY pfi.IsPrinted DESC, pfi.SeqNo"; // Functions are put in first column
        try
        {
            using var statement = DB.PrepareStatement(sql, [format.GetID()], m_trxName);

            m_synonym = "A"; // synonym
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                // get Values from record
                var columnId = GetInt(reader, "AD_Column_ID");
                var columnName = GetString(reader, "ColumnName") ?? "";
                var columnSQL = GetString(reader, "ColumnSQL") ?? "";
                var referenceId = GetInt(reader, "AD_Reference_ID");
                var referenceValueId = GetInt(reader, "AD_Reference_Value_ID");
                // ColumnInfo
                var fieldLength = GetInt(reader, "FieldLength");
                var isMandatory = "Y".Equals(GetString(reader, "IsMandatory"));
                var isKey = "Y".Equals(GetString(reader, "IsKey"));
                // SQL GroupBy
                var isGroupFunction = "Y".Equals(GetString(reader, "IsGroupFunction"));
                if (isGroupFunction)
                {
                    isGroupedBy = true;
                }

                var functionColumn = GetString(reader, "FunctionColumn") ?? "";
                // Breaks/Column Functions
                if ("Y".Equals(GetString(reader, "IsGroupBy")))
                {
                    group.AddGroupColumn(columnName);
                }

                if ("Y".Equals(GetString(reader, "IsSummarized")))
                {
                    group.AddFunction(columnName, PrintDataFunction.F_SUM);
                }

                if ("Y".Equals(GetString(reader, "IsAveraged")))
                {
                    group.AddFunction(columnName, PrintDataFunction.F_MEAN);
                }

                if ("Y".Equals(GetString(reader, "IsCounted")))
                {
                    group.AddFunction(columnName, PrintDataFunction.F_COUNT);
                }

                if ("Y".Equals(GetString(reader, "IsMinCalc"))) // IsMinCalc
                {
                    group.AddFunction(columnName, PrintDataFunction.F_MIN);
                }

                if ("Y".Equals(GetString(reader, "IsMaxCalc"))) // IsMaxCalc
                {
                    group.AddFunction(columnName, PrintDataFunction.F_MAX);
                }

                if ("Y".Equals(GetString(reader, "IsVarianceCalc"))) // IsVarianceCalc
                {
                    group.AddFunction(columnName, PrintDataFunction.F_VARIANCE);
                }

                if ("Y".Equals(GetString(reader, "IsDeviationCalc"))) // IsDeviationCalc
                {
                    group.AddFunction(columnName, PrintDataFunction.F_DEVIATION);
                }

                if ("Y".Equals(GetString(reader, "isRunningTotal"))) // isRunningTotal
                {
                    // RunningTotalLines only once - use max
                    runningTotalLines = Math.Max(runningTotalLines, GetInt(reader, "RunningTotalLines"));
                }

                if (string.Equals(columnName, MFactAcct.COLUMNNAME_Line_ID, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(columnName, MFactAcct.COLUMNNAME_Record_ID, StringComparison.OrdinalIgnoreCase))
                {
                    isTableIDRequired = true;
                }

                if (string.Equals(columnName, MFactAcct.COLUMNNAME_AD_Table_ID, StringComparison.OrdinalIgnoreCase))
                {
                    isTableIDPresent = true;
                }

                // General Info
                var isPrinted = "Y".Equals(GetString(reader, "IsPrinted"));
                var sortNo = GetInt(reader, 15);
                var isPageBreak = "Y".Equals(GetString(reader, "IsPageBreak"));

                var formatPattern = GetString(reader, "FormatPattern");
                var isDesc = "Y".Equals(GetString(reader, "IsDesc"));
                var printFormatItemId = GetInt(reader, "AD_PrintFormatItem_ID");
                var isHideGrandTotal = "Y".Equals(GetString(reader, "IsHideGrandTotal"));
                // Fully qualified Table.Column for ordering
                var orderName = tableName + "." + columnName;
                var lookupSQL = orderName;
                PrintDataColumn? pdc;

                var seqNo = GetInt(reader, "SeqNo");

                // -- Key --
                if (isKey)
                {
                    // => Table.Column,
                    sqlSELECT.Append(tableName).Append('.').Append(columnName).Append(',');
                    groupByColumns.Add(tableName + "." + columnName);
                    pdc = new PrintDataColumn(columnId, columnName, referenceId, fieldLength, KEY, isPageBreak,
                        printFormatItemId, isHideGrandTotal); // KeyColumn
                }
                // not printed Sort Columns
                else if (!isPrinted)
                {
                    pdc = null;
                }
                // -- Parent, TableDir (and unqualified Search) --
                else if (referenceId == DisplayType.TableDir
                         || (referenceId == DisplayType.Search && referenceValueId == 0))
                {
                    // Creates Embedded SQL in the form
                    // SELECT ColumnTable.Name FROM ColumnTable WHERE TableName.ColumnName=ColumnTable.ColumnName
                    string eSql;

                    if (columnSQL.Length > 0)
                    {
                        eSql = MLookupFactory.GetLookup_TableDirEmbed(m_language, columnName, tableName,
                            "(" + columnSQL + ")");
                        lookupSQL = columnSQL;
                    }
                    else
                    {
                        eSql = MLookupFactory.GetLookup_TableDirEmbed(m_language, columnName, tableName);
                    }

                    // DisplayColumn
                    var display = columnName;
                    // => (..) AS AName, Table.ID,
                    sqlSELECT.Append('(').Append(eSql).Append(") AS ").Append(m_synonym).Append(display).Append(',')
                        .Append(lookupSQL).Append(" AS ").Append(columnName).Append(',');
                    groupByColumns.Add(lookupSQL);
                    orderName = m_synonym + display;
                    //
                    pdc = new PrintDataColumn(columnId, columnName, referenceId, fieldLength, orderName, isPageBreak,
                        printFormatItemId, isHideGrandTotal);
                    SynonymNext();
                }

                // -- Table --
                else if (referenceId == DisplayType.Table
                         || (referenceId == DisplayType.Search && referenceValueId != 0))
                {
                    if (columnSQL.Length > 0)
                    {
                        lookupSQL = columnSQL;
                    }

                    if (referenceValueId <= 0)
                    {
                        Log.Warning(columnName + " - AD_Reference_Value_ID not set");
                        continue;
                    }

                    var tr = GetTableReference(referenceValueId);
                    var display = tr.DisplayColumn;
                    // => A.Name AS AName, Table.ID,
                    if (tr.IsValueDisplayed)
                    {
                        sqlSELECT.Append(m_synonym).Append(".Value||'-'||");
                    }

                    sqlSELECT.Append(m_synonym).Append('.').Append(display);
                    sqlSELECT.Append(" AS ").Append(m_synonym).Append(display).Append(',')
                        .Append(lookupSQL).Append(" AS ").Append(columnName).Append(',');
                    groupByColumns.Add(m_synonym + display);
                    groupByColumns.Add(lookupSQL);
                    orderName = m_synonym + display;

                    // => x JOIN table A ON (x.KeyColumn=A.Key)
                    if (isMandatory)
                    {
                        sqlFROM.Append(" INNER JOIN ");
                    }
                    else
                    {
                        sqlFROM.Append(" LEFT OUTER JOIN ");
                    }

                    sqlFROM.Append(tr.TableName).Append(' ').Append(m_synonym).Append(" ON (")
                        .Append(lookupSQL).Append('=')
                        .Append(m_synonym).Append('.').Append(tr.KeyColumn).Append(')');
                    //
                    pdc = new PrintDataColumn(columnId, columnName, referenceId, fieldLength, orderName, isPageBreak,
                        printFormatItemId, isHideGrandTotal);
                    SynonymNext();
                }

                // -- List or Button with ReferenceValue --
                else if (referenceId == DisplayType.List
                         || (referenceId == DisplayType.Button && referenceValueId != 0))
                {
                    if (columnSQL.Length > 0)
                    {
                        lookupSQL = columnSQL;
                    }

                    if (Env.IsBaseLanguage(m_language, "AD_Ref_List"))
                    {
                        // => A.Name AS AName,
                        sqlSELECT.Append(m_synonym).Append(".Name AS ").Append(m_synonym).Append("Name,");
                        groupByColumns.Add(m_synonym + ".Name");
                        orderName = m_synonym + "Name";
                        // => x JOIN AD_Ref_List A ON (x.KeyColumn=A.Value AND A.AD_Reference_ID=123)
                        if (isMandatory)
                        {
                            sqlFROM.Append(" INNER JOIN ");
                        }
                        else
                        {
                            sqlFROM.Append(" LEFT OUTER JOIN ");
                        }

                        sqlFROM.Append("AD_Ref_List ").Append(m_synonym).Append(" ON (")
                            .Append(lookupSQL).Append('=').Append(m_synonym).Append(".Value")
                            .Append(" AND ").Append(m_synonym).Append(".AD_Reference_ID=").Append(referenceValueId)
                            .Append(')');
                    }
                    else
                    {
                        // => A.Name AS AName,
                        sqlSELECT.Append(m_synonym).Append(".Name AS ").Append(m_synonym).Append("Name,");
                        groupByColumns.Add(m_synonym + ".Name");
                        orderName = m_synonym + "Name";

                        // LEFT OUTER JOIN AD_Ref_List XA ON (AD_Table.EntityType=XA.Value AND XA.AD_Reference_ID=245)
                        // LEFT OUTER JOIN AD_Ref_List_Trl A ON (XA.AD_Ref_List_ID=A.AD_Ref_List_ID AND A.AD_Language='de_DE')
                        if (isMandatory)
                        {
                            sqlFROM.Append(" INNER JOIN ");
                        }
                        else
                        {
                            sqlFROM.Append(" LEFT OUTER JOIN ");
                        }

                        sqlFROM.Append(" AD_Ref_List X").Append(m_synonym).Append(" ON (")
                            .Append(lookupSQL).Append("=X")
                            .Append(m_synonym).Append(".Value AND X").Append(m_synonym)
                            .Append(".AD_Reference_ID=").Append(referenceValueId)
                            .Append(')');
                        if (isMandatory)
                        {
                            sqlFROM.Append(" INNER JOIN ");
                        }
                        else
                        {
                            sqlFROM.Append(" LEFT OUTER JOIN ");
                        }

                        sqlFROM.Append(" AD_Ref_List_Trl ").Append(m_synonym).Append(" ON (X")
                            .Append(m_synonym).Append(".AD_Ref_List_ID=").Append(m_synonym)
                            .Append(".AD_Ref_List_ID")
                            .Append(" AND ").Append(m_synonym).Append(".AD_Language='")
                            .Append(m_language.GetAD_Language()).Append("')");
                    }

                    // TableName.ColumnName,
                    sqlSELECT.Append(lookupSQL).Append(" AS ").Append(columnName).Append(',');
                    pdc = new PrintDataColumn(columnId, columnName, referenceId, fieldLength, orderName, isPageBreak,
                        printFormatItemId, isHideGrandTotal);
                    SynonymNext();
                }

                // -- Special Lookups --
                else if (referenceId == DisplayType.Location
                         || referenceId == DisplayType.Account
                         || referenceId == DisplayType.Locator
                         || referenceId == DisplayType.PAttribute)
                {
                    if (columnSQL.Length > 0)
                    {
                        lookupSQL = columnSQL;
                    }

                    // TableName, DisplayColumn
                    string table;
                    string key;
                    string display;
                    string? synonym;
                    //
                    if (referenceId == DisplayType.Location)
                    {
                        table = "C_Location";
                        key = "C_Location_ID";
                        display = "City||'.'"; // in case City is empty
                        synonym = "Address";
                    }
                    else if (referenceId == DisplayType.Account)
                    {
                        table = "C_ValidCombination";
                        key = "C_ValidCombination_ID";
                        display = "Combination";
                        synonym = null;
                    }
                    else if (referenceId == DisplayType.Locator)
                    {
                        table = "M_Locator";
                        key = "M_Locator_ID";
                        display = "Value";
                        synonym = null;
                    }
                    else
                    {
                        table = "M_AttributeSetInstance";
                        key = "M_AttributeSetInstance_ID";
                        display = "Description";
                        if (CLogMgt.IsEnabled(LogLevel.Fine))
                        {
                            display += "||'{'||" + m_synonym + ".M_AttributeSetInstance_ID||'}'";
                        }

                        synonym = "Description";
                    }

                    if (synonym is null)
                    {
                        synonym = display;
                    }

                    // => A.Name AS AName, table.ID,
                    sqlSELECT.Append(m_synonym).Append('.').Append(display).Append(" AS ")
                        .Append(m_synonym).Append(synonym).Append(',')
                        .Append(lookupSQL).Append(" AS ").Append(columnName).Append(',');
                    groupByColumns.Add(m_synonym + "." + synonym);
                    groupByColumns.Add(lookupSQL);
                    orderName = m_synonym + synonym;
                    // => x JOIN table A ON (table.ID=A.Key)
                    if (isMandatory)
                    {
                        sqlFROM.Append(" INNER JOIN ");
                    }
                    else
                    {
                        sqlFROM.Append(" LEFT OUTER JOIN ");
                    }

                    sqlFROM.Append(table).Append(' ').Append(m_synonym).Append(" ON (")
                        .Append(lookupSQL).Append('=')
                        .Append(m_synonym).Append('.').Append(key).Append(')');
                    //
                    pdc = new PrintDataColumn(columnId, columnName, referenceId, fieldLength, orderName, isPageBreak,
                        printFormatItemId, isHideGrandTotal);
                    SynonymNext();
                }

                // -- Standard Column --
                else
                {
                    var index = functionColumn.IndexOf('@');
                    if (columnSQL.Length > 0)
                    {
                        // => ColumnSQL AS ColumnName
                        sqlSELECT.Append(columnSQL).Append(" AS ").Append(columnName).Append(',');
                        if (!isGroupFunction)
                        {
                            groupByColumns.Add(columnSQL);
                        }

                        orderName = columnName; // no prefix for synonym
                    }
                    else if (index == -1)
                    {
                        // => Table.Column,
                        var sb = new StringBuilder();
                        sb.Append(tableName).Append('.').Append(columnName);
                        sqlSELECT.Append(sb).Append(',');
                        if (!isGroupFunction)
                        {
                            groupByColumns.Add(sb.ToString());
                        }
                    }
                    else
                    {
                        // => Function(Table.Column) AS Column   -- function has @ where column name goes
                        var sb = new StringBuilder();
                        sb.Append(functionColumn[..index])
                            .Append(tableName).Append('.').Append(columnName)
                            .Append(functionColumn[(index + 1)..]);
                        sqlSELECT.Append(sb).Append(" AS ").Append(columnName).Append(',');
                        if (!isGroupFunction)
                        {
                            groupByColumns.Add(sb.ToString());
                        }

                        orderName = columnName; // no prefix for synonym
                    }

                    pdc = new PrintDataColumn(columnId, columnName, referenceId, fieldLength, columnName, isPageBreak,
                        printFormatItemId, isHideGrandTotal);
                }

                // Order Sequence - Overwrite order column name
                for (var i = 0; i < orderAD_Column_IDs.Length; i++)
                {
                    if (columnId == orderAD_Column_IDs[i])
                    {
                        if (isDesc)
                        {
                            orderName += " DESC";
                        }

                        orderColumns[i] = orderName;
                        // We need to GROUP BY even is not printed, because is used in ORDER clause
                        if (!isPrinted && !isGroupFunction)
                        {
                            groupByColumns.Add(tableName + "." + columnName);
                        }

                        break;
                    }
                }

                //
                if (pdc is null || (!isPrinted && !isKey))
                {
                    continue;
                }

                pdc.SetFormatPattern(formatPattern);
                pdc.SetSortOrderIndex(sortNo);
                pdc.SetDisplayOrderIndex(seqNo);
                columns.Add(pdc);
            } // for all Fields in Tab
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "SQL=" + sql + " - ID=" + format.GetID(), e);
        }

        if (columns.Count == 0 && format.JasperProcess_ID == 0)
        {
            Log.Log(LogLevel.Severe, "No Colums - Delete Report Format " + reportName + " and start again");
            Log.Finest("No Colums - SQL=" + sql + " - ID=" + format.GetID());
            return null;
        }

        var hasLevelNo = false;
        if (tableName.StartsWith("T_Report", StringComparison.Ordinal))
        {
            hasLevelNo = true;
            if (!sqlSELECT.ToString().Contains("LevelNo", StringComparison.Ordinal))
            {
                sqlSELECT.Append("LevelNo,");
            }

            if (tableName == "T_Report"
                && !sqlSELECT.ToString().Contains("PA_ReportLine_ID", StringComparison.Ordinal))
            {
                sqlSELECT.Append("PA_ReportLine_ID,");
            }
        }

        // Table ID PrintColumn is needed but not present, manually add a dummy column
        if (isTableIDRequired && !isTableIDPresent)
        {
            sqlSELECT.Append(tableName).Append('.').Append(MFactAcct.COLUMNNAME_AD_Table_ID).Append(',');
        }

        // Assemble final SQL - delete last SELECT ','.
        var finalSQL = new StringBuilder();
        finalSQL.Append(sqlSELECT.ToString(0, sqlSELECT.Length - 1))
            .Append(sqlFROM);

        // WHERE clause
        if (tableName.StartsWith("T_Report", StringComparison.Ordinal))
        {
            finalSQL.Append(" WHERE ");
            for (var i = 0; i < query.GetRestrictionCount(); i++)
            {
                var q = query.GetWhereClause(i);
                if (q.Contains("AD_PInstance_ID", StringComparison.Ordinal)) // ignore all other Parameters
                {
                    finalSQL.Append(q);
                }
            } // for all restrictions
        }
        else if (tableName.StartsWith("AD_PInstance", StringComparison.Ordinal))
        {
            finalSQL.Append(" WHERE ");
            for (var i = 0; i < query.GetRestrictionCount(); i++)
            {
                var q = query.GetWhereClause(i);
                if (q.Contains("AD_PInstance_ID", StringComparison.Ordinal))
                {
                    // ignore all other Parameters
                    q = q[9..];
                    finalSQL.Append(q);
                }
            } // for all restrictions
        }
        else
        {
            // User supplied Where Clause
            if (query.IsActive())
            {
                finalSQL.Append(" WHERE ");
                if (query.GetTableName() != tableName)
                {
                    query.SetTableName(tableName);
                }

                finalSQL.Append(query.GetWhereClause(true));
            }

            // Access Restriction
            var role = MRole.GetDefault(ctx, false);
            if (role.AD_Role_ID == 0 && !Ini.IsClient())
            {
                // System Access
            }
            else
            {
                finalSQL = new StringBuilder(role.AddAccessSQL(finalSQL.ToString(),
                    tableName, MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO));
            }
        }

        // Add GROUP BY clause
        if (isGroupedBy)
        {
            for (var i = 0; i < groupByColumns.Count; i++)
            {
                if (i == 0)
                {
                    finalSQL.Append(" GROUP BY ");
                }
                else
                {
                    finalSQL.Append(',');
                }

                finalSQL.Append(groupByColumns[i]);
            }
        }

        // Add ORDER BY clause
        for (var i = 0; i < orderColumns.Count; i++)
        {
            if (i == 0)
            {
                finalSQL.Append(" ORDER BY ");
            }
            else
            {
                finalSQL.Append(',');
            }

            var by = orderColumns[i];
            if (string.IsNullOrEmpty(by))
            {
                by = (i + 1).ToString(CultureInfo.InvariantCulture);
            }

            finalSQL.Append(by);
        } // order by

        // Print Data
        var pd = new PrintData(ctx, reportName!);
        var info = new PrintDataColumn[columns.Count];
        columns.CopyTo(info); // column order is is m_synonymc with SELECT column position
        pd.SetColumnInfo(info);
        pd.SetTableName(tableName);
        pd.SetSQL(finalSQL.ToString());
        pd.SetHasLevelNo(hasLevelNo);
        if (isTableIDRequired && !isTableIDPresent)
        {
            pd.SetHasDummyTableID(true);
        }

        Log.Finest(finalSQL.ToString());
        Log.Finest("Group=" + group);
        return pd;
    }

    /// <summary>
    /// Next synonym. Creates next synonym A..Z AA..ZZ AAA..ZZZ.
    /// </summary>
    private void SynonymNext()
    {
        var length = m_synonym.Length;
        var cc = m_synonym[0];
        if (cc == 'Z')
        {
            cc = 'A';
            length++;
        }
        else
        {
            cc++;
        }

        m_synonym = cc.ToString();
        if (length == 1)
        {
            return;
        }

        m_synonym += cc.ToString();
        if (length == 2)
        {
            return;
        }

        m_synonym += cc.ToString();
    }

    /// <summary>
    /// Gets the table name and column names of a reference table.
    /// </summary>
    /// <param name="AD_Reference_Value_ID">Reference value.</param>
    /// <returns>Table reference info.</returns>
    public static TableReference GetTableReference(int AD_Reference_Value_ID)
    {
        if (AD_Reference_Value_ID <= 0)
        {
            throw new ArgumentException("AD_Reference_Value_ID <= 0");
        }

        var tr = new TableReference();
        //
        const string SQL = "SELECT t.TableName, ck.ColumnName AS KeyColumn," // 1..2
                           + " cd.ColumnName AS DisplayColumn, rt.IsValueDisplayed, cd.IsTranslated "
                           + "FROM AD_Ref_Table rt"
                           + " INNER JOIN AD_Table t ON (rt.AD_Table_ID = t.AD_Table_ID)"
                           + " INNER JOIN AD_Column ck ON (rt.AD_Key = ck.AD_Column_ID)"
                           + " INNER JOIN AD_Column cd ON (rt.AD_Display = cd.AD_Column_ID) "
                           + "WHERE rt.AD_Reference_ID=?" // 1
                           + " AND rt.IsActive = 'Y' AND t.IsActive = 'Y'";
        try
        {
            using var statement = DB.PrepareStatement(SQL, [AD_Reference_Value_ID], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                tr.TableName = GetString(reader, 0);
                tr.KeyColumn = GetString(reader, 1);
                tr.DisplayColumn = GetString(reader, 2);
                tr.IsValueDisplayed = "Y".Equals(GetString(reader, 3));
                tr.IsTranslated = "Y".Equals(GetString(reader, 4));
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, SQL, ex);
        }

        return tr;
    }

    /// <summary>Loads data into print data.</summary>
    /// <param name="pd">Print data with SQL and column info set.</param>
    /// <param name="format">Print format.</param>
    private void LoadPrintData(PrintData pd, MPrintFormat format)
    {
        // Translate Spool Output
        var translateSpool = pd.GetTableName() == "T_Spool";
        // Java's m_runningTotalString field is never read; the call is kept for its translation side effect.
        Msg.GetMsg(format.GetLanguage(), "RunningTotal");
        var rowNo = 0;
        PrintDataColumn? pdc = null;
        var hasLevelNo = pd.HasLevelNo();
        var levelNo = 0;
        var reportLineId = 0;
        Log.Log(LogLevel.Fine, "SQL: " + pd.GetSQL());
        printData = pd;
        //
        try
        {
            using var statement = DB.PrepareStatement(pd.GetSQL()!, m_trxName);
            var columnInfo = pd.GetColumnInfo()!;
            // Row Loop
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                if (hasLevelNo)
                {
                    levelNo = GetInt(reader, "LevelNo");
                    if (pd.GetTableName() == "T_Report")
                    {
                        reportLineId = GetInt(reader, "PA_ReportLine_ID");
                    }
                }
                else
                {
                    levelNo = 0;
                }

                // Check Group Change ----------------------------------------
                if (group.GetGroupColumnCount() > 1) // one is GRANDTOTAL_
                {
                    var firstColumn = GetFirstColumnIndexInGroupOrder();
                    rowNo = CheckGroupChange(firstColumn, pd, reader, false, levelNo,
                        rowNo); // Check for changes and add summary rows
                } // group change

                // new row ---------------------------------------------------
                PrintRunningTotal(pd, levelNo, rowNo++);

                // Report Summary FR [ 2011569 ]
                if (!m_summary)
                {
                    pd.AddRow(false, levelNo, reportLineId);
                }

                var counter = 1;
                // get columns
                for (var i = 0; i < columnInfo.Length; i++)
                {
                    pdc = columnInfo[i];
                    PrintDataElement? pde = null;

                    // Key Column - No DisplayColumn
                    if (pdc.GetAlias() == KEY)
                    {
                        if (pdc.GetColumnName().EndsWith("_ID", StringComparison.Ordinal))
                        {
                            var index = counter - 1;
                            counter++;
                            if (!reader.IsDBNull(index))
                            {
                                var id = GetInt(reader, index);
                                var pp = new KeyNamePair(id, KEY); // Key
                                pde = new PrintDataElement(pdc.GetColumnName(), pp, pdc.GetDisplayType(),
                                    true, pdc.IsPageBreak(), pdc.GetFormatPattern());
                            }
                        }
                        else
                        {
                            var index = counter - 1;
                            counter++;
                            if (!reader.IsDBNull(index))
                            {
                                var id = GetString(reader, index);
                                var pp = new ValueNamePair(id, KEY); // Key
                                pde = new PrintDataElement(pdc.GetColumnName(), pp, pdc.GetDisplayType(),
                                    true, pdc.IsPageBreak(), pdc.GetFormatPattern());
                            }
                        }
                    }
                    // Non-Key Column
                    else
                    {
                        // Display and Value Column
                        if (pdc.HasAlias())
                        {
                            // DisplayColumn first
                            var displayIndex = counter - 1;
                            counter++;
                            var display = GetString(reader, displayIndex);
                            if (pdc.GetColumnName().EndsWith("_ID", StringComparison.Ordinal))
                            {
                                var idIndex = counter - 1;
                                counter++;
                                var id = GetInt(reader, idIndex);
                                if (display is not null && !reader.IsDBNull(idIndex))
                                {
                                    var pp = new KeyNamePair(id, display);
                                    pde = new PrintDataElement(pdc.GetColumnName(), pp, pdc.GetDisplayType(),
                                        pdc.GetFormatPattern());
                                }
                            }
                            else
                            {
                                var idIndex = counter - 1;
                                counter++;
                                var id = GetString(reader, idIndex);
                                if (display is not null && id is not null)
                                {
                                    var pp = new ValueNamePair(id, display);
                                    pde = new PrintDataElement(pdc.GetColumnName(), pp, pdc.GetDisplayType(),
                                        pdc.GetFormatPattern());
                                }
                            }
                        }
                        // Display Value only
                        else
                        {
                            // Transformation for Booleans
                            if (pdc.GetDisplayType() == DisplayType.YesNo)
                            {
                                var displayAs = MSysConfig.GetValue(REPORT_DISPLAY_YES_NO, "text",
                                    Env.GetAD_Client_ID(pd.GetCtx()));
                                var index = counter - 1;
                                counter++;
                                var s = GetString(reader, index);
                                if (!reader.IsDBNull(index))
                                {
                                    object? value;
                                    var b = s == "Y";
                                    if ("symbol".Equals(displayAs, StringComparison.OrdinalIgnoreCase))
                                    {
                                        value = b ? "\u2714" : "\u2718";
                                    }
                                    else if ("image".Equals(displayAs, StringComparison.OrdinalIgnoreCase))
                                    {
                                        value = b; // Java Boolean.valueOf(b)
                                    }
                                    else // default text
                                    {
                                        value = b ? "Y" : "N";
                                    }

                                    pde = new PrintDataElement(pdc.GetColumnName(), value, pdc.GetDisplayType(),
                                        pdc.GetFormatPattern());
                                }
                            }
                            else if (pdc.GetDisplayType() == DisplayType.TextLong)
                            {
                                var index = counter - 1;
                                var isStringColumn = reader.GetFieldType(index) == typeof(string);
                                counter++;
                                string? value = "";
                                if (isStringColumn)
                                {
                                    value = GetString(reader, index);
                                }
                                else
                                {
                                    var clob = reader.IsDBNull(index) ? null : reader.GetValue(index);
                                    if (clob is not null)
                                    {
                                        value = clob.ToString();
                                    }
                                }

                                pde = new PrintDataElement(pdc.GetColumnName(), value, pdc.GetDisplayType(),
                                    pdc.GetFormatPattern());
                            }
                            // fix bug [ 1755592 ] Printing time in format
                            else if (pdc.GetDisplayType() == DisplayType.DateTime)
                            {
                                var index = counter - 1;
                                counter++;
                                object? datetime = reader.IsDBNull(index) ? null : reader.GetDateTime(index);
                                pde = new PrintDataElement(pdc.GetColumnName(), datetime, pdc.GetDisplayType(),
                                    pdc.GetFormatPattern());
                            }
                            else
                            // The general case
                            {
                                var index = counter - 1;
                                counter++;
                                var obj = reader.IsDBNull(index) ? null : reader.GetValue(index);
                                if (obj is string stringValue)
                                {
                                    if (stringValue.Length == 0)
                                    {
                                        obj = null;
                                    }
                                }

                                if (obj is not null)
                                {
                                    // Translate Spool Output
                                    if (translateSpool && obj is string spool)
                                    {
                                        var s = Msg.ParseTranslation(pd.GetCtx(), spool);
                                        pde = new PrintDataElement(pdc.GetColumnName(), s, pdc.GetDisplayType(),
                                            pdc.GetFormatPattern());
                                    }
                                    else
                                    {
                                        pde = new PrintDataElement(pdc.GetColumnName(), obj, pdc.GetDisplayType(),
                                            pdc.GetFormatPattern());
                                    }
                                }
                            }
                        } // Value only
                    } // Non-Key Column

                    if (pde is not null)
                    {
                        // Report Summary FR [ 2011569 ]
                        if (!m_summary)
                        {
                            pd.AddNode(pde);
                        }

                        group.AddValue(pde.GetColumnName(), pde.GetFunctionValue());
                    }
                } // for all columns

                if (pd.IsHasDummyTableID())
                {
                    var tableID = GetString(reader, "AD_Table_ID");
                    pd.AddNode(tableID);
                }
            } // for all rows

            // --	we have all rows - add the group functions, if any.
            // Check last Group Change
            if (group.GetGroupColumnCount() > 1) // one is TOTAL
            {
                // Check for changes and add summary rows - force the groups to change
                var firstColumn = GetFirstColumnIndexInGroupOrder();
                rowNo = CheckGroupChange(firstColumn, pd, null, true, levelNo, rowNo);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, pdc + " - " + e.Message + "\nSQL=" + pd.GetSQL());
        }

        // Add Total Lines
        if (group.IsGroupColumn(PrintDataGroup.TOTAL))
        {
            var functions = group.GetFunctions(PrintDataGroup.TOTAL);
            foreach (var function in functions)
            {
                PrintRunningTotal(pd, levelNo, rowNo++);
                pd.AddRow(true, levelNo);
                var columnInfo = pd.GetColumnInfo()!;
                // get columns
                for (var c = 0; c < columnInfo.Length; c++)
                {
                    pdc = columnInfo[c];
                    if (c == 0) // put Function in first Column
                    {
                        string name;
                        if (format.GetTableFormat()!.IsPrintFunctionSymbols != "Y") // Translate Sum, etc.
                        {
                            name = Msg.GetMsg(format.GetLanguage(),
                                PrintDataFunction.GetFunctionName(function));
                        }
                        else
                        {
                            name = PrintDataFunction.GetFunctionSymbol(function); // Symbol
                        }

                        pd.AddNode(new PrintDataElement(pdc.GetColumnName(), name.Trim(),
                            DisplayType.StringType, pdc.GetFormatPattern()));
                    }
                    else if (group.IsFunctionColumn(pdc.GetColumnName(), function)
                             && !pdc.IsHideGrandTotal())
                    {
                        pd.AddNode(new PrintDataElement(pdc.GetColumnName(),
                            group.GetValue(PrintDataGroup.TOTAL,
                                pdc.GetColumnName(), function),
                            PrintDataFunction.GetFunctionDisplayType(function, pdc.GetDisplayType()),
                            pdc.GetFormatPattern()));
                    }
                } // for all columns
            } // for all functions
            // No Need to Reset
        } // TotalLine

        if (pd.GetRowCount() == 0)
        {
            if (CLogMgt.IsEnabled(LogLevel.Finer))
            {
                Log.Warning("NO Rows - ms=" + (Environment.TickCount64 - m_startTime)
                            + " - " + pd.GetSQL());
            }
            else
            {
                Log.Warning("NO Rows - ms=" + (Environment.TickCount64 - m_startTime));
            }
        }
        else
        {
            Log.Info("Rows=" + pd.GetRowCount()
                     + " - ms=" + (Environment.TickCount64 - m_startTime));
        }
    }

    /// <summary>Prints a running total.</summary>
    /// <param name="pd">Print data to add lines to.</param>
    /// <param name="levelNo">Level no.</param>
    /// <param name="rowNo">Row no.</param>
    private void PrintRunningTotal(PrintData pd, int levelNo, int rowNo)
    {
        if (runningTotalLines < 1) // -1 = none
        {
            return;
        }

        Log.Fine("(" + runningTotalLines + ") - Row=" + rowNo
                 + ", mod=" + rowNo % runningTotalLines);
        if (rowNo % runningTotalLines != 0)
        {
            return;
        }

        Log.Fine("Row=" + rowNo);
        PrintDataColumn? pdc;
        var start = 0;
        if (rowNo == 0) // no page break on page 1
        {
            start = 1;
        }

        for (var rt = start; rt < 2; rt++)
        {
            pd.AddRow(true, levelNo);
            var columnInfo = pd.GetColumnInfo()!;
            // get sum columns
            for (var c = 0; c < columnInfo.Length; c++)
            {
                pdc = columnInfo[c];
                if (c == 0)
                {
                    const string title = "RunningTotal";
                    pd.AddNode(new PrintDataElement(pdc.GetColumnName(),
                        title, DisplayType.StringType, false, rt == 0,
                        pdc.GetFormatPattern())); // page break
                }
                else if (group.IsFunctionColumn(pdc.GetColumnName(), PrintDataFunction.F_SUM))
                {
                    pd.AddNode(new PrintDataElement(pdc.GetColumnName(),
                        group.GetValue(PrintDataGroup.TOTAL, pdc.GetColumnName(), PrintDataFunction.F_SUM),
                        PrintDataFunction.GetFunctionDisplayType(PrintDataFunction.F_SUM,
                            pdc.GetDisplayType()), false, false, pdc.GetFormatPattern()));
                }
            } // for all sum columns
        } // two lines
    }

    /// <summary>
    /// A recursive method that checks the columns for report functions (Sum, Average, etc...) and adds rows for the
    /// function results. The functions are based on groups of data so the results are triggered when there is a change
    /// in the grouped column value. If there are more than one group, the groups are nested where a higher level group
    /// change will force a change in all lower level groups.
    /// </summary>
    /// <remarks>
    /// See BR #431. Substitution: <c>ResultSet.isAfterLast()</c> is expressed as a <see langword="null"/>
    /// <paramref name="rs"/>.
    /// </remarks>
    /// <param name="columnIndex">The column index to examine, zero based.</param>
    /// <param name="pd">The print data structure.</param>
    /// <param name="rs">The report result set, or <see langword="null"/> after the last row.</param>
    /// <param name="forceChange">Set to true if the column and all subordinate groups act as if there is a change.</param>
    /// <param name="levelNo">Level no.</param>
    /// <param name="rowNo">Row no.</param>
    /// <returns>The row number completed.</returns>
    private int CheckGroupChange(int columnIndex, PrintData pd, DbDataReader? rs, bool forceChange, int levelNo,
        int rowNo)
    {
        // Recursively Check Columns for Function Columns

        // Check if we have exceeded the number of columns which means we are done.
        var columnInfo = pd.GetColumnInfo()!;
        if (columnIndex >= columnInfo.Length)
        {
            return rowNo;
        }

        // Check if this is not a group column and move on (recursive)
        var groupPdc = columnInfo[columnIndex];
        if (!group.IsGroupColumn(groupPdc.GetColumnName()))
        {
            columnIndex = GetNextColumnIndexInGroupOrder(columnIndex);
            return CheckGroupChange(columnIndex, pd, rs, forceChange, levelNo, rowNo);
        }

        // Check if this column has a change, if so, force the change in the lower groups, recursively
        object? currentValue = new object();
        if (rs is not null)
        {
            currentValue = ReadObject(rs, groupPdc.GetAlias());
        }

        var value = group.GroupChange(groupPdc.GetColumnName(), currentValue);
        forceChange = forceChange || value is not null;
        columnIndex = GetNextColumnIndexInGroupOrder(columnIndex);
        rowNo = CheckGroupChange(columnIndex, pd, rs, forceChange, levelNo, rowNo);

        // On the way out of the recursive loop
        if (forceChange) // Group change. ForceChange on value change or if a higher group changed.
        {
            // Add rows for all the functions affected
            var functions = group.GetFunctions(groupPdc.GetColumnName());
            foreach (var function in functions)
            {
                PrintRunningTotal(pd, levelNo, rowNo++);
                pd.AddRow(true, levelNo);
                columnInfo = pd.GetColumnInfo()!;
                // get columns
                for (var c = GetFirstColumnIndexInGroupOrder(); c < columnInfo.Length;
                     c = GetNextColumnIndexInGroupOrder(c))
                {
                    var pdc = columnInfo[c];
                    if (groupPdc.GetColumnName() == pdc.GetColumnName())
                    {
                        if (value is null)
                        {
                            // Indicates no change in value
                            if (rs is not null)
                            {
                                value = ReadObject(rs, groupPdc.GetAlias()); // Use the current value
                            }

                            value ??= "";
                        }

                        var valueString = value?.ToString();
                        if (value is DateTime timestamp)
                        {
                            valueString = DisplayType.GetDateFormat(pdc.GetDisplayType(), m_language)
                                .Format(timestamp);
                        }

                        valueString += PrintDataFunction.GetFunctionSymbol(function);
                        pd.AddNode(new PrintDataElement(pdc.GetColumnName(),
                            valueString, DisplayType.StringType, false, pdc.IsPageBreak(),
                            pdc.GetFormatPattern()));
                    }
                    else if (group.IsFunctionColumn(pdc.GetColumnName(), function))
                    {
                        pd.AddNode(new PrintDataElement(pdc.GetColumnName(),
                            group.GetValue(groupPdc.GetColumnName(),
                                pdc.GetColumnName(), function),
                            PrintDataFunction.GetFunctionDisplayType(function, pdc.GetDisplayType()),
                            false, pdc.IsPageBreak(), pdc.GetFormatPattern()));
                    }
                } // for all columns
            } // for all functions

            // Reset Group Values
            columnInfo = pd.GetColumnInfo()!;
            for (var c = 0; c < columnInfo.Length; c++)
            {
                var pdc = columnInfo[c];
                group.Reset(groupPdc.GetColumnName(), pdc.GetColumnName());
            }
        }

        return rowNo;
    }
}

/// <summary>
/// Data engine — part B (group ordering, data-reader helpers and the supporting types).
/// Port of <c>org.compiere.print.DataEngine</c>.
/// </summary>
/// <remarks>
/// The class is split over two files only because the Java class is long (the 1,400-line cap); together they are the
/// complete port. Substitutions are listed on <see cref="DataEngine"/>.
/// </remarks>
public partial class DataEngine
{
    /// <summary>
    /// The column indexes in group order (Java's <c>TreeMap&lt;Integer, PrintDataColumn&gt;</c> ordered by
    /// <see cref="GroupOrderComparator"/>).
    /// </summary>
    private List<int>? columnIndexesByGroupOrder;

    private int GetNextColumnIndexInGroupOrder(int columnIndex)
    {
        var data = printData;
        if (data is null)
        {
            return -1;
        }

        SortColumnsByGroupOrder(); // runs once

        var indexes = columnIndexesByGroupOrder!;
        for (var i = 0; i < indexes.Count; i++)
        {
            if (indexes[i] == columnIndex)
            {
                return i + 1 < indexes.Count ? indexes[i + 1] : data.GetColumnInfo()!.Length;
            }
        }

        return data.GetColumnInfo()!.Length;
    }

    private int GetPreviousColumnIndexInGroupOrder(int columnIndex)
    {
        if (printData is null)
        {
            return -1;
        }

        SortColumnsByGroupOrder(); // runs once

        var indexes = columnIndexesByGroupOrder!;
        for (var i = 0; i < indexes.Count; i++)
        {
            if (indexes[i] == columnIndex)
            {
                return i > 0 ? indexes[i - 1] : -1;
            }
        }

        return -1;
    }

    private int GetFirstColumnIndexInGroupOrder()
    {
        if (printData is null)
        {
            return -1;
        }

        SortColumnsByGroupOrder(); // runs once

        var indexes = columnIndexesByGroupOrder!;
        return indexes.Count > 0 ? indexes[0] : 0;
    }

    private int GetLastColumnIndexInGroupOrder()
    {
        if (printData is null)
        {
            return -1;
        }

        SortColumnsByGroupOrder(); // runs once

        var indexes = columnIndexesByGroupOrder!;
        return indexes.Count > 0 ? indexes[^1] : -1;
    }

    private void SortColumnsByGroupOrder()
    {
        var data = printData;
        if (data is null || columnIndexesByGroupOrder is not null)
        {
            return;
        }

        var columnInfo = data.GetColumnInfo()!;
        columnIndexesByGroupOrder = new List<int>(columnInfo.Length);
        for (var i = 0; i < columnInfo.Length; i++)
        {
            columnIndexesByGroupOrder.Add(i);
        }

        columnIndexesByGroupOrder.Sort(new GroupOrderComparator(data));
    }

    /// <summary>Whether the named table or view can be queried (Java's <c>DB.isTableOrViewExists</c>).</summary>
    /// <remarks>The ported <see cref="DB"/> slice has no such method; this is the same probe <c>MQuery</c> uses.</remarks>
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

    private static string? GetString(DbDataReader reader, int index)
        => reader.IsDBNull(index) ? null : Convert.ToString(reader.GetValue(index), CultureInfo.InvariantCulture);

    private static string? GetString(DbDataReader reader, string columnName)
        => GetString(reader, reader.GetOrdinal(columnName));

    private static int GetInt(DbDataReader reader, int index)
        => reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index), CultureInfo.InvariantCulture);

    private static int GetInt(DbDataReader reader, string columnName)
        => GetInt(reader, reader.GetOrdinal(columnName));

    private static object? ReadObject(DbDataReader reader, string columnName)
    {
        var index = reader.GetOrdinal(columnName);
        return reader.IsDBNull(index) ? null : reader.GetValue(index);
    }
}

/// <summary>
/// Table reference info.
/// Port of the package-private <c>org.compiere.print.TableReference</c>.
/// </summary>
public class TableReference
{
    /// <summary>Table name.</summary>
    public string? TableName;

    /// <summary>Key column.</summary>
    public string? KeyColumn;

    /// <summary>Display column.</summary>
    public string? DisplayColumn;

    /// <summary>Displayed.</summary>
    public bool IsValueDisplayed;

    /// <summary>Translated.</summary>
    public bool IsTranslated;
}

/// <summary>
/// Compares column indexes by the sort order to set the level for the grouping.
/// Port of the package-private <c>org.compiere.print.GroupOrderComparator</c>.
/// </summary>
internal sealed class GroupOrderComparator : IComparer<int>
{
    private readonly PrintData printData;

    internal GroupOrderComparator(PrintData data)
    {
        printData = data;
    }

    /// <summary>
    /// Used to compare columns by the sort order to set the level for the grouping.
    /// </summary>
    /// <returns>A negative integer if a comes before b (a&lt;b), positive if b comes before a (b&lt;a) or 0 if it
    /// doesn't matter - both are equivalent.</returns>
    public int Compare(int aIndex, int bIndex)
    {
        if (aIndex == bIndex)
        {
            return 0;
        }

        var columnInfo = printData.GetColumnInfo()!;
        if (aIndex < 0 || aIndex > columnInfo.Length)
        {
            throw new ArgumentException("aIndex out of bounds");
        }

        if (bIndex < 0 || bIndex > columnInfo.Length)
        {
            throw new ArgumentException("bIndex out of bounds");
        }

        var a = columnInfo[aIndex];
        var b = columnInfo[bIndex];

        var result = CompareOrder(a.GetSortOrderIndex(), b.GetSortOrderIndex());
        if (result == 0)
        {
            result = CompareOrder(a.GetDisplayOrderIndex(), b.GetDisplayOrderIndex());
        }

        return result;
    }

    private static int CompareOrder(int a, int b)
    {
        if (a > 0 && b > 0)
        {
            return a - b;
        }

        if (a > 0 && b <= 0)
        {
            return -1 * a;
        }

        if (a <= 0 && b > 0)
        {
            return b;
        }

        // a == 0 && b == 0
        return 0;
    }
}
