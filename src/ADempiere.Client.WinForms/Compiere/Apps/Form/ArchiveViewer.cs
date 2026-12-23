using Adempiere.Pdf.Viewer;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Archive viewer form: the query tab (report/process, business partner, table, name/description/help, creator and dates)
/// and the result tab (PDF preview plus the archive attributes, navigation and the update action). Port of
/// <c>org.compiere.apps.form.ArchiveViewer</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Archive"/> and implements <c>FormPanel</c>, <c>ActionListener</c> and
/// <c>VetoableChangeListener</c>; the port extends <see cref="Archive"/>, implements <see cref="FormPanel"/> and
/// <see cref="IVetoableChangeListener"/> and maps the actions to <see cref="ActionPerformed(string, Control?)"/> and
/// <see cref="VetoableChange"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JSplitPane(HORIZONTAL_SPLIT)</c> → <see cref="SplitContainer"/> with
/// <see cref="SplitContainer.Orientation"/> <see cref="Orientation.Vertical"/> (an unstacked, left/right split); the Java
/// <c>setLeftComponent</c>/<c>setRightComponent</c> pair becomes <see cref="SplitContainer.Panel1"/>/
/// <see cref="SplitContainer.Panel2"/>.</item>
/// <item><c>PDFViewerBean</c> → the ported <see cref="PDFViewerBean"/> (it is a <see cref="CPanel"/>, so it is added to
/// the split panel directly); <c>loadPDF(InputStream)</c>/<c>clearDocument</c>/<c>setScale</c> are the ported
/// <see cref="PDFViewerBean.LoadPDF(Stream)"/>/<see cref="PDFViewerBean.ClearDocument"/>/<see cref="PDFViewerBean.SetScale"/>.</item>
/// <item><c>CTabbedPane.add(component, title)</c> → <see cref="CTabbedPane.InsertTab(string,Image,Control,string,int)"/>;
/// <c>getSelectedIndex</c>/<c>setSelectedIndex</c> → <see cref="TabControl.SelectedIndex"/>.</item>
/// <item><c>GridBagLayout</c>/<c>Insets</c> → the ported <see cref="TableLayoutPanel"/> based grids (<see cref="AddField"/>)
/// with the same 3-column coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>JCheckBox</c> → <see cref="CCheckBox"/> (<c>isSelected</c>/<c>setSelected</c> →
/// <see cref="CheckBox.Checked"/>); <c>JTextField</c> → <see cref="CTextField"/>; <c>JLabel</c> →
/// <see cref="CLabel"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JComboBox</c> → <see cref="CComboBox"/>.</item>
/// <item><c>setHorizontalAlignment(CLabel.CENTER)</c> → <see cref="Label.TextAlign"/> with
/// <see cref="ContentAlignment.MiddleCenter"/>; <c>setFontBold(true)</c> → <see cref="CLabel.SetFontBold"/>.</item>
/// <item><c>Env.getImageIcon("wfBack24.gif")</c>/<c>("wfNext24.gif")</c> → <see cref="AIcon"/> glyphs
/// (<see cref="AIcon.Previous"/>/<see cref="AIcon.Next"/>): the port ships no GIF icon set, and the two arrows are the
/// same navigation icons. <c>m_frame.setIconImage(Env.getImage("Archive16.gif"))</c> is left out, exactly as the ported
/// <c>AcctViewer</c> documents for the missing GIF set.</item>
/// <item><c>VString</c>/<c>VText</c> vetoable listeners → <see cref="VString.AddVetoableChangeListener"/>/
/// <see cref="VText.AddVetoableChangeListener"/> with <see cref="VetoableChange"/>; <c>setReadWrite(false)</c> →
/// <see cref="VEditor.SetReadWrite"/>.</item>
/// <item>Java's private <c>cmd_query()</c> (no arguments) is ported as <see cref="QueryArchives"/>: a method with that
/// name but another signature would hide the inherited <see cref="Archive.CmdQuery"/> for simple-name lookup in C#.</item>
/// <item><c>viewEnterPanel.setPreferredSize(new Dimension(220,500))</c> has no counterpart on the ported
/// <see cref="CPanel"/>; the right split panel keeps the same 220-pixel share through
/// <see cref="SplitContainer.Panel2MinSize"/> and <see cref="SplitContainer.FixedPanel"/>.</item>
/// </list>
/// <para>The class has no constant beyond the Java <c>serialVersionUID</c> and no nested type.</para>
/// </remarks>
public class ArchiveViewer : Archive, FormPanel, IVetoableChangeListener
{
    /// <summary>The tabbed pane with the query and the result tab (Java <c>panel</c>).</summary>
    private readonly CTabbedPane m_panel = new();

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The query tab (Java <c>queryPanel</c>).</summary>
    private readonly CPanel m_queryPanel = new();

