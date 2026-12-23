using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Organization information (DUNS, tax ID, bank details).
/// Port of <c>org.compiere.model.MOrgInfo</c>.
/// </summary>
/// <remarks>
/// Java uses <c>Query.firstOnly()</c>; the port calls <see cref="Query.First{T}"/>, which returns the same single
/// row (or <see langword="null"/>). The unused Java constructor taking a <c>ResultSet</c> is not repeated — the
/// generated base class already provides the reader constructor.
/// </remarks>
public class MOrgInfo : X_AD_OrgInfo
{
    private static readonly CCache<int, MOrgInfo> Cache = new(Table_Name, 50);

    /// <summary>Creates organization info from the current reader row.</summary>
    public MOrgInfo(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates organization info for a new organization.</summary>
    public MOrgInfo(MOrg org)
        : base(org.GetCtx(), 0, org.Get_TrxName())
    {
        SetClientOrg(org);
        DUNS = "?";
        TaxID = "?";
    }

    /// <summary>Returns the organization info for <paramref name="adOrgId"/>.</summary>
    public static MOrgInfo? Get(IDictionary<string, object?> ctx, int adOrgId) => Get(ctx, adOrgId, null);

    /// <summary>Returns the organization info for <paramref name="adOrgId"/>.</summary>
    public static MOrgInfo? Get(IDictionary<string, object?> ctx, int adOrgId, string? trxName)
    {
        var retValue = Cache.Get(adOrgId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new Query(ctx, Table_Name, "AD_Org_ID=?", trxName)
            .SetParameters(adOrgId)
            .First<MOrgInfo>();

        if (retValue is not null)
        {
            Cache.Put(adOrgId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the organization-info cache.</summary>
    public static void ResetCache() => Cache.Clear();

    /// <summary>Returns the unidentified document type for receipts or payments.</summary>
    public int GetUnidentifiedDocumentType(bool isReceipt)
        => isReceipt ? UnidentifiedARDocType_ID : UnidentifiedAPDocType_ID;
}
