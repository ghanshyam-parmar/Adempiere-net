using System.Globalization;
using Adempiere.Exceptions;
using Adempiere.Plaf;
using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Business partner quick-entry editor: a modal dialog with the partner's value/name/tax id, its contact and its location,
/// saved to <c>C_BPartner</c>, <c>C_BPartner_Location</c> and <c>AD_User</c>. Port of
/// <c>org.compiere.grid.ed.VBPartner</c> ("set BPartner: loadBPartner; get result: getC_BPartner_ID").
/// </summary>
/// <remarks>
/// <para>Java extends the ported <see cref="CDialog"/> and implements <c>ActionListener</c>; the port keeps the same base,
/// the same fields, the same four public methods (<see cref="LoadBPartner"/>, <see cref="GetC_BPartner_ID"/>, the
/// constructor and the action listener) and the same private workers (<c>jbInit</c>, <c>initBPartner</c>,
/// <c>createLine</c>, <c>fillGreeting</c>, <c>getGreeting</c>, <c>fillBPGroup</c>, <c>getBPGroup</c>, <c>actionSave</c>).
/// The save logic is unchanged: mandatory checks, template partner for a new record, table document number when the value
/// is empty, location and contact updates.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>Frame</c> → <see cref="Form"/> through the ported <see cref="CDialog"/>; the Java
/// <c>getContentPane().add(...)</c> becomes <see cref="Control.Controls"/> of the form itself (the content pane of a Swing
/// dialog <i>is</i> the WinForms form).</item>
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/> (<c>CENTER</c> → <see cref="DockStyle.Fill"/>, <c>SOUTH</c> →
/// <see cref="DockStyle.Bottom"/>); <c>mainLayout.setVgap(5)</c> → the main panel's bottom <see cref="Padding"/>.</item>
/// <item><c>GridBagLayout</c>/<c>GridBagConstraints</c> → a two-column <see cref="TableLayoutPanel"/> with one row per line
/// (the same substitution <c>PLAFEditor</c> records): the label is anchored in column 0 with the left inset as its margin and
/// the field fills column 1 with the field insets as its margin. The Java <c>m_gbc</c> field has no counterpart and is the
/// one field not carried over; <c>m_line</c> is the row counter. <c>Box.createHorizontalStrut(6)</c> becomes an empty 6x6
/// spacer control in the field column.</item>
/// <item><c>Insets</c> → <see cref="Padding"/> (<c>new Insets(top,left,bottom,right)</c> →
/// <c>new Padding(left,top,right,bottom)</c>; Java's <c>setInsets</c> is a margin in WinForms).</item>
/// <item><c>JTextField</c>-style editors → the ported <see cref="VString"/>; <c>setText</c>/<c>getText</c> →
/// <see cref="Control.Text"/>; <c>setBackground(Color)</c> → <see cref="Control.BackColor"/>.</item>
/// <item><c>JComboBox</c> → the ported <see cref="CComboBox"/> over the same <see cref="KeyNamePair"/> items;
/// <c>setSelectedItem</c>/<c>getSelectedItem</c> → <see cref="ComboBox.SelectedItem"/>.</item>
/// <item><c>VLocation</c> → the ported <see cref="VLocation"/> of the same namespace: its constructor,
/// <see cref="VEditor.SetValue"/>, <c>getC_Location_ID</c> and <c>setBackground(Color)</c> are used exactly as Java uses
/// them.</item>
/// <item><c>MLocationLookup</c> → the ported <see cref="MLocationLookup"/>.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/><c>(string?, Control?)</c> (the
/// port's shape, as in <c>VString</c>/<c>VNumber</c>): WinForms events carry neither command nor source, so Java's
/// <c>e.getSource() == fValue</c> tests become <see cref="object.ReferenceEquals"/> and the confirm-bar commands arrive
/// through <see cref="ConfirmPanel.AddActionListener"/> (Java's <c>ConfirmPanel.addActionListener</c>).</item>
/// <item><c>AEnv.positionCenterWindow(frame, this)</c> → <see cref="AEnv.PositionCenterScreen(Form)"/> (the ported
/// <see cref="AEnv"/> exposes the centre-screen helpers; centring is what Java did for a dialog).</item>
/// <item><c>ADialog.error(windowNo, Component, String, String)</c>: the ported <see cref="ADialog"/> exposes only the
/// one-message overloads, so <see cref="Error(int,string,string?)"/> composes the translated main message with the detail
/// text — the same substitution the rest of the port uses for the missing overload (reported as a missing member).</item>
/// <item><c>Env.getContextAsInt(ctx, WindowNo, context)</c> is <b>not</b> declared by the ported <see cref="Env"/>:
/// <see cref="GetContextAsInt"/> re-implements it with <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/>
/// and <see cref="int.Parse(string,IFormatProvider)"/>, the same local substitute <c>Calculator</c> uses (reported).</item>
/// <item><c>DB.getDocumentNo(AD_Client_ID, TableName, trxName, PO)</c> / <c>MSequence.getDocumentNo</c> are <b>not</b> ported
/// (the ported <see cref="DB"/> declares no document-number helper and <see cref="MSequence"/> is a static
/// ID-sequence class): <see cref="GetDocumentNo"/> implements the non-year-restart path locally — read the
/// <c>DocumentNo_&lt;TableName&gt;</c> row of <c>AD_Sequence</c>, increment <c>CurrentNext</c>, and format prefix + pattern +
/// suffix. The documented simplification is Java's <c>StartNewYear</c>/<c>AD_Sequence_No</c> branch and the
/// <c>Env.parseVariable</c> expansion of prefix/suffix, which are not reproduced (reported).</item>
/// <item><c>MBPartner</c>/<c>MBPartnerLocation</c>/<c>MUser</c>/<c>MLocation</c> → the ported persistent objects; their
/// getters/setters are properties (<c>getValue</c> → <see cref="MBPartner.Value"/>, <c>setAD_Org_ID</c> →
/// <see cref="PO.Set_ValueOfColumn"/> because the generated base exposes it getter-only, <c>setIsCustomer(boolean)</c> →
/// the <c>Y</c>/<c>N</c> property). <c>save()</c> → <see cref="PO.Save()"/>, <c>get_ID()</c> →
/// <see cref="PO.GetID"/>.</item>
/// <item><c>java.awt.Color</c> → <see cref="Color"/>; <see cref="AdempierePLAF"/> supplies the field colours;
/// <c>setFontBold(true)</c> on the created label → <see cref="CLabel.SetFontBold(bool)"/>.</item>
/// <item><c>Msg.translate(Env.getCtx(), text)</c> → <see cref="Msg.Translate(IDictionary{string,object?},string?)"/>;
/// <c>MRole.getDefault().canUpdate</c> → <see cref="MRole.CanUpdate"/>; <c>MRole.getDefault().addAccessSQL</c> →
/// <see cref="MRole.AddAccessSQL"/> with the same <see cref="MRole.SQL_NOTQUALIFIED"/>/<see cref="MRole.SQL_RO"/>
/// flags.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/>; Java's <c>final</c> on the class is not carried over (the
/// port's dialogs are subclassable).</item>
/// </list>
/// </remarks>
public class VBPartner : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -4130643780412193122L;

    /// <summary>The window number whose context is read (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>The partner being edited, or <see langword="null"/> for a new one (Java <c>m_partner</c>).</summary>
    private MBPartner? m_partner;

    /// <summary>The partner location being edited, or <see langword="null"/> (Java <c>m_pLocation</c>).</summary>
    private MBPartnerLocation? m_pLocation;

    /// <summary>The contact being edited, or <see langword="null"/> (Java <c>m_user</c>).</summary>
    private MUser? m_user;

    /// <summary>Whether the dialog is read-only for the role (Java <c>m_readOnly</c>).</summary>
    private readonly bool m_readOnly;

    /// <summary>The label cell margin — Java's <c>m_labelInsets</c> = <c>new Insets(2,15,2,0)</c> (top,left,bottom,right).</summary>
    private readonly Padding m_labelInsets = new(15, 2, 0, 2);

    /// <summary>The field cell margin — Java's <c>m_fieldInsets</c> = <c>new Insets(2,5,2,10)</c> (top,left,bottom,right).</summary>
    private readonly Padding m_fieldInsets = new(5, 2, 10, 2);

    /// <summary>The current grid row (Java <c>m_line</c>).</summary>
    private int m_line;

    /// <summary>The greeting items (Java <c>m_greeting</c>).</summary>
    private KeyNamePair[] m_greeting = [];

    /// <summary>The business-partner group items (Java <c>m_bpGroup</c>).</summary>
    private KeyNamePair[] m_bpGroup = [];

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(VBPartner));

    /// <summary>The partner's value/search key field (Java <c>fValue</c>).</summary>
    private readonly VString fValue = new("Value", true, false, true, 30, 60, "", null);

    /// <summary>The partner's name field (Java <c>fName</c>).</summary>
    private readonly VString fName = new("Name", true, false, true, 30, 60, "", null);

    /// <summary>The partner's second name field (Java <c>fName2</c>).</summary>
    private readonly VString fName2 = new("Name2", false, false, true, 30, 60, "", null);

    /// <summary>The partner's tax id field (Java <c>fTaxId</c>).</summary>
    private readonly VString fTaxId = new("TaxID", false, false, true, 30, 60, "", null);

    /// <summary>The contact's name field (Java <c>fContact</c>).</summary>
    private readonly VString fContact = new("Contact", false, false, true, 30, 60, "", null);

    /// <summary>The contact's title field (Java <c>fTitle</c>).</summary>
    private readonly VString fTitle = new("Title", false, false, true, 30, 60, "", null);

    /// <summary>The e-mail field (Java <c>fEMail</c>).</summary>
    private readonly VString fEMail = new("EMail", false, false, true, 30, 40, "", null);

    /// <summary>The phone field (Java <c>fPhone</c>).</summary>
    private readonly VString fPhone = new("Phone", false, false, true, 30, 40, "", null);

    /// <summary>The second phone field (Java <c>fPhone2</c>).</summary>
    private readonly VString fPhone2 = new("Phone2", false, false, true, 30, 40, "", null);

    /// <summary>The fax field (Java <c>fFax</c>).</summary>
    private readonly VString fFax = new("Fax", false, false, true, 30, 40, "", null);

    /// <summary>The address editor (Java <c>fAddress</c>); <c>VLocation</c> is not ported yet — see the type remarks.</summary>
    private VLocation? fAddress;

    /// <summary>The partner greeting combo box (Java <c>fGreetingBP</c>).</summary>
    private CComboBox? fGreetingBP;

    /// <summary>The contact greeting combo box (Java <c>fGreetingC</c>).</summary>
    private CComboBox? fGreetingC;

    /// <summary>The business-partner group combo box (Java <c>fBPGroup</c>).</summary>
    private CComboBox? fBPGroup;

    /// <summary>The main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>The centre panel holding the field grid (Java <c>centerPanel</c>).</summary>
    private readonly CPanel centerPanel = new();

    /// <summary>The south panel holding the confirm bar (Java <c>southPanel</c>).</summary>
    private readonly CPanel southPanel = new();

    /// <summary>The two-column field grid that replaces Java's <c>GridBagLayout</c> (Java <c>centerLayout</c>).</summary>
    private readonly TableLayoutPanel centerLayout = new();

    /// <summary>The confirm bar (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>
    /// Creates the business-partner editor (Java <c>VBPartner(Frame, int)</c>); requires <see cref="LoadBPartner"/> to be
    /// called before it is shown.
    /// </summary>
    /// <param name="frame">the parent window, or <see langword="null"/>.</param>
    /// <param name="windowNo">the window number whose context is read.</param>
    public VBPartner(Form? frame, int windowNo)
        : base(frame, Msg.Translate(Env.GetCtx(), "C_BPartner_ID"), true)
    {
        m_WindowNo = windowNo;
        m_readOnly = !MRole.GetDefault().CanUpdate(
            Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()),
            MBPartner.Table_ID, 0, false);
        log.Info("R/O=" + m_readOnly);
        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            log.Log(LogLevel.Severe, exception.Message);
        }

        InitBPartner();
        //
        AEnv.PositionCenterScreen(this);
    }

    /// <summary>
    /// Builds the dialog skeleton: main panel with the centre grid and the confirm bar, and hooks the confirm bar's actions
    /// (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        //	Java: mainPanel.setLayout(mainLayout) with a 5-pixel vertical gap — docking plus bottom padding here.
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Padding = new Padding(0, 0, 0, 5);
        //	Java: southPanel.setLayout(southLayout); centerPanel.setLayout(centerLayout).
        southPanel.Dock = DockStyle.Bottom;
        centerPanel.Dock = DockStyle.Fill;
        centerLayout.Dock = DockStyle.Fill;
        centerLayout.ColumnCount = 2;
        centerLayout.AutoSize = true;
        centerLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _ = centerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _ = centerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        centerPanel.Controls.Add(centerLayout);

        //	Java: getContentPane().add(mainPanel); mainPanel.add(centerPanel, CENTER); mainPanel.add(southPanel, SOUTH);
        //	      southPanel.add(confirmPanel, CENTER).
        Controls.Add(mainPanel);
        mainPanel.Controls.Add(centerPanel);
        mainPanel.Controls.Add(southPanel);
        confirmPanel.Dock = DockStyle.Fill;
        southPanel.Controls.Add(confirmPanel);
        //
        confirmPanel.AddActionListener(OnConfirmAction);
    }

    /// <summary>
    /// Fills the greeting lists and creates every line of the dialog (Java <c>initBPartner</c>).
    /// </summary>
    private void InitBPartner()
    {
        //	Get Data
        m_greeting = FillGreeting();
        m_bpGroup = FillBPGroup();

        //	Display: Java's GridBag constraints become grid rows; m_line is the same row counter.
        m_line = 0;

        //	Value
        fValue.AddActionListener(OnFieldAction);
        CreateLine(fValue, "Value", true);
        //	Greeting Business Partner
        fGreetingBP = new CComboBox(ToObjectArray(m_greeting));
        CreateLine(fGreetingBP, "Greeting", false);
        fBPGroup = new CComboBox(ToObjectArray(m_bpGroup));
        CreateLine(fBPGroup, "BP_Group", false);
        //	Name
        fName.AddActionListener(OnFieldAction);
        CreateLine(fName, "Name", false).SetFontBold(true);
        //	Name2
        CreateLine(fName2, "Name2", false);

        //	TaxId
        CreateLine(fTaxId, "TaxID", false);

        //	Contact
        CreateLine(fContact, "Contact", true).SetFontBold(true);
        //	Greeting Contact
        fGreetingC = new CComboBox(ToObjectArray(m_greeting));
        CreateLine(fGreetingC, "Greeting", false);
        //	Title
        CreateLine(fTitle, "Title", false);
        //	Email
        CreateLine(fEMail, "EMail", false);

        //	Location
        var readOnly = m_readOnly;
        if (!readOnly)
        {
            readOnly = !MRole.GetDefault().CanUpdate(
                Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()),
                MBPartnerLocation.Table_ID, 0, false);
        }

        if (!readOnly)
        {
            readOnly = !MRole.GetDefault().CanUpdate(
                Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()),
                MLocation.Table_ID, 0, false);
        }

        fAddress = new VLocation("C_Location_ID", false, readOnly, true,
            new MLocationLookup(Env.GetCtx(), m_WindowNo));
        fAddress.SetValue(null);
        CreateLine(fAddress, "C_Location_ID", true).SetFontBold(true);
        //	Phone
        CreateLine(fPhone, "Phone", true);
        //	Phone2
        CreateLine(fPhone2, "Phone2", false);
        //	Fax
        CreateLine(fFax, "Fax", false);
        //
        fName.BackColor = AdempierePLAF.GetFieldBackground_Mandatory();
        fAddress.SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());
    }

    /// <summary>
    /// Adds one label/field line to the grid, optionally preceded by a spacer line (Java
    /// <c>createLine(JComponent, String, boolean)</c>).
    /// </summary>
    /// <param name="field">the field control.</param>
    /// <param name="title">the label's message token.</param>
    /// <param name="addSpace">whether to add the extra vertical space first.</param>
    /// <returns>the created label.</returns>
    private CLabel CreateLine(Control field, string title, bool addSpace)
    {
        if (addSpace)
        {
            //	Java: centerPanel.add(Box.createHorizontalStrut(6), m_gbc) in an extra row.
            var row = m_line++;
            EnsureRow(row);
            var strut = new Panel
            {
                Size = new Size(6, 6),
                Margin = m_fieldInsets,
            };
            centerLayout.Controls.Add(strut, 1, row);
        }

        //	Line
        var line = m_line++;

        //	Label
        EnsureRow(line);
        var label = new CLabel(Msg.Translate(Env.GetCtx(), title))
        {
            Margin = m_labelInsets,
            AutoSize = true,
        };
        centerLayout.Controls.Add(label, 0, line);

        //	Field
        field.Margin = m_fieldInsets;
        centerLayout.Controls.Add(field, 1, line);
        if (m_readOnly)
        {
            field.Enabled = false;
        }

        return label;
    }

    /// <summary>
    /// Grows the grid so that a row index exists (the port's replacement for Java's implicit GridBag rows).
    /// </summary>
    /// <param name="row">the zero-based row.</param>
    private void EnsureRow(int row)
    {
        while (centerLayout.RowCount <= row)
        {
            centerLayout.RowCount++;
            _ = centerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
    }

    /// <summary>
    /// Reads the greetings of the client, restricted by the role's access (Java <c>fillGreeting</c>).
    /// </summary>
    /// <returns>the greeting pairs.</returns>
    private KeyNamePair[] FillGreeting()
    {
        var sql = "SELECT C_Greeting_ID, Name FROM C_Greeting WHERE IsActive='Y' ORDER BY 2";
        sql = MRole.GetDefault().AddAccessSQL(sql, "C_Greeting", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        return DB.GetKeyNamePairs(sql, true);
    }

    /// <summary>
    /// Searches the greeting list for a key (Java <c>getGreeting</c>).
    /// </summary>
    /// <param name="key">the <c>C_Greeting_ID</c>.</param>
    /// <returns>the matching pair, or the empty pair (key -1).</returns>
    private KeyNamePair GetGreeting(int key)
    {
        foreach (var pair in m_greeting)
        {
            if (pair.Key == key)
            {
                return pair;
            }
        }

        return new KeyNamePair(-1, " ");
    }

    /// <summary>
    /// Reads the business-partner groups of the client, restricted by the role's access (Java <c>fillBPGroup</c>).
    /// </summary>
    /// <returns>the business-partner group pairs.</returns>
    private KeyNamePair[] FillBPGroup()
    {
        var sql = "SELECT C_BP_Group_ID, Name FROM C_BP_Group WHERE IsActive='Y' ORDER BY 2";
        sql = MRole.GetDefault().AddAccessSQL(sql, "C_BP_Group", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        return DB.GetKeyNamePairs(sql, true);
    }

    /// <summary>
    /// Searches the business-partner group list for a key (Java <c>getBPGroup</c>).
    /// </summary>
    /// <param name="key">the <c>C_BP_Group_ID</c>.</param>
    /// <returns>the matching pair, or the empty pair (key -1).</returns>
    private KeyNamePair GetBPGroup(int key)
    {
        foreach (var pair in m_bpGroup)
        {
            if (pair.Key == key)
            {
                return pair;
            }
        }

        return new KeyNamePair(-1, " ");
    }

    /// <summary>
    /// Loads a business partner into the dialog, or clears it for a new one (Java <c>loadBPartner</c>).
    /// </summary>
    /// <param name="C_BPartner_ID">the existing partner, or 0 for a new one.</param>
    /// <returns>whether the partner was loaded.</returns>
    public bool LoadBPartner(int C_BPartner_ID)
    {
        log.Config("C_BPartner_ID=" + C_BPartner_ID);
        //	New bpartner
        if (C_BPartner_ID == 0)
        {
            m_partner = null;
            m_pLocation = null;
            m_user = null;
            return true;
        }

        m_partner = new MBPartner(Env.GetCtx(), C_BPartner_ID, null);
        if (m_partner.GetID() == 0)
        {
            ADialog.Error(m_WindowNo, this, "BPartnerNotFound");
            return false;
        }

        //	BPartner - Load values
        fValue.Text = m_partner.Value;
        fGreetingBP!.SetSelectedItem(GetGreeting(m_partner.C_Greeting_ID));
        fName.Text = m_partner.Name;
        fName2.Text = m_partner.Name2;
        fTaxId.Text = m_partner.TaxID;
        fBPGroup!.SetSelectedItem(GetBPGroup(m_partner.C_BP_Group_ID));

        //	Contact - Load values
        m_pLocation = m_partner.GetLocation(
            GetContextAsInt(m_WindowNo, "C_BPartner_Location_ID"));
        if (m_pLocation is not null)
        {
            var location = m_pLocation.C_Location_ID;
            fAddress!.SetValue(location);
            //
            fPhone.Text = m_pLocation.Phone;
            fPhone2.Text = m_pLocation.Phone2;
            fFax.Text = m_pLocation.Fax;
        }

        //	User - Load values
        m_user = m_partner.GetContact(GetContextAsInt(m_WindowNo, "AD_User_ID"));
        if (m_user is not null)
        {
            fGreetingC!.SetSelectedItem(GetGreeting(m_user.C_Greeting_ID));
            fContact.Text = m_user.Name;
            fTitle.Text = m_user.Title;
            fEMail.Text = m_user.EMail;
            //
            fPhone.Text = m_user.Phone;
            fPhone2.Text = m_user.Phone2;
            fFax.Text = m_user.Fax;
        }

        return true;
    }

    /// <summary>
    /// Action listener: copy the value/name into the empty contact fields, and handle the confirm bar (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command, or <see langword="null"/>.</param>
    /// <param name="source">the control that raised the action, or <see langword="null"/>.</param>
    public void ActionPerformed(string? actionCommand, Control? source)
    {
        if (m_readOnly)
        {
            Dispose();
        }
        //	copy value
        else if (ReferenceEquals(source, fValue))
        {
            if (string.IsNullOrEmpty(fName.Text))
            {
                fName.Text = fValue.Text;
            }
        }
        else if (ReferenceEquals(source, fName))
        {
            if (string.IsNullOrEmpty(fContact.Text))
            {
                fContact.Text = fName.Text;
            }
        }
        //	OK pressed
        else if (string.Equals(actionCommand, ConfirmPanel.A_OK, StringComparison.Ordinal) && ActionSave())
        {
            Dispose();
        }
        //	Cancel pressed
        else if (string.Equals(actionCommand, ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            Dispose();
        }
    }

    /// <summary>
    /// Saves the partner, its location and its contact (Java <c>actionSave</c>).
    /// </summary>
    /// <returns>whether the partner was saved; <see langword="false"/> when a mandatory field is missing.</returns>
    private bool ActionSave()
    {
        log.Config("");
        var address = fAddress!;

        //	Check Mandatory fields
        if (fName.Text == "")
        {
            fName.BackColor = AdempierePLAF.GetFieldBackground_Error();
            return false;
        }

        fName.BackColor = AdempierePLAF.GetFieldBackground_Mandatory();
        if (address.GetC_Location_ID() == 0)
        {
            address.SetBackground(AdempierePLAF.GetFieldBackground_Error());
            return false;
        }

        address.SetBackground(AdempierePLAF.GetFieldBackground_Mandatory());

        //	***** Business Partner *****
        if (m_partner is null)
        {
            var AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
            m_partner = MBPartner.GetTemplate(Env.GetCtx(), AD_Client_ID);
            //	Java: m_partner.setAD_Org_ID(Env.getAD_Org_ID(ctx)) — getter-only on the generated base.
            m_partner.Set_ValueOfColumn("AD_Org_ID", Env.GetAD_Org_ID(Env.GetCtx())); // Elaine 2009/07/03
            var isSOTrx = !"N".Equals(Env.GetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx"), StringComparison.Ordinal);
            m_partner.IsCustomer = isSOTrx ? "Y" : "N";
            m_partner.IsVendor = isSOTrx ? "N" : "Y";
        }

        //	Check Value
        var value = fValue.Text;
        if (value is null || value.Length == 0)
        {
            //	get Table Document No
            value = GetDocumentNo(Env.GetAD_Client_ID(Env.GetCtx()), "C_BPartner", null, m_partner);
            fValue.Text = value;
        }

        m_partner.Value = fValue.Text;
        //
        m_partner.Name = fName.Text;
        m_partner.Name2 = fName2.Text;
        m_partner.TaxID = fTaxId.Text;
        var greeting = fGreetingBP!.SelectedItem as KeyNamePair;
        m_partner.C_Greeting_ID = greeting is not null && greeting.Key > 0 ? greeting.Key : 0;

        var group = fBPGroup!.SelectedItem as KeyNamePair;
        m_partner.C_BP_Group_ID = group is not null && group.Key > 0 ? group.Key : 0;
        if (m_partner.Save())
        {
            log.Fine("C_BPartner_ID=" + m_partner.C_BPartner_ID);
        }
        else
        {
            Error(m_WindowNo, "BPartnerNotSaved", null);
        }

        //	***** Business Partner - Location *****
        m_pLocation ??= new MBPartnerLocation(m_partner);
        m_pLocation.C_Location_ID = address.GetC_Location_ID();
        m_pLocation.EMail = fEMail.Text;
        m_pLocation.Phone = fPhone.Text;
        m_pLocation.Phone2 = fPhone2.Text;
        m_pLocation.Fax = fFax.Text;
        if (m_pLocation.Save())
        {
            log.Fine("C_BPartner_Location_ID=" + m_pLocation.C_BPartner_Location_ID);
        }
        else
        {
            Error(m_WindowNo, "BPartnerNotSaved", Msg.Translate(Env.GetCtx(), "C_BPartner_Location_ID"));
        }

        //	***** Business Partner - User *****
        var contact = fContact.Text;
        var email = fEMail.Text;
        if (m_user is null && (contact.Length > 0 || email.Length > 0))
        {
            m_user = new MUser(m_partner);
        }

        if (m_user is not null)
        {
            if (contact.Length == 0)
            {
                contact = fName.Text;
            }

            m_user.Name = contact;
            m_user.EMail = email;
            m_user.Title = fTitle.Text;
            var contactGreeting = fGreetingC!.SelectedItem as KeyNamePair;
            m_user.C_Greeting_ID = contactGreeting is not null && contactGreeting.Key > 0 ? contactGreeting.Key : 0;
            //
            m_user.Phone = fPhone.Text;
            m_user.Phone2 = fPhone2.Text;
            m_user.Fax = fFax.Text;
            if (m_user.Save())
            {
                log.Fine("AD_User_ID=" + m_user.AD_User_ID);
            }
            else
            {
                Error(m_WindowNo, "BPartnerNotSaved", Msg.Translate(Env.GetCtx(), "AD_User_ID"));
            }
        }

        return true;
    }

    /// <summary>
    /// The partner id of the edited record (Java <c>getC_BPartner_ID</c>).
    /// </summary>
    /// <returns>the <c>C_BPartner_ID</c>, or 0 when nothing was saved.</returns>
    public int GetC_BPartner_ID() => m_partner?.C_BPartner_ID ?? 0;

    /// <summary>
    /// Shows an error with a detail line (Java <c>ADialog.error(windowNo, component, adMessage, detailMessage)</c>), a
    /// local composition because the ported <see cref="ADialog"/> has only the one-message overloads.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="adMessage">the message token.</param>
    /// <param name="detail">the detail text, or <see langword="null"/>.</param>
    private static void Error(int windowNo, string adMessage, string? detail)
    {
        var message = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            message = message.Length == 0 ? detail : message + " " + detail;
        }

        ADialog.Error(windowNo, null, message);
    }

    /// <summary>
    /// Returns a window-scoped context value as an integer (local substitute for the missing
    /// <c>Env.getContextAsInt(ctx, WindowNo, context)</c>), the same implementation <c>Calculator</c> uses.
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when unset or unparsable.</returns>
    private static int GetContextAsInt(int windowNo, string context)
    {
        var text = Env.GetContext(Env.GetCtx(), windowNo, context);
        if (text.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(text, CultureInfo.InvariantCulture);
        }
        catch (FormatException exception)
        {
            log.Log(LogLevel.Severe, "(" + context + ") = " + text, exception);
            return 0;
        }
    }

    /// <summary>
    /// Local substitute for the unported <c>DB.getDocumentNo(AD_Client_ID, TableName, trxName, PO)</c> /
    /// <c>MSequence.getDocumentNo</c>: reads the client's <c>DocumentNo_&lt;TableName&gt;</c> sequence, takes
    /// <c>CurrentNext</c>, increments it by <c>IncrementNo</c> and formats prefix + <c>DecimalPattern</c> + suffix.
    /// </summary>
    /// <param name="adClientId">the client.</param>
    /// <param name="tableName">the table whose document sequence is used.</param>
    /// <param name="trxName">the transaction, or <see langword="null"/>.</param>
    /// <param name="po">the record the Java method passed for prefix/suffix variable expansion (unused here).</param>
    /// <returns>the formatted document number.</returns>
    /// <exception cref="DBException">when no document sequence exists (Java's <c>DB.getDocumentNo</c> throws the same).</exception>
    /// <remarks>
    /// <b>Documented simplification:</b> Java's <c>MSequence.getDocumentNo</c> also handles the <c>StartNewYear</c> /
    /// <c>AD_Sequence_No</c> calendar-year branch, the system (<c>adempiereSys</c>) sequence and the
    /// <c>Env.parseVariable</c> expansion of prefix/suffix; this helper reproduces the plain table-sequence path that a new
    /// business partner uses. It is reported as a gap so the real <c>MSequence</c> port can replace it.
    /// </remarks>
    private static string GetDocumentNo(int adClientId, string tableName, string? trxName, PO? po)
    {
        _ = po;
        if (string.IsNullOrEmpty(tableName))
        {
            throw new ArgumentException("TableName missing", nameof(tableName));
        }

        const string selectSql = "SELECT CurrentNext, IncrementNo, Prefix, Suffix, DecimalPattern, AD_Sequence_ID"
                                 + " FROM AD_Sequence"
                                 + " WHERE Name = ? AND AD_Client_ID = ?"
                                 + " AND IsActive='Y' AND IsTableID='N' AND IsAutoSequence='Y'"
                                 + " ORDER BY AD_Client_ID DESC";
        var parameters = new List<object?> { "DocumentNo_" + tableName, adClientId };
        var sequenceId = 0;
        var next = -1;
        var incrementNo = 0;
        string? prefix = null;
        string? suffix = null;
        string? decimalPattern = null;
        using (var pstmt = DB.PrepareStatement(selectSql, parameters, trxName))
        using (var rs = pstmt.ExecuteReader())
        {
            if (rs.Read())
            {
                next = JdbcRead.GetInt(rs, 0);
                incrementNo = JdbcRead.GetInt(rs, 1);
                prefix = JdbcRead.GetString(rs, 2);
                suffix = JdbcRead.GetString(rs, 3);
                decimalPattern = JdbcRead.GetString(rs, 4);
                sequenceId = JdbcRead.GetInt(rs, 5);
            }
        }

        if (sequenceId == 0)
        {
            log.Warning("(Table) - no record found - " + tableName);
            //	Java: no sequence -> DB.getDocumentNo throws DBException("No DocumentNo").
            throw new DBException("No DocumentNo");
        }

        //	Java updates CurrentNext through the (updatable) result set; the port runs the equivalent UPDATE.
        _ = DB.ExecuteUpdate("UPDATE AD_Sequence SET CurrentNext = CurrentNext + ? WHERE AD_Sequence_ID = ?",
            new object?[] { incrementNo, sequenceId }, trxName);

        //	Error
        if (next < 0)
        {
            throw new DBException("No DocumentNo");
        }

        //	Create DocumentNo: Java expands prefix/suffix with Env.parseVariable (see the remarks).
        var documentNo = new System.Text.StringBuilder();
        if (!string.IsNullOrEmpty(prefix))
        {
            _ = documentNo.Append(prefix);
        }

        if (!string.IsNullOrEmpty(decimalPattern))
        {
            var numberFormat = new DecimalFormat();
                numberFormat.ApplyPattern(decimalPattern);
                _ = documentNo.Append(numberFormat.Format(next));
        }
        else
        {
            _ = documentNo.Append(next);
        }

        if (!string.IsNullOrEmpty(suffix))
        {
            _ = documentNo.Append(suffix);
        }

        return documentNo.ToString();
    }

    /// <summary>Converts a pair array to the item array the ported combo box takes.</summary>
    /// <param name="items">the pairs.</param>
    /// <returns>the items as objects.</returns>
    private static object?[] ToObjectArray(KeyNamePair[] items)
    {
        var result = new object?[items.Length];
        for (var index = 0; index < items.Length; index++)
        {
            result[index] = items[index];
        }

        return result;
    }

    /// <summary>
    /// Forwards a field's action (the handler Java registered with <c>fValue.addActionListener(this)</c> and the others).
    /// </summary>
    /// <param name="sender">the field that raised the action.</param>
    /// <param name="e">the event arguments.</param>
    private void OnFieldAction(object? sender, EventArgs e)
    {
        _ = e;
        ActionPerformed(string.Empty, sender as Control);
    }

    /// <summary>
    /// Forwards the confirm bar's command to <see cref="ActionPerformed"/> (Java
    /// <c>confirmPanel.addActionListener(this)</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command of the button.</param>
    /// <param name="source">the button control, or <see langword="null"/>.</param>
    private void OnConfirmAction(string actionCommand, Control? source) => ActionPerformed(actionCommand, source);
}
