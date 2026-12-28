using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Util;
using Adempiere.Core.Domains.Models;
using org.adempiere.webui.@event;
using org.adempiere.webui.component;
using org.adempiere.webui.editor;
using org.adempiere.webui.window;

namespace org.adempiere.webui.grid;

/// <summary>
/// Port of <c>org.adempiere.webui.grid.WBPartner</c> (Java 557 lines): the business-partner quick-entry window. It builds
/// the partner/contact fields (value, BP group, greetings, name, tax id, contact, title, e-mail, location, phones, fax),
/// loads an existing business partner with its location and user (<see cref="loadBPartner"/>) and saves all three on OK
/// (<c>actionSave</c>: template partner, value/document number, greeting/BP group, partner location and user).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK widgets are the port's component stand-ins (<see cref="Window"/>, <see cref="VerticalBox"/>,
/// <see cref="Hbox"/>, <see cref="Label"/>, <see cref="Textbox"/>, <see cref="Listbox"/>, <see cref="Separator"/>,
/// <see cref="ConfirmPanel"/>); the location field is the ported <see cref="WLocationEditor"/> (form constructor added
/// with the location lookup).</item>
/// <item><c>ConfirmPanel(true, false, false, false, false, false)</c> → the ported <c>ConfirmPanel(true)</c> (OK/Cancel
/// only); <c>Events.ON_CHANGE</c>/<c>ON_CLICK</c> → the <c>"onChange"</c>/<c>"onClick"</c> listener registrations.</item>
/// <item><c>DB.getKeyNamePairs(sql, true)</c> (optional first entry) → <see cref="DB.GetKeyNamePairs(string,bool,object?[])"/>
/// with <c>firstOnly=false</c> plus the prepended (-1, "") pair, as in ZkReportViewer/WArchiveViewer.</item>
/// <item><c>DB.getDocumentNo(client, "C_BPartner", trx)</c> is not ported: the private <see cref="getDocumentNo"/>
/// reads the next value of the <c>AD_Sequence</c> row (without consuming it) as a documented substitute.</item>
/// <item>Java throws <c>WrongValueException</c> for missing mandatory fields; the ported error type is not declared in
/// Core, so <see cref="actionSave"/> reports via <see cref="FDialog.error(int,string)"/> and returns false.</item>
/// </list>
/// </remarks>
public class WBPartner : Window, ValueChangeListener
{
    /// <summary>Java <c>log</c>.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WBPartner));

    /// <summary>Java <c>m_WindowNo</c>.</summary>
    private int m_WindowNo;

    /// <summary>Java <c>m_partner</c>: the business partner.</summary>
    private MBPartner? m_partner;

    /// <summary>Java <c>m_pLocation</c>: the partner location.</summary>
    private MBPartnerLocation? m_pLocation;

    /// <summary>Java <c>m_user</c>: the contact user.</summary>
    private MUser? m_user;

    /// <summary>Java <c>m_readOnly</c>.</summary>
    private bool m_readOnly;

    /// <summary>Java <c>m_greeting</c>: the greeting key/name pairs.</summary>
    private KeyNamePair[] m_greeting = [];

    /// <summary>Java <c>m_bpgroup</c>: the business-partner-group key/name pairs.</summary>
    private KeyNamePair[] m_bpgroup = [];

    /// <summary>Java <c>fValue</c>.</summary>
    private Textbox fValue = new();

    /// <summary>Java <c>fGreetingBP</c>.</summary>
    private Listbox fGreetingBP = new();

    /// <summary>Java <c>fBPGroup</c>.</summary>
    private Listbox fBPGroup = new();

    /// <summary>Java <c>fName</c>.</summary>
    private Textbox fName = new();

    /// <summary>Java <c>fName2</c>.</summary>
    private Textbox fName2 = new();

    /// <summary>Java <c>fTaxId</c>.</summary>
    private Textbox fTaxId = new();

    /// <summary>Java <c>fContact</c>.</summary>
    private Textbox fContact = new();

    /// <summary>Java <c>fGreetingC</c>.</summary>
    private Listbox fGreetingC = new();

    /// <summary>Java <c>fTitle</c>.</summary>
    private Textbox fTitle = new();

    /// <summary>Java <c>fEMail</c>.</summary>
    private Textbox fEMail = new();

    /// <summary>Java <c>fPhone</c>.</summary>
    private Textbox fPhone = new();

