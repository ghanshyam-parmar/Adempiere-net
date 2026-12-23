using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Grid;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Plaf;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Material transaction history form: organisation/locator/product/movement-type/date parameters, the grid controller of the
/// material transactions window, the confirm/status bar and the zoom action. Port of
/// <c>org.compiere.apps.form.VTrxMaterial</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="TrxMaterial"/> and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; the port implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/> and maps the listeners to <see cref="ActionPerformed(string)"/> and
/// <see cref="VetoableChange"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; <c>GridBagLayout</c>/<c>Insets</c> → a
/// <see cref="TableLayoutPanel"/> with the same 6x2 coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>VLookup</c>/<c>VLocator</c>/<c>VDate</c> are the ported editors;
/// <c>MLocatorLookup</c>/<c>MLookup</c>/<c>MLookupFactory</c> are the ported model classes.</item>
/// <item><c>m_gridController.initGrid(m_mTab, true, m_WindowNo, null, null)</c> → <see cref="GridController.InitGrid"/>; the
/// controller is a <see cref="CPanel"/> and is added directly to the main panel.</item>
/// <item><c>new AWindow(null)</c>/<c>initWindow(AD_Window_ID, query)</c> → the ported <see cref="AWindow"/> constructor and
/// <see cref="AWindow.InitWindow(int,object?)"/>; <c>AEnv.addToWindowManager</c>/<c>showCenterScreen</c> →
/// <see cref="AEnv.AddToWindowManager"/> and <see cref="AEnv.ShowCenterScreen"/>.</item>
/// <item><c>(Timestamp)dateFField.getValue()</c> → <c>(DateTime?)GetValue()</c>: the ported <see cref="VDate"/> returns the
/// timestamp through <see cref="VDate.GetValue"/> as a boxed <see cref="DateTime"/>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VTrxMaterial : TrxMaterial, FormPanel, IVetoableChangeListener
{
    /// <summary>The dialog parent panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The grid controller (Java <c>m_gridController</c>).</summary>
    private GridController? m_gridController;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>The parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>The organisation label (Java <c>orgLabel</c>).</summary>
    private readonly CLabel m_orgLabel = new();

    /// <summary>The organisation lookup (Java <c>orgField</c>).</summary>
    private VLookup? m_orgField;

    /// <summary>The locator label (Java <c>locatorLabel</c>).</summary>
    private readonly CLabel m_locatorLabel = new();

    /// <summary>The locator field (Java <c>locatorField</c>).</summary>
    private VLocator? m_locatorField;

    /// <summary>The product label (Java <c>productLabel</c>).</summary>
    private readonly CLabel m_productLabel = new();

    /// <summary>The product lookup (Java <c>productField</c>).</summary>
    private VLookup? m_productField;

    /// <summary>The date-from label (Java <c>dateFLabel</c>).</summary>
    private readonly CLabel m_dateFLabel = new();

    /// <summary>The date-from field (Java <c>dateFField</c>).</summary>
    private VDate? m_dateFField;

    /// <summary>The date-to label (Java <c>dateTLabel</c>).</summary>
    private readonly CLabel m_dateTLabel = new();

    /// <summary>The date-to field (Java <c>dateTField</c>).</summary>
    private VDate? m_dateTField;

    /// <summary>The movement type label (Java <c>mtypeLabel</c>).</summary>
    private readonly CLabel m_mtypeLabel = new();

    /// <summary>The movement type lookup (Java <c>mtypeField</c>).</summary>
    private VLookup? m_mtypeField;

    /// <summary>The button bar (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true, true, false, false, false, true, true);

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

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
        try
        {
            DynParameter();
            JbInit();
            DynInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                content.Controls.Add(m_mainPanel);
                content.Controls.Add(m_statusBar);
            }
        }
        catch (Exception ex)
        {
            log.Severe("VTrxMaterial.init: " + ex);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_panel);
        m_mainPanel.Dock = DockStyle.Fill;
        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        //	Java (VTrxMaterial.java): the parameter panel is a BorderLayout whose CENTER holds a GridBagLayout of label/field pairs.
        var parameterLayout = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterLayout);
        m_parameterPanel.SetLayout(new Compiere.Swing.Layout.BorderLayout());
        ((Compiere.Swing.Layout.BorderLayout)m_parameterPanel.GetLayout()!)
            .Add(m_parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);
        //
        m_orgLabel.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_locatorLabel.Text = Msg.Translate(Env.GetCtx(), "M_Locator_ID");
        m_productLabel.Text = Msg.Translate(Env.GetCtx(), "Product");
        m_dateFLabel.Text = Msg.Translate(Env.GetCtx(), "DateFrom");
        m_dateTLabel.Text = Msg.Translate(Env.GetCtx(), "DateTo");
        m_mtypeLabel.Text = Msg.Translate(Env.GetCtx(), "MovementType");
        //
        m_mainPanel.Controls.Add(m_parameterPanel);
        AddField(parameterLayout, parameterHost, m_orgLabel, 0, 0);
        AddField(parameterLayout, parameterHost, m_orgField, 1, 0);
        AddField(parameterLayout, parameterHost, m_mtypeLabel, 2, 0);
        AddField(parameterLayout, parameterHost, m_mtypeField, 3, 0);
        AddField(parameterLayout, parameterHost, m_dateFLabel, 4, 0);
        AddField(parameterLayout, parameterHost, m_dateFField, 5, 0);

        AddField(parameterLayout, parameterHost, m_locatorLabel, 0, 1);
        AddField(parameterLayout, parameterHost, m_locatorField, 1, 1);
        AddField(parameterLayout, parameterHost, m_productLabel, 2, 1);
        AddField(parameterLayout, parameterHost, m_productField, 3, 1);
        AddField(parameterLayout, parameterHost, m_dateTLabel, 4, 1);
        AddField(parameterLayout, parameterHost, m_dateTField, 5, 1);
        //
        m_southPanel.Dock = DockStyle.Bottom;
        m_southPanel.AutoSize = true;
        m_southPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_southPanel.Controls.Add(m_statusBar);
        m_southPanel.Controls.Add(m_confirmPanel);
        m_statusBar.Dock = DockStyle.Bottom;
        m_confirmPanel.Dock = DockStyle.Top;
        m_mainPanel.Controls.Add(m_southPanel);
    }

    /// <summary>
    /// Adds a control to the parameter grid (port of the Java <c>parameterPanel.add(control, GridBagConstraints)</c> calls).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    private static void AddField(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control? control, int column, int row)
    {
        if (control is null)
        {
            return;
        }

        //	Java: labels EAST/NONE, fields WEST/HORIZONTAL; Insets(5,5,0,5) on the first row, Insets(0,5,0,5) below.
        var isLabel = control is CLabel;
        layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, isLabel ? 0.0 : 1.0, 0.0,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.EAST : Compiere.Swing.Layout.GridBagConstraints.WEST,
            isLabel ? Compiere.Swing.Layout.GridBagConstraints.NONE : Compiere.Swing.Layout.GridBagConstraints.HORIZONTAL,
            new Padding(5, row == 0 ? 5 : 0, 5, 0), 0, 0));
    }

    /// <summary>
    /// Creates the parameter editors (Java <c>dynParameter</c>).
    /// </summary>
    private void DynParameter()
    {
        var ctx = Env.GetCtx();
        //  Organization
        var orgLookup = MLookupFactory.Get(ctx, m_WindowNo, 0, 3660, DisplayType.TableDir);
        m_orgField = new VLookup("AD_Org_ID", false, false, true, orgLookup);
        //  Locator
        var locatorLookup = new MLocatorLookup(ctx, m_WindowNo);
        m_locatorField = new VLocator("M_Locator_ID", false, false, true, locatorLookup, m_WindowNo);
        //  Product
        var productLookup = MLookupFactory.Get(ctx, m_WindowNo, 0, 3668, DisplayType.Search);
        m_productField = new VLookup("M_Product_ID", false, false, true, productLookup);
        m_productField.AddVetoableChangeListener(this);
        //  Movement Type
        var mtypeLookup = MLookupFactory.Get(ctx, m_WindowNo, 0, 3666, DisplayType.List);
        m_mtypeField = new VLookup("MovementType", false, false, true, mtypeLookup);
        //  Dates
        m_dateFField = new VDate("DateFrom", false, false, true, DisplayType.Date,
            Msg.GetMsg(Env.GetCtx(), "DateFrom"));
        m_dateTField = new VDate("DateTo", false, false, true, DisplayType.Date,
            Msg.GetMsg(Env.GetCtx(), "DateTo"));
        //
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_statusBar.SetStatusLine("");
    }

    /// <summary>
    /// Creates the grid controller and initialises the grid (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        base.DynInit(m_statusBar);
        m_gridController = new GridController();
        m_gridController.InitGrid(m_mTab!, true, m_WindowNo, null, null);
        m_gridController.Dock = DockStyle.Fill;
        m_mainPanel.Controls.Add(m_gridController);
    }

    /// <summary>
    /// Disposes the grid, the window and the frame (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_gridController is not null)
        {
            m_gridController.Dispose();
        }

        m_gridController = null;
        m_mTab = null;
        if (m_mWindow is not null)
        {
            m_mWindow.Dispose();
        }

        m_mWindow = null;

        m_orgField = null;
        m_locatorField = null;
        m_productField = null;
        m_mtypeField = null;
        m_dateFField = null;
        m_dateTField = null;
        //
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Handles the panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_REFRESH || actionCommand == ConfirmPanel.A_OK)
        {
            Refresh();
        }
        else if (actionCommand == ConfirmPanel.A_ZOOM)
        {
            Zoom();
        }
    }

    /// <summary>
    /// Handles a parameter change (Java <c>vetoableChange</c>): the product value is passed to its editor.
    /// </summary>
    /// <param name="e">the change event.</param>
    public void VetoableChange(PropertyChangeEvent e)
    {
        if (e.PropertyName == "M_Product_ID")
        {
            m_productField?.SetValue(e.NewValue);
        }
    }

    /// <summary>
    /// Refreshes the grid from the parameter values (Java <c>refresh</c>).
    /// </summary>
    private void Refresh()
    {
        var organization = m_orgField?.GetValue();
        var locator = m_locatorField?.GetValue();
        var product = m_productField?.GetValue();
        var movementType = m_mtypeField?.GetValue();
        var movementDateFrom = (DateTime?)m_dateFField?.GetValue();
        var movementDateTo = (DateTime?)m_dateTField?.GetValue();

        m_panel.Cursor = Cursors.WaitCursor;
        Refresh(organization, locator, product, movementType, movementDateFrom, movementDateTo, m_statusBar);
        m_panel.Cursor = Cursors.Default;
    }

    /// <summary>
    /// Zooms to the source document of the current material transaction line (Java <c>zoom</c>).
    /// </summary>
    public new void Zoom()
    {
        base.Zoom();

        //  Zoom
        m_panel.Cursor = Cursors.WaitCursor;
        var frame = new AWindow();
        if (!frame.InitWindow(AD_Window_ID, query))
        {
            m_panel.Cursor = Cursors.Default;
            return;
        }

        AEnv.AddToWindowManager(frame);
        AEnv.ShowCenterScreen(frame);
        m_panel.Cursor = Cursors.Default;
    }

    /// <summary>
    /// The confirm panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }
}
