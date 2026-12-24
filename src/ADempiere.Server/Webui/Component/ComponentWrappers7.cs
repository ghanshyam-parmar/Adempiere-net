namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.Datebox</c> (91 J): value, readonly/enabled, old value + hasChanged.</summary>
/// <remarks>Java's ctor sets the format through <c>DisplayType.getDateFormat(AEnv.getLanguage(Env.getCtx())).toPattern()</c>;
/// AEnv lives in the WinForms client only, so the port leaves Format null (documented reduction).</remarks>
public class Datebox
{
    /// <summary>The value (Java getValue).</summary>
    public object? Value { get; set; }

    /// <summary>Readonly (Java isReadonly).</summary>
    public bool Readonly { get; set; }

    /// <summary>The display format (Java setFormat).</summary>
    public string? Format { get; set; }

    private object? m_oldValue;

    /// <summary>Java <c>setEnabled</c>: setReadonly(!enabled).</summary>
    public void SetEnabled(bool enabled) => Readonly = !enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => !Readonly;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void Set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool HasChanged()
    {
        if (Value is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(Value);
        }

        return m_oldValue is not null;
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.ADTabListModel</c> (90 J): the tab list model + ADTabLabel.</summary>
public class ADTabListModel
{
    private readonly List<ADTabLabel> listItems;

    /// <summary>Java ctor (the IADTab is not needed for the data model).</summary>
    public ADTabListModel(List<ADTabLabel> listItems, object? tabbox)
    {
        this.listItems = listItems;
    }

    /// <summary>Java <c>getElementAt</c>: null when index is out of range.</summary>
    public ADTabLabel? GetElementAt(int index) => index >= 0 && index < listItems.Count ? listItems[index] : null;

    /// <summary>Java <c>getSize</c>.</summary>
    public int GetSize() => listItems.Count;

    /// <summary>Java static class <c>ADTabLabel</c>: label, tabLevel, description.</summary>
    public class ADTabLabel
    {
        /// <summary>The label.</summary>
        public string? label;

        /// <summary>The tab level.</summary>
        public int tabLevel;

        /// <summary>The description.</summary>
        public string? description;

        /// <summary>Java ctor.</summary>
        public ADTabLabel(string label, int tabLevel)
        {
            this.label = label;
            this.tabLevel = tabLevel;
        }

        /// <summary>Java ctor.</summary>
        public ADTabLabel(string label, int tabLevel, string description) : this(label, tabLevel)
        {
            this.description = description;
        }
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.Textbox</c> (159 J, partial): value, enabled, obscure type, old value.</summary>
public class Textbox
{
    /// <summary>The value.</summary>
    public string? Value { get; set; }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The obscure type (Java setObscureType).</summary>
    public string? ObscureType { get; set; }

    /// <summary>The focus flag.</summary>
    public bool Infocus { get; set; }

    private object? m_oldValue;

    /// <summary>Java <c>Textbox()</c>.</summary>
    public Textbox()
    {
    }

    /// <summary>Java <c>Textbox(String value)</c>.</summary>
    public Textbox(string value) => Value = value;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setObscureType</c>.</summary>
    public void SetObscureType(string? obscureType) => ObscureType = string.IsNullOrEmpty(obscureType) ? null : obscureType;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void Set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? Get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool HasChanged() => !Equals(m_oldValue, Value);
}

/// <summary>Port of <c>org.adempiere.webui.component.SimpleListModel</c> (171 J): the list model with the truncate helper.</summary>
public class SimpleListModel
{
    /// <summary>The list (Java protected List list).</summary>
    protected List<object?> list;

    /// <summary>Java <c>SimpleListModel()</c>.</summary>
    public SimpleListModel()
    {
        list = [];
    }

    /// <summary>Java <c>SimpleListModel(List)</c>.</summary>
    public SimpleListModel(List<object?> list)
    {
        this.list = list;
    }

    /// <summary>Java <c>getElementAt</c>: null when out of range.</summary>
    public object? GetElementAt(int index) => index >= 0 && index < list.Count ? list[index] : null;

    /// <summary>Java <c>getSize</c>.</summary>
    public int GetSize() => list.Count;

    /// <summary>Java <c>truncate(String, int)</c>: trims trailing whitespace and appends "...".</summary>
    public string Truncate(string src, int maxLength)
    {
        var j = maxLength;
        while (j > 0 && char.IsWhiteSpace(src[j - 1]))
        {
            --j;
        }

        return src[..j] + "...";
    }
}
