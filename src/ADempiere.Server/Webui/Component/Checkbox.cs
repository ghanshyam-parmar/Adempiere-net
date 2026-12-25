namespace org.adempiere.webui.component;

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
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setText</c>: '&amp;' removed.</summary>
    public void setText(string? label) => Text = label?.Replace("&", string.Empty);

    /// <summary>Checked state (Java isChecked/setChecked).</summary>
    public bool Checked { get; set; }

    /// <summary>Java <c>isChecked()</c>.</summary>
    public bool isChecked() => Checked;

    /// <summary>Java <c>setChecked(boolean)</c>.</summary>
    public void setChecked(bool value) => Checked = value;

    /// <summary>Java <c>isSelected</c>.</summary>
    public bool isSelected() => Selected;

    /// <summary>Java <c>setSelected</c>.</summary>
    public void SetSelected(bool selected) => Selected = selected;
}
