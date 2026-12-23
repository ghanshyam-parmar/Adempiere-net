using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Enables the Excel-style copy to clipboard on the record grid: <c>Ctrl+C</c> copies the selected rows and
/// <c>Ctrl+Shift+C</c> copies them with a header line. Port of <c>org.compiere.grid.VTableExcelAdapter</c>.
/// </summary>
/// <remarks>
/// <para>Java implements <c>ActionListener</c> and installs two Swing key bindings on the <c>VTable</c>; the action reads
/// the selected rows, formats each cell by its display type and puts the tab-separated text on the system clipboard.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>KeyStroke</c>/<c>registerKeyboardAction(..., JComponent.WHEN_FOCUSED)</c> → the ported grid's
/// <see cref="Control.KeyDown"/> event: WinForms controls have no action map, so the two Java keystrokes are matched by hand
/// (<see cref="Keys.C"/> with Control, and with Control+Shift) and re-dispatched as the Java action commands
/// <see cref="CMD_Copy"/>/<see cref="CMD_CopyWithHeaders"/>.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed(string)"/>, called with the Java
/// action command (the port's action-listener convention).</item>
/// <item><c>java.awt.datatransfer.Clipboard</c>/<c>Toolkit.getDefaultToolkit().getSystemClipboard()</c> →
/// <see cref="Clipboard"/>, which is static in WinForms: the Java <c>system</c> field has no counterpart, and
/// <c>StringSelection</c>/<c>setContents</c> → <see cref="Clipboard.SetText(string)"/>.</item>
/// <item><c>table.getModel() instanceof GridTable</c> → the ported grid's model: <see cref="VTable.GetMTable"/> plus
/// <see cref="GridTab.GetTableModel"/> (a <see cref="DataGridView"/> has no table model of its own).</item>
/// <item><c>table.getSelectedRows()</c> → the grid's <see cref="DataGridView.SelectedRows"/> indexes, sorted ascending like
/// Java's row array; <c>table.getColumnCount()</c> → <see cref="DataGridView.Columns"/> count;
/// <c>table.getValueAt(row,col)</c> → <see cref="GridTab.GetValue(int,string)"/> for the column's field name — the ported
/// grid column already carries the field's column name, so the Java view→model column conversion is implicit and the
/// value keeps its model type (<see cref="bool"/>, <see cref="decimal"/>, <see cref="DateTime"/>, …).</item>
/// <item><c>fields[col]</c> (the model field array indexed by view column) → <see cref="GridTable.GetField(string)"/> for
/// the column's field name, which is the same field without relying on view and model indexes being identical.</item>
/// <item><c>NumberFormat.getNumberInstance(locale)</c> → the ported <see cref="DecimalFormat"/> with the current culture
/// (its defaults are Java's: 3 fraction digits, grouping); <c>DateFormat.getDateInstance(MEDIUM, locale)</c> → the current
/// culture's short-date pattern, because .NET has no "medium" date pattern (<c>sysLocale</c> is the port's
/// <see cref="CultureInfo"/> for Java's <c>Locale</c>).</item>
/// <item><c>CLogMgt.isLevelFine()</c> → <c>CLogMgt.GetLevel() &lt;= LogLevel.Fine</c> (the ported
/// <see cref="CLogMgt"/> only declares <c>IsLevelFinest</c>); <c>isLevelFinest()</c> → <see cref="CLogMgt.IsLevelFinest"/>.</item>
/// <item><c>Env.ZERO</c> is not declared by the ported <see cref="Env"/>; the Java expression only reaches it when the
/// value is <see langword="null"/>, and that branch is guarded by the <c>instanceof BigDecimal</c> test, so
/// <see cref="decimal.Zero"/> stands in for it.</item>
/// <item><c>s.replaceAll("[\t\n\f\r]+", " ")</c> → <see cref="Regex.Replace(string,string,string)"/> with the same
/// pattern, so the cell text cannot break the clipboard's tab/newline structure.</item>
/// <item>Java's <c>log</c> field is an instance field; it stays one here. The <c>catch(Exception) {}</c> around the number
/// and date formatting is kept verbatim: Java swallowed those exceptions and left the value unset.</item>
/// </list>
/// </remarks>
public class VTableExcelAdapter
{
    /// <summary>Action command "copy" (Java <c>CMD_Copy</c>).</summary>
    public const string CMD_Copy = "VTable.copyPaste";

