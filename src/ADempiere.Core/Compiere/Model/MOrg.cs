using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Organization model.
/// Port of <c>org.compiere.model.MOrg</c>.
/// </summary>
/// <remarks>
/// Ported: the cache, <c>getOfClient</c>, <c>get</c>, both constructors, and <c>getLinkedC_BPartner_ID</c>.
/// <para>Not ported, because the classes they need do not exist yet: <c>getInfo</c> (<c>MOrgInfo</c>) and
/// <c>afterSave</c> (<c>MOrgInfo</c>, <c>MRoleOrgAccess</c>, <c>MRole</c>, <c>MAccount</c>). <c>PO</c> also has no
/// <c>afterSave</c> hook yet, so the override could not be wired even if those classes existed.</para>
/// </remarks>
public class MOrg : X_AD_Org
{
    private static readonly CCache<int, MOrg> Cache = new(Table_Name, 50);

    private int? m_linkedBPartner;

    /// <summary>Loads an organization by ID.</summary>
    public MOrg(IDictionary<string, object?> ctx, int adOrgId, string? trxName = null)
        : base(ctx, adOrgId, trxName)
    {
        if (adOrgId == 0)
        {
            IsSummary = "N";
        }
    }

    /// <summary>Creates an organization from the current reader row.</summary>
    public MOrg(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the active organizations of a client, ordered by <c>Value</c>.</summary>
    public static MOrg[] GetOfClient(PO po)
    {
        ArgumentNullException.ThrowIfNull(po);

        var clientId = po.Get_ValueAsInt(po.GetColumnIndex("AD_Client_ID"));
        var list = new Query(po.GetCtx(), Table_Name, "AD_Client_ID=?", null)
            .SetOrderBy(COLUMNNAME_Value)
            .SetOnlyActiveRecords(true)
            .SetParameters(clientId)
            .List<MOrg>();

        foreach (var org in list)
        {
            Cache.Put(org.GetID(), org);
        }

        return [.. list];
    }

    /// <summary>Returns the organization from the cache, loading it when needed.</summary>
    public static MOrg Get(IDictionary<string, object?> ctx, int adOrgId)
    {
        var retValue = Cache.Get(adOrgId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MOrg(ctx, adOrgId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(adOrgId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the organization cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <summary>Returns the organization info (Java's <c>getInfo</c>).</summary>
    public MOrgInfo? GetInfo() => MOrgInfo.Get(GetCtx(), AD_Org_ID, Get_TrxName());

    /// <summary>
    /// Returns the business partner linked to this organization (<c>C_BPartner.AD_OrgBP_ID</c>), or 0.
    /// </summary>
    public int GetLinkedC_BPartner_ID(string? trxName)
    {
        if (m_linkedBPartner is null)
        {
            var cBPartnerId = DB.GetSQLValue(trxName,
                "SELECT C_BPartner_ID FROM C_BPartner WHERE AD_OrgBP_ID=?",
                AD_Org_ID);

            if (cBPartnerId < 0)
            {
                cBPartnerId = 0; // Not found = -1.
            }

            m_linkedBPartner = cBPartnerId;
        }

        return m_linkedBPartner.Value;
    }

    /// <inheritdoc />
    public override string ToString() => "MOrg[" + AD_Org_ID + "," + Value + "]";
}
