using Adempiere.Controller;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Delete-selection dialog: lists the records that a delete action would remove and lets the user deselect the ones that
/// must stay, then reports the remaining selection back to the caller through
/// <see cref="DeleteSelectionController.GetSelection"/>. Port of <c>org.compiere.apps.DeleteSelection</c> (the view half of
/// the MVC split; the data work lives in the ported <see cref="DeleteSelectionController"/>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="CDialog"/> (a <see cref="Form"/>); <c>this.getContentPane()</c> work
/// disappears because a WinForms form is its own content pane. Java's two owner constructors are kept; the owner is a
/// <see cref="Form"/> because WinForms has one window type.</item>
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>BorderLayout(0,0)</c> → docking (the list's scroll pane fills, the message
/// docks top, the confirm panel docks bottom).</item>
/// <item><c>JList&lt;String&gt;</c> → <see cref="ListBox"/>. <c>setListData</c> → filling <see cref="ListBox.Items"/> in
/// <see cref="ListControl"/> order; <c>setSelectionMode(MULTIPLE_INTERVAL_SELECTION)</c> →
/// <see cref="SelectionMode.MultiExtended"/> (the WinForms mode that allows several non-contiguous rows, the same user
/// gesture); <c>getSelectedIndices</c> → <see cref="ListBox.SelectedIndices"/> and <c>setSelectedIndices</c> → the
/// per-index <see cref="ListBox.SetSelected"/> loop.</item>
/// <item><c>JEditorPane</c> (content type <c>text/html</c>) → <see cref="CTextPane"/>: the port's styled-text control (it
/// wraps a <see cref="RichTextBox"/> and keeps the content-type flag, as documented in <see cref="CTextPane"/>);
/// <c>setEditable(false)</c> → <see cref="CTextPane.SetEditable"/>, <c>setText</c> →
/// <see cref="CTextPane.SetText"/>.</item>
/// <item><c>setFocusable(true)</c> → <see cref="Control.TabStop"/>; <c>setBackground</c> → <see cref="Control.BackColor"/>.
/// Java sets white first and then the panel's background; the port keeps both assignments in the same order.</item>
/// <item><c>implements ActionListener</c> → <see cref="ActionPerformed"/> with the port's handler signature
/// (<c>actionCommand</c> + <c>source</c>); the listener is registered with
/// <see cref="ConfirmPanel.AddActionListener"/> and the two buttons are wired with
/// <see cref="ConfirmPanel.WireButton"/> (the call the Java <c>addActionListener(this)</c> implied for them).</item>
/// <item><c>showDialog()</c> → <see cref="ShowDialog"/> (the override of the controller's abstract hook); the Java
/// <c>AEnv.showCenterScreen</c> becomes <see cref="AEnv.ShowCenterScreen"/>, which shows the form modeless — a caller that
/// must block uses <see cref="Form.ShowDialog"/>.</item>
/// <item>The Java fields are assigned in <c>initComponents</c> (called from <c>showDialog</c>), so the port initialises
/// them to <see langword="null"/>-forgiving defaults until that method runs — the same lifecycle, expressed so the nullable
/// analysis stays clean.</item>
/// <item><c>mainDialog.dispose()</c> → <see cref="Form.Dispose()"/>, unchanged.</item>
/// </list>
/// </remarks>
public class DeleteSelection : DeleteSelectionController
{
    /// <summary>Main dialog (Java <c>mainDialog</c>).</summary>
    private readonly CDialog mainDialog;

    /// <summary>Main panel (Java <c>mainPanel</c>; created in <see cref="InitComponents"/>).</summary>
    private CPanel mainPanel = null!;

    /// <summary>Confirm panel (Java <c>confirmPanel</c>; created in <see cref="InitComponents"/>).</summary>
    private ConfirmPanel confirmPanel = null!;

    /// <summary>The selectable rows (Java <c>list</c>; created in <see cref="InitComponents"/>).</summary>
    private ListBox list = null!;

    /// <summary>
    /// Constructor with a default selection (Java <c>DeleteSelection(Frame, GridTab, List&lt;Integer&gt;)</c>).
    /// </summary>
    /// <param name="owner">the owner window, or <see langword="null"/>.</param>
    /// <param name="tab">the current tab.</param>
    /// <param name="defaultSelection">the rows to preselect, or <see langword="null"/> for the whole tab.</param>
    public DeleteSelection(Form? owner, GridTab tab, IList<int>? defaultSelection)
        : base(tab, defaultSelection)
    {
        mainDialog = new CDialog(owner, Msg.GetMsg(Env.GetCtx(), "DeleteSelection"), true);
    }

    /// <summary>
    /// Constructor without a default selection (Java <c>DeleteSelection(Frame, GridTab)</c>).
    /// </summary>
    /// <param name="owner">the owner window, or <see langword="null"/>.</param>
    /// <param name="tab">the current tab.</param>
    public DeleteSelection(Form? owner, GridTab tab)
        : this(owner, tab, null)
    {
    }

    /// <summary>Initialises the controls (Java <c>initComponents</c>).</summary>
    private void InitComponents()
    {
        mainPanel = new CPanel();
        confirmPanel = new ConfirmPanel(true);
        mainDialog.Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;
        //	Add Components.
        list = new ListBox();
        var scrollPane = new CScrollPane(list);
        //	Java: the JList fills the scroll pane's viewport.
        list.Dock = DockStyle.Fill;
        //	FR [ 2877111 ].
        list.Items.Clear();
        list.Items.AddRange(GetData().Cast<object>().ToArray());
        list.SelectionMode = SelectionMode.MultiExtended;
        var message = new CTextPane();
        //	Description.
        message.SetContentType("text/html");
        message.SetEditable(false);
        message.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        message.TabStop = true;
        //	Java: message.setBackground(mainPanel.getBackground()) — the L&F panel background. The ported CPanel is transparent
        //	until a background is set, so the form background colour is used (a RichTextBox rejects Color.Transparent).
        message.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFormBackground();
        message.SetText(Msg.GetMsg(Env.GetCtx(), "DeleteSelectionDescription"));
        //	Java (DeleteSelection.java:97-99): mainPanel BorderLayout(0,0) — message NORTH, scroll pane CENTER, confirm SOUTH.
        var mainLayout = new Compiere.Swing.Layout.BorderLayout(0, 0);
        mainPanel.SetLayout(mainLayout);
        mainLayout.Add(mainPanel, message, Compiere.Swing.Layout.BorderLayout.NORTH);
        mainLayout.Add(mainPanel, scrollPane, Compiere.Swing.Layout.BorderLayout.CENTER);
        mainLayout.Add(mainPanel, confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        //	Default Selected.
        if (IsDefaultSelected() && GetSelection() is { } selection)
        {
            foreach (var index in selection)
            {
                if (index >= 0 && index < list.Items.Count)
                {
                    list.SetSelected(index, true);
                }
            }
        }
    }

    /// <summary>
    /// Handles OK (returns the selection) and Cancel (returns nothing) (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (ignored: Java compares the event source).</param>
    /// <param name="source">the control that raised the event.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = actionCommand;
        if (ReferenceEquals(source, confirmPanel.GetCancelButton()))
        {
            mainDialog.Dispose();
        }
        else if (ReferenceEquals(source, confirmPanel.GetOKButton()))
        {
            SetIsOkPressed(true);
            SetSelection(list.SelectedIndices.Cast<int>().ToArray());
            mainDialog.Dispose();
        }
    }

    /// <summary>Shows the dialog (Java <c>showDialog</c>).</summary>
    public override void ShowDialog()
    {
        InitComponents();
        AEnv.ShowCenterScreen(mainDialog);
    }
}
