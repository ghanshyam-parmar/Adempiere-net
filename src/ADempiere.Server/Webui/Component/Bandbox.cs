namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Bandbox</c> (42 J): the enabled flag (setDisabled(!enabled)).</summary>
public class Bandbox
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;
}
