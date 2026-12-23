using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Model.Product;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Controller.Form;

/// <summary>
/// Controller of the BOM Drop form: it adds the BOM components as lines of an Order, an Invoice or a Project. Port of
/// <c>org.adempiere.controller.form.BOMDropController</c>.
/// </summary>
/// <remarks>
/// <para>The BOM Drop is opened from a menu item or from a button/process of a document/project window. The controller
/// requires a view (the <see cref="BOMDropForm"/> contract) that provides a selection panel for the BOM, quantity and
/// target document, and a BOM-line selection panel where components and options/variants can be checked.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.beans.VetoableChangeListener</c>/<c>PropertyChangeEvent</c>/<c>PropertyVetoException</c> â†’
/// <see cref="IVetoableChangeListener"/>/<see cref="PropertyChangeEvent"/>/<see cref="PropertyVetoException"/>;
/// <c>ValueChangeListener</c>/<c>ValueChangeEvent</c> â†’ <c>Adempiere.Exceptions</c>.
/// <c>evt.getSource()/getPropertyName()/getNewValue()/getOldValue()</c> â†’ the properties of both event types.</item>
/// <item><c>java.math.BigDecimal</c> â†’ <see cref="decimal"/> (nullable <see cref="decimal"/>?
/// where Java can hold <see langword="null"/>); <c>Env.ZERO</c>/<c>Env.ONE</c>/<c>Env.ONEHUNDRED</c> are written as
/// <c>0m</c>/<c>1m</c>/<c>100m</c> (the ported <see cref="Env"/> declares no arithmetic constants).</item>
/// <item><c>BigDecimal.divide(x, scale, RoundingMode.HALF_UP)</c> â†’ <see cref="Math.Round(decimal,int,MidpointRounding)"/>
/// with <see cref="MidpointRounding.AwayFromZero"/>; <c>RoundingMode.UP</c> (the scrap division) is approximated by the
/// same call â€” .NET has no "always round away from zero at any fraction" mode, and the difference only appears for exact
/// representable midpoints. <c>BigDecimal.setScale(precision, HALF_UP)</c> and the <c>setScale(scale)</c> in the caption
/// update use the same helper.</item>
/// <item><c>BigDecimal.scale()</c> â†’ the scale read from the decimal's bits (<see cref="GetScale"/>), because the CLR
/// decimal tracks the scale but exposes no <c>scale()</c> method.</item>
/// <item><c>java.util.HashMap</c>/<c>ArrayList</c> â†’ <see cref="Dictionary{TKey,TValue}"/>/<see cref="List{T}"/>;
/// <c>Vector</c>/<c>List&lt;Integer&gt;</c> BOM-line ids â†’ <see cref="List{T}"/> of <see cref="int"/>.</item>
/// <item><c>java.util.Properties</c> context â†’ <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (<see cref="Env.GetCtx"/>).</item>
/// <item><c>Thread.currentThread().getStackTrace()</c> (the ZK/Swing interface detection) â†’ <see cref="Environment.StackTrace"/>,
/// which carries the same class names; the substring tests are unchanged.</item>
/// <item><c>instanceof</c> tests â†’ <c>is</c>/pattern matching; the Java <c>(BigDecimal)</c>/<c>(String)</c> casts that could
/// throw are replaced by <c>is</c> patterns, keeping the "not an Integer means no product" reading.</item>
/// <item><c>po instanceof DocAction</c>: the ported <see cref="DocAction"/> is the document-action <b>interface</b> (the
/// constants live on it), so the same <c>is</c> test works and <c>getDocStatus</c> is
/// <see cref="DocAction.GetDocStatus"/>.</item>
/// <item><c>org.compiere.model.MViewColumn</c>/<c>MViewColumn.getAD_View_Column()</c> â€” not needed by this class.</item>
/// <item><c>X_PP_Product_BOMLine.COMPONENTTYPE_*</c>: the generated class does not emit the reference-list constants, so the
/// three values this class uses are declared here with the Java values (<c>"CO"</c>/<c>"OP"</c>/<c>"VA"</c>).</item>
/// <item><c>Query.setParameters(...).setClient_ID().setOnlyActiveRecords(true).setOrderBy(...).list()</c> â†’
/// <see cref="Query"/> with the ported PascalCase setters and <see cref="Query.List{T}()"/>;
/// <c>first()</c> â†’ <see cref="Query.First{T}()"/> (the ported query has no <c>firstOnly</c>).</item>
/// <item><c>MOrder.PAYMENTRULE_*</c> and other generated constants keep their Java values where they exist; the
/// <c>MProduct.Table_Name</c>-style constants are the ones emitted by the domain generator.</item>
/// <item>Java <c>null</c>-unsafe dereferences that the surrounding logic can reach (a missing default BOM, a
/// <see langword="null"/> editor when the form runs from a document, a null old quantity in the quantity-change test) are
/// guarded in the port, because an NPE mid-event would leave the form in an unusable state; each guard keeps the Java
/// intent ("no BOM to add", "nothing to update", "the value changed") and is marked in a comment.</item>
/// <item><c>Trx.get(name, true)</c>/<c>rollback()</c>/<c>close()</c> â†’ the ported <see cref="Trx"/> members of the same
/// names (<see cref="Trx.Get"/>/<see cref="Trx.Rollback()"/>/<see cref="Trx.Close"/>); <c>AdempiereException</c> â†’
/// <see cref="AdempiereException"/>.</item>
/// <item><c>form.dispose()</c> â†’ <see cref="BOMDropForm"/> extends <see cref="IDisposable"/>, so the controller calls
/// <see cref="IDisposable.Dispose"/>; the controller's own <c>dispose</c> is a private method that clears the model
/// references and then disposes the form (as in Java).</item>
/// </list>
/// </remarks>
public class BOMDropController : ValueChangeListener, IVetoableChangeListener
{
    /// <summary>Java's <c>e.getLocalizedMessage()</c> (AdempiereException overrides it with the translated text).</summary>
    /// <param name="exception">the exception.</param>
    /// <returns>the localized message.</returns>
    private static string Localized(Exception exception)
        => exception is AdempiereException adempiereException ? adempiereException.GetLocalizedMessage() : exception.Message;
    /// <summary>The BOM drop form associated with this controller (Java <c>form</c>).</summary>
    private readonly BOMDropForm form;

    /// <summary>The process info data associated with this form (Java <c>processInfo</c>).</summary>
    private ProcessInfo? processInfo;

    /// <summary>The PO selected or associated with this form (Java <c>po</c>).</summary>
    private PO? po;

    /// <summary>Product editor of the BOM selection panel (Java <c>productEditor</c>).</summary>
    private CEditor? productEditor;

    /// <summary>Quantity editor of the BOM selection panel (Java <c>productQtyEditor</c>).</summary>
    private CEditor? productQtyEditor;

