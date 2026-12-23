using Adempiere.Exceptions;
using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Generate-shipment (manual) view: warehouse, business partner, source document type and document action parameters on top
/// of the generic <see cref="VGenPanel"/>, driving <see cref="InOutGen"/>. Port of
/// <c>org.compiere.apps.form.VInOutGen</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="InOutGen"/> and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; the port implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/>, and the source-comparison listener becomes
/// <see cref="ActionPerformed(string)"/> driven by the combo box's <see cref="ComboBox.SelectedIndexChanged"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>VComboBox.addItem(...)</c> → <see cref="ComboBox.Items"/>; <c>getSelectedItem</c> → <see cref="ComboBox.SelectedItem"/>
/// (<see cref="KeyNamePair"/> values are kept, as in Java).</item>
/// <item><c>VLookup.addVetoableChangeListener(this)</c> → <see cref="VLookup.AddVetoableChangeListener"/> and
/// <c>vetoableChange</c> → <see cref="VetoableChange"/> with the ported <see cref="PropertyChangeEvent"/>.</item>
/// <item><c>fWarehouse.set_oldValue()</c> → <see cref="VLookup.Set_oldValue"/>; <c>setValue</c>/<c>getValue</c> →
/// <see cref="VLookup.SetValue"/>/<see cref="VLookup.GetValue"/>.</item>
/// <item><c>autoQuery()</c> is the <see cref="FormPanel"/> default interface method, called through the interface:
/// <c>((FormPanel)this).AutoQuery()</c>.</item>
/// <item><c>FillMandatoryException("M_Warehouse_ID")</c> → the ported <see cref="FillMandatoryException"/> (thrown from
/// <see cref="Validate"/>, as in Java).</item>
/// <item><c>ADialog.error(windowNo, panel, "Error", detail)</c> (4 arguments) → <see cref="ShowError"/>, which folds the
/// detail into the translated message (the same substitution <c>VCreateFromPanel</c> documents).</item>
/// <item><c>super.dynInit()</c> → <see cref="InOutGen.DynInit"/>; <c>executeQuery(...)</c> →
/// <see cref="InOutGen.ExecuteQuery"/>; <c>generate(...)</c> → <see cref="InOutGen.Generate"/>; the selection members are the
/// <see cref="GenForm"/> ones.</item>
/// <item><c>MOrder.Table_ID</c>/<c>MRMA.Table_ID</c> → the generated <c>X_C_Order.Table_ID</c>/<c>X_M_RMA.Table_ID</c>
/// constants, inherited by the ported model classes.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VInOutGen : InOutGen, FormPanel, IVetoableChangeListener
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VInOutGen));

    /// <summary>The generic panel (Java <c>panel</c>).</summary>
    private VGenPanel? m_panel;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The warehouse label (Java <c>lWarehouse</c>).</summary>
    private readonly CLabel m_lWarehouse = new();

    /// <summary>The warehouse lookup (Java <c>fWarehouse</c>).</summary>
    private VLookup? m_fWarehouse;

    /// <summary>The business partner label (Java <c>lBPartner</c>).</summary>
    private readonly CLabel m_lBPartner = new();

    /// <summary>The business partner lookup (Java <c>fBPartner</c>).</summary>
    private VLookup? m_fBPartner;

    /// <summary>The document type label (Java <c>lDocType</c>).</summary>
    private readonly CLabel m_lDocType = new();

    /// <summary>The source document type combo box (Java <c>cmbDocType</c>).</summary>
    private readonly VComboBox m_cmbDocType = new();

    /// <summary>The document action label (Java <c>lDocAction</c>).</summary>
    private readonly CLabel m_lDocAction = new();

    /// <summary>The document action lookup (Java <c>docAction</c>).</summary>
    private VLookup? m_docAction;

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        log.Info("");
        m_WindowNo = WindowNo;
        m_frame = frame;
        Env.SetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", "Y");

        m_panel = new VGenPanel(this, WindowNo, frame);

        try
        {
            base.DynInit();
            DynInit();
            JbInit();
        }
        catch (Exception ex)
        {
            log.Severe("init - " + ex);
        }
    }

    /// <summary>
    /// Disposes the panel and its window (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Adds the parameters to the panel (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_lBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_lDocAction.Text = Msg.Translate(Env.GetCtx(), "DocAction");

        var parameters = m_panel!.GetParameterPanel();
        AddParameter(parameters, m_lWarehouse);
        AddParameter(parameters, m_fWarehouse);
        AddParameter(parameters, m_lBPartner);
        AddParameter(parameters, m_fBPartner);
        AddParameter(parameters, m_lDocType);
        AddParameter(parameters, m_cmbDocType);
        AddParameter(parameters, m_lDocAction);
        AddParameter(parameters, m_docAction);
    }

    /// <summary>
    /// Adds one control to the parameter panel (Java <c>panel.getParameterPanel().add(control, null)</c>).
    /// </summary>
    /// <param name="parameters">the parameter panel.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    private static void AddParameter(CPanel parameters, Control? control)
    {
        if (control is not null)
        {
            parameters.Controls.Add(control);
        }
    }

    /// <summary>
    /// Creates the lookups and fills the document type choices (Java <c>dynInit</c>).
    /// </summary>
    public new void DynInit()
    {
        //	C_OrderLine.M_Warehouse_ID
        var warehouseL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2223, DisplayType.TableDir);
        m_fWarehouse = new VLookup("M_Warehouse_ID", true, false, true, warehouseL);
        m_lWarehouse.Text = Msg.Translate(Env.GetCtx(), "M_Warehouse_ID");
        m_fWarehouse.AddVetoableChangeListener(this);
        SetM_Warehouse_ID(m_fWarehouse.GetValue());

        //  Document Action Prepared/Completed
        var docActionL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 4324 /* M_InOut.DocStatus */,
            DisplayType.List, Env.GetLanguage(Env.GetCtx()), "DocAction", 135 /* _Document Action */,
            false, "AD_Ref_List.Value IN ('CO','PR')");
        m_docAction = new VLookup("DocAction", true, false, true, docActionL);
        m_docAction.AddVetoableChangeListener(this);
        m_docAction.SetValue("PR");	//	@Trifon - Pre-select "Prepare"

        //	C_Order.C_BPartner_ID
        var bpL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2762, DisplayType.Search);
        m_fBPartner = new VLookup("C_BPartner_ID", false, false, true, bpL);
        m_lBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_fBPartner.AddVetoableChangeListener(this);

        //	Document Type Sales Order/Vendor RMA
        m_lDocType.Text = Msg.Translate(Env.GetCtx(), "C_DocType_ID");
        m_cmbDocType.Items.Add(new KeyNamePair(MOrder.Table_ID, Msg.Translate(Env.GetCtx(), "Order")));
        m_cmbDocType.Items.Add(new KeyNamePair(MRMA.Table_ID, Msg.Translate(Env.GetCtx(), "VendorRMA")));
        m_cmbDocType.SelectedIndexChanged += (_, _) => ActionPerformed("DocType");

        m_panel!.GetStatusBar().SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InOutGenerateSel"));

        // AutoQuery with default from ctx:
        if (((FormPanel)this).AutoQuery())
        {
            m_fWarehouse.Set_oldValue();
            m_fWarehouse.SetValue(Env.GetCtx().TryGetValue("#M_Warehouse_ID", out var warehouseValue)
                ? warehouseValue
                : null);
            SetM_Warehouse_ID(m_fWarehouse.GetValue());
            ExecuteQuery();
        }
    }

    /// <summary>
    /// Queries the orders/RMAs into the mini table (Java <c>executeQuery</c>).
    /// </summary>
    public override void ExecuteQuery() => ExecuteQuery(m_cmbDocType.SelectedItem as KeyNamePair ?? KeyNamePair.EMPTY, m_panel!.GetMiniTable());

    /// <summary>
    /// Handles the panel actions (Java <c>actionPerformed</c>): a document type change re-queries, anything else validates.
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == "DocType")
        {
            ExecuteQuery();
            return;
        }

        try
        {
            Validate();
        }
        catch (Exception ex)
        {
            ShowError("Error", ex.Message);
        }
    }

    /// <summary>
    /// Saves the selection and starts the generation (Java <c>validate</c>).
    /// </summary>
    public override void Validate()
    {
        m_panel!.SaveSelection();

        if (GetM_Warehouse_ID() <= 0)
        {
            throw new FillMandatoryException("M_Warehouse_ID");
        }

        var selection = GetSelection();
        if (selection is not null && selection.Count > 0 && IsSelectionActive()) // on selection tab
        {
            m_panel.Generate();
        }
        else
        {
            m_panel.Dispose();
        }
    }

    /// <summary>
    /// Re-queries when a parameter changes (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="e">the change event.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        log.Info(e.PropertyName + "=" + e.NewValue);
        if (e.PropertyName == "M_Warehouse_ID")
        {
            SetM_Warehouse_ID(e.NewValue);
        }

        if (e.PropertyName == "C_BPartner_ID")
        {
            m_C_BPartner_ID = e.NewValue;
            m_fBPartner?.SetValue(m_C_BPartner_ID);	// display value
        }

        ExecuteQuery();
    }

    /// <summary>
    /// Generates the shipments (Java <c>generate</c>).
    /// </summary>
    /// <returns>the status message of the generation.</returns>
    public override string? Generate()
    {
        var docTypeKNPair = m_cmbDocType.SelectedItem as KeyNamePair;
        var docActionSelected = (string?)m_docAction?.GetValue();
        return Generate(m_panel!.GetStatusBar(), docTypeKNPair!, docActionSelected);
    }

    /// <summary>
    /// Shows an error dialog with a detail (substitute for the unported 4-argument <c>ADialog.error</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowError(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(m_WindowNo, m_panel!, text);
    }
}
