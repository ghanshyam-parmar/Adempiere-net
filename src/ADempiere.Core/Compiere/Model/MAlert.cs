using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Alert Model.
/// Line-for-line port of <c>org.compiere.model.MAlert</c> (228 Java lines), Java package <c>org.compiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>. Ported together with <see cref="MAlertRule"/> (they reference each other).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.util.List</c> →
/// <see cref="List{T}"/>; <c>java.util.Collection&lt;Integer&gt;</c> → <see cref="ICollection{T}"/> of
/// <see cref="int"/> backed by <see cref="SortedSet{T}"/> (Java's <c>TreeSet</c>); <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; flags are the <c>"Y"</c>/<c>"N"</c> strings (<c>setEnforceClientSecurity(true)</c> →
/// <c>"Y"</c>, <c>isValid()</c> → <c>IsValid == "Y"</c>).</para>
/// <para><b>Dependencies:</b> <c>MAlertRule</c> (ported in the same batch), <c>MAlertRecipient</c> and
/// <c>MUserRoles</c> are compiled, so Java's real types and queries are kept. The generated C# <c>X_AD_Alert</c>
/// flag columns are settable properties, so the constructor writes them directly.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization). No other member is omitted.
/// Java's <c>getRecipients(false)</c> call-for-side-effect in <c>getFirstUserAD_Role_ID</c> is kept.
/// Java's <c>stringBuffer.append(boolean)</c> of <c>isValid()</c> becomes <c>.Append(IsValid == "Y")</c> — the same
/// substitution used by the ported model classes (e.g. <c>MPaymentTerm</c>), whose CLR boolean text is
/// <c>True</c>/<c>False</c> instead of Java's <c>true</c>/<c>false</c>.</para>
/// <para><b>Rebase note:</b> this real class removes the <c>MAlert</c> gap documented in <c>MAlertProcessor.GetAlerts</c>
/// (which currently returns generated <see cref="X_AD_Alert"/> rows); the compiled processor was not edited by this
/// port and can be rebased onto <see cref="MAlert"/> without changing its queries or columns.</para>
/// </remarks>
public class MAlert : X_AD_Alert
{
    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Alert_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MAlert(IDictionary<string, object?> ctx, int AD_Alert_ID, string? trxName)
        : base(ctx, AD_Alert_ID, trxName)
    {
        if (AD_Alert_ID == 0)
        {
            //	setAD_AlertProcessor_ID (0);
            //	setName (null);
            //	setAlertMessage (null);
            //	setAlertSubject (null);
            EnforceClientSecurity = "Y"; //	setEnforceClientSecurity (true)
            EnforceRoleSecurity = "Y"; //	setEnforceRoleSecurity (true)
            IsValid = "Y"; //	setIsValid (true)
        }
    }	//	MAlert

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MAlert(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MAlert

    /// <summary>The rules.</summary>
    private MAlertRule[]? m_rules;

    /// <summary>The recipients.</summary>
    private MAlertRecipient[]? m_recipients;

    /// <summary>
    /// Get Rules.
    /// </summary>
    /// <param name="reload">reload data.</param>
    /// <returns>array of rules.</returns>
    public MAlertRule[] GetRules(bool reload)
    {
        if (m_rules is not null && !reload)
        {
            return m_rules;
        }

        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string whereClause = "AD_Alert_ID=?";
        List<MAlertRule> list = new Query(GetCtx(), I_AD_AlertRule.Table_Name, whereClause, null)
            .SetParameters(AD_Alert_ID)
            .SetOrderBy("Name, AD_AlertRule_ID")
            .SetOnlyActiveRecords(true)
            .List<MAlertRule>();
        foreach (var rule in list)
        {
            rule.SetParent(this);
        }

        //
        var rules = list.ToArray();
        m_rules = rules;
        return rules;
    }	//	getRules

    /// <summary>
    /// Get Recipients.
    /// </summary>
    /// <param name="reload">reload data.</param>
    /// <returns>array of recipients.</returns>
    public MAlertRecipient[] GetRecipients(bool reload)
    {
        if (m_recipients is not null && !reload)
        {
            return m_recipients;
        }

        //FR: [ 2214883 ] Remove SQL code and Replace for Query - red1
        const string whereClause = "AD_Alert_ID=?";
        List<MAlertRecipient> list = new Query(GetCtx(), I_AD_AlertRecipient.Table_Name, whereClause, null)
            .SetParameters(AD_Alert_ID)
            .SetOnlyActiveRecords(true)
            .List<MAlertRecipient>();
        //
        var recipients = list.ToArray();
        m_recipients = recipients;
        return recipients;
    }	//	getRecipients

    /// <summary>
    /// Get First Role if exist.
    /// </summary>
    /// <returns>AD_Role_ID or -1.</returns>
    public int GetFirstAD_Role_ID()
    {
        var recipients = GetRecipients(false);
        foreach (var recipient in recipients)
        {
            if (recipient.GetAD_Role_ID() != -1)
            {
                return recipient.GetAD_Role_ID();
            }
        }

        return -1;
    }	//	getForstAD_Role_ID

    /// <summary>
    /// Get First User Role if exist.
    /// </summary>
    /// <returns>AD_Role_ID or -1.</returns>
    public int GetFirstUserAD_Role_ID()
    {
        GetRecipients(false);
        var AD_User_ID = GetFirstAD_User_ID();
        if (AD_User_ID != -1)
        {
            var urs = MUserRoles.GetOfUser(GetCtx(), AD_User_ID);
            foreach (var ur in urs)
            {
                if (ur.IsActive == "Y") //	isActive()
                {
                    return ur.AD_Role_ID;
                }
            }
        }

        return -1;
    }	//	getFirstUserAD_Role_ID

    /// <summary>
    /// Get First User if exist.
    /// </summary>
    /// <returns>AD_User_ID or -1.</returns>
    public int GetFirstAD_User_ID()
    {
        var recipients = GetRecipients(false);
        foreach (var recipient in recipients)
        {
            if (recipient.GetAD_User_ID() != -1)
            {
                return recipient.GetAD_User_ID();
            }
        }

        return -1;
    }	//	getFirstAD_User_ID

    /// <summary>
    /// Get the unique list of recipient users.
    /// </summary>
    /// <returns>unique list of recipient users.</returns>
    public ICollection<int> GetRecipientUsers()
    {
        var recipients = GetRecipients(false);
        var users = new SortedSet<int>();
        foreach (var recipient in recipients)
        {
            if (recipient.GetAD_User_ID() >= 0)		//	System == 0
            {
                users.Add(recipient.GetAD_User_ID());
            }

            if (recipient.GetAD_Role_ID() >= 0)		//	SystemAdministrator == 0
            {
                var urs = MUserRoles.GetOfRole(GetCtx(), recipient.GetAD_Role_ID());
                foreach (var ur in urs)
                {
                    if (ur.IsActive != "Y")
                    {
                        continue;
                    }

                    users.Add(ur.AD_User_ID);
                }
            }
        }

        return users;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MAlert[");
        sb.Append(GetID())
            .Append("-").Append(Name)
            .Append(",Valid=").Append(IsValid == "Y");
        if (m_rules is not null)
        {
            sb.Append(",Rules=").Append(m_rules.Length);
        }

        if (m_recipients is not null)
        {
            sb.Append(",Recipients=").Append(m_recipients.Length);
        }

        sb.Append("]");
        return sb.ToString();
    }	//	toString
}	//	MAlert
