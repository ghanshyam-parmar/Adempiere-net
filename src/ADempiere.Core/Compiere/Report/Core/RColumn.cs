using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Report.Core;

/// <summary>
/// Report column: the column name, the translated header, the SQL select code, the display type and the value class that
/// decide how one column of a report model is read from the database and displayed. Port of
/// <c>org.compiere.report.core.RColumn</c>.
/// </summary>
/// <remarks>
/// <para>The two families of constructors are both kept: the <c>(ctx, columnName, displayType, …)</c> family derives the
/// SQL (including the embedded lookup SQL for TableDir/List/Search columns) from the dictionary, and the
/// <c>(colHeader, colSQL, colClass)</c> constructor creates a plain info column.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object (the port's context shape), as in
/// the ported <see cref="Compiere.Acct.AcctViewerData"/>; <see cref="Env.GetCtx"/> supplies it.</item>
/// <item><c>java.lang.Class&lt;?&gt;</c> → <see cref="Type"/>: Java's <c>String.class</c>, <c>BigDecimal.class</c>,
/// <c>Double.class</c>, <c>Integer.class</c>, <c>Timestamp.class</c> and <c>Boolean.class</c> become
/// <see cref="string"/>, <see cref="decimal"/>, <see cref="double"/>, <see cref="int"/>, <see cref="DateTime"/> and
/// <see cref="bool"/>. The classes are kept exactly as Java assigned them (<c>Double</c> for Quantity/Number/CostPrice,
/// <c>BigDecimal</c> for Amount) because the ported <see cref="RModelData"/> reads the database by these classes.</item>
/// <item><c>Msg.translate(ctx, …)</c> → <see cref="Msg.Translate(IDictionary{string,object?},string?)"/>;
/// <c>Env.getAD_Language</c>/<c>Language.getLanguage</c> → <see cref="Env.GetAD_Language"/> and
/// <see cref="Language.GetLanguage"/>.</item>
/// <item><c>MLookupFactory.getLookup_ListEmbed</c>/<c>getLookup_TableDirEmbed</c>/<c>getLookup_TableEmbed</c> → the ported
/// <see cref="MLookupFactory"/> methods of the same names (the embedded lookup SQL builders).</item>
/// <item><c>String.equals</c>/<c>String.startsWith</c> → ordinal <see cref="string"/> comparisons
/// (<see cref="string.Equals(string?,string?)"/> is ordinal, and <see cref="string.StartsWith(string,StringComparison)"/>
/// is called with <see cref="StringComparison.Ordinal"/>).</item>
/// <item><c>StringBuffer</c> → string concatenation. Java's <c>StringBuffer.append(null)</c> writes the text
/// <c>"null"</c>; <see cref="ToString"/> spells that out so the text is identical.</item>
/// <item>Java's commented-out <c>DisplayType.Table</c> block is kept as a comment, exactly where it was.</item>
/// </list>
/// </remarks>
public class RColumn
{
    /// <summary>
    /// Creates a report column (Java <c>RColumn(Properties, String, int)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    public RColumn(IDictionary<string, object?> ctx, string? columnName, int displayType)
        : this(ctx, columnName, displayType, null, 0, null)
    {
    }   //  RColumn

    /// <summary>
    /// Creates a report column with a list/table reference (Java <c>RColumn(Properties, String, int, int)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="adReferenceValueId">the <c>AD_Reference_Value_ID</c> of the list/table reference.</param>
    public RColumn(IDictionary<string, object?> ctx, string? columnName, int displayType,
        int adReferenceValueId)
        : this(ctx, columnName, displayType, null, adReferenceValueId, null)
    {
    }   //  RColumn

    /// <summary>
    /// Creates a report column with explicit SQL (Java <c>RColumn(Properties, String, int, String)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="sql">the SQL select code; <see langword="null"/> uses the column name. It is overwritten for
    /// TableDir and Search columns.</param>
    public RColumn(IDictionary<string, object?> ctx, string? columnName, int displayType, string? sql)
        : this(ctx, columnName, displayType, sql, 0, null)
    {
    }   //  RColumn

