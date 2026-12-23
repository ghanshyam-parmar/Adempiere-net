using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;
using Adempiere.Plaf;
using Compiere.Plaf;

namespace Compiere.Apps.Forms;

/// <summary>
/// Create-charge form: a "new account" block (value/name/expense), the table of revenue and expense element values and the
/// confirm panel. Port of <c>org.compiere.apps.form.VCharge</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Charge"/> and implements <c>FormPanel</c> and <c>ActionListener</c>; the port keeps the base
/// class, implements <see cref="FormPanel"/> and maps the listener to <see cref="ActionPerformed"/> (the confirm panel's
/// <see cref="ConfirmPanel.AddActionListener"/> handler plus one click handler per button).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>: the new-account block is <see cref="DockStyle.Top"/>, the account
/// block fills the rest, the button bar is docked bottom.</item>
/// <item><c>TitledBorder</c> → <see cref="GroupBox"/> (WinForms panels have no titled border; the group box title carries the
/// same text).</item>
/// <item><c>GridBagLayout</c>/<c>Insets</c> → a <see cref="TableLayoutPanel"/> with the same 3x2 coordinates and
/// <see cref="Control.Margin"/>.</item>
/// <item><c>JTextField</c> → <see cref="CTextField"/> (<c>setColumns</c> → the width constructor);
/// <c>JCheckBox</c> → <see cref="CCheckBox"/>; <c>JButton</c> → <see cref="CButton"/>;
/// <c>JScrollPane</c> → <see cref="CScrollPane"/> with the table in its viewport.</item>
/// <item><c>DefaultTableModel(data, headers)</c> + <c>dataTable.setModel(model)</c> → <see cref="LoadModel"/>: the ported
/// <see cref="MiniTable"/> has no table model, so the columns are added once and the rows are written with
/// <see cref="MiniTable.SetRowCount"/> and <see cref="MiniTable.SetValueAt"/>.</item>
/// <item><c>ActionListener</c> source comparison → the button click handlers call <see cref="ActionPerformed"/> with a Java
/// action command (documented gap: Java compared the event source, the port compares the command).</item>
/// <item>Java's 4-argument <c>ADialog.error/info(windowNo, parent, message, detail)</c> is not declared by the ported
/// <see cref="ADialog"/>: <see cref="ShowError"/>/<see cref="ShowInfo"/> fold the detail into the translated message (the same
/// substitution <c>VCreateFromPanel</c> documents).</item>
/// <item><c>AdempierePLAF.getFieldBackground_Error()</c> → <see cref="AdempierePLAF.GetFieldBackground_Error"/>.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VCharge : Charge, FormPanel
{
    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The dialog parent panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>The new-account block (Java <c>newPanel</c>).</summary>
    private readonly GroupBox m_newPanel = new();

    /// <summary>The value label (Java <c>valueLabel</c>).</summary>
    private readonly CLabel m_valueLabel = new();

    /// <summary>The value field (Java <c>valueField</c>).</summary>
    private readonly CTextField m_valueField = new(10);

    /// <summary>The expense check box (Java <c>isExpense</c>).</summary>
    private readonly CCheckBox m_isExpense = new();

    /// <summary>The name label (Java <c>nameLabel</c>).</summary>
    private readonly CLabel m_nameLabel = new();

    /// <summary>The name field (Java <c>nameField</c>).</summary>
    private readonly CTextField m_nameField = new(20);

    /// <summary>The create button (Java <c>newButton</c>).</summary>
    private readonly CButton m_newButton = new();

    /// <summary>The account block (Java <c>accountPanel</c>).</summary>
    private readonly GroupBox m_accountPanel = new();

    /// <summary>The button panel of the account block (Java <c>accountOKPanel</c>).</summary>
    private readonly CPanel m_accountOKPanel = new();

    /// <summary>The create-from-account button (Java <c>accountButton</c>).</summary>
    private readonly CButton m_accountButton = new();

    /// <summary>The scroll pane of the table (Java <c>dataPane</c>).</summary>
    private readonly CScrollPane m_dataPane = new();

    /// <summary>The element value table (Java <c>dataTable</c>).</summary>
    private readonly MiniTable m_dataTable = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new();

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the parent form frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        log.Info("");
        m_WindowNo = WindowNo;
        m_frame = frame;
        try
        {
            JbInit();
            DynInit();

            var content = frame.GetContentPane();
            if (content is not null)
            {
                content.Controls.Add(m_mainPanel);
                content.Controls.Add(m_confirmPanel);
            }
        }
        catch (Exception e)
        {
            log.Severe("VCharge.init: " + e);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(m_panel);
        m_newPanel.Text = Msg.GetMsg(Env.GetCtx(), "ChargeNewAccount");
        m_accountPanel.Text = Msg.GetMsg(Env.GetCtx(), "ChargeFromAccount");
        //	Java (VCharge.java:118-155): mainPanel is a BorderLayout — newPanel NORTH, accountPanel CENTER; newPanel is a GridBagLayout,
        //	accountPanel a BorderLayout (dataPane CENTER, accountOKPanel SOUTH). The ported GroupBoxes host a CPanel that carries the
        //	ported layout manager (a GroupBox has no SetLayout).
        m_mainPanel.Dock = DockStyle.Fill;
        var mainLayout = new Compiere.Swing.Layout.BorderLayout();
        m_mainPanel.SetLayout(mainLayout);
        mainLayout.Add(m_mainPanel, m_newPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        mainLayout.Add(m_mainPanel, m_accountPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        m_newPanel.AutoSize = true;
        m_newPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var newHost = new CPanel { Dock = DockStyle.Fill };
        var newLayout = new Compiere.Swing.Layout.GridBagLayout();
        newHost.SetLayout(newLayout);
        m_newPanel.Controls.Add(newHost);
        var accountHost = new CPanel { Dock = DockStyle.Fill };
        var accountLayout = new Compiere.Swing.Layout.BorderLayout();
        accountHost.SetLayout(accountLayout);
        m_accountPanel.Controls.Add(accountHost);
        accountLayout.Add(accountHost, m_dataPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        accountLayout.Add(accountHost, m_accountOKPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        //
        m_valueLabel.Text = Msg.Translate(Env.GetCtx(), "Value");
        m_isExpense.Checked = true;
        m_isExpense.Text = Msg.GetMsg(Env.GetCtx(), "Expense");
        m_nameLabel.Text = Msg.Translate(Env.GetCtx(), "Name");
        m_newButton.Text = Msg.GetMsg(Env.GetCtx(), "Create") + " " + Compiere.Util.Util.CleanAmp(Msg.GetMsg(Env.GetCtx(), "New"));
        m_newButton.Click += (_, _) => ActionPerformed("New");
        m_accountButton.Text = Msg.GetMsg(Env.GetCtx(), "Create") + " " + Msg.GetMsg(Env.GetCtx(), "From")
            + " " + Msg.GetElement(Env.GetCtx(), "Account_ID");
        m_accountButton.Click += (_, _) => ActionPerformed("Account");
        m_accountOKPanel.AutoSize = true;
        m_accountOKPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_confirmPanel.AddActionListener(OnActionPerformed);
        //
        //	Java's GridBagConstraints: labels EAST/NONE (insets 5), fields WEST/NONE (insets 5,0,5,5).
        AddChargeField(newLayout, newHost, m_valueLabel, 0, 0, label: true);
        AddChargeField(newLayout, newHost, m_valueField, 1, 0, label: false);
        AddChargeField(newLayout, newHost, m_isExpense, 2, 0, label: false);
        AddChargeField(newLayout, newHost, m_nameLabel, 0, 1, label: true);
        AddChargeField(newLayout, newHost, m_nameField, 1, 1, label: false);
        AddChargeField(newLayout, newHost, m_newButton, 2, 1, label: false);
        m_accountOKPanel.Controls.Add(m_accountButton);
        m_dataPane.GetViewport().Controls.Add(m_dataTable);
        m_dataTable.Dock = DockStyle.Fill;
    }

    /// <summary>Adds one cell of the "new charge" GridBagLayout (Java's <c>newPanel.add(..., GridBagConstraints)</c>).</summary>
    /// <param name="layout">the ported grid.</param>
    /// <param name="parent">the panel the grid manages.</param>
    /// <param name="control">the control.</param>
    /// <param name="column">the grid x.</param>
    /// <param name="row">the grid y.</param>
    /// <param name="label">whether the control is a label (EAST/NONE) or a field (WEST/NONE).</param>
    private static void AddChargeField(Compiere.Swing.Layout.GridBagLayout layout, CPanel parent, Control control,
        int column, int row, bool label)
        => layout.Add(parent, control, new Compiere.Swing.Layout.GridBagConstraints(column, row, 1, 1, 0.0, 0.0,
            label ? Compiere.Swing.Layout.GridBagConstraints.EAST
                : row == 1 && column == 2 ? Compiere.Swing.Layout.GridBagConstraints.CENTER
                : Compiere.Swing.Layout.GridBagConstraints.WEST,
            Compiere.Swing.Layout.GridBagConstraints.NONE,
            label ? new Padding(5) : column == 1 ? new Padding(0, 5, 5, 5) : new Padding(5), 0, 0));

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
    /// Handles the panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        log.Info(actionCommand);
        //
        if (actionCommand == ConfirmPanel.A_OK || m_C_Element_ID == 0)
        {
            Dispose();
        }
        //  new Account
        else if (actionCommand == "New")
        {
            CreateNew();
            Refresh();
        }
        else if (actionCommand == "Account")
        {
            CreateAccountUi();
        }
    }

    /// <summary>
    /// Creates a new element value and charge from the input fields (Java <c>createNew</c>).
    /// </summary>
    private void CreateNew()
    {
        log.Config("");
        //  Get Input
        var value = m_valueField.Text;
        if (value.Length == 0)
        {
            m_valueField.BackColor = AdempierePLAF.GetFieldBackground_Error();
            return;
        }

        var name = m_nameField.Text;
        if (name.Length == 0)
        {
            m_nameField.BackColor = AdempierePLAF.GetFieldBackground_Error();
            return;
        }

        //  Create Element
        var C_ElementValue_ID = CreateElementValue(value, name, m_isExpense.Checked);
        if (C_ElementValue_ID == 0)
        {
            ShowError("ChargeNotCreated", name);
            return;
        }

        //  Create Charge
        var C_Charge_ID = CreateCharge(name, C_ElementValue_ID);
        if (C_Charge_ID == 0)
        {
            ShowError("ChargeNotCreated", name);
            return;
        }

        ShowInfo("ChargeCreated", name);
    }

    /// <summary>
    /// Creates charges from the checked accounts and reports the result (Java <c>createAccount</c>).
    /// </summary>
    private void CreateAccountUi()
    {
        CreateAccount(m_dataTable);

        if (listCreated is not null && listCreated.Length > 0)
        {
            ShowInfo("ChargeCreated", listCreated.ToString());
        }

        if (listRejected is not null && listRejected.Length > 0)
        {
            ShowError("ChargeNotCreated", listRejected.ToString());
        }
    }

    /// <summary>
    /// Loads the defaults and the element value table (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        FindChargeElementID();
        LoadModel();
        SetColumnClass(m_dataTable);
        FindTaxCategoryID();
    }

    /// <summary>
    /// Reloads the element value table (Java <c>refresh</c>).
    /// </summary>
    private void Refresh()
    {
        LoadModel();
        SetColumnClass(m_dataTable);
    }

    /// <summary>
    /// Fills the mini table from <see cref="Charge.GetData"/> (substitute for the Java <c>DefaultTableModel</c>).
    /// </summary>
    private void LoadModel()
    {
        var data = GetData();
        if (m_dataTable.GetColumnCount() == 0)
        {
            foreach (var columnName in GetColumnNames())
            {
                m_dataTable.AddColumn(columnName);
            }
        }

        m_dataTable.SetRowCount(0);
        m_dataTable.SetRowCount(data.Count);
        for (var row = 0; row < data.Count; row++)
        {
            var line = data[row];
            for (var column = 0; column < line.Count; column++)
            {
                m_dataTable.SetValueAt(line[column], row, column);
            }
        }
    }

    /// <summary>The confirm panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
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

        ADialog.Error(m_WindowNo, m_panel, text);
    }

    /// <summary>
    /// Shows an information dialog with a detail (substitute for the unported 4-argument <c>ADialog.info</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowInfo(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Info(m_WindowNo, m_panel, text);
    }
}
