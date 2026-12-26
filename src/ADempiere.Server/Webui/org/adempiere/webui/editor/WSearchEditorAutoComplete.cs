using System.Data.Common;
using Compiere.Model.Lookup;
using Compiere.Util;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WSearchEditorAutoComplete</c> (361 J, partial): the autocomplete helper of the search editor.
/// Note: the Java class extends AutoCompleter (component package); the port's AutoCompleter is abstract without the required hooks, so the
/// port extends it as a simple subclass with the constants and overridable stubs.
/// </summary>
public class WSearchEditorAutoComplete : Component.AutoCompleter
{
    /// <summary>unaccent_string.</summary>
    public const string FUNC_unaccent_string = "unaccent_string";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WSearchEditorAutoComplete));

    /// <summary>The editor.</summary>
    public WSearchEditor? Editor { get; }

    /// <summary>Java MLookup lookup (the constructor argument narrowed when it is an MLookup).</summary>
    private readonly MLookup? lookup;

    /// <summary>Java ctor.</summary>
    public WSearchEditorAutoComplete(WSearchEditor editor, object? lookup)
    {
        Editor = editor;
        this.lookup = lookup as MLookup;
    }

    /// <summary>Java <c>updateListData()</c>.</summary>
    protected bool updateListData() => false;

    /// <summary>Java <c>getSelectSQL(String, List&lt;Object&gt;)</c>.</summary>
    protected string? getSelectSQL(string? search, List<object?>? parameters) => null;

    /// <summary>Java <c>fetchUserObject(ResultSet rs)</c>: a <see cref="KeyNamePair"/> for <c>_ID</c> columns (key at
    /// column 1, name at column 3), otherwise a <see cref="ValueNamePair"/> (value at column 2, name at column 3).
    /// <c>ResultSet</c> → <see cref="DbDataReader"/> (the Java 1-based column indexes become 0-based ordinals).</summary>
    protected object fetchUserObject(DbDataReader rs)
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

    /// <summary>Java <c>setUserObject(Object)</c>: stores the user object, forwards a <see cref="ValueNamePair"/>'s
    /// value or a <see cref="KeyNamePair"/>'s key to the editor and restores the old text when the value is null.
    /// The Java <c>getText()/setText()</c> on the AutoCompleter are adapted to the editor's Searchbox component,
    /// and the unsupported-class warning uses the class logger.</summary>
    public override void setUserObject(object? userObject)
    {
        var textOld = Editor?.component.getText();
        //
        base.setUserObject(userObject);
        //

        object? value = null;
        if (userObject is null)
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
            Editor?.component.setText(textOld);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: nothing to do.</summary>
    public void onEvent(object? eventArg)
    {
        _ = eventArg;
    }
}
