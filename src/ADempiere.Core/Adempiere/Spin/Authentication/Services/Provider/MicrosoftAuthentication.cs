namespace Adempiere.Spin.Authentication.Services.Provider;

/// <summary>
/// Authentication with Microsoft Azure (OpenID Connect v2 endpoints).
/// Port of <c>org.spin.authentication.services.provider.MicrosoftAuthentication</c> (75 Java lines, from the
/// <c>org.spin.authentication</c> module).
/// </summary>
/// <remarks>
/// <para>Endpoint URIs follow the Azure AD v2 protocol; the <c>{issuer}</c> path segment is replaced with the
/// registration's <c>ISSUER</c> parameter (default <c>consumers</c>) when the registration id is set. The endpoint
/// format may vary by application type, sign-in audience and cloud instance — <c>common</c> accepts Microsoft accounts
/// and work/school accounts, <c>organizations</c> only work/school accounts, <c>consumers</c> only Microsoft accounts,
/// and a tenant id/domain is also accepted.</para>
/// <para><c>ResponseType(ResponseType.Value.CODE)</c> (Nimbus) → <see cref="OpenIDConnect.RESPONSE_TYPE_CODE"/>; see the
/// <see cref="OpenIDConnect"/> remarks for the removed Nimbus types.</para>
/// </remarks>
public class MicrosoftAuthentication : OpenIDConnect
{
    /// <summary>Default Scope.</summary>
    private static readonly string[] defaultScope = ["openid", "email", "profile"];

    /// <summary>Issuer Parameter.</summary>
    private const string issuerParameter = "ISSUER";

    /// <summary>Default Issuer Value.</summary>
    private const string defaultIssuerValue = "consumers";

    /// <summary>Issuer URI Parameter.</summary>
    private const string issuerURIParameter = "<issuer>";

    /// <summary>Microsoft Azure Authorization End Point.</summary>
    private string authorizationEndPoint =
        "https://login.microsoftonline.com/" + issuerURIParameter + "/oauth2/v2.0/authorize";

    /// <summary>Microsoft Azure UserInfo End Point.</summary>
    private const string userInfoEndPoint = "https://graph.microsoft.com/oidc/userinfo";

    /// <summary>Microsoft Azure Token End Point.</summary>
    private string tokenEndPoint =
        "https://login.microsoftonline.com/" + issuerURIParameter + "/oauth2/v2.0/token";

    /// <summary>Creates the Microsoft Azure authentication service.</summary>
    public MicrosoftAuthentication()
        : base()
    {
        SetResponseType(RESPONSE_TYPE_CODE);
        SetUserInfoEndpoint(userInfoEndPoint);
        SetScope(defaultScope);
    }

    /// <inheritdoc />
    public override void SetAppRegistrationId(int registrationId)
    {
        base.SetAppRegistrationId(registrationId);
        var maybeApRegistration = GetApplicationRegistration();
        if (maybeApRegistration is not null)
        {
            var maybeIssuer = maybeApRegistration.GetParameterValue(issuerParameter);
            var issuer = maybeIssuer ?? defaultIssuerValue;
            authorizationEndPoint = authorizationEndPoint.Replace(issuerURIParameter, issuer);
            tokenEndPoint = tokenEndPoint.Replace(issuerURIParameter, issuer);
            SetAuthorizationEndPoint(authorizationEndPoint);
            SetTokenEndpoint(tokenEndPoint);
        }
    }
}
