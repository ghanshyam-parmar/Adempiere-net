using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Lookup-field auto completion: while the user types into a search field the popup lists the records of the lookup's
/// table whose identifier/selection text columns match, and accepting a row writes the key back into the editor. Port of
/// <c>org.compiere.grid.ed.VLookupAutoCompleter</c>.
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="FieldAutoCompleter"/> (the abstract auto-completion state machine); the port
/// extends the same class and keeps every field, the constructor and the four overridden members
/// (<see cref="FetchUserObject"/>, <see cref="GetSelectSQL"/>, <see cref="IsEnabled"/> and <see cref="SetUserObject"/>).
/// The SQL it builds is unchanged: the lookup's own query is wrapped, the text columns of the table become the search
/// columns and a virtual column contributes its SQL expression.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextComponent</c> → the ported <see cref="CTextField"/> (the concrete field type the ported
/// <see cref="FieldAutoCompleter"/> constructor fixes), so the base call <c>super(comp)</c> maps directly.</item>
/// <item><c>ResultSet</c>/<c>rs.getString(n)</c>/<c>rs.getInt(n)</c> → <see cref="DbDataReader"/> with the JDBC-semantics
/// accessors of <see cref="JdbcRead"/> (0-based ordinals, so Java's 1-based <c>getInt(1)</c> is ordinal 0); Java's
/// <c>SQLException</c> has no ADO.NET counterpart and is the base method's unchecked <see cref="Exception"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>String.replace</c> → <see cref="string.Replace(string,string,StringComparison)"/>;
/// <c>indexOf</c>/<c>lastIndexOf</c> → <see cref="string.IndexOf(string,int,StringComparison)"/>/
/// <see cref="string.LastIndexOf(string,StringComparison)"/> with <see cref="StringComparison.Ordinal"/> (the ordinal
/// semantics of the Java methods); <c>String.startsWith</c>/<c>endsWith</c>/<c>equals</c> →
/// <see cref="string.StartsWith(char)"/>/<see cref="string.EndsWith(char)"/>/
/// <see cref="string.Equals(string?,string?,StringComparison)"/>.</item>
/// <item><c>MTable.get(ctx, name)</c> → <see cref="MTable.Get(IDictionary{string,object?},string?)"/>, which is
/// <i>nullable</i> in the port: Java dereferences the result unconditionally, the port logs the missing table and leaves the
/// search-column arrays empty (the code path then behaves exactly like a table without identifier/selection text columns —
/// "No search columns found" and <c>AND 1=2</c>).</item>
/// <item><b>Missing members of ported types, implemented locally and reported:</b> <c>MColumn.isIdentifier()</c> and
/// <c>MColumn.isSelectionColumn()</c> → <see cref="IsIdentifier"/>/<see cref="IsSelectionColumn"/> reading the
/// <c>IsIdentifier</c>/<c>IsSelectionColumn</c> columns through <see cref="PO.Get_ValueAsString(string)"/> (the same idiom
/// <c>ExportFormatGenerator</c> uses); <c>POWrapper.create(table, I_AD_Table.class).getACTriggerLength()</c> →
/// <see cref="GetACTriggerLength"/>, which reads <c>AD_Table.ACTriggerLength</c> with
/// <see cref="PO.Get_ValueAsInt(int)"/> (no persistent-object wrapper is needed for a value read); the wrapper class
/// <c>POWrapper</c> itself is not ported and is not needed by this one value read.</item>
/// <item><c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c> is <b>not</b> declared by the ported <see cref="Env"/>:
/// <see cref="ParseContext"/> is a verbatim local copy of the behaviour of the same substitute already used by
/// <c>Browser</c>/<c>GenericZoomProvider</c>/<c>MRelationType</c> (delete it once <see cref="Env"/> gains
/// <c>ParseContext</c>). <c>CLogMgt.isLevelFinest()</c> → <see cref="CLogMgt.IsLevelFinest()"/>.</item>
/// <item><c>java.beans.VetoableChangeListener</c> anonymous class → the nested
/// <see cref="HidePopupVetoableChangeListener"/> implementing <see cref="IVetoableChangeListener"/>; it calls the private
/// bridge <see cref="OnEditorVetoableChange"/>, which calls the base class's <c>HidePopup</c> (the anonymous Java class
/// called <c>hidePopup</c> directly).</item>
/// <item><c>isEnabled()</c>/<c>setUserObject(Object)</c> → <see cref="IsEnabled"/> (virtual in the ported base, so a real
/// override) and <see cref="SetUserObject"/> (declared <c>new</c>: the ported base member is not virtual, so Java's
/// override cannot be expressed as an override — see that member's remarks for the resulting dispatch gap).</item>
/// <item><c>MLookup.getTableName()</c>/<c>getColumnName()</c>/<c>getLookupInfo()</c> → the ported
/// <see cref="MLookup"/> members; the <see cref="MLookupInfo"/> data are public fields in the port
/// (<c>Query</c>, <c>IsValidated</c>, <c>ctx</c>, <c>WindowNo</c>, <c>ValidationCode</c>, <c>parsedValidationCode</c>,
/// <c>KeyColumn</c>), matching Java's field access.</item>
/// <item><c>editor.setValue(null)</c>/<c>editor.actionCombo(value)</c> → <see cref="VLookup.SetValue"/> and
/// <see cref="VLookup.ActionCombo(object?)"/>: Java's <c>protected</c> method is widened to <c>protected internal</c> in the
/// port because a same-namespace class is not a subclass here (the same widening <c>CDialog</c> documents).</item>
/// </list>
/// </remarks>
public class VLookupAutoCompleter : FieldAutoCompleter
{
    /// <summary>
    /// The SQL function that strips accents before matching (Java <c>FUNC_unaccent_string</c>); it is part of the generated
    /// statement, not a call made from C#.
    /// </summary>
    public static readonly string FUNC_unaccent_string = "unaccent_string";

