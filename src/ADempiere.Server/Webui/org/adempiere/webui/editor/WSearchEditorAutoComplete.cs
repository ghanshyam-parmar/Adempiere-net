using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WSearchEditorAutoComplete</c> (Java 361 lines): the autocomplete helper of the
/// search editor. Its constructor collects the identifier/selection text columns of the lookup table (column name and
/// SQL, distinguishing virtual columns) and sets the popup minimum characters from <c>AD_Table.ACTriggerLength</c>;
/// <see cref="updateListData"/> queries the lookup with the autocomplete filter, applies the dynamic validation, fetches
/// the user objects (KeyNamePair/ValueNamePair), truncates at <c>m_maxItems</c> with the "..." item, marks red when empty,
/// auto-selects an exact match, and <see cref="setUserObject"/> forwards the pair value/key to the editor.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>List&lt;Object&gt; params</c> → <c>List&lt;object?&gt;</c>; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// the ported <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> /
/// <see cref="System.Data.Common.DbDataReader"/> (the Java 1-based column indexes become 0-based ordinals through
/// <see cref="JdbcRead.GetString(DbDataReader, int)"/> / <see cref="JdbcRead.GetInt(DbDataReader, int)"/>).</item>
/// <item><c>DB.setParameters(pstmt, params)</c> → the parameters are passed when the statement is prepared.</item>
/// <item><c>SQLException</c> → any exception from the query is wrapped in <see cref="DBException"/> with the SQL, as
/// Java's <c>new DBException(e, sql.toString())</c>.</item>
/// <item><c>POWrapper.create(table, I_AD_Table.class).getACTriggerLength()</c> → the ported
/// <see cref="POWrapper.Create{T}(object?)"/> over <see cref="I_AD_Table"/> /
/// <see cref="I_AD_Table.ACTriggerLength"/>.</item>
/// <item><c>MTable.getColumns(false)</c>/<c>MColumn.isIdentifier()</c>/<c>isSelectionColumn()</c>/<c>isVirtualColumn()</c>/
/// <c>getAD_Reference_ID()</c>/<c>getColumnSQL()</c>/<c>getColumnName()</c> → the ported PascalCase methods; the
/// identifier/selection flag methods were added to the ported <see cref="MColumn"/>.</item>
/// <item><c>getText()/setText()</c> are inherited from the ported <see cref="component.AutoCompleter"/> state (which
/// also provides the style, tooltip and popup list helpers of the ZK AutoComplete base). <c>log</c> → the private
/// <see cref="Log"/> logger; <c>log.finest/fine/warning</c> → <see cref="CLogger"/>. <c>Util.stripDiacritics</c> →
/// <see cref="Util.StripDiacritics"/>; <c>CLogMgt.isLevelFinest</c> → <see cref="CLogMgt.IsLevelFinest"/>.</item>
/// </list>
/// </remarks>
public class WSearchEditorAutoComplete : Component.AutoCompleter
{
    /// <summary>unaccent_string.</summary>
    public const string FUNC_unaccent_string = "unaccent_string";

    private readonly CLogger Log = CLogger.GetCLogger(typeof(WSearchEditorAutoComplete));

    /// <summary>The editor.</summary>
    public WSearchEditor? Editor { get; }

    /// <summary>Java MLookup lookup (the constructor argument narrowed when it is an MLookup).</summary>
    private readonly MLookup? lookup;

    private readonly string[] searchColumns;

    private readonly string[] searchColumnsSQL;

    /// <summary>
    /// Java <c>WSearchEditorAutoComplete(WSearchEditor editor, MLookup lookup)</c>: collects the identifier/selection text
    /// columns of the lookup table and sets the popup minimum characters from AD_Table.ACTriggerLength.
    /// </summary>
    public WSearchEditorAutoComplete(WSearchEditor editor, object? lookup)
    {
        Editor = editor;
        this.lookup = lookup as MLookup;
        //
        var table = MTable.Get(Env.GetCtx(), this.lookup!.GetTableName())!;
        var searchList = new List<string>();
        var searchSQLList = new List<string>();

        foreach (var c in table.GetColumns(false))
        {
            if (DisplayType.IsText(c.GetAD_Reference_ID())
                && (c.IsIdentifier() || c.IsSelectionColumn()))
            {
                searchList.Add(c.GetColumnName() ?? string.Empty);
                if (c.IsVirtualColumn())
                {
                    searchSQLList.Add(c.GetColumnSQL() ?? string.Empty);
                }
                else
                {
                    searchSQLList.Add(c.GetColumnName() ?? string.Empty);
                }
            }
        }

        searchColumns = [.. searchList];
        searchColumnsSQL = [.. searchSQLList];
        //
        //  Set Popup Mininum Chars:
        var popupMinimumChars = POWrapper.Create<I_AD_Table>(table)?.ACTriggerLength ?? 0;
        if (popupMinimumChars > 0)
        {
            setPopupMinimumChars(popupMinimumChars);
        }
    }

