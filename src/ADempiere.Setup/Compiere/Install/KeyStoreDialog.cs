using Compiere.Apps;
using Compiere.Swing;
using Compiere.Swing.Layout;

namespace Compiere.Install;

/// <summary>
/// Key store dialog: collects the certificate subject (CN/OU/O/L/S/C) of the self-signed SSL certificate before
/// <see cref="KeyStoreMgt"/> creates it. Port of <c>org.compiere.install.KeyStoreDialog</c> (Java 213 lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>JFrame</c> → the ported <see cref="CDialog"/>/<see cref="Form"/>; the class extends
/// <see cref="CDialog"/> exactly as Java extends <c>org.compiere.swing.CDialog</c>.</item>
/// <item><c>JLabel</c>/<c>CLabel</c> → <see cref="CLabel"/>; <c>JTextField</c>/<c>CTextField</c> → <see cref="CTextField"/>;
/// <c>JButton</c>/<c>CButton</c> from <c>ConfirmPanel.createOKButton/createCancelButton</c> →
/// <see cref="ConfirmPanel.CreateOKButton(string?)"/>/<see cref="ConfirmPanel.CreateCancelButton(string?)"/> (the same
/// <see cref="CButton"/> the Java factory returned).</item>
/// <item><c>CPanel(new ALayout())</c> + <c>panel.add(component, ALayoutConstraint)</c> → the ported
/// <see cref="ALayout"/> engine registered on the <see cref="CPanel"/>: WinForms' <c>Controls.Add</c> has no constraint
/// argument, so <see cref="ALayout.AddLayoutComponent(Control, object?)"/> is called in Java's add order (the
/// <see langword="null"/> constraint keeps Java's "next column of the last row").</item>
/// <item><c>getContentPane().setLayout(new BorderLayout())</c> + <c>add(panel, CENTER)</c>/<c>add(confirmPanel, SOUTH)</c> →
/// <see cref="Control.Dock"/> (<see cref="DockStyle.Fill"/> for the subject grid, <see cref="DockStyle.Bottom"/> for the
/// confirm row), the port's documented BorderLayout mapping; the <c>FlowLayout(RIGHT)</c> of the confirm row is the ported
/// <see cref="FlowLayout"/> with the same <c>RIGHT</c> alignment and gaps.</item>
/// <item><c>Dimension(400,150)</c> on the subject panel → <see cref="Control.MinimumSize"/> (a WinForms preferred size is
/// read-only); the dialog client area is the panel's 400×150 plus the confirm row height, which is the size Java's
/// <c>pack()</c> produced inside <c>AEnv.showCenterWindow</c>.</item>
/// <item><c>AEnv.showCenterWindow(owner, this)</c> in the constructor → <see cref="Form.StartPosition"/>
/// <see cref="FormStartPosition.CenterParent"/>; a constructor cannot block, and the Java call was a blocking show, so the
/// caller (<see cref="KeyStoreMgt.GetDname"/>) shows the dialog with <see cref="Form.ShowDialog()"/> — the same convention
/// <c>ALogin</c> uses ("the caller shows the dialog"). The result is read back with <see cref="IsOK"/>.</item>
/// <item><c>ActionListener.actionPerformed</c> → <see cref="ActionPerformed(string, Control?)"/>, wired from the two
/// buttons' <see cref="Control.Click"/> events (WinForms events carry no action command, so the Java
/// <c>e.getSource() == bOK</c> test becomes the source identity test); <c>dispose()</c> → setting
/// <see cref="Form.DialogResult"/> and <see cref="Form.Close"/> (the form is disposed by <see cref="Form.ShowDialog()"/>).</item>
/// </list>
/// <para>Every Java member is ported: <see cref="SerialVersionUid"/>, the constructor, the six label/field pairs, the two
/// buttons, <see cref="m_ok"/>, <c>jbInit</c> (<see cref="JbInit"/>), <see cref="ActionPerformed(string, Control?)"/>,
/// <see cref="IsOK"/>, <see cref="SetValues"/> and the six getters. The Java label texts are kept verbatim, including the
/// <c>"(ON) Common Name"</c> typo of the Java source.</para>
/// </remarks>
public sealed class KeyStoreDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 6114800010246854563L;

    /// <summary>Width of the subject grid (Java <c>new Dimension(400, 150)</c>).</summary>
    private const int PanelWidth = 400;

    /// <summary>Height of the subject grid (Java <c>new Dimension(400, 150)</c>).</summary>
    private const int PanelHeight = 150;

    /// <summary>Common name label (Java <c>lCN</c>; the Java text keeps the "ON" typo).</summary>
    private readonly CLabel lCN = new("(ON) Common Name");

    /// <summary>Common name field (Java <c>fCN</c>).</summary>
    private readonly CTextField fCN = new(20);

    /// <summary>Organization unit label (Java <c>lOU</c>).</summary>
    private readonly CLabel lOU = new("(OU) Organization Unit");

    /// <summary>Organization unit field (Java <c>fOU</c>).</summary>
    private readonly CTextField fOU = new(20);

    /// <summary>Organization label (Java <c>lO</c>).</summary>
    private readonly CLabel lO = new("(O) Organization");

    /// <summary>Organization field (Java <c>fO</c>).</summary>
    private readonly CTextField fO = new(20);

    /// <summary>Locale/town label (Java <c>lL</c>).</summary>
    private readonly CLabel lL = new("(L) Locale/Town");

    /// <summary>Locale/town field (Java <c>fL</c>).</summary>
    private readonly CTextField fL = new(20);

    /// <summary>State label (Java <c>lS</c>).</summary>
    private readonly CLabel lS = new("(S) State");

    /// <summary>State field (Java <c>fS</c>).</summary>
    private readonly CTextField fS = new(20);

    /// <summary>Country label (Java <c>lC</c>).</summary>
    private readonly CLabel lC = new("(C) Country (2 Char)");

    /// <summary>Country field (Java <c>fC</c>, 2 columns).</summary>
    private readonly CTextField fC = new(2);

    /// <summary>OK button (Java <c>bOK</c>).</summary>
    private readonly CButton bOK = ConfirmPanel.CreateOKButton("OK");

    /// <summary>Cancel button (Java <c>bCancel</c>).</summary>
    private readonly CButton bCancel = ConfirmPanel.CreateCancelButton("Cancel");

    /// <summary>Whether OK was pressed (Java <c>m_ok</c>).</summary>
    private bool m_ok;

    /// <summary>
    /// Constructor (Java <c>KeyStoreDialog(JFrame owner, String cn, String ou, String o, String l, String s, String c)</c>):
    /// builds the dialog modal over its owner, fills the subject fields and centres itself over the owner. The caller shows it
    /// with <see cref="Form.ShowDialog()"/> (see the class remarks).
    /// </summary>
    /// <param name="owner">the owner frame, or <see langword="null"/>.</param>
    /// <param name="cn">common name.</param>
    /// <param name="ou">organization unit.</param>
    /// <param name="o">organization.</param>
    /// <param name="l">locale/town.</param>
    /// <param name="s">state.</param>
    /// <param name="c">country.</param>
    public KeyStoreDialog(Form? owner, string? cn, string? ou, string? o, string? l, string? s, string? c)
        : base(owner, true)	//	Java: super(owner, true) — modal
    {
        Text = "Key Store Dialog";
        //
        JbInit();
        SetValues(cn, ou, o, l, s, c);
        //
        //	Java: AEnv.showCenterWindow(owner, this) packed, centred over the owner and showed the dialog. The port centres over
        //	the owner with WinForms and the caller shows it with ShowDialog (see the class remarks).
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
    }	//	KeyStoreDialog

    /// <summary>
    /// Static layout (Java <c>jbInit()</c>): adds the six label/field pairs through the ported <see cref="ALayout"/>, the
    /// confirm row through the ported <see cref="FlowLayout"/>, and sizes the client area like Java's <c>pack()</c>.
    /// </summary>
    private void JbInit()
    {
        //	Java: CPanel panel = new CPanel(new ALayout()); panel.add(label, new ALayoutConstraint(row, 0)); panel.add(field, null);
        var layout = new ALayout();
        var panel = new CPanel(layout)
        {
            Name = "keyStorePanel",
        };
        AddToLayout(panel, layout, lCN, new ALayoutConstraint(0, 0));
        AddToLayout(panel, layout, fCN, null);
        AddToLayout(panel, layout, lOU, new ALayoutConstraint(1, 0));
        AddToLayout(panel, layout, fOU, null);
        AddToLayout(panel, layout, lO, new ALayoutConstraint(2, 0));
        AddToLayout(panel, layout, fO, null);
        AddToLayout(panel, layout, lL, new ALayoutConstraint(3, 0));
        AddToLayout(panel, layout, fL, null);
        AddToLayout(panel, layout, lS, new ALayoutConstraint(4, 0));
        AddToLayout(panel, layout, fS, null);
        AddToLayout(panel, layout, lC, new ALayoutConstraint(5, 0));
        AddToLayout(panel, layout, fC, null);
        //	Java: panel.setPreferredSize(new Dimension(400, 150)) — a WinForms preferred size is read-only; the minimum keeps the
        //	grid at the Java size and the client area below carries it.
        panel.MinimumSize = new Size(PanelWidth, PanelHeight);
        //
        //	Java: getContentPane().setLayout(new BorderLayout()); getContentPane().add(panel, BorderLayout.CENTER);
        Controls.Add(panel);
        panel.Dock = DockStyle.Fill;
        //
        //	Java: CPanel confirmPanel = new CPanel(new FlowLayout(FlowLayout.RIGHT)); confirmPanel.add(bCancel); confirmPanel.add(bOK);
        var confirmPanel = new CPanel
        {
            Name = "confirmPanel",
        };
        var confirmLayout = new FlowLayout(FlowLayout.RIGHT);
        confirmPanel.SetLayout(confirmLayout);
        confirmLayout.Add(confirmPanel, bCancel);
        confirmLayout.Add(confirmPanel, bOK);
        //	Java: getContentPane().add(confirmPanel, BorderLayout.SOUTH);
        confirmPanel.Dock = DockStyle.Bottom;
        Controls.Add(confirmPanel);
        //
        //	Java: bCancel.addActionListener(this); bOK.addActionListener(this).
        bCancel.Click += (_, _) => ActionPerformed(ConfirmPanel.A_CANCEL, bCancel);
        bOK.Click += (_, _) => ActionPerformed(ConfirmPanel.A_OK, bOK);
        //
        //	Java's pack() (inside AEnv.positionCenterWindow): the content is the 400x150 subject grid plus the confirm row.
        var confirmHeight = confirmPanel.GetPreferredSize(Size.Empty).Height;
        confirmPanel.Height = confirmHeight;
        ClientSize = new Size(PanelWidth, PanelHeight + confirmHeight);
    }	//	jbInit

    /// <summary>
    /// Adds a control to the Java-grid layout (WinForms' <c>Controls.Add</c> has no constraint argument, so the constraint is
    /// registered on the <see cref="ALayout"/> first and the control then added to the panel).
    /// </summary>
    /// <param name="panel">the subject panel.</param>
    /// <param name="layout">the layout engine registered on the panel.</param>
    /// <param name="control">the label or field.</param>
    /// <param name="constraint">the Java <see cref="ALayoutConstraint"/>, or <see langword="null"/> to append it to the last row.
    /// </param>
    private static void AddToLayout(CPanel panel, ALayout layout, Control control, ALayoutConstraint? constraint)
    {
        layout.AddLayoutComponent(control, constraint);
        panel.Controls.Add(control);
    }

    /// <summary>
    /// Action listener (Java <c>actionPerformed(ActionEvent)</c>): OK records the answer, then the dialog closes (Java
    /// <c>dispose()</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (unused: the Java listener compared the event source).</param>
    /// <param name="source">the control that raised the action.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = actionCommand;
        if (ReferenceEquals(source, bOK))
        {
            m_ok = true;
        }

        DialogResult = m_ok ? DialogResult.OK : DialogResult.Cancel;
        Close();
    }	//	actionPerformed

    /// <summary>
    /// OK pressed (Java <c>isOK()</c>).
    /// </summary>
    /// <returns><see langword="true"/> if OK was pressed.</returns>
    public bool IsOK() => m_ok;	//	isOK

    /// <summary>
    /// Sets the subject values (Java <c>setValues</c>); a <see langword="null"/> value clears the field, like
    /// <c>JTextComponent.setText(null)</c>.
    /// </summary>
    /// <param name="cn">common name.</param>
    /// <param name="ou">organization unit.</param>
    /// <param name="o">organization.</param>
    /// <param name="l">locale/town.</param>
    /// <param name="s">state.</param>
    /// <param name="c">country.</param>
    public void SetValues(string? cn, string? ou, string? o, string? l, string? s, string? c)
    {
        fCN.Text = cn ?? string.Empty;
        fOU.Text = ou ?? string.Empty;
        fO.Text = o ?? string.Empty;
        fL.Text = l ?? string.Empty;
        fS.Text = s ?? string.Empty;
        fC.Text = c ?? string.Empty;
    }	//	setValues

    /// <summary>Get CN (Java <c>getCN</c>).</summary>
    /// <returns>common name.</returns>
    public string GetCN() => fCN.Text;

    /// <summary>Get OU (Java <c>getOU</c>).</summary>
    /// <returns>organizational unit.</returns>
    public string GetOU() => fOU.Text;

    /// <summary>Get O (Java <c>getO</c>).</summary>
    /// <returns>organization.</returns>
    public string GetO() => fO.Text;

    /// <summary>Get L (Java <c>getL</c>).</summary>
    /// <returns>location/town.</returns>
    public string GetL() => fL.Text;

    /// <summary>Get S (Java <c>getS</c>).</summary>
    /// <returns>state.</returns>
    public string GetS() => fS.Text;

    /// <summary>Get C (Java <c>getC</c>).</summary>
    /// <returns>country.</returns>
    public string GetC() => fC.Text;
}	//	KeyStoreDialog
