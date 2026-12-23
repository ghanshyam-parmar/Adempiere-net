using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// User authentication (OAuth-style tokens per user/app registration).
/// Port of <c>org.compiere.model.MUserAuthentication</c>.
/// </summary>
public class MUserAuthentication : X_AD_User_Authentication
{
    /// <summary>Creates a new authentication record in the current context.</summary>
    public static MUserAuthentication CreateUserAuthentication() => new(Env.GetCtx(), 0, null);

    /// <summary>Loads an authentication record by ID.</summary>
    public MUserAuthentication(IDictionary<string, object?> ctx, int adUserAuthenticationId, string? trxName = null)
        : base(ctx, adUserAuthenticationId, trxName)
    {
    }

    /// <summary>Creates an authentication record from the current reader row.</summary>
    public MUserAuthentication(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Fluent setter for the user.</summary>
    public MUserAuthentication WithUserId(int userId)
    {
        Set_ValueNoCheck("AD_User_ID", userId);
        return this;
    }

    /// <summary>Fluent setter for the app registration.</summary>
    public MUserAuthentication WithAppRegistrationId(int appRegistrationId)
    {
        Set_ValueNoCheck("AD_AppRegistration_ID", appRegistrationId);
        return this;
    }

    /// <summary>Fluent setter for the access token.</summary>
    public MUserAuthentication WithAccessToken(string? accessToken)
    {
        Set_ValueNoCheck("AccessToken", accessToken);
        return this;
    }

    /// <summary>Fluent setter for the refresh token.</summary>
    public MUserAuthentication WithRefreshToken(string? refreshToken)
    {
        Set_ValueNoCheck("RefreshToken", refreshToken);
        return this;
    }
}
