using Component = org.adempiere.webui.component;
using Compiere.Model;
using Lookup = Compiere.Model.Lookup.Lookup;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WSearchEditor</c> (1206 J, partial): the search (lookup) editor.</summary>
public class WSearchEditor : WEditor
{
    private object? value;

    /// <summary>Java Object m_oldValue.</summary>
    private object? m_oldValue;

    /// <summary>Java boolean m_isSOTrx (default true).</summary>
    private bool m_isSOTrx = true;

    /// <summary>Java boolean m_isSOTrxEnvOverride.</summary>
    private bool m_isSOTrxEnvOverride;

    /// <summary>Java InfoPanel infoPanel (the open info window).</summary>
    public object? infoPanel { get; private set; }

    /// <summary>Java String m_tableName.</summary>
    public string? m_tableName { get; private set; }

    /// <summary>Java String m_keyColumnName.</summary>
    public string? m_keyColumnName { get; private set; }

    /// <summary>Java String m_columnName.</summary>
    public string? m_columnName { get; protected set; }

    /// <summary>The Searchbox component (Java getComponent).</summary>
    private Component.Searchbox? searchbox;

    /// <summary>The Searchbox component (Java component: new Searchbox()).</summary>
    public Component.Searchbox component => searchbox ??= (m_component as Component.Searchbox) ?? new Component.Searchbox();

    /// <summary>Java Lookup m_lookup.</summary>
    private Lookup? m_lookup;

    /// <summary>Java Boolean m_settingValue: ignore events while setting the value.</summary>
    private bool m_settingValue { get; set; }

    /// <summary>Java String m_lastDisplay.</summary>
    private string? m_lastDisplay { get; set; }

    /// <summary>Java WEditorPopupMenu popupMenu.</summary>
    private WEditorPopupMenu? popupMenu;

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java <c>WSearchEditor(GridField)</c>.</summary>
    public WSearchEditor(GridField GridField) : base(GridField)
    {
        m_lookup = GridField?.GetLookup();
        if (m_lookup is not null)
        {
            m_columnName = m_lookup.GetColumnName();
        }

        init();
    }

    /// <summary>Java ctor for use if a grid field is unavailable: (Lookup lookup, String label, String description,
    /// boolean mandatory, boolean readonly, boolean updateable).</summary>
    public WSearchEditor(Lookup lookup, string? label, string? description, bool mandatory, bool readOnly, bool updateable)
        : base(new Component.Searchbox(), lookup?.GetColumnName(), label, description, mandatory, readOnly, updateable)
    {
        if (lookup is null)
        {
            throw new ArgumentException("Lookup cannot be null");
        }

        m_lookup = lookup;
        m_columnName = lookup.GetColumnName();
        init();
    }

    /// <summary>Java ctor <c>WSearchEditor(String columnName, boolean mandatory, boolean readonly, boolean updateable,
    /// Lookup lookup)</c>: used by the static createBPartner/createProduct factories.</summary>
    public WSearchEditor(string columnName, bool mandatory, bool readOnly, bool updateable, Lookup lookup)
        : base(new Component.Searchbox(), columnName, null, null, mandatory, readOnly, updateable)
    {
        if (lookup is null)
        {
            throw new ArgumentException("Lookup cannot be null");
        }

        m_lookup = lookup;
        m_columnName = columnName;
        init();
    }

