using System.Text;
using Compiere.Apps;
using Compiere.MiniGrid;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

//	The dialog is [Obsolete] in Java (@Deprecated) and works on CreateFrom, which is [Obsolete] in the port as well.
#pragma warning disable CS0618

/// <summary>
/// Generic "Create From" dialog: the parameter panel of a concrete create-from implementation, the selection mini table,
/// the select-all button and the OK/Cancel/status bar. Port of <c>org.compiere.grid.VCreateFromDialog</c> (by Michael
/// McKay, ADEMPIERE-72 VLookup and Info Window improvements, and Yamel Senih, FR [ 114 ]).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and implements <c>ActionListener</c> and <c>MiniTable.MiniTableSelectionListener</c>;
/// it marks the class <c>@Deprecated</c> (FR [ 114 ]: the Create-From UI became a form/dialog like the window-less
/// dialogs), so the port keeps it and marks it <see cref="ObsoleteAttribute"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="Form"/>/<see cref="CDialog"/>; <c>getContentPane().add(...)</c> →
/// <see cref="Control.Controls"/> with <see cref="Control.Dock"/> for the Java <c>BorderLayout</c> (NORTH parameter panel,
/// CENTER data pane, SOUTH confirm/status panel), the fill child added first so the edge panels keep their space.</item>
/// <item><c>JScrollPane</c> → the ported <see cref="CScrollPane"/>; Java's <c>getViewport().add(dataTable, null)</c> becomes
/// the pane's view argument, and the table docks to fill it. A <see cref="DataGridView"/> scrolls itself, so the scroll pane
/// is a layout host here (documented, same as <see cref="CScrollPane"/>'s remarks).</item>
/// <item><c>Env.getWindow(int)</c> → the private <see cref="GetWindow"/> helper: the ported <see cref="Env"/> keeps its
/// window registry private (only <see cref="Env.GetWindowNo"/> is public), so the owner is looked up by walking the open
/// forms' control trees for the control registered under that window number and taking its form — which is exactly what
/// Java's <c>getFrame(s_windows.get(WindowNo))</c> did. <c>null</c> is returned when nothing is registered.</item>
/// <item><c>AppsAction</c> → the ported <see cref="AppsAction"/>; <c>getButton()</c> → <see cref="AppsAction.GetButton"/>
/// (a <see cref="Control"/>), <c>setMargin(new Insets(0,10,0,10))</c> → <see cref="Control.Padding"/>,
/// <c>addActionListener(this)</c> → <see cref="ConfirmPanel.WireButton"/> with the same action command (the ported
/// <see cref="CButton"/> declares no <c>addActionListener</c>; the port's dialogs wire their buttons this way) and
/// <c>confirmPanel.addButton(JButton)</c> → <see cref="ConfirmPanel.AddComponent"/> (the Java overload's body adds the
/// button to the additional-button panel, which is exactly <c>AddComponent</c>). <c>setDefaultCapable(true)</c> has no
/// counterpart on a WinForms button (the default button is a form property).</item>
/// <item><c>KeyStroke.getKeyStroke(KeyEvent.VK_A, InputEvent.ALT_MASK)</c> → <c>Keys.A | Keys.Alt</c> for the ported
/// <see cref="AppsAction"/> accelerator.</item>
/// <item><c>ActionListener</c> → <see cref="ActionPerformed"/>(<c>actionCommand</c>, <c>source</c>), the
/// <see cref="AppsAction.ActionListenerHandler"/> shape; <c>ConfirmPanel</c>/<c>StatusBar</c> → the ported panels, with the
/// OK/Cancel buttons wired through <see cref="ConfirmPanel.WireButton"/> (the ported panel does not wire them
/// itself).</item>
/// <item><c>Trx.run(new TrxRunnable() { ... })</c> → <see cref="Trx.Run(Action{string})"/>: C# has no anonymous classes, and
/// the port's <see cref="Trx"/> declares the delegate overload for the same callback contract; the nested
/// <c>save(trxName)</c>/<c>dispose()</c> body is unchanged.</item>
/// <item><c>ADialog.error(windowNo, this, "Error", ex.getLocalizedMessage())</c> — the ported
/// <see cref="ADialog.Error(int,IWin32Window?,string?)"/> has no detail-message overload, so the detail is appended to the
/// message (documented gap of the ported dialog helper, not of this class).</item>
/// <item><c>TableModelEvent</c> has no counterpart in the port (there is no Swing table model): <see cref="TableChanged"/>
/// takes the Java event type as an <see cref="int"/> and reserves <see cref="NO_EVENT"/> for Java's <c>null</c> event, which
/// the constructor passes. The only fact the Java body uses is whether the type is <c>TableModelEvent.UPDATE</c>
/// (<see cref="TABLE_MODEL_UPDATE"/>).</item>
/// <item><c>MiniTable.MiniTableSelectionListener</c> → the ported <see cref="MiniTable.MiniTableSelectionListener"/>
/// delegate; the port supplies the same <see cref="RowSelected"/> method Java implemented (registration is done by the
/// concrete create-from implementation, as it was in Java). <c>rowSelected</c> → <see cref="RowSelected"/>
/// (<see cref="MiniTable.RowSelectionEvent"/>).</item>
/// <item><c>TableModel model = dataTable.getModel(); model.getRowCount()</c> → <see cref="MiniTable.GetRowCount"/> (the grid
/// is its own model in the port); <c>dataTable.selectAll()</c> → <see cref="DataGridView.SelectAll"/>,
/// <c>matchCheckWithSelectedRows</c> → <see cref="MiniTable.MatchCheckWithSelectedRows"/>, <c>repaint</c> →
/// <see cref="MiniTable.Repaint"/>, <c>stopEditor</c> → <see cref="CTable.StopEditor"/>.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>String.valueOf</c> → the invariant-culture
/// <see cref="int.ToString(IFormatProvider)"/>.</item>
/// </list>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 114 ] - Create From UI replaced by a form dialog).")]
public class VCreateFromDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>; hidden from the base <see cref="CDialog"/> constant, as in
    /// Java, where each class declares its own).</summary>
    public new const long SerialVersionUid = 1L;

    /// <summary>The action command of the select-all button (Java <c>SELECT_ALL</c>).</summary>
    public const string SELECT_ALL = "SelectAll";

    /// <summary>
    /// The Java <c>TableModelEvent.UPDATE</c> type, the only event type this dialog reacts to (Java
    /// <c>tableChanged(TableModelEvent)</c>).
    /// </summary>
    public const int TABLE_MODEL_UPDATE = 0;

    /// <summary>
    /// The port's marker for Java's <see langword="null"/> <c>TableModelEvent</c>, which the constructor passes to force the
    /// status update (Java <c>tableChanged(null)</c>).
    /// </summary>
    public const int NO_EVENT = -1;

    /// <summary>The create-from implementation this dialog drives (Java <c>createFrom</c>).</summary>
    private readonly CreateFrom createFrom;

    /// <summary>The window number used for the error dialog (Java <c>windowNo</c>).</summary>
    private readonly int windowNo;

    /// <summary>The panel the concrete implementation fills with its parameters (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel parameterPanel = new();

    /// <summary>The OK/Cancel bar with the extra select-all button (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>The status bar (Java <c>statusBar</c>).</summary>
    private readonly StatusBar statusBar = new();

    /// <summary>The selection grid (Java <c>dataTable</c>).</summary>
    private readonly MiniTable dataTable = new();

    /// <summary>
    /// Creates the dialog for a create-from implementation (Java <c>VCreateFromDialog(CreateFrom, int, boolean)</c>).
    /// </summary>
    /// <param name="createFrom">the implementation that loads and saves the selection.</param>
    /// <param name="windowNo">the window number (the owner of the error dialog).</param>
    /// <param name="modal">whether the dialog is modal.</param>
    /// <remarks>Java reports a failed initialisation through <c>createFrom.setInitOK(false)</c> rather than by throwing,
    /// and the port keeps that.</remarks>
    public VCreateFromDialog(CreateFrom createFrom, int windowNo, bool modal)
        : base(GetWindow(windowNo), modal)
    {
        this.createFrom = createFrom;
        this.windowNo = windowNo;

        try
        {
            JbInit();
            confirmPanel.AddActionListener(ActionPerformed);

            statusBar.SetStatusDB("");
            TableChanged(NO_EVENT);
            createFrom.SetInitOK(true);
        }
        catch (Exception)
        {
            createFrom.SetInitOK(false);
        }
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>).
    /// </summary>
    protected void JbInit()
    {
        //	Center: the data pane (added first so the edge panels keep their space — WinForms dock layout order).
        var dataPane = new CScrollPane(dataTable)
        {
            Dock = DockStyle.Fill,
        };
        Controls.Add(dataPane);
        dataTable.Dock = DockStyle.Fill;

        //	North: the parameters of the concrete implementation.
        parameterPanel.Dock = DockStyle.Top;
        Controls.Add(parameterPanel);

        //	Java: AppsAction selectAllAction = new AppsAction(SELECT_ALL, KeyStroke.getKeyStroke(VK_A, ALT_MASK), null);
        var selectAllAction = new AppsAction(SELECT_ALL, Keys.A | Keys.Alt, (string?)null);
        if (selectAllAction.GetButton() is CButton selectAllButton)
        {
            //	Java: setMargin(new Insets(0, 10, 0, 10)); setDefaultCapable(true) has no counterpart.
            selectAllButton.Padding = new Padding(10, 0, 10, 0);
            //	Java: confirmPanel.addButton(selectAllButton) — the Java overload adds it to the additional-button panel.
            confirmPanel.AddComponent(selectAllButton);

            //	Java: selectAllButton.addActionListener(this).
            confirmPanel.WireButton(selectAllButton, SELECT_ALL);
        }

        //	South: the confirm panel above the status bar.
        var southPanel = new CPanel
        {
            Dock = DockStyle.Bottom,
        };
        Controls.Add(southPanel);

        //	Java pack()s the dialog from its preferred sizes; WinForms needs the size set explicitly (the default 300x300
        //	squeezes the panel and hides the buttons).
        ClientSize = new Size(900, 600);
        MinimumSize = new Size(700, 450);
        StartPosition = FormStartPosition.CenterParent;
        confirmPanel.Dock = DockStyle.Fill;
        southPanel.Controls.Add(confirmPanel);
        statusBar.Dock = DockStyle.Bottom;
        southPanel.Controls.Add(statusBar);

        dataTable.SetMultiSelection(true);
    }

    /// <summary>
    /// Handles the OK (save), Cancel and select-all commands (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the button that raised it.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            try
            {
                Trx.Run(trxName =>
                {
                    if (Save(trxName))
                    {
                        Dispose();
                    }
                });
            }
            catch (Exception ex)
            {
                //	Java: ADialog.error(windowNo, this, "Error", ex.getLocalizedMessage()).
                ADialog.Error(windowNo, this, Msg.GetMsg(Env.GetCtx(), "Error") + ": " + ex.Message);
            }
        }

        //	Cancel
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }

        //	Select All (Trifon)
        else if (actionCommand == SELECT_ALL)
        {
            dataTable.SelectAll();
            dataTable.MatchCheckWithSelectedRows();
            Info();
        }
    }

    /// <summary>
    /// Saves the checked rows through the create-from implementation (Java <c>save(String)</c>).
    /// </summary>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    /// <returns>whether rows were saved.</returns>
    public bool Save(string? trxName)
    {
        dataTable.StopEditor(true);

        var rows = dataTable.GetRowCount();
        if (rows == 0)
        {
            return false;
        }

        return createFrom.Save(dataTable, trxName);
    }

    /// <summary>
    /// Handles a table model change: only <c>UPDATE</c> events refresh the status, a <see langword="null"/> event
    /// (<see cref="NO_EVENT"/>) always does (Java <c>tableChanged(TableModelEvent)</c>).
    /// </summary>
    /// <param name="eventType">the Java <c>TableModelEvent</c> type, or <see cref="NO_EVENT"/> for Java's <c>null</c>.</param>
    public void TableChanged(int eventType)
    {
        if (eventType != NO_EVENT && eventType != TABLE_MODEL_UPDATE)
        {
            return;
        }

        Info();
        dataTable.Repaint();
    }

    /// <summary>Confirms the table change of Java's <c>javax.swing.event.TableModelEvent.UPDATE</c> path (Java
    /// <c>tableChanged(TableModelEvent)</c>).</summary>
    public void TableChanged()
    {
        //	Java: tableChanged(null) — always updates.
        TableChanged(NO_EVENT);
    }

    /// <summary>
    /// Updates the totals/status information of the create-from implementation (Java <c>info</c>).
    /// </summary>
    public void Info()
    {
        //	Duplicated status info (Java has it commented out).
        createFrom.Info();
    }

    /// <summary>
    /// Sets the status line and enables OK when rows are selected (Java <c>setStatusLine(int, String)</c>).
    /// </summary>
    /// <param name="selectedRowCount">the number of selected rows.</param>
    /// <param name="text">additional text, or <see langword="null"/>.</param>
    public void SetStatusLine(int selectedRowCount, string? text)
    {
        var sb = new StringBuilder(selectedRowCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(text))
        {
            _ = sb.Append(" - ").Append(text);
        }

        statusBar.SetStatusLine(sb.ToString());
        //
        confirmPanel.GetOKButton().Enabled = selectedRowCount > 0;
    }

    /// <summary>The selection grid (Java <c>getMiniTable</c>).</summary>
    /// <returns>the table.</returns>
    public MiniTable GetMiniTable() => dataTable;

    /// <summary>The parameter panel the concrete implementation fills (Java <c>getParameterPanel</c>).</summary>
    /// <returns>the panel.</returns>
    public CPanel GetParameterPanel() => parameterPanel;

    /// <summary>The confirm panel with the OK/Cancel and select-all buttons (Java <c>getConfirmPanel</c>).</summary>
    /// <returns>the panel.</returns>
    public ConfirmPanel GetConfirmPanel() => confirmPanel;

    /// <summary>
    /// Notifies the dialog that a row's check state changed (Java <c>MiniTableSelectionListener.rowSelected</c>).
    /// </summary>
    /// <param name="e">the row-selection event.</param>
    public void RowSelected(MiniTable.RowSelectionEvent e)
    {
        _ = e;
        Info();
    }

    /// <summary>
    /// Returns the window of a window number (the local substitute for the missing <c>Env.getWindow(int)</c>, see the class
    /// remarks): the open form that owns the control registered under that window number.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the form, or <see langword="null"/> when no open window is registered under that number.</returns>
    private static Form? GetWindow(int windowNo)
    {
        try
        {
            foreach (Form form in Application.OpenForms)
            {
                if (form is null)
                {
                    continue;
                }

                if (Env.GetWindowNo(form) == windowNo)
                {
                    return form;
                }

                var container = FindRegisteredContainer(form, windowNo);
                if (container is not null)
                {
                    return container.FindForm();
                }
            }
        }
        catch (Exception ex)
        {
            //	Java: catch (Exception e) { s_log.log(Level.SEVERE, e.toString()); }
            CLogger.GetCLogger(typeof(VCreateFromDialog)).Log(LogLevel.Severe, ex.ToString());
        }

        return null;
    }

    /// <summary>
    /// Finds the control registered under a window number inside a form's control tree, the way Java's
    /// <c>Env.getFrame(Container)</c> climbed from the registered container to its frame.
    /// </summary>
    /// <param name="parent">the control to search.</param>
    /// <param name="windowNo">the window number.</param>
    /// <returns>the registered control, or <see langword="null"/>.</returns>
    private static Control? FindRegisteredContainer(Control parent, int windowNo)
    {
        foreach (Control child in parent.Controls)
        {
            if (Env.GetWindowNo(child) == windowNo)
            {
                return child;
            }

            var found = FindRegisteredContainer(child, windowNo);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }
}

#pragma warning restore CS0618
