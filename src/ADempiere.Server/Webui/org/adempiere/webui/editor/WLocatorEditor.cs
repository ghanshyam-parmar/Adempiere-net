using Component = org.adempiere.webui.component;
using Compiere.Model;
using org.adempiere.webui.@event;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WLocatorEditor</c> (526 J, partial): the locator lookup editor.</summary>
public class WLocatorEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (Events.ON_CLICK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    private object? value;

    /// <summary>The old value (Java oldValue).</summary>
    private object? oldValue;

    /// <summary>The locator lookup (Java m_mLocator: MLocatorLookup).</summary>
    private Compiere.Model.Lookup.MLocatorLookup? m_mLocator;

    /// <summary>The window number (Java m_WindowNo).</summary>
    private int m_WindowNo;

    /// <summary>Java popupMenu (WEditorPopupMenu).</summary>
    public WEditorPopupMenu? popupMenu { get; set; }

    /// <summary>The editor box component (Java component).</summary>
    private Component.EditorBox? component;

    /// <summary>Java <c>WLocatorEditor()</c>.</summary>
    public WLocatorEditor() : base(null)
    {
    }

    /// <summary>Java <c>WLocatorEditor(GridField)</c>.</summary>
    public WLocatorEditor(GridField GridField) : base(GridField)
    {
        component = new Component.EditorBox();
        m_WindowNo = GridField?.GetWindowNo() ?? 0;
        m_mLocator = GridField?.GetLookup() as Compiere.Model.Lookup.MLocatorLookup
            ?? new Compiere.Model.Lookup.MLocatorLookup(Compiere.Util.Env.GetCtx(), m_WindowNo);
        component.setButtonImage("/images/Locator10.png");
        setDefault_Locator_ID();
    }

    /// <summary>Java <c>WLocatorEditor(String columnName, boolean mandatory, boolean readonly, boolean updateable, MLocatorLookup lookup, int windowNo)</c>: the locator editor for a form field without a GridField.</summary>
    public WLocatorEditor(string columnName, bool mandatory, bool readOnly, bool updateable,
        Compiere.Model.Lookup.MLocatorLookup? lookup, int windowNo) : base(null)
    {
        component = new Component.EditorBox();
        m_WindowNo = windowNo;
        m_mLocator = lookup ?? new Compiere.Model.Lookup.MLocatorLookup(Compiere.Util.Env.GetCtx(), windowNo);
        component.setButtonImage("/images/Locator10.png");
        setColumnName(columnName);
        setMandatory(mandatory);
        setReadWrite(!readOnly && updateable);
        setDefault_Locator_ID();
    }

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent()?.getText() ?? string.Empty;

    /// <summary>Java <c>getValue()</c>: null while getM_Locator_ID() == 0.</summary>
    public override object? getValue() => getM_Locator_ID() == 0 ? null : value;

    /// <summary>Java <c>setValue(Object)</c>.</summary>
    public override void setValue(object? newValue) => setValue(newValue, false);

    /// <summary>Java <c>setValue(Object value, boolean fire)</c>: validate via the locator lookup, show the display text.</summary>
    private void setValue(object? newValue, bool fire)
    {
        if (newValue is not null && m_mLocator is not null)
        {
            m_mLocator.SetOnly_Warehouse_ID(getOnly_Warehouse_ID());
            m_mLocator.SetOnly_Product_ID(getOnly_Product_ID());

            if (!m_mLocator.IsValid(newValue))
            {
                newValue = null;
                gridField?.SetValue(null, false);
            }
        }

        oldValue = value;
        value = newValue;
        getComponent()?.setText(m_mLocator?.GetDisplay(newValue));
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.EditorBox? getComponent() => component;

    /// <summary>Java <c>isReadWrite()</c>: the component's enabled state.</summary>
    public override bool isReadWrite() => getComponent()?.isEnabled() ?? true;

    /// <summary>Java <c>setReadWrite(boolean)</c>.</summary>
    public override void setReadWrite(bool readWrite) => getComponent()?.setEnabled(readWrite);

    /// <summary>Java <c>getM_Locator_ID()</c>: the value when it is an Integer, else 0.</summary>
    public int getM_Locator_ID() => value is int id ? id : 0;

    /// <summary>Java <c>getOnly_Warehouse_ID()</c>: the window context M_Warehouse_ID restriction.</summary>
    private int getOnly_Warehouse_ID()
    {
        var onlyWarehouse = Compiere.Util.Env.GetContext(Compiere.Util.Env.GetCtx(), m_WindowNo, "M_Warehouse_ID", true);
        return int.TryParse(onlyWarehouse, out var id) ? id : 0;
    }

    /// <summary>Java <c>getOnly_Product_ID()</c>: no restriction for PO; else the window context M_Product_ID.</summary>
    private int getOnly_Product_ID()
    {
        if (Compiere.Util.Env.GetContext(Compiere.Util.Env.GetCtx(), m_WindowNo, "IsSOTrx") != "Y")
        {
            return 0; //	No product restrictions for PO
        }

        var onlyProduct = Compiere.Util.Env.GetContext(Compiere.Util.Env.GetCtx(), m_WindowNo, "M_Product_ID", true);
        return int.TryParse(onlyProduct, out var id) ? id : 0;
    }

    /// <summary>Java <c>setDefault_Locator_ID()</c>: mandatory + warehouse restriction -> the warehouse's default locator.</summary>
    private void setDefault_Locator_ID()
    {
        if (!isMandatory() || m_mLocator is null)
        {
            return;
        }

        var mWarehouseId = getOnly_Warehouse_ID();
        if (mWarehouseId <= 0)
        {
            return;
        }

        var warehouse = MWarehouse.Get(Compiere.Util.Env.GetCtx(), mWarehouseId);
        if (warehouse is null || warehouse.GetID() <= 0)
        {
            return;
        }

        var locator = warehouse.GetDefaultLocator();
        if (locator is null || locator.GetID() <= 0)
        {
            return;
        }

        setValue(locator.GetID());
    }

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>actionRefresh()</c>: refreshes the locator lookup when writable and re-sets the current value.</summary>
    public void actionRefresh()
    {
        if (m_mLocator != null)
        {
            var curValue = getValue();
            if (isReadWrite())
            {
                m_mLocator.Refresh();
            }

            if (curValue != null)
            {
                setValue(curValue);
            }
        }
    }

    /// <summary>Java <c>actionZoom()</c>: zooms to the M_Locator record (Warehouse &amp; Locators window 139).</summary>
    public void actionZoom()
    {
        const int adWindowId = 139;
        var zoomQuery = new MQuery();
        zoomQuery.AddRestriction("M_Locator_ID", MQuery.EQUAL, getValue());
        zoomQuery.SetRecordCount(1);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, zoomQuery);
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: requery / zoom / change log.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.REQUERY_EVENT.Equals(evt.getContextEvent()))
        {
            actionRefresh();
        }
        else if (WEditorPopupMenu.ZOOM_EVENT.Equals(evt.getContextEvent()))
        {
            actionZoom();
        }
        else if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            _ = new org.adempiere.webui.window.WRecordInfo(gridField);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: opens the locator dialog on click (the ZK event and dialog are not ported).</summary>
    public override void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: a GridField property change sets the value.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == GridField.PROPERTY)
        {
            setValue(getValue());
        }
    }

    /// <summary>Java <c>setField(GridField mField)</c> - empty in Java.</summary>
    public void setField(GridField? mField)
    {
    }
}


