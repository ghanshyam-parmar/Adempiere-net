using Adempiere.Controller;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Record info (who) dialog with the change history of a record or of a specific column. Port of
/// <c>org.compiere.apps.RecordInfo</c>.
/// </summary>
/// <remarks>
/// <para>The Java dialog has no model logic: everything is in <see cref="RecordInfoController"/>, which the ported class
/// extends, and this class only builds and shows the window.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="Form"/>-derived <see cref="CDialog"/> (already ported); the Java
/// anonymous <c>CDialog</c> subclass that disposed the dialog in <c>actionPerformed</c> becomes the
/// <see cref="ConfirmPanel"/> action handler <see cref="OnDialogAction"/> wired in <see cref="JbInit"/>, because the
/// ported <see cref="CDialog.ActionPerformed"/> is not virtual.</item>
/// <item><c>BorderLayout(0,0)</c> on the main panel has no ported counterpart: the children are docked
/// (<see cref="DockStyle.Top"/> for the info area, <see cref="DockStyle.Fill"/> for the change-log grid,
/// <see cref="DockStyle.Bottom"/> for the confirm panel) and the Fill child is added first so the top and bottom
/// children keep their edge space.</item>
/// <item><c>VTable</c> + <c>DefaultTableModel</c> → the ported <see cref="CTable"/> filled from
/// <see cref="RecordInfoController.GetColumnNames"/> / <see cref="RecordInfoController.GetData"/>: the ported
/// <c>Compiere.Grid.VTable</c> requires a <c>GridTab</c> and takes its columns from the tab, which this dialog does not
/// have. <c>table.setModel(model)</c>/<c>table.autoSize(false)</c> → explicit column and row adds plus
/// <see cref="CTable.AutoSize"/>.</item>
/// <item><c>scrollPane.getViewport().add(table)</c> → <see cref="CScrollPane.GetViewport"/> (the ported pane is its own
/// viewport) plus a Fill-docked table; the scroll pane keeps <c>setPreferredSize(new Dimension(500,100))</c> as
/// <see cref="Control.MinimumSize"/> because a preferred size has no WinForms counterpart.</item>
/// <item><c>env.getWindow(WindowNo)</c> has no port in the ported <c>Env</c>: <see cref="Start"/> looks the opened
/// <see cref="AWindow"/> up by its window number in <see cref="Application.OpenForms"/> and falls back to
/// <see cref="Form.ActiveForm"/>.</item>
/// <item><c>AEnv.positionCenterWindow(owner, dialog)</c> → <see cref="AEnv.PositionCenterScreen"/>: the port only centres
/// on the screen, it has no owner-relative centring; Java's <c>pack()</c> inside that call has no counterpart either, so
/// the dialog client area is sized explicitly from the Java preferred sizes.</item>
/// <item>Java opens the dialog with the modal <c>JDialog.setVisible(true)</c> path of <c>AEnv.showCenterScreen</c>. The
/// ported <see cref="AEnv.ShowCenterScreen"/> sets <see cref="Control.Visible"/>, so the ported dialog is modeless while
/// <see cref="CDialog.ModalMode"/> still records that it was created as modal.</item>
/// <item><c>ImageIcon(Adempiere.class.getResource("images/ChangeLog16.png"))</c> →
/// <see cref="AIcon.GetIcon(char, int, Color)"/> with <see cref="AIcon.Previous"/>, the same glyph the ported
/// <see cref="ConfirmPanel"/> History action uses for the change-log button. When the icon font is unavailable the icon is
/// <see langword="null"/> and the text-only menu item constructor is used.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/> (the WinForms menu container);
/// <c>CMenuItem.setActionCommand</c> has no counterpart and is kept in <see cref="ToolStripItem.Tag"/>; the Java
/// <c>ActionListener</c> is the ported <see cref="AppsAction.ActionListenerHandler"/>, invoked with the Java action
/// command.</item>
/// <item><c>info.setBorder(null)</c> → the ported <see cref="CTextArea"/> has no <c>SetBorder</c>, so the border is
/// cleared on the inner <see cref="TextBox"/> (which is already borderless).</item>
/// <item>Java's <c>protected CLogger log</c> is named <c>Log</c> here so it does not hide the base controller's private
/// <c>log</c> field.</item>
/// </list>
/// </remarks>
public class RecordInfo : RecordInfoController
{
    /// <summary>Action command of the change-log menu item (Java <c>CHANGE_LOG_COMMAND</c>).</summary>
    public const string CHANGE_LOG_COMMAND = "ChangeLog";

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(RecordInfo));

    /// <summary>The menu icon (Java <c>s_icon</c>, the <c>ChangeLog16.png</c> resource).</summary>
    private static readonly Image? s_icon = AIcon.GetIcon(AIcon.Previous);

    /// <summary>The dialog (Java <c>m_Dialog</c>).</summary>
    private readonly CDialog m_Dialog;

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel m_mainPanel = new();

    /// <summary>Change-log scroll pane (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane m_scrollPane = new();

    /// <summary>Change-log grid (Java <c>table</c>; the ported <see cref="CTable"/> replaces <c>VTable</c>).</summary>
    private readonly CTable m_table = new();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>), without a cancel button.</summary>
    private readonly ConfirmPanel m_confirmPanel = new(false);

    /// <summary>
    /// Record info dialog (Java's private <c>RecordInfo(Frame, String, DataStatusEvent, GridField)</c> constructor).
    /// </summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="dse">the data status event, or <see langword="null"/> when <paramref name="mField"/> is given.</param>
    /// <param name="mField">the specific field, or <see langword="null"/> for the whole record.</param>
    private RecordInfo(Form? owner, string? title, DataStatusEvent? dse, GridField? mField)
        : base(title, dse, mField)
    {
        //	Validate ok load
        m_Dialog = new CDialog(owner, title, true);
        //	Set field
        try
        {
            DynInit();
            JbInit();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, string.Empty, e);
        }

        AEnv.PositionCenterScreen(m_Dialog);
    }

    /// <summary>Constructor for a generic window (Java <c>RecordInfo(Frame, String, DataStatusEvent)</c>).</summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="title">the dialog title.</param>
    /// <param name="dse">the data status event.</param>
    public RecordInfo(Form? owner, string? title, DataStatusEvent? dse)
        : this(owner, title, dse, null)
    {
    }

    /// <summary>Constructor for a specific column (Java <c>RecordInfo(Frame, GridField)</c>).</summary>
    /// <param name="owner">the owner form, or <see langword="null"/>.</param>
    /// <param name="mField">the field whose change log is shown.</param>
    public RecordInfo(Form? owner, GridField? mField)
        : this(owner, Msg.GetElement(Env.GetCtx(), "AD_ChangeLog_ID"), null, mField)
    {
    }

    /// <summary>
    /// Static layout (Java <c>jbInit()</c>): the info text area above the change-log grid and the confirm panel below.
    /// </summary>
    /// <remarks>
    /// The Java dialog is packed when it is centred; the ported <see cref="AEnv.PositionCenterScreen"/> does not pack, so
    /// the client area is sized here from the Java preferred sizes (the <c>500x100</c> scroll pane plus the text area and
    /// the confirm bar, and the <c>400x75</c> text area when there is no change log).
    /// </remarks>
    private void JbInit()
    {
        //	Java (RecordInfo.java:136-160): BorderLayout on the main panel — info NORTH (or CENTER without a change log), the
        //	change-log scroll pane CENTER and the confirm panel SOUTH. The port uses the ported layout managers, so Java's
        //	construction is expressed directly instead of through dock order.
        var border = new Compiere.Swing.Layout.BorderLayout(0, 0);
        m_mainPanel.SetLayout(border);
        m_Dialog.Controls.Add(m_mainPanel);
        m_mainPanel.Dock = DockStyle.Fill;

        var info = new CTextArea(GetInfo());
        info.SetReadWrite(false);
        info.SetOpaque(false);	//	transparent
        info.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        //	Java: info.setBorder(null) — cleared on the inner text box, which is the control that carries the border.
        info.GetTextArea().BorderStyle = BorderStyle.None;
        //
        if (IsOk())
        {
            border.Add(m_mainPanel, info, Compiere.Swing.Layout.BorderLayout.NORTH);
            border.Add(m_mainPanel, m_scrollPane, Compiere.Swing.Layout.BorderLayout.CENTER);
            //	Java: scrollPane.getViewport().add(table) — the ported pane is its own viewport.
            m_scrollPane.GetViewport().Controls.Add(m_table);
            m_table.Dock = DockStyle.Fill;
            //	Java: scrollPane.setPreferredSize(new Dimension(500,100)).
            m_scrollPane.MinimumSize = new Size(500, 100);
        }
        else
        {
            //	Java: info.setPreferredSize(new Dimension(400,75)).
            info.MinimumSize = new Size(400, 75);
            border.Add(m_mainPanel, info, Compiere.Swing.Layout.BorderLayout.CENTER);
        }

        //
        border.Add(m_mainPanel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        m_confirmPanel.AddActionListener(OnDialogAction);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        m_Dialog.AcceptButton = m_confirmPanel.GetOKButton();
        m_Dialog.CancelButton = m_confirmPanel.GetCancelButton();

        //	Java packs the dialog from these preferred sizes. The port keeps Java's packed size as a floor, because a WinForms
        //	Form reports no meaningful preferred size of its own and the earlier measured dialog was 520x320 (with a change log)
        //	/ 420x140 (info only).
        m_Dialog.Pack();
        var floor = IsOk() ? new Size(520, 320) : new Size(420, 140);
        m_Dialog.ClientSize = new Size(Math.Max(m_Dialog.ClientSize.Width, floor.Width),
            Math.Max(m_Dialog.ClientSize.Height, floor.Height));
        m_Dialog.MinimumSize = m_Dialog.Size;
    }

    /// <summary>
    /// Handles a confirm-panel action (Java's anonymous <c>CDialog</c> subclass: <c>super.actionPerformed(e)</c> and then
    /// <c>m_Dialog.dispose()</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action.</param>
    private void OnDialogAction(string actionCommand, Control? source)
    {
        _ = actionCommand;
        _ = source;
        m_Dialog.ActionPerformed(EventArgs.Empty);
        m_Dialog.Dispose();
    }

    /// <summary>
    /// Dynamic initialisation (Java <c>dynInit()</c>): fills the change-log grid from the controller data.
    /// </summary>
    /// <remarks>
    /// Java built a <c>DefaultTableModel(getData(), getColumnNames())</c>. A <see cref="DataGridView"/> is unbound, so the
    /// same column headers and row values are added explicitly, then the columns are sized as
    /// <c>table.autoSize(false)</c> did.
    /// </remarks>
    protected void DynInit()
    {
        m_table.Columns.Clear();
        m_table.Rows.Clear();
        foreach (var columnName in GetColumnNames())
        {
            _ = m_table.Columns.Add(columnName, columnName);
        }

        foreach (var line in GetData())
        {
            var values = new object?[line.Count];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = line[index];
            }

            _ = m_table.Rows.Add(values);
        }

        m_table.AutoSize(false);
    }

    /// <summary>The dialog (Java <c>getDialog()</c>).</summary>
    /// <returns>the dialog.</returns>
    public CDialog GetDialog() => m_Dialog;

    /// <summary>
    /// Adds the change-log menu item to a popup menu (Java <c>addMenu(ActionListener, JPopupMenu)</c>).
    /// </summary>
    /// <param name="l">the action listener, invoked with <see cref="CHANGE_LOG_COMMAND"/>.</param>
    /// <param name="popupMenu">the popup menu receiving the item.</param>
    /// <returns>the added menu item.</returns>
    public static CMenuItem AddMenu(AppsAction.ActionListenerHandler l, ContextMenuStrip popupMenu)
    {
        var text = Msg.GetElement(Env.GetCtx(), "AD_ChangeLog_ID");
        //	Java: new CMenuItem(text, s_icon) — without the icon font the text-only constructor is the equivalent.
        var icon = s_icon;
        var mi = icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
        //	Java: mi.setActionCommand(CHANGE_LOG_COMMAND) — a ToolStripMenuItem keeps it in Tag.
        mi.Tag = CHANGE_LOG_COMMAND;
        mi.Click += (_, _) => l(CHANGE_LOG_COMMAND, null);
        popupMenu.Items.Add(mi);
        return mi;
    }

    /// <summary>
    /// Opens the record-info dialog for a field (Java <c>start(GridField)</c>).
    /// </summary>
    /// <param name="mField">the field whose change log is shown.</param>
    public static void Start(GridField mField)
    {
        var windowNo = mField.GetWindowNo();
        //	Java: Frame frame = Env.getWindow(WindowNo) — the ported Env has no window-by-number lookup, so the opened
        //	AWindow carrying that number is used and the active form is the fallback.
        Form? frame = null;
        foreach (Form openForm in Application.OpenForms)
        {
            if (openForm is AWindow aWindow && aWindow.GetWindowNo() == windowNo)
            {
                frame = aWindow;
                break;
            }
        }

        frame ??= Form.ActiveForm;
        var info = new RecordInfo(frame, mField);
        AEnv.ShowCenterScreen(info.GetDialog());
    }
}
