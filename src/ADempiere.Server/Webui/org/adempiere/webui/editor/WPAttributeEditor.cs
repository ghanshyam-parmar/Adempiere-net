using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WPAttributeEditor</c> (457 J, partial): the product-attribute lookup editor.</summary>
public class WPAttributeEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (Events.ON_CLICK, ON_CHANGE, ON_OK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java NO_INSTANCE (Integer 0).</summary>
    private static readonly int NO_INSTANCE = 0;

    private object? value;
    private object? oldValue;
    private string? attributeWhere = null;

    /// <summary>The attribute lookup (Java attributeLookup: MPAttributeLookup).</summary>
    private Compiere.Model.Lookup.MPAttributeLookup? attributeLookup;

    /// <summary>The PAttributebox component (Java getComponent).</summary>
    public Component.PAttributebox component { get; } = new();

    /// <summary>Java <c>WPAttributeEditor(GridTab, GridField)</c>.</summary>
    public WPAttributeEditor(GridTab gridTab, GridField GridField) : base(GridField)
    {
        attributeLookup = new Compiere.Model.Lookup.MPAttributeLookup(Compiere.Util.Env.GetCtx(), GridField?.GetWindowNo() ?? 0);
    }

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.PAttributebox getComponent() => component;

    /// <summary>Java <c>setValue(Object)</c>: null/NO_INSTANCE clears, same value ignored, else display + attributeWhere EXISTS clause.</summary>
    public override void setValue(object? newValue)
    {
        if (newValue is null || (newValue is int i && i == NO_INSTANCE))
        {
            getComponent().setText(string.Empty);
            value = newValue;
            attributeWhere = string.Empty;
            return;
        }

        //	The same
        if (Equals(newValue, value))
        {
            return;
        }

        value = newValue;
        getComponent().setText(attributeLookup?.GetDisplay(newValue));
        attributeWhere = "EXISTS (SELECT * FROM M_Storage s WHERE s.M_AttributeSetInstance_ID=" + newValue
            + " AND s.M_Product_ID=p.M_Product_ID)";
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent().getText() ?? string.Empty;

    /// <summary>Java <c>getAttributeWhere()</c>.</summary>
    public string? getAttributeWhere() => attributeWhere;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>actionZoom()</c>.</summary>
    public void actionZoom()
    {
    }

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public override void set_oldValue() => oldValue = value;

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public override object? get_oldValue() => oldValue;

    /// <summary>Java <c>hasChanged()</c>.</summary>
    public override bool hasChanged() => !Equals(oldValue, value);

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent().isEnabled();

    /// <summary>Java <c>setReadWrite(boolean)</c>: sets the component enabled state.</summary>
    public override void setReadWrite(bool readWrite) => getComponent().setEnabled(readWrite);

    /// <summary>Java <c>onEvent(Event event)</c>: opens the attribute instance dialog (the ZK Event type is not ported).</summary>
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