    /// <summary>The lookup editor the accepted row is written back into (Java <c>editor</c>).</summary>
    private readonly VLookup editor;

    /// <summary>The lookup whose table and query drive the completion (Java <c>lookup</c>).</summary>
    private readonly MLookup lookup;

    /// <summary>The column names searched with <c>UPPER(unaccent_string(column, 1))</c> (Java <c>searchColumns</c>).</summary>
    private readonly string[] searchColumns;

    /// <summary>The select-list fragments of those columns — the SQL expression for a virtual column (Java
    /// <c>searchColumnsSQL</c>).</summary>
    private readonly string[] searchColumnsSQL;

    /// <summary>
    /// Creates the completer for a lookup search field (Java
    /// <c>VLookupAutoCompleter(JTextComponent, VLookup, MLookup)</c>): reads the table's text identifier/selection columns,
    /// applies the table's <c>ACTriggerLength</c> as the popup minimum and hides the popup whenever the editor value
    /// changes.
    /// </summary>
    /// <param name="comp">the text field the completion is installed on.</param>
    /// <param name="editor">the editor the accepted row is written back into.</param>
    /// <param name="lookup">the lookup providing the table and the base query.</param>
    public VLookupAutoCompleter(CTextField comp, VLookup editor, MLookup lookup)
        : base(comp)
    {
        this.editor = editor;
        this.lookup = lookup;
        //
        var table = MTable.Get(Env.GetCtx(), lookup.GetTableName());
        var searchList = new List<string>();
        var searchSqlList = new List<string>();
        if (table is null)
        {
            //	Java dereferences the table here; the ported MTable.Get is nullable (see the type remarks).
            log.Warning("MTable not found - " + lookup.GetTableName() + ", no search columns");
        }
        else
        {
            foreach (var column in table.GetColumns(false))
            {
                if (!DisplayType.IsText(column.GetAD_Reference_ID())
                    || (!IsIdentifier(column) && !IsSelectionColumn(column)))
                {
                    continue;
                }

                searchList.Add(column.GetColumnName() ?? string.Empty);
                searchSqlList.Add(column.IsVirtualColumn()
                    ? column.GetColumnSQL() ?? string.Empty
                    : column.GetColumnName() ?? string.Empty);
            }
        }

        searchColumns = searchList.ToArray();
        searchColumnsSQL = searchSqlList.ToArray();
        //
        //	Java: POWrapper.create(table, I_AD_Table.class).getACTriggerLength().
        var popupMinimumChars = GetACTriggerLength(table);
        if (popupMinimumChars > 0)
        {
            SetPopupMinimumChars(popupMinimumChars);
        }

        //
        //	When editor value is changed (i.e. on focus lost) hide the popup.
        editor.AddVetoableChangeListener(new HidePopupVetoableChangeListener(this));
    }

