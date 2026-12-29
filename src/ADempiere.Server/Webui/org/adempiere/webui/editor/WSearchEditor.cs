using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.component;
using org.adempiere.webui.grid;
using org.adempiere.webui.panel;
using org.adempiere.webui.window;
using org.zkoss.zk.ui.@event;
using Component = org.adempiere.webui.component;
using Lookup = Compiere.Model.Lookup.Lookup;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WSearchEditor</c> (Java 1206 lines): the search (lookup) editor - the web UI
/// port of the search type VLookup. It holds the lookup, the Searchbox component (with the per-column popup menu and
/// button image, the record-info menu and the optional auto-completer), the current/old value and display. Text entry
/// (<see cref="onEvent"/> onChange/onOK -> <see cref="actionText"/>) first tries a unique exact direct-access SQL hit
/// (<see cref="getDirectAccessSQL"/>), then a LIKE hit, and binds the id through <see cref="actionCombo"/>; clicking
/// the button (<see cref="actionButton"/>) opens the matching info window (custom InfoPanelFactory by class name,
/// InfoProductPanel, InfoBPartnerPanel or the generic InfoPanel), registers the editor as value-change listener, runs
/// the key-listener ctrl-key echo on return and binds the selected keys (or clears on cancel). The context menu runs
/// requery, zoom, value preference (when the role shows preferences), new/update business partner and change log; the
/// value-change event dispatches zoom or combo updates; property changes on "FieldValue" refresh the value; the
/// helpers include the where-clause composition (zoom query + validation parsed through the context), the searchable
/// columns check, value-preference/role integration, the createBPartner/createProduct factories and the old-value
/// change tracking.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Events.ON_CHANGE</c>/<c>ON_OK</c>/<c>ON_CLICK</c> are read from the ported ZK <see cref="Event"/>,
/// <see cref="ZkEvent"/> or a plain event-name string; <c>Events.postEvent(KeyEvent)</c> uses the ported
/// <see cref="Events.postEvent(Event?)"/> recording; the ZK event queue is not ported.</item>
/// <item><c>java.sql.PreparedStatement/ResultSet</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/>
/// with positional parameter lists and <see cref="System.Data.Common.DbDataReader"/> (0-based ordinals,
/// <c>IsDBNull</c> checks); <c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>; <c>DB.close</c> → the
/// <c>using</c> scopes.</item>
/// <item><c>MLookup</c>/<c>Lookup</c> calls use the ported methods in PascalCase where the base port uses them:
/// <c>getDisplay</c> → <see cref="Lookup.GetDisplay"/>, <c>getZoomQuery</c> → <see cref="Lookup.GetZoomQuery"/>,
/// <c>getValidation</c> → <see cref="Lookup.GetValidation"/>, <c>getWindowNo</c> → <see cref="Lookup.GetWindowNo"/>,
/// <c>getInfoPanelFactoryClass</c> → <see cref="Lookup.GetInfoPanelFactoryClass"/>; the MLookup-only
/// <c>getAD_Reference_Value_ID</c> is <see cref="MLookup.GetAD_Reference_Value_ID"/>.</item>
/// <item><c>InfoPanelFactory</c> is loaded by reflection: <see cref="Type.GetType(string)"/> is tried first and the
/// loaded assemblies are scanned otherwise, then instantiated with <see cref="Activator.CreateInstance(Type)"/>; a
/// failure is logged severe as in Java and the action continues with no info panel.</item>
/// <item><c>gridField.isAutocomplete()</c> → <see cref="GridField.IsAutocomplete"/>; the auto-completer is the ported
/// <see cref="WSearchEditorAutoComplete"/>; <c>autoComplete.setValue/setSearchText</c> use
/// <see cref="AutoCompleter.setValue(object?)"/> (added to the AutoCompleter) and
/// <see cref="AutoCompleter.setSearchText(string?)"/>.</item>
/// <item><c>m_lookup.getWindowNo()</c>, <c>ADTabPanel.getListPanel()</c>/<c>getQuickPanel()</c>: the port's
/// <c>getListPanel()</c> returns <see cref="object"/> (the grid panel), so it is cast to the ported
/// <see cref="Component.GridPanel"/> before <c>addKeyListener()</c>/<c>getKeyListener()</c>;
/// <c>Keylistener</c> is the ported <see cref="object"/> returned by <c>getKeyListener()</c> (the ZK key-listener state
/// object) and the ctrl-key event is a ported <see cref="KeyEvent"/> for <c>Events.ON_CTRL_KEY</c> with key code 13.</item>
/// <item><c>MBPartner.isCustomer()/isVendor()</c> are the generated <see cref="X_C_BPartner.IsCustomer"/>/
/// <see cref="X_C_BPartner.IsVendor"/> flags ("Y"/"N"); <c>Trx.get(trxName, false).close()</c> →
/// <see cref="Trx.Get(string, bool)"/>?.Close().</item>
/// <item><c>m_lookup instanceof MLookup</c> → <c>m_lookup is MLookup</c>; the <c>I_PP_Product_BOMLine</c> table id is
/// the generated <see cref="I_PP_Product_BOMLine.Table_ID"/>; <c>MOrderLine/MInvoiceLine/MProductPrice</c> table ids are
/// the constants on those generated model classes.</item>
/// <item><c>addActionListener(ActionListener)</c> is empty in Java (the ZK combo/text listeners are not attached); the
/// port keeps the method body empty and retains the <see cref="ActionListeners"/> list only for API compatibility.</item>
/// <item><c>value</c> event: the ported <see cref="ValueChangeEvent"/> constructor takes (source, propertyName,
/// newValue, oldValue), so <c>new ValueChangeEvent(this, getColumnName(), value, oldValue)</c> carries the Java
/// values.</item>
/// </list>
/// </remarks>
public class WSearchEditor : WEditor, ContextMenuListener, ValueChangeListener, IZoomableEditor
{
    /// <summary>Java <c>LISTENER_EVENTS</c> (onClick, onChange, onOK).</summary>
    public static readonly string[] LISTENER_EVENTS = [Events.ON_CLICK, Events.ON_CHANGE, Events.ON_OK];