    /// <summary>Java <c>init()</c>: the context popup menu and button image per column; the ZK context id wiring is
    /// not ported.</summary>
    private void init()
    {
        m_columnName = getColumnName();
        if (m_columnName == "C_BPartner_ID")
        {
            popupMenu = new WEditorPopupMenu(true, true, true, true, true);
            getComponent().setButtonImage("/images/BPartner10.png");
        }
        else if (m_columnName == "M_Product_ID")
        {
            popupMenu = new WEditorPopupMenu(true, true, true, false, false);
            getComponent().setButtonImage("/images/Product10.png");
        }
        else
        {
            popupMenu = new WEditorPopupMenu(true, true, true, false, false);
            getComponent().setButtonImage("/images/PickOpen10.png");
        }
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Searchbox getComponent() => component;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>setValue(Object)</c>: store the value and show the lookup display text (leading '_' stripped).</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        var lookup = m_lookup ?? gridField?.GetLookup();
        if (newValue is not null && newValue.ToString() is { Length: > 0 })
        {
            var text = lookup?.GetDisplay(newValue) ?? newValue.ToString();
            if (text is not null && text.StartsWith("_", StringComparison.Ordinal))
            {
                text = text[1..];
            }

            getComponent().setText(text);
        }
        else
        {
            getComponent().setText(string.Empty);
        }

        m_lastDisplay = getDisplay();
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent().getText() ?? string.Empty;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void addActionListener(org.adempiere.webui.@event.ActionListener listener) => ActionListeners.Add(listener);

    /// <summary>Java <c>actionZoom()</c>: AEnv.actionZoom(m_lookup, getValue()).</summary>
    public void actionZoom() => org.adempiere.webui.apps.AEnv.actionZoom(gridField?.GetLookup(), getValue());

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isReadWrite()</c>: getComponent().isEnabled().</summary>
    public override bool isReadWrite() => getComponent().isEnabled();

    /// <summary>Java <c>setReadWrite(boolean readWrite)</c>: getComponent().setEnabled(readWrite).</summary>
    public override void setReadWrite(bool readWrite) => getComponent().setEnabled(readWrite);

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public override void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public override object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged()</c>: true when the current value differs from the stored old value.</summary>
    public override bool hasChanged()
    {
        var current = getValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>Java <c>isShowingDialog()</c>: an info panel is open.</summary>
    public bool isShowingDialog() => infoPanel is not null;

    /// <summary>Java <c>setIsSOTrx(boolean override, boolean trx)</c>: the SO/Trx flag for the partner info panel.</summary>
    public void setIsSOTrx(bool @override, bool trx)
    {
        m_isSOTrxEnvOverride = @override;
        if (m_isSOTrxEnvOverride)
        {
            m_isSOTrx = trx;
        }
        else
        {
            var windowNo = gridField?.GetWindowNo() ?? 0;
            m_isSOTrx = !string.Equals(Compiere.Util.Env.GetContext(Compiere.Util.Env.GetCtx(), windowNo, "IsSOTrx"), "N", StringComparison.Ordinal);
        }
    }

    /// <summary>Java <c>actionRefresh(Object value)</c>: AEnv.actionRefresh(lookup, value, isMandatory()).</summary>
    private void actionRefresh(object? value) => org.adempiere.webui.apps.AEnv.actionRefresh(gridField?.GetLookup(), value, isMandatory());

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: "zoom" property zooms; otherwise the new value opens the action
    /// combo (not ported).</summary>
    public void valueChange(org.adempiere.webui.@event.ValueChangeEvent evt)
    {
        if ("zoom".Equals(evt.getPropertyName()))
        {
            actionZoom();
        }
        else if (evt.getNewValue() is not null)
        {
            //	Java: actionCombo(evt.getNewValue()) - the combo action dispatch is not ported
        }
    }

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: a "FieldValue" change refreshes the lookup.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == "FieldValue")
        {
            actionRefresh(null);
        }
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: requery / zoom / value preference actions of the editor context menu.</summary>
    public void onMenu(org.adempiere.webui.@event.ContextMenuEvent evt)
    {
        var contextEvent = evt.getContextEvent();
        if (WEditorPopupMenu.REQUERY_EVENT.Equals(contextEvent))
        {
            actionRefresh(getValue());
        }
        else if (WEditorPopupMenu.ZOOM_EVENT.Equals(contextEvent))
        {
            actionZoom();
        }
        else if (WEditorPopupMenu.PREFERENCE_EVENT.Equals(contextEvent))
        {
            ValuePreference.start(getGridField(), getValue());
        }
    }

    /// <summary>Java <c>onEvent(Event e)</c>: onChange/onOK synchronise the autocomplete and run actionText; onClick
    /// closes an open info panel and runs actionButton. The ZK Event is not ported (the event name is passed as a
    /// string). The lookup direct-access SQL (getDirectAccessSQL/actionText/actionCombo) and the info-panel factory
    /// dispatch (actionButton) are still to port, so those paths only record the state here.</summary>
    public override void onEvent(object? eventArg)
    {
        if (m_settingValue)
        {
            return;
        }

        if (eventArg is not string eventName)
        {
            return;
        }

        if (eventName == "onChange" || eventName == "onOK")
        {
            m_settingValue = true;
            m_lastDisplay = getComponent().getText();
            m_settingValue = false;
        }
        else if (eventName == "onClick")
        {
            infoPanel = null;
        }
    }

    /// <summary>Java <c>createBPartner(int windowNo)</c>: a search editor for C_Invoice.C_BPartner_ID (column 3499).</summary>
    public static WSearchEditor? createBPartner(int windowNo)
    {
        const int AD_Column_ID = 3499; //  C_Invoice.C_BPartner_ID
        try
        {
            var lookup = Compiere.Model.Lookup.MLookupFactory.Get(Compiere.Util.Env.GetCtx(), windowNo, 0,
                AD_Column_ID, Compiere.Util.DisplayType.Search);
            return new WSearchEditor("C_BPartner_ID", false, false, true, lookup);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Java <c>createProduct(int windowNo)</c>: a search editor for C_InvoiceLine.M_Product_ID (column 3840).</summary>
    public static WSearchEditor? createProduct(int windowNo)
    {
        const int AD_Column_ID = 3840; //  C_InvoiceLine.M_Product_ID
        try
        {
            var lookup = Compiere.Model.Lookup.MLookupFactory.Get(Compiere.Util.Env.GetCtx(), windowNo, 0,
                AD_Column_ID, Compiere.Util.DisplayType.Search);
            return new WSearchEditor("M_Product_ID", false, false, true, lookup);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
