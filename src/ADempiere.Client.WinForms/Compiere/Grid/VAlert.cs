using Compiere.Apps;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Alert/note display: a read-only HTML text pane with an OK button, shown on top of the window. Port of
/// <c>org.compiere.grid.VAlert</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c> and implements <c>ActionListener</c>; the port derives from <see cref="CDialog"/> and
/// keeps the same layout and action contract.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="Form"/>/<see cref="CDialog"/>; <c>Frame</c> → <see cref="Form"/>.
/// Java's non-modal dialog is created with <c>modal = false</c>, exactly as here.</item>
/// <item><c>getContentPane().add(component)</c> → <see cref="Control.Controls"/>; the Swing content pane <i>is</i> the
/// WinForms form, so the indirection disappears.</item>
/// <item><c>BorderLayout</c> (<c>panelLayout</c>, CENTER/SOUTH) → <see cref="Control.Dock"/>: the text panel fills the
/// dialog and the confirm panel docks to the bottom. Java's <c>panelLayout</c> field therefore has no port counterpart.</item>
/// <item><c>setPreferredSize(new Dimension(350,300))</c> → <see cref="Control.MinimumSize"/> (the size the pack step
/// needed) plus an explicit <see cref="Form.ClientSize"/>, because WinForms has no preferred-size layout pass; <c>pack()</c>
/// → <see cref="Control.PerformLayout"/>.</item>
/// <item><c>setMargin(new Insets(2,2,2,2))</c> → <see cref="CTextPane.SetMargin"/> with a <see cref="Padding"/>
/// (<c>Insets</c> → <see cref="Padding"/>).</item>
/// <item><c>setAlwaysOnTop(true)</c> → <see cref="Form.TopMost"/>.</item>
/// <item><c>setDefaultCloseOperation(JDialog.DISPOSE_ON_CLOSE)</c> has no counterpart to set: a WinForms form shown with
/// <see cref="Form.ShowDialog"/> is disposed when it closes (see <see cref="CDialog"/>).</item>
/// <item><c>ActionListener</c> → the port's <see cref="AppsAction.ActionListenerHandler"/> signature
/// (<see cref="ActionPerformed"/>) registered on the confirm panel, plus
/// <see cref="ConfirmPanel.WireButton"/> for the OK button, exactly as the other ported dialogs do.</item>
/// <item><c>requestFocusInWindow</c> → <see cref="Control.Focus"/> (the boolean result is discarded).</item>
/// <item><c>CTextPane</c> renders <c>text/html</c> in Swing; the ported <see cref="CTextPane"/> hosts a rich text box and
/// delivers the text as plain text (its documented gap), so the alert text is shown without HTML markup rendering.</item>
/// </list>
/// </remarks>
public class VAlert : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2406580979448574335L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VAlert));

    /// <summary>The content panel (Java <c>panel</c>).</summary>
    private readonly CPanel panel = new();

    /// <summary>The text pane (Java <c>textPane</c>).</summary>
    private readonly CTextPane textPane = new();

    /// <summary>The confirm panel with the OK button only (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(false);

    /// <summary>
    /// Creates the alert dialog (Java <c>VAlert(Frame frame)</c>). The dialog is not shown: the caller displays it, as
    /// <c>GridController</c> did with <c>AEnv.showCenterScreen</c>.
    /// </summary>
    /// <param name="frame">the parent frame.</param>
    public VAlert(Form? frame)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "Note"), false)
    {
        try
        {
            JbInit();
            //	Java: setAlwaysOnTop(true).
            TopMost = true;
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "Editor", ex);
        }
    }

    /// <summary>Static layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        //	Center: the read-only text pane with its 2-pixel margin.
        textPane.MinimumSize = new Size(350, 300);  //	Java: new Dimension(350, 300)
        textPane.SetReadWrite(false);
        textPane.SetMargin(new Padding(2));
        textPane.Dock = DockStyle.Fill;
        panel.Dock = DockStyle.Fill;
        panel.Controls.Add(textPane);
        Controls.Add(panel);

        //	South: the confirm panel.
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        Controls.Add(confirmPanel);

        //	Java: pack() — size the dialog to the pane's preferred size plus the button bar.
        ClientSize = new Size(
            textPane.MinimumSize.Width + panel.Padding.Horizontal + textPane.Margin.Horizontal,
            textPane.MinimumSize.Height + panel.Padding.Vertical + textPane.Margin.Vertical + confirmPanel.Height);
        PerformLayout();

        //	Java: confirmPanel.getOKButton().requestFocusInWindow().
        _ = confirmPanel.GetOKButton().Focus();
    }

    /// <summary>
    /// Sets the alert text (Java <c>setText(String)</c>).
    /// </summary>
    /// <param name="text">the text.</param>
    public void SetText(string? text) => textPane.SetText(text);

    /// <summary>
    /// Handles the confirm panel: OK disposes the dialog (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the button that raised it.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            Dispose();
        }
    }
}
