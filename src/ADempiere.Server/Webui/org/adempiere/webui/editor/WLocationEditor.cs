using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WLocationEditor</c> (262 J, partial): the location field editor.</summary>
public class WLocationEditor : WEditor
{
    private object? value;
    private MLocation? location;

    /// <summary>The location box component (Java getComponent).</summary>
    public Component.Locationbox? component { get; private set; }

    /// <summary>Java <c>WLocationEditor(GridField)</c>.</summary>
    public WLocationEditor(GridField GridField) : base(GridField)
    {
        component = new Component.Locationbox();
    }

    /// <summary>Java <c>WLocationEditor(String columnName, boolean mandatory, boolean readOnly, boolean updateable,
    /// MLocationLookup lookup)</c>: the form-field constructor (no grid field). The lookup is accepted for signature
    /// compatibility; the ported location box loads the MLocation on setValue.</summary>
    public WLocationEditor(string? columnName, bool mandatory, bool readOnly, bool updateable,
        Compiere.Model.Lookup.Lookup? lookup)
        : base(new Component.Locationbox(), columnName, null, null, mandatory, readOnly, updateable)
    {
        component = (Component.Locationbox?)m_component ?? new Component.Locationbox();
        _ = lookup;
    }

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent()?.Text ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the C_Location_ID of the loaded MLocation, null when none.</summary>
    public override object? getValue() => location is null ? null : location.C_Location_ID;

    /// <summary>Java <c>setValue(Object)</c>: loads the MLocation and shows its display text.</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        if (newValue == null)
        {
            location = null;
            if (getComponent() is not null)
            {
                getComponent()!.Text = null;
            }
        }
        else
        {
            var locationId = Convert.ToInt32(newValue);
            location = new MLocation(Compiere.Util.Env.GetCtx(), locationId, null);
            if (getComponent() is not null)
            {
                getComponent()!.Text = location.ToString();
            }
        }
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Locationbox? getComponent() => component;

    /// <summary>Java <c>getC_Location_ID()</c>: 0 when no location is loaded.</summary>
    public int getC_Location_ID() => location is null ? 0 : location.C_Location_ID;

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isReadWrite()</c>: getComponent().isEnabled().</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean readWrite)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: sets the value when the field property changed.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == GridField.PROPERTY)
        {
            setValue(value);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: the ZK button events (bUrl / bRouteUrl) open the map URL; the ZK Event
    /// type is not ported.</summary>
    public override void onEvent(object? evt)
    {
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: CHANGE_LOG_EVENT opens the record info.</summary>
    public void onMenu(org.adempiere.webui.@event.ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }
}
