namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Textbox</c> (159 J, partial): value, enabled, obscure type, old value.</summary>
public class Textbox
{
    /// <summary>Java ZK <c>Component.getParent()</c>: the parent component (the list cell for a rendered editor).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The value.</summary>
    public string? Value { get; set; }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The obscure type (Java setObscureType).</summary>
    public string? obscureType { get; set; }

    /// <summary>The focus flag.</summary>
    public bool infocus { get; set; }

    private object? m_oldValue;

    /// <summary>Java <c>Textbox()</c>.</summary>
    public Textbox()
    {
    }

    /// <summary>Java <c>Textbox(String value)</c>.</summary>
    public Textbox(string value) => Value = value;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setObscureType</c>.</summary>
    public void setObscureType(string? obscureType) => obscureType = string.IsNullOrEmpty(obscureType) ? null : obscureType;

    /// <summary>Java <c>set_oldValue</c>.</summary>
    public void set_oldValue() => m_oldValue = Value;

    /// <summary>Java <c>get_oldValue</c>.</summary>
    public object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged</c>.</summary>
    public bool hasChanged() => !Equals(m_oldValue, Value);

    /// <summary>The style (Java setStyle).</summary>
    public string? Style { get; private set; }

    /// <summary>Java <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>setFocus(boolean)</c>: focus flag.</summary>
    public void setFocus(bool focus) => infocus = focus;

    /// <summary>Java ZK <c>setValue(String)</c>.</summary>
    public void setValue(string? value) => Value = value;

    /// <summary>Java ZK <c>getText()</c>.</summary>
    public string? getText() => Value;

    /// <summary>Java ZK <c>setText(String)</c>.</summary>
    public void setText(string? text) => Value = text;

    /// <summary>readonly state (ZK <c>isReadonly/setReadonly</c>).</summary>
    public bool readOnly { get; set; }

    /// <summary>Java <c>isReadonly()</c>.</summary>
    public bool isReadonly() => readOnly;

    /// <summary>Java <c>setReadonly(boolean)</c>.</summary>
    public void setReadonly(bool readOnly) => this.readOnly = readOnly;

    /// <summary>The context popup id (Java ZK <c>getContext()</c>/<c>setContext(String)</c>).</summary>
    public string? Context { get; private set; }

    /// <summary>Java ZK <c>setContext(String)</c>.</summary>
    public void setContext(string? context) => Context = context;

    /// <summary>Java ZK <c>getContext()</c>.</summary>
    public string? getContext() => Context;

    /// <summary>Java <c>isDisabled()</c>.</summary>
    public bool isDisabled() => !Enabled;

    /// <summary>Java <c>setDisabled(boolean)</c>.</summary>
    public void setDisabled(bool disabled) => Enabled = !disabled;

    /// <summary>Java <c>getName()</c>.</summary>
    public string? Name { get; set; }

    /// <summary>Java <c>getName()</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setName(String)</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>getErrorMessage()</c>.</summary>
    public string? getErrorMessage() => errorMessage;

    /// <summary>Java <c>clearErrorMessage()</c>.</summary>
    public void clearErrorMessage() => errorMessage = null;

    /// <summary>Java <c>clearErrorMessage(boolean revalidateRequired)</c>.</summary>
    public void clearErrorMessage(bool revalidateRequired) => errorMessage = null;

    /// <summary>The error message (ZK).</summary>
    public string? errorMessage { get; set; }

    /// <summary>Java ZK <c>getValue()</c>.</summary>
    public string? getValue() => Value;

    /// <summary>Java ZK <c>getMaxlength()</c>.</summary>
    public int getMaxlength() => maxlength;

    /// <summary>Java ZK <c>setMaxlength(int)</c>.</summary>
    public void setMaxlength(int maxlength) => this.maxlength = maxlength;

    private int maxlength;

    /// <summary>Java ZK <c>getCols()</c>.</summary>
    public int getCols() => cols;

    /// <summary>Java ZK <c>setCols(int)</c>.</summary>
    public void setCols(int cols) => this.cols = cols;

    private int cols;

    /// <summary>Java ZK <c>getTabindex()</c>.</summary>
    public int getTabindex() => tabindex;

    /// <summary>Java ZK <c>setTabindex(int)</c>.</summary>
    public void setTabindex(int tabindex) => this.tabindex = tabindex;

    private int tabindex;

    /// <summary>Java ZK <c>isMultiline()</c>.</summary>
    public bool isMultiline() => multiline;

