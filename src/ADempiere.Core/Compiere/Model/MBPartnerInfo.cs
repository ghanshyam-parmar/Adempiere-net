using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Business-partner info view with a multi-field search.
/// Port of <c>org.compiere.model.MBPartnerInfo</c>.
/// </summary>
public class MBPartnerInfo : X_RV_BPartner
{
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBPartnerInfo));

    /// <summary>Finds business partners by any of the given fields.</summary>
    public static MBPartnerInfo[] Find(IDictionary<string, object?> ctx,
        string? value, string? taxId, string? name, string? name2, string? contact, string? eMail, string? phone,
        string? city)
    {
        var sql = new System.Text.StringBuilder("SELECT * FROM RV_BPartner WHERE IsActive='Y'");
        var sb = new System.Text.StringBuilder();
        value = GetFindParameter(value);
        if (value is not null)
        {
            sb.Append("UPPER(Value) LIKE ?");
        }

        taxId = GetFindParameter(taxId);
        if (taxId is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(TaxID) LIKE ?");
        }

        name = GetFindParameter(name);
        if (name is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(Name) LIKE ?");
        }

        name2 = GetFindParameter(name2);
        if (name2 is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(Name2) LIKE ?");
        }

        contact = GetFindParameter(contact);
        if (contact is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(ContactName) LIKE ?");
        }

        eMail = GetFindParameter(eMail);
        if (eMail is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(EMail) LIKE ?");
        }

        phone = GetFindParameter(phone);
        if (phone is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(Phone) LIKE ?");
        }

        city = GetFindParameter(city);
        if (city is not null)
        {
            if (sb.Length > 0)
            {
                sb.Append(" OR ");
            }

            sb.Append("UPPER(City) LIKE ?");
        }

        if (sb.Length > 0)
        {
            sql.Append(" AND (").Append(sb).Append(')');
        }

        sql.Append(" ORDER BY Value");
        //
        var finalSql = MRole.GetDefault().AddAccessSQL(sql.ToString(),
            "RV_BPartner", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var list = new List<MBPartnerInfo>();
        var parameters = new List<object?>();
        if (value is not null) parameters.Add(value);
        if (taxId is not null) parameters.Add(taxId);
        if (name is not null) parameters.Add(name);
        if (name2 is not null) parameters.Add(name2);
        if (contact is not null) parameters.Add(contact);
        if (eMail is not null) parameters.Add(eMail);
        if (phone is not null) parameters.Add(phone);
        if (city is not null) parameters.Add(city);

        try
        {
            using var statement = DB.PrepareStatement(finalSql, parameters);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MBPartnerInfo(ctx, reader, null));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "find - " + finalSql, e);
        }

        // Return.
        return [.. list];
    }

    /// <summary>Creates the info row from the current reader row.</summary>
    public MBPartnerInfo(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
