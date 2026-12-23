using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Shipper (carrier).
/// Port of <c>org.compiere.model.MShipper</c>.
/// </summary>
public class MShipper : X_M_Shipper
{
    /// <summary>Loads a shipper by ID.</summary>
    public MShipper(IDictionary<string, object?> ctx, int mShipperId, string? trxName = null)
        : base(ctx, mShipperId, trxName)
    {
    }

    /// <summary>Creates a shipper from the current reader row.</summary>
    public MShipper(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The shippers used for a freight category (client-scoped, current org or all orgs).</summary>
    public static List<MShipper> GetShippersForFreightCategory(IDictionary<string, object?> ctx, int freightCategoryId,
        string? trxName)
    {
        var query = new Query(ctx, I_M_Shipper.Table_Name,
            "M_Shipper.AD_Client_ID=? AND M_Shipper.AD_Org_ID IN (0,?) AND M_Shipper_ID " +
            "IN (SELECT M_Shipper_ID FROM M_Freight WHERE M_FreightCategory_ID=?)", trxName);
        query.SetParameters(Env.GetAD_Client_ID(ctx), Env.GetAD_Org_ID(ctx), freightCategoryId);
        return query.List<MShipper>();
    }
}
