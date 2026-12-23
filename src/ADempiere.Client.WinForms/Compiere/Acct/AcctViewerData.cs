using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Lookup;
using Compiere.Report.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Acct;

/// <summary>
/// Account viewer state: maintains the state information of <see cref="AcctViewer"/> — the accounting schemas, the
/// selection and display choices, the combo-box contents, the per-segment button selections and the report model the
/// result tables render. Port of <c>org.compiere.acct.AcctViewerData</c>.
/// </summary>
/// <remarks>
/// <para>Java is a package-private class; the port keeps that visibility as <see langword="internal"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object (the port's context shape);
/// <c>HashMap&lt;String,String&gt;</c>/<c>HashMap&lt;String,Integer&gt;</c> → <see cref="Dictionary{TKey,TValue}"/>.</item>
/// <item><c>JComboBox</c> → the ported <see cref="CComboBox"/> (<c>addItem</c> → <see cref="CComboBox.AddElement"/>,
/// <c>setSelectedItem</c> → <see cref="CComboBox.SetSelectedItem"/>).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c>/<c>Statement</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?,int)"/>
/// plus a <see cref="System.Data.Common.DbDataReader"/> and <see cref="JdbcRead"/>; <c>DB.close(rs, pstmt)</c> becomes the
/// <c>using</c> scope. <c>Timestamp</c> → <see cref="DateTime"/>?, <c>DB.TO_DATE</c> → <see cref="DB.To_Date(DateTime,bool)"/>.</item>
/// <item><c>org.compiere.report.core.RModel</c>/<c>RColumn</c> are <b>not ported yet</b> (they are the report-core wave of
/// the port plan). They are named as normal types in the expected <c>Compiere.Report.Core</c> namespace — not stubbed — so
/// this class and <see cref="AcctViewer"/> compile together with that wave, exactly as the ported <see cref="Info"/> names
/// its info-window wave. The members used are <c>RModel.TABLE_ALIAS</c>/<c>FUNCTION_SUM</c>, the
/// <c>RModel(string)</c> constructor, <c>addColumn</c>, <c>getRColumn</c>, <c>getColumnIndex</c>, <c>setGroup</c>,
/// <c>setFunction</c> and <c>query</c>, and the <c>RColumn</c> constructors plus <c>getDisplaySQL</c> (updated
/// 2026-12-16: these classes are ported in <c>Compiere.Report.Core</c> and used directly; the "not ported yet" note
/// above is historical).</item>
/// <item><c>MAcctSchemaElement.getAD_Column()</c> is not a member of the ported <see cref="MAcctSchemaElement"/> (the port
/// keeps the generated <c>AD_Column_ID</c> property only). The two places that navigated to the column use the local
/// helpers <see cref="GetAD_ColumnTableName"/> and a direct <see cref="MColumn"/> read instead (reported gap: add
/// <c>GetAD_Column()</c> to the model class and delete the helpers).</item>
/// <item><c>MColumn.getAD_Reference_ID()/getAD_Reference_Value_ID()</c> → the ported
/// <see cref="MColumn.GetAD_Reference_ID"/>/<see cref="MColumn.GetAD_Reference_Value_ID"/> methods (the generated
/// <c>AD_Reference_ID</c>/<c>AD_Reference_Value_ID</c> properties are only on the <c>X_*</c> model class itself, and
/// <see cref="MColumn"/> is the hand-written subclass); <c>MLookupFactory.getLookup_TableDirEmbed(...)</c> →
/// <see cref="Compiere.Model.Lookup.MLookupFactory.GetLookup_TableDirEmbed(Language,string?,string?)"/>, which lives in the
/// <c>Compiere.Model.Lookup</c> namespace imported above.</item>
/// <item><c>Query(...).setClient_ID().firstOnly()</c> → the ported <see cref="Query.SetClient_ID"/> plus
/// <see cref="Query.First{T}"/> (the port's generic query API).</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, context)</c> is not on the ported <see cref="Env"/> (it has the
/// <c>(ctx, context)</c> and <c>getContext(ctx, windowNo, context)</c> members), so <see cref="GetContextAsInt"/> is a
/// private copy with the Java behaviour (an unparsable value reads as 0).</item>
/// <item><c>Arrays.stream(...).filter(...).map(...).findFirst()</c> → LINQ over the ported
/// <see cref="MAcctSchema.GetAcctSchemaElements"/> array; <c>Optional.ifPresent</c> → a <see langword="null"/> test.</item>
/// <item><c>Env.clearWinContext(WindowNo)</c> in <c>dispose</c> → <see cref="Env.ClearWinContext(IDictionary{string,object?},int)"/>.
/// </item>
/// </list>
/// <para><b>Port gaps:</b></para>
/// <list type="bullet">
/// <item>The report-core types above (see the list item). The class is otherwise complete: every field, constructor,
/// method and SQL of the Java class is ported.</item>
/// <item>Java's <c>getButtonText</c> used a plain <c>Statement</c>; the ported statement factory always prepares a
/// parameterised statement, which runs the same SQL with no parameters.</item>
/// </list>
/// </remarks>
internal class AcctViewerData
{
    /// <summary>The <c>AD_Reference_ID</c> of the PostingType list (Java <c>MFactAcct.POSTINGTYPE_AD_Reference_ID</c>,
    /// value 125; the ported <c>MFactAcct</c> does not declare the constant).</summary>
    internal const int POSTINGTYPE_AD_Reference_ID = 125;