    /// <summary>
    /// Reads one matching row as the pair the editor consumes (Java <c>fetchUserObject(ResultSet)</c>): a
    /// <see cref="KeyNamePair"/> for a column ending in <c>_ID</c>, otherwise a <see cref="ValueNamePair"/>, both with the
    /// display name in column 3.
    /// </summary>
    /// <param name="rs">the reader, positioned on the row.</param>
    /// <returns>the key/name or value/name pair.</returns>
    /// <exception cref="Exception">when the row cannot be read (Java's <c>SQLException</c>).</exception>
    protected override object? FetchUserObject(DbDataReader rs)
    {
        var isNumber = (lookup.GetColumnName() ?? string.Empty).EndsWith("_ID", StringComparison.Ordinal);

        //	Java: rs.getString(3) — the display column; JdbcRead uses 0-based ordinals.
        var name = JdbcRead.GetString(rs, 2);
        if (isNumber)
        {
            //	Java: int key = rs.getInt(1).
            return new KeyNamePair(JdbcRead.GetInt(rs, 0), name);
        }

        //	Java: String value = rs.getString(2).
        return new ValueNamePair(JdbcRead.GetString(rs, 1), name);
    }

    /// <summary>
    /// Builds the filtered query for the typed text (Java
    /// <c>getSelectSQL(String, int, List&lt;Object&gt;)</c>): wraps the lookup's own query in a sub-select that appends the
    /// search columns as <c>ZZ_DisplayName</c>, applies the dynamic validation of the lookup and adds the
    /// <c>UPPER(unaccent_string(...))</c> filter over the identifier/selection columns plus the generated display name.
    /// </summary>
    /// <param name="search">the typed text.</param>
    /// <param name="caretPosition">the caret position, used to insert a wildcard in the middle of the text.</param>
    /// <param name="parameters">the positional parameters the statement is bound with (Java's <c>params</c>).</param>
    /// <returns>the SQL.</returns>
    protected override string GetSelectSQL(string? search, int caretPosition, IList<object?> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var searchInput = search ?? string.Empty;
        //	Java inserts '%' at the caret position when the caret is inside the text.
        string searchValue;
        if (caretPosition > 0 && caretPosition < searchInput.Length)
        {
            searchValue = new StringBuilder(searchInput).Insert(caretPosition, "%").ToString();
        }
        else
        {
            searchValue = searchInput;
        }

        var searchSql = searchValue;
        if (!searchSql.StartsWith('%'))
        {
            searchSql = "%" + searchSql;
        }

        if (!searchSql.EndsWith('%'))
        {
            searchSql += "%";
        }

        var sqlSelect = new StringBuilder();
        var sqlWhere = new StringBuilder();
        _ = sqlWhere.Append(lookup.GetTableName()).Append(".IsActive=?");
        parameters.Add(true);
        if (searchColumns.Length > 0)
        {
            _ = sqlWhere.Append(" AND (");
            for (var index = 0; index < searchColumns.Length; index++)
            {
                _ = sqlSelect.Append(',');
                if (index > 0)
                {
                    _ = sqlWhere.Append(" OR ");
                }

                _ = sqlWhere.Append("UPPER(").Append(FUNC_unaccent_string).Append('(');
                if (string.Equals(searchColumns[index], searchColumnsSQL[index], StringComparison.Ordinal))
                {
                    _ = sqlSelect.Append(lookup.GetTableName()).Append('.').Append(searchColumnsSQL[index])
                        .Append(" AS ").Append(searchColumns[index]);
                    _ = sqlWhere.Append(lookup.GetTableName()).Append('.').Append(searchColumns[index]);
                }
                else
                {
                    _ = sqlSelect.Append(searchColumnsSQL[index]).Append(" AS ").Append(searchColumns[index]);
                    _ = sqlWhere.Append(lookup.GetTableName()).Append('.').Append(searchColumns[index]);
                }

                _ = sqlWhere.Append(", 1)) LIKE UPPER(").Append(FUNC_unaccent_string).Append("(?, 1)) ");
                parameters.Add(searchSql);
            }

            //	Full generated identifier search.
            _ = sqlWhere.Append(" OR UPPER(").Append(FUNC_unaccent_string).Append("(ZZ_DisplayName, 1)) LIKE UPPER(")
                .Append(FUNC_unaccent_string).Append("(?, 1))");
            parameters.Add(searchSql);
            //
            _ = sqlWhere.Append(") ");
        }
        else
        {
            log.Warning("No search columns found");
            _ = sqlWhere.Append(" AND 1=2 ");
        }

        var info = lookup.GetLookupInfo();
        var sql = info.Query;

        //
        //	Dynamic validation:
        if (!info.IsValidated)
        {
            var validation = ParseContext(info.ctx, info.WindowNo, info.ValidationCode, false);
            info.parsedValidationCode = validation;
            if (validation.Length == 0 && info.ValidationCode.Length > 0)
            {
                log.Fine(info.KeyColumn + ": Loader NOT Validated: " + info.ValidationCode);
            }
            else
            {
                log.Fine(info.KeyColumn + ": Loader Validated: " + validation);
                var posFrom = sql.LastIndexOf(" FROM ", StringComparison.Ordinal);
                var hasWhere = sql.IndexOf(" WHERE ", posFrom, StringComparison.Ordinal) != -1;
                //
                var posOrder = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
                if (posOrder != -1)
                {
                    sql = sql[..posOrder]
                          + (hasWhere ? " AND " : " WHERE ") + validation
                          + sql[posOrder..];
                }
                else
                {
                    sql += (hasWhere ? " AND " : " WHERE ") + validation;
                }

                if (CLogMgt.IsLevelFinest())
                {
                    log.Fine(info.KeyColumn + ": Validation=" + validation);
                }
            }
        }

        //
        //	Autocomplete filter:
        var sqlBuf = new StringBuilder();
        _ = sqlBuf.Append(sql.Replace(
            "," + lookup.GetTableName() + ".IsActive FROM " + lookup.GetTableName() + " WHERE ",
            " AS ZZ_DisplayName" + "," + lookup.GetTableName()
            + ".IsActive " + sqlSelect + " FROM " + lookup.GetTableName() + " WHERE ",
            StringComparison.Ordinal));
        var posOrderBy = sqlBuf.ToString().LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (posOrderBy > 0)
        {
            _ = sqlBuf.Insert(posOrderBy, ") " + lookup.GetTableName() + " WHERE " + sqlWhere);
        }
        else
        {
            _ = sqlBuf.Append(") " + lookup.GetTableName() + " WHERE " + sqlWhere);
        }

        _ = sqlBuf.Insert(0, "SELECT * FROM (");
        return sqlBuf.ToString();
    }

