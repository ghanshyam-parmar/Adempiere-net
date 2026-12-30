using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WTableDirEditor</c> (470 J, partial): the table-direct lookup editor.</summary>
public class WTableDirEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (ON_SELECT).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onSelect"];

    private object? value;

    /// <summary>The combobox component (Java getComponent).</summary>
    public Component.Combobox component { get; private set; } = new();

    /// <summary>Java <c>WTableDirEditor(GridField)</c>.</summary>
    public WTableDirEditor(GridField GridField) : base(GridField)
    {
        popupMenu = new WEditorPopupMenu(true, true, false);
    }

    /// <summary>Java <c>WTableDirEditor(String columnName, boolean mandatory, boolean readonly, boolean updateable,
    /// Lookup lookup)</c>: a table-direct editor for a form field without a grid field.</summary>
    public WTableDirEditor(string? columnName, bool mandatory, bool readOnly, bool updateable,
        Compiere.Model.Lookup.Lookup? lookup) : base(null)
    {
        m_lookup = lookup;
        popupMenu = new WEditorPopupMenu(true, true, false);
        setColumnName(columnName);
        setMandatory(mandatory);
        setReadWrite(!readOnly && updateable);
        //	Java init(): always need the empty item and the lookup list for the combobox; a read-write lookup is refreshed.
        if (lookup is not null)
        {
            lookup.SetMandatory(false);
            if (isReadWrite())
            {
                _ = lookup.Refresh();
            }

            refreshList();
        }
    }

    /// <summary>Java <c>WTableDirEditor(Lookup lookup, String label, String description, boolean mandatory,
    /// boolean readonly, boolean updateable)</c>: constructor for use if a grid field is unavailable; the label is the
    /// column name (the editor's label component is built by the base WEditor form constructor).</summary>
    public WTableDirEditor(Compiere.Model.Lookup.Lookup lookup, string? label, string? description, bool mandatory,
        bool readOnly, bool updateable)
        : base(new Component.Combobox(), lookup?.GetColumnName(), label, description, mandatory, readOnly, updateable)
    {
        if (lookup is null)
        {
            throw new ArgumentException("Lookup cannot be null");
        }

        //	The base WEditor form constructor stores the component passed to it (m_component); keep the typed property
        //	pointing at that same component so getComponent()/setValue() work on the Form-created combobox.
        component = (Component.Combobox?)m_component ?? new Component.Combobox();
        m_lookup = lookup;
        popupMenu = new WEditorPopupMenu(true, true, false);
    }

    /// <summary>The previous value (Java oldValue).</summary>
    private object? oldValue;

    /// <summary>The "old value" of the field (Java m_oldValue).</summary>
    private object? m_oldValue;

    /// <summary>The popup menu (Java popupMenu).</summary>
    private WEditorPopupMenu? popupMenu;

    /// <summary>The lookup of the grid field (Java lookup).</summary>
    private Compiere.Model.Lookup.Lookup? lookup => gridField?.GetLookup() ?? m_lookup;

    /// <summary>The lookup of a form editor without a grid field (Java ctor lookup).</summary>
    private readonly Compiere.Model.Lookup.Lookup? m_lookup;

    /// <summary>Java <c>getDisplay()</c>: the selected item label.</summary>
    public override string getDisplay() => getComponent().getSelectedItem()?.Label ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: the selected item value, null when it is -1.</summary>
    public override object? getValue()
    {
        var retVal = getComponent().getSelectedItem()?.Value;
        if (retVal is int intValue && intValue == -1)
        {
            retVal = null;
        }

        return retVal;
    }

    /// <summary>Java <c>setValue(Object)</c>: select the value, refreshing the list when it is not shown.</summary>
    public override void setValue(object? newValue)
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
                refreshList();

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
    public override Component.Combobox getComponent() => component;

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>dynamicDisplay()</c>: refresh when the lookup is not validated or not loaded.</summary>
    public override void dynamicDisplay()
    {
        if (lookup is not null && (!lookup.IsValidated() || !lookup.IsLoaded()))
        {
            actionRefresh();
        }
    }

    /// <summary>Java <c>refreshList()</c>: rebuild the combobox items from the lookup (KeyNamePair / ValueNamePair).</summary>
    private void refreshList()
    {
        if (getComponent().getItemCount() > 0)
        {
            getComponent().removeAllItems();
        }

        var lookup = this.lookup;
        if (lookup is null)
        {
            return;
        }

        if (isReadWrite())
        {
            var size = lookup.GetSize();
            var found = false;
            for (var i = 0; i < size; i++)
            {
                var obj = lookup.GetElementAt(i);
                if (obj is Compiere.Util.KeyNamePair keyPair)
                {
                    getComponent().appendItem(keyPair.Name, keyPair.Key);
                    if (!found && oldValue is int oldInt && keyPair.Key == oldInt)
                    {
                        found = true;
                    }
                }
                else if (obj is Compiere.Util.ValueNamePair valuePair)
                {
                    getComponent().appendItem(valuePair.Name, valuePair.Value);
                    if (!found && oldValue is not null && valuePair.Value == oldValue.ToString())
                    {
                        found = true;
                    }
                }
            }

            if (!found && oldValue is not null)
            {
                var pair = lookup.GetDirect(oldValue, false, false);
                if (pair is Compiere.Util.KeyNamePair keyPair2)
                {
                    getComponent().appendItem(keyPair2.Name, keyPair2.Key);
                }
                else if (pair is Compiere.Util.ValueNamePair valuePair2)
                {
                    getComponent().appendItem(valuePair2.Name, valuePair2.Value);
                }
            }
        }
        else
        {
            var pair = lookup.GetDirect(oldValue, false, false);
            if (pair is Compiere.Util.KeyNamePair keyPair)
            {
                getComponent().appendItem(keyPair.Name, keyPair.Key);
            }
            else if (pair is Compiere.Util.ValueNamePair valuePair)
            {
                getComponent().appendItem(valuePair.Name, valuePair.Value);
            }
        }
    }

    /// <summary>Java <c>actionRefresh()</c>: refresh the lookup, the list, and re-select the current value.</summary>
    public void actionRefresh()
    {
        var lookup = this.lookup;
        if (lookup is null)
        {
            return;
        }

        var curValue = getValue();
        if (isReadWrite())
        {
            lookup.Refresh();
        }

        refreshList();
        if (curValue is not null)
        {
            setValue(curValue);
        }
    }

    /// <summary>Java <c>contentsChanged(ListDataEvent)</c>.</summary>
    public void contentsChanged(object? e) => refreshList();

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent().isEnabled();

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent().setEnabled(readWrite);

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public override void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public override object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged()</c>: null and " " are equivalent (as in Java).</summary>
    public override bool hasChanged()
    {
        var current = getValue();
        if (current is not null)
        {
            if (m_oldValue is not null)
            {
                return !m_oldValue.Equals(current);
            }

            return current.ToString() != " ";
        }

        if (m_oldValue is not null)
        {
            return m_oldValue.ToString() != " ";
        }

        return false;
    }

    /// <summary>Java <c>actionZoom()</c>: AEnv.actionZoom(lookup, getValue()).</summary>
    public void actionZoom() => org.adempiere.webui.apps.AEnv.actionZoom(lookup, getValue());

    /// <summary>Java <c>intervalAdded(ListDataEvent e)</c> - empty in Java.</summary>
    public void intervalAdded(object? e)
    {
    }

    /// <summary>Java <c>intervalRemoved(ListDataEvent e)</c> - empty in Java.</summary>
    public void intervalRemoved(object? e)
    {
    }

    /// <summary>Java <c>onEvent(Event event)</c>: onSelect fires the value change event when the value changed
    /// (the ZK Event type is not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: requery / zoom / value preference / change log actions.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        var contextEvent = evt.getContextEvent();
        if (WEditorPopupMenu.REQUERY_EVENT.Equals(contextEvent))
        {
            actionRefresh();
        }
        else if (WEditorPopupMenu.ZOOM_EVENT.Equals(contextEvent))
        {
            actionZoom();
        }
        else if (WEditorPopupMenu.PREFERENCE_EVENT.Equals(contextEvent))
        {
            ValuePreference.start(getGridField(), getValue());
        }
        else if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(contextEvent))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: a "FieldValue" change sets the value.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == "FieldValue")
        {
            setValue(getValue());
        }
    }
}
