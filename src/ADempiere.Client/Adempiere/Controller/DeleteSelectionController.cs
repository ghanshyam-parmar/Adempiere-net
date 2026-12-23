using System.Text;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Adempiere.Controller;

/// <summary>
/// Controller of the "delete selection" dialog: it prepares the rows shown for deletion (either the whole tab or a default
/// selection) and maps the user's check-box selection back to tab rows. Port of
/// <c>org.adempiere.controller.DeleteSelectionController</c>.
/// </summary>
/// <remarks>
/// <para>The MVC split is kept exactly as in Java: this class does the data work and <see cref="ShowDialog"/> is the abstract
/// hook the view implements.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.Vector&lt;String&gt;</c> → <see cref="IList{T}"/> of <see cref="string"/> (the returned list is a
/// <see cref="List{T}"/>).</item>
/// <item><c>java.util.List&lt;Integer&gt;</c> → <see cref="IList{T}"/> of <see cref="int"/>.</item>
/// <item><c>java.util.HashMap&lt;Integer, Integer&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/>.</item>
/// <item><c>java.lang.StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>java.util.Arrays.sort(int[])</c> → <see cref="Array.Sort{T}(T[])"/>.</item>
/// <item><c>Iterator&lt;String&gt;</c> loop over the parent column names → <c>foreach</c>; the Java loop appends
/// <c>" | "</c> after every value including the last, which is preserved.</item>
/// <item><c>Number.intValue()</c> from <c>indexSelection.get(...)</c> → the dictionary indexer. Java throws a
/// <c>NullPointerException</c> when the key is absent; the port keeps the same failure by indexing the nullable map with
/// the null-forgiving operator (a <see cref="NullReferenceException"/>), and the remarks record it instead of silently
/// mapping the missing key to <c>0</c>.</item>
/// <item><c>getField(columnName)</c> can return <see langword="null"/>; Java would fail on the following
/// <c>field.isLookup()</c>. The port treats a missing field as "not a lookup" and appends the raw value, which is the same
/// display output as the non-lookup branch.</item>
/// <item><c>keyColumnName</c>/<c>sql</c> are otherwise-uninitialised Java fields; the port initialises them to
/// <see cref="string.Empty"/> so the nullable analysis stays clean, because the only read of <c>sql</c> happens when the key
/// column name is non-empty (the branch that assigns it).</item>
/// <item><c>CLogMgt.isLevelFine()</c> → <see cref="CLogMgt.IsEnabled"/> with <see cref="LogLevel.Fine"/>, which has the
/// same <c>level &lt;= FINE</c> semantics.</item>
/// <item><c>DB.getSQLValueStringEx(null, sql, id)</c> → <see cref="DB.GetSQLValueStringEx"/> with the positional parameter
/// array the ported <c>DB</c> takes.</item>
/// </list>
/// </remarks>
public abstract class DeleteSelectionController
{
    /// <summary>Default selection to show (Java <c>defaultSelection</c>).</summary>
    private readonly IList<int>? defaultSelection;

    /// <summary>Maps the user selection index to the tab row (Java <c>indexSelection</c>).</summary>
    private Dictionary<int, int>? indexSelection;

    /// <summary>The current tab (Java <c>currentTab</c>).</summary>
    private readonly GridTab currentTab;

    /// <summary>Whether OK was pressed (Java <c>isOkPressed</c>).</summary>
    private bool isOkPressed;

    /// <summary>The selected row indexes (Java <c>selection</c>).</summary>
    private int[]? selection;

    /// <summary>The key column name of the tab (Java <c>keyColumnName</c>).</summary>
    private readonly string keyColumnName;

    /// <summary>The embedded table-direct lookup SQL of the key column (Java <c>sql</c>).</summary>
    private string sql = string.Empty;