    /// <summary>Explode-BOM editor of the BOM selection panel (Java <c>explodeBomEditor</c>).</summary>
    private CEditor? explodeBomEditor;

    /// <summary>Order editor of the BOM selection panel (Java <c>orderEditor</c>).</summary>
    private CEditor? orderEditor;

    /// <summary>Invoice editor of the BOM selection panel (Java <c>invoiceEditor</c>).</summary>
    private CEditor? invoiceEditor;

    /// <summary>Project editor of the BOM selection panel (Java <c>projectEditor</c>).</summary>
    private CEditor? projectEditor;

    /// <summary>
    /// Whether the Swing interface is in use (Java <c>isSwing</c>): the events created by the editors differ between the
    /// Swing and ZK interfaces.
    /// </summary>
    private bool isSwing = true;

    /// <summary>The id of the selected product BOM (Java <c>m_product_id</c>).</summary>
    private int m_product_id;

    /// <summary>The model of the selected product; its default BOM is displayed (Java <c>product</c>).</summary>
    private MProduct? product;

    /// <summary>The features created so far, keyed by feature key (Java <c>knownFeatures</c>).</summary>
    private readonly Dictionary<string, object?> knownFeatures = new();

    /// <summary>
    /// The selections made; this is the context of the form and is kept in sync with the form as the user makes
    /// selections (Java <c>selectionList</c>).
    /// </summary>
    private readonly List<Selection> selectionList = [];

    /// <summary>Message key of "nothing selected" (Java <c>MSG_NothingSelected</c>).</summary>
    private const string MSG_NothingSelected = "BOMDropController_NothingSelected";

    /// <summary>Message key of one selected item (Java <c>MSG_ItemSelectedSingular</c>).</summary>
    private const string MSG_ItemSelectedSingular = "BOMDropController_ItemSelectedSingular";

    /// <summary>Message key of several selected items (Java <c>MSG_ItemSelectedPlural</c>).</summary>
    private const string MSG_ItemSelectedPlural = "BOMDropController_ItemSelectedPlural";

    /// <summary>Message key of the explode-BOM label (Java <c>MSG_ExplodeBOM</c>).</summary>
    private const string MSG_ExplodeBOM = "BOMDropController_ExplodeBOM";

    /// <summary>Message key of the explode-BOM tooltip (Java <c>MSG_ExplodeBOMTooltip</c>).</summary>
    private const string MSG_ExplodeBOMTooltip = "BOMDropController_ExplodeBOMTooltip";

    /// <summary>Message key of the explode-BOM heading (Java <c>MSG_IsExplodeBOMName</c>).</summary>
    private const string MSG_IsExplodeBOMName = "BOMDropController_ExplodeBOM";

    /// <summary>Header template of the product column (Java <c>MSG_BOMListHeaderProduct</c>).</summary>
    private const string MSG_BOMListHeaderProduct = "@M_Product_ID@";

    /// <summary>Header template of the quantity column (Java <c>MSG_BOMListHeaderQty</c>).</summary>
    private const string MSG_BOMListHeaderQty = "@Qty@";

    /// <summary>Header template of the UOM column (Java <c>MSG_BOMListHeaderUOM</c>).</summary>
    private const string MSG_BOMListHeaderUOM = "@C_UOM_ID@";

    /// <summary>Editor type discriminator: check box (Java <c>EDITORTYPE_CHECK</c>).</summary>
    private const string EDITORTYPE_CHECK = "CHECK";

    /// <summary>Editor type discriminator: quantity (Java <c>EDITORTYPE_QTY</c>).</summary>
    private const string EDITORTYPE_QTY = "QTY";

    /// <summary>Editor type discriminator: unit of measure (Java <c>EDITORTYPE_UOM</c>).</summary>
    private const string EDITORTYPE_UOM = "UOM";

    /// <summary>Component type <c>Component</c> (Java <c>X_PP_Product_BOMLine.COMPONENTTYPE_Component</c>).</summary>
    private const string COMPONENTTYPE_Component = "CO";

    /// <summary>Component type <c>Option</c> (Java <c>X_PP_Product_BOMLine.COMPONENTTYPE_Option</c>).</summary>
    private const string COMPONENTTYPE_Option = "OP";

