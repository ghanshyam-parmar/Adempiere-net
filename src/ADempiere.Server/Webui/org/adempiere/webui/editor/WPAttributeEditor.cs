using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.@event;
using org.adempiere.webui.apps;
using org.adempiere.webui.panel;
using org.adempiere.webui.window;

namespace org.adempiere.webui.editor;

/// <summary>
/// Port of <c>org.adempiere.webui.editor.WPAttributeEditor</c> (Java 414 lines): the product-attribute (M_AttributeSetInstance)
/// lookup editor. It renders a PAttributebox with the attribute button and read-only textbox (context popup
/// WEditorPopupMenu + WRecordInfo menu), exposes the attribute where clause ("EXISTS (SELECT * FROM M_Storage ...)"), the
/// value/display and the old-value comparison, and on click opens either the attribute info dialog (search-only mode:
/// InfoPAttributePanel of the enclosing InfoProductPanel, firing a value change with the where clause and display) or the
/// WPAttributeDialog (changing the value, locator on the grid tab, firing the value change and forcing field change when
/// the value did not change); the change/OK events ignore unchanged text; the popup menu handles zoom and change log;
/// read-write state follows the attribute box button; old-value/hasChanged cover value, text and where clause.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>WEditor</c> → the ported <see cref="WEditor"/>; the Java two-argument super constructor
/// <c>WEditor(Component, GridField)</c> is ported by <c>base(GridField)</c> plus <c>setComponent(component)</c>; the
/// 7-argument constructor is the ported <see cref="WEditor"/> overload (the subclass keeps its own
/// <see cref="component"/> instance and synchronises the base component reference).</item>
/// <item>The Java field <c>isReadWrite</c> conflicts with the Java method <c>isReadWrite()</c> in C#: the field is
/// <c>readWriteFlag</c> (documented); the method keeps the Java name.</item>
/// <item><c>MPAttributeLookup.getDisplay(value)</c> → the ported
/// <see cref="MPAttributeLookup.GetDisplay"/>; <c>MColumn.getTable_ID</c>/<c>getColumn_ID</c> →
/// <see cref="MColumn.GetTable_ID"/> (added) / <see cref="MColumn.GetColumn_ID"/>; <c>MProduct.get</c> →
/// <see cref="MProduct.Get"/>; <c>product.getM_AttributeSet_ID()</c> → the generated
/// <see cref="X_M_Product.M_AttributeSet_ID"/> property; <c>MAttributeSet.excludeEntry</c> →
/// <see cref="MAttributeSet.ExcludeEntry"/>; <c>Env.isSOTrx(ctx, windowNo)</c> → <see cref="Env.IsSOTrx(IDictionary{string,object?}?, int)"/>
/// (added).</item>
/// <item><c>Event.getName()</c>/<c>stopPropagation()</c> → the ported <see cref="ZkEvent"/> name ("onClick",
/// "onChange", "onOK"); the ZK propagation stop is not ported (the handler simply returns as Java does after stopping).
/// </item>
/// <item><c>ValueChangeEvent(source, propertyName, oldValue, newValue)</c> (Java order) → the ported
/// <see cref="ValueChangeEvent"/> whose constructor takes (source, propertyName, newValue, oldValue), so the two calls
/// pass their arguments in that order (curText/oldText and getValue()/new object()).</item>
/// <item><c>WPAttributeDialog(...)</c> → the ported 6-argument dialog; <c>InfoPAttributePanel((Window) me)</c> → the
/// ported <see cref="InfoPAttributePanel"/> constructor; the InfoProductPanel ancestor search walks the ported parent
/// chain (<see cref="Component.HtmlBasedComponent.getParent"/>).</item>
/// <item><c>getComponent().getTextbox()</c>/<c>getButton()</c> are nullable in the ported <see cref="EditorBox"/>, so
/// the context/readonly/read-write accesses are null-guarded (the ZK widget is created by the ZK renderer in Java; in
/// the port the box state is kept without a renderer).</item>
/// <item>The old text stored by <c>set_oldValue</c> is the textbox value (<see cref="Textbox.getValue"/>, null when
/// the textbox is absent).</item>
/// </list>
/// </remarks>
public class WPAttributeEditor : WEditor
{
    /// <summary>Java LISTENER_EVENTS (Events.ON_CLICK, ON_CHANGE, ON_OK).</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    private static readonly CLogger log = CLogger.GetCLogger(typeof(WPAttributeEditor));

