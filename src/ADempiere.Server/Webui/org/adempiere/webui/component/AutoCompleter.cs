namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.AutoCompleter</c> (156 J, partial): the autocomplete constants/state.</summary>
public abstract class AutoCompleter
{
    /// <summary>DEFAULT_PopupMinimumChars.</summary>
    public const int DEFAULT_PopupMinimumChars = 2;

    /// <summary>ITEM_More.</summary>
    public const string ITEM_More = "...";

    /// <summary>DEFAULT_MaxItems.</summary>
    public const int DEFAULT_MaxItems = 7;

    /// <summary>The max items (Java m_maxItems).</summary>
    protected int m_maxItems = DEFAULT_MaxItems;

    /// <summary>The popup minimum chars.</summary>
    public int popupMinimumChars { get; private set; } = DEFAULT_PopupMinimumChars;

    /// <summary>The search text.</summary>
    public string? searchText { get; private set; }

    /// <summary>The user object.</summary>
    public object? userObject { get; private set; }

    /// <summary>The default style.</summary>
    protected string? defaultStyle;

    /// <summary>Java <c>setPopupMinimumChars</c>.</summary>
    public void setPopupMinimumChars(int popupMinimumChars) => this.popupMinimumChars = popupMinimumChars;

    /// <summary>Java <c>getPopupMinimumChars</c>.</summary>
    public int getPopupMinimumChars() => popupMinimumChars;

    /// <summary>Java <c>setUserObject</c> (virtual so <c>WSearchEditorAutoComplete</c> can override it as in Java).</summary>
    public virtual void setUserObject(object? userObject) => this.userObject = userObject;

    /// <summary>Java <c>getUserOject</c> (the Java typo is kept).</summary>
    public object? getUserOject() => userObject;

    /// <summary>Java <c>getSearchText</c>.</summary>
    public string? getSearchText() => searchText;

    /// <summary>Java <c>setSearchText</c>.</summary>
    public void setSearchText(string? txt) => searchText = txt;

    /// <summary>Java <c>getComponent</c>.</summary>
    public object? getComponent() => null;

    /// <summary>Java <c>onChanging(InputEvent evt)</c>: triggers the auto-complete search (the ZK InputEvent is not ported).</summary>
    public void onChanging(object? evt)
    {
    }

    /// <summary>Java <c>isMatching(Object userObject, String search)</c>: case-insensitive comparison of the user object
    /// text with the search text.</summary>
    protected bool isMatching(object? userObject, string? search)
        => userObject is not null && string.Equals(userObject.ToString(), search, StringComparison.OrdinalIgnoreCase);
}