    /// <summary>The query grid (Java <c>queryPanel</c>'s <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_queryLayout = new();

    /// <summary>The report check box (Java <c>reportField</c>).</summary>
    private readonly CCheckBox m_reportField = new(Msg.Translate(Env.GetCtx(), "IsReport"));

    /// <summary>The process label (Java <c>processLabel</c>).</summary>
    private readonly CLabel m_processLabel = new(Msg.Translate(Env.GetCtx(), "AD_Process_ID"));

    /// <summary>The process combo (Java <c>processField</c>).</summary>
    private CComboBox? m_processField;

    /// <summary>The table label (Java <c>tableLabel</c>).</summary>
    private readonly CLabel m_tableLabel = new(Msg.Translate(Env.GetCtx(), "AD_Table_ID"));

    /// <summary>The table combo (Java <c>tableField</c>).</summary>
    private CComboBox? m_tableField;

    /// <summary>The business partner label (Java <c>bPartnerLabel</c>).</summary>
    private readonly CLabel m_bPartnerLabel = new(Msg.Translate(Env.GetCtx(), "C_BPartner_ID"));

    /// <summary>The business partner lookup (Java <c>bPartnerField</c>).</summary>
    private VLookup? m_bPartnerField;

    /// <summary>The name label of the query (Java <c>nameQLabel</c>).</summary>
    private readonly CLabel m_nameQLabel = new(Msg.Translate(Env.GetCtx(), "Name"));

    /// <summary>The name field of the query (Java <c>nameQField</c>).</summary>
    private readonly CTextField m_nameQField = new(15);

    /// <summary>The description label of the query (Java <c>descriptionQLabel</c>).</summary>
    private readonly CLabel m_descriptionQLabel = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>The description field of the query (Java <c>descriptionQField</c>).</summary>
    private readonly CTextField m_descriptionQField = new(15);

    /// <summary>The help label of the query (Java <c>helpQLabel</c>).</summary>
    private readonly CLabel m_helpQLabel = new(Msg.Translate(Env.GetCtx(), "Help"));

    /// <summary>The help field of the query (Java <c>helpQField</c>).</summary>
    private readonly CTextField m_helpQField = new(15);

    /// <summary>The creator label of the query (Java <c>createdByQLabel</c>).</summary>
    private readonly CLabel m_createdByQLabel = new(Msg.Translate(Env.GetCtx(), "CreatedBy"));

    /// <summary>The creator combo of the query (Java <c>createdByQField</c>).</summary>
    private CComboBox? m_createdByQField;

    /// <summary>The created label of the query (Java <c>createdQLabel</c>).</summary>
    private readonly CLabel m_createdQLabel = new(Msg.Translate(Env.GetCtx(), "Created"));

    /// <summary>The created-from date of the query (Java <c>createdQFrom</c>).</summary>
    private readonly VDate m_createdQFrom = new();

    /// <summary>The created-to date of the query (Java <c>createdQTo</c>).</summary>
    private readonly VDate m_createdQTo = new();

    /// <summary>The result tab (Java <c>viewPanel</c>).</summary>
    private readonly CPanel m_viewPanel = new();

    /// <summary>The PDF/attribute split (Java <c>viewPanelSplit</c>).</summary>
    private readonly SplitContainer m_viewPanelSplit = new();

    /// <summary>The PDF viewer (Java <c>pdfViewer</c>).</summary>
    private readonly PDFViewerBean m_pdfViewer = new();