    /// <summary>
    /// Creates a report column from the dictionary: the header is the translated column name, the value class and the
    /// display SQL are derived from the display type, and TableDir/List/Search columns get their embedded lookup SQL
    /// appended (Java <c>RColumn(Properties, String, int, String, int, String)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="columnName">the column name.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="sql">the SQL select code; <see langword="null"/> uses the column name. It is overwritten for
    /// TableDir and Search columns.</param>
    /// <param name="adReferenceValueId">the <c>AD_Reference_Value_ID</c> of the list/table reference.</param>
    /// <param name="refColumnName">the UserReference column name (used for <c>UserElement</c> columns).</param>
    public RColumn(IDictionary<string, object?> ctx, string? columnName, int displayType,
        string? sql, int adReferenceValueId, string? refColumnName)
    {
        m_columnName = columnName;
        m_colHeader = Msg.Translate(ctx, columnName);
        if (refColumnName is not null)
        {
            m_colHeader = Msg.Translate(ctx, refColumnName);
        }

        m_displayType = displayType;
        m_colSQL = sql;
        if (string.IsNullOrEmpty(m_colSQL))
        {
            m_colSQL = columnName;
        }

        //  Strings
        if (DisplayType.IsText(displayType))
        {
            m_colClass = typeof(string);                    //  default size=30
        }
        //  Amounts
        else if (displayType == DisplayType.Amount)
        {
            m_colClass = typeof(decimal);
            m_colSize = 70;
        }
        //  Boolean
        else if (displayType == DisplayType.YesNo)
        {
            m_colClass = typeof(bool);
        }
        //  Date
        else if (DisplayType.IsDate(displayType))
        {
            m_colClass = typeof(DateTime);
        }
        //  Number
        else if (displayType == DisplayType.Quantity
            || displayType == DisplayType.Number
            || displayType == DisplayType.CostPrice)
        {
            m_colClass = typeof(double);
            m_colSize = 70;
        }
        //  Integer
        else if (displayType == DisplayType.Integer)
        {
            m_colClass = typeof(int);
        }
        //  List
        else if (displayType == DisplayType.List)
        {
            var language = Language.GetLanguage(Env.GetAD_Language(ctx));
            m_colSQL = "(" + MLookupFactory.GetLookup_ListEmbed(
                language, adReferenceValueId, columnName ?? string.Empty) + ")";
            m_displaySQL = m_colSQL;
            m_colClass = typeof(string);
            m_isIDcol = false;
        }
        else if (displayType == DisplayType.ID)
        {
            m_colClass = typeof(int);
        }
        //  Table
        //  else if (displayType == DisplayType.Table)
        //  {
        //      Language language = Language.getLanguage(Env.getAD_Language(ctx));
        //      m_colSQL += ",(" + MLookupFactory.getLookup_TableEmbed(
        //          language, columnName, RModel.TABLE_ALIAS, AD_Reference_Value_ID) + ")";
        //      m_colClass = String.class;
        //      m_isIDcol = false;
        //  }
        //  TableDir, Search,...
        else
        {
            m_colClass = typeof(string);
            var language = Language.GetLanguage(Env.GetAD_Language(ctx));
            if (columnName == "Account_ID"
                || columnName == "User1_ID" || columnName == "User2_ID"
                || columnName == "User3_ID" || columnName == "User4_ID")
            {
                m_displaySQL = "(" + MLookupFactory.GetLookup_TableDirEmbed(
                    language, "C_ElementValue_ID", RModel.TABLE_ALIAS, columnName) + ")";
                m_colSQL += "," + m_displaySQL;
                m_isIDcol = true;
            }
            else if (columnName is not null && columnName.StartsWith("UserElement", StringComparison.Ordinal)
                && refColumnName is not null)
            {
                if (displayType == DisplayType.Search || displayType == DisplayType.Table)
                {
                    m_displaySQL = "(" + MLookupFactory.GetLookup_TableEmbed(
                        language, columnName, RModel.TABLE_ALIAS, adReferenceValueId) + ")";
                    m_colSQL += "," + m_displaySQL;
                    m_isIDcol = true;
                }
                else if (displayType == DisplayType.TableDir)
                {
                    m_displaySQL = "(" + MLookupFactory.GetLookup_TableDirEmbed(
                        language, refColumnName, RModel.TABLE_ALIAS, columnName) + ")";
                    m_colSQL += "," + m_displaySQL;
                    m_isIDcol = true;
                }
            }
            else if (columnName == "C_LocFrom_ID" || columnName == "C_LocTo_ID")
            {
                m_displaySQL = "(" + MLookupFactory.GetLookup_TableDirEmbed(
                    language, "C_Location_ID", RModel.TABLE_ALIAS, columnName) + ")";
                m_colSQL += "," + m_displaySQL;
                m_isIDcol = true;
            }
            else if (columnName == "AD_OrgTrx_ID")
            {
                m_displaySQL = "(" + MLookupFactory.GetLookup_TableDirEmbed(
                    language, "AD_Org_ID", RModel.TABLE_ALIAS, columnName) + ")";
                m_colSQL += "," + m_displaySQL;
                m_isIDcol = true;
            }
            else if (displayType == DisplayType.TableDir)
            {
                m_displaySQL = "(" + MLookupFactory.GetLookup_TableDirEmbed(
                    language, columnName, RModel.TABLE_ALIAS) + ")";
                m_colSQL += "," + m_displaySQL;
                m_isIDcol = true;
            }
        }
    }   //  RColumn

    /// <summary>
    /// Creates an info column: read-only and not a colour column (Java <c>RColumn(String, String, Class)</c>).
    /// </summary>
    /// <param name="colHeader">the column header.</param>
    /// <param name="colSQL">the SQL select code for the column.</param>
    /// <param name="colClass">the value class that determines the display.</param>
    public RColumn(string? colHeader, string? colSQL, Type? colClass)
    {
        m_colHeader = colHeader;
        m_colSQL = colSQL;
        m_colClass = colClass;
    }   //  RColumn

