using System.Data.Common;
using System.Globalization;
using System.Text;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Report.Core;

/// <summary>
/// Report model data — the value object that owns the columns and rows of an <see cref="RModel"/>, builds the SQL from
/// the <see cref="RColumn"/> information, retrieves the data and performs the group breaks and Sum/Count functions. Port
/// of <c>org.compiere.report.core.RModelData</c>.
/// </summary>
/// <remarks>
/// <para>Java is a package-private class; the port keeps that visibility as <see langword="internal"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>PreparedStatement</c>/<c>Statement</c>/<c>ResultSet</c> → the ported <see cref="Compiere.Util.DB"/> statement
/// plus a <see cref="DbDataReader"/> and <see cref="JdbcRead"/>: the Java 1-based JDBC ordinals become 0-based reader
/// ordinals, and <c>rs.next()</c> becomes <see cref="DbDataReader.Read"/>. <c>DB.createStatement()</c> +
/// <c>executeQuery(sql)</c> → <see cref="DB.PrepareStatement(string,string?)"/> with no parameters (the ported statement
/// factory always prepares, which runs the same SQL).</item>
/// <item><c>SQLException</c>/<c>e.printStackTrace()</c> → one <see cref="CLogger"/> SEVERE entry carrying the SQL and the
/// exception (the port's ADO.NET exceptions already carry their stack trace).</item>
/// <item><c>MRole.getDefault(ctx, false).addAccessSQL(sql, RModel.TABLE_ALIAS, SQL_FULLYQUALIFIED, SQL_RO)</c> → the ported
/// <see cref="MRole.GetDefault(IDictionary{string,object?},bool)"/> and <see cref="MRole.AddAccessSQL"/> with the ported
/// boolean <see cref="MRole.SQL_FULLYQUALIFIED"/>/<see cref="MRole.SQL_RO"/> constants (same values as Java's ints).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/> and <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares
/// no <c>ZERO</c>); <c>Timestamp</c> → <see cref="DateTime"/>; <c>Integer</c>/<c>Double</c>/<c>Boolean</c> →
/// <see cref="int"/>/<see cref="double"/>/<see cref="bool"/>.</item>
/// <item><c>java.util.ArrayList</c>/<c>HashMap</c> → <see cref="List{T}"/>/<see cref="Dictionary{TKey,TValue}"/>; the row
/// lists keep their Java mutability (they are the live model data).</item>
/// <item><c>rs.getDouble</c> has no <see cref="JdbcRead"/> accessor, so the private <see cref="ReadDouble"/> repeats the
/// JDBC contract (a NULL reads as 0.0) — reported gap: add <c>JdbcRead.GetDouble</c>.</item>
/// <item><c>new BigDecimal(value.toString())</c> inside a <c>try/catch</c> (the Java "unparsable value counts as zero")
/// → <see cref="decimal.TryParse(string?,NumberStyles,IFormatProvider,out decimal)"/>, which has the same outcome without
/// the exception.</item>
/// <item>Java's identity comparison with the <c>INITVALUE</c> sentinel (<c>==</c>) → <see cref="object.ReferenceEquals"/>.</item>
/// </list>
/// <para><b>Port gaps / preserved upstream quirks:</b></para>
/// <list type="bullet">
/// <item><c>moveRow</c>'s first bound check tests <c>to</c> instead of <c>from</c> (Java: <c>from &lt; 0 || to &gt;=
/// rows.size()</c>); the check is reproduced verbatim.</item>
/// <item>An unparsable function value silently counts as zero (Java catches every exception).</item>
/// </list>
/// </remarks>
internal class RModelData
{
    /// <summary>
    /// Creates the value object; use <see cref="Query"/> to populate it (Java <c>RModelData(String)</c>).
    /// </summary>
    /// <param name="tableName">the table name.</param>
    public RModelData(string tableName)
    {
        m_TableName = tableName;
    }   //  RModelData

    /// <summary>The rows (Java <c>rows</c>). A row may be <see langword="null"/>, exactly as Java's raw
    /// <c>ArrayList</c> allowed.</summary>
    public List<List<object?>?> rows = new();

    /// <summary>The temporary rows (Java <c>m_rows</c>).</summary>
    private readonly List<List<object?>?> m_rows = new();

    /// <summary>The row metadata (Java <c>rowsMeta</c>; the Java class fills and clears it but never reads it).</summary>
    public List<object?> rowsMeta = new();