    /// <summary>Java <c>updateListData()</c>: clears the popup list, re-validates the current user object, loads the
    /// matching rows through <see cref="getSelectSQL"/> (truncating after <c>m_maxItems</c> with the "..." item), turns
    /// the list red when empty, auto-selects an exact match and shows the popup otherwise.</summary>
    protected override bool updateListData()
    {
        //  clearing list
        removeAllItems();
        setDict(null);
        setDescription(null);
        //
        var search = getSearchText();
        var userObject = getUserOject();
        if (userObject != null && !isMatching(userObject, search))
        {
            setUserObject(null);
        }
        //
        var list = new List<object?>();
        var truncated = false;

        //
        //  Load list from database
        var parameters = new List<object?>();
        var sql = getSelectSQL(search, parameters);
        try
        {
            using var pstmt = DB.PrepareStatement(sql!, parameters, null);
            using var rs = pstmt.ExecuteReader();
            var i = 0;
            while (rs.Read())
            {
                if (i > 0 && i > m_maxItems)
                {
                    list.Add(ITEM_More);
                    truncated = true;
                    break;
                }

                var o = fetchUserObject(rs);
                list.Add(o);
                i++;
            }
        }
        catch (Exception e)
        {
            throw new DBException(e, sql ?? string.Empty);
        }

        //  if there is no items on the list return false, to not show the pop-up
        if (list.Count == 0)
        {
            setStyle("background:red");
            return false;
        }

        //  If the list has only one item, but that item is not equals with
        //  return false to not show any popup
        userObject = getUserOject();
        if (!truncated && list.Count == 1 && userObject != null
            && Equals(list[0], userObject))
        {
            Log.Fine("nothing to do 1");
            return false;
        }

        //  if first list item matched then select it
        if (isMatching(list[0], search))
        {
            setUserObject(list[0]);
            return true;
        }

        //  List updated, show we need to show the pop-up
        setStyle(defaultStyle);
        return true;
    }