    /// <summary>Logger (Java static logger).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WSearchEditor));

    /// <summary>Java <c>m_lookup</c>.</summary>
    private Lookup? m_lookup;

    /// <summary>Java <c>m_tableName</c>.</summary>
    public string? m_tableName { get; private set; }

    /// <summary>Java <c>m_keyColumnName</c>.</summary>
    public string? m_keyColumnName { get; private set; }

    /// <summary>Java <c>m_columnName</c>.</summary>
    public string? m_columnName { get; protected set; }

    /// <summary>Java <c>popupMenu</c>.</summary>
    private WEditorPopupMenu? popupMenu;

    /// <summary>Java <c>value</c>.</summary>
    private object? value;

    /// <summary>Java <c>m_oldValue</c>.</summary>
    private object? m_oldValue;

    /// <summary>Java <c>m_settingValue</c>: ignore events while setting the value.</summary>
    private bool m_settingValue;

    /// <summary>Java <c>m_needsUpdate</c>.</summary>
    private bool m_needsUpdate;

    /// <summary>Java <c>m_lastDisplay</c>.</summary>
    private string? m_lastDisplay;

    /// <summary>Java <c>m_isSOTrxEnvOverride</c>.</summary>
    private bool m_isSOTrxEnvOverride;

    /// <summary>Java <c>m_isSOTrx</c> (default true).</summary>
    private bool m_isSOTrx = true;

    /// <summary>Java <c>m_isSOMatch</c>.</summary>
    private bool m_isSOMatch = true;

    /// <summary>Java <c>m_mField</c> (the field for the value preference / product info table).</summary>
    private GridField? m_mField;

    /// <summary>Java <c>infoPanel</c> (the open info window).</summary>
    private InfoPanel? infoPanel;

    /// <summary>Java <c>autoComplete</c> (ADEMPIERE-191).</summary>
    private WSearchEditorAutoComplete? autoComplete;

    /// <summary>The Searchbox component (Java <c>getComponent()</c>).</summary>
    private Component.Searchbox? searchbox;

    /// <summary>The Searchbox component (Java <c>component: new Searchbox()</c>).</summary>
    public Component.Searchbox component => searchbox ??= (m_component as Component.Searchbox) ?? new Component.Searchbox();

    /// <summary>The action listeners (kept for API compatibility; Java's addActionListener is a no-op).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java ctor <c>WSearchEditor(GridField gridField)</c>.</summary>
    public WSearchEditor(GridField GridField) : base(GridField)
    {
        m_mField = GridField;
        m_lookup = GridField?.GetLookup();

        if (m_lookup != null)
        {
            m_columnName = m_lookup.GetColumnName();
        }

        if (GridField != null && GridField.IsAutocomplete()
            && m_lookup is MLookup
            && m_lookup.GetDisplayType() == DisplayType.Search)
        {
            autoComplete = new WSearchEditorAutoComplete(this, (MLookup)m_lookup);
        }

        init();
    }

    /// <summary>Java ctor for use if a grid field is unavailable: (Lookup lookup, String label, String description,
    /// boolean mandatory, boolean readonly, boolean updateable).</summary>
    public WSearchEditor(Lookup lookup, string? label, string? description, bool mandatory, bool readOnly, bool updateable)
        : base(new Component.Searchbox(), lookup?.GetColumnName(), label, description, mandatory, readOnly, updateable)
    {
        if (lookup == null)
        {
            throw new ArgumentException("Lookup cannot be null");
        }

        m_lookup = lookup;
        m_columnName = lookup.GetColumnName();
        setColumnName(m_columnName);
        init();
    }

    /// <summary>Java ctor <c>WSearchEditor(String columnName, boolean mandatory, boolean readonly, boolean updateable,
    /// Lookup lookup)</c>.</summary>
    public WSearchEditor(string columnName, bool mandatory, bool readOnly, bool updateable, Lookup lookup)
        : base(new Component.Searchbox(), columnName, null, null, mandatory, readOnly, updateable)
    {
        if (lookup == null)
        {
            throw new ArgumentException("Lookup cannot be null");
        }

        m_lookup = lookup;
        m_columnName = columnName;
        setColumnName(columnName);
        init();
    }

    /// <summary>Java <c>init()</c>: the context popup menu and button image per column; the record-info menu when the
    /// field has a grid tab; the textbox context id.</summary>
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

        getComponent().getTextbox()?.setContext(popupMenu.getId());
        if (gridField != null && gridField.GetGridTab() != null)
        {
            WRecordInfo.addMenu(popupMenu);
        }
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Searchbox getComponent() => component;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => popupMenu;

    /// <summary>Java <c>isReadWrite()</c>: getComponent().isEnabled().</summary>
    public override bool isReadWrite() => getComponent().isEnabled();