    /// <summary>Component type <c>Variant</c> (Java <c>X_PP_Product_BOMLine.COMPONENTTYPE_Variant</c>).</summary>
    private const string COMPONENTTYPE_Variant = "VA";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(BOMDropController));

    /// <summary>The context (Java <c>ctx</c>).</summary>
    private readonly IDictionary<string, object?> ctx;

    /// <summary>The window number associated with the form (Java <c>windowNo</c>).</summary>
    private int windowNo;

    /// <summary>The transaction name of the process info (Java <c>trxName</c>).</summary>
    private string? trxName;

    /// <summary>Whether any subcomponent can be exploded (Java <c>canExplodeBOM</c>).</summary>
    private bool canExplodeBOM;

    /// <summary>
    /// The state of one BOM-line selection row (Java's private inner class <c>Selection</c>).
    /// </summary>
    private sealed class Selection
    {
        /// <summary>Whether the row is selected (Java <c>isSelected</c>).</summary>
        public bool IsSelected;

        /// <summary>The product of the row (Java <c>m_product_id</c>).</summary>
        public int M_Product_ID;

        /// <summary>The displayed quantity (Java <c>qty</c>).</summary>
        public decimal? Qty;

        /// <summary>The unit of measure (Java <c>c_uom_id</c>).</summary>
        public int C_UOM_ID;

        /// <summary>The BOM line (Java <c>bomLine</c>), or <see langword="null"/>.</summary>
        public X_PP_Product_BOMLine? BomLine;

        /// <summary>The product name (Java <c>name</c>).</summary>
        public string? Name;

        /// <summary>The check/radio editor (Java <c>checkEditor</c>).</summary>
        public CEditor? CheckEditor;

        /// <summary>The quantity editor (Java <c>qtyEditor</c>).</summary>
        public CEditor? QtyEditor;

        /// <summary>The UOM editor (Java <c>uomEditor</c>).</summary>
        public CEditor? UomEditor;

        /// <summary>The feature key (Java <c>featureKey</c>).</summary>
        public string? FeatureKey;

        /// <summary>The item type (<c>CHECK</c> or <c>RADIO</c>, Java <c>type</c>).</summary>
        public string? Type;

        /// <summary>The parent product id (Java <c>parentProductID</c>).</summary>
        public int ParentProductID;

        /// <summary>The feature description (Java <c>feature</c>).</summary>
        public string? Feature;

        /// <summary>The base quantity used to recompute the displayed quantity (Java <c>baseQty</c>).</summary>
        public decimal? BaseQty;
    }

    /// <summary>
    /// Standard constructor (Java <c>BOMDropController(BOMDropForm)</c>).
    /// </summary>
    /// <param name="form">the form creating this instance of the controller.</param>
    public BOMDropController(BOMDropForm form)
    {
        this.form = form;
        ctx = Env.GetCtx();
    }

    /// <summary>Sets the process info structure (Java <c>setProcessInfo</c>).</summary>
    /// <param name="processInfo">the process info.</param>
    private void SetProcessInfo(ProcessInfo? processInfo) => this.processInfo = processInfo;

    /// <summary>
    /// Initialises the controller: validates the process info and creates the selection editors (Java <c>init</c>).
    /// </summary>
    /// <param name="processInfo">the process info data to use for this form.</param>
    /// <param name="windowNo">the window number associated with the form.</param>
    /// <returns><see langword="false"/> when the process info or a lookup cannot be used.</returns>
    public bool Init(ProcessInfo? processInfo, int windowNo)
    {
        SetProcessInfo(processInfo);
        this.windowNo = windowNo;

        //  Check if the process is being run from a document or the menu
        if (!CheckProcessInfo())
        {
            return false;
        }

        var ad_column_id = MColumn.GetColumn_ID(MProduct.Table_Name, MProduct.COLUMNNAME_M_Product_ID);
        var name = Msg.Translate(ctx, MProduct.COLUMNNAME_M_Product_ID);
        var validationCode = "IsBOM='Y' AND IsVerified='Y'";
        MLookup productLookup;
        try
        {
            productLookup = MLookupFactory.Get(ctx, windowNo,
                ad_column_id,
                DisplayType.TableDir, Env.GetLanguage(ctx), MProduct.COLUMNNAME_M_Product_ID, 0,
                false, validationCode);
        }
        catch (Exception e)
        {
            Log.Severe("Unable to load product lookup: " + Localized(e));
            return false;
        }

        var row = 0;
        product = null;
        m_product_id = 0;
        var productEditorLocal = form.CreateSelectionEditor(DisplayType.TableDir, productLookup, "", name, "", row, 0);
        productEditorLocal.SetValue(null);
        productEditorLocal.SetMandatory(true);
        productEditorLocal.SetBackground(true);
        AddListener(productEditorLocal);
        productEditor = productEditorLocal;

        var productQtyEditorLocal = form.CreateSelectionEditor(DisplayType.Quantity, null, Msg.Translate(ctx, "Qty"),
            Msg.Translate(ctx, "Qty"), "", row++, 2);
        productQtyEditorLocal.SetValue(1m);
        AddListener(productQtyEditorLocal);
        productQtyEditor = productQtyEditorLocal;

        var explodeBOMName = Msg.Translate(ctx, MSG_ExplodeBOM);
        var explodeBOMDesc = Msg.Translate(ctx, MSG_ExplodeBOMTooltip);
        var isExplodeBOMName = Msg.Translate(ctx, MSG_IsExplodeBOMName);
        var explodeBomEditorLocal = form.CreateSelectionEditor(DisplayType.YesNo, null, isExplodeBOMName,
            explodeBOMName, explodeBOMDesc, row++, 1);
        explodeBomEditorLocal.SetValue(false); // Default - don't explode
        AddListener(explodeBomEditorLocal);
        explodeBomEditor = explodeBomEditorLocal;

        //  If no PO, create editors for the possible documents
        if (po is null)
        {
            //  C_Order
            validationCode = "Processed='N' AND (DocStatus='DR' OR DocStatus='IP')";
            MLookup lookup;
            try
            {
                lookup = MLookupFactory.Get(ctx, windowNo,
                    MColumn.GetColumn_ID(MOrder.Table_Name, MOrder.COLUMNNAME_C_Order_ID),
                    DisplayType.TableDir, Env.GetLanguage(ctx), MOrder.COLUMNNAME_C_Order_ID, 0,
                    false, validationCode);
            }
            catch (Exception e)
            {
                Log.Severe("Unable to load order lookup: " + Localized(e));
                return false;
            }

            name = Msg.Translate(ctx, MOrder.COLUMNNAME_C_Order_ID);
            var orderEditorLocal = form.CreateSelectionEditor(DisplayType.TableDir, lookup, "", name, "", row++, 0);
            orderEditorLocal.SetMandatory(true);
            orderEditorLocal.SetBackground(true);
            AddListener(orderEditorLocal);
            orderEditor = orderEditorLocal;

            //  C_Invoice
            try
            {
                lookup = MLookupFactory.Get(ctx, windowNo,
                    MColumn.GetColumn_ID(MInvoice.Table_Name, MInvoice.COLUMNNAME_C_Invoice_ID),
                    DisplayType.TableDir, Env.GetLanguage(ctx), MInvoice.COLUMNNAME_C_Invoice_ID, 0,
                    false, validationCode);
            }
            catch (Exception e)
            {
                Log.Severe("Unable to load invoice lookup: " + Localized(e));
                return false;
            }

            name = Msg.Translate(ctx, MInvoice.COLUMNNAME_C_Invoice_ID);
            var invoiceEditorLocal = form.CreateSelectionEditor(DisplayType.TableDir, lookup, "", name, "", row++, 0);
            invoiceEditorLocal.SetMandatory(true);
            invoiceEditorLocal.SetBackground(true);
            AddListener(invoiceEditorLocal);
            invoiceEditor = invoiceEditorLocal;

            //  C_Project
            validationCode = "Processed='N' AND IsSummary='N' AND IsActive='Y'"
                             + " AND ProjectCategory<>'S'";
            try
            {
                lookup = MLookupFactory.Get(ctx, windowNo,
                    MColumn.GetColumn_ID(MProject.Table_Name, MProject.COLUMNNAME_C_Project_ID),
                    DisplayType.TableDir, Env.GetLanguage(ctx), MProject.COLUMNNAME_C_Project_ID, 0,
                    false, validationCode);
            }
            catch (Exception e)
            {
                Log.Severe("Unable to load project lookup: " + Localized(e));
                return false;
            }

            name = Msg.Translate(ctx, MProject.COLUMNNAME_C_Project_ID);
            var projectEditorLocal = form.CreateSelectionEditor(DisplayType.TableDir, lookup, "", name, "", row++, 0);
            projectEditorLocal.SetMandatory(true);
            projectEditorLocal.SetBackground(true);
            AddListener(projectEditorLocal);
            projectEditor = projectEditorLocal;
        }

        EnableConfirmOK();

        return true;
    }

    /// <summary>
    /// Validates the process info data if it exists (Java <c>checkProcessInfo</c>).
    /// </summary>
    /// <returns><see langword="false"/> if there is an incompatibility with the process info.</returns>
    private bool CheckProcessInfo()
    {
        //  The processinfo data may not be set, which is OK. Its mostly dummy data for this controller.
        //
        //  Determine the interface type being used.  Its set explicitly in the ProcessInfo data
        //  but we will fallback to testing the stack trace in case it wasn't.  Note that the
        //  stack trace test may not be accurate as it depends on the calling class names.
        if (processInfo is null || processInfo.GetInterfaceType().Equals(ProcessInfo.INTERFACE_TYPE_NOT_SET,
                StringComparison.Ordinal))
        {
            // Need to know which interface is being used as the events may be different and the proper
            // listeners have to be activated.  Test the calling stack trace for "webui".
            // If not found, assume the SWING interface
            var stackTrace = Environment.StackTrace;
            if (stackTrace.Contains("webui", StringComparison.Ordinal)
                || stackTrace.Contains("zk.ui", StringComparison.Ordinal))
            {
                isSwing = false;
            }

            Log.Warning("Process Info is null or interface type is not set. Testing isSwing = " + isSwing);
        }
        else
        {
            isSwing = processInfo.GetInterfaceType().Equals(ProcessInfo.INTERFACE_TYPE_SWING, StringComparison.Ordinal);
        }

        // Get the transaction name
        if (processInfo is null)
        {
            trxName = null;
            return true;
        }

        trxName = processInfo.GetTransactionName();

        var ad_table_id = processInfo.GetTable_ID();
        var record_id = processInfo.GetRecord_ID();

        //  If there is no table, assume we are running from the menu
        if (ad_table_id != 0)
        {
            //  BOM drop is allowed on three tables: C_Order, C_Invoice and M_Project
            const string allowedTables = "C_Order,C_Invoice,C_Project";
            var table = MTable.Get(ctx, ad_table_id);
            if (table is null || table.GetID() <= 0)
            {
                Log.Severe("Unable to find table: " + ad_table_id);
                return false;
            }

            if (!allowedTables.Contains(table.GetTableName() ?? "", StringComparison.Ordinal))
            {
                Log.Severe("Table not supported for BOM Drop: " + ad_table_id);
                return false;
            }

            po = table.GetPO(record_id, processInfo.GetTransactionName());
            if (po is null)
            {
                Log.Severe("Unable to load PO for table and record: " + ad_table_id + ", " + record_id);
                return false;
            }

            // Projects are not Documents
            if (po is DocAction docAction
                && !DocAction.STATUS_Drafted.Equals(docAction.GetDocStatus(), StringComparison.Ordinal)
                && !DocAction.STATUS_InProgress.Equals(docAction.GetDocStatus(), StringComparison.Ordinal))
            {
                Log.Severe("Document not draft or in progress: " + po);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Adds the event handling to a created editor (Java <c>addListener</c>): Swing uses the vetoable-change listeners and
    /// ZK the value-change listeners.
    /// </summary>
    /// <param name="editor">the editor.</param>
    private void AddListener(CEditor editor)
    {
        if (isSwing)
        {
            editor.AddVetoableChangeListener(this);
        }
        else
        {
            editor.AddValueChangeListener(this);
        }
    }

    /// <inheritdoc />
    public void ValueChange(ValueChangeEvent evt)
    {
        try
        {
            EventResponse(evt, evt.Source, evt.PropertyName, evt.NewValue, evt.OldValue);
        }
        catch (PropertyVetoException)
        {
            // Shouldn't happen for ZK
        }
    }

    /// <inheritdoc />
    public void VetoableChange(PropertyChangeEvent evt)
    {
        // Pass the valueChange event to the eventResponse method
        EventResponse(evt, evt.Source, evt.PropertyName, evt.NewValue, evt.OldValue);
    }

    /// <summary>
    /// Responds to the editor events (Java <c>eventResponse</c>).
    /// </summary>
    /// <param name="evt">the original event object.</param>
    /// <param name="source">the event source.</param>
    /// <param name="propertyName">the changed property.</param>
    /// <param name="newValue">the new value.</param>
    /// <param name="oldValue">the old value.</param>
    /// <exception cref="PropertyVetoException">when a component selection is refused.</exception>
    private void EventResponse(object? evt, object? source, string? propertyName, object? newValue, object? oldValue)
    {
        if (source is not CEditor editor)
        {
            return;
        }

        // Check for changes. Null and Empty strings are equivalent values.
        if ((newValue is null || newValue.ToString()!.Length == 0)
            && (oldValue is null || oldValue.ToString()!.Length == 0)
            || newValue is not null && newValue.Equals(oldValue)) // No change.
        {
            return;
        }

        // Set the editor value - In the main application, this is performed in the GridField
        // and the value is sent to the editor via a property change.  Here, we don't have the
        // GridField so we can set the value directly.  If we don't do this, the value of the
        // editor and its display may not match.

        if (ReferenceEquals(editor, productEditor))
        {
            if (newValue is int newProductId)
            {
                m_product_id = newProductId;
                product = MProduct.Get(ctx, m_product_id);
                if (productQtyEditor?.GetValue() is not decimal currentQty || currentQty == 0m)
                {
                    productQtyEditor?.SetValue(1m);
                }
            }
            else
            {
                m_product_id = 0;
                product = null;
                productQtyEditor?.SetValue(null);
                productEditor?.SetBackground(true);
            }

            productEditor?.SetValue(newValue);
            // Assume mandatory
            productEditor?.SetBackground(product is null || product.M_Product_ID == 0);
            productQtyEditor?.SetBackground(product is null || product.M_Product_ID == 0);
            FillBOMList(); // This will clear the list if the product is null.
        }

        if (ReferenceEquals(editor, productQtyEditor))
        {
            decimal? old = null;
            if (oldValue is string oldText
                && decimal.TryParse(oldText, NumberStyles.Number, CultureInfo.InvariantCulture, out var oldNumber))
            {
                old = oldNumber;
            }

            productQtyEditor?.SetValue(newValue);

            //  Flag null or zero quantity as an error
            //  Negative qty is allowed for corrections
            if (newValue is null || newValue.ToString()!.Length == 0
                || newValue is int intValue && intValue == 0
                || newValue is decimal decimalValue && decimalValue == 0m)
            {
                productQtyEditor?.SetBackground(true);
                return;
            }

            productQtyEditor?.SetBackground(false);

            //	Java compares BigDecimal.compareTo(old); a null old value is treated as "changed" instead of an NPE.
            if (newValue is decimal newQuantity && (old is null || newQuantity != old.Value))
            {
                UpdateBOMListQty();
            }
        }

        if (ReferenceEquals(editor, explodeBomEditor))
        {
            // No need to set the value for a checkbox
            FillBOMList();
        }

        //  The order, invoice and project editors, if they exist,
        //  need some support to ensure only one is selected at a
        //  time.
        if (ReferenceEquals(editor, orderEditor))
        {
            orderEditor?.SetValue(newValue);
            if (newValue is int c_order_id)
            {
                if (c_order_id > 0)
                {
                    po = new MOrder(ctx, c_order_id, trxName);
                    orderEditor?.SetMandatory(true);
                    invoiceEditor?.SetMandatory(false);
                    invoiceEditor?.SetValue(null);
                    projectEditor?.SetMandatory(false);
                    projectEditor?.SetValue(null);
                }
                else
                {
                    po = null;
                }
            }
        }

        if (ReferenceEquals(editor, invoiceEditor))
        {
            invoiceEditor?.SetValue(newValue);
            if (newValue is int c_invoice_id)
            {
                if (c_invoice_id > 0)
                {
                    po = new MInvoice(ctx, c_invoice_id, trxName);
                    invoiceEditor?.SetMandatory(true);
                    orderEditor?.SetMandatory(false);
                    orderEditor?.SetValue(null);
                    projectEditor?.SetMandatory(false);
                    projectEditor?.SetValue(null);
                }
                else
                {
                    po = null;
                }
            }
        }

        if (ReferenceEquals(editor, projectEditor))
        {
            projectEditor?.SetValue(newValue);
            if (newValue is int c_project_id)
            {
                if (c_project_id > 0)
                {
                    po = new MProject(ctx, c_project_id, trxName);
                    projectEditor?.SetMandatory(true);
                    orderEditor?.SetMandatory(false);
                    orderEditor?.SetValue(null);
                    invoiceEditor?.SetMandatory(false);
                    invoiceEditor?.SetValue(null);
                }
                else
                {
                    po = null;
                }
            }
        }

        if (po is null)
        {
            orderEditor?.SetMandatory(true);
            invoiceEditor?.SetMandatory(true);
            projectEditor?.SetMandatory(true);
            orderEditor?.SetBackground(true);
            invoiceEditor?.SetBackground(true);
            projectEditor?.SetBackground(true);
        }
        else
        {
            orderEditor?.SetBackground(false);
            invoiceEditor?.SetBackground(false);
            projectEditor?.SetBackground(false);
        }

        // In the BOM Item List, was something selected or deselected?
        var index = GetEditorIndex(EDITORTYPE_CHECK, editor);
        if (index >= 0)
        {
            //  Ignore changes from component items
            if (COMPONENTTYPE_Component.Equals(selectionList[index].BomLine?.ComponentType, StringComparison.Ordinal))
            {
                editor.SetValue(true); // Has to be selected
                if (isSwing)
                {
                    if (evt is PropertyChangeEvent pce)
                    {
                        throw new PropertyVetoException(pce.PropertyName, pce);
                    }
                }
            }

            UpdateSelection();
            UpdateCaption(index);
        } //	CheckBox or Radio
        else
        {
            index = GetEditorIndex(EDITORTYPE_QTY, editor);
            if (index >= 0 && newValue is decimal qtyValue)
            {
                selectionList[index].Qty = qtyValue;
                editor.SetBackground(false);
            }
            else
            {
                // Handle changes to the UOM and update the Qty accordingly.
                index = GetEditorIndex(EDITORTYPE_UOM, editor);
                if (index >= 0 && newValue is int newUomId && oldValue is int oldUomId)
                {
                    // Convert qty to new UOM
                    //  Assume qty is for the old UOM and convert to the product uom
                    var productQty = MUOMConversion.ConvertProductFrom(ctx,
                        selectionList[index].M_Product_ID, oldUomId, selectionList[index].Qty);
                    if (productQty is null)
                    {
                        // No conversion
                        selectionList[index].UomEditor?.SetValue(oldValue);
                        selectionList[index].C_UOM_ID = oldUomId;
                        if (isSwing && evt is PropertyChangeEvent vetoEvent)
                        {
                            throw new PropertyVetoException(vetoEvent.PropertyName, vetoEvent);
                        }

                        return;
                    }

                    // Convert from the product UOM to the new UOM
                    var newQty = MUOMConversion.ConvertProductTo(ctx,
                        selectionList[index].M_Product_ID, newUomId, productQty);
                    if (newQty is null)
                    {
                        // No conversion
                        selectionList[index].UomEditor?.SetValue(oldValue);
                        selectionList[index].C_UOM_ID = oldUomId;
                        if (isSwing && evt is PropertyChangeEvent vetoEvent)
                        {
                            throw new PropertyVetoException(vetoEvent.PropertyName, vetoEvent);
                        }

                        return;
                    }

                    // Update the qty editor
                    newQty = Math.Round(newQty.Value,
                        MUOM.GetPrecision(ctx, selectionList[index].C_UOM_ID), MidpointRounding.AwayFromZero);
                    selectionList[index].C_UOM_ID = newUomId;
                    selectionList[index].UomEditor?.SetValue(newUomId);
                    selectionList[index].QtyEditor?.SetValue(newQty);
                    selectionList[index].Qty = newQty;
                }
            }
        }

        EnableConfirmOK();
    }

    /// <summary>
    /// Recomputes the quantity of every BOM line from the selection quantity (Java <c>updateBOMListQty</c>).
    /// </summary>
    private void UpdateBOMListQty()
    {
        if (productQtyEditor is null)
        {
            return;
        }

        if (selectionList.Count == 0)
        {
            return;
        }

        var qty = productQtyEditor.GetValue() is decimal value ? value : 0m;

        foreach (var selection in selectionList)
        {
            selection.Qty = (selection.BaseQty ?? 0m) * qty;
            selection.QtyEditor?.SetValue(selection.Qty);
        }
    }

    /// <summary>
    /// Returns the index of the editor in the BOM item selection list (Java <c>getEditorIndex</c>).
    /// </summary>
    /// <param name="editorType">the editor type (<see cref="EDITORTYPE_CHECK"/>, <see cref="EDITORTYPE_QTY"/> or
    /// <see cref="EDITORTYPE_UOM"/>).</param>
    /// <param name="editor">the editor.</param>
    /// <returns>the index, or <c>-1</c> when the editor is not part of the list.</returns>
    private int GetEditorIndex(string editorType, CEditor? editor)
    {
        if (!(EDITORTYPE_CHECK + EDITORTYPE_QTY + EDITORTYPE_UOM).Contains(editorType, StringComparison.Ordinal))
        {
            throw new ArgumentException("Unknonwn editorType: " + editorType);
        }

        if (editor is null)
        {
            return -1;
        }

        for (var i = 0; i < selectionList.Count; i++)
        {
            if (EDITORTYPE_CHECK.Equals(editorType, StringComparison.Ordinal)
                && ReferenceEquals(editor, selectionList[i].CheckEditor)
                || EDITORTYPE_QTY.Equals(editorType, StringComparison.Ordinal)
                && ReferenceEquals(editor, selectionList[i].QtyEditor)
                || EDITORTYPE_UOM.Equals(editorType, StringComparison.Ordinal)
                && ReferenceEquals(editor, selectionList[i].UomEditor))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Enables or disables the OK button of the form's confirm panel (Java <c>enableConfirmOK</c>).</summary>
    private void EnableConfirmOK() => form.EnableConfirmOK(m_product_id > 0 && po is not null);

    /// <summary>
    /// Fills the BOM item list with data, or clears it when no BOM is selected (Java <c>fillBOMList</c>).
    /// </summary>
    private void FillBOMList()
    {
        form.ClearBOMList();
        selectionList.Clear();
        knownFeatures.Clear();
        canExplodeBOM = false;

        var currentProduct = product;
        if (currentProduct is not null)
        {
            form.SetBOMListHeaders(" ",
                Msg.ParseTranslation(ctx, MSG_BOMListHeaderProduct),
                Msg.ParseTranslation(ctx, MSG_BOMListHeaderQty),
                Msg.ParseTranslation(ctx, MSG_BOMListHeaderUOM));

            // A recursive function
            AddBOMLines(currentProduct, productQtyEditor?.GetValue() is decimal qty ? qty : 0m, 1m);

            UpdateSelection();
            UpdateCaption(-1);

            if (selectionList.Count > 0)
            {
                form.EnableBOMList();
            }

            if (!canExplodeBOM)
            {
                explodeBomEditor?.SetValue(false);
                explodeBomEditor?.SetReadWrite(false);
            }
            else
            {
                // Leave the current value alone
                explodeBomEditor?.SetReadWrite(true);
            }
        }

        form.SizeIt();

        EnableConfirmOK();
    }

    /// <summary>
    /// Called by the view when the user selects OK in the confirm panel (Java <c>confirmOK</c>): the target document is
    /// saved inside a local transaction and closed.
    /// </summary>
    public void ConfirmOK()
    {
        var target = po;
        if (m_product_id <= 0 || target is null)
        {
            Log.Severe("BOMDrop Confirmed (OK) but nothing selected or PO not identified.");
            DisposeController();
            return;
        }

        //  Save the PO.  Rollback if there is an error.  We don't want to
        //  save only the good lines as that would represent a partial Drop
        //  and correcting a partial Drop is a bit tedious.  Its easier to
        //  repeat the BOM Drop once the error is fixed.  Most typical error:
        //  - Product not on Price List.
        var trxName = Trx.CreateTrxName("BOMDrop");
        var localTrx = Trx.Get(trxName, true);
        try
        {
            target.Set_TrxName(trxName);

            if (target is MOrder)
            {
                SaveOrder();
            }
            else if (target is MInvoice)
            {
                SaveInvoice();
            }
            else if (target is MProject)
            {
                SaveProject();
            }
            else
            {
                throw new AdempiereException("Unknown PO: " + target);
            }
        }
        catch (AdempiereException e)
        {
            form.ShowDialog("Error", Localized(e));
            localTrx?.Rollback();
        }

        localTrx?.Close(); //  Will commit
        DisposeController();
    }

    /// <summary>Clears the model references and disposes the form (Java <c>dispose</c>).</summary>
    private void DisposeController()
    {
        po = null;
        product = null;
        productEditor = null;
        invoiceEditor = null;
        orderEditor = null;
        projectEditor = null;

        form.Dispose();
    }

    /// <summary>Called by the view when the user cancels the form (Java <c>confirmCancel</c>).</summary>
    public void ConfirmCancel() => DisposeController();

    /// <summary>
    /// Adds the BOM lines of a product to the selection list, recursively when "Explode BOM" is selected (Java
    /// <c>addBOMLines</c>).
    /// </summary>
    /// <param name="product">the product.</param>
    /// <param name="qty">the quantity.</param>
    /// <param name="baseQty">the total quantity of the BOM if the top-level quantity was one.</param>
    private void AddBOMLines(MProduct product, decimal qty, decimal baseQty)
    {
        var bom = GetDefaultProductBom(product, null);
        if (bom is null)
        {
            //	Java dereferences the missing default BOM; the guard keeps the form usable when there is none.
            Log.Warning("No default BOM for product " + product.M_Product_ID);
            return;
        }

        foreach (var productBomLineId in GetProductBomLines(bom.PP_Product_BOM_ID))
        {
            var productBomLine = new X_PP_Product_BOMLine(Env.GetCtx(), productBomLineId, null);
            AddBOMLine(product.M_Product_ID, productBomLine, qty, baseQty);
        }
    }

    /// <summary>Gets the BOM line ids of a product BOM (Java <c>getProductBomLines</c>).</summary>
    /// <param name="productBomId">the <c>PP_Product_BOM_ID</c>.</param>
    /// <returns>the BOM line ids, ordered by line number.</returns>
    private static List<int> GetProductBomLines(int productBomId)
        => new Query(Env.GetCtx(), X_PP_Product_BOMLine.Table_Name,
                X_PP_Product_BOMLine.COLUMNNAME_PP_Product_BOM_ID + "=?", null)
            .SetParameters(productBomId)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_PP_Product_BOMLine.COLUMNNAME_Line)
            .GetIDsAsList();

    /// <summary>
    /// Gets the BOM with the default logic: product = BOM product and BOM value = product value (Java
    /// <c>getDefaultProductBom</c>).
    /// </summary>
    /// <param name="product">the product.</param>
    /// <param name="trxName">the transaction name.</param>
    /// <returns>the BOM, or <see langword="null"/>.</returns>
    private static X_PP_Product_BOM? GetDefaultProductBom(MProduct product, string? trxName)
        => new Query(product.GetCtx(), X_PP_Product_BOM.Table_Name, "M_Product_ID=? AND Value=?", trxName)
            .SetParameters(product.M_Product_ID, product.Value)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .First<X_PP_Product_BOM>();

    /// <summary>
    /// Returns the absolute (unified) quantity of a BOM line: <c>QtyBatch / 100</c> when the line is a quantity
    /// percentage, otherwise <c>QtyBOM</c> (Java <c>getQty</c>).
    /// </summary>
    /// <param name="line">the BOM line.</param>
    /// <param name="includeScrapQty">whether the scrap quantity is used for the calculation.</param>
    /// <returns>the quantity.</returns>
    private static decimal GetQty(X_PP_Product_BOMLine line, bool includeScrapQty)
    {
        var precision = MUOM.GetPrecision(line.GetCtx(), line.C_UOM_ID);
        decimal qty;
        if (line.IsQtyPercentage == "Y")
        {
            precision += 2;
            qty = Math.Round((line.QtyBatch ?? 0m) / 100m, precision, MidpointRounding.AwayFromZero);
        }
        else
        {
            qty = line.QtyBOM ?? 0m;
        }

        //
        if (includeScrapQty)
        {
            var scrapDec = Math.Round((line.Scrap ?? 0m) / 100m, 12, MidpointRounding.AwayFromZero);
            qty = Math.Round(qty / (1m - scrapDec), precision, MidpointRounding.AwayFromZero);
        }

        //
        if (GetScale(qty) > precision)
        {
            qty = Math.Round(qty, precision, MidpointRounding.AwayFromZero);
        }

        //
        return qty;
    }

    /// <summary>
    /// Returns the scale of a decimal, the CLR equivalent of <c>BigDecimal.scale()</c>.
    /// </summary>
    /// <param name="value">the value.</param>
    /// <returns>the number of decimal places.</returns>
    private static int GetScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0x7F;

    /// <summary>
    /// Adds one BOM line to the selection list or, when "Explode BOM" is selected, explodes the line if it is a BOM itself
    /// (Java <c>addBOMLine</c>).
    /// </summary>
    /// <param name="parentProductID">the parent product id.</param>
    /// <param name="line">the BOM line.</param>
    /// <param name="qty">the quantity.</param>
    /// <param name="baseQty">the base quantity.</param>
    private void AddBOMLine(int parentProductID, X_PP_Product_BOMLine line, decimal qty, decimal baseQty)
    {
        Log.Info(line.ToString());
        var bomType = line.ComponentType;
        string? itemType = null;
        //
        var lineQty = GetQty(line, false);
        var product = MProduct.Get(line.GetCtx(), line.M_Product_ID);
        if (product is null)
        {
            return;
        }

        // Set a flag if any subcomponent is a bom that can be exploded
        if (product.IsBOM == "Y" && product.IsVerified == "Y")
        {
            canExplodeBOM = true;
        }

        var explodeBOM = explodeBomEditor?.GetValue() is bool explode && explode;
        if (explodeBOM && product.IsBOM == "Y" && product.IsVerified == "Y")
        {
            AddBOMLines(product, lineQty * qty, lineQty * baseQty); //	recursive
        }
        else
        {
            if (COMPONENTTYPE_Component.Equals(bomType, StringComparison.Ordinal)
                || COMPONENTTYPE_Option.Equals(bomType, StringComparison.Ordinal))
            {
                itemType = BOMDropForm.ITEMTYPE_CHECK;
            }
            else if (COMPONENTTYPE_Variant.Equals(bomType, StringComparison.Ordinal))
            {
                itemType = BOMDropForm.ITEMTYPE_RADIO;
            }

            // Ignore other component types - packaging, phantom etc...
            if (!global::Compiere.Util.Util.IsEmpty(itemType))
            {
                var selection = new Selection
                {
                    BomLine = line,
                    Type = itemType,
                    M_Product_ID = product.M_Product_ID,
                    C_UOM_ID = line.C_UOM_ID,
                    ParentProductID = parentProductID,
                    Feature = line.Feature,
                    Name = product.Name,
                    BaseQty = GetQty(line, false) * baseQty,
                };
                var displayedQty = Math.Round(GetQty(line, false) * qty,
                    MUOM.GetPrecision(ctx, line.C_UOM_ID), MidpointRounding.AwayFromZero);
                selection.Qty = displayedQty;

                selectionList.Add(selection);

                AddDisplay(selection);
            }
        }
    }

    /// <summary>
    /// Adds one BOM line to the selection list display and creates its editors (Java <c>addDisplay</c>).
    /// </summary>
    /// <param name="selection">the selection row.</param>
    private void AddDisplay(Selection selection)
    {
        object? featureObject = null;

        if (!global::Compiere.Util.Util.IsEmpty(selection.BomLine?.Feature, true)) // non-whitespace
        {
            selection.Feature = global::Compiere.Util.Util.CleanWhitespace(selection.BomLine?.Feature ?? "");
            selection.FeatureKey = selection.Feature + "_" + selection.ParentProductID + "_" + selection.Type;
            if (knownFeatures.TryGetValue(selection.FeatureKey, out var known))
            {
                featureObject = known;
            }
            else
            {
                featureObject = form.CreateFeature(selection.FeatureKey, selection.Feature);
                knownFeatures[selection.FeatureKey] = featureObject;
            }
        }

        MLookup? uomLookup = null;
        var valRule = MValRule.Get(ctx, 210); //  Hardcoded "C_UOM Product Options"
        var validation = valRule.Code ?? "";
        validation = validation.Replace("@M_Product_ID@", selection.M_Product_ID.ToString(CultureInfo.InvariantCulture),
            StringComparison.Ordinal);
        var ad_column_id = MColumn.GetColumn_ID(MUOM.Table_Name, MUOM.COLUMNNAME_C_UOM_ID);
        try
        {
            uomLookup = MLookupFactory.Get(ctx, windowNo,
                ad_column_id,
                DisplayType.TableDir, Env.GetLanguage(ctx), MUOM.COLUMNNAME_C_UOM_ID, 0,
                false, validation);
        }
        catch (Exception e)
        {
            Log.Severe("Unable to load UOM lookup: " + Localized(e));
        }

        selection.CheckEditor = form.AddCheck(featureObject, selection.Type ?? BOMDropForm.ITEMTYPE_CHECK,
            selection.Name ?? "");
        selection.QtyEditor = form.AddQty(featureObject, selection.Qty ?? 0m);
        selection.UomEditor = form.AddUOM(featureObject, uomLookup, selection.C_UOM_ID);
        if (selection.CheckEditor is not null)
        {
            AddListener(selection.CheckEditor);
        }

        if (selection.QtyEditor is not null)
        {
            AddListener(selection.QtyEditor);
        }

        if (selection.UomEditor is not null)
        {
            AddListener(selection.UomEditor);
        }
    }

    /// <summary>Saves the selections to the order (Java <c>saveOrder</c>).</summary>
    /// <returns><see langword="true"/> when saved.</returns>
    private bool SaveOrder()
    {
        Log.Config("C_Order_ID=" + po?.GetID());
        var order = (MOrder)po!;

        var lineCount = 0;

        //	for all bom lines
        for (var i = 0; i < selectionList.Count; i++)
        {
            if (selectionList[i].IsSelected)
            {
                decimal? qty = selectionList[i].Qty;
                var M_Product_ID = selectionList[i].M_Product_ID;
                var C_UOM_ID = selectionList[i].C_UOM_ID;
                //	Create Line
                var ol = new MOrderLine(order);

                //  Set the product and UOM - pricing is based on the product
                //  UOM
                ol.setM_Product_ID(M_Product_ID, true);

                //  If the BOM Drop UOM is different, convert the quantity to
                //  the Product UOM
                if (ol.C_UOM_ID != C_UOM_ID)
                {
                    //  Convert the quantity
                    qty = MUOMConversion.ConvertProductFrom(ctx, M_Product_ID, C_UOM_ID, qty);
                }

                ol.setQty(qty);

                ol.setPrice();
                ol.setTax();
                ol.SaveEx();
                lineCount++;
            } //	line selected
        } //	for all bom lines

        var result = "@C_Order_ID@ " + order.GetDocumentNo() + ": " + lineCount;
        result = Msg.ParseTranslation(ctx, result);
        form.ShowDialog("Inserted", result);

        Log.Config("#" + lineCount);

        return true;
    }

    /// <summary>Saves the selections to the invoice (Java <c>saveInvoice</c>).</summary>
    /// <returns><see langword="true"/> when saved.</returns>
    private bool SaveInvoice()
    {
        Log.Config("C_Invoice_ID=" + po?.GetID());
        var invoice = (MInvoice)po!;

        var lineCount = 0;

        //	for all bom lines
        for (var i = 0; i < selectionList.Count; i++)
        {
            if (selectionList[i].IsSelected)
            {
                decimal? qty = selectionList[i].Qty;
                var M_Product_ID = selectionList[i].M_Product_ID;
                var C_UOM_ID = selectionList[i].C_UOM_ID;
                //	Create Line
                var il = new MInvoiceLine(invoice);

                //  Set the product and UOM - pricing is based on the product
                //  UOM
                il.setM_Product_ID(M_Product_ID, true);

                //  If the BOM Drop UOM is different, convert the quantity to
                //  the Product UOM
                if (il.C_UOM_ID != C_UOM_ID)
                {
                    //  Convert the quantity
                    qty = MUOMConversion.ConvertProductFrom(ctx, M_Product_ID, C_UOM_ID, qty);
                }

                il.setQty(qty);

                il.setPrice();
                il.setTax();
                if (il.Save())
                {
                    lineCount++;
                }
                else
                {
                    Log.Log(LogLevel.Severe, "Line not saved");
                }
            } //	line selected
        } //	for all bom lines

        var result = "@C_Invoice_ID@ " + invoice.GetDocumentNo() + ": " + lineCount;
        result = Msg.ParseTranslation(ctx, result);
        form.ShowDialog("Inserted", result);

        Log.Config("#" + lineCount);

        return true;
    }

    /// <summary>Saves the selections to the project (Java <c>saveProject</c>).</summary>
    /// <returns><see langword="true"/> when saved.</returns>
    private bool SaveProject()
    {
        Log.Config("C_Project_ID=" + po?.GetID());
        var project = (MProject)po!;

        var lineCount = 0;

        //	for all bom lines
        for (var i = 0; i < selectionList.Count; i++)
        {
            if (selectionList[i].IsSelected)
            {
                var qty = selectionList[i].Qty;
                var M_Product_ID = selectionList[i].M_Product_ID;
                //	Create Line
                var pl = new MProjectLine(project);
                pl.M_Product_ID = M_Product_ID;
                pl.PlannedQty = qty;
                //	pl.setPlannedPrice();
                if (pl.Save())
                {
                    lineCount++;
                }
                else
                {
                    Log.Log(LogLevel.Severe, "Line not saved");
                }
            } //	line selected
        } //	for all bom lines

        var result = "@C_Project_ID@ " + project.Value + ": " + lineCount;
        result = Msg.ParseTranslation(ctx, result);
        form.ShowDialog("Inserted", result);

        Log.Config("#" + lineCount);

        return true;
    }

    /// <summary>
    /// Updates the selection list and the read/write state of the editors according to the items selected (Java
    /// <c>updateSelection</c>): all items are visited because radio buttons do not send events when rows are deselected.
    /// </summary>
    private void UpdateSelection()
    {
        for (var i = 0; i < selectionList.Count; i++)
        {
            selectionList[i].IsSelected = IsItemSelected(selectionList[i].CheckEditor);
            selectionList[i].QtyEditor?.SetReadWrite(selectionList[i].IsSelected);
            selectionList[i].UomEditor?.SetReadWrite(selectionList[i].IsSelected);
        }
    }

    /// <summary>
    /// Updates the captions of the feature groups (Java <c>updateCaption</c>).
    /// </summary>
    /// <param name="index">the affected selection row, or <c>-1</c> for all features.</param>
    private void UpdateCaption(int index)
    {
        if (knownFeatures.Count == 0)
        {
            return; //  No features with captions
        }

        var featureDetail = "";

        var features = new List<string>();
        var names = new List<string>();

        //  Find the affected feature or all features
        if (index >= 0)
        {
            var featureKey = selectionList[index].FeatureKey;
            if (global::Compiere.Util.Util.IsEmpty(featureKey))
            {
                return;
            }

            features.Add(featureKey!);
            names.Add(selectionList[index].Feature ?? "");
        }
        else
        {
            for (var i = 0; i < selectionList.Count; i++)
            {
                var featureKey = selectionList[i].FeatureKey;
                if (global::Compiere.Util.Util.IsEmpty(featureKey))
                {
                    continue;
                }

                if (!features.Contains(featureKey!))
                {
                    features.Add(featureKey!);
                    names.Add(selectionList[i].Feature ?? "");
                }
            }
        }

        if (features.Count == 0)
        {
            return; // Nothing to update
        }

        //  Now check which items are selected within the feature
        for (var fi = 0; fi < features.Count; fi++) // One or all
        {
            var countSelected = 0;
            var radioType = false;
            var name = "";
            var featureName = "";
            object? feature;
            var qty = 0m;

            var featureKey = features[fi];
            featureName = names[fi];
            feature = knownFeatures.TryGetValue(featureKey, out var known) ? known : null;
            var scale = 0;

            for (var i = 0; i < selectionList.Count; i++)
            {
                if (featureKey.Equals(selectionList[i].FeatureKey, StringComparison.Ordinal))
                {
                    if (IsItemSelected(selectionList[i].CheckEditor))
                    {
                        countSelected++;
                        name = selectionList[i].Name ?? "";
                        radioType = BOMDropForm.ITEMTYPE_RADIO.Equals(selectionList[i].Type, StringComparison.Ordinal);
                        qty = selectionList[i].Qty ?? 0m;
                        scale = MUOM.GetPrecision(ctx, selectionList[i].C_UOM_ID);
                    }
                }
            }

            if (countSelected == 0)
            {
                featureDetail = Msg.Translate(ctx, MSG_NothingSelected);
            }
            else if (!radioType)
            {
                featureDetail = countSelected == 1
                    ? countSelected + " " + Msg.Translate(ctx, MSG_ItemSelectedSingular)
                    : countSelected + " " + Msg.Translate(ctx, MSG_ItemSelectedPlural);
            }
            else
            {
                featureDetail = name + " (" + FormatQuantity(qty, scale) + ")";
            }

            form.UpdateFeatureCaption(feature, featureName + " - " + featureDetail);
        }
    }

    /// <summary>
    /// Formats a quantity with the given scale, the CLR equivalent of <c>BigDecimal.setScale(scale).toString()</c>
    /// (Java <c>updateCaption</c>).
    /// </summary>
    /// <param name="qty">the quantity.</param>
    /// <param name="scale">the number of decimal places.</param>
    /// <returns>the formatted quantity.</returns>
    private static string FormatQuantity(decimal qty, int scale)
        => Math.Round(qty, scale, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Tests whether the editor is selected (Java <c>isItemSelected</c>): a <see cref="bool"/> <see langword="true"/> or a
    /// string <c>Y</c>.
    /// </summary>
    /// <param name="cEditor">the editor.</param>
    /// <returns>the flag.</returns>
    private static bool IsItemSelected(CEditor? cEditor)
    {
        var value = cEditor?.GetValue();
        if (value is bool selected)
        {
            return selected;
        }

        return "Y".Equals(value);
    }
}
