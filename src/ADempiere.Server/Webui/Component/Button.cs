namespace org.adempiere.webui.component;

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
    public void setName(string? name) => Name = name;

    /// <summary>Java <c>getName</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;
}
