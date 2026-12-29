namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zk.ui.event.Keylistener</c> stand-in: the control-key filter and the last key code.
/// </summary>
public class Keylistener : HtmlBasedComponent
{
    /// <summary>The control-key filter (Java <c>getCtrlKeys()</c>/<c>setCtrlKeys(String)</c>).</summary>
    public string? CtrlKeys { get; private set; }

    /// <summary>Java ZK <c>setCtrlKeys(String)</c>.</summary>
    public void setCtrlKeys(string? ctrlKeys) => CtrlKeys = ctrlKeys;

    /// <summary>Java ZK <c>getCtrlKeys()</c>.</summary>
    public string? getCtrlKeys() => CtrlKeys;

    /// <summary>The key code of the last key event (Java <c>KeyEvent.getKeyCode()</c>).</summary>
    public int KeyCode { get; private set; }

    /// <summary>Java <c>KeyEvent.getKeyCode()</c>.</summary>
    public int getKeyCode() => KeyCode;

    /// <summary>Records the key code of a key event (port-only dispatch helper).</summary>
    public void setKeyCode(int keyCode) => KeyCode = keyCode;

    /// <summary>Auto-blur after a key event (Java ZK <c>isAutoBlur()</c>/<c>setAutoBlur(boolean)</c>).</summary>
    public bool AutoBlur { get; private set; } = true;

    /// <summary>Java ZK <c>setAutoBlur(boolean)</c>.</summary>
    public void setAutoBlur(bool autoBlur) => AutoBlur = autoBlur;

    /// <summary>Java ZK <c>isAutoBlur()</c>.</summary>
    public bool isAutoBlur() => AutoBlur;
}