    /// <summary>
    /// Whether the completer is active: only while the field has the focus (Java <c>isEnabled</c>).
    /// </summary>
    /// <returns>the flag.</returns>
    public override bool IsEnabled() => textBox.Focused;

    /// <summary>
    /// Applies the accepted row (Java <c>setUserObject(Object)</c>): a <see cref="ValueNamePair"/> contributes its value, a
    /// <see cref="KeyNamePair"/> its key, and the editor is told the new value through <see cref="VLookup.ActionCombo(object?)"/>;
    /// a <see langword="null"/> value restores the text and the caret.
    /// </summary>
    /// <param name="userObject">the accepted row, or <see langword="null"/>.</param>
    /// <remarks>
    /// <para><b>Dispatch gap:</b> the ported <see cref="FieldAutoCompleter.SetUserObject"/> is <b>not virtual</b>, so Java's
    /// override cannot be expressed as an override here and this member is declared <c>new</c>. Calls made from the base
    /// class itself (<c>UpdateListData</c>, <c>AcceptedListItem</c>, <c>MouseClicked</c>) therefore dispatch to the base
    /// implementation and only callers that hold a <see cref="VLookupAutoCompleter"/> reference get this behaviour — the
    /// recorded difference from Java. The base class is owned by its own port file and is not modified here; when its
    /// <c>SetUserObject</c> becomes virtual this member can become an <c>override</c> with no other change.</para>
    /// </remarks>
    public new void SetUserObject(object? userObject)
    {
        var textOld = textBox.Text;
        var caretPosition = textBox.SelectionStart;
        //
        base.SetUserObject(userObject);
        //	Object valueOld = editor.getValue();
        object? value;
        if (userObject is null)
        {
            editor.SetValue(null);
            value = null;
        }
        else if (userObject is ValueNamePair valueNamePair)
        {
            value = valueNamePair.Value;
        }
        else if (userObject is KeyNamePair keyNamePair)
        {
            value = keyNamePair.Key;
        }
        else
        {
            log.Warning("Not supported - " + userObject + ", class=" + userObject.GetType());
            return;
        }

        editor.ActionCombo(value);
        if (value is null)
        {
            textBox.Text = textOld;
            textBox.SelectionStart = caretPosition;
        }
    }