    /// <summary>The column definitions (Java <c>cols</c>).</summary>
    public List<RColumn> cols = new();

    /// <summary>Table name (Java <c>m_TableName</c>).</summary>
    private readonly string m_TableName;

    /// <summary>Functions by column index (Java <c>functions</c>, an <c>Integer</c>/<c>String</c> map).</summary>
    public Dictionary<int, string?> functions = new();

    /// <summary>Group column indexes (Java <c>groups</c>).</summary>
    public List<int> groups = new();

    /// <summary>Row numbers that are group rows (Java <c>m_groupRows</c>).</summary>
    private readonly List<int> m_groupRows = new();

    /// <summary>Per-row group-row indicator, built on first use (Java <c>m_groupRowsIndicator</c>).</summary>
    private List<bool>? m_groupRowsIndicator;

    /// <summary>The constant one used by the Count function (Java <c>ONE</c>).</summary>
    private static readonly decimal ONE = 1.0m;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(RModelData));

    /// <summary>
    /// Disposes the data (Java <c>dispose</c>): clears the rows, the temporary rows, the row metadata and the columns.
    /// </summary>
    public void Dispose()
    {
        rows.Clear();
        m_rows.Clear();
        rowsMeta.Clear();
        cols.Clear();
    }   //  dispose

    /**************************************************************************
     *  Query
     *  @param ctx
     *  @param  whereClause the SQL where clause (w/o the WHERE)
     *  @param  orderClause
     *************************************************************************/

    /// <summary>
    /// Builds the select statement from the columns, applies the role data-access SQL, retrieves the rows and processes
    /// them (Java <c>query</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="whereClause">the SQL where clause without the <c>WHERE</c>.</param>
    /// <param name="orderClause">the SQL order-by clause without the <c>ORDER BY</c>.</param>
    public void Query(IDictionary<string, object?> ctx, string? whereClause, string? orderClause)
    {
        RColumn? rc = null;
        //  Create SQL
        var sql = new StringBuilder("SELECT ");
        var size = cols.Count;
        for (var i = 0; i < size; i++)
        {
            rc = cols[i];
            if (i > 0)
            {
                _ = sql.Append(',');
            }

            _ = sql.Append(rc.GetColSQL());
        }

        _ = sql.Append(" FROM ").Append(m_TableName).Append(' ').Append(RModel.TABLE_ALIAS);
        if (!string.IsNullOrEmpty(whereClause))
        {
            _ = sql.Append(" WHERE ").Append(whereClause);
        }

        var finalSql = MRole.GetDefault(ctx, false).AddAccessSQL(
            sql.ToString(), RModel.TABLE_ALIAS, MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        if (!string.IsNullOrEmpty(orderClause))
        {
            finalSql += " ORDER BY " + orderClause;
        }

        s_log.Fine(finalSql);

        //  FillData
        var index = 0;      //  reader ordinal (Java's 1-based ResultSet index, 0-based in the port)
        m_rows.Clear();
        try
        {
            using var statement = DB.PrepareStatement(finalSql, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var row = new List<object?>(size);
                index = 0;
                //  Columns
                for (var i = 0; i < size; i++)
                {
                    rc = cols[i];
                    //  Get ID
                    if (rc.IsIDcol())
                    {
                        var key = JdbcRead.GetInt(reader, index++);
                        row.Add(new KeyNamePair(key, JdbcRead.GetString(reader, index++)));
                    }
                    //  Null check
                    else if (reader.IsDBNull(index))
                    {
                        index++;
                        row.Add(null);
                    }
                    else if (rc.GetColClass() == typeof(string))
                    {
                        row.Add(JdbcRead.GetString(reader, index++));
                    }
                    else if (rc.GetColClass() == typeof(decimal))
                    {
                        row.Add(JdbcRead.GetDecimal(reader, index++));
                    }
                    else if (rc.GetColClass() == typeof(double))
                    {
                        row.Add(ReadDouble(reader, index++));
                    }
                    else if (rc.GetColClass() == typeof(int))
                    {
                        row.Add(JdbcRead.GetInt(reader, index++));
                    }
                    else if (rc.GetColClass() == typeof(DateTime))
                    {
                        row.Add(JdbcRead.GetTimestamp(reader, index++));
                    }
                    else if (rc.GetColClass() == typeof(bool))
                    {
                        row.Add(JdbcRead.GetYesNo(reader, index++));
                    }
                    else    //  should not happen
                    {
                        row.Add(JdbcRead.GetString(reader, index++));
                    }
                }

                m_rows.Add(row);
            }
        }
        catch (Exception e)
        {
            if (index == 0)
            {
                s_log.Log(LogLevel.Severe, finalSql, e);
            }
            else
            {
                s_log.Log(LogLevel.Severe, "Index=" + index + "," + (rc is null ? string.Empty : rc.ToString()), e);
            }
        }

        Process();
    }   //  query

    /// <summary>
    /// Processes the data: copies <c>m_rows</c> into <see cref="rows"/> and performs the group breaks and functions
    /// (Java <c>process</c>).
    /// </summary>
    private void Process()
    {
        s_log.Fine("Start Rows=" + m_rows.Count);

        //  Row level Funcions
        //  would come here

        //  Group by Values
        var gSize = groups.Count;
        var groupBys = new int[gSize];
        var groupBysValue = new object?[gSize];
        var initValue = new object();
        for (var i = 0; i < gSize; i++)
        {
            groupBys[i] = groups[i];
            groupBysValue[i] = initValue;
            s_log.Fine("GroupBy level=" + i + " col=" + groupBys[i]);
        }

        //  Add additional row to force group change
        if (gSize > 0)
        {
            var newRow = new List<object?>();
            for (var c = 0; c < cols.Count; c++)
            {
                newRow.Add("");
            }

            m_rows.Add(newRow);
        }

        //  Function Values - Function - GroupValue
        var fSize = functions.Count;
        var funcCols = new int[fSize];
        var funcFuns = new string[fSize];
        var index = 0;
        foreach (var function in functions)
        {
            funcCols[index] = function.Key;
            funcFuns[index] = function.Value ?? string.Empty;
            s_log.Fine("Function " + funcFuns[index] + " col=" + funcCols[index]);
            index++;
        }

        var funcVals = new decimal[fSize][];
        for (var f = 0; f < fSize; f++)
        {
            funcVals[f] = new decimal[gSize + 1];
        }

        var totalIndex = gSize;  //  place for overall total
        s_log.Fine("FunctionValues = [ " + fSize + " * " + (gSize + 1) + " ]");
        for (var f = 0; f < fSize; f++)
        {
            for (var g = 0; g < gSize + 1; g++)
            {
                funcVals[f][g] = 0m;
            }
        }

        rows.Clear();
        //  Copy m_rows into rows
        for (var r = 0; r < m_rows.Count; r++)
        {
            var row = m_rows[r]!;
            //  do we have a group break
            var haveBreak = new bool[groupBys.Length];
            for (var level = 0; level < groupBys.Length; level++)
            {
                var idx = groupBys[level];
                if (ReferenceEquals(groupBysValue[level], initValue))
                {
                    haveBreak[level] = false;
                }
                else if (!groupBysValue[level]!.Equals(row[idx]))
                {
                    haveBreak[level] = true;
                }
                else
                {
                    haveBreak[level] = false;
                }

                //  previous level had a break
                if (level > 0 && haveBreak[level - 1])
                {
                    haveBreak[level] = true;
                }
            }

            //  create group levels - reverse order
            for (var level = groupBys.Length - 1; level >= 0; level--)
            {
                var idx = groupBys[level];
                if (ReferenceEquals(groupBysValue[level], initValue))
                {
                    groupBysValue[level] = row[idx];
                }
                else if (haveBreak[level])
                {
                    //  create new row
                    var newRow = new List<object?>();
                    for (var c = 0; c < cols.Count; c++)
                    {
                        if (c == idx)   //  the group column
                        {
                            if (groupBysValue[c] is null || groupBysValue[c]!.ToString()!.Length == 0)
                            {
                                newRow.Add("=");
                            }
                            else
                            {
                                newRow.Add(groupBysValue[c]);
                            }
                        }
                        else
                        {
                            var found = false;
                            for (var fc = 0; fc < funcCols.Length; fc++)
                            {
                                if (c == funcCols[fc])
                                {
                                    newRow.Add(funcVals[fc][level]);
                                    funcVals[fc][level] = 0m;
                                    found = true;
                                }
                            }

                            if (!found)
                            {
                                newRow.Add(null);
                            }
                        }
                    }   //  for all columns

                    m_groupRows.Add(rows.Count); //  group row indicator
                    rows.Add(newRow);
                    groupBysValue[level] = row[idx];
                }
            }   //  for all groups

            //  functions
            for (var fc = 0; fc < funcCols.Length; fc++)
            {
                var col = funcCols[fc];
                //  convert value to big decimal
                var value = row[col];
                var bd = 0m;
                if (value is null)
                {
                    //  nothing
                }
                else if (value is decimal amount)
                {
                    bd = amount;
                }
                else
                {
                    _ = decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out bd);
                }

                for (var level = 0; level < gSize + 1; level++)
                {
                    if (funcFuns[fc] == RModel.FUNCTION_SUM)
                    {
                        funcVals[fc][level] += bd;
                    }
                    else if (funcFuns[fc] == RModel.FUNCTION_COUNT)
                    {
                        funcVals[fc][level] += ONE;
                    }
                }   //  for all group levels
            }   //  for all functions

            rows.Add(row);
        }   //  for all m_rows

        //  total row
        if (functions.Count > 0)
        {
            var newRow = new List<object?>();
            for (var c = 0; c < cols.Count; c++)
            {
                var found = false;
                for (var fc = 0; fc < funcCols.Length; fc++)
                {
                    if (c == funcCols[fc])
                    {
                        newRow.Add(funcVals[fc][totalIndex]);
                        found = true;
                    }
                }

                if (!found)
                {
                    newRow.Add(null);
                }
            }   //  for all columns

            //  remove empty row added earlier to force group change
            if (gSize > 0)
            {
                rows.RemoveAt(rows.Count - 1);
            }

            m_groupRows.Add(rows.Count); //  group row indicator
            rows.Add(newRow);
        }

        s_log.Fine("End Rows=" + rows.Count);
        m_rows.Clear();
    }   //  process

    /**************************************************************************
     *  Is Row a Group Row
     *  @param row row index
     *  @return true, if group row
     *************************************************************************/

    /// <summary>
    /// Whether a row is a group row (Java <c>isGroupRow</c>).
    /// </summary>
    /// <param name="row">the row index.</param>
    /// <returns><see langword="true"/> when the row is a group row.</returns>
    public bool IsGroupRow(int row)
    {
        //  build boolean Array
        if (m_groupRowsIndicator is null)
        {
            m_groupRowsIndicator = new List<bool>(rows.Count);
            for (var r = 0; r < rows.Count; r++)
            {
                m_groupRowsIndicator.Add(m_groupRows.Contains(r));
            }
        }

        if (row < 0 || row >= m_groupRowsIndicator.Count)
        {
            return false;
        }

        return m_groupRowsIndicator[row];
    }   // isGroupRow

    /// <summary>
    /// Moves a row (Java <c>moveRow</c>).
    /// </summary>
    /// <param name="from">the source index.</param>
    /// <param name="to">the target index.</param>
    /// <exception cref="ArgumentException">when an index is invalid.</exception>
    /// <remarks><b>Preserved upstream quirk:</b> Java's first check tests <c>to</c> instead of <c>from</c>; the port keeps
    /// the check verbatim.</remarks>
    public void MoveRow(int from, int to)
    {
        if (from < 0 || to >= rows.Count)
        {
            throw new ArgumentException("Row from invalid", nameof(from));
        }

        if (to < 0 || to >= rows.Count)
        {
            throw new ArgumentException("Row to invalid", nameof(to));
        }

        //  Move Data
        var temp = rows[from];
        rows.RemoveAt(from);
        rows.Insert(to, temp);
        //  Move Description indicator >>> m_groupRows is not in sync after row move !!
        if (m_groupRowsIndicator is not null)
        {
            var tempB = m_groupRowsIndicator[from];
            m_groupRowsIndicator.RemoveAt(from);
            m_groupRowsIndicator.Insert(to, tempB);
        }
    }   //  moveRow

    /// <summary>
    /// Reads a double with JDBC semantics: 0.0 for SQL NULL (Java <c>ResultSet.getDouble</c>). Reported gap: the ported
    /// <see cref="JdbcRead"/> has no <c>GetDouble</c>.
    /// </summary>
    /// <param name="reader">the reader.</param>
    /// <param name="ordinal">the 0-based ordinal.</param>
    /// <returns>the value.</returns>
    private static double ReadDouble(DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? 0d : Convert.ToDouble(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
}   //  RModelData
