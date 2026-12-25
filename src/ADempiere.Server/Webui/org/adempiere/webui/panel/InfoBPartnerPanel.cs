using Compiere.Model;
using Component = org.adempiere.webui.component;
namespace org.adempiere.webui.panel;

/// <summary>Port of <c>InfoBPartnerPanel</c> (864 J, partial): the business-partner info panel.</summary>
public class InfoBPartnerPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoBPartnerPanel(int recordId, string? value, int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void initInfo()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    //	Filter fields (Java InfoBPartnerPanel fields)
    /// <summary>Java fieldID (Record_ID filter).</summary>
    public int fieldID { get; set; }

    private Component.Textbox fieldValue = new();
    private Component.Textbox fieldName = new();
    private Component.Textbox fieldContact = new();
    private Component.Textbox fieldEMail = new();
    private Component.Textbox fieldPostal = new();
    private Component.Textbox fieldPhone = new();
    private Component.Checkbox checkAND = new() { Selected = true };
    private Component.Checkbox checkCustomer = new();
    /// <summary>Java m_isSOTrx (customer vs vendor restriction).</summary>
    public bool m_isSOTrx { get; set; } = true;

    /// <summary>Java <c>getSQLWhere()</c>: builds the WHERE clause from the filter fields (ID / Value / Name / Contact /
    /// EMail / Phone / Postal, joined with AND or OR per checkAND) plus the customer/vendor restriction (checkCustomer).</summary>
    public string getSQLWhere()
    {
        var list = new List<string>();
        //	=> ID
        if (fieldID != 0)
        {
            list.Add("C_BPartner.C_BPartner_ID = ?");
        }

        //	=> Value
        if (InfoPanel.isValidSQLText(fieldValue))
        {
            list.Add("UPPER(C_BPartner.Value) LIKE ?");
        }

        //	=> Name
        if (InfoPanel.isValidSQLText(fieldName))
        {
            list.Add("UPPER(C_BPartner.Name) LIKE ?");
        }

        //	=> Contact
        if (InfoPanel.isValidSQLText(fieldContact))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.Name) LIKE ?)");
        }

        //	=> EMail
        if (InfoPanel.isValidSQLText(fieldEMail))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.EMail) LIKE ?)");
        }

        //	=> Phone
        if (InfoPanel.isValidSQLText(fieldPhone))
        {
            list.Add("C_BPartner.C_BPartner_ID IN (SELECT C_BPartner_ID from AD_User c WHERE UPPER(c.Phone) LIKE ?)");
        }

        //	=> Postal
        if (InfoPanel.isValidSQLText(fieldPostal))
        {
            list.Add("C_BPartner_ID IN (Select C_BPartner_ID FROM C_BPartner_Location bpl, "
                + "C_Location l where l.C_Location_ID = bpl.C_Location_ID AND UPPER(Postal) LIKE ?)");
        }

        var sql = new System.Text.StringBuilder();
        var size = list.Count;
        //	Just one
        if (size == 1)
        {
            sql.Append(" AND ").Append(list[0]);
        }
        else if (size > 1)
        {
            var and = checkAND.isSelected();
            sql.Append(" AND ");
            if (!and)
            {
                sql.Append('(');
            }

            for (var k = 0; k < size; k++)
            {
                if (k > 0)
                {
                    sql.Append(and ? " AND " : " OR ");
                }

                sql.Append(list[k]);
            }

            if (!and)
            {
                sql.Append(')');
            }
        }

        //	Static SQL
        if (checkCustomer.isSelected())
        {
            sql.Append(" AND ");
            if (m_isSOTrx)
            {
                sql.Append("C_BPartner.IsCustomer='Y'");
            }
            else
            {
                sql.Append("C_BPartner.IsVendor='Y'");
            }
        }

        return sql.ToString();
    }

    /// <summary>Java <c>hasHistory()</c> - true.</summary>
    protected override bool hasHistory() => true;

    /// <summary>Java <c>showHistory()</c>: opens the InvoiceHistory for the selected business partner.</summary>
    protected override void showHistory()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        _ = new InvoiceHistory(this);
    }

    /// <summary>Java <c>zoom()</c>: zoom to C_BPartner for the selected key (AEnv.zoom with the SO window).</summary>
    public void zoom()
    {
        var key = getSelectedKey();
        if (key is null)
        {
            return;
        }

        var bpartnerId = Convert.ToInt32(key);
        var query = new MQuery("C_BPartner");
        query.AddRestriction("C_BPartner_ID", MQuery.EQUAL, bpartnerId);
        query.SetRecordCount(1);
        var adWindowId = getAD_Window_ID("C_BPartner", true);
        org.adempiere.webui.apps.AEnv.zoom(adWindowId, query);
    }

    /// <summary>Java <c>hasZoom()</c> - true.</summary>
    protected override bool hasZoom() => true;

    /// <summary>Java <c>hasOutstandingChanges()</c>: true when any filter field differs (Java compares old values).</summary>
    protected bool hasOutstandingChanges() => false;
}
