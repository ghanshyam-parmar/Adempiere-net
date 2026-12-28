using System.Globalization;
using System.Text;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Adempiere.Controller;

/// <summary>
/// Controller of the "sort tab" dialog: it reads the rows of a table with their sort sequence and optional Yes/No flag,
/// builds the identifier expression for the displayed names and writes the reordered selection back. Port of
/// <c>org.adempiere.controller.SortTabController</c>.
/// </summary>
/// <remarks>
/// <para>The MVC split is kept: this class does the SQL and the model work and the view supplies
/// <see cref="AddItem"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> + <c>setInt</c>/<c>setString</c> →
/// <c>DB.PrepareStatement(sql, parameters, null)</c> plus <see cref="SqlStatement.ExecuteReader"/>; the JDBC argument
/// binding becomes the positional parameter array, the 1-based <c>getInt</c>/<c>getString</c> calls become the 0-based
/// <see cref="JdbcRead"/> accessors, and the Java <c>finally { DB.close(rs, pstmt); }</c> collapses into the
/// <c>using</c> declarations of the statement and the reader.</item>
/// <item><c>java.sql.SQLException</c> → <see cref="Exception"/> (the ADO.NET layer has no JDBC exception type); the Java
/// log-and-continue handling is preserved.</item>
/// <item><c>java.lang.StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>java.lang.Integer</c> → <see cref="int"/> (<c>getIdentifier</c>'s <c>AD_Column_ID</c>).</item>
/// <item><c>java.util.List&lt;ListElement&gt;</c> → <see cref="IList{T}"/> of <see cref="ListElement"/>.</item>
/// <item><c>getClass()</c> in the logger initialiser → <c>typeof(SortTabController)</c>: C# has no per-instance logger
/// factory that would be closer to Java's dynamic class lookup for a non-sealed class.</item>
/// <item><c>"Y".equals(rs.getString(n))</c> → <c>Yes.Equals(JdbcRead.GetString(rs, n - 1), StringComparison.Ordinal)</c>.
/// Java throws a <c>NullPointerException</c> when the column value is <see langword="null"/>; the port treats a NULL flag as
/// "not set", which is the same branch outcome as an inactive row and keeps the controller usable on a sparse dictionary.
/// </item>
/// <item><c>Env.getContextAsInt(ctx, windowNo, columnName)</c> → the ported
/// <see cref="Env.GetContextAsInt(IDictionary{string,object?},int,string?)"/> (Java's window overload, with the same
/// empty-value/malformed-value handling); the local substitute is gone.</item>
/// <item><c>MLookupFactory.getLookup_TableDirEmbed/TableEmbed/ListEmbed</c> → the ported static
/// <c>MLookupFactory.GetLookup_*</c> methods; <c>GetLookup_TableEmbed</c> is nullable in the port, which the identifier
/// string builder renders as an empty fragment, exactly as Java's <c>null</c> concatenation would have.</item>
/// <item><c>MTable.get</c>/<c>getPO</c> and <c>MColumn.get</c> are dereferenced without a null check in Java; the port keeps
/// the same shape with the null-forgiving operator, so a missing table/row fails with the .NET
/// <see cref="NullReferenceException"/> where Java failed with a <c>NullPointerException</c>.</item>
/// </list>
/// </remarks>
public abstract class SortTabController
{
    /// <summary>Literal used when the table has no identifier column (Java <c>"NULL"</c>).</summary>
    private const string NO_IDENTIFIER = "NULL";

    /// <summary>Literal of an active/yes flag (Java <c>"Y"</c>).</summary>
    private const string YES = "Y";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private readonly CLogger log = CLogger.GetCLogger(typeof(SortTabController));

    /// <summary>The table id (Java <c>tableId</c>).</summary>
    private readonly int tableId;

    /// <summary>The sort-order column id (Java <c>columnSortOrderId</c>).</summary>
    private readonly int columnSortOrderId;

    /// <summary>The optional Yes/No column id (Java <c>columnSortYesNoId</c>).</summary>
    private readonly int columnSortYesNoId;

    /// <summary>The table name (Java <c>tableName</c>).</summary>
    private string? tableName;

    /// <summary>The sort-order column name (Java <c>columnSortName</c>).</summary>
    private string? columnSortName;

    /// <summary>The optional Yes/No column name (Java <c>columnYesNoName</c>).</summary>
    private string? columnYesNoName = null;

    /// <summary>The key column name (Java <c>keyColumnName</c>).</summary>
    private string? keyColumnName = null;

    /// <summary>The identifier SQL expression (Java <c>m_IdentifierSql</c>).</summary>
    private string? m_IdentifierSql = null;

