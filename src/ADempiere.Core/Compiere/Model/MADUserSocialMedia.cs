using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// User social-media account.
/// Port of <c>org.compiere.model.MADUserSocialMedia</c>.
/// </summary>
public class MADUserSocialMedia : X_AD_UserSocialMedia
{
    /// <summary>Loads a social-media entry by ID.</summary>
    public MADUserSocialMedia(IDictionary<string, object?> ctx, int adUserSocialMediaId, string? trxName = null)
        : base(ctx, adUserSocialMediaId, trxName)
    {
    }

    /// <summary>Creates a social-media entry from the current reader row.</summary>
    public MADUserSocialMedia(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The active social-media entries of a user.</summary>
    public static List<MADUserSocialMedia> GetSocialMedias(IDictionary<string, object?> ctx, int userId,
        string? transactionName)
        => new Query(ctx, Table_Name, COLUMNNAME_AD_User_ID + " = ?", transactionName)
            .SetParameters(userId)
            .SetOnlyActiveRecords(true)
            .List<MADUserSocialMedia>();
}