    /// <summary>
    /// Standard constructor with a default selection (Java
    /// <c>DeleteSelectionController(GridTab, List&lt;Integer&gt;)</c>).
    /// </summary>
    /// <param name="tab">the current tab.</param>
    /// <param name="defaultSelection">the rows to preselect, or <see langword="null"/> for the whole tab.</param>
    public DeleteSelectionController(GridTab tab, IList<int>? defaultSelection)
    {
        currentTab = tab;
        this.defaultSelection = defaultSelection;
        keyColumnName = currentTab.GetKeyColumnName();
        //	Reload
        if (keyColumnName.Trim().Length > 0)
        {
            sql = MLookupFactory.GetLookup_TableDirEmbed(Env.GetLanguage(Env.GetCtx()), keyColumnName, "[?", "?]")
                .Replace("[?.?]", "?", StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Standard constructor without a default selection (Java <c>DeleteSelectionController(GridTab)</c>).
    /// </summary>
    /// <param name="tab">the current tab.</param>
    public DeleteSelectionController(GridTab tab)
        : this(tab, null)
    {
    }

    /// <summary>The current tab (Java <c>getTab</c>).</summary>
    /// <returns>the tab.</returns>
    public GridTab GetTab() => currentTab;

    /// <summary>The default selection (Java <c>getDefaultSelection</c>).</summary>
    /// <returns>the preselected rows, or <see langword="null"/> when the whole tab is shown.</returns>
    public IList<int>? GetDefaultSelection() => defaultSelection;

    /// <summary>The selected row indexes (Java <c>getSelection</c>).</summary>
    /// <returns>the selected rows, or <see langword="null"/> before <see cref="GetData"/> ran.</returns>
    public int[]? GetSelection() => selection;

    /// <summary>Sets the selection chosen by the user (Java <c>setSelection</c>).</summary>
    /// <param name="userSelection">the indexes the user checked.</param>
    public void SetSelection(int[] userSelection)
    {
        if (defaultSelection is null)
        {
            selection = userSelection;
        }
        else
        {
            selection = new int[userSelection.Length];
            for (var i = 0; i < userSelection.Length; i++)
            {
                //	Java: indexSelection.get(userSelection[i]).intValue() — NPE when the key is missing.
                selection[i] = indexSelection![userSelection[i]];
            }
        }

        Array.Sort(selection!);
    }

    /// <summary>Whether the user pressed OK (Java <c>isOkPressed</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsOkPressed() => isOkPressed;

    /// <summary>Records whether the user pressed OK (Java <c>setIsOkPressed</c>).</summary>
    /// <param name="isOkPressed">the flag.</param>
    public void SetIsOkPressed(bool isOkPressed) => this.isOkPressed = isOkPressed;

    /// <summary>Whether a default selection is shown (Java <c>isDefaultSelected</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsDefaultSelected() => defaultSelection is not null;

    /// <summary>The display rows of the dialog (Java <c>getData</c>).</summary>
    /// <returns>one display string per row.</returns>
    public IList<string> GetData()
    {
        var data = new List<string>();
        //	For standard delete selection
        if (defaultSelection is null)
        {
            var noOfRows = currentTab.GetRowCount();
            selection = new int[noOfRows];
            for (var i = 0; i < noOfRows; i++)
            {
                data.Add(GetValue(i));
                //	Load default selection
                selection[i] = i;
            }
        }
        else
        {
            indexSelection = new Dictionary<int, int>();
            selection = new int[defaultSelection.Count];
            for (var i = 0; i < defaultSelection.Count; i++)
            {
                //	Save selection
                var currentIndex = defaultSelection[i];
                indexSelection[i] = currentIndex;
                data.Add(GetValue(currentIndex));
                //	Load default selection
                selection[i] = i;
            }
        }

        //	Return
        return data;
    }

    /// <summary>The display value of one tab row (Java <c>getValue</c>).</summary>
    /// <param name="index">the tab row index.</param>
    /// <returns>the display text.</returns>
    private string GetValue(int index)
    {
        var displayValue = new StringBuilder();
        if (keyColumnName.Trim().Length == 0)
        {
            var parentColumnNames = currentTab.GetParentColumnNames();
            foreach (var columnName in parentColumnNames)
            {
                var field = currentTab.GetField(columnName);
                if (field is not null && field.IsLookup())
                {
                    var lookup = field.GetLookup();
                    if (lookup is not null)
                    {
                        displayValue.Append(lookup.GetDisplay(currentTab.GetValue(index, columnName))).Append(" | ");
                    }
                    else
                    {
                        displayValue.Append(currentTab.GetValue(index, columnName)).Append(" | ");
                    }
                }
                else
                {
                    displayValue.Append(currentTab.GetValue(index, columnName)).Append(" | ");
                }
            }
        }
        else
        {
            var id = currentTab.GetKeyID(index);
            var value = DB.GetSQLValueStringEx(null, sql, id);
            if (value is not null)
            {
                value = value.Replace(" - ", " | ", StringComparison.Ordinal);
            }

            displayValue.Append(value);
            //	Append ID
            if (displayValue.Length == 0 || CLogMgt.IsEnabled(LogLevel.Fine))
            {
                if (displayValue.Length > 0)
                {
                    displayValue.Append(" | ");
                }

                displayValue.Append('<').Append(id).Append('>');
            }
        }

        //	Return
        return displayValue.ToString();
    }

    /// <summary>Shows the dialog view (Java <c>showDialog</c>).</summary>
    public abstract void ShowDialog();
}
