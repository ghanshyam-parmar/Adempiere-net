using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// User-to-role assignment.
/// Port of <c>org.compiere.model.MUserRoles</c>.
/// </summary>
public class MUserRoles : X_AD_User_Roles
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MUserRoles));

    /// <summary>Creates an empty assignment (multi-key table, so a non-zero id is rejected).</summary>
    public MUserRoles(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates an assignment from the current reader row.</summary>
    public MUserRoles(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates an assignment for a user and role.</summary>
    public MUserRoles(IDictionary<string, object?> ctx, int adUserId, int adRoleId, string? trxName = null)
        : this(ctx, 0, trxName)
    {
        SetAD_User_ID(adUserId);
        SetAD_Role_ID(adRoleId);
    }

    /// <summary>Returns the assignments of a role.</summary>
    public static MUserRoles[] GetOfRole(IDictionary<string, object?> ctx, int adRoleId)
        => [.. new Query(ctx, I_AD_User_Roles.Table_Name, I_AD_User_Roles.COLUMNNAME_AD_Role_ID + "=?", null)
            .SetParameters(adRoleId)
            .List<MUserRoles>()];

    /// <summary>Returns the assignments of a user.</summary>
    public static MUserRoles[] GetOfUser(IDictionary<string, object?> ctx, int adUserId)
        => [.. new Query(ctx, I_AD_User_Roles.Table_Name, I_AD_User_Roles.COLUMNNAME_AD_User_ID + "=?", null)
            .SetParameters(adUserId)
            .List<MUserRoles>()];

    /// <summary>Sets the user (bypassing the updateable check, as Java does).</summary>
    public void SetAD_User_ID(int adUserId) => Set_ValueNoCheck("AD_User_ID", adUserId);

    /// <summary>Sets the role (bypassing the updateable check, as Java does).</summary>
    public void SetAD_Role_ID(int adRoleId) => Set_ValueNoCheck("AD_Role_ID", adRoleId);

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Issue #1935: ensure there is only one default role per user.
        if ((Is_ValueChanged(COLUMNNAME_IsDefault) || Is_ValueChanged(COLUMNNAME_IsActive))
            && Get_ValueAsString(COLUMNNAME_IsDefault) == "Y"
            && Get_ValueAsString(COLUMNNAME_IsActive) == "Y")
        {
            var where = I_AD_User_Roles.COLUMNNAME_IsDefault + "=? AND "
                        + I_AD_User_Roles.COLUMNNAME_AD_User_ID + "=?";

            var count = new Query(GetCtx(), I_AD_User_Roles.Table_Name, where, Get_TrxName())
                .SetOnlyActiveRecords(true)
                .SetParameters("Y", Get_ValueAsInt(GetColumnIndex("AD_User_ID")))
                .Count();

            if (count > 0)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@OnlyOneDefaultAllowed@"));
                return false;
            }
        }

        return true;
    }
}