    /// <summary>Column name (Java <c>m_columnName</c>).</summary>
    private readonly string? m_columnName;

    /// <summary>Column header (Java <c>m_colHeader</c>).</summary>
    private string? m_colHeader;

    /// <summary>Column SQL (Java <c>m_colSQL</c>).</summary>
    private string? m_colSQL;

    /// <summary>Column display SQL (Java <c>m_displaySQL</c>).</summary>
    private string? m_displaySQL;

    /// <summary>Column display class (Java <c>m_colClass</c>).</summary>
    private Type? m_colClass;

    /// <summary>Display type (Java <c>m_displayType</c>).</summary>
    private readonly int m_displayType;

    /// <summary>Column size in pixels (Java <c>m_colSize</c>).</summary>
    private int m_colSize = 30;

    /// <summary>Read-only flag (Java <c>m_readOnly</c>).</summary>
    private bool m_readOnly = true;

    /// <summary>Whether this column determines the row colour (Java <c>m_colorColumn</c>).</summary>
    private bool m_colorColumn;

    /// <summary>Whether this is an ID column, i.e. two values (int and String) are read (Java <c>m_isIDcol</c>).</summary>
    private bool m_isIDcol;

    /// <summary>
    /// The column name (Java <c>getColumnName</c>).
    /// </summary>
    /// <returns>the column name.</returns>
    public string? GetColumnName() => m_columnName;

    /// <summary>
    /// The column header (Java <c>getColHeader</c>).
    /// </summary>
    /// <returns>the translated header.</returns>
    public string? GetColHeader() => m_colHeader;

    /// <summary>
    /// Sets the column header (Java <c>setColHeader</c>).
    /// </summary>
    /// <param name="colHeader">the header.</param>
    public void SetColHeader(string? colHeader) => m_colHeader = colHeader;

    /// <summary>
    /// The column SQL (Java <c>getColSQL</c>).
    /// </summary>
    /// <returns>the SQL select code.</returns>
    public string? GetColSQL() => m_colSQL;

    /// <summary>
    /// Sets the column SQL (Java <c>setColSQL</c>).
    /// </summary>
    /// <param name="colSQL">the SQL select code.</param>
    public void SetColSQL(string? colSQL) => m_colSQL = colSQL;

    /// <summary>
    /// The column display SQL (Java <c>getDisplaySQL</c>): the column name when no display SQL was derived.
    /// </summary>
    /// <returns>the display SQL.</returns>
    public string? GetDisplaySQL() => m_displaySQL ?? m_columnName;

    /// <summary>
    /// Whether this is an ID column, i.e. two values (int and String) are read (Java <c>isIDcol</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsIDcol() => m_isIDcol;

    /// <summary>
    /// The column display class (Java <c>getColClass</c>).
    /// </summary>
    /// <returns>the value type.</returns>
    public Type? GetColClass() => m_colClass;

    /// <summary>
    /// Sets the column display class (Java <c>setColClass</c>).
    /// </summary>
    /// <param name="colClass">the value type.</param>
    public void SetColClass(Type? colClass) => m_colClass = colClass;

    /// <summary>
    /// The column size in pixels (Java <c>getColSize</c>).
    /// </summary>
    /// <returns>the size.</returns>
    public int GetColSize() => m_colSize;

    /// <summary>
    /// Sets the column size in pixels (Java <c>setColSize</c>).
    /// </summary>
    /// <param name="colSize">the size.</param>
    public void SetColSize(int colSize) => m_colSize = colSize;

    /// <summary>
    /// The display type (Java <c>getDisplayType</c>).
    /// </summary>
    /// <returns>the display type.</returns>
    public int GetDisplayType() => m_displayType;

    /// <summary>
    /// Whether the column is read-only (Java <c>isReadOnly</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsReadOnly() => m_readOnly;

    /// <summary>
    /// Sets the read-only flag (Java <c>setReadOnly</c>).
    /// </summary>
    /// <param name="readOnly">the flag.</param>
    public void SetReadOnly(bool readOnly) => m_readOnly = readOnly;

    /// <summary>
    /// Sets whether this column determines the colour of the row (Java <c>setColorColumn</c>).
    /// </summary>
    /// <param name="colorColumn">the flag.</param>
    public void SetColorColumn(bool colorColumn) => m_colorColumn = colorColumn;

    /// <summary>
    /// Whether this column determines the colour of the row (Java <c>isColorColumn</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public bool IsColorColumn() => m_colorColumn;

    /// <summary>
    /// The string representation (Java <c>toString</c>).
    /// </summary>
    /// <returns><c>RColumn[&lt;colSQL&gt;=&lt;colHeader&gt;]</c>.</returns>
    public override string ToString()
        => "RColumn[" + (m_colSQL ?? "null") + "=" + (m_colHeader ?? "null") + "]";
}   //  RColumn
