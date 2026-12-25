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
    public int PopupMinimumChars { get; private set; } = DEFAULT_PopupMinimumChars;

    /// <summary>The search text.</summary>
    public string? SearchText { get; private set; }

    /// <summary>The user object.</summary>
    public object? UserObject { get; private set; }

    /// <summary>The default style.</summary>
    protected string? defaultStyle;

    /// <summary>Java <c>setPopupMinimumChars</c>.</summary>
    public void setPopupMinimumChars(int popupMinimumChars) => PopupMinimumChars = popupMinimumChars;

    /// <summary>Java <c>getPopupMinimumChars</c>.</summary>
    public int getPopupMinimumChars() => PopupMinimumChars;

    /// <summary>Java <c>setUserObject</c>.</summary>
    public void setUserObject(object? userObject) => UserObject = userObject;

    /// <summary>Java <c>getUserOject</c> (the Java typo is kept).</summary>
    public object? getUserOject() => UserObject;

    /// <summary>Java <c>getSearchText</c>.</summary>
    public string? getSearchText() => SearchText;

    /// <summary>Java <c>setSearchText</c>.</summary>
    public void setSearchText(string? txt) => SearchText = txt;

    /// <summary>Java <c>getComponent</c>.</summary>
    public object? getComponent() => null;
}

