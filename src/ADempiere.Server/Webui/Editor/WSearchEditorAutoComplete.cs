using Component = org.adempiere.webui.component;
using Compiere.Model;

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

    /// <summary>The editor.</summary>
    public WSearchEditor? Editor { get; }

    /// <summary>Java ctor.</summary>
    public WSearchEditorAutoComplete(WSearchEditor editor, object? lookup)
    {
        Editor = editor;
    }

    /// <summary>Java <c>updateListData()</c>.</summary>
    protected bool updateListData() => false;

    /// <summary>Java <c>getSelectSQL(String, List&lt;Object&gt;)</c>.</summary>
    protected string? getSelectSQL(string? search, List<object?>? parameters) => null;
}
