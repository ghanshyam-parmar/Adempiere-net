using System.Data.Common;
using Compiere.Util;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.AutoCompleter</c> (Java 156 lines): the abstract autocomplete helper. It keeps
/// the current text/style/tooltip/visibility state, the user object and search text, the popup minimum characters and the
/// list items, matches a user object against the search text (diacritic-insensitive) and defines the abstract hooks
/// (<see cref="updateListData"/>, <see cref="getSelectSQL"/>, <see cref="fetchUserObject"/>) the concrete completers
/// (e.g. <see cref="org.adempiere.webui.editor.WSearchEditorAutoComplete"/>) implement.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>Java extends the ZK <c>AutoComplete</c> component (text value, style, tooltip, visibility, popup list items,
/// dict/description) → the port keeps that state on this class with <c>getText/setText</c>, <c>getStyle/setStyle</c>,
/// <c>setTooltiptext</c>, <c>setVisible/isVisible</c>, <c>removeAllItems</c>, <c>setDict</c>/<c>setDescription</c> and a
/// simple item list (the popup rendering itself is not ported).</item>
/// <item><c>org.zkoss.zul.Timer</c> (popup delay) is not ported: <see cref="showPopupDelayed"/> performs the minimum
/// characters/visibility part and records that the delayed popup was requested.</item>
/// <item><c>InputEvent</c> of <c>onChanging</c> → the new text is taken from a <see cref="string"/> event argument, a
/// <see cref="org.adempiere.webui.@event.ValueChangeEvent"/> or a <see cref="org.adempiere.webui.@event.ZkEvent"/>;
/// <c>super.onChanging(evt)</c> is not ported.</item>
/// </list>
/// </remarks>
public abstract class AutoCompleter
{
    /// <summary>Popup delay in milliseconds (Java <c>PopupDelayMillis</c>).</summary>
    public const int PopupDelayMillis = 500;

    /// <summary>DEFAULT_PopupMinimumChars.</summary>
    public const int DEFAULT_PopupMinimumChars = 2;

    /// <summary>ITEM_More.</summary>
    public const string ITEM_More = "...";

    /// <summary>DEFAULT_MaxItems.</summary>
    public const int DEFAULT_MaxItems = 7;

    /// <summary>The max items (Java m_maxItems).</summary>
    protected int m_maxItems = DEFAULT_MaxItems;

    /// <summary>Logger.</summary>
    protected readonly CLogger log = CLogger.GetCLogger(typeof(AutoCompleter));

    /// <summary>The popup minimum chars (Java m_popupMinimumChars).</summary>
    private int popupMinimumChars = DEFAULT_PopupMinimumChars;

    /// <summary>The search text (Java m_text).</summary>
    private string? searchText;

    /// <summary>The user object (Java m_userObject).</summary>
    private object? userObject;

    /// <summary>The default style (Java <c>protected String defaultStyle</c>).</summary>
    protected string? defaultStyle;

    /// <summary>The current text (Java ZK <c>getText</c>).</summary>
    private string? text;

    /// <summary>The current style (Java ZK <c>getStyle</c>/<c>setStyle</c>).</summary>
    private string? style;

    /// <summary>The tooltip text (Java ZK <c>setTooltiptext</c>).</summary>
    private string? tooltiptext;

    /// <summary>Visibility (Java ZK <c>setVisible</c>/<c>isVisible</c>).</summary>
    private bool visible = true;

    /// <summary>The popup dict (Java ZK <c>setDict</c>).</summary>
    private object? dict;

    /// <summary>The popup description (Java ZK <c>setDescription</c>).</summary>
    private string? description;

    /// <summary>The popup list items (Java ZK <c>getItems</c>/<c>removeAllItems</c>).</summary>
    private readonly List<object?> items = [];

    /// <summary>Whether a delayed popup was requested (the ZK timer is not ported; port-only).</summary>
    public bool PopupRequested { get; private set; }

    /// <summary>Java <c>AutoCompleter()</c>.</summary>
    public AutoCompleter()
    {
        defaultStyle = getStyle();
    }

    /// <summary>Java <c>setPopupMinimumChars(int)</c>.</summary>
    public void setPopupMinimumChars(int popupMinimumChars) => this.popupMinimumChars = popupMinimumChars;

    /// <summary>Java <c>getPopupMinimumChars()</c>.</summary>
    public int getPopupMinimumChars() => popupMinimumChars;

    /// <summary>
    /// Java <c>setUserObject(Object userObject)</c>: stores the user object, marks the text in red when the user object
    /// is null while text is present (default style otherwise) and sets the tooltip to the user object's text.
    /// </summary>
    public virtual void setUserObject(object? userObject)
    {
        this.userObject = userObject;
        if (userObject == null && !Util.IsEmpty(getText(), true))
        {
            setStyle("background:red");
        }
        else
        {
            setStyle(defaultStyle);
        }
        //
        setTooltiptext(userObject == null ? "" : userObject.ToString());
    }

