namespace Adempiere.Spin.Authentication.Services.Provider;

/// <summary>
/// Authentication with Google.
/// Port of <c>org.spin.authentication.services.provider.GoogleAuthentication</c> (48 Java lines, from the
/// <c>org.spin.authentication</c> module).
/// </summary>
/// <remarks>
/// <c>ResponseType(ResponseType.Value.CODE)</c> (Nimbus) → <see cref="OpenIDConnect.RESPONSE_TYPE_CODE"/>; the Nimbus
/// <c>ResponseType</c> object itself has no BCL counterpart (see the <see cref="OpenIDConnect"/> remarks).
/// </remarks>
public class GoogleAuthentication : OpenIDConnect
{
    /// <summary>Default Scope.</summary>
    private static readonly string[] defaultScope = ["openid", "email", "profile"];

    /// <summary>Google Authorization End Point.</summary>
    private const string authorizationEndPoint = "https://accounts.google.com/o/oauth2/v2/auth";

    /// <summary>Google UserInfo End Point.</summary>
    private const string userInfoEndPoint = "https://openidconnect.googleapis.com/v1/userinfo";

    /// <summary>Google Token End Point.</summary>
    private const string tokenEndPoint = "https://oauth2.googleapis.com/token";

    /// <summary>Creates the Google authentication service.</summary>
    public GoogleAuthentication()
        : base()
    {
        SetResponseType(RESPONSE_TYPE_CODE);
        SetAuthorizationEndPoint(authorizationEndPoint);
        SetUserInfoEndpoint(userInfoEndPoint);
        SetTokenEndpoint(tokenEndPoint);
        SetScope(defaultScope);
    }
}
