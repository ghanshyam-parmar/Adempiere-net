using Compiere.Apps;
using Compiere.Apps.Forms;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Adempiere.Apps.Form;

/// <summary>
/// "Generate Invoices from Shipments (manual)" — the view class of the form: organization/business-partner/document-type
/// selectors above the generator panel, and the query/validation driven by the generator model. Port of
/// <c>org.adempiere.apps.form.VInvoiceGenFromShipment</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>InvoiceGenFromShipment</c> (the model) and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; it builds a <see cref="VGenPanel"/> that hosts the parameter row and the mini table. The port
/// keeps that shape: it derives from the ported <see cref="InvoiceGenFromShipment"/>, implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/>, keeps every field, <c>init</c>, <c>dispose</c>, <c>jbInit</c>, <c>dynInit</c>,
/// <c>executeQuery</c>, <c>actionPerformed</c>, <c>validate</c>, <c>vetoableChange</c> and <c>generate</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>FormPanel.init(int, FormFrame)</c>/<c>dispose()</c> → <see cref="Init"/>/<see cref="Dispose"/>; the ported
/// <see cref="FormFrame"/> is the host and owns the window, which <see cref="Dispose"/> releases as Java did.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> taking the source control, since
/// Java compared <c>e.getSource()</c> with the document-type combo box. A <c>JComboBox</c> fires an action on selection
/// change, so the port subscribes <see cref="ListControl.SelectedIndexChanged"/>.</item>
/// <item><c>VetoableChangeListener.vetoableChange(PropertyChangeEvent)</c> → <see cref="VetoableChange"/> of the ported
/// <see cref="IVetoableChangeListener"/>; <c>e.getPropertyName()</c>/<c>getNewValue()</c> →
/// <see cref="PropertyChangeEvent.PropertyName"/>/<see cref="PropertyChangeEvent.NewValue"/>.</item>
/// <item><c>VLookup</c>/<c>VComboBox</c> → the ported <see cref="VLookup"/> (from <c>Compiere.Apps.Search</c>) and
/// <see cref="VComboBox"/>; <c>addVetoableChangeListener(this)</c> → <see cref="VLookup.AddVetoableChangeListener"/>.</item>
/// <item><c>MLookupFactory.get(ctx, WindowNo, Column_ID, AD_Reference_ID, …)</c> → the ported
/// <see cref="MLookupFactory.Get"/> overloads; the 5-argument Java form is the port's
/// <c>Get(ctx, windowNo, tabNo, columnId, adReferenceId)</c> and the 9-argument form keeps the same parameter order.
/// <c>DisplayType.TableDir/List/Search</c> are the ported constants.</item>
/// <item><c>Env.getLanguage(Env.getCtx())</c> → <see cref="Env.GetLanguage"/>; <c>Env.getCtx().get("#AD_Org_ID")</c> →
/// <see cref="Env.GetCtx"/> with <see cref="IDictionary{TKey,TValue}.TryGetValue"/> (a Java <c>Properties.get</c> returns
/// <see langword="null"/> for a missing key, which the lookup reproduces).</item>
/// <item><c>autoQuery()</c> is the <c>FormPanel</c> default method in Java; in C# a default interface member is only reachable
/// through the interface, so it is called as <c>((FormPanel)this).AutoQuery()</c>.</item>
/// <item><c>panel.getParameterPanel().add(comp, null)</c> — the ported <see cref="VGenPanel"/> keeps the parameter row of its
/// north panel in a <see cref="FlowLayoutPanel"/> child (Java used an <c>ALayout</c> on the panel itself), so
/// <see cref="AddParameter"/> adds the controls to that flow panel; adding them to the Java panel object directly would stack
/// them at the origin in WinForms. The Java <c>add(..., null)</c> appended to the row, which the flow layout reproduces.</item>
/// <item><c>setLabelFor</c> → <see cref="CLabel.SetLabelFor"/> (WinForms has no focus accelerator; the port keeps the target
/// reference only, as <see cref="CLabel"/> documents).</item>
/// <item><c>ArrayList&lt;Integer&gt;</c> → <see cref="List{T}"/> of <see cref="int"/> from
/// <see cref="GenForm.GetSelection"/>; <c>selection.forEach(this::logconfig)</c> → a loop over
/// <see cref="LogConfig"/>.</item>
/// <item><c>KeyNamePair</c> is the ported pair, and the combo boxes are read through
/// <see cref="ListControl.SelectedItem"/> because the Java <c>getSelectedItem</c> returns the pair itself (the ported
/// <see cref="VComboBox.GetValue"/> resolves a key instead).</item>
/// </list>
/// </remarks>
public class VInvoiceGenFromShipment : InvoiceGenFromShipment, FormPanel, IVetoableChangeListener
{
    /// <summary>The generator panel (Java <c>panel</c>).</summary>
    private VGenPanel? m_panel;

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame, or <see langword="null"/> (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VInvoiceGenFromShipment));

    /// <summary>Organization label (Java <c>lOrg</c>).</summary>
    private readonly CLabel m_lOrg = new();

    /// <summary>Organization lookup (Java <c>fOrg</c>).</summary>
    private VLookup? m_fOrg;

    /// <summary>Business partner label (Java <c>lBPartner</c>).</summary>
    private readonly CLabel m_lBPartner = new();

    /// <summary>Business partner lookup (Java <c>fBPartner</c>).</summary>
    private VLookup? m_fBPartner;

    /// <summary>Document type label (Java <c>lDocType</c>).</summary>
    private readonly CLabel m_lDocType = new();

    /// <summary>Document type combo box (Java <c>cmbDocType</c>).</summary>
    private readonly VComboBox m_cmbDocType = new();

    /// <summary>Document action label (Java <c>lDocAction</c>).</summary>
    private readonly CLabel m_lDocAction = new();

    /// <summary>Document action lookup (Java <c>docAction</c>).</summary>
    private VLookup? m_docAction;

    /// <summary>
    /// Initializes the panel (Java <c>FormPanel.init(int, FormFrame)</c>): creates the generator panel, loads the lookups and
    /// builds the UI.
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        log.Info("");
        m_WindowNo = WindowNo;
        m_frame = frame;
        Env.SetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx", "Y");

        m_panel = new VGenPanel(this, WindowNo, frame);

        try
        {
            base.DynInit();	//	Java: super.dynInit()
            DynInit();
            JbInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "init", ex);
        }
    }

    /// <summary>
    /// Disposes the form (Java <c>FormPanel.dispose()</c>): the hosting frame is disposed and forgotten.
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
    /// Static init: adds the parameter fields to the generator panel (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_lOrg.SetLabelFor(m_fOrg);
        m_lOrg.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_lBPartner.SetLabelFor(m_fBPartner);
        m_lBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_lDocAction.SetLabelFor(m_docAction);
        m_lDocAction.Text = Msg.Translate(Env.GetCtx(), "DocAction");
        m_lDocType.SetLabelFor(m_cmbDocType);
        //
        if (m_fOrg is not null)
        {
            AddParameter(m_lOrg);
            AddParameter(m_fOrg);
        }

        if (m_fBPartner is not null)
        {
            AddParameter(m_lBPartner);
            AddParameter(m_fBPartner);
        }

        AddParameter(m_lDocType);
        AddParameter(m_cmbDocType);
        if (m_docAction is not null)
        {
            AddParameter(m_lDocAction);
            AddParameter(m_docAction);
        }
    }

    /// <summary>
    /// Adds a field to the parameter row of the generator panel — Java's
    /// <c>panel.getParameterPanel().add(comp, null)</c> (see the class remarks).
    /// </summary>
    /// <param name="control">the control.</param>
    private void AddParameter(Control control)
    {
        var parameterPanel = m_panel?.GetParameterPanel();
        if (parameterPanel is null)
        {
            return;
        }

        //	The ported VGenPanel keeps the parameter row in a FlowLayoutPanel child of the panel Java filled with an ALayout.
        var flow = parameterPanel.Controls.OfType<FlowLayoutPanel>().FirstOrDefault();
        Control rowHost = flow is not null ? flow : parameterPanel;
        rowHost.Controls.Add(control);
    }

    /// <summary>
    /// Fill picks: organization, document action and business partner lookups, the document-type item and the auto-query
    /// (Java <c>dynInit</c>).
    /// </summary>
    public override void DynInit()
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

        //	Document Type: Shipment
        m_lDocType.Text = Msg.Translate(Env.GetCtx(), "C_DocType_ID");
        m_cmbDocType.AddElement(new KeyNamePair(MInOut.Table_ID, Msg.Translate(Env.GetCtx(), "M_InOut_ID")));
        m_cmbDocType.SelectedIndexChanged += (_, _) => ActionPerformed(m_cmbDocType);

        m_panel?.GetStatusBar().SetStatusLine(Msg.GetMsg(Env.GetCtx(), "InvGenerateSel"));

        //	AutoQuery with default from ctx:
        if (((FormPanel)this).AutoQuery())
        {
            m_fOrg.Set_oldValue();
            m_fOrg.SetValue(GetContextValue("#AD_Org_ID"));
            m_AD_Org_ID = m_fOrg.GetValue();
            ExecuteQuery();
        }
    }

    /// <summary>
    /// Executes the query with the selected document type (Java <c>executeQuery()</c>).
    /// </summary>
    public override void ExecuteQuery()
    {
        if (m_cmbDocType.SelectedItem is KeyNamePair pair && m_panel is not null)
        {
            ExecuteQuery(pair, m_panel.GetMiniTable());
        }
    }

    /// <summary>
    /// Action listener of the document-type combo box (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        log.Fine("event " + source);
        if (ReferenceEquals(m_cmbDocType, source))
        {
            ExecuteQuery();
            return;
        }

        Validate();
    }

    /// <summary>
    /// Logs one selected shipment (Java <c>logconfig</c>).
    /// </summary>
    /// <param name="M_InOut_ID">the shipment id.</param>
    private static void LogConfig(int M_InOut_ID)
    {
        log.Config("selection shipment:" + new MInOut(Env.GetCtx(), M_InOut_ID, null));
    }

    /// <summary>
    /// Saves the selection and generates, or closes the panel when nothing is selected (Java <c>validate</c>).
    /// </summary>
    public override void Validate()
    {
        if (m_panel is null)
        {
            return;
        }

        m_panel.SaveSelection();

        var selection = GetSelection();
        if (selection is not null && selection.Count > 0 && IsSelectionActive())
        {
            log.Config("selection.size =" + selection.Count);
            foreach (var id in selection)
            {
                LogConfig(id);
            }

            m_panel.Generate();
        }
        else
        {
            m_panel.Dispose();
        }
    }

    /// <summary>
    /// Vetoable change listener — requery (Java <c>vetoableChange</c>).
    /// </summary>
    /// <param name="evt">the event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        ArgumentNullException.ThrowIfNull(evt);

        log.Info(evt.PropertyName + "=" + evt.NewValue);
        if (string.Equals(evt.PropertyName, "AD_Org_ID", StringComparison.Ordinal))
        {
            m_AD_Org_ID = evt.NewValue;
        }

        if (string.Equals(evt.PropertyName, "C_BPartner_ID", StringComparison.Ordinal))
        {
            m_C_BPartner_ID = evt.NewValue;
            m_fBPartner?.SetValue(m_C_BPartner_ID);	//	display value
        }

        ExecuteQuery();
    }

    /// <summary>
    /// Generates invoices from the selected shipments (Java <c>generate</c>).
    /// </summary>
    /// <returns>the status message.</returns>
    public override string? Generate()
    {
        if (m_panel is null)
        {
            return null;
        }

        var docTypeKNPair = m_cmbDocType.SelectedItem as KeyNamePair;
        var docActionSelected = m_docAction?.GetValue() as string ?? string.Empty;
        return Generate(m_panel.GetStatusBar(), docTypeKNPair!, docActionSelected);
    }

    /// <summary>
    /// Reads a value of the session context (Java <c>Env.getCtx().get(name)</c>).
    /// </summary>
    /// <param name="name">the context key.</param>
    /// <returns>the value, or <see langword="null"/> when the key is absent.</returns>
    private static object? GetContextValue(string name)
        => Env.GetCtx().TryGetValue(name, out var value) ? value : null;
}