    /// <summary>Java <c>getUserOject()</c> (the Java typo is kept).</summary>
    public object? getUserOject() => userObject;

    /// <summary>Java private <c>showPopupDelayed()</c>: hides the popup when the search text is shorter than the minimum
    /// characters, otherwise requests the delayed popup (timer.start()).</summary>
    private void showPopupDelayed()
    {
        log.Fine("showPopupDelayed..");
        //  Popup only if we have a minimum number of characters
        var search = getText();
        if (search != null && search.Trim().Length < popupMinimumChars)
        {
            setVisible(false);
            return;
        }

        PopupRequested = true;
    }

    /// <summary>Java <c>onChanging(InputEvent evt)</c>: delays the popup, stores the search text and updates the list
    /// data. The ported event argument carries the new text (string, value-change event or ZkEvent).</summary>
    public void onChanging(object? evt)
    {
        showPopupDelayed();

        string? value = null;
        if (evt is string s)
        {
            value = s;
        }
        else if (evt is org.adempiere.webui.@event.ValueChangeEvent vce)
        {
            value = vce.getNewValue()?.ToString();
        }
        else if (evt is org.adempiere.webui.@event.ZkEvent zk && zk.getData() is not null)
        {
            value = zk.getData()?.ToString();
        }

        setSearchText(value);
        updateListData();
        //  super.onChanging(evt) - the ZK AutoComplete base is not ported
    }

    /// <summary>Java <c>getSearchText()</c>.</summary>
    public string? getSearchText() => searchText;

    /// <summary>Java <c>setSearchText(String txt)</c>.</summary>
    public void setSearchText(string? txt) => searchText = txt;

    /// <summary>Java ZK <c>AutoComplete.setValue(Object)</c> (inherited by the Java AutoCompleter): sets the text from
    /// the value (used by WSearchEditor.onEvent to sync the auto-completer with the search box text).</summary>
    public virtual void setValue(object? value) => text = value?.ToString();

    /// <summary>Java <c>getComponent()</c>.</summary>
    public object? getComponent() => null;

    /// <summary>Java private <c>convertUserObjectForTextField(Object)</c>: the user object text or "".</summary>
    private string? convertUserObjectForTextField(object? userObject)
    {
        return userObject == null ? "" : userObject.ToString();
    }

    /// <summary>Java <c>isMatching(Object userObject, String search)</c>: case-insensitive, diacritic-insensitive
    /// comparison of the user object text with the search text.</summary>
    protected bool isMatching(object? userObject, string? search)
    {
        if (userObject == null)
        {
            return false;
        }

        var s1 = Util.StripDiacritics(convertUserObjectForTextField(userObject));
        var s2 = Util.StripDiacritics(search);

        return s2 is not null && string.Equals(s1, s2, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Java abstract <c>getSelectSQL(String search, List&lt;Object&gt; params)</c>.</summary>
    protected abstract string? getSelectSQL(string? search, List<object?>? parameters);

    /// <summary>Java abstract <c>fetchUserObject(ResultSet rs)</c>.</summary>
    protected abstract object fetchUserObject(DbDataReader rs);

    /// <summary>Java abstract <c>updateListData()</c>.</summary>
    protected abstract bool updateListData();

    /// <summary>Java ZK <c>getText()</c>.</summary>
    public string? getText() => text;

    /// <summary>Java ZK <c>setText(String)</c>.</summary>
    public void setText(string? value) => text = value;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? value) => style = value;

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => tooltiptext;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? value) => tooltiptext = value;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => visible;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool value) => visible = value;

    /// <summary>Java ZK <c>removeAllItems()</c>: clears the popup list items.</summary>
    public void removeAllItems() => items.Clear();

    /// <summary>The popup items (Java ZK <c>getItems()</c>).</summary>
    public List<object?> getItems() => items;

    /// <summary>Java ZK <c>setDict(Object)</c>.</summary>
    public void setDict(object? value) => dict = value;

    /// <summary>The popup dict (Java ZK <c>getDict()</c>).</summary>
    public object? getDict() => dict;

    /// <summary>Java ZK <c>setDescription(String)</c>.</summary>
    public void setDescription(string? value) => description = value;

    /// <summary>The popup description (Java ZK <c>getDescription()</c>).</summary>
    public string? getDescription() => description;

    /// <summary>Java <c>onEvent(Event)</c>: the ported event names "onChanging"/"onChange" dispatch to
    /// <see cref="onChanging"/> (the ZK event type is not ported).</summary>
    public virtual void onEvent(object? eventArg)
    {
        if (eventArg is org.adempiere.webui.@event.ZkEvent zk)
        {
            if (zk.getName() == "onChanging" || zk.getName() == "onChange")
            {
                onChanging(zk.getData());
            }
        }
        else if (eventArg is string name && (name == "onChanging" || name == "onChange"))
        {
            onChanging((object?)null);
        }
    }
}