    /// <summary>Data Value (Java <c>private Object value = new Object()</c>).</summary>
    private object? value = new object();

    /// <summary>Attribute Where Clause.</summary>
    private string? attributeWhere = null;

    /// <summary>Column Name - fixed.</summary>
    private const string columnName = "M_AttributeSetInstance_ID";

    private int windowNo;

    private MPAttributeLookup? attributeLookup;

    private int partnerId;

    private bool isSearchOnly;

    /// <summary>Java field <c>isReadWrite</c> (renamed because the method <see cref="isReadWrite"/> keeps the Java
    /// name in C#).</summary>
    private bool readWriteFlag;

    private WEditorPopupMenu? popupMenu;

    /// <summary>The Grid Tab (added for processCallout).</summary>
    private GridTab? gridTabAttribute;

    /// <summary>The Grid Field (added for processCallout).</summary>
    private GridField? gridFieldAttribute;

    /// <summary>Calling Window Info.</summary>
    private int columnId = 0;

    /// <summary>Record the value for comparison at a point in the future.</summary>
    private object? oldValue;

    private object? oldText;

    private string? oldWhere;

    /// <summary>No Instance Key.</summary>
    private const int NO_INSTANCE = 0;

    /// <summary>The PAttributebox component (Java <c>getComponent()</c>).</summary>
    public Component.PAttributebox component { get; } = new();

    /// <summary>Java <c>WPAttributeEditor(GridTab gridTab, GridField gridField)</c>: takes the lookup from the field,
    /// the window number and the column id, sets the read-write flag false and initialises the components.</summary>
    public WPAttributeEditor(GridTab gridTab, GridField GridField) : base(GridField)
    {
        setComponent(component);
        gridTabAttribute = gridTab;
        windowNo = GridField?.GetWindowNo() ?? 0;
        attributeLookup = GridField?.GetLookup() as MPAttributeLookup;
        columnId = GridField?.GetAD_Column_ID() ?? 0;
        readWriteFlag = false;
        gridFieldAttribute = GridField;
        initComponents();
    }

    /// <summary>
    /// Java <c>WPAttributeEditor(GridTab gridTab, boolean mandatory, boolean isReadOnly, boolean isUpdatable, int
    /// windowNo, MPAttributeLookup attributeLookup, boolean isSearchOnly)</c>: creates the attribute box editor with
    /// the fixed column name; the lookup must not be null (ArgumentException); when a grid tab is given, the field of
    /// the fixed column name is looked up (the port keeps Java's guard on the super grid field for the column id).
    /// </summary>
    public WPAttributeEditor(GridTab? gridTab, bool mandatory, bool isReadOnly, bool isUpdatable, int windowNo,
        MPAttributeLookup? attributeLookup, bool isSearchOnly)
        : base(new Component.PAttributebox(), columnName, null, null, mandatory, isReadOnly, isUpdatable)
    {
        if (attributeLookup == null)
        {
            throw new ArgumentException("Lookup cannot be null");
        }

        setComponent(component);
        gridTabAttribute = gridTab;
        //  m_text.setName("VPAttribute Text - " + m_columnName);
        //  m_button.setName("VPAttribute Button - " + m_columnName);
        this.windowNo = windowNo;
        this.attributeLookup = attributeLookup;
        this.isSearchOnly = isSearchOnly;
        readWriteFlag = !isReadOnly && isUpdatable;
        gridFieldAttribute = gridField;
        if (this.gridTabAttribute != null)
        {
            var field = this.gridTabAttribute.GetField(columnName);
            if (gridField != null)
            {
                columnId = field?.GetAD_Column_ID() ?? 0;
            }
        }

        initComponents();
    }