    /// <summary>
    /// Java <c>getSelectSQL(String search, List&lt;Object&gt; params)</c>: wraps the lookup query with the identifier/
    /// selection columns (unaccented, upper-cased LIKE), the generated ZZ_DisplayName search, the dynamic validation of
    /// the lookup info and the lookup table's IsActive filter, adding the search parameters.
    /// </summary>
    protected override string? getSelectSQL(string? search, List<object?>? parameters)
    {
        var parametersList = parameters ?? [];
        var searchSQL = Util.StripDiacritics(search) ?? string.Empty;

        if (!searchSQL.StartsWith("%", StringComparison.Ordinal))
        {
            searchSQL = "%" + searchSQL;
        }

        if (!searchSQL.EndsWith("%", StringComparison.Ordinal))
        {
            searchSQL += "%";
        }

        var sql_select = new StringBuilder();
        var sql_where = new StringBuilder();

        sql_where.Append(lookup!.GetTableName()).Append(".IsActive=?");
        parametersList.Add(true);

        if (searchColumns.Length > 0)
        {
            sql_where.Append(" AND (");
            for (var i = 0; i < searchColumns.Length; i++)
            {
                sql_select.Append(",");
                if (i > 0)
                {
                    sql_where.Append(" OR ");
                }

                sql_where.Append("UPPER(" + FUNC_unaccent_string + "(");
                if (searchColumns[i] == searchColumnsSQL[i])
                {
                    sql_select.Append(lookup.GetTableName()).Append(".").Append(searchColumnsSQL[i]).Append(" AS ").Append(searchColumns[i]);
                    sql_where.Append(lookup.GetTableName()).Append(".").Append(searchColumns[i]);
                }
                else
                {
                    sql_select.Append(searchColumnsSQL[i]).Append(" AS ").Append(searchColumns[i]);
                    sql_where.Append(lookup.GetTableName()).Append(".").Append(searchColumns[i]);
                }

                sql_where.Append(", 1)) LIKE UPPER(" + FUNC_unaccent_string + "(?, 1)) ");
                parametersList.Add(searchSQL);
            }

            //  Full generated identifier search
            sql_where.Append(" OR UPPER(" + FUNC_unaccent_string + "(ZZ_DisplayName, 1)) LIKE UPPER(" + FUNC_unaccent_string + "(?, 1))");
            parametersList.Add(searchSQL);
            //
            sql_where.Append(") ");
        }
        else
        {
            Log.Warning("No search columns found");
            sql_where.Append(" AND 1=2 ");
        }

        var info = lookup.GetLookupInfo();
        string sql = info.Query;

        //
        //  Dynamic validation:
        if (!info.IsValidated)
        {
            var validation = Env.ParseContext(info.ctx, info.WindowNo, info.ValidationCode, false);
            info.parsedValidationCode = validation;
            if (validation.Length == 0 && info.ValidationCode.Length > 0)
            {
                Log.Fine(info.KeyColumn + ": Loader NOT Validated: " + info.ValidationCode);
            }
            else
            {
                Log.Fine(info.KeyColumn + ": Loader Validated: " + validation);
                var posFrom = sql.LastIndexOf(" FROM ", StringComparison.Ordinal);
                var hasWhere = sql.IndexOf(" WHERE ", posFrom, StringComparison.Ordinal) != -1;
                //
                var posOrder = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
                if (posOrder != -1)
                {
                    sql = sql.Substring(0, posOrder)
                        + (hasWhere ? " AND " : " WHERE ") + validation
                        + sql.Substring(posOrder);
                }
                else
                {
                    sql += (hasWhere ? " AND " : " WHERE ") + validation;
                }

                if (CLogMgt.IsLevelFinest())
                {
                    Log.Fine(info.KeyColumn + ": Validation=" + validation);
                }
            }
        }

        //
        //  Autocomplete filter:
        var sqlBuf = new StringBuilder();
        sqlBuf.Append(sql.Replace("," + lookup.GetTableName()
                + ".IsActive FROM " + lookup.GetTableName() + " WHERE ",
            " AS ZZ_DisplayName" + "," + lookup.GetTableName()
                + ".IsActive " + sql_select + " FROM "
                + lookup.GetTableName() + " WHERE "));
        var orderPos = sqlBuf.ToString().LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (orderPos > 0)
        {
            sqlBuf.Insert(orderPos, ") " + lookup.GetTableName() + " WHERE " + sql_where);
        }
        else
        {
            sqlBuf.Append(") " + lookup.GetTableName() + " WHERE " + sql_where);
        }

        sqlBuf.Insert(0, "SELECT * FROM (");
        sql = sqlBuf.ToString();

        //
        return sql;
    }

    /// <summary>Java <c>fetchUserObject(ResultSet rs)</c>: a <see cref="KeyNamePair"/> for <c>_ID</c> columns (key at
    /// column 1, name at column 3), otherwise a <see cref="ValueNamePair"/> (value at column 2, name at column 3).</summary>
    protected override object fetchUserObject(DbDataReader rs)
    {
        var isNumber = lookup?.GetColumnName()?.EndsWith("_ID", StringComparison.Ordinal) ?? false;

        var name = JdbcRead.GetString(rs, 2);
        if (isNumber)
        {
            var key = JdbcRead.GetInt(rs, 0);
            return new KeyNamePair(key, name);
        }

        var value = JdbcRead.GetString(rs, 1);
        return new ValueNamePair(value, name);
    }

    /// <summary>
    /// Java <c>setUserObject(Object userObject)</c>: remembers the old text, stores the user object, forwards a
    /// <see cref="ValueNamePair"/>'s value or a <see cref="KeyNamePair"/>'s key to the editor and restores the old text
    /// when the value is null.
    /// </summary>
    public override void setUserObject(object? userObject)
    {
        var textOld = getText();
        //
        base.setUserObject(userObject);
        //

        object? value = null;
        if (userObject == null)
        {
            Editor?.setValue(null);
        }
        else if (userObject is ValueNamePair vnp)
        {
            value = vnp.Value;
        }
        else if (userObject is KeyNamePair knp)
        {
            value = knp.Key;
        }
        else
        {
            Log.Warning("Not supported - " + userObject + ", class=" + userObject.GetType());
            return;
        }

        Editor?.setValue(value);
        if (value is null)
        {
            setText(textOld);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: nothing to do.</summary>
    public override void onEvent(object? eventArg)
    {
        _ = eventArg;
    }
}
