namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanel</c> (89 J): enabled, tabLevel, onClose + handler.</summary>
public class Tabpanel
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; private set; }

    /// <summary>Tab level.</summary>
    public int tabLevel { get; private set; }

    /// <summary>The on-close handler action (Java ITabOnCloseHandler).</summary>
    public Action? onCloseHandler { get; set; }

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>getTabLevel</c>.</summary>
    public int getTabLevel() => tabLevel;

    /// <summary>Java <c>setTabLevel</c>.</summary>
    public void setTabLevel(int l) => tabLevel = l;

    /// <summary>Java <c>onClose()</c>: calls the handler.</summary>
    public void onClose() => onCloseHandler?.Invoke();

    /// <summary>Java <c>setOnCloseHandler(ITabOnCloseHandler)</c>.</summary>
    public void setOnCloseHandler(Action handler) => onCloseHandler = handler;
}