    /// <summary>The attribute panel of the result tab (Java <c>viewEnterPanel</c>).</summary>
    private readonly CPanel m_viewEnterPanel = new();

    /// <summary>The attribute grid of the result tab (Java <c>viewEnterPanel</c>'s <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_viewEnterLayout = new();

    /// <summary>The previous button (Java <c>bBack</c>).</summary>
    private readonly CButton m_bBack = new(AIcon.GetIcon(AIcon.Previous, AIcon.LargeIconSize));

    /// <summary>The next button (Java <c>bNext</c>).</summary>
    private readonly CButton m_bNext = new(AIcon.GetIcon(AIcon.Next, AIcon.LargeIconSize));

    /// <summary>The position info label (Java <c>positionInfo</c>).</summary>
    private readonly CLabel m_positionInfo = new(".");

    /// <summary>The creator label of the result tab (Java <c>createdByLabel</c>).</summary>
    private readonly CLabel m_createdByLabel = new(Msg.Translate(Env.GetCtx(), "CreatedBy"));

    /// <summary>The creator field of the result tab (Java <c>createdByField</c>).</summary>
    private readonly CTextField m_createdByField = new(20);

    /// <summary>The created field of the result tab (Java <c>createdField</c>).</summary>
    private readonly VDate m_createdField = new();

    /// <summary>The name label of the result tab (Java <c>nameLabel</c>).</summary>
    private readonly CLabel m_nameLabel = new(Msg.Translate(Env.GetCtx(), "Name"));

    /// <summary>The name field of the result tab (Java <c>nameField</c>).</summary>
    private readonly VString m_nameField = new("Name", true, false, true, 20, 60, null, null);

    /// <summary>The description label of the result tab (Java <c>descriptionLabel</c>).</summary>
    private readonly CLabel m_descriptionLabel = new(Msg.Translate(Env.GetCtx(), "Description"));

    /// <summary>The description field of the result tab (Java <c>descriptionField</c>).</summary>
    private readonly VText m_descriptionField = new("Description", false, false, true, 20, 255);

    /// <summary>The help label of the result tab (Java <c>helpLabel</c>).</summary>
    private readonly CLabel m_helpLabel = new(Msg.Translate(Env.GetCtx(), "Help"));

    /// <summary>The help field of the result tab (Java <c>helpField</c>).</summary>
    private readonly VText m_helpField = new("Help", false, false, true, 20, 2000);

    /// <summary>The update button (Java <c>updateArchive</c>).</summary>
    private readonly CButton m_updateArchive = ConfirmPanel.CreateOKButton(Msg.GetMsg(Env.GetCtx(), "Update"));

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        log.Info(string.Empty);
        this.WindowNo = WindowNo;
        m_frame = frame;
        try
        {
            DynInit();
            JbInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                content.Controls.Add(m_panel);
                content.Controls.Add(m_confirmPanel);
            }

