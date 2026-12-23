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
/// Stocktake data-entry form: inventory/locator/product/aisle/line-range parameters, the "second count" switch, the grid
/// controller of the stocktake tab and the confirm/status bar. Port of <c>org.compiere.apps.form.VStocktake</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Stocktake"/> and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; the port implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/> and maps the listeners to <see cref="ActionPerformed(string)"/> and
/// <see cref="VetoableChange"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; <c>GridBagLayout</c>/<c>Insets</c> → a
/// <see cref="TableLayoutPanel"/> with the same 7x2 coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>CCheckBox</c> → <see cref="CCheckBox"/>; <c>VLookup</c>/<c>VLocator</c>/
/// <c>VNumber</c> are the ported editors.</item>
/// <item><c>MLocatorLookup(ctx, windowNo)</c> and <c>new VLocator(..., mLocator, windowNo)</c> → the ported constructors with
/// the same arguments.</item>
/// <item><c>m_gridController.initGrid(m_mTab, true, m_WindowNo, null, null)</c> → <see cref="GridController.InitGrid"/>; the
/// controller is a <see cref="CPanel"/> in the port too, so it is added directly to the main panel.</item>
/// <item><c>m_gridController.getTable().autoSize(true)</c> → the ported <c>VTable</c> has no <c>autoSize</c>; the column auto
/// sizing is applied through <see cref="DataGridView.AutoSizeColumnsMode"/> (the grid's own default mode is kept when the
/// table is missing).</item>
/// <item><c>AEnv.sleep(1)</c> (not ported) → <see cref="Thread.Sleep(int)"/> for the same one second, which is what the Java
/// helper did.</item>
/// <item><c>ConfirmPanel.getCustomizeButton().setText(...)</c> → <see cref="ConfirmPanel.GetCustomizeButton"/>.</item>
/// <item>Java's <c>Boolean isSecondCount</c> (boxed) → a plain <see cref="bool"/>: the Java value always came from
/// <c>CCheckBox.isSelected()</c>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VStocktake : Stocktake, FormPanel, IVetoableChangeListener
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

    /// <summary>The inventory label (Java <c>inventoryLabel</c>).</summary>
    private readonly CLabel m_inventoryLabel = new();

    /// <summary>The inventory lookup (Java <c>inventoryField</c>).</summary>
    private VLookup? m_inventoryField;

    /// <summary>The locator label (Java <c>locatorLabel</c>).</summary>
    private readonly CLabel m_locatorLabel = new();

    /// <summary>The locator field (Java <c>locatorField</c>).</summary>
    private VLocator? m_locatorField;

    /// <summary>The product label (Java <c>productLabel</c>).</summary>
    private readonly CLabel m_productLabel = new();

    /// <summary>The product lookup (Java <c>productField</c>).</summary>
    private VLookup? m_productField;

    /// <summary>The line-from label (Java <c>lineFLabel</c>).</summary>
    private readonly CLabel m_lineFLabel = new();

    /// <summary>The line-from field (Java <c>lineFField</c>).</summary>
    private readonly VNumber m_lineFField = new();

    /// <summary>The line-to label (Java <c>lineTLabel</c>).</summary>
    private readonly CLabel m_lineTLabel = new();

    /// <summary>The line-to field (Java <c>lineTField</c>).</summary>
    private readonly VNumber m_lineTField = new();

    /// <summary>The aisle label (Java <c>aislexLabel</c>).</summary>
    private readonly CLabel m_aislexLabel = new();

    /// <summary>The aisle lookup (Java <c>aislexField</c>).</summary>
    private VLookup? m_aislexField;

    /// <summary>The second-count switch (Java <c>secondCount</c>).</summary>
    private readonly CCheckBox m_secondCount = new();

    /// <summary>The button bar (Java <c>southPanel</c>).</summary>
    private readonly CPanel m_southPanel = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true, true, false, true, false, false, true);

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
            log.Severe("VStocktake.init: " + ex);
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
        //	Java (VStocktake.java): the parameter panel is a BorderLayout whose CENTER holds a GridBagLayout with the seven columns of
        //	label/field pairs. The port uses the ported managers.
        var parameterLayout = new Compiere.Swing.Layout.GridBagLayout();
        var parameterHost = new CPanel();
        parameterHost.SetLayout(parameterLayout);
        m_parameterPanel.SetLayout(new Compiere.Swing.Layout.BorderLayout());
        ((Compiere.Swing.Layout.BorderLayout)m_parameterPanel.GetLayout()!)
            .Add(m_parameterPanel, parameterHost, Compiere.Swing.Layout.BorderLayout.CENTER);
        //
        m_inventoryLabel.Text = Msg.Translate(Env.GetCtx(), "M_Inventory_ID");
        m_locatorLabel.Text = Msg.Translate(Env.GetCtx(), "M_Locator_ID");
        m_productLabel.Text = Msg.Translate(Env.GetCtx(), "M_Product_ID");
        m_lineFLabel.Text = Msg.Translate(Env.GetCtx(), "Line") + " " + Msg.Translate(Env.GetCtx(), "From");
        m_lineTLabel.Text = Msg.Translate(Env.GetCtx(), "Line") + " " + Msg.Translate(Env.GetCtx(), "To");
        m_aislexLabel.Text = Msg.Translate(Env.GetCtx(), "X");
        //
        m_mainPanel.Controls.Add(m_parameterPanel);
        AddField(parameterLayout, parameterHost, m_inventoryLabel, 0, 0);
        AddField(parameterLayout, parameterHost, m_inventoryField, 1, 0);
        AddField(parameterLayout, parameterHost, m_lineFLabel, 2, 0);
        AddField(parameterLayout, parameterHost, m_lineFField, 3, 0);
        AddField(parameterLayout, parameterHost, m_lineTLabel, 4, 0);
        AddField(parameterLayout, parameterHost, m_lineTField, 5, 0);
        AddField(parameterLayout, parameterHost, m_secondCount, 6, 0);

        AddField(parameterLayout, parameterHost, m_aislexLabel, 0, 1);
        AddField(parameterLayout, parameterHost, m_aislexField, 1, 1);
        AddField(parameterLayout, parameterHost, m_productLabel, 2, 1);
        AddField(parameterLayout, parameterHost, m_productField, 3, 1);
        AddField(parameterLayout, parameterHost, m_locatorLabel, 4, 1);
        AddField(parameterLayout, parameterHost, m_locatorField, 5, 1);
        //
        m_secondCount.Text = Msg.GetMsg(Env.GetCtx(), "Second Count");
        m_secondCount.CheckedChanged += (_, _) => ActionPerformed("SecondCount");

        m_confirmPanel.GetCustomizeButton()!.Text = Msg.Translate(Env.GetCtx(), "CountEntered");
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

        //	Java: labels EAST/NONE, fields WEST/HORIZONTAL, Insets(5,5,0,5) on the first row and Insets(0,5,0,5) below it.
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
        //  Physical Inventory Document
        const string vcode = "M_Inventory.IsStocktake='Y' ";
        var inventoryLookup = MLookupFactory.Get(ctx, m_WindowNo, 3563, DisplayType.TableDir,
            Env.GetLanguage(Env.GetCtx()), "M_Inventory_ID", 53249, true, vcode);
        m_inventoryField = new VLookup("M_Inventory_ID", true, false, true, inventoryLookup);
        //  Locator
        var locatorLookup = new MLocatorLookup(ctx, m_WindowNo);
        m_locatorField = new VLocator("M_Locator_ID", false, false, true, locatorLookup, m_WindowNo);
        //  Product
        var productLookup = MLookupFactory.Get(ctx, m_WindowNo, 0, 3668, DisplayType.Search);
        m_productField = new VLookup("M_Product_ID", false, false, true, productLookup);
        //  Aisle(X)
        var aislexLookup = MLookupFactory.Get(ctx, m_WindowNo, 1399, DisplayType.Table,
            Env.GetLanguage(Env.GetCtx()), "X", 53562, false, null);
        m_aislexField = new VLookup("X", false, false, true, aislexLookup);
        //  lines
        m_lineFField.SetDisplayType(DisplayType.Integer);
        m_lineTField.SetDisplayType(DisplayType.Integer);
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

        m_inventoryField = null;
        m_locatorField = null;
        m_productField = null;
        m_aislexField = null;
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
        else if (actionCommand == ConfirmPanel.A_CUSTOMIZE)
        {
            SetCounted();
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
        var inventory = m_inventoryField?.GetValue();
        var locator = m_locatorField?.GetValue();
        var product = m_productField?.GetValue();
        var movementType = m_aislexField?.GetValue();
        var lineFrom = m_lineFField.GetValue();
        var lineTo = m_lineTField.GetValue();
        var isSecondCount = m_secondCount.Checked;

        m_panel.Cursor = Cursors.WaitCursor;
        Refresh(inventory, locator, product, movementType, lineFrom, lineTo, m_statusBar, isSecondCount);
        //	Java: AEnv.sleep(1) — the ported AEnv has no sleep helper.
        Thread.Sleep(1000);
        var table = m_gridController?.GetTable();
        if (table is not null)
        {
            table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        }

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
