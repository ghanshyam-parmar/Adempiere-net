using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WUrlEditor</c> (173 J, partial): URL editor.</summary>
public class WUrlEditor : WEditor
{
    private object? value = null;

    /// <summary>The Urlbox component (Java getComponent).</summary>
    public Component.Urlbox? component { get; private set; }

    /// <summary>Java ctor.</summary>
    public WUrlEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Urlbox();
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
    public override Component.Urlbox? getComponent() => component;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>onEvent(Event event)</c>: opens the URL on click (the ZK Event type is not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: change log action.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }
}