    /// <summary>Java ZK <c>setMultiline(boolean)</c>.</summary>
    public void setMultiline(bool multiline) => this.multiline = multiline;

    private bool multiline;

    /// <summary>Java ZK <c>getType()</c>.</summary>
    public string? getType() => type;

    /// <summary>Java ZK <c>setType(String)</c>.</summary>
    public void setType(string? type) => this.type = type;

    private string? type;

    /// <summary>Java ZK <c>select()</c>: selects the text (selection range covers the whole text).</summary>
    public void select()
    {
        selectionStart = 0;
        selectionEnd = (Value ?? string.Empty).Length;
    }

    /// <summary>Java ZK <c>getConstraint()</c>.</summary>
    public string? getConstraint() => constraint;

    /// <summary>Java ZK <c>setConstraint(String)</c>.</summary>
    public void setConstraint(string? constraint) => this.constraint = constraint;

    private string? constraint;

    /// <summary>Java ZK <c>getRawValue()</c>.</summary>
    public object? getRawValue() => rawValue ?? Value;

    /// <summary>Java ZK <c>getRawText()</c>.</summary>
    public string? getRawText() => Value;

    /// <summary>Java ZK <c>setRawValue(Object)</c>.</summary>
    public void setRawValue(object? value)
    {
        rawValue = value;
        Value = value?.ToString();
    }

    private object? rawValue;

    /// <summary>Java ZK <c>isValid()</c>.</summary>
    public bool isValid() => valid;

    private bool valid = true;

    /// <summary>Java ZK <c>setSelectedText(int start, int end, String newtxt, boolean isHighLight)</c>.</summary>
    public void setSelectedText(int start, int end, string? newtxt, bool isHighLight)
    {
        selectionStart = start;
        selectionEnd = end;
        if (newtxt is not null)
        {
            var text = Value ?? string.Empty;
            if (start >= 0 && end >= start && end <= text.Length)
            {
                Value = text.Substring(0, start) + newtxt + text.Substring(end);
            }
        }
    }

    /// <summary>Java ZK <c>setSelectionRange(int start, int end)</c>.</summary>
    public void setSelectionRange(int start, int end)
    {
        selectionStart = start;
        selectionEnd = end;
    }

    /// <summary>Selection start.</summary>
    public int selectionStart { get; private set; }

    /// <summary>Selection end.</summary>
    public int selectionEnd { get; private set; }

    /// <summary>Java ZK <c>getAreaText()</c>.</summary>
    public string? getAreaText() => Value;

    /// <summary>Java ZK <c>getRows()</c>.</summary>
    public int getRows() => rows;

    /// <summary>Java ZK <c>setRows(int)</c>.</summary>
    public void setRows(int rows) => this.rows = rows;

    private int rows;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>The client action script (Java ZK <c>getAction()</c>/<c>setAction(String)</c>).</summary>
    public string? Action { get; private set; }

    /// <summary>Java ZK <c>setAction(String)</c>.</summary>
    public void setAction(string? action) => Action = action;

    /// <summary>Java ZK <c>getAction()</c>.</summary>
    public string? getAction() => Action;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Width.</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>getHeight()</c>.</summary>
    public string? getHeight() => Height;

    /// <summary>Height.</summary>
    public string? Height { get; private set; }

    /// <summary>Java ZK <c>focus()</c>.</summary>
    public void focus() => infocus = true;

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c> - the event listeners (name -> listener).</summary>
    public bool addEventListener(string? evtnm, object? listener)
    {
        if (evtnm is null || listener is null)
        {
            return false;
        }

        eventListeners[evtnm] = listener;
        return true;
    }

    private readonly Dictionary<string, object?> eventListeners = [];

    /// <summary>Java <c>addFocusListener(EventListener)</c>: registers onFocus/onBlur.</summary>
    public void addFocusListener(object? listener)
    {
        addEventListener("onFocus", listener);
        addEventListener("onBlur", listener);
    }

    /// <summary>Java <c>onEvent(Event event)</c>: onFocus/onBlur tracks the focus state (Java m_infocus).</summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg is string eventName)
        {
            if (eventName == "onFocus")
            {
                infocus = true;
            }
            else if (eventName == "onBlur")
            {
                infocus = false;
            }
        }
    }

    /// <summary>The component id (Java ZK <c>setId</c>/<c>getId</c>).</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    /// <summary>Visibility (Java ZK <c>isVisible</c>/<c>setVisible</c>).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;
}
