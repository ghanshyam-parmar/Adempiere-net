namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>Menupopup</c> component (org.zkoss.zul.Menupopup) as used by the ported zkwebui classes (the
/// tree drop menu, the tab close menu): it carries the appended menu items, the page and the opened target (the ZK
/// client popup positioning is not ported).
/// </summary>
public class Menupopup : HtmlBasedComponent
{
    /// <summary>The component opened the popup (Java <c>open(Component)</c> target).</summary>
    public object? OpenTarget { get; private set; }

    /// <summary>Java ZK <c>open(Component target)</c>: records the target the popup was opened on.</summary>
    public void open(object? target) => OpenTarget = target;

    /// <summary>The open position (Java ZK <c>open(Component, String position)</c>: "after_pointer", "overlap", ...).</summary>
    public string? Position { get; private set; }

    /// <summary>Java ZK <c>open(Component target, String position)</c>.</summary>
    public void open(object? target, string? position)
    {
        OpenTarget = target;
        Position = position;
    }

    /// <summary>Whether the popup was opened (port-only).</summary>
    public bool Opened { get; private set; }
}