    /// <summary>Whether the identifier expression reads the translation table (Java <c>m_IdentifierTranslated</c>).</summary>
    private bool m_IdentifierTranslated;

    /// <summary>The window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>The parent column name (Java <c>m_ParentColumnName</c>).</summary>
    private string? m_ParentColumnName = null;

    /// <summary>Whether the sort tab is writable (Java <c>isReadWrite</c>).</summary>
    private bool isReadWrite = true;

    /// <summary>The parent column id (Java <c>m_ParentColumn_ID</c>).</summary>
    private readonly int m_ParentColumn_ID;

    /// <summary>
    /// Overload constructor without a parent column (Java <c>SortTabController(int, int, int, int)</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tableId">the table id.</param>
    /// <param name="columnSortOrderId">the sort-order column id.</param>
    /// <param name="columnSortYesNoId">the optional Yes/No column id.</param>
    public SortTabController(int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId)
        : this(windowNo, tableId, columnSortOrderId, columnSortYesNoId, 0)
    {
    }

    /// <summary>
    /// Standard constructor (Java <c>SortTabController(int, int, int, int, int)</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tableId">the table id.</param>
    /// <param name="columnSortOrderId">the sort-order column id.</param>
    /// <param name="columnSortYesNoId">the optional Yes/No column id.</param>
    /// <param name="parentColumn_ID">the parent column id, or <c>0</c> for none.</param>
    public SortTabController(int windowNo, int tableId, int columnSortOrderId, int columnSortYesNoId, int parentColumn_ID)
    {
        m_WindowNo = windowNo;
        this.tableId = tableId;
        this.columnSortOrderId = columnSortOrderId;
        this.columnSortYesNoId = columnSortYesNoId;
        m_ParentColumn_ID = parentColumn_ID;
        //	
        DynInit();
    }

    /// <summary>
    /// Dynamic initialisation: resolves the table/column/identifier metadata (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        var identifiersCount = 0;
        var identifierSql = new StringBuilder();
        var sql = "SELECT t.TableName, c.AD_Column_ID, c.ColumnName, e.Name," //	1..4
                  + "c.IsParent, c.IsKey, c.IsIdentifier, c.IsTranslated " //	4..8
                  + "FROM AD_Table t, AD_Column c, AD_Element e "
                  + "WHERE t.AD_Table_ID=?" //	#1
                  + " AND t.AD_Table_ID=c.AD_Table_ID"
                  + " AND (c.AD_Column_ID=? OR AD_Column_ID=?" //	#2..3
                  + " OR c.IsParent='Y' OR c.IsKey='Y' OR c.IsIdentifier='Y')"
                  + " AND c.AD_Element_ID=e.AD_Element_ID";
        var trl = !Env.IsBaseLanguage(Env.GetCtx(), "AD_Element");
        if (trl)
        {
            sql = "SELECT t.TableName, c.AD_Column_ID, c.ColumnName, et.Name," //	1..4
                  + "c.IsParent, c.IsKey, c.IsIdentifier, c.IsTranslated " //	4..8
                  + "FROM AD_Table t, AD_Column c, AD_Element_Trl et "
                  + "WHERE t.AD_Table_ID=?" //	#1
                  + " AND t.AD_Table_ID=c.AD_Table_ID"
                  + " AND (c.AD_Column_ID=? OR AD_Column_ID=?" //	#2..3
                  + "	OR c.IsParent='Y' OR c.IsKey='Y' OR c.IsIdentifier='Y')"
                  + " AND c.AD_Element_ID=et.AD_Element_ID"
                  + " AND et.AD_Language=?"; //	#4
        }