            //	Java: m_frame.setIconImage(Env.getImage("Archive16.gif")) — the port ships no GIF icon set.
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "init", e);
        }
    }

    /// <summary>
    /// Dynamic initialisation: the three combo contents and the business partner lookup (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        m_processField = new CComboBox(GetProcessData());
        m_tableField = new CComboBox(GetTableData());
        m_createdByQField = new CComboBox(GetUserData());
        //
        m_bPartnerField = VLookup.CreateBPartner(WindowNo);
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>): query tab, result tab and listeners.
    /// </summary>
    private void JbInit()
    {
        m_panel.Dock = DockStyle.Fill;
        m_confirmPanel.Dock = DockStyle.Bottom;
        //
        //	Query tab: Java's GridBagConstraints grid, row by row.
        m_queryPanel.Dock = DockStyle.Fill;
        m_queryLayout.Dock = DockStyle.Fill;
        m_queryLayout.AutoSize = true;
        m_queryLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_queryLayout.ColumnCount = 3;
        m_queryLayout.RowCount = 9;
        for (var column = 0; column < 3; column++)
        {
            m_queryLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 9; row++)
        {
            m_queryLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        m_queryPanel.Controls.Add(m_queryLayout);
        m_reportField.CheckedChanged += (_, _) => ActionPerformed(string.Empty, m_reportField);
        AddField(m_queryLayout, m_reportField, 0, 0, 3);
        AddField(m_queryLayout, m_processLabel, 0, 1);
        AddField(m_queryLayout, m_processField, 1, 1, 2);
        AddField(m_queryLayout, m_bPartnerLabel, 0, 2);
        AddField(m_queryLayout, m_bPartnerField, 1, 2, 2);
        AddField(m_queryLayout, m_tableLabel, 0, 3);
        AddField(m_queryLayout, m_tableField, 1, 3, 2);
        AddField(m_queryLayout, m_nameQLabel, 0, 4);
        AddField(m_queryLayout, m_nameQField, 1, 4, 2);
        AddField(m_queryLayout, m_descriptionQLabel, 0, 5);
        AddField(m_queryLayout, m_descriptionQField, 1, 5, 2);
        AddField(m_queryLayout, m_helpQLabel, 0, 6);
        AddField(m_queryLayout, m_helpQField, 1, 6, 2);
        AddField(m_queryLayout, m_createdByQLabel, 0, 7);
        AddField(m_queryLayout, m_createdByQField, 1, 7, 2);
        AddField(m_queryLayout, m_createdQLabel, 0, 8);
        AddField(m_queryLayout, m_createdQFrom, 1, 8);
        AddField(m_queryLayout, m_createdQTo, 2, 8);
        m_panel.InsertTab(Msg.GetMsg(Env.GetCtx(), "ViewerQuery"), null, m_queryPanel, null, 0);
        //
        //	Result tab
        m_viewPanel.Dock = DockStyle.Fill;
        m_viewPanelSplit.Dock = DockStyle.Fill;
        m_viewPanelSplit.Orientation = Orientation.Vertical;
        //	Java: viewEnterPanel.setPreferredSize(new Dimension(220, 500)) — the right pane keeps the 220-pixel share.
        m_viewPanelSplit.FixedPanel = FixedPanel.Panel2;
        m_viewPanelSplit.Panel2MinSize = 220;
        m_viewPanelSplit.Panel1.Controls.Add(m_pdfViewer);
        m_pdfViewer.Dock = DockStyle.Fill;
        m_viewPanel.Controls.Add(m_viewPanelSplit);
        //
        m_bBack.Click += (_, _) => ActionPerformed(string.Empty, m_bBack);
        m_bNext.Click += (_, _) => ActionPerformed(string.Empty, m_bNext);
        m_positionInfo.SetFontBold(true);
        m_positionInfo.TextAlign = ContentAlignment.MiddleCenter;
        //
        m_viewEnterPanel.Dock = DockStyle.Fill;
        m_viewEnterLayout.Dock = DockStyle.Fill;
        m_viewEnterLayout.AutoSize = true;
        m_viewEnterLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_viewEnterLayout.ColumnCount = 3;
        m_viewEnterLayout.RowCount = 11;
        for (var column = 0; column < 3; column++)
        {
            m_viewEnterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 11; row++)
        {
            m_viewEnterLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        m_viewEnterPanel.Controls.Add(m_viewEnterLayout);
        m_viewPanelSplit.Panel2.Controls.Add(m_viewEnterPanel);
        //
        AddField(m_viewEnterLayout, m_bBack, 0, 0);
        AddField(m_viewEnterLayout, m_positionInfo, 1, 0);
        AddField(m_viewEnterLayout, m_bNext, 2, 0);
        AddField(m_viewEnterLayout, m_createdByLabel, 0, 1, 3);
        AddField(m_viewEnterLayout, m_createdByField, 0, 2, 3);
        AddField(m_viewEnterLayout, m_createdField, 0, 3, 3);
        AddField(m_viewEnterLayout, m_nameLabel, 0, 4, 3);
        AddField(m_viewEnterLayout, m_nameField, 0, 5, 3);
        AddField(m_viewEnterLayout, m_descriptionLabel, 0, 6, 3);
        AddField(m_viewEnterLayout, m_descriptionField, 0, 7, 3);
        AddField(m_viewEnterLayout, m_helpLabel, 0, 8, 3);
        AddField(m_viewEnterLayout, m_helpField, 0, 9, 3);
        AddField(m_viewEnterLayout, m_updateArchive, 0, 10, 3);
        //
        m_createdByField.SetReadWrite(false);
        m_createdField.SetReadWrite(false);
        m_nameField.AddVetoableChangeListener(this);
        m_descriptionField.AddVetoableChangeListener(this);
        m_helpField.AddVetoableChangeListener(this);
        m_updateArchive.Click += (_, _) => ActionPerformed(string.Empty, m_updateArchive);
        m_panel.InsertTab(Msg.GetMsg(Env.GetCtx(), "ViewerResult"), null, m_viewPanel, null, 1);
        //
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        UpdateQDisplay();
    }

    /// <summary>
    /// Adds a control to an attribute grid (port of the Java <c>panel.add(control, GridBagConstraints)</c> calls).
    /// </summary>
    /// <param name="layout">the grid.</param>
    /// <param name="control">the control, or <see langword="null"/>.</param>
    /// <param name="column">the column.</param>
    /// <param name="row">the row.</param>
    /// <param name="columnSpan">how many columns the control spans.</param>
    private static void AddField(TableLayoutPanel layout, Control? control, int column, int row, int columnSpan = 1)
    {
        if (control is null)
        {
            return;
        }

        var isLabel = control is CLabel;
        control.Anchor = isLabel ? AnchorStyles.Right : AnchorStyles.Left;
        control.Margin = new Padding(5, row == 0 ? 5 : 0, 5, 5);
        layout.Controls.Add(control, column, row);
        if (columnSpan > 1)
        {
            layout.SetColumnSpan(control, columnSpan);
        }
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>).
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
    /// Handles the form actions (Java <c>actionPerformed</c>): the source identifies the buttons, the action command the
    /// confirm panel.
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        log.Info(actionCommand);
        //
        if (source == m_updateArchive)
        {
            CmdUpdateArchive();
        }
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
        else if (actionCommand == ConfirmPanel.A_OK)
        {
            if (m_panel.SelectedIndex == 1)
            {
                Dispose();
            }
            else
            {
                QueryArchives();
            }
        }
        else if (source == m_reportField)
        {
            UpdateQDisplay();
        }
        else if (source == m_bBack)
        {
            UpdateVDisplay(false);
        }
        else if (source == m_bNext)
        {
            UpdateVDisplay(true);
        }
    }

    /// <summary>
    /// A field changed (Java <c>vetoableChange</c>): the update button becomes available when archives are shown.
    /// </summary>
    /// <param name="evt">the change event.</param>
    public void VetoableChange(PropertyChangeEvent evt)
    {
        _ = evt;
        if (Archives.Length > 0)
        {
            m_updateArchive.Enabled = true;
        }
    }

    /// <summary>
    /// Updates the query display: reports show the process, other documents the business partner (Java
    /// <c>updateQDisplay</c>).
    /// </summary>
    private void UpdateQDisplay()
    {
        var reports = m_reportField.Checked;
        log.Config("Reports=" + reports);
        //	Show
        m_processLabel.Visible = reports;
        if (m_processField is not null)
        {
            m_processField.Visible = reports;
        }

        //	Hide
        m_bPartnerLabel.Visible = !reports;
        if (m_bPartnerField is not null)
        {
            m_bPartnerField.Visible = !reports;
        }
    }

    /// <summary>
    /// Updates the result display: moves the position and shows the archive (Java <c>updateVDisplay</c>).
    /// </summary>
    /// <param name="next">whether to move to the next archive.</param>
    private void UpdateVDisplay(bool next)
    {
        if (next)
        {
            Index++;
        }
        else
        {
            Index--;
        }

        if (Index >= Archives.Length - 1)
        {
            Index = Archives.Length - 1;
        }

        if (Index < 0)
        {
            Index = 0;
        }

        m_bBack.Enabled = Index > 0;
        m_bNext.Enabled = Index < Archives.Length - 1;
        m_updateArchive.Enabled = false;
        //
        log.Info("Index=" + Index + ", Length=" + Archives.Length);
        if (Archives.Length == 0)
        {
            m_positionInfo.Text = "No Record Found";
            m_createdByField.Text = string.Empty;
            m_createdField.SetValue(null);
            m_nameField.Text = string.Empty;
            m_descriptionField.SetText(string.Empty);
            m_helpField.SetText(string.Empty);
            m_pdfViewer.ClearDocument();
            return;
        }

        //
        m_positionInfo.Text = (Index + 1) + " " + Msg.GetMsg(Env.GetCtx(), "of") + " " + Archives.Length;
        var ar = Archives[Index];
        m_createdByField.Text = ar.GetCreatedByName() ?? string.Empty;
        m_createdField.SetValue(ar.Created);
        m_nameField.Text = ar.Name ?? string.Empty;
        m_descriptionField.SetText(ar.Description ?? string.Empty);
        m_helpField.SetText(ar.Help ?? string.Empty);
        //
        try
        {
            var input = ar.GetInputStream();
#pragma warning disable CS0618	//	PDFViewerBean.SetScale is obsolete (the zoom belongs to the absent PDF viewer).
            m_pdfViewer.SetScale(m_reportField.Checked ? 50 : 75);
            if (input is not null)
            {
                m_pdfViewer.LoadPDF(input);
            }
            else
            {
                m_pdfViewer.ClearDocument();
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "pdf", e);
            m_pdfViewer.ClearDocument();
        }
    }

    /// <summary>
    /// Updates the archive attributes of the current archive (Java <c>cmd_updateArchive</c>).
    /// </summary>
    private void CmdUpdateArchive()
    {
        var ar = Archives[Index];
        var update = false;
        if (!IsSame(m_nameField.Text, ar.Name))
        {
            var newText = m_nameField.Text;
            if (!string.IsNullOrEmpty(newText))
            {
                ar.Name = newText;
                update = true;
            }
        }

        if (!IsSame(m_descriptionField.GetText(), ar.Description))
        {
            ar.Description = m_descriptionField.GetText();
            update = true;
        }

        if (!IsSame(m_helpField.GetText(), ar.Help))
        {
            ar.Help = m_helpField.GetText();
            update = true;
        }

        log.Info("Update=" + update);
        if (update)
        {
            ar.SaveEx();
        }

        //
        Index++;
        UpdateVDisplay(false);
    }

    /// <summary>
    /// Runs the query directly for a table/record (Java <c>query</c>).
    /// </summary>
    /// <param name="isReport">whether a report is shown.</param>
    /// <param name="AD_Table_ID">the table.</param>
    /// <param name="Record_ID">the record.</param>
    public void Query(bool isReport, int AD_Table_ID, int Record_ID)
    {
        log.Config("Report=" + isReport + ", AD_Table_ID=" + AD_Table_ID + ",Record_ID=" + Record_ID);
        m_reportField.Checked = isReport;
        this.AD_Table_ID = AD_Table_ID;
        this.Record_ID = Record_ID;
        QueryArchives();
    }

    /// <summary>
    /// Creates and runs the query and shows the result tab (Java <c>cmd_query</c>; see the type remarks for the name).
    /// </summary>
    private void QueryArchives()
    {
        var reports = m_reportField.Checked;
        var process = m_processField?.SelectedItem as KeyNamePair;
        var table = m_tableField?.SelectedItem as KeyNamePair;
        var C_BPartner_ID = m_bPartnerField?.GetValue() is { } bPartner
            ? Convert.ToInt32(bPartner, System.Globalization.CultureInfo.InvariantCulture)
            : (int?)null;
        var name = m_nameQField.Text;
        var description = m_descriptionQField.Text;
        var help = m_helpQField.Text;
        var createdBy = m_createdByQField?.SelectedItem as KeyNamePair;
        var createdFrom = m_createdQFrom.GetTimestamp();
        var createdTo = m_createdQTo.GetTimestamp();

        CmdQuery(reports, process, table, C_BPartner_ID, name, description, help,
            createdBy, createdFrom, createdTo);

        //	Display
        m_panel.SelectedIndex = 1;
        Index = 1;
        UpdateVDisplay(false);
    }

    /// <summary>The confirm-panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control.</param>
    private void OnActionPerformed(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);
}
