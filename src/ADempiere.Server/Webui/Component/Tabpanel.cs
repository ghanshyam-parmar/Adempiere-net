namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanel</c> (89 J): enabled, tabLevel, onClose + handler.</summary>
public class Tabpanel
{
    /// <summary>Enabled.</summary>
    public bool Enabled { get; private set; }

    /// <summary>Tab level.</summary>
    public int TabLevel { get; private set; }

    /// <summary>The on-close handler action (Java ITabOnCloseHandler).</summary>
    public Action? OnCloseHandler { get; set; }

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool IsEnabled() => Enabled;

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void SetEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>getTabLevel</c>.</summary>
    public int GetTabLevel() => TabLevel;

    /// <summary>Java <c>setTabLevel</c>.</summary>
    public void SetTabLevel(int l) => TabLevel = l;

    /// <summary>Java <c>onClose()</c>: calls the handler.</summary>
    public void OnClose() => OnCloseHandler?.Invoke();

    /// <summary>Java <c>setOnCloseHandler(ITabOnCloseHandler)</c>.</summary>
    public void SetOnCloseHandler(Action handler) => OnCloseHandler = handler;
}