        sql += " ORDER BY c.SeqNo";
        try
        {
            object?[] parameters = trl
                ? new object?[] { tableId, columnSortOrderId, columnSortYesNoId, Env.GetAD_Language(Env.GetCtx()) }
                : new object?[] { tableId, columnSortOrderId, columnSortYesNoId };
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                tableName = JdbcRead.GetString(rs, 0);
                //	Sort Column
                if (columnSortOrderId == JdbcRead.GetInt(rs, 1))
                {
                    log.Fine("Sort=" + JdbcRead.GetString(rs, 0) + "." + JdbcRead.GetString(rs, 2));
                    columnSortName = JdbcRead.GetString(rs, 2);
                }
                //	Optional YesNo
                else if (columnSortYesNoId == JdbcRead.GetInt(rs, 1))
                {
                    log.Fine("YesNo=" + JdbcRead.GetString(rs, 0) + "." + JdbcRead.GetString(rs, 2));
                    columnYesNoName = JdbcRead.GetString(rs, 2);
                }
                //	Parent2
                else if (YES.Equals(JdbcRead.GetString(rs, 4), StringComparison.Ordinal))
                {
                    log.Fine("Parent=" + JdbcRead.GetString(rs, 0) + "." + JdbcRead.GetString(rs, 2));
                    m_ParentColumnName = JdbcRead.GetString(rs, 2);
                }
                //	KeyColumn
                else if (YES.Equals(JdbcRead.GetString(rs, 5), StringComparison.Ordinal))
                {
                    log.Fine("Key=" + JdbcRead.GetString(rs, 0) + "." + JdbcRead.GetString(rs, 2));
                    keyColumnName = JdbcRead.GetString(rs, 2);
                }
                //	Identifier
                else if (YES.Equals(JdbcRead.GetString(rs, 6), StringComparison.Ordinal))
                {
                    log.Fine("Identifier=" + JdbcRead.GetString(rs, 0) + "." + JdbcRead.GetString(rs, 2));
                    var isTranslated = trl && YES.Equals(JdbcRead.GetString(rs, 7), StringComparison.Ordinal);
                    if (identifierSql.Length > 0)
                    {
                        identifierSql.Append(',');
                    }

                    identifierSql.Append(GetIdentifier(JdbcRead.GetString(rs, 0), JdbcRead.GetString(rs, 2),
                        JdbcRead.GetInt(rs, 1), isTranslated));
                    identifiersCount++;
                    if (isTranslated)
                    {
                        m_IdentifierTranslated = true;
                    }
                }
                else
                {
                    log.Fine("??NotUsed??=" + JdbcRead.GetString(rs, 0) + "." + JdbcRead.GetString(rs, 2));
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        //
        if (identifiersCount == 0)
        {
            m_IdentifierSql = NO_IDENTIFIER;
        }
        else if (identifiersCount == 1)
        {
            m_IdentifierSql = identifierSql.ToString();
        }
        else
        {
            m_IdentifierSql = identifierSql.Insert(0, "COALESCE(").Append(')').ToString();
        }

        log.Fine(columnSortName ?? "");
    }

    /// <summary>Loads the rows to be sorted (Java <c>loadData</c>).</summary>
    public void LoadData()
    {
        var sql = new StringBuilder();
        //	Columns
        sql.Append("SELECT t.").Append(keyColumnName) //	1
            .Append(',').Append(m_IdentifierSql) //	2
            .Append(",t.").Append(columnSortName) //	3
            .Append(", t.AD_Client_ID, t.AD_Org_ID"); // 4, 5
        if (columnYesNoName is not null)
        {
            sql.Append(",t.").Append(columnYesNoName); //	6
        }

        //	Tables
        sql.Append(" FROM ").Append(tableName).Append(" t");
        if (m_IdentifierTranslated)
        {
            sql.Append(", ").Append(tableName).Append("_Trl tt");
        }

        //	Where
        if (m_ParentColumnName is null
            && m_ParentColumn_ID != 0)
        {
            m_ParentColumnName = MColumn.GetColumnName(Env.GetCtx(), m_ParentColumn_ID);
        }

        //FR [ 2826406 ]
        if (m_ParentColumnName is not null)
        {
            sql.Append(" WHERE t.").Append(m_ParentColumnName).Append("=?");
        }
        else
        {
            sql.Append(" WHERE 1=?");
        }

        if (m_IdentifierTranslated)
        {
            sql.Append(" AND t.").Append(keyColumnName).Append("=tt.").Append(keyColumnName)
                .Append(" AND tt.AD_Language=?");
        }

        //	Order
        sql.Append(" ORDER BY ");
        if (columnYesNoName is not null)
        {
            sql.Append("6 DESC,"); //	t.IsDisplayed DESC
        }

        sql.Append("3,2"); //	t.SeqNo, tt.Name
        //FR [ 2826406 ]
        int id;
        if (m_ParentColumnName is not null)
        {
            id = Env.GetContextAsInt(Env.GetCtx(), m_WindowNo, m_ParentColumnName);
            log.Fine(sql + " - ID=" + id);
        }
        else
        {
            id = 1;
        }

        try
        {
            object?[] parameters = m_IdentifierTranslated
                ? new object?[] { id, Env.GetAD_Language(Env.GetCtx()) }
                : new object?[] { id };
            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var key = JdbcRead.GetInt(rs, 0);
                var name = JdbcRead.GetString(rs, 1);
                var sequence = JdbcRead.GetInt(rs, 2);
                var isYes = sequence != 0;
                var clientId = JdbcRead.GetInt(rs, 3);
                var orgId = JdbcRead.GetInt(rs, 4);
                if (columnYesNoName is not null)
                {
                    isYes = YES.Equals(JdbcRead.GetString(rs, 5), StringComparison.Ordinal);
                }

                //
                var item = new ListElement(key, name, sequence, isYes, clientId, orgId, tableId);
                AddItem(item);
                // If the one item from "Yes" list is readonly make entire tab readonly
                if (isYes && !item.IsUpdateable())
                {
                    isReadWrite = false;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }
    }

    /// <summary>
    /// Writes the selection back to the database (Java <c>saveData</c>).
    /// </summary>
    /// <param name="noModel">the rows on the "not selected" side.</param>
    /// <param name="yesModel">the rows on the "selected" side, in display order.</param>
    /// <returns><see langword="null"/> when everything was saved, otherwise the comma-separated names that failed.</returns>
    public string? SaveData(IList<ListElement> noModel, IList<ListElement> yesModel)
    {
        //	
        log.Fine("");
        var info = new StringBuilder();
        var table = MTable.Get(Env.GetCtx(), tableId);
        //	noList - Set SortColumn to null and optional YesNo Column to 'N'
        foreach (var item in noModel)
        {
            if (!item.IsUpdateable())
            {
                continue;
            }

            if (item.GetSortNo() == 0 && (columnYesNoName is null || !item.IsYes()))
            {
                continue; // no changes
            }

            //
            var po = table!.GetPO(item.GetKey(), null)!;
            po.Set_ValueOfColumn(columnSortName, 0);
            po.Set_ValueOfColumn(columnYesNoName, false);

            if (po.Save())
            {
                item.SetSortNo(0);
                item.SetIsYes(false);
            }
            else
            {
                if (info.Length > 0)
                {
                    info.Append(", ");
                }

                info.Append(item.Name);
                log.Log(LogLevel.Severe, "NoModel - Not updated: " + keyColumnName + "=" + item.GetKey());
            }
        }

        //	yesList - Set SortColumn to value and optional YesNo Column to 'Y'
        var index = 0;
        foreach (var item in yesModel)
        {
            if (!item.IsUpdateable())
            {
                continue;
            }

            index += 10;
            if (item.GetSortNo() == index && (columnYesNoName is null || item.IsYes()))
            {
                continue; // no changes
            }

            //
            var po = table!.GetPO(item.GetKey(), null)!;
            po.Set_ValueOfColumn(columnSortName, index);
            po.Set_ValueOfColumn(columnYesNoName, true);

            if (po.Save())
            {
                item.SetSortNo(index);
                item.SetIsYes(true);
            }
            else
            {
                if (info.Length > 0)
                {
                    info.Append(", ");
                }

                info.Append(item.Name);
                log.Log(LogLevel.Severe, "YesModel - Not updated: " + keyColumnName + "=" + item.GetKey());
            }
        }

        //	For error
        if (info.Length > 0)
        {
            return info.ToString();
        }

        //	
        return null;
    }

    /// <summary>
    /// Builds the SQL expression that displays the identifier of a column (Java <c>getIdentifier</c>).
    /// </summary>
    /// <param name="tableName">the table name (unused, exactly as in Java).</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="AD_Column_ID">the column id.</param>
    /// <param name="isTranslated">whether the translation table is joined.</param>
    /// <returns>the SQL expression.</returns>
    private string GetIdentifier(string? tableName, string? columnName, int AD_Column_ID, bool isTranslated)
    {
        _ = tableName;
        var language = Language.GetLanguage(Env.GetAD_Language(Env.GetCtx()));
        var sql = new StringBuilder("");
        var column = MColumn.Get(Env.GetCtx(), AD_Column_ID);
        var adReferenceId = column.GetAD_Reference_ID();
        if (DisplayType.TableDir == adReferenceId || DisplayType.Search == adReferenceId)
        {
            sql.Append('(').Append(MLookupFactory.GetLookup_TableDirEmbed(language, columnName, "t")).Append(')');
        }
        else if (DisplayType.Table == adReferenceId)
        {
            sql.Append('(').Append(MLookupFactory.GetLookup_TableEmbed(language, column.GetColumnName(), "t",
                column.GetAD_Reference_Value_ID())).Append(')');
        }
        else if (DisplayType.List == adReferenceId)
        {
            sql.Append('(').Append(MLookupFactory.GetLookup_ListEmbed(language, column.GetAD_Reference_Value_ID(),
                columnName ?? "")).Append(')');
        }
        else
        {
            sql.Append(isTranslated ? "tt." : "t.").Append(columnName);
        }

        return sql.ToString();
    }

    /// <summary>Whether the sort tab may be edited (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsReadWrite() => isReadWrite;

    /// <summary>Adds one row to the view (Java <c>addItem</c>).</summary>
    /// <param name="item">the row.</param>
    public abstract void AddItem(ListElement item);

}
