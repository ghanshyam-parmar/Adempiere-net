using Adempiere.Controller.Form;
using Compiere.Model.Lookup;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WBOMDrop</c> (556 J): the Drop BOM custom form. It allows the user to select
/// a BOM and drop it into a draft document; the form has a selection panel where the BOM is selected and a product
/// selection panel where individual lines can be selected and quantities adjusted. The logic is driven by the ported
/// <see cref="BOMDropController"/> through the <see cref="BOMDropForm"/> contract.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The ZK widgets (Groupbox, Caption, Radiogroup, Hbox, Vbox, Separator, Borderlayout regions) are represented by
/// minimal state stand-ins in the component namespace; the visual rendering is not ported.</item>
/// <item><c>org.compiere.process.ProcessInfo</c> → the ported <see cref="ProcessInfo"/> with PascalCase accessors
/// (<c>GetTable_ID()</c>, <c>GetWindowNo()</c>, <c>SetInterfaceType(...)</c>). <c>ADForm.getProcessInfo()</c> returns
/// <see cref="object"/> in the port, so the override uses a covariant <see cref="ProcessInfo"/> return and falls back to
/// the same zero-id process info with the ZK interface type as Java.</item>
/// <item><c>setProcessInfo(ProcessInfo)</c> → override of the ported <c>ADForm.setProcessInfo(object)</c> (the base
/// signature); the argument is forwarded unchanged and <see cref="initForm"/> is run afterwards, as in Java.</item>
/// <item><c>org.compiere.swing.CEditor</c> → the ported <see cref="CEditor"/> (now in Core). The ported editors
/// implement it through explicit members on the base <c>WEditor</c>; the Java <c>getLabel().rightAlign()</c> call
/// returns the ported right-aligned wrapper and is appended to the <c>Row</c>.</item>
/// <item><c>((HtmlBasedComponent) ...).setWidth("100%")</c> → the ported NumberBox carries the ZK size state directly
/// (<c>getComponent()?.setWidth("100%")</c>) and the lookup components expose <c>setWidth</c>; the UOM editor is
/// pattern-matched to its Combobox/Searchbox component.</item>
/// <item><c>HashMap</c>/<c>ArrayList</c> → <see cref="Dictionary{TKey,TValue}"/>/<see cref="List{T}"/>; <c>BigDecimal</c>
/// → <see cref="decimal"/>; <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.</item>
/// <item><c>Events.ON_CLICK</c> is passed as the string <c>"onClick"</c> (the ported ConfirmPanel API takes the event
/// name); <c>onEvent(Event)</c> receives the button id (<c>"Ok"</c>/<c>"Cancel"</c>), the ported button or a
/// <c>ZkEvent</c>.</item>
/// <item><c>FDialog.info(...)</c> records the last message in the ported FDialog (the UI layer raises the message box);
/// <c>SessionManager.getAppDesktop().closeActiveWindow()</c> goes through the ported <c>IDesktop</c> interface, as in the
/// other ported forms.</item>
/// <item><c>dispose()</c> overrides <c>ADForm.dispose()</c>; the <see cref="BOMDropForm"/> <see cref="IDisposable"/>
/// member routes through it so the controller's <c>form.Dispose()</c> reaches the same Java logic.</item>
/// <item>The unqualified BOMDropForm constants of Java are qualified with <c>BOMDropForm.</c> (C# requires it).</item>
/// </list>
/// </remarks>
public class WBOMDrop : ADForm, BOMDropForm, Adempiere.Exceptions.ValueChangeListener
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WBOMDrop));

    /// <summary>List of button groups to control radio buttons (Java <c>buttonGroups</c>).</summary>
    private readonly Dictionary<object, Radiogroup> buttonGroups = [];

    /// <summary>List option groups matching BOM Line features (Java <c>optionGroups</c>).</summary>
    private readonly List<object> optionGroups = [];

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private ConfirmPanel confirmPanel = new(true);

    /// <summary>The BOM selection grid (Java <c>selectionPanel</c>).</summary>
    private readonly Grid selectionPanel = GridFactory.newGridLayout();

    /// <summary>The BOM selection group box (Java <c>selectBOMPanel</c>).</summary>
    private readonly Groupbox selectBOMPanel = new();

    /// <summary>The BOM item selection group box (Java <c>selectBOMItemsPanel</c>).</summary>
    private readonly Groupbox selectBOMItemsPanel = new();

    /// <summary>The BOM item header box (Java <c>bomItemsHeader</c>).</summary>
    private readonly Hbox bomItemsHeader = new();

    /// <summary>The controller of this form (Java <c>controller</c>).</summary>
    private BOMDropController controller;

    /// <summary>The rows of the selection grid (Java <c>rows</c>).</summary>
    private Rows? rows;

    /// <summary>The current column in the selection grid (Java <c>currentCol</c>).</summary>
    private int currentCol;

    /// <summary>The current BOM item line box (Java <c>boxBOMItem</c>).</summary>
    private Hbox? boxBOMItem;

    /// <summary>The caption of the BOM item panel (Java <c>selectProductTitle</c>).</summary>
    private Caption? selectProductTitle;

    /// <summary>Preferred window width (Java <c>WINDOW_WIDTH</c>).</summary>
    private const int WINDOW_WIDTH = 600;

    /// <summary>Preferred window height (Java <c>WINDOW_HEIGHT</c>).</summary>
    private const int WINDOW_HEIGHT = 500;

    /// <summary>Java <c>WBOMDrop()</c>: creates the controller.</summary>
    public WBOMDrop()
        : base()
    {
        controller = new BOMDropController(this);
    }

    /// <summary>Java <c>initForm()</c>: (re)builds the form layout and initialises the controller. It is called again
    /// when the process info is set; everything is cleared first to avoid duplications and id collisions.</summary>
    protected override void initForm()
    {
        log.Info("");

        //  This initForm() method needs to be called when the process info data is set.
        //  As the form is initialized when it's created, and then the process info is set,
        //  this method can get called several times. There is no harm in this but,
        //  in case, clear everything to prevent duplications and ID space collisions.

        this.getChildren().Clear();
        bomItemsHeader.getChildren().Clear();
        selectBOMPanel.getChildren().Clear();
        selectBOMItemsPanel.getChildren().Clear();
        selectionPanel.getChildren().Clear();

        if (getProcessInfo().GetTable_ID() != 0)
        {
            // In a dialog, set the height and width
            this.setHeight(WINDOW_HEIGHT + "px");
            this.setWidth(WINDOW_WIDTH + "px");
        }

        var mainPanel = new Panel();
        mainPanel.setHeight("100%");
        this.appendChild(mainPanel);
        this.setBorder("normal");

        var mainLayout = new Borderlayout();
        mainPanel.appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");

        bomItemsHeader.setHeight("15px"); // Hardcoded
        bomItemsHeader.setWidth("100%");
        var north = new North();
        var northBox = new Vbox();
        northBox.setWidth("100%");
        northBox.appendChild(selectBOMPanel);
        northBox.appendChild(bomItemsHeader);
        north.appendChild(northBox);
        mainLayout.appendChild(north);

        var south = new South();
        confirmPanel = new ConfirmPanel(true);
        confirmPanel.addActionListener("onClick", this);
        south.appendChild(confirmPanel);

        mainLayout.appendChild(south);

        var center = new Center();
        center.appendChild(selectBOMItemsPanel);
        center.setBorder("none");
        center.setFlex(true);
        center.setAutoscroll(true);
        mainLayout.appendChild(center);

        var caption = new Caption(Msg.GetMsg(Env.GetCtx(), BOMDropForm.MSG_SELECTIONPANEL));
        selectBOMPanel.appendChild(caption);
        selectBOMPanel.appendChild(selectionPanel);
        rows = selectionPanel.newRows();

        selectProductTitle = new Caption(Msg.Translate(Env.GetCtx(), BOMDropForm.MSG_SELECTBOMLINES));
        selectBOMItemsPanel.appendChild(selectProductTitle);

        selectBOMItemsPanel.setVisible(false); // Initially

        buttonGroups.Clear();
        optionGroups.Clear();

        controller.Init(getProcessInfo(), getProcessInfo().GetWindowNo());
    } //	initForm

    /// <summary>Java <c>dispose()</c>: a process info with a table id is a form (base dispose), otherwise the form is a
    /// window and the active desktop window is closed.</summary>
    public override void dispose()
    {
        // If the process info has a table ID, we're a form.
        // If not, we're a window.  There may be a better way to
        // tell the difference.
        if (getProcessInfo().GetTable_ID() != 0)
        {
            base.dispose();
        }
        else
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }
        }
    } //	dispose

    /// <summary><see cref="BOMDropForm"/> disposal (Java <c>dispose()</c>): routes the controller's
    /// <c>form.Dispose()</c> to <see cref="dispose"/>.</summary>
    void IDisposable.Dispose() => dispose();

    /// <summary>Java <c>onEvent(Event e)</c>: OK calls <c>confirmOK</c>, Cancel calls <c>confirmCancel</c>. The event
    /// may be the button id string, the ported button, or a <c>ZkEvent</c>.</summary>
    public override void onEvent(object? e)
    {
        object? target;
        if (e is org.adempiere.webui.@event.ZkEvent zkEvent)
        {
            target = zkEvent.getTarget();
            log.Config(zkEvent.getName() ?? string.Empty);
        }
        else
        {
            target = e;
        }

        if (target is string targetId)
        {
            log.Config(targetId);
            target = confirmPanel.getButton(targetId);
        }
        else if (target is Button button)
        {
            log.Config(button.getId() ?? string.Empty);
        }
        else
        {
            log.Config(e?.ToString() ?? string.Empty);
        }

        //	OK
        if (confirmPanel.getButton(ConfirmPanel.A_OK) is { } okButton && ReferenceEquals(okButton, target))
        {
            controller.ConfirmOK();
        }
        else if (confirmPanel.getButton(ConfirmPanel.A_CANCEL) is { } cancelButton
                 && ReferenceEquals(cancelButton, target))
        {
            controller.ConfirmCancel();
        }
    } //	onEvent

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c> - not used.</summary>
    public void valueChange(Adempiere.Exceptions.ValueChangeEvent evt)
    {
        // Not used
    }

    /// <summary><see cref="Adempiere.Exceptions.ValueChangeListener"/> explicit member (Java <c>valueChange</c>).</summary>
    void Adempiere.Exceptions.ValueChangeListener.ValueChange(Adempiere.Exceptions.ValueChangeEvent evt)
        => valueChange(evt);

    /// <summary>Java <c>createSelectionEditor(int displayType, MLookup lookup, String columnName, String name,
    /// String description, int rowNo, int colNo)</c>: creates the editor in the selection grid at the given row/column,
    /// inserting empty labels for skipped columns.</summary>
    public CEditor createSelectionEditor(int displayType, MLookup? lookup, string columnName, string? name,
        string? description, int rowNo, int colNo)
    {
        if (DisplayType.IsLookup(displayType) || displayType == DisplayType.ID)
        {
            var selectionRows = rows ??= selectionPanel.newRows();
            while (selectionRows.Children.Count <= rowNo)
            {
                _ = selectionRows.newRow();
                currentCol = 0;
            }

            var row = (Row)selectionRows.Children[rowNo]!;
            while (currentCol < colNo)
            {
                row.appendChild(new Label(""));
                currentCol++;
            }

            WEditor? editor = null;
            if (displayType == DisplayType.TableDir ||
                displayType == DisplayType.Table || displayType == DisplayType.List
                || displayType == DisplayType.ID)
            {
                editor = new WTableDirEditor(lookup!, name, description, false, false, true);
            }
            else if (displayType == DisplayType.Search)
            {
                editor = new WSearchEditor(lookup!, name, description, false, false, true);
            }

            if (editor != null)
            {
                row.appendChild(editor.getLabel()?.rightAlign());
                row.appendChild(editor.getComponent());
                currentCol += 2;
            }

            return editor!;
        }
        else if (DisplayType.IsNumeric(displayType))
        {
            var selectionRows = rows ??= selectionPanel.newRows();
            while (selectionRows.Children.Count <= rowNo)
            {
                _ = selectionRows.newRow();
                currentCol = 0;
            }

            var row = (Row)selectionRows.Children[rowNo]!;
            while (currentCol < colNo)
            {
                row.appendChild(new Label(""));
                currentCol++;
            }

            var editor = new WNumberEditor(columnName, false, false, true, DisplayType.Integer, name);
            row.appendChild(editor.getLabel()?.rightAlign());
            row.appendChild(editor.getComponent());
            currentCol += 2;

            return editor;
        }
        else if (DisplayType.YesNo == displayType)
        {
            var selectionRows = rows ??= selectionPanel.newRows();
            while (selectionRows.Children.Count <= rowNo)
            {
                _ = selectionRows.newRow();
                currentCol = 0;
            }

            var row = (Row)selectionRows.Children[rowNo]!;
            while (currentCol < colNo)
            {
                row.appendChild(new Label(""));
                currentCol++;
            }

            var editor = new WYesNoEditor(columnName, name, description, false, false, true);

            row.appendChild(editor.getComponent());
            currentCol++;

            return editor;
        }

        throw new ArgumentException("Unhandled display type " + displayType);
    } //  createSelectionEditor

    /// <summary>Java <c>enableConfirmOK(boolean enable)</c>: enables/disables the confirm panel's OK button.</summary>
    public void enableConfirmOK(bool enable)
    {
        confirmPanel.setEnabled(ConfirmPanel.A_OK, enable);
    }

    /// <summary>Java <c>showDialog(String message, String result)</c>: shows the FDialog info message.</summary>
    public void showDialog(string? message, string? result)
    {
        FDialog.info(this.getWindowNo(), this, message, result);
    }

    /// <summary>Java <c>clearBOMList()</c>: clears the BOM item panel, restores its title and hides the list.</summary>
    public void clearBOMList()
    {
        selectBOMItemsPanel.getChildren().Clear();
        selectBOMItemsPanel.appendChild(selectProductTitle);
        selectBOMItemsPanel.setVisible(false);
        bomItemsHeader.setVisible(false);
        buttonGroups.Clear();
        optionGroups.Clear();
    }

    /// <summary>Java <c>sizeIt()</c> - not used.</summary>
    public void sizeIt()
    {
        // Not used
    }

    /// <summary>Java <c>updateFeatureCaption(Object feature, String caption)</c>: sets the caption label of a feature
    /// group.</summary>
    public void updateFeatureCaption(object? feature, string? caption)
    {
        if (feature is Groupbox group)
        {
            var cap = group.getCaption();
            cap?.setLabel(caption);
        }
    }

    /// <summary>Java <c>createFeature(String featureKey, String featureName)</c>: creates a collapsible group box for the
    /// BOM items of a feature and returns it as the feature handle.</summary>
    public object createFeature(string featureKey, string? featureName)
    {
        // Create a group box to show the items
        var caption = new Caption(featureName);
        caption.setStyle("cursor: pointer");
        var optionGroup = new Groupbox();
        optionGroup.setMold("3d");
        optionGroup.appendChild(caption);
        optionGroup.setLegend(false);
        optionGroup.setContentStyle("border-style: solid; border-color: lightgray; border-width: 0px 1px 1px 1px; border-radius: 0px 0px 5px 5px;");
        optionGroup.setTooltiptext(Msg.Translate(Env.GetCtx(), BOMDropForm.MSG_ClickToOpen));
        optionGroup.setClosable(true);
        optionGroup.setOpen(false);

        if (selectBOMItemsPanel.getChildren().Count == 0)
        {
            selectBOMItemsPanel.appendChild(new Separator());
        }

        selectBOMItemsPanel.appendChild(optionGroup);

        return optionGroup;
    }

    /// <summary>Java <c>addCheck(Object feature, String itemType, String name)</c>: adds a check or radio editor as the
    /// first item of a new BOM line; returns <see langword="null"/> for an unhandled item type.</summary>
    public CEditor? addCheck(object? feature, string itemType, string name)
    {
        boxBOMItem = new Hbox();
        boxBOMItem.setWidth("100%");
        boxBOMItem.setWidths("50%,25%,25%");

        if (BOMDropForm.ITEMTYPE_CHECK.Equals(itemType, StringComparison.Ordinal))
        {
            var title = "";
            var cb = new WYesNoEditor(name, name, title, false, feature == null, true);
            boxBOMItem.appendChild(cb.getComponent());

            if (feature is Groupbox optionGroup)
            {
                // Append the boxQty to the feature group
                optionGroup.appendChild(boxBOMItem);
                cb.setValue(false);
                cb.getComponent()?.setEnabled(true);
            }
            else
            {
                // Append the boxQty to the panel
                cb.setValue(true);
                cb.setReadWrite(false);
                cb.getComponent()?.setEnabled(true);
                if (selectBOMItemsPanel.getChildren().Count == 0)
                {
                    selectBOMItemsPanel.appendChild(new Separator());
                }

                selectBOMItemsPanel.appendChild(boxBOMItem);
            }

            return cb;
        }
        else if (BOMDropForm.ITEMTYPE_RADIO.Equals(itemType, StringComparison.Ordinal))
        {
            if (feature is not Groupbox optionGroup)
            {
                throw new ArgumentException("Can't have radiobutton type without a group!");
            }

            var title = "";
            var rb = new WRadioEditor(name, name, title, false, false, true);

            if (!buttonGroups.TryGetValue(optionGroup, out var radioGroup))
            {
                radioGroup = new Radiogroup();
                optionGroup.appendChild(radioGroup);
                buttonGroups[optionGroup] = radioGroup;
                rb.setValue(true); // Select the first one
            }

            optionGroup.appendChild(radioGroup);
            radioGroup.appendChild(boxBOMItem);
            boxBOMItem.appendChild(rb.getComponent());
            rb.addValueChangeListener(controller);

            return rb;
        }
        else
        {
            log.Severe("Unhandled Item type: " + itemType);
        }

        return null;
    } //  addCheck

    /// <summary>Java <c>addQty(Object feature, BigDecimal qty)</c>: adds the quantity editor to the current BOM line.</summary>
    public CEditor addQty(object? feature, decimal qty)
    {
        var qtyEditor = new WNumberEditor("qty", false, false, true, DisplayType.Quantity, "");
        qtyEditor.setValue(qty);
        //	Java: ((HtmlBasedComponent) qtyEditor.getComponent()).setWidth("100%")
        qtyEditor.getComponent()?.setWidth("100%");
        boxBOMItem?.appendChild(qtyEditor.getComponent());
        return qtyEditor;
    }

    /// <summary>Java <c>addUOM(Object feature, MLookup uomLookup, int c_uom_id)</c>: adds the UOM lookup editor to the
    /// current BOM line, selects the given UOM and registers the controller as value-change listener.</summary>
    public CEditor? addUOM(object? feature, MLookup? uomLookup, int c_uom_id)
    {
        var name = "";
        var description = "";
        var displayType = uomLookup?.GetDisplayType() ?? 0;
        WEditor? uomEditor = null;
        if (displayType == DisplayType.TableDir ||
            displayType == DisplayType.Table || displayType == DisplayType.List
            || displayType == DisplayType.ID)
        {
            uomEditor = new WTableDirEditor(uomLookup!, name, description, true, false, true);
        }
        else if (displayType == DisplayType.Search)
        {
            uomEditor = new WSearchEditor(uomLookup!, name, description, true, false, true);
        }

        if (uomEditor != null)
        {
            uomEditor.setValue(c_uom_id);
            uomEditor.addValueChangeListener(controller);
            //	Java: ((HtmlBasedComponent) uomEditor.getComponent()).setWidth("100%")
            if (uomEditor.getComponent() is Combobox uomCombobox)
            {
                uomCombobox.setWidth("100%");
            }
            else if (uomEditor.getComponent() is EditorBox uomEditorBox)
            {
                uomEditorBox.setWidth("100%");
            }

            boxBOMItem?.appendChild(uomEditor.getComponent());
        }

        return uomEditor;
    } //  addUOM

    /// <summary>Java <c>enableBOMList()</c>: shows the BOM item panel and its header.</summary>
    public void enableBOMList()
    {
        selectBOMItemsPanel.setVisible(true);
        bomItemsHeader.setVisible(true);
    }

    /// <summary>Java <c>setBOMListHeaders(String checkName, String productName, String qtyName, String uomName)</c>:
    /// rebuilds the four column labels of the BOM item header.</summary>
    public void setBOMListHeaders(string? checkName, string? productName, string? qtyName, string? uomName)
    {
        bomItemsHeader.getChildren().Clear();
        bomItemsHeader.setWidth("100%");
        bomItemsHeader.setWidths("10%, 40%,25%,25%");

        var selectLabel = new Label(checkName);
        var nameLabel = new Label(productName);
        var qtyLabel = new Label(qtyName);
        var uomLabel = new Label(uomName);
        bomItemsHeader.appendChild(selectLabel);
        bomItemsHeader.appendChild(nameLabel);
        bomItemsHeader.appendChild(qtyLabel);
        bomItemsHeader.appendChild(uomLabel);
    }

    /// <summary>Java <c>getProcessInfo()</c>: the process info, falling back to a zero-id process info flagged as ZK
    /// when none was set.</summary>
    public override ProcessInfo getProcessInfo()
    {
        var info = base.getProcessInfo() as ProcessInfo;
        if (info == null)
        {
            info = new ProcessInfo("", 0, 0, 0);
            info.SetInterfaceType(ProcessInfo.INTERFACE_TYPE_ZK);
            base.setProcessInfo(info);
        }

        return info;
    }

    /// <summary>Java <c>setProcessInfo(ProcessInfo pi)</c>: stores the process info (through the base
    /// <c>setProcessInfo(object)</c> signature) and re-runs <see cref="initForm"/>.</summary>
    public override void setProcessInfo(object? pi)
    {
        base.setProcessInfo(pi);
        initForm();
    }

    /// <summary>Java <c>setProcessInfo(ProcessInfo pi)</c> overload: keeps the Java signature for strong-typed callers
    /// and forwards to the <c>ADForm.setProcessInfo(object)</c> override above (store + <see cref="initForm"/>).</summary>
    public void setProcessInfo(ProcessInfo pi) => setProcessInfo((object?)pi);

    //	--- BOMDropForm: the contract's PascalCase members route to the Java-named methods above. ---

    /// <inheritdoc />
    CEditor BOMDropForm.CreateSelectionEditor(int displayType, MLookup? lookup, string columnName, string? name,
        string? description, int row, int col)
        => createSelectionEditor(displayType, lookup, columnName, name, description, row, col);

    /// <inheritdoc />
    void BOMDropForm.EnableConfirmOK(bool enable) => enableConfirmOK(enable);

    /// <inheritdoc />
    void BOMDropForm.ShowDialog(string? message, string? result) => showDialog(message, result);

    /// <inheritdoc />
    void BOMDropForm.SizeIt() => sizeIt();

    /// <inheritdoc />
    void BOMDropForm.UpdateFeatureCaption(object? feature, string? caption) => updateFeatureCaption(feature, caption);

    /// <inheritdoc />
    object BOMDropForm.CreateFeature(string featureKey, string? caption) => createFeature(featureKey, caption);

    /// <inheritdoc />
    CEditor BOMDropForm.AddCheck(object? feature, string itemType, string name) => addCheck(feature, itemType, name)!;

    /// <inheritdoc />
    CEditor BOMDropForm.AddQty(object? feature, decimal qty) => addQty(feature, qty);

    /// <inheritdoc />
    CEditor BOMDropForm.AddUOM(object? feature, MLookup? uomLookup, int c_uom_id) => addUOM(feature, uomLookup, c_uom_id)!;

    /// <inheritdoc />
    void BOMDropForm.EnableBOMList() => enableBOMList();

    /// <inheritdoc />
    void BOMDropForm.SetBOMListHeaders(string? check, string? productName, string? qtyName, string? uomName)
        => setBOMListHeaders(check, productName, qtyName, uomName);

    /// <inheritdoc />
    void BOMDropForm.ClearBOMList() => clearBOMList();
}