    /// <summary>
    /// Hides the popup when the editor's value changed (called by <see cref="HidePopupVetoableChangeListener"/>); the bridge
    /// the nested listener needs to reach the base class's <c>HidePopup</c>.
    /// </summary>
    private void OnEditorVetoableChange() => HidePopup();

    /// <summary>
    /// Whether a column is marked <c>IsIdentifier</c> (local substitute for the missing <c>MColumn.isIdentifier()</c>).
    /// </summary>
    /// <param name="column">the column.</param>
    /// <returns>the flag.</returns>
    private static bool IsIdentifier(MColumn column)
        => column.Get_ValueAsString(X_AD_Column.COLUMNNAME_IsIdentifier) == "Y";

    /// <summary>
    /// Whether a column is marked <c>IsSelectionColumn</c> (local substitute for the missing
    /// <c>MColumn.isSelectionColumn()</c>).
    /// </summary>
    /// <param name="column">the column.</param>
    /// <returns>the flag.</returns>
    private static bool IsSelectionColumn(MColumn column)
        => column.Get_ValueAsString(X_AD_Column.COLUMNNAME_IsSelectionColumn) == "Y";

    /// <summary>
    /// Reads the table's auto-complete trigger length (local substitute for the unported
    /// <c>POWrapper.create(table, I_AD_Table.class).getACTriggerLength()</c>): the <c>AD_Table.ACTriggerLength</c> value, or
    /// 0 when the table is <see langword="null"/> or the value is absent.
    /// </summary>
    /// <param name="table">the table, or <see langword="null"/>.</param>
    /// <returns>the number of characters, or 0.</returns>
    private static int GetACTriggerLength(MTable? table)
        => table is null ? 0 : table.Get_ValueAsInt(table.GetColumnIndex(X_AD_Table.COLUMNNAME_ACTriggerLength));

    /// <summary>
    /// Local substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow, ignoreUnparsable)</c>: a
    /// verbatim copy of the behaviour of the same substitute already used by
    /// <c>Browser</c>/<c>GenericZoomProvider</c>/<c>MRelationType</c>. Delete it once <see cref="Env"/> gains
    /// <c>ParseContext</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="value">value.</param>
    /// <param name="onlyWindow">only window context.</param>
    /// <returns>the parsed value.</returns>
    private static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value,
        bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //	jobriant: an odd number of '@' may be an email address.
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            _ = outStr.Append(inStr[..i]); //	up to @
            inStr = inStr[(i + 1)..]; //	from first @

            var j = inStr.IndexOf('@'); //	next @
            if (j < 0)
            {
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); //	get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); //	get global context
            }

            if (ctxInfo.Length == 0)
            {
                //	Java's ignoreUnparsable is false for this call: an unknown token makes the parse fail.
                return "";
            }

            _ = outStr.Append(ctxInfo); //	replace context with context

            inStr = inStr[(j + 1)..]; //	from second @
            i = inStr.IndexOf('@');
        }

        _ = outStr.Append(inStr); //	add the rest of the string

        return outStr.ToString();
    }

    /// <summary>
    /// Hides the popup when the editor's value changes. Port of the anonymous <c>VetoableChangeListener</c> of the Java
    /// constructor.
    /// </summary>
    private sealed class HidePopupVetoableChangeListener : IVetoableChangeListener
    {
        /// <summary>The completer whose popup is hidden (Java's enclosing instance).</summary>
        private readonly VLookupAutoCompleter m_completer;

        /// <summary>Creates the listener for a completer.</summary>
        /// <param name="completer">the completer.</param>
        public HidePopupVetoableChangeListener(VLookupAutoCompleter completer) => m_completer = completer;

        /// <summary>Hides the popup; the veto itself is not used (Java <c>vetoableChange</c>).</summary>
        /// <param name="evt">the property change.</param>
        public void VetoableChange(PropertyChangeEvent evt)
        {
            _ = evt;
            m_completer.OnEditorVetoableChange();
        }
    }
}