    /// <summary>Window number (Java <c>WindowNo</c>).</summary>
    public int WindowNo;

    /// <summary>Client (Java <c>AD_Client_ID</c>).</summary>
    public int AD_Client_ID;

    /// <summary>All accounting schemas (Java <c>ASchemas</c>).</summary>
    public MAcctSchema[]? ASchemas;

    /// <summary>This accounting schema (Java <c>ASchema</c>).</summary>
    public MAcctSchema? ASchema;

    //  Selection Info
    /// <summary>Document query (Java <c>documentQuery</c>).</summary>
    public bool documentQuery;

    /// <summary>Accounting schema (Java <c>C_AcctSchema_ID</c>).</summary>
    public int C_AcctSchema_ID;

    /// <summary>Posting type (Java <c>PostingType</c>).</summary>
    public string PostingType = "";

    /// <summary>Organization (Java <c>AD_Org_ID</c>).</summary>
    public int AD_Org_ID;

    /// <summary>Date from (Java <c>DateFrom</c>).</summary>
    public DateTime? DateFrom;

    /// <summary>Date to (Java <c>DateTo</c>).</summary>
    public DateTime? DateTo;

    //  Document Table Selection Info
    /// <summary>Table id (Java <c>AD_Table_ID</c>).</summary>
    public int AD_Table_ID;

    /// <summary>Record (Java <c>Record_ID</c>).</summary>
    public int Record_ID;

    /// <summary>Containing column and query (Java <c>whereInfo</c>).</summary>
    public Dictionary<string, string> whereInfo = new();

    /// <summary>Containing column and selected record id (Java <c>buttonRecordID</c>).</summary>
    public Dictionary<string, int> buttonRecordID = new();

    /// <summary>Containing table name and <c>AD_Table_ID</c> (Java <c>tableInfo</c>).</summary>
    public Dictionary<string, int> tableInfo = new();

    //  Display Info
    /// <summary>Display quantity (Java <c>displayQty</c>).</summary>
    internal bool displayQty;

    /// <summary>Display source currency (Java <c>displaySourceAmt</c>).</summary>
    internal bool displaySourceAmt;

    /// <summary>Display document info (Java <c>displayDocumentInfo</c>).</summary>
    internal bool displayDocumentInfo;

    /// <summary>Sort key 1 (Java <c>sortBy1</c>).</summary>
    internal string sortBy1 = "";

    /// <summary>Sort key 2 (Java <c>sortBy2</c>).</summary>
    internal string sortBy2 = "";

    /// <summary>Sort key 3 (Java <c>sortBy3</c>).</summary>
    internal string sortBy3 = "";

    /// <summary>Sort key 4 (Java <c>sortBy4</c>).</summary>
    internal string sortBy4 = "";

    /// <summary>Group by 1 (Java <c>group1</c>).</summary>
    internal bool group1;

    /// <summary>Group by 2 (Java <c>group2</c>).</summary>
    internal bool group2;

    /// <summary>Group by 3 (Java <c>group3</c>).</summary>
    internal bool group3;

    /// <summary>Group by 4 (Java <c>group4</c>).</summary>
    internal bool group4;

    /// <summary>Leading columns (Java <c>m_leadingColumns</c>).</summary>
    private int m_leadingColumns;

    /// <summary>UserElement1 reference (Java <c>m_ref1</c>).</summary>
    private string? m_ref1;