    /// <summary>Action command "copy with headers" (Java <c>CMD_CopyWithHeaders</c>).</summary>
    public const string CMD_CopyWithHeaders = "VTable.copyPasteH";

    /// <summary>The copy keystroke, <c>Ctrl+C</c> (Java <c>KS_copy</c>, a <c>KeyStroke</c>; only the key is stored).</summary>
    private static readonly Keys KS_copy = Keys.C;

    /// <summary>
    /// The copy-with-headers keystroke, <c>Ctrl+Shift+C</c> (Java <c>KS_copyWithHeader</c>; only the key is stored, the
    /// modifiers are tested in <see cref="OnKeyDown"/>).
    /// </summary>
    private static readonly Keys KS_copyWithHeader = Keys.C;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private readonly CLogger log = CLogger.GetCLogger(typeof(VTableExcelAdapter));

    /// <summary>Source table (Java <c>table</c>).</summary>
    private readonly VTable table;

    /// <summary>System locale (Java <c>sysLocale</c>, a <c>Locale</c> → <see cref="CultureInfo"/>).</summary>
    private static readonly CultureInfo sysLocale = CultureInfo.CurrentCulture;

    /// <summary>System number formatter (Java <c>sysNumberFormat</c>, a <c>NumberFormat</c> → <see cref="DecimalFormat"/>).</summary>
    private static readonly DecimalFormat sysNumberFormat = new() { Culture = CultureInfo.CurrentCulture };

    /// <summary>
    /// The date pattern that stands in for Java's <c>DateFormat.getDateInstance(DateFormat.MEDIUM, sysLocale)</c>; see the
    /// class remarks.
    /// </summary>
    private const string SysDatePattern = "d";

    /// <summary>
    /// Constructs the adapter, which enables copy-paste on a table and acts as its clipboard listener (Java
    /// <c>VTableExcelAdapter(VTable table)</c>).
    /// </summary>
    /// <param name="table">the table to enable copying on.</param>
    public VTableExcelAdapter(VTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        this.table = table;
        //	Java: table.registerKeyboardAction(this, CMD_Copy, KS_copy, JComponent.WHEN_FOCUSED) and the same for
        //	CMD_CopyWithHeaders; a WinForms control dispatches keys through events instead of an action map.
        table.KeyDown += OnKeyDown;
        //	Java: system = Toolkit.getDefaultToolkit().getSystemClipboard() — Clipboard is static in WinForms.
    }