    /// <summary>Java private <c>initComponents()</c>: attribute button image and click/change listeners, partner from
    /// the window context, popup menu (zoom only) as the textbox context, enabled state and read-only textbox,
    /// WRecordInfo menu when the grid field has a grid tab, initial value NO_INSTANCE and old value.</summary>
    private void initComponents()
    {
        getComponent().setButtonImage("images/PAttribute10.png");
        getComponent().addEventListener("onClick", this);
        getComponent().addEventListener("onChange", this);

        this.partnerId = Env.GetContextAsInt(Env.GetCtx(), this.windowNo, "C_BPartner_ID");

        //  Popup
        popupMenu = new WEditorPopupMenu(true, false, false);
        getComponent().getTextbox()?.setContext(popupMenu.getId());
        //  Don't allow direct entry in the text box
        getComponent().setEnabled(this.readWriteFlag);  //  Enable the control - sets the text box to read/write
        getComponent().getTextbox()?.setReadonly(true); //  Disable the text box
        if (gridField != null && gridField.GetGridTab() != null)
        {
            WRecordInfo.addMenu(popupMenu);
        }

        setValue(NO_INSTANCE);
        set_oldValue();
    }

    /// <inheritdoc />
    public override WEditorPopupMenu? getPopupMenu()
    {
        return popupMenu;
    }

    /// <inheritdoc />
    public override Component.PAttributebox getComponent()
    {
        return component;
    }

    /// <summary>Java <c>setValue(Object value)</c>: null/NO_INSTANCE clears the text and where clause; the same value
    /// is ignored; otherwise the lookup display is loaded and the attribute where clause built.</summary>
    public override void setValue(object? value)
    {
        if (value == null || (value is int i && i == NO_INSTANCE))
        {
            getComponent().setText("");
            this.value = value;
            this.attributeWhere = "";
            return;
        }

        //  The same
        if (Equals(value, this.value))
        {
            return;
        }

        //  new value
        log.Fine("Value=" + value);
        this.value = value;
        getComponent().setText(this.attributeLookup?.GetDisplay(value));  //  loads value
        this.attributeWhere = "EXISTS (SELECT * FROM M_Storage s "
            + "WHERE s.M_AttributeSetInstance_ID=" + value
            + " AND s.M_Product_ID=p.M_Product_ID)";
    }  //  setValue

    /// <summary>Java <c>getAttributeWhere()</c>: the attribute where clause.</summary>
    public string? getAttributeWhere()
    {
        return this.attributeWhere;
    }  //  getAttributeWhere()

    /// <inheritdoc />
    public override object? getValue()
    {
        return this.value;
    }