    /// <summary>UserElement2 reference (Java <c>m_ref2</c>).</summary>
    private string? m_ref2;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(AcctViewerData));

    /// <summary>
    /// Constructor (Java <c>AcctViewerData(Properties, int, int, int)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="adClientId">the client.</param>
    /// <param name="adTableId">the table.</param>
    public AcctViewerData(IDictionary<string, object?> ctx, int windowNo, int adClientId, int adTableId)
    {
        WindowNo = windowNo;
        AD_Client_ID = adClientId;
        if (AD_Client_ID == 0)
        {
            AD_Client_ID = GetContextAsInt(ctx, WindowNo, "AD_Client_ID");
        }

        if (AD_Client_ID == 0)
        {
            AD_Client_ID = Env.GetContextAsInt(ctx, "AD_Client_ID");
        }

        AD_Table_ID = adTableId;
        //
        ASchemas = MAcctSchema.GetClientAcctSchema(ctx, AD_Client_ID);
        ASchema = ASchemas[0];
    }   //  AcctViewerData

    /// <summary>Disposes the state (Java <c>dispose</c>).</summary>
    public void Dispose()
    {
        ASchemas = null;
        ASchema = null;
        //
        whereInfo.Clear();
        //
        Env.ClearWinContext(Env.GetCtx(), WindowNo);
    }   //  dispose

    /**************************************************************************
     *  Fill Accounting Schema
     *  @param cb JComboBox to be filled
     *************************************************************************/

    /// <summary>Fills the accounting schema (Java <c>fillAcctSchema</c>).</summary>
    /// <param name="cb">the combo box to fill.</param>
    internal void FillAcctSchema(CComboBox cb)
    {
        if (ASchemas is null)
        {
            return;
        }

        for (var i = 0; i < ASchemas.Length; i++)
        {
            cb.AddElement(new KeyNamePair(ASchemas[i].C_AcctSchema_ID, ASchemas[i].Name));
        }
    }   //  fillAcctSchema

    /// <summary>Fills the posting type (Java <c>fillPostingType</c>).</summary>
    /// <param name="cb">the combo box to fill.</param>
    internal void FillPostingType(CComboBox cb)
    {
        var pt = MRefList.GetList(Env.GetCtx(), POSTINGTYPE_AD_Reference_ID, true);
        for (var i = 0; i < pt.Length; i++)
        {
            cb.AddElement(pt[i]);
        }
    }   //  fillPostingType

    /// <summary>
    /// Fills the table combo with <see cref="ValueNamePair"/> (TableName, translated key column name) and
    /// <see cref="tableInfo"/> with (TableName, AD_Table_ID), and selects the entry for <see cref="AD_Table_ID"/> (Java
    /// <c>fillTable</c>).
    /// </summary>
    /// <param name="cb">the combo box to fill.</param>
    internal void FillTable(CComboBox cb)
    {
        ValueNamePair? select = null;
        //
        const string sql = "SELECT AD_Table_ID, TableName FROM AD_Table t "
            + "WHERE EXISTS (SELECT * FROM AD_Column c"
            + " WHERE t.AD_Table_ID=c.AD_Table_ID AND c.ColumnName='Posted')"
            + " AND IsView='N'";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var id = JdbcRead.GetInt(rs, 0);
                var tableName = JdbcRead.GetString(rs, 1) ?? string.Empty;
                var name = Msg.Translate(Env.GetCtx(), tableName + "_ID");
                //
                var pp = new ValueNamePair(tableName, name);
                cb.AddElement(pp);
                tableInfo[tableName] = id;
                if (id == AD_Table_ID)
                {
                    select = pp;
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        if (select is not null)
        {
            cb.SetSelectedItem(select);
        }
    }   //  fillTable

    /// <summary>Fills the organization combo (Java <c>fillOrg</c>).</summary>
    /// <param name="cb">the combo box to fill.</param>
    internal void FillOrg(CComboBox cb)
    {
        cb.AddElement(new KeyNamePair(0, ""));
        const string sql = "SELECT AD_Org_ID, Name FROM AD_Org WHERE AD_Client_ID=? ORDER BY Value";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [AD_Client_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                cb.AddElement(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
    }   //  fillOrg

    /// <summary>
    /// Gets the button text: <c>SELECT (&lt;embedded&gt;) FROM tableName avd WHERE avd.&lt;selectSQL&gt;</c> (Java
    /// <c>getButtonText</c>).
    /// </summary>
    /// <param name="tableName">the table.</param>
    /// <param name="columnName">the column.</param>
    /// <param name="selectSQL">the selection SQL.</param>
    /// <returns>the text on the button.</returns>
    internal string GetButtonText(string tableName, string columnName, string selectSQL)
    {
        //  SELECT (<embedded>) FROM tableName avd WHERE avd.<selectSQL>
        var sql = new StringBuilder("SELECT (");
        var language = Env.GetLanguage(Env.GetCtx());
        _ = sql.Append(MLookupFactory.GetLookup_TableDirEmbed(language, columnName, "avd"))
            .Append(") FROM ").Append(tableName).Append(" avd WHERE avd.").Append(selectSQL);
        var retValue = "<" + selectSQL + ">";
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(), null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = JdbcRead.GetString(rs, 0) ?? retValue;
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return retValue;
    }   //  getButtonText

    /// <summary>Gets the record id of a segment button (Java <c>getButtonRecordID</c>).</summary>
    /// <param name="keyColumn">the key column.</param>
    /// <returns>the record id, or 0.</returns>
    internal int GetButtonRecordID(string keyColumn)
    {
        if (!buttonRecordID.TryGetValue(keyColumn, out var recordId) || recordId == 0)
        {
            return 0;
        }

        return recordId;
    }   //  getButtonRecordID

    /**************************************************************************
     *  Create Query and submit
     *  @return Report Model
     *************************************************************************/

    /// <summary>
    /// Creates the query and submits it (Java <c>query</c>).
    /// </summary>
    /// <returns>the report model.</returns>
    internal RModel Query()
    {
        //  Set Where Clause
        var whereClause = new StringBuilder();
        //  Add Organization
        if (C_AcctSchema_ID != 0)
        {
            _ = whereClause.Append(RModel.TABLE_ALIAS)
                .Append(".C_AcctSchema_ID=").Append(C_AcctSchema_ID);
        }

        //  Posting Type Selected
        if (PostingType.Length > 0)
        {
            if (whereClause.Length > 0)
            {
                _ = whereClause.Append(" AND ");
            }

            _ = whereClause.Append(RModel.TABLE_ALIAS)
                .Append(".PostingType='").Append(PostingType).Append('\'');
        }

        //
        if (documentQuery)
        {
            if (whereClause.Length > 0)
            {
                _ = whereClause.Append(" AND ");
            }

            _ = whereClause.Append(RModel.TABLE_ALIAS).Append(".AD_Table_ID=").Append(AD_Table_ID)
                .Append(" AND ").Append(RModel.TABLE_ALIAS).Append(".Record_ID=").Append(Record_ID);
        }
        else
        {
            //  get values (Queries)
            foreach (var where in whereInfo.Values)
            {
                if (where.Length > 0)    //  add only if not empty
                {
                    if (whereClause.Length > 0)
                    {
                        _ = whereClause.Append(" AND ");
                    }

                    _ = whereClause.Append(RModel.TABLE_ALIAS).Append('.').Append(where);
                }
            }

            if (DateFrom is not null || DateTo is not null)
            {
                if (whereClause.Length > 0)
                {
                    _ = whereClause.Append(" AND ");
                }

                if (DateFrom is not null && DateTo is not null)
                {
                    _ = whereClause.Append("TRUNC(").Append(RModel.TABLE_ALIAS).Append(".DateAcct, 'DD') BETWEEN ")
                        .Append(DB.To_Date(DateFrom.Value)).Append(" AND ").Append(DB.To_Date(DateTo.Value));
                }
                else if (DateFrom is not null)
                {
                    _ = whereClause.Append("TRUNC(").Append(RModel.TABLE_ALIAS).Append(".DateAcct, 'DD') >= ")
                        .Append(DB.To_Date(DateFrom.Value));
                }
                else    //  DateTo != null
                {
                    _ = whereClause.Append("TRUNC(").Append(RModel.TABLE_ALIAS).Append(".DateAcct, 'DD') <= ")
                        .Append(DB.To_Date(DateTo!.Value));
                }
            }

            //  Add Organization
            if (AD_Org_ID != 0)
            {
                if (whereClause.Length > 0)
                {
                    _ = whereClause.Append(" AND ");
                }

                _ = whereClause.Append(RModel.TABLE_ALIAS).Append(".AD_Org_ID=").Append(AD_Org_ID);
            }
        }

        var rm = GetRModel();

        //  Set Order By Clause
        var orderClause = new StringBuilder();
        AddOrder(rm, orderClause, sortBy1);
        AddOrder(rm, orderClause, sortBy2);
        AddOrder(rm, orderClause, sortBy3);
        AddOrder(rm, orderClause, sortBy4);
        if (orderClause.Length == 0)
        {
            _ = orderClause.Append(RModel.TABLE_ALIAS).Append(".Fact_Acct_ID");
        }

        //  Groups
        if (group1 && sortBy1.Length > 0)
        {
            rm.SetGroup(sortBy1);
        }

        if (group2 && sortBy2.Length > 0)
        {
            rm.SetGroup(sortBy2);
        }

        if (group3 && sortBy3.Length > 0)
        {
            rm.SetGroup(sortBy3);
        }

        if (group4 && sortBy4.Length > 0)
        {
            rm.SetGroup(sortBy4);
        }

        //  Totals
        rm.SetFunction("AmtAcctDr", RModel.FUNCTION_SUM);
        rm.SetFunction("AmtAcctCr", RModel.FUNCTION_SUM);

        rm.Query(Env.GetCtx(), whereClause.ToString(), orderClause.ToString());

        return rm;
    }   //  query

    /// <summary>
    /// Appends one sort column to the order-by clause (Java's four identical <c>sortByN</c> blocks of <c>query</c>).
    /// </summary>
    /// <param name="rm">the report model.</param>
    /// <param name="orderClause">the order-by buffer.</param>
    /// <param name="sortBy">the column name.</param>
    private static void AddOrder(RModel rm, StringBuilder orderClause, string sortBy)
    {
        if (sortBy.Length == 0)
        {
            return;
        }

        if (orderClause.Length > 0)
        {
            _ = orderClause.Append(',');
        }

        var column = rm.GetRColumn(sortBy);
        if (column is not null)
        {
            _ = orderClause.Append(column.GetDisplaySQL());
        }
        else
        {
            _ = orderClause.Append(RModel.TABLE_ALIAS).Append('.').Append(sortBy);
        }
    }

    /// <summary>
    /// Creates the report model (columns) (Java <c>getRModel</c>).
    /// </summary>
    /// <returns>the report model.</returns>
    public RModel GetRModel()
    {
        var ctx = Env.GetCtx();
        var rm = new RModel("Fact_Acct");
        //  Add Key (Lookups)
        var keys = CreateKeyColumns();
        var max = m_leadingColumns;
        if (max == 0)
        {
            max = keys.Count;
        }

        for (var i = 0; i < max; i++)
        {
            var column = keys[i];
            if (column.StartsWith("Date", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.Date));
            }
            else if (column.EndsWith("_ID", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.TableDir));
            }
        }

        //  Main Info
        rm.AddColumn(new RColumn(ctx, "AmtAcctDr", DisplayType.Amount));
        rm.AddColumn(new RColumn(ctx, "AmtAcctCr", DisplayType.Amount));
        if (displaySourceAmt)
        {
            if (!keys.Contains("DateTrx"))
            {
                rm.AddColumn(new RColumn(ctx, "DateTrx", DisplayType.Date));
            }

            rm.AddColumn(new RColumn(ctx, "C_Currency_ID", DisplayType.TableDir));
            rm.AddColumn(new RColumn(ctx, "AmtSourceDr", DisplayType.Amount));
            rm.AddColumn(new RColumn(ctx, "AmtSourceCr", DisplayType.Amount));
            rm.AddColumn(new RColumn(ctx, "Rate", DisplayType.Amount,
                "CASE WHEN (AmtSourceDr + AmtSourceCr) = 0 THEN 0"
                + " ELSE (AmtAcctDr + AmtAcctCr) / (AmtSourceDr + AmtSourceCr) END"));
        }

        //  Remaining Keys
        for (var i = max; i < keys.Count; i++)
        {
            var column = keys[i];
            if (column.StartsWith("Date", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.Date));
            }
            else if (column.StartsWith("UserElement", StringComparison.Ordinal))
            {
                var columnInfo = ASchema?.GetAcctSchemaElements()
                    .Where(acctSchemaElement => acctSchemaElement.GetColumnName().Contains(column, StringComparison.Ordinal)
                        && (acctSchemaElement.ElementType ?? "").StartsWith("X", StringComparison.Ordinal))
                    .Select(acctSchemaElement =>
                        acctSchemaElement.AD_Column_ID > 0
                            ? new MColumn(Env.GetCtx(), acctSchemaElement.AD_Column_ID, null)
                            : null)
                    .FirstOrDefault(columnInfo => columnInfo is not null);

                if (columnInfo is not null)
                {
                    if (column.IndexOf('1') != -1)
                    {
                        rm.AddColumn(new RColumn(ctx, column, columnInfo.GetAD_Reference_ID(), null,
                            columnInfo.GetAD_Reference_Value_ID(), m_ref1));
                    }
                    else
                    {
                        rm.AddColumn(new RColumn(ctx, column, columnInfo.GetAD_Reference_ID(), null,
                            columnInfo.GetAD_Reference_Value_ID(), m_ref2));
                    }
                }
            }
            else if (column.EndsWith("_ID", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.TableDir));
            }
        }

        //  Info
        if (!keys.Contains("DateAcct"))
        {
            rm.AddColumn(new RColumn(ctx, "DateAcct", DisplayType.Date));
        }

        if (!keys.Contains("C_Period_ID"))
        {
            rm.AddColumn(new RColumn(ctx, "C_Period_ID", DisplayType.TableDir));
        }

        if (displayQty)
        {
            rm.AddColumn(new RColumn(ctx, "C_UOM_ID", DisplayType.TableDir));
            rm.AddColumn(new RColumn(ctx, "Qty", DisplayType.Quantity));
        }

        if (displayDocumentInfo)
        {
            rm.AddColumn(new RColumn(ctx, "AD_Table_ID", DisplayType.TableDir));
            rm.AddColumn(new RColumn(ctx, "Record_ID", DisplayType.ID));
            rm.AddColumn(new RColumn(ctx, "Description", DisplayType.StringType));
        }

        if (PostingType.Length == 0)
        {
            rm.AddColumn(new RColumn(ctx, "PostingType", DisplayType.List,    //  teo_sarca, [ 1664208 ]
                RModel.TABLE_ALIAS + ".PostingType",
                POSTINGTYPE_AD_Reference_ID,
                null));
        }

        return rm;
    }   //  createRModel

    /// <summary>
    /// Creates the key columns in sequence (Java <c>createKeyColumns</c>).
    /// </summary>
    /// <returns>the list of key columns.</returns>
    private List<string> CreateKeyColumns()
    {
        var columns = new List<string>();
        m_leadingColumns = 0;
        //  Sorting Fields
        columns.Add(sortBy1);               //  may add ""
        if (!columns.Contains(sortBy2))
        {
            columns.Add(sortBy2);
        }

        if (!columns.Contains(sortBy3))
        {
            columns.Add(sortBy3);
        }

        if (!columns.Contains(sortBy4))
        {
            columns.Add(sortBy4);
        }

        //  Add Account Segments
        var elements = ASchema?.GetAcctSchemaElements() ?? [];
        for (var i = 0; i < elements.Length; i++)
        {
            if (m_leadingColumns == 0 && columns.Contains("AD_Org_ID") && columns.Contains("Account_ID"))
            {
                m_leadingColumns = columns.Count;
            }

            //
            var ase = elements[i];
            var columnName = ase.GetColumnName();
            if (columnName.StartsWith("UserElement", StringComparison.Ordinal))
            {
                if (columnName.IndexOf('1') != -1)
                {
                    m_ref1 = ase.GetDisplayColumnName();
                }
                else
                {
                    m_ref2 = ase.GetDisplayColumnName();
                }
            }

            if (!columns.Contains(columnName))
            {
                columns.Add(columnName);
            }
        }

        if (m_leadingColumns == 0 && columns.Contains("AD_Org_ID") && columns.Contains("Account_ID"))
        {
            m_leadingColumns = columns.Count;
        }

        return columns;
    }   //  createKeyColumns

    /// <summary>
    /// Reads an integer window context value — a private copy of Java's <c>Env.getContextAsInt(ctx, WindowNo, name)</c>,
    /// which the ported <see cref="Env"/> does not declare.
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="name">the context key.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?>? ctx, int windowNo, string name)
    {
        var value = Env.GetContext(ctx, windowNo, name);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    /// <summary>
    /// Returns the table name of a column — the local substitute for the unported
    /// <c>MAcctSchemaElement.getAD_Column().getAD_Table().getTableName()</c> navigation.
    /// </summary>
    /// <param name="adColumnId">the column id.</param>
    /// <returns>the table name, or <see langword="null"/> when the column has no table.</returns>
    internal static string? GetAD_ColumnTableName(int adColumnId)
    {
        const string sql = "SELECT t.TableName FROM AD_Column c"
            + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID)"
            + " WHERE c.AD_Column_ID=?";
        return DB.GetSQLValueStringEx(null, sql, adColumnId);
    }
}   //  AcctViewerData
