using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Eevolution.Grid;

/// <summary>
/// Browse grid row model: the displayed/not-displayed columns of a Smart Browser and their <see cref="GridField"/>
/// values, plus the Browser CallOut processing.
/// Port of <c>org.eevolution.grid.BrowserRow</c> (Java package <c>org.eevolution.grid</c>, 571 lines) — the
/// namespace therefore is <see cref="Adempiere.Eevolution.Grid"/> and not <c>Adempiere.Grid</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>What is preserved.</b> All data/browse logic is ported one-to-one: the browser-field registry (display indexes,
/// table indexes, column-name indexes), the row map of <see cref="GridField"/> values, the display/table index
/// translations, the selected-cell and selected-column accessors, the current-row tracking with its per-row
/// <see cref="GridField.UpdateContext"/> refresh, and the complete callout loop (the <c>@script:</c> JSR-223 branch, the
/// class/method reflection branch, the infinite-loop guard, and the "interrupt on first error" contract).
/// </para>
/// <para>
/// <b>Swing/JTable substitution (precise).</b> Java holds an <c>IBrowserTable m_Table</c> — the JTable adapter — and
/// uses it only to read the selection (<c>getSelectedRow()</c>/<c>getSelectedColumn()</c>) and to push a changed
/// <see cref="GridField"/> back into the table (<c>setValueAt(int,int,GridField)</c>). Following the port's
/// <c>Compiere.Model.GridTable</c> precedent, the table adapter is replaced by plain state plus an event:
/// </para>
/// <list type="bullet">
/// <item><description>selection → <see cref="SetSelectedRow"/> / <see cref="SetSelectedColumn"/> backed by the
/// <see cref="GetSelectedRow"/> / <see cref="GetSelectedColumn"/> values; the default <c>-1</c> is exactly what Java
/// returned when <c>m_Table</c> was <see langword="null"/>. The old null check "<c>m_Table != null</c>" therefore
/// becomes "a selection has been set" (<c>&gt;= 0</c>) in the selected-cell accessors.</description></item>
/// <item><description><c>m_Table.setValueAt(row, column, gridField)</c> → <see cref="ValueAtChanged"/>, carrying the
/// row and the displayed column index exactly as the Java call passed them (for
/// <see cref="SetValueOfColumn(int,string,GridField)"/> and <see cref="SetValue(int,string,object?)"/> the Java
/// arguments are <c>getDisplayIndex(columnIndex)</c>, for <see cref="SetValueOfSelectedCell"/> they are the raw
/// selected row/column). A UI layer subscribes to the event and repaints; this class never repaints anything, exactly
/// as Java's <c>BrowserRow</c> never called <c>repaint()</c> either.</description></item>
/// <item><description><b>Omitted (UI adapter only):</b> Java's <c>getTable()</c>/<c>setTable(IBrowserTable)</c> and the
/// <c>IBrowserTable</c> constructor argument. They exist solely to hand the JTable adapter in and out; there is no
/// table adapter in the port, so the substituted constructor is parameterless. The rest of <c>IBrowserTable</c>
/// (<c>prepareTable</c>, <c>loadTable</c>, <c>convertColumnIndexToModel</c>, totals, colors, column classes) was never
/// used by this class and stays with the browse UI layer.</description></item>
/// </list>
/// <para>
/// <b>MBrowseField substitution (documented gap of the port slice).</b> Java stores
/// <c>org.adempiere.model.MBrowseField</c> per column but only ever reads <c>isDisplayed()</c> (a generated flag) and
/// <c>getAD_View_Column().getColumnName()</c>. <c>MBrowseField</c> is not ported yet; as
/// <c>Adempiere.Model.MBrowse</c> already does for the same reason, this class works with the generated
/// <see cref="X_AD_Browse_Field"/> rows and resolves the view-column name through the generated
/// <see cref="X_AD_View_Column"/> (the same record <c>MBrowseField.getAD_View_Column()</c> loaded through
/// <c>MViewColumn</c>). When <c>MBrowseField</c> is ported, change the element type of
/// <see cref="GetBrowserField"/>/<see cref="AddBrowserField"/> and of the field map back to <c>MBrowseField</c>.
/// </para>
/// <para>
/// <b>BrowserCallOut substitution (documented gap).</b> <c>org.eevolution.grid.BrowserCallOut</c> is not ported. As in
/// the ported <c>Compiere.Model.GridTab.ProcessCallout</c>, the class is resolved by reflection and its
/// <c>start</c>/<c>Start</c> method is invoked with the Java argument list
/// <c>(ctx, method, WindowNo, this, field, value, oldValue, currentRow, currentColumn)</c>; the instance is kept in the
/// active-callout list while it runs. A callout that does not expose that signature yields the same
/// <c>"Callout Invalid: "</c> message Java's cast/interface contract produced.
/// </para>
/// <para>
/// <b>JSR-223 script callouts (documented gap).</b> Java evaluates <c>@script:</c> callouts through
/// <c>MRule.getScriptEngine()</c> / <c>MRule.setContext(ScriptEngine,…)</c> / <c>javax.script.ScriptEngine.eval</c>.
/// Those members are documented gaps of the ported <see cref="MRule"/>, so the rule lookup and the event/rule-type
/// validation are kept verbatim and evaluation returns the documented error string (the caller sees a failed callout
/// instead of silently skipping it).
/// </para>
/// <para>
/// <b>Other substitutions.</b> <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>LinkedHashMap</c> → <see cref="Dictionary{TKey,TValue}"/> (insertion
/// order is not relied upon — Java iterates the row map by numeric row index); <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>StringTokenizer</c> → <see cref="JavaStringTokenizer"/>;
/// <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; the static <c>CLogger log</c> field → a static
/// <c>CLogger</c>; <c>Integer</c> fields/returns that Java auto-unboxed → <see cref="int"/> (no nullable value-type
/// accessors are used).
/// </para>
/// </remarks>
public class BrowserRow
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(BrowserRow));

    /// <summary>Number of displayed columns (Java's <c>noViewColumns</c>).</summary>
    private int noViewColumns;

    /// <summary>Rows: row → (column → field) (Java's <c>rows</c>).</summary>
    private readonly Dictionary<int, Dictionary<int, GridField>> rows;

    /// <summary>Fields (columns) by table column (Java's <c>browserFields</c>).</summary>
    private readonly Dictionary<int, X_AD_Browse_Field> browserFields;

    /// <summary>Field indexes: displayed index → table column (Java's <c>fieldIndexes</c>).</summary>
    private readonly Dictionary<int, int> fieldIndexes;

    /// <summary>Display indexes: table column → displayed index (Java's <c>displayIndex</c>).</summary>
    private readonly Dictionary<int, int> displayIndex;

    /// <summary>Column-name indexes: column name → table column (Java's <c>columnNamesIndex</c>).</summary>
    private readonly Dictionary<string, int> columnNamesIndex;

    /// <summary>Current row (Java's <c>m_CurrentRow</c>).</summary>
    private int m_CurrentRow;

    /// <summary>Selected row (Java read it from <c>IBrowserTable</c>; see the type remarks).</summary>
    private int selectedRow = -1;

    /// <summary>Selected column (Java read it from <c>IBrowserTable</c>; see the type remarks).</summary>
    private int selectedColumn = -1;

    /// <summary>Active BrowserCallOuts (Java's <c>activeCallOuts</c>).</summary>
    private readonly List<string> activeCallOuts = [];

    /// <summary>Active BrowserCallOut instances (Java's <c>activeCallOutInstance</c>; the interface is not ported).</summary>
    private readonly List<object?> activeCallOutInstance = [];

    /// <summary>
    /// Creates the row model. Java's constructor took the <c>IBrowserTable</c> adapter; the port has no adapter (see
    /// the type remarks).
    /// </summary>
    public BrowserRow()
    {
        rows = new Dictionary<int, Dictionary<int, GridField>>();
        browserFields = new Dictionary<int, X_AD_Browse_Field>();
        fieldIndexes = new Dictionary<int, int>();
        displayIndex = new Dictionary<int, int>();
        columnNamesIndex = new Dictionary<string, int>();
    }

    /// <summary>
    /// Raised when a changed field must be shown by the browse table (Java's <c>m_Table.setValueAt(row, column,
    /// gridField)</c>). The column is the displayed column index the Java call passed.
    /// </summary>
    public event EventHandler<(int Row, int Column, GridField Value)>? ValueAtChanged;

    /// <summary>
    /// Adds a column.
    /// </summary>
    /// <param name="field">The browse field (see the <c>MBrowseField</c> substitution in the type remarks).</param>
    /// <param name="column">Table column index.</param>
    public void AddBrowserField(X_AD_Browse_Field field, int column)
    {
        if (field.IsDisplayed == "Y")
        {
            displayIndex[column] = noViewColumns;
            fieldIndexes[noViewColumns] = column;
            noViewColumns++;
        }

        columnNamesIndex[GetViewColumnName(field)] = column;
        browserFields[column] = field;
    }

    /// <summary>
    /// Gets the browse field of a table column.
    /// </summary>
    /// <param name="col">Table column.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public X_AD_Browse_Field? GetBrowserField(int col)
        => browserFields.TryGetValue(col, out var field) ? field : null;

    /// <summary>
    /// Sets a field value in the row map.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="col">Table column.</param>
    /// <param name="gridField">Field value.</param>
    public void SetValue(int row, int col, GridField gridField)
    {
        if (!rows.TryGetValue(row, out var values))
        {
            values = new Dictionary<int, GridField>();
        }

        values[col] = gridField;
        rows[row] = values;
    }

    /// <summary>
    /// Gets the field value from the row map.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="col">Table column.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    /// <remarks>
    /// Java used <c>rows.size() &gt; row</c> and then indexed a <c>LinkedHashMap</c>, so a sparse row number made it
    /// throw a <c>NullPointerException</c>; the port answers <see langword="null"/> in that case instead of failing.
    /// </remarks>
    public GridField? GetValue(int row, int col)
    {
        if (rows.Count > row
            && rows.TryGetValue(row, out var values)
            && values.TryGetValue(col, out var gridField))
        {
            return gridField;
        }

        return null;
    }

    /// <summary>
    /// Gets the fields (columns).
    /// </summary>
    /// <returns>The field map.</returns>
    public Dictionary<int, X_AD_Browse_Field> GetBrowserFields() => browserFields;

    /// <summary>
    /// Gets the rows.
    /// </summary>
    /// <returns>The row map.</returns>
    public Dictionary<int, Dictionary<int, GridField>> GetRows() => rows;

    /// <summary>
    /// Gets the quantity of rows.
    /// </summary>
    /// <returns>Number of rows.</returns>
    public int Size() => rows.Count;

    /// <summary>
    /// Clears the rows.
    /// </summary>
    public void Clear() => rows.Clear();

    /// <summary>
    /// Gets the number of columns.
    /// </summary>
    /// <returns>Number of fields.</returns>
    public int GetColumnCount() => browserFields.Count;

    /// <summary>
    /// Gets the quantity of displayed columns.
    /// </summary>
    /// <returns>Number of displayed columns.</returns>
    public int GetNoViewColumns() => noViewColumns;

    /// <summary>
    /// Gets the displayed index of a table column.
    /// </summary>
    /// <param name="index">Table column.</param>
    /// <returns>The displayed index, or <c>-1</c> when the column is not displayed.</returns>
    /// <remarks>Java unboxed a <c>Integer</c> from the map, which threw a <c>NullPointerException</c> for a
    /// not-displayed column; the port returns <c>-1</c> instead of failing.</remarks>
    public int GetDisplayIndex(int index)
        => displayIndex.TryGetValue(index, out var value) ? value : -1;

    /// <summary>
    /// Gets the table column of a displayed index.
    /// </summary>
    /// <param name="display">Displayed index.</param>
    /// <returns>The table column, or <c>-1</c> when the index is not mapped.</returns>
    /// <remarks>Same <c>Integer</c>-unboxing substitution as <see cref="GetDisplayIndex"/>.</remarks>
    public int GetTableIndex(int display)
        => fieldIndexes.TryGetValue(display, out var value) ? value : -1;

    /// <summary>
    /// Gets the selected row.
    /// </summary>
    /// <returns>The selected row, or <c>-1</c> when nothing is selected (as in Java when there was no table).</returns>
    public int GetSelectedRow() => selectedRow;

    /// <summary>
    /// Sets the selected row (the browse UI sets it; Java read it from <c>IBrowserTable</c>).
    /// </summary>
    /// <param name="row">Selected row, or <c>-1</c> for no selection.</param>
    public void SetSelectedRow(int row) => selectedRow = row;

    /// <summary>
    /// Gets the selected column.
    /// </summary>
    /// <returns>The selected column, or <c>-1</c> when nothing is selected (as in Java when there was no table).</returns>
    public int GetSelectedColumn() => selectedColumn;

    /// <summary>
    /// Sets the selected column (the browse UI sets it; Java read it from <c>IBrowserTable</c>).
    /// </summary>
    /// <param name="column">Selected column, or <c>-1</c> for no selection.</param>
    public void SetSelectedColumn(int column) => selectedColumn = column;

    /// <summary>
    /// Gets the value of the selected cell.
    /// </summary>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public object? GetValueOfSelectedCell()
    {
        if (selectedRow >= 0 && selectedColumn >= 0)
        {
            return GetValue(GetSelectedRow(), GetTableIndex(GetSelectedColumn()));
        }

        return null;
    }

    /// <summary>
    /// Sets the selected cell to a field value and tells the browse table to show it.
    /// </summary>
    /// <param name="gridField">Field value.</param>
    public void SetValueOfSelectedCell(GridField? gridField)
    {
        if (selectedRow >= 0 && selectedColumn >= 0)
        {
            if (gridField is not null)
            {
                FireValueAtChanged(GetSelectedRow(), GetSelectedColumn(), gridField);
            }
        }
    }

    /// <summary>
    /// Gets the value of the current row in a table column.
    /// </summary>
    /// <param name="col">Table column.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    public object? GetValueOfColumn(int col)
    {
        if (selectedRow >= 0)
        {
            return GetValue(GetSelectedRow(), col);
        }

        return null;
    }

    /// <summary>
    /// Sets the value of a column (by column name) in a row and tells the browse table to show it.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="gridField">Field value.</param>
    public void SetValueOfColumn(int row, string columnName, GridField? gridField)
    {
        if (columnNamesIndex.TryGetValue(columnName, out var columnIndex))
        {
            if (gridField is not null)
            {
                FireValueAtChanged(row, GetDisplayIndex(columnIndex), gridField);
            }
        }
    }

    /// <summary>
    /// BR[ 268 ]: sets a value in a column (by column name) of a row. The field is updated in place; displayed columns
    /// are handed to the browse table, not-displayed ones only live in the row map, exactly as in Java.
    /// </summary>
    /// <param name="p_Row">Row.</param>
    /// <param name="p_ColumnName">Column name.</param>
    /// <param name="p_Value">New value.</param>
    public void SetValue(int p_Row, string p_ColumnName, object? p_Value)
    {
        if (!columnNamesIndex.TryGetValue(p_ColumnName, out var columnIndex))
        {
            return;
        }

        // Java unboxed the index and dereferenced the field without a null check; the port keeps that contract.
        var gridField = GetValue(p_Row, columnIndex)!;
        gridField.SetValue(p_Value, true);
        if (gridField.IsDisplayed())
        {
            FireValueAtChanged(p_Row, GetDisplayIndex(columnIndex), gridField);
        }
        else
        {
            SetValue(p_Row, columnIndex, gridField);
        }
    }

    /// <summary>
    /// BR[ 268 ]: sets a value in a column (by column name) of the current row.
    /// </summary>
    /// <param name="p_ColumnName">Column name.</param>
    /// <param name="p_Value">New value.</param>
    public void SetValue(string p_ColumnName, object? p_Value)
        => SetValue(GetCurrentRow(), p_ColumnName, p_Value);

    /// <summary>
    /// BR[ 268 ]: gets the value of a column (by column name) in a row.
    /// </summary>
    /// <param name="p_Row">Row.</param>
    /// <param name="p_ColumnName">Column name.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetValue(int p_Row, string p_ColumnName)
    {
        if (!columnNamesIndex.TryGetValue(p_ColumnName, out var columnIndex))
        {
            return null;
        }

        var gridField = GetValue(p_Row, columnIndex);
        if (gridField is null)
        {
            return null;
        }

        return gridField.GetValue();
    }

    /// <summary>
    /// BR[ 268 ]: gets the value of a column (by column name) in the current row.
    /// </summary>
    /// <param name="p_ColumnName">Column name.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetValue(string p_ColumnName) => GetValue(GetCurrentRow(), p_ColumnName);

    /// <summary>
    /// Gets the value of a column (by column name) in a row.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public object? GetValueOfColumn(int row, string columnName)
    {
        if (columnNamesIndex.TryGetValue(columnName, out var index) && index >= 0)
        {
            return GetValue(row, index);
        }

        return null;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var result = new StringBuilder();
        for (var i = 0; i < rows.Count; i++)
        {
            result.Append(RowToString(i)).Append('\n');
        }

        return result.ToString();
    }

    /// <summary>
    /// Processes the callout(s) of a field. The callout is the string <c>"class.method;class.method;"</c>; a command
    /// without a class name is invalid (as in Java, where the <c>CalloutSystem</c> fallback is only a legacy note).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number.</param>
    /// <param name="field">Field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <param name="currentRow">Current row.</param>
    /// <param name="currentColumn">Current column.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <remarks>
    /// Documented substitutions: <c>BrowserCallOut</c> is not ported (the instance's <c>Start</c>/<c>start</c> method is
    /// located by reflection and invoked with the Java arguments, as <c>GridTab.ProcessCallout</c> already does for
    /// <c>Callout</c>), and the JSR-223 branch keeps Java's rule/type validation but cannot evaluate the script because
    /// <c>MRule.getScriptEngine</c>/<c>setContext</c> are documented gaps of the ported <see cref="MRule"/>.
    /// </remarks>
    public string ProcessCallOut(IDictionary<string, object?> ctx, int WindowNo, GridField field, object? value,
        object? oldValue, int currentRow, int currentColumn)
    {
        // Set current row.
        SetCurrentRow(currentRow);
        // Valid callout.
        var callout = field.GetCallout();
        if (callout.Length == 0)
        {
            return "";
        }

        Log.Fine(field.GetColumnName() + "=" + value
                 + " (" + callout + ") - old=" + oldValue);

        var st = new JavaStringTokenizer(callout, ";,", false);
        while (st.HasMoreTokens()) // for each callout
        {
            var cmd = st.NextToken().Trim();

            // Detect infinite loop.
            if (activeCallOuts.Contains(cmd))
            {
                continue;
            }

            string retValue;
            // FR [1877902]: JSR 223 scripting callouts.
            if (cmd.ToLowerInvariant().StartsWith(MRule.SCRIPT_PREFIX, StringComparison.Ordinal))
            {
                var rule = MRule.Get(ctx, cmd[MRule.SCRIPT_PREFIX.Length..]);
                if (rule is null)
                {
                    retValue = "Callout " + cmd + " not found";
                    Log.Log(LogLevel.Severe, retValue);
                    return retValue;
                }

                if (!(rule.EventType == MRule.EVENTTYPE_Callout
                      && rule.RuleType == MRule.RULETYPE_JSR223ScriptingAPIs))
                {
                    retValue = "Callout " + cmd
                               + " must be of type JSR 223 and event Callout";
                    Log.Log(LogLevel.Severe, retValue);
                    return retValue;
                }

                // Documented gap: MRule.getScriptEngine()/setContext(ScriptEngine,…) and javax.script are not ported.
                retValue = "Callout Invalid: " + cmd + " (JSR 223 scripting engine not available in the port)";
                Log.Log(LogLevel.Severe, retValue);
                return retValue;
            }

            object? call = null;
            string? method = null;
            var methodStart = cmd.LastIndexOf('.');
            try
            {
                if (methodStart != -1) // no class
                {
                    var className = cmd[..methodStart];
                    var cClass = global::Adempiere.Util.JavaClassNameMapper.Resolve(className)
                                 ?? typeof(BrowserRow).Assembly.GetType(className, throwOnError: false);
                    if (cClass is not null)
                    {
                        call = Activator.CreateInstance(cClass);
                    }

                    method = cmd[(methodStart + 1)..];
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "class", e);
                return "Callout Invalid: " + cmd + " (" + e + ")";
            }

            if (call is null || method is null || method.Length == 0)
            {
                return "Callout Invalid: " + method;
            }

            try
            {
                activeCallOuts.Add(cmd);
                activeCallOutInstance.Add(call);
                retValue = InvokeBrowserCallOut(call, method, ctx, WindowNo, field, value, oldValue, currentRow,
                    currentColumn);
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "start", e);
                retValue = "Callout Invalid: " + e;
                return retValue;
            }
            finally
            {
                activeCallOuts.Remove(cmd);
                activeCallOutInstance.Remove(call);
            }

            if (!global::Compiere.Util.Util.IsEmpty(retValue)) // interrupt on first error
            {
                Log.Severe(retValue);
                return retValue;
            }
        } // for each callout

        return "";
    }

    /// <summary>
    /// Sets the current row for callouts and refreshes the context of every field of that row.
    /// </summary>
    /// <param name="p_CurrentRow">Current row.</param>
    public void SetCurrentRow(int p_CurrentRow)
    {
        m_CurrentRow = p_CurrentRow;
        Log.Fine("Row=" + m_CurrentRow);
        if (m_CurrentRow < 0)
        {
            return;
        }

        // Update field values.
        var size = GetColumnCount();
        for (var i = 0; i < size; i++)
        {
            var mField = GetValue(m_CurrentRow, i);
            if (mField is not null)
            {
                mField.UpdateContext();
            }
        }
    }

    /// <summary>
    /// Gets the current row.
    /// </summary>
    /// <returns>Current row.</returns>
    public int GetCurrentRow() => m_CurrentRow;

    /// <summary>
    /// Resolves the view-column name of a browse field (Java's <c>field.getAD_View_Column().getColumnName()</c>).
    /// </summary>
    /// <param name="field">Browse field.</param>
    /// <returns>The column name (never <see langword="null"/>).</returns>
    private static string GetViewColumnName(X_AD_Browse_Field field)
    {
        // MBrowseField caches MViewColumn; the generated pair is loaded here instead (see the type remarks).
        var viewColumn = new X_AD_View_Column(field.GetCtx(), field.AD_View_Column_ID, field.Get_TrxName());
        return viewColumn.ColumnName ?? "";
    }

    /// <summary>
    /// Renders a row map the way Java's <c>LinkedHashMap.toString()</c> renders it (used by <see cref="ToString"/>).
    /// </summary>
    /// <param name="row">Row.</param>
    /// <returns>The rendered row, or <c>"null"</c> for a missing row.</returns>
    private string RowToString(int row)
    {
        if (!rows.TryGetValue(row, out var values))
        {
            return "null";
        }

        var builder = new StringBuilder("{");
        var first = true;
        foreach (var entry in values)
        {
            if (!first)
            {
                builder.Append(", ");
            }

            first = false;
            builder.Append(entry.Key).Append('=').Append(entry.Value);
        }

        return builder.Append('}').ToString();
    }

    /// <summary>
    /// Raises <see cref="ValueAtChanged"/>.
    /// </summary>
    /// <param name="row">Row.</param>
    /// <param name="column">Displayed column index.</param>
    /// <param name="value">Field value.</param>
    private void FireValueAtChanged(int row, int column, GridField value)
        => ValueAtChanged?.Invoke(this, (row, column, value));

    /// <summary>
    /// Invokes the callout's <c>Start</c> method (substitute for <c>((BrowserCallOut)call).start(...)</c>).
    /// </summary>
    /// <param name="call">Callout instance.</param>
    /// <param name="method">Method name the callout should dispatch to (Java's second argument).</param>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="field">Field.</param>
    /// <param name="value">New value.</param>
    /// <param name="oldValue">Old value.</param>
    /// <param name="currentRow">Current row.</param>
    /// <param name="currentColumn">Current column.</param>
    /// <returns>The callout's return value.</returns>
    /// <remarks>
    /// <c>BrowserCallOut</c> is not ported; the port locates the Java-named <c>start</c> method (PascalCase
    /// <c>Start</c> first, since every ported member is PascalCase) with the Java signature
    /// <c>(Properties, String, int, BrowserRow, GridField, Object, Object, int, int)</c>.
    /// </remarks>
    private string InvokeBrowserCallOut(object call, string method, IDictionary<string, object?> ctx, int windowNo,
        GridField field, object? value, object? oldValue, int currentRow, int currentColumn)
    {
        Type[] signature =
        [
            typeof(IDictionary<string, object?>),
            typeof(string),
            typeof(int),
            typeof(BrowserRow),
            typeof(GridField),
            typeof(object),
            typeof(object),
            typeof(int),
            typeof(int)
        ];
        var target = call.GetType().GetMethod("Start", signature)
                     ?? call.GetType().GetMethod("start", signature);
        if (target is null)
        {
            return "Callout Invalid: " + method;
        }

        var result = target.Invoke(call,
            [ctx, method, windowNo, this, field, value, oldValue, currentRow, currentColumn]);
        return result as string ?? "";
    }
}
