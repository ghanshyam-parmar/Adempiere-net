using System.Globalization;
using System.Text;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Reusable "Create From" panel: parameter area, mini table of selectable rows, confirm panel and status bar. Port of
/// <c>org.compiere.apps.form.VCreateFromPanel</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>ActionListener</c> plus <c>MiniTable.MiniTableSelectionListener</c>;
/// the port extends <see cref="CPanel"/> and exposes the same callbacks as methods, because C# has delegates instead of
/// listener interfaces (see the substitutions below).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> (<c>NORTH</c>/<c>CENTER</c>/<c>SOUTH</c>) → <see cref="DockStyle"/>:
/// <see cref="DockStyle.Top"/> for the parameter panel, <see cref="DockStyle.Fill"/> for the scroll pane and a
/// bottom-docked panel holding the confirm panel (<see cref="DockStyle.Fill"/>) above the status bar
/// (<see cref="DockStyle.Bottom"/>). Java's <c>BorderLayout</c> sized the south area from the children's preferred
/// sizes, so the port docks and auto-sizes the parameter panel and gives the south area the height of the two children.</item>
/// <item><c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>dataPane.getViewport().add(dataTable, null)</c> becomes the
/// control collection of the pane's viewport (the ported pane is its own viewport).</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>setMargin(Insets)</c> → <see cref="Control.Padding"/>;
/// <c>setDefaultCapable(true)</c> has no WinForms counterpart (the default button is a form property) and is
/// dropped.</item>
/// <item><c>ActionListener</c> → the <see cref="AppsAction.ActionListenerHandler"/> delegate: <see cref="ActionPerformed"/>
/// takes the Java action command, is registered on the confirm panel through
/// <see cref="ConfirmPanel.AddActionListener"/> and its buttons are wired through
/// <see cref="ConfirmPanel.WireButton"/>; the Select-All action gets the same delegate through
/// <see cref="AppsAction.SetDelegate"/>, which is how the ported <see cref="AppsAction"/> raises its button's click.</item>
/// <item><c>MiniTable.MiniTableSelectionListener</c>/<c>rowSelected</c> → the <see cref="RowSelected"/> method taking
/// <see cref="MiniTable.RowSelectionEvent"/> (the ported event type). Java never registers the panel as a listener of its
/// own table (the hosting form does), so the port does not register it either.</item>
/// <item><c>dataTable.getModel().getRowCount()</c>/<c>getValueAt(…)</c> → <see cref="MiniTable.GetRowCount"/> and
/// <see cref="MiniTable.GetValueAt"/> (the port's <see cref="MiniTable"/> has no <c>TableModel</c>).</item>
/// <item><c>dataTable.selectAll()</c> is <see cref="DataGridView.SelectAll"/> (Java inherited it from <c>JTable</c>);
/// <c>matchCheckWithSelectedRows()</c> is <see cref="MiniTable.MatchCheckWithSelectedRows"/>.</item>
/// <item><c>Trx.run(new TrxRunnable(){ run(trxName) })</c> → <see cref="Trx.Run(Action{string})"/> with a typed
/// <see cref="Action{T}"/> local (the two <c>Run</c> overloads are otherwise ambiguous for a lambda).</item>
/// <item>Java's 4-argument <c>ADialog.error(WindowNo, parent, AD_Message, detail)</c> is not declared by the ported
/// <see cref="ADialog"/>. The private <see cref="ShowError"/> helper folds the detail into the translated text and calls
/// <see cref="ADialog.Error(int,IWin32Window?,string?)"/>, the same dialog content Java produced (same substitution as
/// <c>AExport</c>).</item>
/// <item><c>TableModelEvent</c> → no port: <see cref="TableChanged"/> keeps the Java entry point (the only caller passes
/// <see langword="null"/>), and the Java early return for events that are not <c>UPDATE</c> cannot be expressed, so the
/// port always refreshes.</item>
/// <item><c>ICreateFrom</c> is the ported <see cref="ICreateFrom"/> of this package (not the obsolete
/// <see cref="Compiere.Grid.ICreateFrom"/>).</item>
/// </list>
/// <para>The class has one constant (<see cref="SELECT_ALL"/>) and no nested type in Java.</para>
/// </remarks>
public class VCreateFromPanel : CPanel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = -670830233093725938L;

    /// <summary>Action command of the Select-All button (Java <c>SELECT_ALL</c>).</summary>
    public const string SELECT_ALL = "SelectAll";

    /// <summary>Create-from parent (Java <c>createFrom</c>).</summary>
    private readonly ICreateFrom m_createFrom;

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>Status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar m_statusBar = new();

    /// <summary>Table (Java <c>dataTable</c>).</summary>
    private readonly MiniTable m_dataTable = new();

    /// <summary>
    /// Creates the panel for the hosting form (Java <c>VCreateFromPanel(ICreateFrom)</c>).
    /// </summary>
    /// <param name="createFrom">the hosting form.</param>
    public VCreateFromPanel(ICreateFrom createFrom)
    {
        m_createFrom = createFrom;
        //	Create UI
        JbInit();
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        //	Set Status Bar
        m_statusBar.SetStatusDB(string.Empty);
        TableChanged(null);
    }

    /// <summary>
    /// Creates the UI (Java <c>jbInit</c>).
    /// </summary>
    protected void JbInit()
    {
        //	Set Layout
        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        //
        var dataPane = new CScrollPane();
        m_dataTable.Dock = DockStyle.Fill;
        dataPane.GetViewport().Controls.Add(m_dataTable);

        var selectAllAction = new AppsAction(SELECT_ALL, Keys.A | Keys.Alt, text: null);
        selectAllAction.SetDelegate(OnActionPerformed);
        var selectAllButton = (CButton)selectAllAction.GetButton()!;
        selectAllButton.Padding = new Padding(0, 10, 0, 10);
        m_confirmPanel.AddComponent(selectAllButton);

        //	Java BorderLayout south: confirm panel in the centre, status bar at the bottom.
        var southPanel = new CPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
        };
        m_confirmPanel.Dock = DockStyle.Fill;
        m_statusBar.Dock = DockStyle.Bottom;
        southPanel.Controls.Add(m_confirmPanel);
        southPanel.Controls.Add(m_statusBar);

        m_dataTable.SetMultiSelection(true);
        //	Add to Main
        dataPane.Dock = DockStyle.Fill;
        Controls.Add(dataPane);
        Controls.Add(m_parameterPanel);
        Controls.Add(southPanel);
    }

    /// <summary>
    /// Handles the panel's action commands (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == ConfirmPanel.A_OK)
        {
            try
            {
                //	Java: Trx.run(new TrxRunnable() { run(trxName) { if (save(trxName)) createFrom.dispose(); } })
                Action<string> saveInTransaction = trxName =>
                {
                    if (Save(trxName))
                    {
                        m_createFrom.Dispose();
                    }
                };
                Trx.Run(saveInTransaction);
            }
            catch (Exception ex)
            {
                ShowError(m_createFrom.GetWindowNo(), "Error", ex.Message);
            }
        }
        //  Cancel
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            m_createFrom.Dispose();
        }
        // Select All
        // Trifon
        else if (actionCommand == SELECT_ALL)
        {
            m_dataTable.SelectAll();
            m_dataTable.MatchCheckWithSelectedRows();
            Info();
        }
    }

    /// <summary>
    /// Saves the mini-table rows through the hosting form (Java <c>save(String)</c>).
    /// </summary>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>whether the save succeeded (false when the table is empty).</returns>
    public bool Save(string? trxName)
    {
        m_dataTable.StopEditor(true);
        //
        var rows = m_dataTable.GetRowCount();
        if (rows == 0)
        {
            return false;
        }

        //	Default Return
        return m_createFrom.Save(m_dataTable, trxName);
    }

    /// <summary>
    /// Refreshes the status line after a table change (Java <c>tableChanged</c>).
    /// </summary>
    /// <param name="e">the change event; unused (Java inspected its type, which has no port).</param>
    public void TableChanged(EventArgs? e)
    {
        //	Java returned early for events that are not TableModelEvent.UPDATE; the port has no TableModelEvent.
        _ = e;
        Info();
        m_dataTable.Repaint();
    }

    /// <summary>
    /// Shows the number of selected rows in the status line, unless the hosting form reports the information itself
    /// (Java <c>info</c>).
    /// </summary>
    public void Info()
    {
        //	If the method is not used then refresh
        if (!m_createFrom.Info())
        {
            var rows = m_dataTable.GetRowCount();
            var count = 0;
            for (var i = 0; i < rows; i++)
            {
                if (m_dataTable.GetValueAt(i, 0) is bool selected && selected)
                {
                    count++;
                }
            }

            //	Set Status Bar
            SetStatusLine(count, Msg.GetMsg(Env.GetCtx(), "Selected"));
        }
    }

    /// <summary>
    /// Sets the status line to the selection count and enables OK only when something is selected (Java
    /// <c>setStatusLine(int, String)</c>).
    /// </summary>
    /// <param name="selectedRowCount">the number of selected rows.</param>
    /// <param name="text">the text appended after the count, or <see langword="null"/>.</param>
    public void SetStatusLine(int selectedRowCount, string? text)
    {
        var sb = new StringBuilder(selectedRowCount.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrEmpty(text?.Trim()))
        {
            sb.Append(" - ").Append(text);
        }

        m_statusBar.SetStatusLine(sb.ToString());
        //
        m_confirmPanel.GetOKButton().Enabled = selectedRowCount > 0;
    }

    /// <summary>
    /// The data table (Java <c>getMiniTable</c>).
    /// </summary>
    /// <returns>the mini table.</returns>
    public MiniTable GetMiniTable() => m_dataTable;

    /// <summary>
    /// The parameter panel the hosting form adds its custom parameters to (Java <c>getParameterPanel</c>).
    /// </summary>
    /// <returns>the parameter panel.</returns>
    public CPanel GetParameterPanel() => m_parameterPanel;

    /// <summary>
    /// The confirm panel (Java <c>getConfirmPanel</c>).
    /// </summary>
    /// <returns>the confirm panel.</returns>
    public ConfirmPanel GetConfirmPanel() => m_confirmPanel;

    /// <summary>
    /// Refreshes the information when a row's check state changed (Java <c>rowSelected</c>).
    /// </summary>
    /// <param name="e">the row selection event.</param>
    public void RowSelected(MiniTable.RowSelectionEvent e)
    {
        _ = e;
        Info();
    }

    /// <summary>
    /// Confirms panel callback: forwards the Java action command (the <see cref="AppsAction.ActionListenerHandler"/>
    /// shape).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised it (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }

    /// <summary>
    /// Shows an error dialog with an additional detail (substitute for the unported 4-argument
    /// <c>ADialog.error</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="detail">the additional detail, or <see langword="null"/>.</param>
    private void ShowError(int windowNo, string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(windowNo, this, text);
    }
}