    /// <summary>
    /// Copies the selected rows, optionally preceded by the header line (Java <c>actionPerformed</c>). Only a
    /// <see cref="GridTable"/>-backed grid is supported, exactly as in Java.
    /// </summary>
    /// <param name="actionCommand">the action command: <see cref="CMD_Copy"/> or <see cref="CMD_CopyWithHeaders"/>.</param>
    public void ActionPerformed(string actionCommand)
    {
        var tab = table.GetMTable();
        var model = tab?.GetTableModel();

        //	Only GridTable model is supported.
        if (tab is null || model is null)
        {
            if (CLogMgt.GetLevel() <= LogLevel.Fine)
            {
                log.Fine("Not supported - " + model);
            }

            return;
        }

        var isCopy = actionCommand == CMD_Copy;
        var isCopyWithHeaders = actionCommand == CMD_CopyWithHeaders;
        if (!isCopy && !isCopyWithHeaders)
        {
            return;
        }

        try
        {
            var selectedRows = GetSelectedRows();
            if (selectedRows.Length == 0)
            {
                return;
            }

            var colscount = table.Columns.Count;
            var sb = new StringBuilder();

            //	Header
            if (isCopyWithHeaders)
            {
                for (var col = 0; col < colscount; col++)
                {
                    var value = "";
                    try
                    {
                        var field = GetColumnField(model, col)!;
                        if (!field.IsDisplayed(false))
                        {
                            continue;
                        }

                        value = field.GetHeader();
                    }
                    catch (Exception ex)
                    {
                        log.Log(LogLevel.Warning, "Copy-headers", ex);
                    }

                    value = FixString(value);
                    sb.Append(value).Append('\t');
                }

                sb.Append(Env.NL);
            }

            //	Selected rows
            foreach (var row in selectedRows)
            {
                for (var col = 0; col < colscount; col++)
                {
                    Lookup? lookup = null;
                    string? value = null;
                    object? key = null;
                    GridField? field = null;
                    try
                    {
                        key = GetValueAt(tab, row, col);
                        field = GetColumnField(model, col)!;
                        if (!field.IsDisplayed(false))
                        {
                            continue;
                        }

                        if (field.IsEncryptedColumn() || field.IsEncryptedField())
                        {
                            value = "*";
                        }
                        else if (key is bool boolean)
                        {
                            value = Msg.GetMsg(Env.GetCtx(), boolean ? "Yes" : "No");
                        }
                        else if (key is decimal number)
                        {
                            try
                            {
                                value = sysNumberFormat.Format(number);
                            }
                            catch (Exception)
                            {
                                //	Java swallowed the formatting failure and left the value unset.
                            }
                        }
                        else if (key is DateTime date)
                        {
                            try
                            {
                                value = date.ToString(SysDatePattern, sysLocale);
                            }
                            catch (Exception)
                            {
                                //	Java swallowed the formatting failure and left the value unset.
                            }
                        }
                        else
                        {
                            lookup = field.GetLookup();
                            value = lookup is not null && key is not null ? lookup.GetDisplay(key) : null;
                            if (value is null && key is not null)
                            {
                                value = key.ToString();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        log.Log(LogLevel.Warning, "Copy-rows", ex);
                    }

                    value = FixString(value);
                    sb.Append(value).Append('\t');
                    if (CLogMgt.IsLevelFinest())
                    {
                        log.Finest("col=" + col + ", row=" + row + ": key=" + key + " => value=" + value + ", " + field +
                            ", " + lookup);
                    }
                }

                sb.Append(Env.NL);
            }

            Clipboard.SetText(sb.ToString());
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Warning, "Copy", ex);
        }
    }

    /// <summary>
    /// Routes the two Java keystrokes to <see cref="ActionPerformed"/> (the substitute for
    /// <c>registerKeyboardAction</c>).
    /// </summary>
    /// <param name="sender">the grid.</param>
    /// <param name="e">the key event.</param>
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        _ = sender;
        if (!e.Control)
        {
            return;
        }

        string actionCommand;
        if (e.Shift && e.KeyCode == KS_copyWithHeader)
        {
            actionCommand = CMD_CopyWithHeaders;
        }
        else if (!e.Shift && e.KeyCode == KS_copy)
        {
            actionCommand = CMD_Copy;
        }
        else
        {
            return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
        ActionPerformed(actionCommand);
    }

    /// <summary>
    /// The selected row indexes in ascending order (Java <c>table.getSelectedRows()</c>).
    /// </summary>
    /// <returns>the row indexes; empty when nothing is selected.</returns>
    private int[] GetSelectedRows()
        => table.SelectedRows.Cast<DataGridViewRow>().Select(row => row.Index).OrderBy(index => index).ToArray();

    /// <summary>
    /// The value of a cell (Java <c>table.getValueAt(row, col)</c>): read from the model through the column's field name.
    /// </summary>
    /// <param name="tab">the tab.</param>
    /// <param name="row">the row index.</param>
    /// <param name="col">the view column index.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    private object? GetValueAt(GridTab tab, int row, int col)
    {
        var columnName = table.Columns[col].Name;
        return string.IsNullOrEmpty(columnName) ? null : tab.GetValue(row, columnName);
    }

    /// <summary>
    /// The field of a view column (Java <c>fields[col]</c>), resolved through the column's field name.
    /// </summary>
    /// <param name="model">the table model.</param>
    /// <param name="col">the view column index.</param>
    /// <returns>the field, or <see langword="null"/>.</returns>
    private GridField? GetColumnField(GridTable model, int col)
    {
        var columnName = table.Columns[col].Name;
        return string.IsNullOrEmpty(columnName) ? null : model.GetField(columnName);
    }

    /// <summary>
    /// Makes a cell string safe for the tab/newline separated clipboard text (Java <c>fixString</c>).
    /// </summary>
    /// <param name="s">the string, or <see langword="null"/>.</param>
    /// <returns>the fixed string.</returns>
    private static string FixString(string? s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return "";
        }

        return Regex.Replace(s, "[\t\n\f\r]+", " ");
    }
}
