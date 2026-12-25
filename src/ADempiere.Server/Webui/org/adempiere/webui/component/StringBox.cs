namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.StringBox</c> (292 J, partial): text/readonly/enabled/name surface.</summary>
public class StringBox
{
    /// <summary>The text box (Java getTextBox).</summary>
    public Textbox? textBox { get; set; }

    /// <summary>The value (Java getValue/setValue).</summary>
    public string? Value { get; set; }

    /// <summary>readonly (Java isReadonly/setReadonly).</summary>
    public bool readOnly { get; set; }

    /// <summary>disabled (Java isDisabled/setDisabled).</summary>
    public bool disabled { get; set; }

    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The error message (Java getErrorMessage).</summary>
    public string? errorMessage { get; set; }

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public void setValue(object? value) => Value = value?.ToString();

    /// <summary>Java <c>getValue</c>.</summary>
    public string? getValue() => Value;

    /// <summary>Java <c>isReadonly</c>.</summary>
    public bool isReadonly() => readOnly;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => !disabled;

    /// <summary>Java <c>setDisabled</c>.</summary>
    public void setDisabled(bool disabled) => this.disabled = disabled;

    /// <summary>Java <c>setReadonly</c>.</summary>
    public void setReadonly(bool @readonly) => readOnly = @readOnly;

    /// <summary>Java <c>getName</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setName</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>getErrorMessage</c>.</summary>
    public string? getErrorMessage() => errorMessage;

    /// <summary>Java <c>StringBox()</c>: creates the inner Textbox.</summary>
    public StringBox()
    {
        textBox = new Textbox();
    }

    /// <summary>Java <c>getTextBox()</c>.</summary>
    public Textbox? getTextBox() => textBox;

    /// <summary>Java <c>addFocusListener(EventListener)</c>.</summary>
    public void addFocusListener(object? listener) => textBox?.addFocusListener(listener);

    /// <summary>Java <c>addEventListener(String, EventListener)</c>.</summary>
    public bool addEventListener(string? evtnm, object? listener) => textBox?.addEventListener(evtnm, listener) ?? false;

    /// <summary>Java <c>focus()</c>.</summary>
    public void focus() => textBox?.focus();

    /// <summary>Java <c>isDisabled()</c>.</summary>
    public bool isDisabled() => textBox?.isDisabled() ?? disabled;

    /// <summary>Java <c>clearErrorMessage(boolean revalidateRequired)</c>.</summary>
    public void clearErrorMessage(bool revalidateRequired)
    {
        errorMessage = null;
        textBox?.clearErrorMessage(revalidateRequired);
    }

    /// <summary>Java <c>clearErrorMessage()</c>.</summary>
    public void clearErrorMessage()
    {
        errorMessage = null;
        textBox?.clearErrorMessage();
    }

    /// <summary>Java <c>getText()</c>.</summary>
    public string? getText() => textBox?.getText() ?? Value;

    /// <summary>Java <c>setText(String)</c>.</summary>
    public void setText(string? value)
    {
        Value = value;
        textBox?.setText(value);
    }

    /// <summary>Java <c>getMaxlength()</c>.</summary>
    public int getMaxlength() => textBox?.getMaxlength() ?? 0;

    /// <summary>Java <c>setMaxlength(int)</c>.</summary>
    public void setMaxlength(int maxlength) => textBox?.setMaxlength(maxlength);

    /// <summary>Java <c>getCols()</c>.</summary>
    public int getCols() => textBox?.getCols() ?? 0;

    /// <summary>Java <c>setCols(int)</c>.</summary>
    public void setCols(int cols) => textBox?.setCols(cols);

    /// <summary>Java <c>getTabindex()</c>.</summary>
    public int getTabindex() => textBox?.getTabindex() ?? 0;

    /// <summary>Java <c>setTabindex(int)</c>.</summary>
    public void setTabindex(int tabindex) => textBox?.setTabindex(tabindex);

    /// <summary>Java <c>isMultiline()</c>.</summary>
    public bool isMultiline() => textBox?.isMultiline() ?? false;

    /// <summary>Java <c>getType()</c>.</summary>
    public string? getType() => textBox?.getType();

    /// <summary>Java <c>select()</c>.</summary>
    public void select() => textBox?.select();

    /// <summary>Java <c>setConstraint(String)</c>.</summary>
    public void setConstraint(string? constr) => textBox?.setConstraint(constr);

    /// <summary>Java <c>getConstraint()</c>.</summary>
    public string? getConstraint() => textBox?.getConstraint();

    /// <summary>Java <c>getRawValue()</c>.</summary>
    public object? getRawValue() => textBox?.getRawValue();

    /// <summary>Java <c>getRawText()</c>.</summary>
    public string? getRawText() => textBox?.getRawText();

    /// <summary>Java <c>setRawValue(Object)</c>.</summary>
    public void setRawValue(object? value) => textBox?.setRawValue(value);

    /// <summary>Java <c>isValid()</c>.</summary>
    public bool isValid() => textBox?.isValid() ?? true;

    /// <summary>Java <c>setSelectedText(int start, int end, String newtxt, boolean isHighLight)</c>.</summary>
    public void setSelectedText(int start, int end, string? newtxt, bool isHighLight) => textBox?.setSelectedText(start, end, newtxt, isHighLight);

    /// <summary>Java <c>setSelectionRange(int start, int end)</c>.</summary>
    public void setSelectionRange(int start, int end) => textBox?.setSelectionRange(start, end);

    /// <summary>Java <c>getAreaText()</c>.</summary>
    public string? getAreaText() => textBox?.getAreaText();

    /// <summary>Java <c>setType(String)</c>.</summary>
    public void setType(string? type) => textBox?.setType(type);

    /// <summary>Java <c>getRows()</c>.</summary>
    public int getRows() => textBox?.getRows() ?? 0;

    /// <summary>Java <c>setRows(int)</c>.</summary>
    public void setRows(int rows) => textBox?.setRows(rows);

    /// <summary>Java <c>setMultiline(boolean)</c>.</summary>
    public void setMultiline(bool multiline) => textBox?.setMultiline(multiline);

    /// <summary>Java <c>setObscureType(String)</c>.</summary>
    public void setObscureType(string? obscureType) => textBox?.setObscureType(obscureType);

    /// <summary>Java <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width)
    {
        Width = width;
        textBox?.setWidth(width);
    }

    /// <summary>Width.</summary>
    public string? Width { get; private set; }

    /// <summary>Java <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height)
    {
        Height = height;
        textBox?.setHeight(height);
    }

    /// <summary>Height.</summary>
    public string? Height { get; private set; }
}
