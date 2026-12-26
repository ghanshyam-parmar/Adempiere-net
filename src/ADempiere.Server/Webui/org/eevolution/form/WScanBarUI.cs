using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.window;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WScanBarUI</c> (Java 711 lines): the Scan Bar custom form. It extends the ported
/// <see cref="Eevolution.Services.ScanBar"/> base (the scan-bar model: product lookup, scanned lines, line creation) and
/// supplies the form UI: locator selectors, the UPC / quantity / lot / serial fields, the scanned-products table and the
/// OK confirm panel.
/// </summary>
/// <remarks>
/// <para>The Java class <c>extends ScanBar implements IFormController, EventListener, ValueChangeListener</c>; the port
/// extends <see cref="Eevolution.Services.ScanBar"/> and implements <see cref="IFormController"/> and both ported
/// value-change listener contracts (<c>org.adempiere.webui.event.ValueChangeListener</c> and
/// <c>Adempiere.Exceptions.ValueChangeListener</c>). The ZK <c>EventListener</c> interface is not ported, so
/// <see cref="onEvent"/> keeps the Java signature with an <see cref="object"/> argument. The base helpers use the legacy
/// PascalCase names (<see cref="Eevolution.Services.ScanBar.GetData"/>, <c>GetTable</c>, <c>GetMProduct</c>,
/// <c>SetProduct</c>, <c>IsLot</c>, <c>IsSerNo</c>, <c>CheckProduct</c>, <c>GetAttributeSetInstance</c>,
/// <c>CreateLine</c>, ...); the Java subclass calls them through those names.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><b>ZK layout / rendering:</b> the Java <c>zkInit</c>, <c>productPanel()</c> and <c>createProductPanel</c> build the
/// real ZK component tree. The port builds the same tree with the ported component stand-ins
/// (<see cref="Borderlayout"/>, <see cref="North"/>, <see cref="Center"/>, <see cref="South"/>,
/// <see cref="Panel"/>, <see cref="Grid"/>, <see cref="Rows"/>, <see cref="Row"/>, <see cref="Separator"/>,
/// <see cref="Label"/>, <see cref="Textbox"/>, <see cref="EditorBox"/>, <see cref="NumberBox"/>,
/// <see cref="WListbox"/>, <see cref="ConfirmPanel"/>); the child structure and state are kept, the browser DOM is not
/// rendered. Rows are appended with <see cref="Rows.newRow"/> (the port's ZK-equivalent of <c>new Row(); rows.appendChild(row)</c>).</item>
/// <item><b>Name collision:</b> Java has both the protected field <c>productPanel</c> and the private method
/// <c>productPanel()</c>; C# keeps both in one declaration space, so the field keeps the Java name (it is a protected
/// member) and the private layout method is named <c>productTablePanel()</c>.</item>
/// <item><b>ZK event wiring:</b> <c>Events.ON_CHANGE</c>/<c>Events.ON_OK</c>/<c>Events.ON_CLICK</c> become the strings
/// <c>"onChange"</c>/<c>"onOK"</c>/<c>"onClick"</c> (the convention used by the other ported forms/editors).
/// <see cref="onEvent"/> accepts a <see cref="org.adempiere.webui.@event.ZkEvent"/> (the port's ZK Event stand-in), a
/// raw target (the OK button, its id string or the confirm panel) or the lot/serial text box. Event handlers are
/// registered on the ported components, and the form is driven by direct calls to <see cref="valueChange"/> /
/// <see cref="onEvent"/>.</item>
/// <item><b>Null display text:</b> the ported <see cref="WLocatorEditor.getDisplay"/> and
/// <see cref="WStringEditor.getDisplay"/> return <c>string.Empty</c> instead of <c>null</c>; the Java
/// <c>getDisplay() == null</c> checks are therefore written as <see cref="string.IsNullOrEmpty"/> (same behaviour for the
/// "not found"/empty cases).</item>
/// <item><b>Visibility:</b> <see cref="WEditor.setVisible"/> on the ported editors tracks the editor's own visible flag
/// and does not hide the ZK label/component, so <c>upcField</c>, <c>lotField</c>, <c>serNoField</c>,
/// <c>qtyCountField</c>, <c>locatorToField</c> are toggled through <c>setVisible</c>; where the ported component keeps a
/// visible flag (<see cref="EditorBox"/> for the locator, <see cref="NumberBox"/> for the quantity) the component is
/// toggled alongside the editor, as in Java (the ported <see cref="Textbox"/> has no visibility state).</item>
/// <item><b>UOM name:</b> <c>product.getC_UOM().getName()</c> is read through
/// <see cref="MUOM.Get(IDictionary{string, object?}, int)"/> with the product's <c>C_UOM_ID</c> (the ported
/// <c>MProduct</c> exposes no <c>C_UOM</c> navigation property).</item>
/// <item><b>Scanned-rows model:</b> the ported <see cref="ListModelTable{T}"/> collection constructor stores each element
/// in a single cell, so <c>new ListModelTable(getDataModel())</c> is replaced by a row-by-row fill helper
/// (<c>newListModelTable</c>). The ported <see cref="WListbox.setData"/> does not apply the header count to the model as
/// Java does (<c>getModel().setNoColumns(columnNames.size())</c>), so <c>setProductTableData</c> sets it.</item>
/// <item><b>Confirm panel listener:</b> <c>confirmPanel.addActionListener(this)</c> uses the one-argument overload added
/// to the ported <see cref="ConfirmPanel"/> (it registers the <c>onClick</c> listener on the created buttons; the port's
/// minimal constructor does not populate its Left/Right/Center lists).</item>
/// <item><b>Process info:</b> <c>ADForm.getProcessInfo()</c> returns <see cref="object"/> in the port and is <c>null</c>
/// until the launcher sets it. <see cref="getProcessInfo"/> (and the base's abstract <see cref="GetProcessInfo"/>)
/// return the form's <see cref="ProcessInfo"/>, falling back to a zero-id <see cref="ProcessInfo"/> flagged as ZK (the
/// same convention as the ported <c>WBOMDrop</c>) so that the base helpers do not fail before the process info is set.</item>
/// <item><b>Small ported-component additions made for this form:</b> <see cref="EditorBox.setFocus"/>,
/// <see cref="NumberBox.setFocus"/>, <see cref="Row.setSpans"/>, <see cref="North.setBorder"/>,
/// <see cref="South.setBorder"/>, <see cref="Panel.setAlign"/>, <see cref="Borderlayout.setStyle"/> and the
/// one-argument <see cref="ConfirmPanel.addActionListener(object)"/>; the Java four-argument
/// <c>FDialog.error(windowNo, comp, adMessage, msg)</c> overload was added to <see cref="FDialog"/> (forwarding to the
/// existing three-argument message-recording overload).</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/> (nullable), <c>Integer</c>/<c>(Integer) getValue()</c> → <c>is int</c>
/// patterns, <c>Env.ONE</c> → <c>1m</c>, <c>LinkedHashMap&lt;String, Vector&gt;</c> →
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="List{T}"/> (same look-up semantics; the CLR dictionary does not
/// guarantee insertion order), <c>Vector&lt;Object&gt;(6)</c> → <see cref="List{T}"/> holding the same seven cells,
/// <c>log.log(Level.SEVERE, "", e)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// </list>
/// </remarks>
public class WScanBarUI : Eevolution.Services.ScanBar, IFormController,
    org.adempiere.webui.@event.ValueChangeListener, Adempiere.Exceptions.ValueChangeListener
{
    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WScanBarUI));

    /// <summary>The form (Java <c>protected CustomForm form = new CustomForm()</c>).</summary>
    protected CustomForm form = new CustomForm();

    /// <summary>Grid for the scan fields (Java <c>private Grid newGrid</c>).</summary>
    private Grid newGrid = GridFactory.newGridLayout();

    /// <summary>Locator label (Java <c>protected Label locatorLabel</c>).</summary>
    protected Label locatorLabel = new Label();

    /// <summary>Locator editor (Java <c>protected WLocatorEditor locatorField</c>).</summary>
    protected WLocatorEditor locatorField = new WLocatorEditor();

    /// <summary>Target-locator label (Java <c>protected Label locatorToLabel</c>).</summary>
    protected Label locatorToLabel = new Label();

    /// <summary>Target-locator editor (Java <c>protected WLocatorEditor locatorToField</c>).</summary>
    protected WLocatorEditor locatorToField = new WLocatorEditor();

    /// <summary>Product name label (Java <c>protected Label productLabel</c>).</summary>
    protected Label productLabel = new Label();

    /// <summary>Product name field (Java <c>protected Textbox productField</c>).</summary>
    protected Textbox productField = new Textbox();

    /// <summary>Quantity label (Java <c>private Label qtyCountLabel</c>).</summary>
    private Label qtyCountLabel = new Label();

    /// <summary>Quantity editor (Java <c>private WNumberEditor qtyCountField</c>).</summary>
    private WNumberEditor qtyCountField = new WNumberEditor();

    /// <summary>Product value label (Java <c>protected Label productValueLabel</c>).</summary>
    protected Label productValueLabel = new Label();

    /// <summary>Product value field (Java <c>protected Textbox productValueField</c>).</summary>
    protected Textbox productValueField = new Textbox();

    /// <summary>UOM label (Java <c>protected Label UOMLabel</c>).</summary>
    protected Label UOMLabel = new Label();

    /// <summary>UOM field (Java <c>protected Textbox UOMField</c>).</summary>
    protected Textbox UOMField = new Textbox();

    /// <summary>UPC label (Java <c>protected Label upcLabel</c>).</summary>
    protected Label upcLabel = new Label();

    /// <summary>UPC / bar-code editor (Java <c>protected WStringEditor upcField</c>).</summary>
    protected WStringEditor upcField = new WStringEditor();

    /// <summary>Lot label (Java <c>protected Label lotLabel</c>).</summary>
    protected Label lotLabel = new Label();

    /// <summary>Lot editor (Java <c>protected WStringEditor lotField</c>).</summary>
    protected WStringEditor lotField = new WStringEditor();

    /// <summary>Serial-number label (Java <c>protected Label serNoLabel</c>).</summary>
    protected Label serNoLabel = new Label();

    /// <summary>Serial-number editor (Java <c>protected WStringEditor serNoField</c>).</summary>
    protected WStringEditor serNoField = new WStringEditor();

    /// <summary>Product panel holding the scanned-products table (Java <c>protected Panel productPanel</c>).</summary>
    protected Panel productPanel = new Panel();

    /// <summary>Table of scanned products (Java <c>protected WListbox productTable</c>).</summary>
    protected WListbox productTable = new WListbox();

    /// <summary>Confirmation panel (Java <c>private ConfirmPanel confirmPanel</c>).</summary>
    private ConfirmPanel confirmPanel = new ConfirmPanel();

    /// <summary>Confirmation grid (Java <c>private Grid gridConfirm</c>).</summary>
    private Grid gridConfirm = GridFactory.newGridLayout();

    /// <summary>Default constructor (Java <c>WScanBarUI()</c>): calls <c>super()</c> and <see cref="initForm"/>.</summary>
    public WScanBarUI()
    {
        initForm();
    }

    /// <summary>
    /// Initialises the panel (Java <c>initForm()</c>): runs the static and dynamic initialisation and the ZK layout
    /// build-up. Exceptions are logged as severe, as in Java.
    /// </summary>
    protected void initForm()
    {
        log.Info("");
        try
        {
            staticInitialise();
            dynamicInitialise();
            zkInit();
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", e);
        }
    }

    /// <summary>Initialises the static components of the form (Java <c>staticInitialise()</c>).</summary>
    private void staticInitialise()
    {
        createProductPanel();
        productTablePanel();
        createConfirmPanel();
    }

    /// <summary>Builds the ZK form layout (Java <c>zkInit()</c>): the border layout with the scan grid in the north, the
    /// products table in the center and the confirmation grid in the south.</summary>
    private void zkInit()
    {
        var contentPane = new Borderlayout();
        form.appendChild(contentPane);

        var north = new North();
        contentPane.appendChild(north);
        north.appendChild(newGrid);

        var center = new Center();
        contentPane.appendChild(center);
        center.appendChild(productPanel);

        var south = new South();
        contentPane.appendChild(south);
        var southPanel = new Panel();
        south.appendChild(southPanel);
        southPanel.appendChild(new Separator());
        southPanel.appendChild(gridConfirm);
    }

    /// <summary>
    /// Creates the account panel (Java <c>productPanel()</c>; renamed here because C# cannot declare a method with the
    /// same name as the protected <see cref="productPanel"/> field): the border layout with the "M_Product_ID" header, the
    /// scanned-products table and the empty right-aligned south panel.
    /// </summary>
    private void productTablePanel()
    {
        var borderlayout = new Borderlayout();
        borderlayout.setStyle("position: absolute");
        borderlayout.setWidth("100%");
        borderlayout.setHeight("100%");
        productPanel.appendChild(borderlayout);

        var north = new North();
        north.setBorder("none");
        borderlayout.appendChild(north);
        var label = new Label(Msg.Translate(Env.GetCtx(), "M_Product_ID"));
        label.setStyle("font-weight: bold;");
        north.appendChild(label);

        var center = new Center();
        center.setBorder("none");
        center.setFlex(true);
        center.setAutoscroll(true);
        borderlayout.appendChild(center);
        center.appendChild(productTable);

        var south = new South();
        south.setBorder("none");
        borderlayout.appendChild(south);
        var southPanel = new Panel();
        southPanel.setAlign("right");
        south.appendChild(southPanel);
    }

    /// <summary>
    /// Creates the scan-field panel (Java <c>createProductPanel()</c>): labels, locator editors (with the MLocatorLookup
    /// restricted to the context warehouse), UPC / quantity / lot / serial editors with their listeners, the read-only
    /// product info fields and the grid rows holding them.
    /// </summary>
    private void createProductPanel()
    {
        //  load Locator
        locatorLabel.setValue(Msg.Translate(Env.GetCtx(), "M_Locator_ID"));
        locatorLabel.setMandatory(true);

        var locator = new MLocatorLookup(Env.GetCtx(), form.getWindowNo());
        locator.SetOnly_Warehouse_ID(Env.GetContextAsInt(Env.GetCtx(), "#M_Warehouse_ID"));
        locatorField = new WLocatorEditor("M_Locator_ID", true, false, true, locator, form.getWindowNo());
        locatorField.setMandatory(true);
        locatorField.addValueChangeListener((Adempiere.Exceptions.ValueChangeListener)this);

        locatorToLabel.setValue(Msg.Translate(Env.GetCtx(), "M_LocatorTo_ID"));
        locatorToLabel.setVisible(false);
        var locatorTo = new MLocatorLookup(Env.GetCtx(), form.getWindowNo());
        locatorToField = new WLocatorEditor("M_LocatorTo_ID", true, false, true, locatorTo, form.getWindowNo());
        //locatorField.setMandatory(true);
        locatorToField.addValueChangeListener((Adempiere.Exceptions.ValueChangeListener)this);
        locatorToField.setVisible(false);
        locatorToField.getComponent()?.setVisible(false);

        upcLabel.setText(Msg.GetElement(Env.GetCtx(), "Value", false));
        upcLabel.setMandatory(true);
        upcField = new WStringEditor("UPC", false, false, true, 10, 30, null, null);
        upcField.getComponent()?.addEventListener("onChange", this);

        qtyCountLabel.setText(Msg.GetElement(Env.GetCtx(), "QtyCount", false));
        qtyCountField.getComponent()?.addEventListener("onOK", this);

        lotLabel.setText(Msg.GetElement(Env.GetCtx(), "Lot", false));
        lotField = new WStringEditor("Lot", false, false, true, 10, 30, null, null);
        lotField.getComponent()?.addEventListener("onChange", this);

        serNoLabel.setText(Msg.GetElement(Env.GetCtx(), "SerNo", false));
        serNoField = new WStringEditor("SerNo", false, false, true, 10, 30, null, null);
        serNoField.getComponent()?.addEventListener("onChange", this);

        productValueLabel.setValue(Msg.Translate(Env.GetCtx(), "Value"));
        productLabel.setValue(Msg.Translate(Env.GetCtx(), "Name"));
        UOMLabel.setValue(Msg.Translate(Env.GetCtx(), "C_UOM_ID"));

        var rows = new Rows();
        newGrid.appendChild(rows);

        var row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(locatorLabel);
        row.appendChild(locatorField.getComponent());

        row = rows.newRow();
        row.appendChild(locatorToLabel);
        row.appendChild(locatorToField.getComponent());

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(upcLabel);
        row.appendChild(upcField.getComponent());
        row.appendChild(qtyCountLabel);
        row.appendChild(qtyCountField.getComponent());

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(serNoLabel);
        row.appendChild(serNoField.getComponent());

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        row = rows.newRow();
        row.appendChild(lotLabel);
        row.appendChild(lotField.getComponent());

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        //Product Info
        productValueField.setReadonly(true);
        row = rows.newRow();
        row.appendChild(productValueLabel);
        row.appendChild(productValueField);

        productField.setReadonly(true);
        row.appendChild(productLabel);
        row.appendChild(productField);

        UOMField.setReadonly(true);
        row.appendChild(UOMLabel);
        row.appendChild(UOMField);

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        row = rows.newRow();
        row.setSpans("3");
        row.appendChild(new Separator());

        upcField.setVisible(false);
        qtyCountField.setVisible(false);
        qtyCountField.getComponent()?.setVisible(false);
        lotField.setVisible(false);
        serNoField.setVisible(false);
    }

    /// <summary>
    /// Initialises the dynamic components of the form (Java <c>dynamicInitialise()</c>): creates the empty scanned-rows
    /// model, sets it on the table with the column names and configures the column classes.
    /// </summary>
    private void dynamicInitialise()
    {
        var model = new ListModelTable<object?>();
        setProductTableData(model);
        SetColumnClass(productTable);
    }

    /// <summary>
    /// Java <c>valueChange(ValueChangeEvent e)</c> (the <c>org.adempiere.webui.event.ValueChangeEvent</c> contract of
    /// the ported editors): a locator change reloads the scanned data, cleans the fields and stores the locator; for a
    /// movement the target locator is shown and stored; finally the UPC field is shown.
    /// </summary>
    public void valueChange(org.adempiere.webui.@event.ValueChangeEvent e)
        => doValueChange(e.getPropertyName(), e.getNewValue());

    /// <summary>
    /// Java <c>valueChange(ValueChangeEvent e)</c> (the <c>Adempiere.Exceptions.ValueChangeEvent</c> contract the Java
    /// class implements): same behaviour as the webui overload.
    /// </summary>
    public void valueChange(Adempiere.Exceptions.ValueChangeEvent e)
        => doValueChange(e.PropertyName, e.NewValue);

    /// <summary><see cref="Adempiere.Exceptions.ValueChangeListener"/> explicit member (Java <c>valueChange</c>).</summary>
    void Adempiere.Exceptions.ValueChangeListener.ValueChange(Adempiere.Exceptions.ValueChangeEvent evt)
        => valueChange(evt);

    /// <summary>The shared body of the two <c>valueChange</c> overloads.</summary>
    private void doValueChange(string? name, object? value)
    {
        _ = value;
        if ("M_Locator_ID".Equals(name))
        {
            if (string.IsNullOrEmpty(locatorField.getDisplay()))
            {
                FDialog.error(form.getWindowNo(), form,
                    Msg.ParseTranslation(Env.GetCtx(), "@M_Locator_ID@ @NotFound@ :"), locatorField.getDisplay());
                locatorField.getComponent()?.setFocus(true);
                return;
            }

            _ = GetData();
            cleanFields();
            setLocator();
        }

        if (string.Equals(GetTable()?.GetTableName(), MMovement.Table_Name, StringComparison.Ordinal)
            && !string.IsNullOrEmpty(locatorField.getDisplay()))
        {
            locatorToLabel.setVisible(true);
            locatorToField.setVisible(true);
            locatorToField.getComponent()?.setVisible(true);
            locatorToField.getComponent()?.setFocus(true);

            if (string.IsNullOrEmpty(locatorToField.getDisplay()))
            {
                locatorToField.getComponent()?.setFocus(true);
                return;
            }

            setLocatorTo();
        }

        upcField.setVisible(true);
    }

    /// <summary>
    /// Event listener (Java <c>onEvent(Event event)</c>): OK creates the document lines and closes the form; a lot or
    /// serial-number change adds the scan; an OK in the quantity field defaults a null quantity to one; anything else
    /// scans the UPC. The event may be a <see cref="org.adempiere.webui.@event.ZkEvent"/>, the raw target (OK button, its
    /// id string, the confirm panel, or the lot/serial text box).
    /// </summary>
    public void onEvent(object? eventArg)
    {
        string? eventName = null;
        var target = eventArg;
        if (eventArg is org.adempiere.webui.@event.ZkEvent evt)
        {
            eventName = evt.getName();
            target = evt.getTarget();
        }

        log.Info(eventName ?? target?.ToString() ?? string.Empty);

        if (isOkTarget(target))
        {
            CreateLine();
            close();
            return;
        }

        if (lotField.getComponent() is not null
            && (ReferenceEquals(target, lotField.getComponent()) || ReferenceEquals(target, lotField)))
        {
            addScanLot();
            return;
        }

        if (serNoField.getComponent() is not null
            && (ReferenceEquals(target, serNoField.getComponent()) || ReferenceEquals(target, serNoField)))
        {
            addScanSetNo();
            return;
        }

        if ("onOK".Equals(eventName) && qtyCountField.getValue() is null)
        {
            var qtyCount = qtyCountField.getValue();
            if (qtyCount is null)
            {
                qtyCountField.setValue(1m);
            }
        }

        addScanProduct();
    }

    /// <summary>Whether an event target is the OK button of the confirm panel (Java
    /// <c>event.getTarget().getId().equals(ConfirmPanel.A_OK)</c>; the port also accepts the id string, the confirm
    /// panel itself and the ported <see cref="Button"/>).</summary>
    private bool isOkTarget(object? target)
    {
        switch (target)
        {
            case null:
                return false;
            case string id:
                return ConfirmPanel.A_OK.Equals(id);
            case Button button:
                return ConfirmPanel.A_OK.Equals(button.getId());
            case ConfirmPanel panel:
                return ConfirmPanel.A_OK.Equals(panel.getId()) || ReferenceEquals(panel, confirmPanel);
            default:
                return ReferenceEquals(target, confirmPanel)
                       || ReferenceEquals(target, confirmPanel.getButton(ConfirmPanel.A_OK));
        }
    }

    /// <summary>Java <c>setLocator()</c>: stores the source locator id (0 when no value).</summary>
    private void setLocator()
    {
        locatorId = locatorField.getValue() is int value ? value : 0;
    }

    /// <summary>Java <c>setLocatorTo()</c>: stores the target locator id (0 when no value).</summary>
    private void setLocatorTo()
    {
        locatorToId = locatorToField.getValue() is int value ? value : 0;
    }

    /// <summary>
    /// Java <c>addScanProduct()</c>: resolves the UPC display text to a product; when found it sets the current product,
    /// shows the product value/name/UOM in the read-only fields, reveals the lot or serial/quantity field and adds the
    /// product line. An unknown UPC reports an error and clears the UPC field.
    /// </summary>
    private void addScanProduct()
    {
        var upc = upcField.getDisplay();
        if (string.IsNullOrEmpty(upc))
            return;

        var product = GetMProduct(upc);

        if (product is null)
        {
            FDialog.error(form.getWindowNo(), form,
                Msg.ParseTranslation(Env.GetCtx(), "@M_Product_ID@ @NotFound@"), upc);
            upcField.setValue("");
            return;
        }

        SetProduct(product);

        productValueField.setValue(product.Value);
        productField.setValue(product.Name);
        UOMField.setValue(MUOM.Get(Env.GetCtx(), product.C_UOM_ID).Name ?? string.Empty);

        if (IsLot())
        {
            lotField.setVisible(true);
        }

        if (IsSerNo())
        {
            serNoField.setVisible(true);
        }
        else
        {
            qtyCountField.setVisible(true);
            qtyCountField.getComponent()?.setVisible(true);
        }

        addProductLine();
    }

    /// <summary>Java <c>addScanLot()</c>: when the product tracks lots, stores the trimmed upper-case lot and adds the
    /// product line; an empty lot reports an error.</summary>
    private void addScanLot()
    {
        if (!IsLot())
            return;

        var scanLotNo = (lotField.getDisplay() ?? string.Empty).Trim().ToUpperInvariant();

        if (scanLotNo.Length <= 0)
        {
            FDialog.error(form.getWindowNo(), form,
                Msg.ParseTranslation(Env.GetCtx(), "@LotNo@ @NotFound@"), scanLotNo);
            return;
        }

        SetLotNo(scanLotNo);
        serNoField.getComponent()?.setFocus(true);
        addProductLine();
    }

    /// <summary>Java <c>addScanSetNo()</c>: when the product tracks serial numbers, validates the serial (for a sales
    /// transaction the attribute-set instance must exist in the locator, otherwise the user is asked to add the line),
    /// stores the trimmed upper-case serial and adds the product line.</summary>
    private void addScanSetNo()
    {
        if (!IsSerNo())
            return;

        var scanSerNo = (serNoField.getDisplay() ?? string.Empty).Trim().ToUpperInvariant();

        if (scanSerNo.Length <= 0)
        {
            FDialog.error(form.getWindowNo(), form,
                Msg.ParseTranslation(Env.GetCtx(), "@SerNo@ @NotFound@"), scanSerNo);
            return;
        }

        var isSOTrx = Env.IsSOTrx(Env.GetCtx());
        if (isSOTrx)
        {
            var asi = GetAttributeSetInstance(GetProduct()!, GetLotNo(), scanSerNo, GetM_Locater_ID(), null);
            if (asi is null)
            {
                if (!FDialog.ask(form.getWindowNo(), form, Msg.ParseTranslation(Env.GetCtx(),
                        "@SerNo@ @NotFound@ @M_Locator_ID@ " + locatorField.getDisplay() + " @AddLine@ ?"),
                        serNoField.getDisplay()))
                {
                    cleanFields();
                    return;
                }
            }
        }

        SetSerNo(scanSerNo);
        addProductLine();
    }

    /// <summary>
    /// Java <c>addProductLine()</c>: validates the scan state (product, quantity unless serial-tracked, lot, serial),
    /// checks the quantity against the source lines, then aggregates the scan into the scanned data (by product value +
    /// lot + serial) or appends a new line, and cleans the fields.
    /// </summary>
    private void addProductLine()
    {
        if (GetProduct() is null)
            return;

        var qtyCountValue = qtyCountField.getValue();
        var qtyCount = qtyCountValue is decimal qtyValue ? qtyValue : (decimal?)null;
        decimal? qty;
        var reset = false;
        if (qtyCount is null && !IsSerNo())
        {
            qtyCountField.getComponent()?.setFocus(true);
            return;
        }

        if (IsLot() && GetLotNo() is null)
        {
            lotField.getComponent()?.setFocus(true);
            return;
        }

        if (IsSerNo() && GetSerNo() is null)
        {
            serNoField.getComponent()?.setFocus(true);
            return;
        }

        if (qtyCount is not null)
        {
            qty = qtyCount;
            //reset = true;
        }
        else
        {
            qty = 1m;
        }

        var referenceId = 0;
        //Check Validation if source have elements
        if (GetSource().Count > 0)
        {
            var values = CheckProduct(GetProduct()!, qty, reset);
            if (values is null)
            {
                FDialog.error(form.getWindowNo(), form, Msg.ParseTranslation(Env.GetCtx(), "@NotValid@"),
                    GetProduct()!.Name + " " + Msg.ParseTranslation(Env.GetCtx(), "@SerNo@") + ":" + GetSerNo());
                cleanFields();
                return;
            }

            referenceId = values[0] is int lineId ? lineId : 0;
        }

        //AddLine in grid
        var dataSource = GetData();

        var key = GetProduct()!.Value ?? string.Empty;
        if (IsLot())
            key = key + GetLotNo();
        if (IsSerNo())
            key = key + GetSerNo();

        if (dataSource.ContainsKey(key) && !IsSerNo())
        {
            var line = dataSource[key];
            var qtyScan = line[4] is decimal scanned ? scanned : (decimal?)null;
            if (qtyCount is not null && qtyCount.Value > 0m)
            {
                if (qtyScan is null)
                {
                    line[4] = qtyCount;
                }
                else
                {
                    var totalScan = qtyScan.Value + (qty ?? 1m);
                    line[4] = totalScan;
                }
            }
            else
            {
                var totalScan = (qtyScan ?? 0m) + 1m;
                line[4] = totalScan;
            }

            dataSource[key] = line;
            SetData(dataSource);
            cleanFields();
            return;
        }
        else if (dataSource.ContainsKey(key)
                 || GetProduct()!.Value == GetLotNo()
                 || GetProduct()!.Value == GetSerNo())
        {
            FDialog.error(form.getWindowNo(), form, Msg.ParseTranslation(Env.GetCtx(), "@NotValid@"),
                GetProduct()!.Name + " " + Msg.ParseTranslation(Env.GetCtx(), "@SerNo@") + ":" + GetSerNo());
            cleanFields();
            return;
        }

        var newLine = new List<object?>(7)
        {
            GetProduct()!.Value,
            GetProduct()!.Name,
            GetLotNo(),
            GetSerNo(),
            qtyCount is not null && qtyCount.Value > 0m ? qtyCount : 1m,
            0,
            referenceId,
        };
        dataSource[key] = newLine;
        SetData(dataSource);
        cleanFields();
    }

    /// <summary>
    /// Java <c>cleanFields()</c>: clears the scanned-products table and re-sets it with the rows of the scanned data,
    /// clears and hides the UPC / quantity / lot / serial fields and focuses the UPC field.
    /// </summary>
    private void cleanFields()
    {
        productTable.clear();
        var model = newListModelTable(GetDataModel());
        setProductTableData(model);
        upcField.setValue("");
        qtyCountField.setValue(null);
        qtyCountField.setVisible(false);
        qtyCountField.getComponent()?.setVisible(false);
        lotField.setValue("");
        lotField.setVisible(false);
        serNoField.setValue("");
        serNoField.setVisible(false);

        upcField.getComponent()?.setFocus(true);
    }

    /// <summary>
    /// Creates the confirmation panel with the OK button (Java <c>createConfirmPanel()</c>): its action listener is
    /// registered, the panel is put in a row and attached to the confirmation grid.
    /// </summary>
    public void createConfirmPanel()
    {
        var rows = new Rows();
        var row = rows.newRow();
        confirmPanel.addActionListener(this);
        row.appendChild(confirmPanel);
        gridConfirm.appendChild(rows);
    }

    /// <summary>Java <c>close()</c>: disposes the form.</summary>
    public void close()
    {
        form.dispose();
    }

    /// <summary>Java <c>getForm()</c>.</summary>
    public ADForm getForm() => form;

    /// <summary><see cref="IFormController"/> (the port interface uses the PascalCase <c>GetForm</c>): the form.</summary>
    public ADForm GetForm() => form;

    /// <summary>
    /// Java <c>getProcessInfo()</c>: the form's process info. The ported <c>ADForm.getProcessInfo()</c> returns
    /// <see cref="object"/> and is null until the launcher sets it; a zero-id process info flagged as ZK is created and
    /// stored in that case, so the base <c>ScanBar</c> helpers always have one.
    /// </summary>
    public ProcessInfo getProcessInfo()
    {
        if (form.getProcessInfo() is ProcessInfo info)
        {
            return info;
        }

        var created = new ProcessInfo("", 0, 0, 0);
        created.SetInterfaceType(ProcessInfo.INTERFACE_TYPE_ZK);
        form.setProcessInfo(created);
        return created;
    }

    /// <summary>The base <c>ScanBar</c> abstract member (Java <c>getProcessInfo()</c>).</summary>
    public override ProcessInfo GetProcessInfo() => getProcessInfo();

    /// <summary>
    /// Java <c>productTable.setData(model, getColumnNames())</c>: the ported <see cref="WListbox.setData"/> does not apply
    /// the header count to the model (Java's does <c>getModel().setNoColumns(columnNames.size())</c>), so the column
    /// count is set here before the table data is replaced.
    /// </summary>
    private void setProductTableData(ListModelTable<object?> model)
    {
        var columnNames = GetColumnNames();
        model.setNoColumns(columnNames.Count);
        productTable.setData(model, columnNames);
    }

    /// <summary>
    /// Java <c>new ListModelTable(getDataModel())</c>: the ported <see cref="ListModelTable{T}"/> collection constructor
    /// stores each element in a single cell, so the model is built with the rows and cells copied one by one.
    /// </summary>
    private static ListModelTable<object?> newListModelTable(List<List<object?>> rows)
    {
        var columns = 0;
        foreach (var row in rows)
        {
            columns = Math.Max(columns, row.Count);
        }

        var model = new ListModelTable<object?>();
        model.setNoColumns(columns);
        model.setNoRows(rows.Count);
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
            {
                model.setDataAt(row[columnIndex], rowIndex, columnIndex);
            }
        }

        return model;
    }
}
