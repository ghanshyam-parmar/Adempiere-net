using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Model.Lookup;
using Compiere.Report.Core;
using Compiere.Util;

namespace org.adempiere.webui.acct;

/// <summary>Port of <c>org.adempiere.webui.acct.WAcctViewerData</c> (649 J): the accounting-viewer query data - schema /
/// posting-type / table / organisation pickers, button text and record id, the Fact_Acct report model and query.</summary>
public class WAcctViewerData
{
    /// <summary>windowNo.</summary>
    public int windowNo;

    /// <summary>AD_Client_ID.</summary>
    public int AD_Client_ID;

    /// <summary>The accounting schemas (Java MAcctSchema[] ASchemas).</summary>
    public object[]? ASchemas;

    /// <summary>The schema (Java MAcctSchema ASchema).</summary>
    public object? ASchema;

    /// <summary>documentQuery.</summary>
    public bool documentQuery;

    /// <summary>C_AcctSchema_ID.</summary>
    public int C_AcctSchema_ID;

    /// <summary>PostingType.</summary>
    public string PostingType = string.Empty;

    /// <summary>AD_Org_ID.</summary>
    public int AD_Org_ID;

    /// <summary>DateFrom.</summary>
    public DateTime? DateFrom;

    /// <summary>DateTo.</summary>
    public DateTime? DateTo;

    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID;

    /// <summary>Java Record_ID (document query record).</summary>
    public int Record_ID;

    /// <summary>Java HashMap&lt;String,String&gt; whereInfo: containing column and query.</summary>
    public Dictionary<string, string> whereInfo = [];

    /// <summary>Java HashMap&lt;String,Integer&gt; tableInfo: table name and AD_Table_ID.</summary>
    public Dictionary<string, int> tableInfo = [];

    /// <summary>Java HashMap&lt;String,Integer&gt; buttonRecordID: column and selected record_id.</summary>
    public Dictionary<string, int> buttonRecordID = [];

    /// <summary>Java boolean displayQty.</summary>
    public bool displayQty;

    /// <summary>Java boolean displaySourceAmt.</summary>
    public bool displaySourceAmt;

    /// <summary>Java boolean displayDocumentInfo.</summary>
    public bool displayDocumentInfo;

    /// <summary>Java String sortBy1.</summary>
    public string sortBy1 = string.Empty;

    /// <summary>Java String sortBy2.</summary>
    public string sortBy2 = string.Empty;

    /// <summary>Java String sortBy3.</summary>
    public string sortBy3 = string.Empty;

    /// <summary>Java String sortBy4.</summary>
    public string sortBy4 = string.Empty;

    /// <summary>Java boolean group1.</summary>
    public bool group1;

    /// <summary>Java boolean group2.</summary>
    public bool group2;

    /// <summary>Java boolean group3.</summary>
    public bool group3;

    /// <summary>Java boolean group4.</summary>
    public bool group4;

    /// <summary>Java int m_leadingColumns (leasing columns).</summary>
    private int m_leadingColumns;

    /// <summary>Java String m_ref1: UserElement1 reference.</summary>
    private string? m_ref1;

    /// <summary>Java String m_ref2: UserElement2 reference.</summary>
    private string? m_ref2;

    /// <summary>Java static CLogger log.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WAcctViewerData));

    /// <summary>Java <c>WAcctViewerData(Properties ctx, int windowNo, int ad_Client_ID, int ad_Table_ID)</c>: takes the
    /// client accounting schemas (falling back to the window/global AD_Client_ID context) and selects the first schema.</summary>
    public WAcctViewerData(IDictionary<string, object?> ctx, int windowNo, int ad_Client_ID, int ad_Table_ID)
    {
        this.windowNo = windowNo;
        this.AD_Client_ID = ad_Client_ID;

        if (this.AD_Client_ID == 0)
        {
            this.AD_Client_ID = Env.GetContextAsInt(Env.GetCtx(), windowNo, "AD_Client_ID");
        }

        if (this.AD_Client_ID == 0)
        {
            this.AD_Client_ID = Env.GetContextAsInt(Env.GetCtx(), "AD_Client_ID");
        }

        this.AD_Table_ID = ad_Table_ID;

        var schemas = MAcctSchema.GetClientAcctSchema(ctx, this.AD_Client_ID);
        ASchemas = schemas.Cast<object>().ToArray();
        ASchema = ASchemas.Length > 0 ? ASchemas[0] : null;
    }

