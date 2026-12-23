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
/// Generate-invoice (manual) view: organisation, business partner, source document type and document action parameters on
/// top of the generic <see cref="VGenPanel"/>, driving <see cref="InvoiceGen"/>. Port of
/// <c>org.compiere.apps.form.VInvoiceGen</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="InvoiceGen"/> and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; the port implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/>, and the source-comparison listener becomes
/// <see cref="ActionPerformed(string)"/> driven by the combo box's <see cref="ComboBox.SelectedIndexChanged"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>VComboBox.addItem(...)</c> → <see cref="ComboBox.Items"/>; <c>getSelectedItem</c> → <see cref="ComboBox.SelectedItem"/>
/// (<see cref="KeyNamePair"/> values are kept, as in Java).</item>
/// <item><c>VLookup.addVetoableChangeListener(this)</c> → <see cref="VLookup.AddVetoableChangeListener"/> and
/// <c>vetoableChange</c> → <see cref="VetoableChange"/> with the ported <see cref="PropertyChangeEvent"/>.</item>
/// <item><c>fOrg.set_oldValue()</c> → <see cref="VLookup.Set_oldValue"/>; <c>fOrg.getValue()</c> →
/// <see cref="VLookup.GetValue"/>.</item>
/// <item><c>Env.getCtx().get("#AD_Org_ID ")</c> → a literal dictionary lookup with the same key (the Java code passes a key
/// with a trailing space, which the Java context map does not contain; the port keeps the literal lookup so the behaviour is
/// unchanged).</item>
/// <item><c>autoQuery()</c> is the <see cref="FormPanel"/> default interface method, so it is called through the interface:
/// <c>((FormPanel)this).AutoQuery()</c>.</item>
/// <item><c>super.dynInit()</c> → <see cref="InvoiceGen.DynInit"/> (the base override), <c>executeQuery(...)</c> →
/// <see cref="InvoiceGen.ExecuteQuery"/>, <c>generate(...)</c> → <see cref="InvoiceGen.Generate"/>,
/// <c>getSelection()</c>/<c>isSelectionActive()</c>/<c>saveSelection(...)</c> → the <see cref="GenForm"/> members.</item>
/// <item><c>MOrder.Table_ID</c>/<c>MRMA.Table_ID</c> → the generated <c>X_C_Order.Table_ID</c>/<c>X_M_RMA.Table_ID</c>
/// constants, inherited by the ported model classes.</item>
/// <item><c>panel.getParameterPanel().add(control, null)</c> → the ported <see cref="CPanel"/> control collection (the panel
/// flows its children left to right).</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VInvoiceGen : InvoiceGen, FormPanel, IVetoableChangeListener
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VInvoiceGen));

    /// <summary>The generic panel (Java <c>panel</c>).</summary>
    private VGenPanel? m_panel;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The organisation label (Java <c>lOrg</c>).</summary>
    private readonly CLabel m_lOrg = new();

    /// <summary>The organisation lookup (Java <c>fOrg</c>).</summary>
    private VLookup? m_fOrg;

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
        m_lOrg.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_lBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_lDocAction.Text = Msg.Translate(Env.GetCtx(), "DocAction");
        m_lDocType.Text = Msg.Translate(Env.GetCtx(), "C_DocType_ID");

        var parameters = m_panel!.GetParameterPanel();
        AddParameter(parameters, m_lOrg);
        AddParameter(parameters, m_fOrg);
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
        var orgL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2163, DisplayType.TableDir);
        m_fOrg = new VLookup("AD_Org_ID", false, false, true, orgL);
        m_fOrg.AddVetoableChangeListener(this);

        var docActionL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 3494 /* C_Invoice.DocStatus */,
            DisplayType.List, Env.GetLanguage(Env.GetCtx()), "DocAction", 135 /* _Document Action */,
            false, "AD_Ref_List.Value IN ('CO','PR')");
        m_docAction = new VLookup("DocAction", true, false, true, docActionL);
        m_docAction.AddVetoableChangeListener(this);
        m_docAction.SetValue("PR");	//	@Trifon - Pre-select "Prepare"

        var bpL = MLookupFactory.Get(Env.GetCtx(), m_WindowNo, 0, 2762, DisplayType.Search);
        m_fBPartner = new VLookup("C_BPartner_ID", false, false, true, bpL);
        m_fBPartner.AddVetoableChangeListener(this);

        //	Document Type Sales Order/Vendor RMA
        m_cmbDocType.Items.Add(new KeyNamePair(MOrder.Table_ID, Msg.Translate(Env.GetCtx(), "Order")));
        m_cmbDocType.Items.Add(new KeyNamePair(MRMA.Table_ID, Msg.Translate(Env.GetCtx(), "CustomerRMA")));
        m_cmbDocType.SelectedIndexChanged += (_, _) => ActionPerformed("DocType");

        m_panel!.GetStatusBar().SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InvGenerateSel"));

        // AutoQuery with default from ctx:
        if (((FormPanel)this).AutoQuery())
        {
            m_fOrg.Set_oldValue();
            //	Java: fOrg.setValue(Env.getCtx().get("#AD_Org_ID ")) — key with the trailing space, kept literally.
            Env.GetCtx().TryGetValue("#AD_Org_ID ", out var orgValue);
            m_fOrg.SetValue(orgValue);
            m_AD_Org_ID = m_fOrg.GetValue();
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

        Validate();
    }

    /// <summary>
    /// Saves the selection and starts the generation (Java <c>validate</c>).
    /// </summary>
    public override void Validate()
    {
        m_panel!.SaveSelection();

        var selection = GetSelection();
        if (selection is not null && selection.Count > 0 && IsSelectionActive())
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
        if (e.PropertyName == "AD_Org_ID")
        {
            m_AD_Org_ID = e.NewValue;
        }

        if (e.PropertyName == "C_BPartner_ID")
        {
            m_C_BPartner_ID = e.NewValue;
            m_fBPartner?.SetValue(m_C_BPartner_ID);	// display value
        }

        ExecuteQuery();
    }

    /// <summary>
    /// Generates the invoices (Java <c>generate</c>).
    /// </summary>
    /// <returns>the status message of the generation.</returns>
    public override string? Generate()
    {
        var docTypeKNPair = m_cmbDocType.SelectedItem as KeyNamePair;
        var docActionSelected = (string?)m_docAction?.GetValue();
        return Generate(m_panel!.GetStatusBar(), docTypeKNPair!, docActionSelected ?? string.Empty);
    }
}