    /// <inheritdoc />
    public override string getDisplay()
    {
        return getComponent().getText() ?? string.Empty;
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: change/OK events return (stop propagation) when the text equals the old
    /// display text (or both are null); a click opens the attribute dialog.
    /// </summary>
    public override void onEvent(object? eventArg)
    {
        var zkEvent = eventArg as ZkEvent;
        var eventName = zkEvent?.getName();

        if (eventName == "onChange" || eventName == "onOK")
        {
            var newTextEvent = getComponent().getText();
            string? oldTextEvent = null;
            if (this.value != null)
            {
                oldTextEvent = this.attributeLookup?.GetDisplay(value);
            }

            if (oldTextEvent != null && newTextEvent != null && oldTextEvent.Equals(newTextEvent))
            {
                //  Java: event.stopPropagation();
                return;
            }

            if (oldTextEvent == null && newTextEvent == null)
            {
                //  Java: event.stopPropagation();
                return;
            }
        }
        else if (eventName == "onClick")
        {
            cmd_dialog();
        }
    }

    /// <summary>Java private <c>cmd_dialog()</c>: opens the attribute info dialog (search-only) or the attribute
    /// dialog, updates the value/locator/where clause and fires the value change (and forces the field change when the
    /// attribute instance id is unchanged).</summary>
    private void cmd_dialog()
    {
        //
        int oldValueInt = 0;
        try
        {
            var current = getValue();
            if (current is int oldInt)
            {
                oldValueInt = oldInt;
            }
            else if (current is decimal oldDec)
            {
                oldValueInt = (int)oldDec;
            }
        }
        catch (Exception)
        {
            //  Possible Invalid Cast exception if getValue() return new instance of Object.
        }

        var attributeSetInstanceId = oldValueInt;
        var productId = 0;
        var productBOMId = 0;
        if (this.gridTabAttribute != null)
        {
            productId = Env.GetContextAsInt(Env.GetCtx(), this.windowNo, this.gridTabAttribute.GetTabNo(), "M_Product_ID");
            productBOMId = Env.GetContextAsInt(Env.GetCtx(), this.windowNo, this.gridTabAttribute.GetTabNo(), "M_ProductBOM_ID");
        }
        else
        {
            productId = Env.GetContextAsInt(Env.GetCtx(), this.windowNo, "M_Product_ID");
            productBOMId = Env.GetContextAsInt(Env.GetCtx(), this.windowNo, "M_ProductBOM_ID");
        }

        var locatorId = -1;

        log.Config("M_Product_ID=" + productId + "/" + productBOMId
            + ",M_AttributeSetInstance_ID=" + attributeSetInstanceId);

        //  M_Product.M_AttributeSetInstance_ID = 8418
        var productWindow = this.columnId == MColumn.GetColumn_ID(MProduct.Table_Name, MProduct.COLUMNNAME_M_AttributeSetInstance_ID);

        //  Exclude ability to enter ASI
        var exclude = true;

        if (productId != 0)
        {
            var product = MProduct.Get(Env.GetCtx(), productId);
            if (product != null)
            {
                var attributeSetId = product.M_AttributeSet_ID;
                if (attributeSetId != 0)
                {
                    var tableId = MColumn.GetTable_ID(Env.GetCtx(), this.columnId, null);
                    var mas = MAttributeSet.Get(Env.GetCtx(), attributeSetId);
                    exclude = mas?.ExcludeEntry(tableId, Env.IsSOTrx(Env.GetCtx(), this.windowNo)) ?? true;
                }
            }
        }

        var changed = false;
        if (productBOMId != 0)  //  Use BOM Component
        {
            productId = productBOMId;
        }

        //
        //  If the VPAttribute component is in a dialog, use the search
        if (this.isSearchOnly)
        {
            //  Determine if the component is associated with the InfoProduct window
            var me = this.component.getParent();
            while (me != null)
            {
                if (me is InfoProductPanel)
                {
                    break;
                }

                me = (me as Component.HtmlBasedComponent)?.getParent();
            }

            //
            var attributePanel = new InfoPAttributePanel(me as Component.Window);
            this.attributeWhere = attributePanel.getWhereClause();
            var oldText = getComponent().getText();
            getComponent().setText(attributePanel.getDisplay());
            var curText = getComponent().getText();
            //
            var changeEvent = new ValueChangeEvent(this, this.getColumnName(), curText, oldText);
            this.fireValueChange(changeEvent);
        }
        else
        {
            if (!productWindow && (productId == 0 || exclude))
            {
                changed = true;
                getComponent().setText(null);
                attributeSetInstanceId = 0;
            }
            else
            {
                var vad = new WPAttributeDialog(
                    attributeSetInstanceId, productId, this.partnerId,
                    productWindow, gridFieldAttribute?.GetAD_Column_ID() ?? 0, this.windowNo);
                if (vad.isChanged())
                {
                    getComponent().setText(vad.getM_AttributeSetInstanceName());
                    attributeSetInstanceId = vad.getM_AttributeSetInstance_ID();
                    if (this.gridTabAttribute != null && !productWindow && vad.getM_Locator_ID() > 0)
                    {
                        this.gridTabAttribute.SetValue("M_Locator_ID", vad.getM_Locator_ID());
                    }

                    changed = true;
                }
            }
        }

        //  Set Value
        if (changed)
        {
            log.Finest("Changed M_AttributeSetInstance_ID=" + attributeSetInstanceId);
            this.value = new object();  //  force re-query display
            if (attributeSetInstanceId == 0)
            {
                setValue(null);
            }
            else
            {
                setValue(attributeSetInstanceId);
            }

            //  Change Locator
            if (this.gridTabAttribute != null && locatorId > 0)
            {
                log.Finest("Change M_Locator_ID=" + locatorId);
                this.gridTabAttribute.SetValue("M_Locator_ID", locatorId);
            }

            //
            var columnName = "M_AttributeSetInstance_ID";
            if (this.gridFieldAttribute != null)
            {
                columnName = this.gridFieldAttribute.GetColumnName();
            }

            var vce = new ValueChangeEvent(this, columnName, getValue(), new object());
            this.fireValueChange(vce);
            //
            if (attributeSetInstanceId == oldValueInt && this.gridTabAttribute != null && this.gridFieldAttribute != null)
            {
                //  force Change - user does not realize that embedded object is already saved.
                this.gridTabAttribute.ProcessFieldChange(gridField!);
            }
        }  //  change
    }  //  cmd_file

    /// <inheritdoc />
    public override string[] getEvents()
    {
        return LISTENER_EVENTS;
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: zoom event → actionZoom; change-log event → WRecordInfo.start
    /// of the grid field.</summary>
    public void onMenu(ContextMenuEvent evt)
    {
        if (WEditorPopupMenu.ZOOM_EVENT.Equals(evt.getContextEvent()))
        {
            actionZoom();
        }
        else if (WEditorPopupMenu.CHANGE_LOG_EVENT.Equals(evt.getContextEvent()))
        {
            WRecordInfo.start(gridField!);
        }
    }

    /// <summary>Java <c>actionZoom()</c>: AEnv.actionZoom of the attribute lookup and current value.</summary>
    public void actionZoom()
    {
        AEnv.actionZoom(attributeLookup, getValue());
    }

    /// <inheritdoc />
    public override bool isReadWrite()
    {
        return getComponent().getButton()?.isEnabled() ?? getComponent().isEnabled();
    }

    /// <inheritdoc />
    public override void setReadWrite(bool readWrite)
    {
        getComponent().setEnabled(readWrite);

        getComponent().getTextbox()?.setReadonly(true);
    }

    /// <summary>Java <c>set_oldValue()</c>: stores the old value, textbox value and where clause.</summary>
    public override void set_oldValue()
    {
        this.oldValue = getValue();
        this.oldText = getComponent().getTextbox()?.getValue();
        this.oldWhere = this.attributeWhere;
    }

    /// <summary>Java <c>get_oldValue()</c>: the old value.</summary>
    public override object? get_oldValue()
    {
        return this.oldValue;
    }

    /// <summary>Java <c>hasChanged()</c>: compares the current value against the old value (either null), then the
    /// textbox value against the old text, then the where clause against the old where clause.</summary>
    public override bool hasChanged()
    {
        //  Both or either could be null
        if (getValue() != null)
        {
            if (this.oldValue != null)
            {
                return !this.oldValue.Equals(getValue());
            }
            else
            {
                return true;
            }
        }
        else  //  getValue() is null
        {
            if (this.oldValue != null)
            {
                return true;
            }
        }

        var textValue = getComponent().getTextbox()?.getValue();
        if (textValue != null)
        {
            if (this.oldText != null)
            {
                return !this.oldText.Equals(textValue);
            }
            else
            {
                return true;
            }
        }
        else  //  m_text is null
        {
            if (this.oldText != null)
            {
                return true;
            }
        }

        if (this.attributeWhere != null)
        {
            if (this.oldWhere != null)
            {
                return !this.oldWhere.Equals(attributeWhere);
            }
            else
            {
                return true;
            }
        }
        else  //  m_pAttributeWhere is null
        {
            if (this.oldWhere != null)
            {
                return true;
            }
        }

        return false;
    }
}