    /// <summary>Java <c>dispose()</c>: clears the schema selection and the window context (the whereInfo cache is not
    /// modelled in the port).</summary>
    public void dispose()
    {
        ASchemas = null;
        ASchema = null;
        Compiere.Util.Env.ClearWinContext(Compiere.Util.Env.GetCtx(), windowNo);
    }

    /// <summary>Java <c>fillAcctSchema(Listbox cb)</c>: appends one (C_AcctSchema_ID, Name) KeyNamePair per schema.</summary>
    protected internal void fillAcctSchema(Component.Listbox cb)
    {
        if (ASchemas is null)
        {
            return;
        }

        foreach (var o in ASchemas)
        {
            if (o is not MAcctSchema schema)
            {
                continue;
            }

            var key = new KeyNamePair(schema.C_AcctSchema_ID, schema.Name);
            cb.appendItem(key.Name, key);
        }
    }

    /// <summary>Java <c>fillPostingType(Listbox cb)</c>: the PostingType list (AD_Reference_ID 125) values.</summary>
    protected internal void fillPostingType(Component.Listbox cb)
    {
        const int AD_Reference_ID = 125;
        var pt = MRefList.GetList(Env.GetCtx(), AD_Reference_ID, true);

        foreach (var p in pt)
        {
            cb.appendItem(p.Name, p);
        }
    }

