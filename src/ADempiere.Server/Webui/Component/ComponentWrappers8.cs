namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.DatetimeBox</c> (149 J, partial): date+time value box.</summary>
public class DatetimeBox : Panel
{
    /// <summary>The value (Java getValue/setValue).</summary>
    public object? Value { get; set; }

    /// <summary>The text (Java getText/setText).</summary>
    public string? Text { get; set; }

    /// <summary>Enabled (Java isEnabled/setEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>The date format (Java setDateFormat).</summary>
    public string? DateFormat { get; private set; }

    /// <summary>The date part (Java getDatebox).</summary>
    public Datebox? DateBox { get; set; }

    /// <summary>The time part (Java getTimebox).</summary>
    public object? TimeBox { get; set; }

    /// <summary>Java <c>setValue(Date)</c>.</summary>
    public void SetValue(object? date) => Value = date;

    /// <summary>Java <c>setText</c>.</summary>
    public void SetText(string? text) => Text = text;

    /// <summary>Java <c>getText</c>.</summary>
    public string? GetText() => Text;

    /// <summary>Java <c>getValue</c>.</summary>
    public object? GetValue() => Value;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool readWrite) => Enabled = readWrite;

    /// <summary>Java <c>setDateFormat</c>.</summary>
    public void SetDateFormat(string? dateFormat) => DateFormat = dateFormat;

    /// <summary>Java <c>getDatebox</c>.</summary>
    public Datebox? GetDatebox() => DateBox;

    /// <summary>Java <c>getTimebox</c>.</summary>
    public object? GetTimebox() => TimeBox;
}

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
    public void SetPopupMinimumChars(int popupMinimumChars) => PopupMinimumChars = popupMinimumChars;

    /// <summary>Java <c>getPopupMinimumChars</c>.</summary>
    public int GetPopupMinimumChars() => PopupMinimumChars;

    /// <summary>Java <c>setUserObject</c>.</summary>
    public void SetUserObject(object? userObject) => UserObject = userObject;

    /// <summary>Java <c>getUserOject</c> (the Java typo is kept).</summary>
    public object? GetUserOject() => UserObject;

    /// <summary>Java <c>getSearchText</c>.</summary>
    public string? GetSearchText() => SearchText;

    /// <summary>Java <c>setSearchText</c>.</summary>
    public void SetSearchText(string? txt) => SearchText = txt;

    /// <summary>Java <c>getComponent</c>.</summary>
    public object? GetComponent() => null;
}

/// <summary>Port of <c>org.adempiere.webui.component.Accordion</c> (160 J, partial): the accordion section list.</summary>
public class Accordion : Borderlayout
{
    private readonly List<object?> components = [];
    private readonly List<string?> labels = [];
    private readonly List<string?> tooltips = [];

    /// <summary>The selected index.</summary>
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Java <c>add(Component, String label)</c>.</summary>
    public void Add(object? component, string? label)
    {
        components.Add(component);
        labels.Add(label);
        tooltips.Add(null);
    }

    /// <summary>Java <c>setLabel(int, String)</c>.</summary>
    public void SetLabel(int index, string? label)
    {
        if (index >= 0 && index < labels.Count)
        {
            labels[index] = label;
        }
    }

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    public void SetSelectedIndex(int index) => SelectedIndex = index;

    /// <summary>Java <c>setTooltiptext(int, String)</c>.</summary>
    public void SetTooltiptext(int index, string? tooltiptext)
    {
        if (index >= 0 && index < tooltips.Count)
        {
            tooltips[index] = tooltiptext;
        }
    }

    /// <summary>Java <c>getHeader(int)</c>.</summary>
    public object? GetHeader(int index) => index >= 0 && index < labels.Count ? labels[index] : null;
}

/// <summary>Port of <c>org.adempiere.webui.component.Locationbox</c> (164 J): the EditorBox with the url/route-url buttons.</summary>
public class Locationbox : EditorBox
{
    /// <summary>The url button.</summary>
    public Button? UrlButton { get; set; }

    /// <summary>The route url button.</summary>
    public Button? RouteUrlButton { get; set; }

    /// <summary>Enabled.</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>Java <c>Locationbox()</c>.</summary>
    public Locationbox()
    {
    }

    /// <summary>Java <c>Locationbox(String text)</c>.</summary>
    public Locationbox(string text) => Text = text;

    /// <summary>Java <c>setButtonUrlImage(String imageSrc)</c>.</summary>
    public void SetButtonUrlImage(string? imageSrc) => UrlButton = new Button { Label = imageSrc };

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;
}