    /// <summary>Java <c>fPhone2</c>.</summary>
    private Textbox fPhone2 = new();

    /// <summary>Java <c>fFax</c>.</summary>
    private Textbox fFax = new();

    /// <summary>Java <c>fAddress</c>: the location editor (MLocationLookup lookup).</summary>
    private WLocationEditor? fAddress;

    /// <summary>Java <c>centerPanel</c>.</summary>
    private VerticalBox centerPanel = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>windowNo</c> property alias.</summary>
    public int windowNo => m_WindowNo;

    /// <summary>Java <c>getC_BPartner_ID()</c> property alias.</summary>
    public int C_BPartner_ID => getC_BPartner_ID();

    /// <summary>Java <c>WBPartner(int WindowNo)</c>: resolves the update permission, builds the dialog, initialises the
    /// fields.</summary>
    public WBPartner(int WindowNo)
    {
        m_WindowNo = WindowNo;
        m_readOnly = !MRole.GetDefault().CanUpdate(
            Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()),
            X_C_BPartner.Table_ID, 0, false);
        log.Info("R/O=" + m_readOnly);

        try
        {
            jbInit();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, ex.Message);
        }

        initBPartner();
    }

    /// <summary>Java <c>jbInit()</c>: the window frame (width/border/closable/title/modal) and the centre panel and
    /// confirm panel children.</summary>
    public void jbInit()
    {
        setWidth("350px");
        setBorder("normal");
        setClosable(true);
        Title = "Business Partner";
        setAttribute("mode", "modal");
        appendChild(centerPanel);
        appendChild(confirmPanel);

        confirmPanel.addActionListener("onClick", this);
    }

    /// <summary>Java <c>initBPartner()</c>: fills the greeting / BP-group lists and creates the labelled rows.</summary>
    private void initBPartner()
    {
        //  Get Data
        m_greeting = fillGreeting();
        m_bpgroup = fillBPGroup();

        //  Value
        fValue.addEventListener("onChange", this);
        _ = createLine(fValue, "Value", true);

        //  Greeting Business Partner
        fBPGroup.setMold("select");
        fBPGroup.setRows(0);

        for (var i = 0; i < m_bpgroup.Length; i++)
        {
            fBPGroup.appendItem(m_bpgroup[i].ToString(), m_bpgroup[i]);
        }

        _ = createLine(fBPGroup, "Business Partner Group", false);

        //  BPGroup
        fGreetingBP.setMold("select");
        fGreetingBP.setRows(0);

        for (var i = 0; i < m_greeting.Length; i++)
        {
            fGreetingBP.appendItem(m_greeting[i].ToString(), m_greeting[i]);
        }

        _ = createLine(fGreetingBP, "Greeting", false);

        //  Name
        fName.addEventListener("onClick", this);
        _ = createLine(fName, "Name", false);

        //  Name2
        _ = createLine(fName2, "Name2", false);
        //  TaxId
        _ = createLine(fTaxId, "TaxID", false);

        //  Contact
        _ = createLine(fContact, "Contact", true);

        //  Greeting Contact
        fGreetingC.setMold("select");
        fGreetingC.setRows(0);

        for (var i = 0; i < m_greeting.Length; i++)
        {
            fGreetingC.appendItem(m_greeting[i].ToString(), m_greeting[i]);
        }

        _ = createLine(fGreetingC, "Greeting", false);

        //  Title
        _ = createLine(fTitle, "Title", false);

        //  Email
        _ = createLine(fEMail, "EMail", false);

        //  Location
        var ro = m_readOnly;
        if (!ro)
        {
            ro = !MRole.GetDefault().CanUpdate(
                Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()),
                X_C_BPartner_Location.Table_ID, 0, false);
        }

        if (!ro)
        {
            ro = !MRole.GetDefault().CanUpdate(
                Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_Org_ID(Env.GetCtx()),
                X_C_Location.Table_ID, 0, false);
        }

        fAddress = new WLocationEditor("C_Location_ID", false, ro, true,
            new MLocationLookup(Env.GetCtx(), m_WindowNo));
        fAddress.addValueChangeListener(this);
        fAddress.setValue(null);
        _ = createLine(fAddress.getComponent(), "C_Location_ID", true);

        //  Phone
        _ = createLine(fPhone, "Phone", true);
        //  Phone2
        _ = createLine(fPhone2, "Phone2", false);
        //  Fax
        _ = createLine(fFax, "Fax", false);
    }

    /// <summary>Java <c>createLine(Component field, String title, boolean addSpace)</c>: an Hbox row with a translated
    /// label (30%) and the field (70%) appended to the centre panel with a separator after it.</summary>
    private Label createLine(object? field, string title, bool addSpace)
    {
        _ = addSpace;
        var hbox = new Hbox();
        hbox.setWidth("100%");
        hbox.setWidths("30%, 70%");

        var label = new Label(Msg.Translate(Env.GetCtx(), title));
        hbox.appendChild(label);
        hbox.appendChild(field);

        centerPanel.appendChild(hbox);
        centerPanel.appendChild(new Separator());

        return label;
    }

    /// <summary>Java <c>fillGreeting()</c>: the active greetings as key/name pairs (with the optional empty entry).</summary>
    private KeyNamePair[] fillGreeting()
    {
        var sql = "SELECT C_Greeting_ID, Name FROM C_Greeting WHERE IsActive='Y' ORDER BY 2";
        sql = MRole.GetDefault().AddAccessSQL(sql, "C_Greeting", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);

        return getKeyNamePairs(sql);
    }

    /// <summary>Java <c>fillBPGroup()</c>: the active business-partner groups as key/name pairs.</summary>
    private KeyNamePair[] fillBPGroup()
    {
        var sql = "SELECT C_BP_Group_ID, Name FROM C_BP_Group WHERE IsActive='Y' ORDER BY 2";
        sql = MRole.GetDefault().AddAccessSQL(sql, "C_BP_Group", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        return getKeyNamePairs(sql);
    }

    /// <summary>Java <c>DB.getKeyNamePairs(sql, true)</c>: reads all rows and prepends the optional (-1, "") entry (the
    /// ported <see cref="DB.GetKeyNamePairs(string,bool,object?[])"/> boolean means "first row only").</summary>
    private static KeyNamePair[] getKeyNamePairs(string sql)
    {
        var pairs = DB.GetKeyNamePairs(sql, false);
        var result = new KeyNamePair[pairs.Length + 1];
        result[0] = new KeyNamePair(-1, "");
        Array.Copy(pairs, 0, result, 1, pairs.Length);
        return result;
    }

    /// <summary>Java <c>getGreeting(int key)</c>: the greeting pair with the given key, or (-1, " ").</summary>
    private KeyNamePair getGreeting(int key)
    {
        for (var i = 0; i < m_greeting.Length; i++)
        {
            if (m_greeting[i].Key == key)
            {
                return m_greeting[i];
            }
        }

        return new KeyNamePair(-1, " ");
    }

    /// <summary>Java <c>getBPGroup(int key)</c>: the BP-group pair with the given key, or (-1, " ").</summary>
    private KeyNamePair getBPGroup(int key)
    {
        for (var i = 0; i < m_bpgroup.Length; i++)
        {
            if (m_bpgroup[i].Key == key)
            {
                return m_bpgroup[i];
            }
        }

        return new KeyNamePair(-1, " ");
    }

    /// <summary>Java <c>loadBPartner(int C_BPartner_ID)</c>: loads an existing partner (value, greetings, name, tax id,
    /// location/phones/fax and contact user), returning false when the partner is not found; 0 resets to a new
    /// partner.</summary>
    public bool loadBPartner(int C_BPartner_ID)
    {
        log.Config("C_BPartner_ID=" + C_BPartner_ID);

        //  New bpartner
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
            FDialog.error(m_WindowNo, this, "BPartnerNotFound");
            return false;
        }

        //  BPartner - Load values
        fValue.setText(m_partner.Value);

        var keynamepair = getGreeting(m_partner.C_Greeting_ID);

        for (var i = 0; i < fGreetingBP.getItemCount(); i++)
        {
            var listitem = fGreetingBP.getItemAtIndex(i);
            if (ReferenceEquals(listitem?.Value, keynamepair))
            {
                fGreetingBP.setSelectedIndex(i);
                break;
            }
        }

        for (var i = 0; i < fBPGroup.getItemCount(); i++)
        {
            var listitem = fBPGroup.getItemAtIndex(i);
            if (ReferenceEquals(listitem?.Value, keynamepair))
            {
                fBPGroup.setSelectedIndex(i);
                break;
            }
        }

        fName.setText(m_partner.Name);
        fName2.setText(m_partner.Name2);
        fTaxId.setText(m_partner.TaxID);

        //  Contact - Load values
        m_pLocation = m_partner.GetLocation(
            Env.GetContextAsInt(Env.GetCtx(), m_WindowNo, "C_BPartner_Location_ID"));

        if (m_pLocation is not null)
        {
            var location = m_pLocation.C_Location_ID;
            fAddress?.setValue(location);
            fPhone.setText(m_pLocation.Phone);
            fPhone2.setText(m_pLocation.Phone2);
            fFax.setText(m_pLocation.Fax);
        }

        //  User - Load values
        m_user = m_partner.GetContact(
            Env.GetContextAsInt(Env.GetCtx(), m_WindowNo, "AD_User_ID"));

        if (m_user is not null)
        {
            keynamepair = getGreeting(m_user.C_Greeting_ID);

            for (var i = 0; i < fGreetingC.getItemCount(); i++)
            {
                var listitem = fGreetingC.getItemAtIndex(i);
                if (ReferenceEquals(listitem?.Value, keynamepair))
                {
                    fGreetingC.setSelectedIndex(i);
                    break;
                }
            }

            fContact.setText(m_user.Name);
            fTitle.setText(m_user.Title);
            fEMail.setText(m_user.EMail);

            fPhone.setText(m_user.Phone);
            fPhone2.setText(m_user.Phone2);
            fFax.setText(m_user.Fax);
        }

        return true;
    }

    /// <summary>Java <c>actionSave()</c>: validates the mandatory name and location, creates/updates the business
    /// partner (template with customer/vendor flags, document number when the value is empty, value/name/tax/greeting/BP
    /// group), the partner location (location/e-mail/phone/fax) and the contact user (name/e-mail/title/greeting/phones/
    /// fax).</summary>
    private bool actionSave()
    {
        log.Config("");

        //  Check Mandatory fields
        if (string.IsNullOrEmpty(fName.getText()))
        {
            FDialog.error(m_WindowNo, this, Msg.Translate(Env.GetCtx(), "FillMandatory"));
            return false;
        }

        if (fAddress is null || fAddress.getC_Location_ID() == 0)
        {
            FDialog.error(m_WindowNo, this, Msg.Translate(Env.GetCtx(), "FillMandatory"));
            return false;
        }

        //  ***** Business Partner *****

        if (m_partner is null)
        {
            var AD_Client_ID = Env.GetAD_Client_ID(Env.GetCtx());
            m_partner = MBPartner.GetTemplate(Env.GetCtx(), AD_Client_ID);
            m_partner.Set_ValueOfColumn("AD_Org_ID", Env.GetAD_Org_ID(Env.GetCtx()));
            var isSOTrx = !"N".Equals(Env.GetContext(Env.GetCtx(), m_WindowNo, "IsSOTrx"), StringComparison.Ordinal);
            m_partner.IsCustomer = isSOTrx ? "Y" : "N";
            m_partner.IsVendor = !isSOTrx ? "Y" : "N";
        }

        //  Check Value

        var value = fValue.getText();

        if (string.IsNullOrEmpty(value))
        {
            //  get Table Document No
            value = getDocumentNo(Env.GetAD_Client_ID(Env.GetCtx()), "C_BPartner", null);
            fValue.setText(value);
        }

        m_partner.Value = fValue.getText();

        m_partner.Name = fName.getText();
        m_partner.Name2 = fName2.getText();
        m_partner.TaxID = fTaxId.getText();

        var listitem = fGreetingBP.getSelectedItem();
        var p = listitem?.Value as KeyNamePair;

        if (p is not null && p.Key > 0)
        {
            m_partner.C_Greeting_ID = p.Key;
        }
        else
        {
            m_partner.C_Greeting_ID = 0;
        }

        listitem = fBPGroup.getSelectedItem();
        p = listitem?.Value as KeyNamePair;

        if (p is not null && p.Key > 0)
        {
            m_partner.C_BP_Group_ID = p.Key;
        }

        if (m_partner.Save())
        {
            log.Fine("C_BPartner_ID=" + m_partner.C_BPartner_ID);
        }
        else
        {
            FDialog.error(m_WindowNo, this, "BPartnerNotSaved");
        }

        //  ***** Business Partner - Location *****

        if (m_pLocation is null)
        {
            m_pLocation = new MBPartnerLocation(m_partner);
        }

        m_pLocation.C_Location_ID = fAddress.getC_Location_ID();
        m_pLocation.EMail = fEMail.getText();
        m_pLocation.Phone = fPhone.getText();
        m_pLocation.Phone2 = fPhone2.getText();
        m_pLocation.Fax = fFax.getText();

        if (m_pLocation.Save())
        {
            log.Fine("C_BPartner_Location_ID=" + m_pLocation.C_BPartner_Location_ID);
        }
        else
        {
            FDialog.error(m_WindowNo, this, "BPartnerNotSaved", Msg.Translate(Env.GetCtx(), "C_BPartner_Location_ID"));
        }

        //  ***** Business Partner - User *****

        var contact = fContact.getText() ?? "";
        var email = fEMail.getText() ?? "";

        if (m_user is null && (contact.Length > 0 || email.Length > 0))
        {
            m_user = new MUser(m_partner);
        }

        if (m_user is not null)
        {
            if (contact.Length == 0)
            {
                contact = fName.getText() ?? "";
            }

            m_user.Name = contact;
            m_user.EMail = email;
            m_user.Title = fTitle.getText();

            listitem = fGreetingC.getSelectedItem();
            p = listitem?.Value as KeyNamePair;

            if (p is not null && p.Key > 0)
            {
                m_user.C_Greeting_ID = p.Key;
            }
            else
            {
                m_user.C_Greeting_ID = 0;
            }

            m_user.Phone = fPhone.getText();
            m_user.Phone2 = fPhone2.getText();
            m_user.Fax = fFax.getText();

            if (m_user.Save())
            {
                log.Fine("AD_User_ID=" + m_user.AD_User_ID);
            }
            else
            {
                FDialog.error(m_WindowNo, this, "BPartnerNotSaved", Msg.Translate(Env.GetCtx(), "AD_User_ID"));
            }
        }

        return true;
    }

    /// <summary>Java <c>DB.getDocumentNo(AD_Client_ID, "C_BPartner", trxName)</c> substitute: reads the next value of the
    /// table's AD_Sequence row (without consuming it).</summary>
    private static string getDocumentNo(int clientId, string tableName, string? trxName)
    {
        var sql = "SELECT CurrentNext FROM AD_Sequence WHERE Name=? AND IsTableID='Y' AND AD_Client_ID IN (0,?)"
            + " ORDER BY AD_Client_ID DESC";
        return DB.GetSQLValueStringEx(trxName, sql, tableName, clientId) ?? "";
    }

    /// <summary>Java <c>getC_BPartner_ID()</c>: the id of the loaded/saved partner, or 0.</summary>
    public int getC_BPartner_ID()
    {
        if (m_partner is null)
        {
            return 0;
        }

        return m_partner.C_BPartner_ID;
    }

    /// <summary>Java <c>onEvent(Event e)</c>: read-only closes; value->name and name->contact copying; OK saves and
    /// closes; Cancel closes.</summary>
    public void onEvent(object? e)
    {
        if (m_readOnly)
        {
            dispose();
            return;
        }

        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;

        if (e is ZkEvent zk && zk.getName() == "onChange" && ReferenceEquals(target, fValue))
        {
            //  copy value
            if (string.IsNullOrEmpty(fName.getText()))
            {
                fName.setText(fValue.getText());
            }
        }
        else if (ReferenceEquals(target, fValue))
        {
            if (string.IsNullOrEmpty(fName.getText()))
            {
                fName.setText(fValue.getText());
            }
        }
        else if (ReferenceEquals(target, fName))
        {
            if (string.IsNullOrEmpty(fContact.getText()))
            {
                fContact.setText(fName.getText());
            }
        }

        //  OK pressed
        var id = target switch
        {
            ConfirmPanel panel => panel.getId(),
            Button button => button.getId() ?? button.getName(),
            string text => text,
            _ => null,
        };
        if (id == ConfirmPanel.A_OK && actionSave())
        {
            dispose();
            return;
        }

        //  Cancel pressed
        if (id == ConfirmPanel.A_CANCEL)
        {
            dispose();
        }
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c> - empty in Java.</summary>
    public void valueChange(ValueChangeEvent evt)
    {
    }
}
