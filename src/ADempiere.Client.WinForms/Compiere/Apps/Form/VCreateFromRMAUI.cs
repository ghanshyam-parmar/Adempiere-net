using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.MiniGrid;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// "Create From" RMA form: business-partner parameter on the shared <see cref="VCreateFromPanel"/> and the RMA rows loaded
/// from <see cref="CreateFromRMA"/>. Port of <c>org.compiere.apps.form.VCreateFromRMAUI</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="CreateFromRMA"/> and implements <c>FormPanel</c>, <c>ICreateFrom</c> and
/// <c>VetoableChangeListener</c>; the port implements <see cref="FormPanel"/>, <see cref="ICreateFrom"/> and
/// <see cref="IVetoableChangeListener"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c>/<c>GridBagLayout</c>/<c>Insets</c> → <see cref="DockStyle"/> plus a
/// <see cref="TableLayoutPanel"/> with the same 2x1 coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>VLookup</c> is the ported editor.</item>
/// <item><c>DefaultTableModel(data, headers)</c> + <c>setModel</c> → <see cref="LoadModel"/> (columns added once, rows written
/// with <see cref="MiniTable.SetRowCount"/>/<see cref="MiniTable.SetValueAt"/>).</item>
/// <item><c>addMiniTableSelectionListener</c>/<c>removeMiniTableSelectionListener</c> → the ported
/// <see cref="MiniTable.AddMiniTableSelectionListener"/>/<see cref="MiniTable.RemoveMiniTableSelectionListener"/> with the
/// panel's <see cref="VCreateFromPanel.RowSelected"/> callback.</item>
/// <item><c>addVetoableChangeListener(this)</c>/<c>vetoableChange</c> → <see cref="VLookup.AddVetoableChangeListener"/> and
/// <see cref="VetoableChange"/> with the ported <see cref="PropertyChangeEvent"/>.</item>
/// <item><c>info()</c> returns <see langword="false"/> in Java; the port keeps that contract (the panel then shows its own
/// selection status).</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VCreateFromRMAUI : CreateFromRMA, FormPanel, ICreateFrom, IVetoableChangeListener
{
    /// <summary>The hosting frame (Java <c>v_Container</c>).</summary>
    private FormFrame? m_container;

    /// <summary>The create-from panel (Java <c>v_CreateFromPanel</c>).</summary>
    private readonly VCreateFromPanel m_createFromPanel;

    /// <summary>Window number (Java <c>p_WindowNo</c>).</summary>
    private int m_windowNo;

    /// <summary>Business partner label (Java <c>bPartnerLabel</c>).</summary>
    private readonly CLabel m_bPartnerLabel = new();

    /// <summary>Business partner lookup (Java <c>bPartnerField</c>).</summary>
    private VLookup? m_bPartnerField;

    /// <summary>
    /// Creates the create-from panel (Java <c>VCreateFromRMAUI()</c>).
    /// </summary>
    public VCreateFromRMAUI()
    {
        m_createFromPanel = new VCreateFromPanel(this);
    }

    /// <summary>
    /// Initialises the business partner lookup and loads the RMA rows (Java <c>dynInit</c>).
    /// </summary>
    /// <returns><see langword="true"/> when initialised.</returns>
    public bool DynInit()
    {
        InitBPartner(true);
        m_bPartnerField?.AddVetoableChangeListener(this);
        //	Load RMA Data
        LoadRMA();

        return true;
    }

    /// <summary>
    /// Builds the parameter block (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_bPartnerLabel.Text = Msg.GetElement(Env.GetCtx(), "C_BPartner_ID");
        //	Add to Main Form
        m_container?.GetContentPane()?.Controls.Add(m_createFromPanel);
        //
        //	Java (VCreateFromRMAUI.java:107-117): parameterPanel is a BorderLayout whose CENTER holds parameterStdPanel, a GridBagLayout
        //	with the business-partner label (EAST) and field (WEST/HORIZONTAL). The port uses the ported managers.
        var parameterPanel = m_createFromPanel.GetParameterPanel();
        var parameterStdPanel = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterStdPanel);
        parameterPanel.SetLayout(new Compiere.Swing.Layout.BorderLayout());
        ((Compiere.Swing.Layout.BorderLayout)parameterPanel.GetLayout()!)
            .Add(parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);

        parameterStdPanel.Add(parameterHost, m_bPartnerLabel, new Compiere.Swing.Layout.GridBagConstraints(0, 0, 1, 1, 0.0, 0.0,
            Compiere.Swing.Layout.GridBagConstraints.EAST, Compiere.Swing.Layout.GridBagConstraints.NONE,
            new Padding(5), 0, 0));
        if (m_bPartnerField is not null)
        {
            parameterStdPanel.Add(parameterHost, m_bPartnerField, new Compiere.Swing.Layout.GridBagConstraints(1, 0, 1, 1, 1.0, 0.0,
                Compiere.Swing.Layout.GridBagConstraints.WEST, Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
                new Padding(0, 5, 5, 5), 0, 0));
        }
    }

    /// <summary>
    /// Handles a parameter change (Java <c>vetoableChange</c>): a new business partner reloads the RMA rows.
    /// </summary>
    /// <param name="e">the change event.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        log.Config(e.PropertyName + "=" + e.NewValue);

        //  BPartner - load Order/Invoice/Shipment
        if (e.PropertyName == "C_BPartner_ID")
        {
            LoadRMA();
        }

        m_createFromPanel.TableChanged(null);
    }

    /// <summary>
    /// Creates the business partner lookup (Java <c>initBPartner</c>).
    /// </summary>
    /// <param name="forInvoice">whether invoices are created (unused, as in Java).</param>
    protected void InitBPartner(bool forInvoice)
    {
        //  load BPartner
        const int AD_Column_ID = 3499;        //  C_Invoice.C_BPartner_ID
        var lookup = MLookupFactory.Get(Env.GetCtx(), m_windowNo, 0, AD_Column_ID, DisplayType.Search);
        m_bPartnerField = new VLookup("C_BPartner_ID", true, false, true, lookup);
        //
        var cBPartnerId = GetC_BPartner_ID();
        m_bPartnerField.SetValue(cBPartnerId);
    }

    /// <summary>
    /// Loads the RMA rows (Java <c>loadRMA</c>).
    /// </summary>
    protected void LoadRMA() => LoadTableOIS(GetRMAData());

    /// <summary>
    /// Fills the mini table with the RMA rows (Java <c>loadTableOIS</c>).
    /// </summary>
    /// <param name="data">the rows.</param>
    protected void LoadTableOIS(List<List<object?>> data)
    {
        var miniTable = m_createFromPanel.GetMiniTable();
        //  Remove previous listeners
        miniTable.RemoveMiniTableSelectionListener(OnRowSelected);
        //  Set Model
        LoadModel(miniTable, data, GetOISColumnNames());
        //
        ConfigureMiniTable(miniTable);
        miniTable.AddMiniTableSelectionListener(OnRowSelected);
    }

    /// <summary>
    /// Loads the rows and the column headers into the mini table (substitute for the Java <c>DefaultTableModel</c>).
    /// </summary>
    /// <param name="miniTable">the table.</param>
    /// <param name="data">the rows.</param>
    /// <param name="columnNames">the headers.</param>
    private static void LoadModel(MiniTable miniTable, List<List<object?>> data, List<string> columnNames)
    {
        if (miniTable.GetColumnCount() == 0)
        {
            foreach (var columnName in columnNames)
            {
                miniTable.AddColumn(columnName);
            }
        }

        miniTable.SetRowCount(0);
        miniTable.SetRowCount(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var column = 0; column < line.Count; column++)
            {
                miniTable.SetValueAt(line[column], row, column);
            }
        }
    }

    /// <summary>
    /// The row-selection callback forwarded to the create-from panel (the ported listener delegate).
    /// </summary>
    /// <param name="e">the row-selection event.</param>
    private void OnRowSelected(MiniTable.RowSelectionEvent e) => m_createFromPanel.RowSelected(e);

    /// <summary>
    /// Returns <see langword="false"/> as in Java (the panel shows its own status).
    /// </summary>
    /// <returns><see langword="false"/>.</returns>
    public bool Info() => false;

    /// <summary>
    /// Initialises the form (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        m_windowNo = WindowNo;
        m_container = frame;
        var info = frame.GetProcessInfo();
        try
        {
            //	Valid for launched from a window
            if (info is not null)
            {
                //	Valid Table and Record
                ValidTable(info.GetTable_ID(), info.GetRecord_ID());
            }

            //	Init
            if (!DynInit())
            {
                return;
            }

            JbInit();
        }
        catch (Exception e)
        {
            log.Severe("VCreateFromRMAUI.init: " + e);
        }
    }

    /// <summary>
    /// Disposes the form (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_container is not null)
        {
            m_container.Dispose();
        }

        m_container = null;
    }

    /// <summary>
    /// The window number of the form (Java <c>getWindowNo</c>).
    /// </summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_windowNo;
}