    /// <summary>Java <c>fillTable(Listbox cb)</c>: the Posted tables as (TableName, translated key column name) ValueNamePairs;
    /// also fills tableInfo (TableName, AD_Table_ID).</summary>
    protected internal void fillTable(Component.Listbox cb)
    {
        var sql = "SELECT AD_Table_ID, TableName FROM AD_Table t "
            + "WHERE EXISTS (SELECT * FROM AD_Column c"
            + " WHERE t.AD_Table_ID=c.AD_Table_ID AND c.ColumnName='Posted')"
            + " AND IsView='N'";

        try
        {
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var id = rs.GetInt32(0);
                var tableName = rs.GetString(1);
                var name = Msg.Translate(Env.GetCtx(), tableName + "_ID");

                var pp = new ValueNamePair(tableName, name);
                cb.appendItem(pp.Name, pp);
                tableInfo[tableName] = id;
            }
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }
    }

    /// <summary>Java <c>fillOrg(Listbox cb)</c>: the empty KeyNamePair plus the client's organisations (AD_Org_ID, Name)
    /// ordered by Value.</summary>
    protected internal void fillOrg(Component.Listbox cb)
    {
        var pp = new KeyNamePair(0, "");
        cb.appendItem(pp.Name, pp);
        var sql = "SELECT AD_Org_ID, Name FROM AD_Org WHERE AD_Client_ID=? ORDER BY Value";

        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Client_ID });
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var key = new KeyNamePair(rs.GetInt32(0), rs.GetString(1));
                cb.appendItem(key.Name, key);
            }
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }
    }

    /// <summary>Java <c>getButtonText(String tableName, String columnName, String selectSQL)</c>: the embedded TableDir
    /// lookup value for the row selected by selectSQL; falls back to "&lt;selectSQL&gt;" on error.</summary>
    protected internal string getButtonText(string tableName, string columnName, string selectSQL)
    {
        //  SELECT (<embedded>) FROM tableName avd WHERE avd.<selectSQL>
        var sql = new System.Text.StringBuilder("SELECT (");
        var language = Env.GetLanguage(Env.GetCtx());

        sql.Append(MLookupFactory.GetLookup_TableDirEmbed(language, columnName, "avd"))
            .Append(") FROM ").Append(tableName).Append(" avd WHERE avd.").Append(selectSQL);
        var retValue = "<" + selectSQL + ">";

        try
        {
            using var stmt = DB.PrepareStatement(sql.ToString());
            var o = stmt.ExecuteScalar();
            if (o is not null && o is not DBNull)
            {
                retValue = o.ToString() ?? retValue;
            }
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }

        return retValue;
    }

    /// <summary>Java <c>getButtonRecordID(String keyColumn)</c>: the selected record id stored for the button column (0
    /// when none).</summary>
    protected internal int getButtonRecordID(string keyColumn)
    {
        if (buttonRecordID.TryGetValue(keyColumn, out var record_id) && record_id != 0)
        {
            return record_id;
        }

        return 0;
    }

    /// <summary>Java <c>query()</c>: builds the Fact_Acct where/order clause from the selection state (schema, posting
    /// type, document or whereInfo + dates + org), applies grouping and the Amount totals, runs the query and returns the
    /// report model.</summary>
    protected internal RModel query()
    {
        //  Set Where Clause
        var whereClause = new System.Text.StringBuilder();

        //  Add Organization (schema)
        if (C_AcctSchema_ID != 0)
        {
            whereClause.Append(RModel.TABLE_ALIAS).Append(".C_AcctSchema_ID=").Append(C_AcctSchema_ID);
        }

        //	Posting Type Selected
        if (!string.IsNullOrEmpty(PostingType))
        {
            if (whereClause.Length > 0)
            {
                whereClause.Append(" AND ");
            }

            whereClause.Append(RModel.TABLE_ALIAS)
                .Append(".PostingType='").Append(PostingType).Append('\'');
        }

        if (documentQuery)
        {
            if (whereClause.Length > 0)
            {
                whereClause.Append(" AND ");
            }

            whereClause.Append(RModel.TABLE_ALIAS).Append(".AD_Table_ID=").Append(AD_Table_ID)
                .Append(" AND ").Append(RModel.TABLE_ALIAS).Append(".Record_ID=").Append(Record_ID);
        }
        else
        {
            //  get values (Queries)
            foreach (var where in whereInfo.Values)
            {
                if (!string.IsNullOrEmpty(where))
                {
                    if (whereClause.Length > 0)
                    {
                        whereClause.Append(" AND ");
                    }

                    whereClause.Append(RModel.TABLE_ALIAS).Append('.').Append(where);
                }
            }

            if (DateFrom is not null || DateTo is not null)
            {
                if (whereClause.Length > 0)
                {
                    whereClause.Append(" AND ");
                }

                if (DateFrom is not null && DateTo is not null)
                {
                    whereClause.Append("TRUNC(").Append(RModel.TABLE_ALIAS).Append(".DateAcct, 'DD') BETWEEN ")
                        .Append(DB.To_Date(DateFrom.Value)).Append(" AND ").Append(DB.To_Date(DateTo.Value));
                }
                else if (DateFrom is not null)
                {
                    whereClause.Append("TRUNC(").Append(RModel.TABLE_ALIAS).Append(".DateAcct, 'DD') >= ")
                        .Append(DB.To_Date(DateFrom.Value));
                }
                else
                {
                    whereClause.Append("TRUNC(").Append(RModel.TABLE_ALIAS).Append(".DateAcct, 'DD') <= ")
                        .Append(DB.To_Date(DateTo!.Value));
                }
            }

            //  Add Organization
            if (AD_Org_ID != 0)
            {
                if (whereClause.Length > 0)
                {
                    whereClause.Append(" AND ");
                }

                whereClause.Append(RModel.TABLE_ALIAS).Append(".AD_Org_ID=").Append(AD_Org_ID);
            }
        }

        //  Set Order By Clause
        var orderClause = new System.Text.StringBuilder();

        if (sortBy1.Length > 0)
        {
            orderClause.Append(RModel.TABLE_ALIAS).Append('.').Append(sortBy1);
        }

        if (sortBy2.Length > 0)
        {
            if (orderClause.Length > 0)
            {
                orderClause.Append(',');
            }

            orderClause.Append(RModel.TABLE_ALIAS).Append('.').Append(sortBy2);
        }

        if (sortBy3.Length > 0)
        {
            if (orderClause.Length > 0)
            {
                orderClause.Append(',');
            }

            orderClause.Append(RModel.TABLE_ALIAS).Append('.').Append(sortBy3);
        }

        if (sortBy4.Length > 0)
        {
            if (orderClause.Length > 0)
            {
                orderClause.Append(',');
            }

            orderClause.Append(RModel.TABLE_ALIAS).Append('.').Append(sortBy4);
        }

        if (orderClause.Length == 0)
        {
            orderClause.Append(RModel.TABLE_ALIAS).Append(".Fact_Acct_ID");
        }

        var rm = getRModel();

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
    } // query

    /// <summary>Java <c>getRModel()</c>: creates the Fact_Acct report model - key columns (date/ID) from the leading sort
    /// and account-schema element columns, the debit/credit amounts, the optional source-amount / quantity / document
    /// info columns and the PostingType list column when no posting type filter is set.</summary>
    public RModel getRModel()
    {
        var ctx = Env.GetCtx();
        var rm = new RModel("Fact_Acct");

        //  Add Key (Lookups)
        var keys = createKeyColumns();
        var max = m_leadingColumns;

        if (max == 0)
        {
            max = keys.Count;
        }

        for (var i = 0; i < max; i++)
        {
            var column = keys[i];

            if (column is not null && column.StartsWith("Date", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.Date));
            }
            else if (column is not null && column.EndsWith("_ID", StringComparison.Ordinal))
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

        //	Remaining Keys
        var elements = (ASchema as MAcctSchema)?.GetAcctSchemaElements() ?? [];
        for (var i = max; i < keys.Count; i++)
        {
            var column = keys[i];

            if (column is not null && column.StartsWith("Date", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.Date));
            }
            else if (column is not null && column.StartsWith("UserElement", StringComparison.Ordinal))
            {
                //	The account schema element for this user element column gives the reference of the column
                var element = elements.FirstOrDefault(acctSchemaElement =>
                    (acctSchemaElement.GetColumnName() ?? string.Empty).Contains(column, StringComparison.Ordinal)
                    && (acctSchemaElement.ElementType ?? string.Empty).StartsWith("X", StringComparison.Ordinal));
                if (element is not null)
                {
                    var columnInfo = MColumn.Get(ctx, element.AD_Column_ID);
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
            }
            else if (column is not null && column.EndsWith("_ID", StringComparison.Ordinal))
            {
                rm.AddColumn(new RColumn(ctx, column, DisplayType.TableDir));
            }
        }

        //	Info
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

        if (string.IsNullOrEmpty(PostingType))
        {
            //	teo_sarca, [ 1664208 ] PostingType list reference (125)
            rm.AddColumn(new RColumn(ctx, "PostingType", DisplayType.List,
                RModel.TABLE_ALIAS + ".PostingType", 125, null));
        }

        return rm;
    } // getRModel

    /// <summary>Java private <c>createKeyColumns()</c>: the sort-by columns and the accounting-schema element columns in
    /// sequence (deduplicated); also determines m_leadingColumns and the UserElement display references.</summary>
    private List<string> createKeyColumns()
    {
        var columns = new List<string>();
        m_leadingColumns = 0;

        //  Sorting Fields
        columns.Add(sortBy1); //  may add ""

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
        var elements = (ASchema as MAcctSchema)?.GetAcctSchemaElements() ?? [];
        foreach (var ase in elements)
        {
            if (m_leadingColumns == 0 && columns.Contains("AD_Org_ID") && columns.Contains("Account_ID"))
            {
                m_leadingColumns = columns.Count;
            }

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
    } // createKeyColumns
}
