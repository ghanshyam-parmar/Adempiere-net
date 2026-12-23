using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Content-manager access profile.
/// Port of <c>org.compiere.model.MAccessProfile</c>.
/// </summary>
/// <remarks>
/// Java's access checks are marked <c>// NIT</c> and always return <c>true</c>; that is preserved here rather than
/// inventing a filter the original does not have.
/// </remarks>
public class MAccessProfile : X_CM_AccessProfile
{
    /// <summary>Whether a user may access a container (Java returns <c>true</c> — not implemented upstream).</summary>
    public static bool IsAccessContainer(IDictionary<string, object?> ctx, int cmContainerId, int adUserId) => true;

    /// <summary>Whether a role/BP group may access a container (Java returns <c>true</c> — not implemented upstream).</summary>
    public static bool IsAccessContainer(IDictionary<string, object?> ctx, int cmContainerId, int adRoleId,
        int cBpGroupId) => true;

    /// <summary>Loads an access profile by ID.</summary>
    public MAccessProfile(IDictionary<string, object?> ctx, int cmAccessProfileId, string? trxName = null)
        : base(ctx, cmAccessProfileId, trxName)
    {
    }

    /// <summary>Creates an access profile from the current reader row.</summary>
    public MAccessProfile(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}
