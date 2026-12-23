using System.Globalization;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Plaf;
using Compiere.Print;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Initial-client-setup form: client/organisation/user names, currency, country, region, the optional accounting
/// dimensions and the natural-account file, then the <see cref="MSetup"/> batch. Port of
/// <c>org.compiere.apps.form.VSetup</c> (Java marks the class <c>@deprecated</c>; the port keeps it because the form is
/// still referenced from <c>AD_Form</c>).
/// </summary>
/// <remarks>
/// <para>Java extends <c>CPanel</c> and implements <c>FormPanel</c>, <c>ActionListener</c> and <c>Runnable</c>. The port
/// extends <see cref="CPanel"/>, implements <see cref="FormPanel"/> and keeps the batch in <see cref="Run"/>, which
/// <see cref="FormFrame.StartBatch"/> takes as its <see cref="Action"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JPanel</c> → <see cref="CPanel"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JTextField</c> →
/// <see cref="CTextField"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JCheckBox</c> → <see cref="CCheckBox"/>;
/// <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JScrollPane</c> → <see cref="CScrollPane"/>.</item>
/// <item><c>GridBagLayout</c>/<c>Insets</c> → a <see cref="TableLayoutPanel"/> with the same five-column,
/// twelve-row coordinates and <see cref="Control.Margin"/>.</item>
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>JFileChooser</c> → <see cref="OpenFileDialog"/> (title,
/// single selection and the same <see cref="ExtensionFileFilter"/> description as the Java choosable filter); Java's
/// <c>File.pathSeparator</c> when building the default <c>AccountingUS.csv</c> path is a Java bug and is reproduced, with
/// <see cref="Path.PathSeparator"/>.</item>
/// <item><c>java.util.Locale.getDefault()</c>/<c>Currency.getInstance(locale)</c> →
/// <see cref="CultureInfo.CurrentCulture"/> and its <see cref="RegionInfo.ISOCurrencySymbol"/>;
/// <c>locale.getCountry()</c> → <see cref="RegionInfo.TwoLetterISORegionName"/>. A culture without region information
/// leaves the currency/country selection alone, which is what Java's <c>currency == null</c> guard achieved.</item>
/// <item><c>DB.createStatement()</c>/<c>rs.getString(n)</c> → <see cref="DB.PrepareStatement(string,string?)"/> with
/// <c>using</c> and the 0-based <see cref="JdbcRead"/> accessors (the same substitution every ported form uses);
/// <c>DB.executeUpdate(sql, null)</c> → <see cref="DB.ExecuteUpdate(string,System.Collections.Generic.IReadOnlyList{object?},string,int)"/>
/// with the default (no-parameter, no-transaction) arguments, which is the same as Java's explicit <c>null</c>.</item>
/// <item>Java's four-argument <c>ADialog.error(WindowNo, parent, AD_Message, msg)</c> is not declared by the ported
/// <see cref="ADialog"/>; the private <see cref="Error"/> helper folds the detail into the translated text, as the ported
/// <c>AExport</c> does. The same helper pair serves <c>ADialog.info</c>.</item>
/// <item><c>setBackground(AdempierePLAF.getFieldBackground_Error()/Normal())</c> → <see cref="Control.BackColor"/> with
/// the ported <see cref="AdempierePLAF"/> colours.</item>
/// <item><c>frame.startBatch(this)</c> (Java's <c>Runnable</c>) → <see cref="FormFrame.StartBatch"/> with the
/// <see cref="Run"/> method; <c>getParent()</c> → <see cref="Control.FindForm"/>.</item>
/// <item>Java's <c>dispose()</c> becomes the explicit <see cref="FormPanel.Dispose"/> implementation (the class already
/// inherits <see cref="Component.Dispose()"/>), and the internal callers use the private <see cref="DisposeForm"/>.</item>
/// </list>
/// <para>The class has no constant beyond the Java <c>serialVersionUID</c> (not carried over: the port's classes are not
/// serialisable) and no nested type.</para>
/// </remarks>
public class VSetup : CPanel, FormPanel
{
    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The natural-account file (Java <c>m_file</c>).</summary>
    private FileInfo? m_file;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VSetup));

    /// <summary>The scroll pane around the centre panel (Java <c>centerPane</c>).</summary>
    private readonly CScrollPane m_centerPane = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>The centre panel (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>The centre grid (Java <c>centerLayout</c>, a <c>GridBagLayout</c>).</summary>
    private readonly TableLayoutPanel m_centerLayout = new();

    /// <summary>The client name label (Java <c>lClientName</c>).</summary>
    private readonly CLabel m_lClientName = new();

    /// <summary>The client name field (Java <c>fClientName</c>).</summary>
    private readonly CTextField m_fClientName = new();

    /// <summary>The organisation name label (Java <c>lOrgName</c>).</summary>
    private readonly CLabel m_lOrgName = new();

    /// <summary>The organisation name field (Java <c>fOrgName</c>).</summary>
    private readonly CTextField m_fOrgName = new();

    /// <summary>The organisation search key field (Java <c>fOrgValue</c>; never added to the layout in Java).</summary>
    private readonly CTextField m_fOrgValue = new();

    /// <summary>The currency label (Java <c>lCurrency</c>).</summary>
    private readonly CLabel m_lCurrency = new();

    /// <summary>The currency combo (Java <c>fCurrency</c>).</summary>
    private readonly CComboBox m_fCurrency = new();

    /// <summary>The client-user label (Java <c>lUserClient</c>).</summary>
    private readonly CLabel m_lUserClient = new();

    /// <summary>The client-user field (Java <c>fUserClient</c>).</summary>
    private readonly CTextField m_fUserClient = new();

    /// <summary>The organisation-user label (Java <c>lUserOrg</c>).</summary>
    private readonly CLabel m_lUserOrg = new();

    /// <summary>The organisation-user field (Java <c>fUserOrg</c>).</summary>
    private readonly CTextField m_fUserOrg = new();

    /// <summary>The project check box (Java <c>fProject</c>).</summary>
    private readonly CCheckBox m_fProject = new();

    /// <summary>The product check box (Java <c>fProduct</c>).</summary>
    private readonly CCheckBox m_fProduct = new();

    /// <summary>The business partner check box (Java <c>fBPartner</c>).</summary>
    private readonly CCheckBox m_fBPartner = new();

    /// <summary>The accounting-segments label (Java <c>lAccountSeg</c>).</summary>
    private readonly CLabel m_lAccountSeg = new();

    /// <summary>The campaign check box (Java <c>fMCampaign</c>).</summary>
    private readonly CCheckBox m_fMCampaign = new();

    /// <summary>The sales-region check box (Java <c>fSRegion</c>).</summary>
    private readonly CCheckBox m_fSRegion = new();

    /// <summary>The "load accounting values" button (Java <c>buttonLoadAcct</c>).</summary>
    private readonly CButton m_buttonLoadAcct = new();

    /// <summary>The country label (Java <c>lCountry</c>).</summary>
    private readonly CLabel m_lCountry = new();

    /// <summary>The city label (Java <c>lCity</c>).</summary>
    private readonly CLabel m_lCity = new();

    /// <summary>The country combo (Java <c>fCountry</c>).</summary>
    private readonly CComboBox m_fCountry = new();

    /// <summary>The city field (Java <c>fCity</c>).</summary>
    private readonly CTextField m_fCity = new();

    /// <summary>The region label (Java <c>lRegion</c>).</summary>
    private readonly CLabel m_lRegion = new();

    /// <summary>The region combo (Java <c>fRegion</c>).</summary>
    private readonly CComboBox m_fRegion = new();

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting form frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        log.Info("VSetup.init");
        m_WindowNo = WindowNo;
        m_frame = frame;
        try
        {
            JbInit();
            DynInit();
            var content = frame.GetContentPane();
            if (content is not null)
            {
                content.Controls.Add(m_centerPane);
                content.Controls.Add(m_confirmPanel);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "VSetup.init", e);
        }
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>): the labels/fields of the centre grid and the confirm panel.
    /// </summary>
    private void JbInit()
    {
        CompiereColor.SetBackground(this);
        m_centerPanel.AutoSize = true;
        m_centerPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_centerPanel.Dock = DockStyle.Fill;
        m_centerLayout.Dock = DockStyle.Fill;
        m_centerLayout.AutoSize = true;
        m_centerLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_centerLayout.ColumnCount = 5;
        m_centerLayout.RowCount = 12;
        for (var column = 0; column < 5; column++)
        {
            m_centerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        for (var row = 0; row < 12; row++)
        {
            m_centerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        m_centerPanel.Controls.Add(m_centerLayout);
        m_centerPane.Dock = DockStyle.Fill;
        m_centerPane.Controls.Add(m_centerPanel);
        m_confirmPanel.Dock = DockStyle.Bottom;
        //
        var optional = Msg.Translate(Env.GetCtx(), "Optional");
        //
        m_lClientName.SetLabelFor(m_fClientName);
        m_lClientName.Text = Msg.Translate(Env.GetCtx(), "AD_Client_ID");
        m_fClientName.Text = "client";
        m_fClientName.SetColumns(20);
        //
        m_lOrgName.SetLabelFor(m_fOrgName);
        m_lOrgName.Text = Msg.Translate(Env.GetCtx(), "AD_Org_ID");
        m_fOrgName.Text = "org";
        m_fOrgName.SetColumns(20);
        //
        m_lCurrency.SetLabelFor(m_fCurrency);
        m_lCurrency.Text = Msg.Translate(Env.GetCtx(), "C_Currency_ID");
        //
        m_lUserClient.SetLabelFor(m_fUserClient);
        m_lUserClient.Text = Msg.ParseTranslation(Env.GetCtx(), "@AD_User_ID@ @AD_Client_ID@");
        m_fUserClient.Text = "clientAdmin";
        m_fUserClient.SetColumns(20);
        //
        m_lUserOrg.SetLabelFor(m_fUserOrg);
        m_lUserOrg.Text = Msg.ParseTranslation(Env.GetCtx(), "@AD_User_ID@ @AD_Org_ID@");
        m_fUserOrg.Text = "clientUser";
        m_fUserOrg.SetColumns(20);
        //
        m_lCountry.SetLabelFor(m_fCountry);
        m_lCountry.Text = Msg.Translate(Env.GetCtx(), "C_Country_ID");
        m_lCity.SetLabelFor(m_fCity);
        m_lCity.Text = Msg.Translate(Env.GetCtx(), "C_City_ID");
        m_fCity.Text = "city";
        m_fCity.SetColumns(20);
        m_lRegion.SetLabelFor(m_fRegion);
        m_lRegion.Text = Msg.Translate(Env.GetCtx(), "C_Region_ID");
        m_lRegion.ToolTipText = optional;
        //
        m_lAccountSeg.Text = optional;
        m_fBPartner.Checked = true;
        m_fBPartner.Text = Msg.Translate(Env.GetCtx(), "C_BPartner_ID");
        m_fProduct.Checked = true;
        m_fProduct.Text = Msg.Translate(Env.GetCtx(), "M_Product_ID");
        m_fProject.Text = Msg.Translate(Env.GetCtx(), "C_Project_ID");
        m_fMCampaign.Text = Msg.Translate(Env.GetCtx(), "C_Campaign_ID");
        m_fSRegion.Text = Msg.Translate(Env.GetCtx(), "C_SalesRegion_ID");
        //
        m_buttonLoadAcct.Text = Msg.GetMsg(Env.GetCtx(), "LoadAccountingValues");

        //	Java's centerLayout grid, row by row.
        AddField(m_centerLayout, m_lClientName, 0, 0);
        AddField(m_centerLayout, m_fClientName, 1, 0, 4);
        AddField(m_centerLayout, m_lOrgName, 0, 1);
        AddField(m_centerLayout, m_fOrgName, 1, 1, 4);
        AddField(m_centerLayout, m_lUserClient, 0, 2);
        AddField(m_centerLayout, m_fUserClient, 1, 2, 4);
        AddField(m_centerLayout, m_lUserOrg, 0, 3);
        AddField(m_centerLayout, m_fUserOrg, 1, 3, 4);
        AddField(m_centerLayout, m_lCurrency, 0, 4);
        AddField(m_centerLayout, m_fCurrency, 1, 4, 2);
        AddField(m_centerLayout, m_lCountry, 0, 5);
        AddField(m_centerLayout, m_fCountry, 1, 5, 3);
        AddField(m_centerLayout, m_lCity, 0, 6);
        AddField(m_centerLayout, m_fCity, 1, 6, 3);
        AddField(m_centerLayout, m_lRegion, 0, 7);
        AddField(m_centerLayout, m_fRegion, 1, 7, 2);
        AddField(m_centerLayout, m_lAccountSeg, 0, 8);
        AddField(m_centerLayout, m_fBPartner, 1, 8);
        AddField(m_centerLayout, m_fProduct, 2, 8);
        AddField(m_centerLayout, m_fProject, 1, 9, 3);
        AddField(m_centerLayout, m_fMCampaign, 1, 10);
        AddField(m_centerLayout, m_fSRegion, 2, 10);
        AddField(m_centerLayout, m_buttonLoadAcct, 1, 11, 2);
    }

    /// <summary>
    /// Adds a control to the centre grid (port of the Java <c>centerPanel.add(control, GridBagConstraints)</c> calls).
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
    /// Dynamic initialisation: currencies, countries, regions and listeners (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //	Using current locale for default values (Java: Locale.getDefault()/Currency.getInstance).
        var locale = CultureInfo.CurrentCulture;
        string? currencyCode = null;
        var countryCode = string.Empty;
        try
        {
            var region = new RegionInfo(locale.Name);
            currencyCode = region.ISOCurrencySymbol;
            countryCode = region.TwoLetterISORegionName;
        }
        catch (ArgumentException e)
        {
            log.Log(LogLevel.Warning, "No region information for " + locale.Name, e);
        }

        //	Currency
        const string currencySql = "SELECT C_Currency_ID, Description, ISO_Code FROM C_Currency ORDER BY 2";
        try
        {
            using var stmt = DB.PrepareStatement(currencySql);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                m_fCurrency.AddElement(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
                // Currency from locale will be the default currency
                if (currencyCode is not null && currencyCode == JdbcRead.GetString(rs, 2))
                {
                    m_fCurrency.SelectedIndex = m_fCurrency.GetItemCount() - 1;
                }
            }
        }
        catch (Exception e1)
        {
            log.Log(LogLevel.Severe, "VSetup.dynInit -currency", e1);
        }

        //	Country
        var C_Country_ID = 0;
        const string countrySql = "SELECT C_Country_ID, Name, CountryCode FROM C_Country ORDER BY 2";
        try
        {
            using var stmt = DB.PrepareStatement(countrySql);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                m_fCountry.AddElement(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
                // Country from locale will be the default country
                if (countryCode == JdbcRead.GetString(rs, 2))
                {
                    m_fCountry.SelectedIndex = m_fCountry.GetItemCount() - 1;
                    C_Country_ID = JdbcRead.GetInt(rs, 0);
                }
            }
        }
        catch (Exception e1)
        {
            log.Log(LogLevel.Severe, "VSetup.dynInit -country", e1);
        }

        //	Region (optional)
        const string regionSql = "SELECT C_Region_ID, Name, C_Country_ID FROM C_Region ORDER BY C_Country_ID, Name";
        var isSelected = false;
        try
        {
            m_fRegion.AddElement(new KeyNamePair(0, " "));
            using var stmt = DB.PrepareStatement(regionSql);
            using var rs = stmt.ExecuteReader();
            while (rs.Read())
            {
                m_fRegion.AddElement(new KeyNamePair(JdbcRead.GetInt(rs, 0), JdbcRead.GetString(rs, 1)));
                // First region for selected country will be the default
                if (!isSelected && JdbcRead.GetInt(rs, 2) == C_Country_ID)
                {
                    m_fRegion.SelectedIndex = m_fRegion.GetItemCount() - 1;
                    isSelected = true;
                }
            }
        }
        catch (Exception e1)
        {
            log.Log(LogLevel.Severe, "VSetup.dynInit -region", e1);
        }

        //	General Listeners
        m_confirmPanel.AddActionListener(OnActionPerformed);
        m_confirmPanel.WireButton(m_confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        m_confirmPanel.WireButton(m_confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
        m_buttonLoadAcct.Click += (_, _) => ActionPerformed(string.Empty, m_buttonLoadAcct);
        m_confirmPanel.GetOKButton().Enabled = false;
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>); the internal callers use this method because
    /// <see cref="FormPanel.Dispose"/> is an explicit interface implementation.
    /// </summary>
    private void DisposeForm()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Disposes the hosting frame (Java <c>dispose</c>, the <see cref="FormPanel"/> contract).
    /// </summary>
    void FormPanel.Dispose() => DisposeForm();

    /// <summary>
    /// Handles the form actions (Java <c>actionPerformed</c>): the source identifies the load-accounting button, the
    /// action command the confirm-panel buttons.
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        //	load file
        if (source == m_buttonLoadAcct)
        {
            m_file = GetFile();
        }
        //	OK
        else if (actionCommand == ConfirmPanel.A_OK && m_file is not null)
        {
            m_confirmPanel.GetCancelButton().Enabled = false;
            m_confirmPanel.GetOKButton().Enabled = false;
            if (CreateSetup())
            {
                m_frame?.StartBatch(Run);
            }
            else
            {
                m_confirmPanel.GetCancelButton().Enabled = true;
                m_confirmPanel.GetOKButton().Enabled = true;
            }
        }
        //	Cancel
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            DisposeForm();
        }
    }

    /// <summary>
    /// Asks for the natural-account file (Java <c>getFile</c>).
    /// </summary>
    /// <returns>the selected file, or <see langword="null"/> when the dialog was cancelled.</returns>
    private FileInfo? GetFile()
    {
        FileInfo? file;
        var dirName = Path.Combine(global::Compiere.Adempiere.GetAdempiereHome(), "data", "import");
        log.Config(dirName);
        var filter = new ExtensionFileFilter("csv", Msg.GetMsg(Env.GetCtx(), "FileCSV"));
        using var chooser = new OpenFileDialog
        {
            InitialDirectory = dirName,
            CheckFileExists = true,
            Multiselect = false,
            Title = Msg.Translate(Env.GetCtx(), "LoadAccountingValues"),
            //	Java: chooser.addChoosableFileFilter(new ExtensionFileFilter("csv", msg)).
            Filter = filter.GetDescription() + "|*." + filter.GetExtension(),
        };

        //	Try selecting file (Java built the path with File.pathSeparator — a Java bug, reproduced here).
        var candidate = new FileInfo(dirName + Path.PathSeparator + "AccountingUS.csv");
        if (candidate.Exists)
        {
            chooser.FileName = candidate.FullName;
        }

        //	Show it
        if (chooser.ShowDialog(FindForm()) == DialogResult.OK)
        {
            file = new FileInfo(chooser.FileName);
        }
        else
        {
            file = null;
        }

        if (file is null)
        {
            m_buttonLoadAcct.Text = Msg.Translate(Env.GetCtx(), "LoadAccountingValues");
        }
        else
        {
            m_buttonLoadAcct.Text = file.FullName;
        }

        m_confirmPanel.GetOKButton().Enabled = file is not null;
        m_frame?.Pack();
        return file;
    }

    /// <summary>
    /// Validates the entered names (Java <c>createSetup</c>): the critical characters are replaced and the client/user
    /// names must be unique.
    /// </summary>
    /// <returns>whether the input is acceptable.</returns>
    private bool CreateSetup()
    {
        //	Change critical characters ' => "  \ => /
        m_fClientName.Text = m_fClientName.Text.Replace('\'', '"');
        m_fClientName.Text = m_fClientName.Text.Replace('\\', '/');
        m_fOrgName.Text = m_fOrgName.Text.Replace('\'', '"');
        m_fOrgName.Text = m_fOrgName.Text.Replace('\\', '/');
        m_fUserClient.Text = m_fUserClient.Text.Replace('\'', '"');
        m_fUserClient.Text = m_fUserClient.Text.Replace('\\', '/');
        m_fUserOrg.Text = m_fUserOrg.Text.Replace('\'', '"');
        m_fUserOrg.Text = m_fUserOrg.Text.Replace('\\', '/');

        //	Unique Client Name
        var sql = "UPDATE AD_CLient SET CreatedBy=0 WHERE Name='" + m_fClientName.Text + "'";
        if (DB.ExecuteUpdate(sql) != 0)
        {
            m_fClientName.BackColor = AdempierePLAF.GetFieldBackground_Error();
            Error(m_WindowNo, this, "NotUnique", m_lClientName.Text);
            _ = m_fClientName.Focus();
            return false;
        }

        m_fClientName.BackColor = AdempierePLAF.GetFieldBackground_Normal();

        //	Unique User Name
        sql = "UPDATE AD_User SET CreatedBy=0 WHERE Name='" + m_fUserClient.Text + "'";
        if (DB.ExecuteUpdate(sql) != 0)
        {
            m_fUserClient.BackColor = AdempierePLAF.GetFieldBackground_Error();
            Error(m_WindowNo, this, "NotUnique", m_lUserClient.Text);
            _ = m_fUserClient.Focus();
            return false;
        }

        m_fUserClient.BackColor = AdempierePLAF.GetFieldBackground_Normal();
        sql = "UPDATE AD_User SET CreatedBy=0 WHERE Name='" + m_fUserOrg.Text + "'";
        if (DB.ExecuteUpdate(sql) != 0 || m_fUserClient.Text == m_fUserOrg.Text)
        {
            m_fUserOrg.BackColor = AdempierePLAF.GetFieldBackground_Error();
            Error(m_WindowNo, this, "NotUnique", m_lUserOrg.Text);
            _ = m_fUserOrg.Focus();
            return false;
        }

        m_fUserOrg.BackColor = AdempierePLAF.GetFieldBackground_Normal();

        return true;
    }

    /// <summary>
    /// Creates the client setup in a background batch (Java <c>run</c>): creates the client, generates the accounting,
    /// the entities and the print forms, then shows the info dialog and disposes the frame.
    /// </summary>
    public void Run()
    {
        var ms = new MSetup(Env.GetCtx(), m_WindowNo);
        m_frame?.SetBusyTimer(45);
        //	Step 1
        var ok = ms.CreateClient(m_fClientName.Text, m_fOrgValue.Text, m_fOrgName.Text,
            m_fUserClient.Text, m_fUserOrg.Text, null, null, null, null, null, null, null, 0);
        var info = ms.GetInfo();

        if (ok)
        {
            //	Generate Accounting
            var currency = m_fCurrency.SelectedItem as KeyNamePair;
            if (!ms.CreateAccounting(currency,
                m_fProduct.Checked, m_fBPartner.Checked, m_fProject.Checked,
                m_fMCampaign.Checked, m_fSRegion.Checked, null, 0,
                m_file))
            {
                Error(m_WindowNo, this, "AccountSetupError");
                DisposeForm();
            }
            else
            {
                //	Generate Entities
                var country = m_fCountry.SelectedItem as KeyNamePair;
                var C_Country_ID = country?.Key ?? 0;
                var region = m_fRegion.SelectedItem as KeyNamePair;
                var C_Region_ID = region?.Key ?? 0;
                ms.CreateEntities(C_Country_ID, m_fCity.Text, C_Region_ID, currency?.Key ?? 0, null, null);
                info += ms.GetInfo();
                //	Create Print Documents
                PrintUtil.SetupPrintForm(ms.GetAD_Client_ID());
            }
        }

        Info(m_WindowNo, this, "VSetup", info);
        DisposeForm();
    }

    /// <summary>
    /// Shows an error with a translated message and a detail line (port of Java's four-argument
    /// <c>ADialog.error</c>, which the ported <see cref="ADialog"/> does not declare).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parent">the parent window.</param>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail text, or <see langword="null"/>.</param>
    private static void Error(int windowNo, IWin32Window? parent, string adMessage, string? detail = null)
        => ADialog.Error(windowNo, parent, Compose(adMessage, detail));

    /// <summary>
    /// Shows an information message with a translated heading and a detail block (port of Java's four-argument
    /// <c>ADialog.info</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parent">the parent window.</param>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail text, or <see langword="null"/>.</param>
    private static void Info(int windowNo, IWin32Window? parent, string adMessage, string? detail = null)
        => ADialog.Info(windowNo, parent, Compose(adMessage, detail));

    /// <summary>
    /// Builds the message text the Java dialogs showed: the translated message, a newline and the detail.
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail text, or <see langword="null"/>.</param>
    /// <returns>the composed text.</returns>
    private static string Compose(string adMessage, string? detail)
    {
        var text = adMessage.Length > 0 ? Msg.GetMsg(Env.GetCtx(), adMessage) : string.Empty;
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        return text;
    }

    /// <summary>The confirm-panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control.</param>
    private void OnActionPerformed(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);
}
