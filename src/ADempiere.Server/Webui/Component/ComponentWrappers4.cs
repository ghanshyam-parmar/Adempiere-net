namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.Button</c> (74 J): a ZK Button with Name and Enabled helpers.</summary>
public class Button
{
    /// <summary>The label (Java super(label)).</summary>
    public string? Label { get; set; }

    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Java <c>Button()</c>.</summary>
    public Button()
    {
    }

    /// <summary>Java <c>Button(String label)</c>.</summary>
    public Button(string label) => Label = label;

    /// <summary>Java <c>setName</c>.</summary>
    public void SetName(string? name) => Name = name;

    /// <summary>Java <c>getName</c>.</summary>
    public string? GetName() => Name;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;
}

/// <summary>Port of <c>org.adempiere.webui.component.ToolBarButton</c> (84 J): the toolbar button with the disableFilter/depressed sclass logic.</summary>
public class ToolBarButton : ISclassComponent
{
    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The label.</summary>
    public string? Label { get; set; }

    /// <summary>Disabled (Java setDisabled).</summary>
    public bool Disabled { get; set; }

    /// <summary>Pressed (Java setPressed).</summary>
    public bool Pressed { get; set; }

    private string? sclass;

    /// <inheritdoc />
    public string? GetSclass() => sclass;

    /// <inheritdoc />
    public void SetSclass(string? value) => sclass = value;

    /// <summary>Java <c>setDisabled</c>: adds/removes the disableFilter class.</summary>
    public void SetDisabled(bool disabled)
    {
        Disabled = disabled;
        if (disabled)
        {
            LayoutUtils.AddSclass("disableFilter", this);
        }
        else if (sclass is not null && sclass.Contains("disableFilter", StringComparison.Ordinal))
        {
            sclass = sclass.Replace("disableFilter", string.Empty);
        }
    }

    /// <summary>Java <c>isDisabled</c>.</summary>
    public bool IsDisabled() => Disabled;

    /// <summary>Java <c>setPressed</c>: adds/removes the depressed class when not disabled.</summary>
    public void SetPressed(bool pressed)
    {
        Pressed = pressed;
        if (!IsDisabled())
        {
            if (pressed)
            {
                LayoutUtils.AddSclass("depressed", this);
            }
            else if (sclass is not null)
            {
                sclass = sclass.Replace("depressed", string.Empty);
            }
        }
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.Label</c> (122 J): value (strips '&amp;'), mandatory flag, mandatory-field-label class.</summary>
public class Label : ISclassComponent
{
    /// <summary>The value (Java getValue).</summary>
    public string? Value { get; set; }

    /// <summary>Mandatory (Java isMandatory).</summary>
    public bool Mandatory { get; private set; }

    /// <summary>The mandatory decorator (component/descriptor).</summary>
    public object? Decorator { get; private set; }

    private string? sclass;

    /// <inheritdoc />
    public string? GetSclass() => sclass;

    /// <inheritdoc />
    public void SetSclass(string? value) => sclass = value;

    /// <summary>Java <c>Label()</c>.</summary>
    public Label()
    {
    }

    /// <summary>Java <c>Label(String value)</c>: '&amp;' removed.</summary>
    public Label(string? value) => Value = value?.Replace("&", string.Empty);

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => Mandatory;

    /// <summary>Java <c>setMandatory</c>: sets the mandatory-field-label class.</summary>
    public void SetMandatory(bool mandatory)
    {
        Mandatory = mandatory;
        if (mandatory)
        {
            sclass = "mandatory-field-label";
        }
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.Checkbox</c> (124 J): enabled/text (strips '&amp;')/selected helpers.</summary>
public class Checkbox
{
    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The text.</summary>
    public string? Text { get; set; }

    /// <summary>Selected (Java isSelected -> isChecked).</summary>
    public bool Selected { get; set; }

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setText</c>: '&amp;' removed.</summary>
    public void SetText(string? label) => Text = label?.Replace("&", string.Empty);

    /// <summary>Java <c>isSelected</c>.</summary>
    public bool IsSelected() => Selected;

    /// <summary>Java <c>setSelected</c>.</summary>
    public void SetSelected(bool selected) => Selected = selected;
}

/// <summary>Port of <c>org.adempiere.webui.component.Combobox</c> (138 J): enabled flag, appendItem, removeAllItems.</summary>
public class Combobox
{
    private readonly List<ComboItem> items = [];

    /// <summary>Enabled (Java setEnabled -> setDisabled(!enabled)).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The items (Java getItems).</summary>
    public IReadOnlyList<ComboItem> Items => items;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>appendItem(String label)</c>: a ComboItem with the label, parent this.</summary>
    public ComboItem AppendItem(string label)
    {
        var item = new ComboItem(label);
        items.Add(item);
        return item;
    }

    /// <summary>Java <c>removeAllItems</c>.</summary>
    public void RemoveAllItems()
    {
        for (var i = items.Count - 1; i >= 0; i--)
        {
            items.RemoveAt(i);
        }
    }

    /// <summary>Java <c>getItemCount</c>.</summary>
    public int GetItemCount() => items.Count;
}
