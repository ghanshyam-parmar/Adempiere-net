using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTableDirEditor</c> (470 J, partial): the table-direct lookup editor.</summary>
public class WTableDirEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (ON_SELECT).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onSelect"];

    private object? value;

    /// <summary>The combobox component (Java getComponent).</summary>
    public Component.Combobox component { get; } = new();

    /// <summary>Java <c>WTableDirEditor(GridField)</c>.</summary>
    public WTableDirEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>The previous value (Java oldValue).</summary>
    private object? oldValue;

    /// <summary>The lookup of the grid field (Java lookup).</summary>
    private Compiere.Model.Lookup.Lookup? lookup => gridField?.GetLookup();

    /// <summary>Java <c>getDisplay()</c>: the selected item label.</summary>
    public string getDisplay() => getComponent().getSelectedItem()?.Label ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the selected item value, null when it is -1.</summary>
    public object? getValue()
    {
        var retVal = getComponent().getSelectedItem()?.Value;
        if (retVal is int intValue && intValue == -1)
        {
            retVal = null;
        }

        return retVal;
    }

    /// <summary>Java <c>setValue(Object)</c>: select the value, refreshing the list when it is not shown.</summary>
    public void setValue(object? newValue)
    {
        value = newValue;
        if (newValue is not null and (int or string or DateTime))
        {
            getComponent().setValue(newValue);
            if (!getComponent().isSelected(newValue))
            {
                if (isReadWrite() && lookup is not null)
                {
                    lookup.Refresh();
                }

                var curValue = oldValue;
                oldValue = newValue;
                dynamicDisplay();

                //	still not in list, reset to zero
                if (!getComponent().isSelected(newValue) && gridField is not null)
                {
                    if (newValue is int && gridField.GetDisplayType() != Compiere.Util.DisplayType.ID)
                    {
                        getComponent().setValue(null);
                        oldValue = null;
                    }
                }
            }
            else
            {
                oldValue = newValue;
            }
        }
        else
        {
            getComponent().setValue(null);
            oldValue = newValue;
        }
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public Component.Combobox getComponent() => component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>dynamicDisplay()</c>: rebuild the combobox items from the lookup's data.</summary>
    public override void dynamicDisplay()
    {
        getComponent().removeAllItems();
        var lookup = this.lookup;
        if (lookup is null)
        {
            return;
        }

        foreach (var pair in lookup.GetData(true, false, true, false))
        {
            if (pair is Compiere.Util.NamePair namePair)
            {
                getComponent().appendItem(namePair.Name, namePair.GetID());
            }
        }

        if (value is not null)
        {
            getComponent().setValue(value);
        }
    }

    /// <summary>Java <c>actionZoom()</c>: AEnv.actionZoom(lookup, getValue()).</summary>
    public void actionZoom() => org.adempiere.webui.apps.AEnv.actionZoom(lookup, getValue());
}