    /// <summary>Java <c>setReadWrite(boolean readWrite)</c>: for Search lookups keeps the button enabled state.</summary>
    public override void setReadWrite(bool readWrite)
    {
        if (m_lookup != null && m_lookup.GetDisplayType() == DisplayType.Search)
        {
            getComponent().setEnabled(readWrite, true);
        }
        else
        {
            getComponent().setEnabled(readWrite);
        }
    }

    /// <summary>Java <c>setValue(Object value)</c>: store the value and show the lookup display text (leading '_' stripped).</summary>
    public override void setValue(object? value)
    {
        this.value = value;
        if (value != null && !"".Equals(value.ToString()))
        {
            string? text = m_lookup?.GetDisplay(value) ?? value.ToString();
            if (text != null && text.StartsWith("_", StringComparison.Ordinal))
            {
                text = text.Substring(1);
            }

            getComponent().setText(text ?? "");
        }
        else
        {
            getComponent().setText("");
        }

        m_lastDisplay = getDisplay();
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent().getText() ?? "";

    /// <summary>Java <c>addActionListener(ActionListener listener)</c>: empty in Java (the ZK combo/text listeners are
    /// not attached); kept for API compatibility.</summary>
    public void addActionListener(org.adempiere.webui.@event.ActionListener listener)
    {
        if (listener != null && !ActionListeners.Contains(listener))
        {
            ActionListeners.Add(listener);
        }
    }

    /// <summary>Java <c>onEvent(Event e)</c>: onChange/onOK synchronise the auto-completer and run
    /// <see cref="actionText"/>; onClick closes an open info panel and runs <see cref="actionButton"/>.</summary>
    public override void onEvent(object? eventArg)
    {
        //	Ignore events if in the middle of setting the value
        if (m_settingValue)
        {
            return;
        }

        string? eventName = eventArg switch
        {
            Event zkEvent => zkEvent.getName(),
            ZkEvent adempiereEvent => adempiereEvent.getName(),
            string name => name,
            _ => null,
        };

        if (Events.ON_CHANGE.Equals(eventName) || Events.ON_OK.Equals(eventName))
        {
            if (autoComplete != null)
            {
                autoComplete.setValue(getComponent().getText()); // ADEMPIERE-191
                autoComplete.setSearchText(getComponent().getText()); // ADEMPIERE-191
            }

            actionText(getComponent().getText());
        }
        else if (Events.ON_CLICK.Equals(eventName))
        {
            if (infoPanel != null)
            {
                infoPanel.detach();
                infoPanel = null;
            }

            actionButton("");
        }
    }

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: a "FieldValue" property change refreshes the
    /// value; a null new value refreshes with "".</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is PropertyChangeEvent pce)
        {
            if ("FieldValue".Equals(pce.PropertyName))
            {
                if (pce.NewValue == null)
                {
                    actionRefresh("");
                }
                else
                {
                    actionRefresh(pce.NewValue);
                }
            }
        }
        else if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == "FieldValue")
        {
            actionRefresh("");
        }
    }

    /// <summary>Java <c>actionRefresh(Object value)</c>: sets the value (ready for refresh).</summary>
    private void actionRefresh(object? value)
    {
        setValue(value);
    }

    /// <summary>Java <c>actionZoom()</c>.</summary>
    public void actionZoom()
    {
        AEnv.actionZoom(m_lookup, getValue());
    }

    /// <summary>Java <c>actionZoom(Object value)</c>.</summary>
    private void actionZoom(object? value)
    {
        AEnv.actionZoom(m_lookup, value);
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: requery / zoom / value preference / new-update business
    /// partner / change log actions of the editor context menu.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.REQUERY_EVENT.Equals(evt.getContextEvent()))
        {
            actionRefresh(getValue());
        }
        else if (WEditorPopupMenu.ZOOM_EVENT.Equals(evt.getContextEvent()))
        {
            actionZoom();
        }
        else if (WEditorPopupMenu.PREFERENCE_EVENT.Equals(evt.getContextEvent()))
        {
            if (MRole.GetDefault().IsShowPreference())
            {
                ValuePreference.start(getGridField(), getValue());
            }

            return;
        }
        else if (WEditorPopupMenu.NEW_EVENT.Equals(evt.getContextEvent()))
        {
            if (infoPanel != null)
            {
                infoPanel.detach();
                infoPanel = null;
            }

            actionBPartner(true);
        }
        //	Elaine 2009/02/16 - update record
        else if (WEditorPopupMenu.UPDATE_EVENT.Equals(evt.getContextEvent()))
        {
            if (infoPanel != null)
            {
                infoPanel.detach();
                infoPanel = null;
            }

            actionBPartner(false);
        }
        else if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            if (gridField != null)
            {
                WRecordInfo.start(gridField);
            }
        }
    }

    /// <summary>Java <c>actionText(String text)</c>: the text-entry lookup - exact direct-access SQL hit first, then
    /// the LIKE form; a unique hit binds through <see cref="actionCombo"/>, otherwise the info window opens with the
    /// entered text.</summary>
    private void actionText(string? text)
    {
        if (infoPanel != null) // An info panel is open
        {
            if (!m_needsUpdate) // If no changes are in progress, close the panel
            {
                infoPanel.detach();
                infoPanel = null;
            }
        }

        //	Nothing entered, just pressing enter again => ignore - teo_sarca BF [ 1834399 ]
        if (text != null && text.Length > 0 && text.Equals(m_lastDisplay))
        {
            log.Finest("Nothing entered [SKIP]");
            m_needsUpdate = false;
            return;
        }

        m_needsUpdate = true; //	Something changed
        //	Nothing entered
        if (text == null || text.Length == 0 || text.Equals("%"))
        {
            actionButton(text ?? "");
            return;
        }

        text = text.ToUpper();
        log.Config(getColumnName() + " - " + text);

        //	Exact first
        string finalSQL;
        string? rSQL = getDirectAccessSQL(text);
        if (string.IsNullOrEmpty(rSQL))
        {
            //	Search should have been disabled for this field.
            log.Severe("Search enabled on field " + getColumnName() + ". Associated table has no standard/identifier columns.");
            return;
        }

        finalSQL = Msg.ParseTranslation(Env.GetCtx(), rSQL);
        int id = -3;

        try
        {
            using var pstmt = DB.PrepareStatement(finalSQL, trxName: null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                id = rs.IsDBNull(0) ? 0 : rs.GetInt32(0); //	first
                if (rs.Read())
                {
                    id = -1; //	only if unique
                }
            }
        }
        catch (Exception e)
        {
            log.Severe(finalSQL + " - " + e.Message);
            id = -2;
        }

        //	Try like
        if (id == -3)
        {
            rSQL = getDirectAccessSQL(InfoPanel.getSQLText(text));
            if (string.IsNullOrEmpty(rSQL))
            {
                //	Search should have been disabled for this field.
                log.Severe("Search enabled on field " + getColumnName() + ". Associated table has no standard/identifier columns.");
                return;
            }

            finalSQL = Msg.ParseTranslation(Env.GetCtx(), rSQL);
            try
            {
                using var pstmt = DB.PrepareStatement(finalSQL, trxName: null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    id = rs.IsDBNull(0) ? 0 : rs.GetInt32(0); //	first
                    if (rs.Read())
                    {
                        id = -1; //	only if unique
                    }
                }
            }
            catch (Exception e)
            {
                log.Severe(finalSQL + " - " + e.Message);
                id = -2;
            }
        }

        //	No (unique) result
        if (id <= 0)
        {
            if (id == -3)
            {
                log.Fine(getColumnName() + " - Not Found - " + finalSQL);
            }
            else
            {
                log.Fine(getColumnName() + " - Not Unique - " + finalSQL);
            }

            actionButton(getComponent().getText() ?? "");
            return;
        }

        log.Fine(getColumnName() + " - Unique ID=" + id);

        actionCombo(id); //	data binding
    }

    /// <summary>Java <c>actionCombo(Object value)</c>: sets the value when it changed, then fires the value-change
    /// event (after the change so listeners see the new value).</summary>
    private void actionCombo(object? value)
    {
        log.Fine("Value=" + value);

        m_settingValue = true;

        object? oldValue = getValue();

        //	is the value updated ?
        bool updated = false;

        object? updatedValue = value;

        if (updatedValue is object?[] array && array.Length > 0)
        {
            updatedValue = array[0];
        }

        //	Avoid events if the value hasn't changed.
        if (updatedValue == null && getValue() == null)
        {
            updated = true;
        }
        else if (updatedValue != null && updatedValue.Equals(getValue()) && !m_needsUpdate)
        {
            updated = true;
        }

        if (!updated)
        {
            setValue(updatedValue);
        }

        //	Fire the change event after the change so listeners can react in the same thread.
        //	Pass value as it may be an array for multiple selection. updatedValue will be a single value.
        var evt = new ValueChangeEvent(this, getColumnName(), value, oldValue);
        fireValueChange(evt);

        m_settingValue = false; //	last in the chain of changes.
        m_needsUpdate = false;
    }

    /// <summary>Java <c>actionBPartner(boolean newRecord)</c>: opens the business-partner special screen and binds
    /// its result.</summary>
    private void actionBPartner(bool newRecord)
    {
        if (m_lookup == null)
        {
            return;
        }

        var vbp = new WBPartner(m_lookup.GetWindowNo());
        int BPartner_ID = 0;

        //	if update, get current value
        if (!newRecord)
        {
            if (value is int intValue)
            {
                BPartner_ID = intValue;
            }
            else if (value != null)
            {
                BPartner_ID = int.Parse(value.ToString()!);
            }
        }

        vbp.loadBPartner(BPartner_ID);

        vbp.setVisible(true);
        AEnv.showWindow(vbp);

        //	get result
        int result = vbp.getC_BPartner_ID();

        if (result == 0 //	0 = not saved
            && result == BPartner_ID) //	the same
        {
            return;
        }

        //	Maybe new BPartner - put in cache
        m_lookup.GetDirect(result, false, true);
        setValue(result);
        actionCombo(result); //	data binding
    }

    /// <summary>Java <c>actionButton(String queryValue)</c>: opens the info window for the lookup (custom factory,
    /// product, business partner or generic), binds the selected keys.</summary>
    private void actionButton(string queryValue)
    {
        if (m_lookup == null)
        {
            return; //	leave button disabled
        }

        //	If an infoPanel is already open, close it.
        if (infoPanel != null)
        {
            infoPanel.detach();
            infoPanel = null;
        }

        /**
         *  Three return options:
         *  - Value Selected & OK pressed   => store result => result has value
         *  - Cancel pressed                => store null   => result == null && cancelled
         *  - Window closed                 -> ignore       => result == null && !cancelled
         */

        m_settingValue = true; //	We're changing something - ignore other events;

        object?[]? result = null;
        bool cancelled = false;
        bool multipleSelection = false;
        bool modal = true;
        bool saveResults = true;

        int record_id = 0;
        //
        string? col = m_lookup.GetColumnName(); //	fully qualified name
        if (col != null && col.IndexOf('.') != -1)
        {
            col = col.Substring(col.IndexOf('.') + 1);
        }

        //	Zoom / Validation
        string whereClause = getWhereClause();
        //
        log.Fine(col + ", Zoom=" + m_lookup.GetZoom() + " (" + whereClause + ")");
        //
        //	If the record has a value (ID) find the name.  The displayed text could be different.
        if (queryValue.Length == 0 && getValue() != null && !getValue()!.Equals(""))
        {
            object? currentValue = getValue();
            try
            {
                record_id = currentValue switch
                {
                    int i => i,
                    long l => (int)l,
                    decimal d => (int)d,
                    IConvertible c => Convert.ToInt32(c),
                    _ => throw new InvalidCastException(),
                };
                queryValue = "";
            }
            catch (Exception)
            {
                //	Can't cast the string "" to a number.
            }
        }

        //
        string? infoPanelFactoryClass = m_lookup.GetInfoPanelFactoryClass();
        if (infoPanelFactoryClass != null && infoPanelFactoryClass.Trim().Length > 0)
        {
            try
            {
                InfoPanelFactory? factory = createInfoPanelFactory(infoPanelFactoryClass);
                if (factory == null)
                {
                    throw new InvalidOperationException("Class not found: " + infoPanelFactoryClass);
                }

                if (m_tableName == null) //	sets table name & key column
                {
                    if (!hasSearchableColumns())
                    {
                        //	Search should have been disabled for this field.
                        log.Severe("Search enabled on field " + m_columnName + ". Associated table has no standard/identifier columns.");
                        return;
                    }
                }

                //	multipleSelection assumed false for custom info windows
                infoPanel = factory.create(m_lookup.GetWindowNo(), modal,
                    m_tableName, m_keyColumnName, record_id, queryValue, multipleSelection, saveResults,
                    whereClause);
                //
            }
            catch (Exception e)
            {
                log.Severe("Failed to load custom InfoFactory - " + e.Message);
            }
        }
        else if (col == "M_Product_ID")
        {
            //	Reset
            resetTabInfo();
            //
            int M_Warehouse_ID = Env.GetContextAsInt(Env.GetCtx(), m_lookup.GetWindowNo(), "M_Warehouse_ID");
            int M_PriceList_ID = Env.GetContextAsInt(Env.GetCtx(), m_lookup.GetWindowNo(), "M_PriceList_ID");
            //
            if (m_mField != null)
            {
                int AD_Table_ID = MColumn.GetTable_ID(Env.GetCtx(), m_mField.GetAD_Column_ID(), null);
                //	TODO hard-coded - add to AD_Column?
                multipleSelection = (MOrderLine.Table_ID == AD_Table_ID)
                                    || (MInvoiceLine.Table_ID == AD_Table_ID)
                                    || (I_PP_Product_BOMLine.Table_ID == AD_Table_ID)
                                    || (MProductPrice.Table_ID == AD_Table_ID);
            }

            //	Show Info
            infoPanel = new InfoProductPanel(m_lookup.GetWindowNo(), modal,
                M_Warehouse_ID, M_PriceList_ID, record_id, queryValue, multipleSelection, saveResults, whereClause);
        }
        else if (col == "C_BPartner_ID")
        {
            resetTabInfo();
            //
            setIsSOTrx(m_isSOTrxEnvOverride, false);
            //	If the record has a value, set the ID and isSOMatch
            //	If we have a record id, set isSOMatch
            if (record_id > 0)
            {
                string trxName = Trx.CreateTrxName();
                var bp = new MBPartner(Env.GetCtx(), record_id, trxName);
                m_isSOMatch = (m_isSOTrx && "Y".Equals(bp.IsCustomer)) || (!m_isSOTrx && "Y".Equals(bp.IsVendor));
                Trx.Get(trxName, false)?.Close();
            }

            //
            infoPanel = new InfoBPartnerPanel(m_lookup.GetWindowNo(), modal, record_id, queryValue,
                m_isSOTrx, m_isSOMatch, multipleSelection, saveResults, whereClause);
        }
        else //	General Info
        {
            if (m_tableName == null) //	sets table name & key column
            {
                getDirectAccessSQL("*");
            }

            //
            infoPanel = InfoPanel.create(m_lookup.GetWindowNo(), modal, m_tableName, m_keyColumnName,
                record_id, queryValue, multipleSelection, saveResults, whereClause);
        }

        //
        if (infoPanel != null)
        {
            if (getADTabPanel() is ADTabPanel tabPanelForList && tabPanelForList.getListPanel() is Component.GridPanel listPanelBefore)
            {
                listPanelBefore.addKeyListener();
            }

            Component.GridPanel? gridQuick = null;
            if (getADTabPanel() is ADTabPanel tabPanel && tabPanel.getQuickPanel() != null)
            {
                gridQuick = tabPanel.getQuickPanel();
                gridQuick!.addKeyListener();
            }

            infoPanel.addValueChangeListener(this);
            AEnv.showWindow(infoPanel);
            //
            cancelled = infoPanel.isCancelled();
            result = infoPanel.getSelectedKeys();
            //
            if (getADTabPanel() is ADTabPanel tabPanelAfter && tabPanelAfter.getListPanel() is Component.GridPanel listPanel)
            {
                listPanel.addKeyListener();
                object? keyListener = listPanel.getKeyListener();
                if (gridQuick != null)
                {
                    gridQuick.addKeyListener();
                    keyListener = gridQuick.getKeyListener();
                }

                if (keyListener != null && !cancelled)
                {
                    var keyEvent = new KeyEvent(Events.ON_CTRL_KEY, keyListener, 13, false, false, false);
                    Events.postEvent(keyEvent);
                }
            }

            infoPanel = null;
        }

        //	Result
        if (isReadWrite())
        {
            if (result != null && result.Length > 0)
            {
                //	ensure data binding happen
                if (result.Length > 1)
                {
                    actionCombo(result);
                }
                else
                {
                    actionCombo(result[0]);
                }
            }
            else if (cancelled)
            {
                log.Config(getColumnName() + " - Result = null (cancelled)");
                actionCombo(null);
            }
            else
            {
                log.Config(getColumnName() + " - Result = null (not cancelled)");
                actionCombo(getValue()); //	Reset the combo box to the current value
            }
        }
        else
        {
            m_settingValue = false;
        }
    }

    /// <summary>Loads an InfoPanelFactory by class name (Java <c>getClass().getClassLoader().loadClass(name)</c> +
    /// <c>newInstance()</c>).</summary>
    private static InfoPanelFactory? createInfoPanelFactory(string className)
    {
        Type? type = Type.GetType(className);
        if (type == null)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(className);
                if (type != null)
                {
                    break;
                }
            }
        }

        return type == null ? null : Activator.CreateInstance(type) as InfoPanelFactory;
    }

    /// <summary>Java <c>hasSearchableColumns()</c>: whether the lookup table has standard/identifier text columns (or is
    /// one of the known columns); sets <see cref="m_tableName"/> and <see cref="m_keyColumnName"/>.</summary>
    private bool hasSearchableColumns()
    {
        bool retValue = false;

        m_tableName = MQuery.GetZoomTableName(m_columnName);
        m_keyColumnName = MQuery.GetZoomColumnName(m_columnName);

        if (m_columnName == "M_Product_ID"
            || m_columnName == "C_BPartner_ID"
            || m_columnName == "C_Order_ID"
            || m_columnName == "C_Invoice_ID"
            || m_columnName == "M_InOut_ID"
            || m_columnName == "C_Payment_ID"
            || m_columnName == "GL_JournalBatch_ID"
            || m_columnName == "SalesRep_ID")
        {
            retValue = true;
        }
        else
        {
            //	Check Well Known Columns of Table - assumes TableDir
            string query = "SELECT t.TableName, c.ColumnName "
                + "FROM AD_Column c "
                + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID AND t.IsView='N')"
                + " WHERE (c.ColumnName IN ('DocumentNo', 'Value', 'Name') OR c.IsIdentifier='Y')"
                + " AND c.AD_Reference_ID IN (10,14)"
                + " AND EXISTS (SELECT * FROM AD_Column cc WHERE cc.AD_Table_ID=t.AD_Table_ID"
                + " AND cc.IsKey='Y' AND cc.ColumnName=?)";
            try
            {
                using var pstmt = DB.PrepareStatement(query, new object?[] { m_keyColumnName });
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    retValue = true;
                }
            }
            catch (Exception ex)
            {
                log.Severe(query + " - " + ex.Message);
            }
        }

        return retValue;
    }

    /// <summary>Java <c>getDirectAccessSQL(String text)</c>: the direct-access SQL for a unique lookup value, handling
    /// the well-known columns, table references and the standard/identifier columns fallback; returns the SQL with
    /// role access added (or "" when no columns).</summary>
    private string getDirectAccessSQL(string text)
    {
        string columnName = getColumnName() ?? string.Empty;

        var sql = new StringBuilder();
        m_tableName = columnName.Length >= 3 ? columnName.Substring(0, columnName.Length - 3) : columnName;
        m_keyColumnName = columnName;

        if (columnName == "M_Product_ID")
        {
            sql.Append("SELECT M_Product_ID FROM M_Product WHERE (");
            if (text.StartsWith("@", StringComparison.Ordinal) && text.EndsWith("@", StringComparison.Ordinal))
            {
                sql.Append("UPPER(Name) LIKE  ")
                    .Append(DB.To_String(text.Substring(1, text.Length - 2))).Append(")");
            }
            else
            {
                sql.Append("UPPER(Value) LIKE ").Append(DB.To_String(text))
                    .Append(" OR UPPER(Name) LIKE ").Append(DB.To_String(text))
                    .Append(" OR UPPER(SKU) LIKE ").Append(DB.To_String(text))
                    .Append(" OR UPPER(UPC) LIKE ").Append(DB.To_String(text)).Append(")");
            }
        }
        else if (columnName == "C_BPartner_ID")
        {
            sql.Append("SELECT C_BPartner_ID FROM C_BPartner WHERE (");
            //	Put query string in Name if not fully numeric
            if (!Regex.IsMatch(text, @".*\D+.*")) // If text has no non-digit characters ...
            {
                //	search against the Value field
                sql.Append("UPPER(Value) LIKE ").Append(DB.To_String(text));
            }
            else
            {
                //	A few non-digit characters might be in the name. E.g. 451Group, 1st Choice, ...
                sql.Append("UPPER(Name) LIKE ").Append(DB.To_String(text));
            }

            sql.Append(")");
        }
        else if (columnName == "C_Order_ID")
        {
            sql.Append("SELECT C_Order_ID FROM C_Order WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (columnName == "C_Invoice_ID")
        {
            sql.Append("SELECT C_Invoice_ID FROM C_Invoice WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (columnName == "M_InOut_ID")
        {
            sql.Append("SELECT M_InOut_ID FROM M_InOut WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (columnName == "C_Payment_ID")
        {
            sql.Append("SELECT C_Payment_ID FROM C_Payment WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (columnName == "GL_JournalBatch_ID")
        {
            sql.Append("SELECT GL_JournalBatch_ID FROM GL_JournalBatch WHERE UPPER(DocumentNo) LIKE ")
                .Append(DB.To_String(text));
        }
        else if (columnName == "SalesRep_ID")
        {
            sql.Append("SELECT AD_User_ID FROM AD_User WHERE UPPER(Name) LIKE ")
                .Append(DB.To_String(text));
            m_tableName = "AD_User";
            m_keyColumnName = "AD_User_ID";
        }

        //	Predefined
        if (sql.Length > 0)
        {
            string wc = getWhereClause();
            if (wc.Length > 0)
            {
                sql.Append(" AND ").Append(wc);
            }

            sql.Append(" AND IsActive='Y'");
            //	***
            log.Finest(columnName + " (predefined) " + sql);
            return MRole.GetDefault().AddAccessSQL(sql.ToString(),
                m_tableName ?? string.Empty, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        }

        //	Check if it is a Table Reference
        if (m_lookup is MLookup mlookup)
        {
            int AD_Reference_ID = mlookup.GetAD_Reference_Value_ID();
            if (AD_Reference_ID != 0)
            {
                bool isValueDisplayed = false;
                string query = "SELECT kc.ColumnName, dc.ColumnName, t.TableName, rt.IsValueDisplayed "
                    + "FROM AD_Ref_Table rt"
                    + " INNER JOIN AD_Column kc ON (rt.AD_Key=kc.AD_Column_ID)"
                    + " INNER JOIN AD_Column dc ON (rt.AD_Display=dc.AD_Column_ID)"
                    + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID) "
                    + "WHERE rt.AD_Reference_ID=?";

                string? displayColumnName = null;

                try
                {
                    using var pstmt = DB.PrepareStatement(query, new object?[] { AD_Reference_ID });
                    using var rs = pstmt.ExecuteReader();
                    if (rs.Read())
                    {
                        m_keyColumnName = rs.IsDBNull(0) ? null : rs.GetString(0);
                        displayColumnName = rs.IsDBNull(1) ? null : rs.GetString(1);
                        m_tableName = rs.IsDBNull(2) ? null : rs.GetString(2);
                        string t = rs.IsDBNull(3) ? "" : rs.GetString(3);
                        isValueDisplayed = "Y".Equals(t, StringComparison.OrdinalIgnoreCase);
                    }
                }
                catch (Exception e)
                {
                    log.Severe(query + " - " + e.Message);
                }

                if (displayColumnName != null)
                {
                    sql = new StringBuilder();
                    sql.Append("SELECT ").Append(m_keyColumnName)
                        .Append(" FROM ").Append(m_tableName)
                        .Append(" WHERE (UPPER(").Append(displayColumnName)
                        .Append(") LIKE ").Append(DB.To_String(text));
                    if (isValueDisplayed)
                    {
                        sql.Append(" OR UPPER(").Append("Value")
                            .Append(") LIKE ").Append(DB.To_String(text));
                    }

                    sql.Append(")");
                    sql.Append(" AND IsActive='Y'");

                    string wc = getWhereClause();

                    if (wc.Length > 0)
                    {
                        sql.Append(" AND ").Append(wc);
                    }

                    //	***

                    log.Finest(columnName + " (Table) " + sql);

                    return MRole.GetDefault().AddAccessSQL(sql.ToString(),
                        m_tableName ?? string.Empty, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
                }
            } // Table Reference
        } // MLookup

        //	Check Well Known Columns of Table - assumes TableDir
        string columnsQuery = "SELECT t.TableName, c.ColumnName "
            + "FROM AD_Column c "
            + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID AND t.IsView='N') "
            + "WHERE (c.ColumnName IN ('DocumentNo', 'Value', 'Name') OR c.IsIdentifier='Y')"
            + " AND c.AD_Reference_ID IN (10,14)"
            + " AND EXISTS (SELECT * FROM AD_Column cc WHERE cc.AD_Table_ID=t.AD_Table_ID"
            + " AND cc.IsKey='Y' AND cc.ColumnName=?)";
        sql = new StringBuilder();
        try
        {
            using var pstmt = DB.PrepareStatement(columnsQuery, new object?[] { m_keyColumnName });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                if (sql.Length != 0)
                {
                    sql.Append(" OR ");
                }

                m_tableName = rs.IsDBNull(0) ? null : rs.GetString(0);
                sql.Append("UPPER(").Append(rs.IsDBNull(1) ? "" : rs.GetString(1)).Append(") LIKE ").Append(DB.To_String(text));
            }
        }
        catch (Exception ex)
        {
            log.Severe(columnsQuery + " - " + ex.Message);
        }

        //	Return null if nothing found.
        if (sql.Length == 0)
        {
            log.Severe(columnName + " (TableDir) - no standard/identifier columns");
            return "";
        }

        //
        var retValue = new StringBuilder("SELECT ")
            .Append(columnName).Append(" FROM ").Append(m_tableName)
            .Append(" WHERE ").Append(sql)
            .Append(" AND IsActive='Y'");
        string wc2 = getWhereClause();
        if (wc2.Length > 0)
        {
            retValue.Append(" AND ").Append(wc2);
        }

        //	***
        log.Finest(columnName + " (TableDir) " + sql);
        return MRole.GetDefault().AddAccessSQL(retValue.ToString(),
            m_tableName ?? string.Empty, MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
    }

    /// <summary>Java <c>getWhereClause()</c>: the lookup zoom query's where clause plus the lookup validation, parsed
    /// through the context when it contains context variables.</summary>
    private string getWhereClause()
    {
        string whereClause = "";

        if (m_lookup == null)
        {
            return "";
        }

        if (m_lookup.GetZoomQuery() != null)
        {
            whereClause = m_lookup.GetZoomQuery()!.GetWhereClause();
        }

        string? validation = m_lookup.GetValidation();

        if (validation == null)
        {
            validation = "";
        }

        if (whereClause.Length == 0)
        {
            whereClause = validation;
        }
        else if (validation.Length > 0)
        {
            whereClause += " AND " + validation;
        }

        if (whereClause.IndexOf('@') != -1)
        {
            string validated = Env.ParseContext(Env.GetCtx(), m_lookup.GetWindowNo(), whereClause, false);

            if (validated.Length == 0)
            {
                log.Severe(getColumnName() + " - Cannot Parse=" + whereClause);
            }
            else
            {
                log.Fine(getColumnName() + " - Parsed: " + validated);
                return validated;
            }
        }

        return whereClause;
    }

    /// <summary>Java <c>getEvents()</c>: LISTENER_EVENTS.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: "zoom" property zooms; otherwise a new value runs the
    /// action combo.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
        if ("zoom".Equals(evt.getPropertyName()))
        {
            actionZoom(evt.getNewValue());
        }
        else
        {
            if (evt.getNewValue() != null)
            {
                actionCombo(evt.getNewValue());
            }
        }
    }

    /// <summary>Java <c>isShowingDialog()</c>: an info panel is open.</summary>
    public bool isShowingDialog()
    {
        return infoPanel != null;
    }

    /// <summary>Java <c>createBPartner(int windowNo)</c>: a search editor for C_Invoice.C_BPartner_ID (column 3499).</summary>
    public static WSearchEditor? createBPartner(int windowNo)
    {
        const int AD_Column_ID = 3499; //  C_Invoice.C_BPartner_ID
        try
        {
            Lookup lookup = MLookupFactory.Get(Env.GetCtx(), windowNo, 0, AD_Column_ID, DisplayType.Search);
            return new WSearchEditor("C_BPartner_ID", false, false, true, lookup);
        }
        catch (Exception e)
        {
            log.Severe(" - " + e.Message);
        }

        return null;
    }

    /// <summary>Java <c>createProduct(int windowNo)</c>: a search editor for C_InvoiceLine.M_Product_ID (column 3840).</summary>
    public static WSearchEditor? createProduct(int windowNo)
    {
        const int AD_Column_ID = 3840; //  C_InvoiceLine.M_Product_ID
        try
        {
            Lookup lookup = MLookupFactory.Get(Env.GetCtx(), windowNo, 0, AD_Column_ID, DisplayType.Search);
            return new WSearchEditor("M_Product_ID", false, false, true, lookup);
        }
        catch (Exception e)
        {
            log.Severe(" - " + e.Message);
        }

        return null;
    }

    /// <summary>Java <c>set_oldValue()</c>: stores the current value as the old value.</summary>
    public override void set_oldValue()
    {
        m_oldValue = getValue();
    }

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public override object? get_oldValue()
    {
        return m_oldValue;
    }

    /// <summary>Java <c>hasChanged()</c>: true when the old value differs from the current.</summary>
    public override bool hasChanged()
    {
        //	Both or either could be null
        if (getValue() != null)
        {
            if (m_oldValue != null)
            {
                return !m_oldValue.Equals(getValue());
            }
            else
            {
                return true;
            }
        }
        else //	getValue() is null
        {
            if (m_oldValue != null)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }

    /// <summary>Java <c>resetTabInfo()</c>: resets the Env.TAB_INFO context variables of the product/business-partner
    /// info windows.</summary>
    private void resetTabInfo()
    {
        if (m_lookup == null)
        {
            return;
        }

        string? col = m_lookup.GetColumnName(); //	fully qualified name
        if (col != null && col.IndexOf('.') != -1)
        {
            col = col.Substring(col.IndexOf('.') + 1);
        }

        //	TODO : hard-coded
        string[] infoNames;
        if (col == "M_Product_ID")
        {
            infoNames = ["M_Product_ID", "M_AttributeSetInstance_ID", "M_Locator_ID", "M_Lookup_ID"];
        }
        else if (col == "C_BPartner_ID")
        {
            infoNames = ["C_BPartner_ID", "AD_User_ID", "C_BPartner_Location_ID"];
        }
        else
        {
            infoNames = [];
        }

        foreach (string name in infoNames)
        {
            Env.SetContext(Env.GetCtx(), m_lookup.GetWindowNo(), Env.TAB_INFO, name, null);
        }
    }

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
            int windowNo = m_lookup?.GetWindowNo() ?? gridField?.GetWindowNo() ?? 0;
            if ("N".Equals(Env.GetContext(Env.GetCtx(), windowNo, "IsSOTrx")))
            {
                m_isSOTrx = false;
            }
            else
            {
                m_isSOTrx = true;
            }
        }
    }
}
