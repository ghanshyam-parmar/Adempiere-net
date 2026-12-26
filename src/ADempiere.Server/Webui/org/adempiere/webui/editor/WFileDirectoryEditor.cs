using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WFileDirectoryEditor</c> (122 J, partial): file directory editor.</summary>
public class WFileDirectoryEditor : WEditor
{
    private object? value = null;

    /// <summary>The FilenameBox component (Java getComponent).</summary>
    public Component.FilenameBox? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WFileDirectoryEditor(GridField GridField) : base(GridField)
    {
        component = new Component.FilenameBox();
    }

    /// <summary>The old value (Java oldValue String).</summary>
    private string? oldValue;

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent()?.getText() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the component text.</summary>
    public override object? getValue() => getComponent()?.getText();

    /// <summary>Java <c>setValue(Object)</c>: null -> clear; else oldValue = String.valueOf(value) and setText.</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        if (newValue is null)
        {
            oldValue = null;
            getComponent()?.setText(string.Empty);
        }
        else
        {
            oldValue = newValue.ToString();
            getComponent()?.setText(oldValue);
        }
    }

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.FilenameBox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>onEvent(Event)</c> (the ZK event type is not ported; the listener bodies are substituted by the
    /// component's public API).</summary>
    public override void onEvent(object? eventArg)
    {
    }
}

