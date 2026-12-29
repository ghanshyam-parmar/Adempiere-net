using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Lookup;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.window;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WLocatorEditor</c> (Java 508 lines): the locator lookup editor. It renders an
/// EditorBox with the locator button and popup menu (requery/zoom/change-log), validates values through the
/// MLocatorLookup with the warehouse/product restrictions taken from the window context, sets the warehouse default
/// locator when mandatory, and on click resolves a typed locator value by SQL (actionText: UPPER(Value) LIKE ...,
/// restricted by warehouse and by product default/product/storage locators, with role access SQL) or opens the
/// WLocatorDialog, firing the value change with the old/new value; requery/zoom/change-log actions and the
/// property-change listener are implemented as in Java.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>WEditor</c> → the ported <see cref="WEditor"/> (the Java <c>super(new EditorBox(), ...)</c> constructors are
/// reproduced with the ported 7-argument constructor / the grid-field constructor plus <c>setComponent(component)</c>).
/// </item>
/// <item><c>ValueChangeEvent(source, propertyName, oldValue, newValue)</c> (Java order) → the ported
/// <see cref="ValueChangeEvent"/> constructor (source, propertyName, newValue, oldValue), so the calls pass
/// <c>value</c> then <c>oldValue</c>.</item>
/// <item><c>gridField.setValue(null, false)</c> → <see cref="GridField.SetValue(object?, bool)"/> with false.</item>
/// <item><c>DB.prepareStatement(finalSql, null)</c> + <c>setInt</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// with the positional parameter list built in the same order; the <c>ResultSet</c> reads one row and then a second
/// (<c>M_Locator_ID</c> reset to 0 when more than one row matches).</item>
/// <item><c>MTable.get(Env.getCtx(), MLocator.Table_ID).getAD_Window_ID()</c> → the ported
/// <see cref="MTable.Get"/> and <see cref="PO.Get_ValueAsInt"/> of the model's <c>AD_Window_ID</c> column (the ported
/// <see cref="MTable"/> does not expose a typed <c>AD_Window_ID</c> property); fallback 139 (Warehouse &amp; Locators).
/// </item>
/// <item><c>MWarehouse.get</c>/<c>wh.getDefaultLocator()</c> → the ported <see cref="MWarehouse.Get"/> /
/// <see cref="MWarehouse.GetDefaultLocator"/>; <c>get_ID()</c> → <see cref="PO.GetID"/>.</item>
/// <item><c>WLocatorDialog(title, lookup, M_Locator_ID, mandatory, only_Warehouse_ID, windowNo)</c> → the ported
/// <see cref="WLocatorDialog"/>; <c>ld.setVisible(true)</c> + <c>AEnv.showWindow(ld)</c> → the ported
/// <see cref="Component.Window.setVisible(bool)"/> + <see cref="AEnv.showWindow(object?)"/>; <c>ld.getValue()</c> →
/// <see cref="WLocatorDialog.getValue"/> (int?).</item>
/// <item><c>propertyChange(PropertyChangeEvent evt)</c>: Java takes <c>evt.getNewValue()</c>; the ported
/// <see cref="WEditor.propertyChange"/> only knows <see cref="System.ComponentModel.PropertyChangedEventArgs"/>
/// (which carries no new value), so the override accepts both: a <see cref="Compiere.Util.PropertyChangeEvent"/> with
/// PropertyName == GridField.PROPERTY sets the event's new value; the ported base event keeps its no-op path.</item>
/// <item><c>event.getName()/getTarget()</c> → a <see cref="ZkEvent"/> (name "onClick", target the EditorBox or the
/// button) or the raw target; <c>actionText</c> is called when the target is the component itself.</item>
/// </list>
/// </remarks>
public class WLocatorEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (Events.ON_CLICK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick"];

    private static readonly CLogger log = CLogger.GetCLogger(typeof(WLocatorEditor));

    private MLocatorLookup? m_mLocator;

    private object? m_value;

    /// <summary>The old value (Java oldValue).</summary>
    private object? oldValue;

    /// <summary>The window number (Java m_WindowNo).</summary>
    private int m_WindowNo;

    /// <summary>Java popupMenu (WEditorPopupMenu).</summary>
    public WEditorPopupMenu? popupMenu { get; set; }

    /// <summary>The editor box component (Java component).</summary>
    private Component.EditorBox component = new();

    /// <summary>Java <c>WLocatorEditor()</c> (IDE constructor): delegates to the 6-argument constructor with
    /// "M_Locator_ID", not mandatory/read-only, updateable, null lookup, window 0.</summary>
    public WLocatorEditor() : this("M_Locator_ID", false, false, true, null, 0)
    {
    }

    /// <summary>
    /// Java <c>WLocatorEditor(String columnName, boolean mandatory, boolean isReadOnly, boolean isUpdateable,
    /// MLocatorLookup mLocator, int windowNo)</c>: the form-field constructor (super EditorBox, "Locator" label).
    /// </summary>
    public WLocatorEditor(string columnName, bool mandatory, bool isReadOnly, bool updateable,
        MLocatorLookup? lookup, int windowNo)
        : base(new Component.EditorBox(), "Locator", "", "", mandatory, isReadOnly, updateable)
    {
        setComponent(component);
        setColumnName(columnName);
        m_mLocator = lookup;
        getComponent().setButtonImage("/images/Locator10.png");

        m_WindowNo = windowNo;  //  Yvonne: move it b4 setDefault_Locator_ID()
        setDefault_Locator_ID();  //  set default locator, teo_sarca [ 1661546 ]
    }

    /// <summary>Java <c>WLocatorEditor(GridField gridField)</c>: the grid-field constructor (lookup from the field,
    /// button image, default locator, window number, popup menu (zoom+requery) with WRecordInfo menu when the field has
    /// a grid tab).</summary>
    public WLocatorEditor(GridField gridField) : base(gridField)
    {
        setComponent(component);
        m_mLocator = gridField?.GetLookup() as MLocatorLookup;

        getComponent().setButtonImage("/images/Locator10.png");

        setDefault_Locator_ID();  //  set default locator, teo_sarca [ 1661546 ]

        m_WindowNo = gridField?.GetWindowNo() ?? 0;

        if (gridField != null)
        {
            popupMenu = new WEditorPopupMenu(true, true, false);
            if (gridField.GetGridTab() != null)
            {
                WRecordInfo.addMenu(popupMenu);
            }

            getComponent().setContext(popupMenu.getId());
        }
    }

    /// <summary>Java <c>setValue(Object value)</c>: delegates to <c>setValue(value, false)</c>.</summary>
    public override void setValue(object? value)
    {
        setValue(value, false);
    }

    /// <summary>
    /// Java private <c>setValue(Object value, boolean fire)</c>: validates a non-null value through the lookup (with
    /// the warehouse/product restrictions; an invalid value becomes null and is written to the grid field with fire
    /// false), stores the old value, shows the lookup display and fires the value change when requested.
    /// </summary>
    private void setValue(object? value, bool fire)
    {
        if (value != null)
        {
            m_mLocator?.SetOnly_Warehouse_ID(getOnly_Warehouse_ID());
            m_mLocator?.SetOnly_Product_ID(getOnly_Product_ID());

            if (m_mLocator != null && !m_mLocator.IsValid(value))
            {
                value = null;
                gridField?.SetValue(null, false);
            }
        }

        oldValue = m_value;
        m_value = value;
        getComponent().setText(m_mLocator?.GetDisplay(value));  //  loads value

        //  Data Binding
        if (fire)
        {
            var val = new ValueChangeEvent(this, getColumnName(), value, oldValue);
            fireValueChange(val);
        }
    }

    /// <summary>Java <c>getValue()</c>: null while getM_Locator_ID() == 0, else the value.</summary>
    public override object? getValue()
    {
        if (getM_Locator_ID() == 0)
        {
            return null;
        }

        return m_value;
    }  //  getValue

    /// <inheritdoc />
    public override Component.EditorBox getComponent() => component;

    /// <inheritdoc />
    public override bool isReadWrite() => getComponent().isEnabled();

    /// <inheritdoc />
    public override void setReadWrite(bool readWrite) => getComponent().setEnabled(readWrite);

    /// <summary>Java <c>getM_Locator_ID()</c>: the value when it is an int, else 0.</summary>
    public int getM_Locator_ID()
    {
        if (m_value != null && m_value is int id)
        {
            return id;
        }

        return 0;
    }  //  getM_Locator_ID

    /// <inheritdoc />
    public override string getDisplay()
    {
        return getComponent().getText() ?? string.Empty;
    }  //  getDisplay

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: on click: when the target is the component and the typed text resolves a
    /// single locator (<see cref="actionText"/>) it returns; otherwise opens the <see cref="WLocatorDialog"/> with the
    /// current integer value, shows it, clears the warehouse restriction, sets null (when not changed) or the dialog
    /// value, firing the value change.
    /// </summary>
    public override void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var eventName = zkEvent?.getName();
        var target = zkEvent?.getTarget() ?? eventArg;

        if (eventName != null && eventName.Equals("onClick", StringComparison.OrdinalIgnoreCase))
        {
            //  Warehouse/Product
            var only_Warehouse_ID = getOnly_Warehouse_ID();
            var only_Product_ID = getOnly_Product_ID();

            log.Config("Only Warehouse_ID=" + only_Warehouse_ID + ", Product_ID=" + only_Product_ID);

            //  Text Entry ok
            if (ReferenceEquals(target, getComponent()) && actionText(only_Warehouse_ID, only_Product_ID))
            {
                return;
            }

            //  Button - Start Dialog
            var m_Locator_ID = 0;

            if (m_value is int intValue)
            {
                m_Locator_ID = intValue;
            }

            m_mLocator?.SetOnly_Warehouse_ID(only_Warehouse_ID);
            m_mLocator?.SetOnly_Product_ID(getOnly_Product_ID());

            var ld = new WLocatorDialog(Msg.Translate(Env.GetCtx(), getColumnName()),
                m_mLocator!, m_Locator_ID, isMandatory(), only_Warehouse_ID, this.m_WindowNo);

            //  display
            ld.setVisible(true);
            AEnv.showWindow(ld);

            m_mLocator?.SetOnly_Warehouse_ID(0);

            //  redisplay
            if (!ld.isChanged())
            {
                setValue(null, true);
                return;
            }

            setValue(ld.getValue(), true);
        }
    }

    /// <inheritdoc />
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>actionRefresh()</c>: refreshes the lookup when readable and re-sets the current value.</summary>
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

    /// <summary>Java <c>actionZoom()</c>: zooms to the M_Locator record in the table's AD_Window_ID (fallback 139
    /// Warehouse &amp; Locators) with the equal M_Locator_ID query.</summary>
    public void actionZoom()
    {
        var mTable = MTable.Get(Env.GetCtx(), X_M_Locator.Table_ID);
        var adWindowId = mTable == null ? 0 : mTable.Get_ValueAsInt(mTable.GetColumnIndex("AD_Window_ID"));
        if (adWindowId <= 0)
        {
            adWindowId = 139;  //  hardcoded window Warehouse & Locators
        }

        log.Info("");

        var zoomQuery = new MQuery();
        zoomQuery.AddRestriction(X_M_Locator.COLUMNNAME_M_Locator_ID, MQuery.EQUAL, getValue());
        zoomQuery.SetRecordCount(1);  //  guess

        AEnv.zoom(adWindowId, zoomQuery);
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
            WRecordInfo.start(gridField!);
        }
    }

    /// <summary>
    /// Java private <c>actionText(int only_Warehouse_ID, int only_Product_ID)</c>: resolves the typed locator text
    /// (empty: not mandatory clears the value and returns true; mandatory returns false) to a single locator with
    /// UPPER(Value) LIKE 'TEXT%' (text ending in '%' is uppercased as-is), restricted by warehouse (M_Warehouse_ID=?)
    /// and by product (default locator OR product's locator OR storage locator, two parameters), with role access SQL;
    /// more than one match resolves to 0; on success sets the value firing the change and returns true.
    /// </summary>
    private bool actionText(int only_Warehouse_ID, int only_Product_ID)
    {
        var text = getComponent().getText();
        log.Fine(text ?? string.Empty);

        //  Null
        if (text == null || text.Length == 0)
        {
            if (isMandatory())
            {
                return false;
            }
            else
            {
                setValue(null, true);
                return true;
            }
        }

        if (text.EndsWith("%", StringComparison.Ordinal))
        {
            text = text.ToUpperInvariant();
        }
        else
        {
            text = text.ToUpperInvariant() + "%";
        }

        //  Look up - see MLocatorLookup.run
        var sql = new StringBuilder("SELECT M_Locator_ID FROM M_Locator ")
            .Append(" WHERE IsActive='Y' AND UPPER(Value) LIKE ")
            .Append(DB.To_String(text));

        if (getOnly_Warehouse_ID() != 0)
        {
            sql.Append(" AND M_Warehouse_ID=?");
        }

        if (getOnly_Product_ID() != 0)
        {
            sql.Append(" AND (IsDefault='Y' ")                  //  Default Locator
                .Append("OR EXISTS (SELECT * FROM M_Product p ")  //  Product Locator
                .Append("WHERE p.M_Locator_ID=M_Locator.M_Locator_ID AND p.M_Product_ID=?)")
                .Append("OR EXISTS (SELECT * FROM M_Storage s ")  //  Storage Locator
                .Append("WHERE s.M_Locator_ID=M_Locator.M_Locator_ID AND s.M_Product_ID=?))");
        }

        var finalSql = MRole.GetDefault(Env.GetCtx(), false).AddAccessSQL(
            sql.ToString(), "M_Locator", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);

        var m_Locator_ID = 0;
        var parameters = new List<object?>();
        if (only_Warehouse_ID != 0)
        {
            parameters.Add(only_Warehouse_ID);
        }

        if (only_Product_ID != 0)
        {
            parameters.Add(only_Product_ID);
            parameters.Add(only_Product_ID);
        }

        try
        {
            using var pstmt = DB.PrepareStatement(finalSql, parameters, null);
            using var rs = pstmt.ExecuteReader();

            if (rs.Read())
            {
                m_Locator_ID = rs.IsDBNull(0) ? 0 : rs.GetInt32(0);

                if (rs.Read())
                {
                    m_Locator_ID = 0;  //  more than one
                }
            }
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, finalSql, ex);
        }

        if (m_Locator_ID == 0)
        {
            return false;
        }

        setValue(m_Locator_ID, true);
        return true;
    }  //  actionText

    /// <summary>Java <c>setField(GridField mField)</c> - empty in Java.</summary>
    public void setField(GridField? mField)
    {
        _ = mField;
    }

    /// <summary>Java <c>getOnly_Warehouse_ID()</c>: the window context M_Warehouse_ID restriction (or 0).</summary>
    private int getOnly_Warehouse_ID()
    {
        var onlyWarehouse = Env.GetContext(Env.GetCtx(), m_WindowNo, "M_Warehouse_ID", true);
        var onlyWarehouseId = 0;

        try
        {
            if (onlyWarehouse != null && onlyWarehouse.Length > 0)
            {
                onlyWarehouseId = int.Parse(onlyWarehouse, System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        catch (Exception)
        {
        }

        return onlyWarehouseId;
    }  //  getOnly_Warehouse_ID

    /// <summary>Java <c>getOnly_Product_ID()</c>: no restriction for PO (window IsSOTrx not "Y"), else the window
    /// context M_Product_ID.</summary>
    private int getOnly_Product_ID()
    {
        if (!Env.IsSOTrx(Env.GetCtx(), m_WindowNo))
        {
            return 0;  //  No product restrictions for PO
        }

        var onlyProduct = Env.GetContext(Env.GetCtx(), m_WindowNo, "M_Product_ID", true);
        var onlyProductId = 0;

        try
        {
            if (onlyProduct != null && onlyProduct.Length > 0)
            {
                onlyProductId = int.Parse(onlyProduct, System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        catch (Exception)
        {
        }

        return onlyProductId;
    }  //  getOnly_Product_ID

    /// <summary>Java <c>setDefault_Locator_ID()</c>: when mandatory and a warehouse restriction is set, uses the
    /// warehouse's default locator as the value.</summary>
    private void setDefault_Locator_ID()
    {
        //  teo_sarca, FR [ 1661546 ] Mandatory locator fields should use defaults

        if (!isMandatory() || m_mLocator == null)
        {
            return;
        }

        var m_Warehouse_ID = getOnly_Warehouse_ID();

        if (m_Warehouse_ID <= 0)
        {
            return;
        }

        var wh = MWarehouse.Get(Env.GetCtx(), m_Warehouse_ID);

        if (wh == null || wh.GetID() <= 0)
        {
            return;
        }

        var loc = wh.GetDefaultLocator();

        if (loc == null || loc.GetID() <= 0)
        {
            return;
        }

        setValue(loc.GetID());
    }

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: a GridField property change sets the value to the
    /// event's new value.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is PropertyChangeEvent pce)
        {
            if (pce.PropertyName == GridField.PROPERTY)
            {
                setValue(pce.NewValue);
            }
        }
        else if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == GridField.PROPERTY)
        {
            setValue(getValue());
        }
    }

    /// <inheritdoc />
    public override string[] getEvents() => LISTENER_EVENTS;
}
