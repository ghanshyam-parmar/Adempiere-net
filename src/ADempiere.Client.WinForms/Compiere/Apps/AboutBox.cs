using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// About dialog: the product logo, heading, version, copyright, URL and the runtime information text. Port of
/// <c>org.compiere.apps.AboutBox</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JLabel</c> → <see cref="CLabel"/>; <c>CTextArea</c> → the ported <see cref="CTextArea"/>;
/// <c>JFrame</c> parent → <see cref="Form"/>; <c>BorderLayout</c>/<c>GridLayout</c> → WinForms docking and a
/// <see cref="TableLayoutPanel"/> with the same 1×4 header grid.</item>
/// <item><c>Adempiere.getImageIconLogo()</c> → <see cref="Compiere.Adempiere.GetImageIconLogo"/>, which returns the logo PNG
/// bytes in the port, converted to an <see cref="Image"/> here (with the 5 pt border Java adds via
/// <c>setPreferredSize(d + 10)</c> reproduced as a padded panel size).</item>
/// <item><c>Adempiere.getVersion()/COPYRIGHT/getURL()/getSubtitle()</c> → the ported
/// <see cref="Compiere.Adempiere.GetVersion"/>/<see cref="Compiere.Adempiere.COPYRIGHT"/>/
/// <see cref="Compiere.Adempiere.GetURL"/>/<see cref="Compiere.Adempiere.GetSubtitle"/>.</item>
/// <item><c>CLogMgt.getInfo(null)</c> is not part of the ported <see cref="CLogMgt"/> (which exposes the level and the sink
/// only), so the information area shows <see cref="Compiere.Adempiere.GetSummary"/> — the same environment/version block the
/// Java log-info header starts with. This is the one documented content substitution of this dialog.</item>
/// <item><c>SwingConstants.CENTER</c>/<c>setHorizontalTextPosition</c> → <see cref="Label.TextAlign"/> and
/// <see cref="Label.ImageAlign"/>; fonts → <see cref="Font"/>; <c>setResizable(false)</c> →
/// <see cref="Form.FormBorderStyle"/> fixed.</item>
/// <item><c>AEnv.positionCenterWindow(parent, this)</c> is not in the ported <c>AEnv</c>; the dialog is centred with
/// <see cref="AEnv.PositionCenterScreen"/> (screen-centred, the ported helper).</item>
/// <item><c>ConfirmPanel(false)</c> (OK only) → <see cref="ConfirmPanel(bool)"/> with <c>false</c>;
/// <c>actionPerformed(A_OK)</c> → <see cref="ActionPerformed"/><c>(string, Control?)</c>.</item>
/// </list>
/// <para>All Java members are ported: <see cref="SerialVersionUid"/>, the constructor, <c>panel</c>, <c>mainPanel</c>,
/// <c>imageControl</c>, <c>labelHeading</c>, <c>labelVersion</c>, <c>labelCopyright</c>, <c>labelDescription</c>,
/// <c>northPanel</c>, <c>headerPanel</c>, <c>infoArea</c>, <c>confirmPanel</c>, <c>jbInit</c> and
/// <c>actionPerformed</c>.</para>
/// </remarks>
public sealed class AboutBox : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -5126987147443121045L;

    private readonly CPanel m_panel = new();
    private readonly CPanel m_mainPanel = new();
    private readonly CLabel m_imageControl = new();
    private readonly CLabel m_labelHeading = new();
    private readonly CLabel m_labelVersion = new();
    private readonly CLabel m_labelCopyright = new();
    private readonly CLabel m_labelDescription = new();
    private readonly CPanel m_northPanel = new();
    private readonly CPanel m_headerPanel = new();
    private readonly CTextArea m_infoArea = new();
    private readonly ConfirmPanel m_confirmPanel = new(false);

    /// <summary>Creates the modal about dialog (Java <c>AboutBox(JFrame)</c>).</summary>
    /// <param name="parent">the parent form.</param>
    public AboutBox(Form? parent)
        : base(parent, true)
    {
        try
        {
            InitComponents();
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }

        m_labelVersion.Text = global::Compiere.Adempiere.GetVersion();
        m_labelCopyright.Text = global::Compiere.Adempiere.COPYRIGHT;
        //	Java: CLogMgt.getInfo(null).toString() — the ported CLogMgt has no info block; the product summary is shown.
        m_infoArea.SetText(global::Compiere.Adempiere.GetSummary());

        //	Create the 5 pt border.
        var size = m_imageControl.PreferredSize;
        m_imageControl.MinimumSize = new Size(size.Width + 10, size.Height + 10);

        AEnv.PositionCenterScreen(this);
    }

    /// <summary>Builds the dialog (Java <c>jbInit</c>).</summary>
    private void InitComponents()
    {
        Text = Msg.Translate(Env.GetCtx(), "About");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        m_labelHeading.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        m_labelHeading.TextAlign = ContentAlignment.MiddleCenter;
        m_labelHeading.Text = " Smart ERP & CRM Business Solution ";

        m_labelVersion.TextAlign = ContentAlignment.MiddleCenter;
        m_labelVersion.Text = ".";
        m_labelCopyright.TextAlign = ContentAlignment.MiddleCenter;
        m_labelCopyright.Text = ".";
        m_labelDescription.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        m_labelDescription.TextAlign = ContentAlignment.MiddleCenter;
        m_labelDescription.Text = global::Compiere.Adempiere.GetURL();

        m_imageControl.Font = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();
        m_imageControl.ForeColor = global::Adempiere.Plaf.AdempierePLAF.GetTextColor_Label();
        m_imageControl.TextAlign = ContentAlignment.MiddleCenter;
        m_imageControl.ImageAlign = ContentAlignment.MiddleCenter;
        var logoBytes = global::Compiere.Adempiere.GetImageIconLogo();
        if (logoBytes is not null)
        {
            using var stream = new MemoryStream(logoBytes);
            using var bitmap = new Bitmap(stream);
            m_imageControl.Image = new Bitmap(bitmap);
        }

        m_imageControl.Text = global::Compiere.Adempiere.GetSubtitle();

        //	Java (AboutBox.java:126-152): three BorderLayouts with hgap/vgap 10 and a 1x4 GridLayout for the header labels.
        var panelLayout = new Compiere.Swing.Layout.BorderLayout(10, 10);
        var mainLayout = new Compiere.Swing.Layout.BorderLayout(10, 10);
        var northLayout = new Compiere.Swing.Layout.BorderLayout(10, 10);
        var headerLayout = new Compiere.Swing.Layout.GridLayout(4, 1);

        m_infoArea.SetReadWrite(false);
        m_panel.SetLayout(panelLayout);
        m_mainPanel.SetLayout(mainLayout);
        m_northPanel.SetLayout(northLayout);
        m_headerPanel.SetLayout(headerLayout);

        //	this.getContentPane().add(panel, null)
        Controls.Add(m_panel);
        m_panel.Dock = DockStyle.Fill;
        //	panel.add(northPanel, NORTH); panel.add(mainPanel, CENTER)
        panelLayout.Add(m_panel, m_northPanel, Compiere.Swing.Layout.BorderLayout.NORTH);
        panelLayout.Add(m_panel, m_mainPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        //	northPanel.add(imageControl, WEST); northPanel.add(headerPanel, CENTER)
        northLayout.Add(m_northPanel, m_imageControl, Compiere.Swing.Layout.BorderLayout.WEST);
        northLayout.Add(m_northPanel, m_headerPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        //	headerPanel.add(labelHeading/copyright/version/description, null) — the GridLayout fills 4 rows in add order.
        headerLayout.Add(m_headerPanel, m_labelHeading);
        headerLayout.Add(m_headerPanel, m_labelCopyright);
        headerLayout.Add(m_headerPanel, m_labelVersion);
        headerLayout.Add(m_headerPanel, m_labelDescription);
        //	mainPanel.add(infoArea, CENTER); mainPanel.add(confirmPanel, SOUTH)
        mainLayout.Add(m_mainPanel, m_infoArea, Compiere.Swing.Layout.BorderLayout.CENTER);
        mainLayout.Add(m_mainPanel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);

        m_confirmPanel.AddActionListener(ActionPerformed);

        //	Java's caller packs the dialog (AEnv.positionCenterWindow → pack); the packed size is taken as a floor so the dialog
        //	cannot collapse when a WinForms control reports no preferred size.
        Pack();
        ClientSize = new Size(Math.Max(ClientSize.Width, 480), Math.Max(ClientSize.Height, 340));
        MinimumSize = Size;
    }

    /// <summary>Closes the dialog on OK (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised it.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand == ConfirmPanel.A_OK)
        {
            Dispose();
        }
    }
}
