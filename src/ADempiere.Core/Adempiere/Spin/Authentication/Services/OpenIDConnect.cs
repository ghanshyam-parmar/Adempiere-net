using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Adempiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Spin.Authentication.Services;

/// <summary>
/// Base Open ID Connect authentication service: builds the authorization request URL, exchanges the authorization code
/// for tokens, reads the user-info claims and records the authentication of the resolved user.
/// Port of <c>org.spin.authentication.services.OpenIDConnect</c> (414 Java lines, from the
/// <c>org.spin.authentication</c> module).
/// </summary>
/// <remarks>
/// <para><b>Third-party dependency — precise gap and substitution.</b> The Java class is written against the
/// <b>Nimbus OAuth 2.0 / OpenID Connect SDK</b> (<c>com.nimbusds.oauth2.sdk.*</c>, <c>com.nimbusds.openid.connect.sdk.*</c>,
/// <c>net.minidev.json</c>), which has no BCL equivalent and cannot be referenced without adding a NuGet package. The port
/// therefore performs the same OAuth 2.0 "authorization code" flow with <see cref="HttpClient"/> and
/// <see cref="JsonDocument"/>:</para>
/// <list type="table">
/// <listheader>
/// <term>Nimbus type</term>
/// <description>Port substitution</description>
/// </listheader>
/// <item>
/// <term><c>ClientID</c>, <c>Secret</c></term>
/// <description>plain <see cref="string"/> values (the Java ID/Secret objects only wrap a value)</description>
/// </item>
/// <item>
/// <term><c>Scope</c></term>
/// <description><see cref="string"/> array (Java <c>Scope.toString()</c> joins with a space, which is what the URL
/// builder below does)</description>
/// </item>
/// <item>
/// <term><c>ResponseType</c></term>
/// <description><see cref="string"/> response-type value — <see cref="RESPONSE_TYPE_CODE"/> (<c>"code"</c>) for every
/// provider</description>
/// </item>
/// <item>
/// <term><c>State</c></term>
/// <description>the encoded state <see cref="string"/> produced by <see cref="OpenIDUtil.GetState"/></description>
/// </item>
/// <item>
/// <term><c>AuthorizationRequest</c></term>
/// <description><see cref="BuildAuthorizationRequestUri"/>: the same query
/// (<c>response_type</c>, <c>client_id</c>, <c>scope</c>, <c>state</c>, <c>redirect_uri</c>) appended to the endpoint</description>
/// </item>
/// <item>
/// <term><c>AuthorizationCodeGrant</c> + <c>TokenRequest</c> + <c>ClientSecretBasic</c></term>
/// <description><see cref="AccessToken"/>: an HTTP POST of <c>grant_type=authorization_code&amp;code=…&amp;redirect_uri=…</c>
/// with HTTP Basic client authentication</description>
/// </item>
/// <item>
/// <term><c>OIDCTokenResponseParser</c>/<c>TokenResponse</c></term>
/// <description><see cref="ParseTokenResponse"/>: the response body as a claim map; success is HTTP 200 with an
/// <c>access_token</c> claim (the same test the Nimbus response object exposes)</description>
/// </item>
/// <item>
/// <term><c>UserInfoRequest</c>/<c>UserInfoResponse</c>/<c>UserInfo</c></term>
/// <description><see cref="GetUserInfo"/> + <see cref="ParseUserInfo"/>: GET with a bearer token, body as a claim
/// map</description>
/// </item>
/// <item>
/// <term><c>HTTPResponse</c></term>
/// <description><see cref="HttpResponseMessage"/>; <c>getContent()</c> → <see cref="GetResponseContent"/>, and
/// <c>getContentAsJSONObject()</c> → <see cref="ParseJsonClaims(string?)"/></description>
/// </item>
/// <item>
/// <term>ID token / JWT</term>
/// <description><b>Nothing to port</b>: the Java code never parses or validates the OIDC ID token (it only keeps the
/// access and refresh token values), so no JWT handling is invented here.</description>
/// </item>
/// </list>
/// <para><b>Other documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.net.URI</c> → <see cref="Uri"/> and <c>URISyntaxException</c> → <see cref="UriFormatException"/>.
/// Java's <c>new URI(text)</c> also accepts a relative reference, hence <see cref="UriKind.RelativeOrAbsolute"/>.</item>
/// <item><c>Optional</c>/<c>AtomicReference</c>/stream pipelines → plain null checks and locals (the atomics are only
/// mutable lambda captures).</item>
/// <item><b>Eager <c>orElse</c></b>: Java's <c>maybeUser.orElse(getUser())</c> evaluates its argument eagerly, so the
/// user-info request always runs in <see cref="ValidateAuthentication"/>; that call is kept.</item>
/// <item><b>Non-nullable interface</b>: <c>IOpenIDConnect.GetServiceURL()</c> is declared <c>string</c>, so an invalid
/// setting returns <c>""</c> where Java returns <see langword="null"/>; <c>GetUser()</c> keeps Java's nullable result
/// (a nullability warning against the pre-existing interface is expected).</item>
/// <item><b>Shared client</b>: Nimbus sends each request over a fresh connection (<c>HTTPResponse.send()</c>); the port
/// uses one static <see cref="HttpClient"/> (the .NET convention) and a synchronous
/// <see cref="HttpClient.Send(HttpRequestMessage)"/> call, matching the synchronous Java API.</item>
/// <item><c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>MUserAuthentication.createUserAuthentication()</c> → the ported
/// <see cref="MUserAuthentication.CreateUserAuthentication"/>, whose <c>with…</c> builders map to <c>With…</c>.</item>
/// <item><b>Registration field</b>: Java's <c>getClientID</c>/<c>getClientSecret</c>/<c>getRedirectURL</c> read the cached
/// <c>applicationRegistration</c> field (populated by <c>getApplicationRegistration()</c>); the port resolves it through
/// <see cref="GetApplicationRegistration"/>, which re-reads and re-caches the row — the same value, and also correct when a
/// getter is called before the first validation.</item>
/// </list>
/// </remarks>
public abstract class OpenIDConnect : IOpenIDConnect
{
    private static readonly CLogger log = CLogger.GetCLogger(typeof(OpenIDConnect));

    /// <summary>Shared HTTP client (see the type remarks).</summary>
    private static readonly HttpClient httpClient = new();

    /// <summary>OAuth 2.0 authorization-code response type (<c>ResponseType.Value.CODE</c> in Nimbus).</summary>
    protected const string RESPONSE_TYPE_CODE = "code";

    /// <summary>Application Registration.</summary>
    private MADAppRegistration? applicationRegistration;

    /// <summary>Registration Id.</summary>
    private int registrationId;

    /// <summary>Parameters Valid.</summary>
    private bool? isValid;

    /// <summary>Access Token.</summary>
    private string? accessToken;

    /// <summary>Refresh Token.</summary>
    private string? refreshToken;

    /// <summary>Authorization End Point.</summary>
    private Uri? authorizationEndPoint;

    /// <summary>Token End Point.</summary>
    private Uri? tokenEndpoint;

    /// <summary>Redirect URL.</summary>
    private Uri? redirectURL;

    /// <summary>User Information End Point.</summary>
    private Uri? userInfoEndpoint;

    /// <summary>Client Identifier.</summary>
    private string? clientID;

    /// <summary>Scope.</summary>
    private string[]? scope;

    /// <summary>Response Type.</summary>
    private string? responseType;

    /// <summary>Client Secret.</summary>
    private string? clientSecret;

    /// <summary>User info claims (Java's package-private <c>userInfoData</c>; no subclass uses it).</summary>
    private readonly Dictionary<string, string> userInfoData = [];

    /// <summary>
    /// Tests the connection: checks that every mandatory registration parameter is present.
    /// </summary>
    /// <returns><c>"@OK@"</c> when the setting is valid, otherwise <c>""</c>.</returns>
    public string? TestConnection()
        => ValidateSetting() ? "@OK@" : "";

    /// <summary>
    /// Validate Setting.
    /// </summary>
    /// <returns><see langword="true"/> when every mandatory parameter has a value.</returns>
    private bool ValidateSetting()
    {
        var valid = true;
        foreach (var tag in OpenIDUtil.PARAMETER_TAGS)
        {
            if (GetApplicationRegistration()!.GetParameterValue(tag) is null)
            {
                valid = false;
            }
        }

        return valid;
    }

    /// <summary>
    /// Get Application Registration.
    /// </summary>
    /// <returns>The registration (Java re-reads it on every call).</returns>
    public MADAppRegistration? GetApplicationRegistration()
    {
        applicationRegistration = MADAppRegistration.GetById(Env.GetCtx(), GetAppRegistrationId(), null);
        return applicationRegistration;
    }

    /// <summary>
    /// Is Valid.
    /// </summary>
    /// <returns><see langword="true"/> when the registration setting is valid.</returns>
    public bool IsValid()
    {
        isValid ??= ValidateSetting();
        return isValid ?? false;
    }

    /// <summary>
    /// Get the authorization request URL (Java's <c>getServiceURL</c>).
    /// </summary>
    /// <returns>The URL, or <c>""</c> when the setting is invalid (see the non-nullable interface note).</returns>
    public string GetServiceURL()
    {
        string? requestURI = null;
        if (IsValid())
        {
            var state = OpenIDUtil.GetState(GetApplicationRegistration());
            var maybeScope = GetApplicationRegistration()!.GetParameterValue(OpenIDUtil.SCOPES);
            if (maybeScope is not null)
            {
                SetScope(maybeScope.Split(','));
            }

            requestURI = BuildAuthorizationRequestUri(state);
        }

        return requestURI ?? "";
    }

    /// <summary>
    /// Set the application registration id.
    /// </summary>
    /// <param name="registrationId">Application registration id.</param>
    public virtual void SetAppRegistrationId(int registrationId)
    {
        this.registrationId = registrationId;
        isValid = null;
    }

    /// <summary>
    /// Get the application registration id.
    /// </summary>
    /// <returns>Application registration id.</returns>
    public int GetAppRegistrationId()
        => registrationId;

    /// <summary>
    /// Exchange the authorization code for tokens (Java's <c>accessToken</c>).
    /// </summary>
    /// <param name="codeParameter">Authorization code (Java accepts <see langword="null"/>).</param>
    private void AccessToken(string? codeParameter)
    {
        if (codeParameter is null)
        {
            return;
        }

        try
        {
            var tokenRequest = new HttpRequestMessage(HttpMethod.Post, GetTokenEndpoint());
            tokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(
                    (GetClientID() ?? "") + ":" + (GetClientSecret() ?? ""))));
            tokenRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = codeParameter,
                ["redirect_uri"] = GetRedirectURL()?.ToString() ?? "",
            });
            using var httpResponse = httpClient.Send(tokenRequest);
            var tokenResponse = ParseTokenResponse(httpResponse);
            if (httpResponse.StatusCode != HttpStatusCode.OK
                || !tokenResponse.TryGetValue("access_token", out var currentAccessToken)
                || global::Compiere.Util.Util.IsEmpty(currentAccessToken))
            {
                log.Severe(GetResponseContent(httpResponse) ?? "");
                return;
            }

            accessToken = currentAccessToken;
            if (tokenResponse.TryGetValue("refresh_token", out var currentRefreshToken))
            {
                refreshToken = currentRefreshToken;
            }
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or UriFormatException
                                      or InvalidOperationException)
        {
            //	Java catches ParseException (malformed response) and IOException (transport failure).
            log.Severe(e.Message);
        }
    }

    /// <summary>
    /// Validate Authentication.
    /// </summary>
    /// <param name="codeParameter">Authorization code.</param>
    /// <param name="user">Environment user (may be <see langword="null"/>, as Java allows).</param>
    public void ValidateAuthentication(string codeParameter, MUser user)
    {
        MUser? suppliedUser = user;
        AccessToken(codeParameter);
        //	Java's Optional.orElse evaluates its argument eagerly, so GetUser() always runs.
        var environmentUser = GetUser();
        var userLogin = suppliedUser ?? environmentUser;
        if (userLogin is not null)
        {
            MUserAuthentication.CreateUserAuthentication()
                .WithUserId(userLogin.GetID())
                .WithAppRegistrationId(GetAppRegistrationId())
                .WithAccessToken(accessToken)
                .WithRefreshToken(refreshToken)
                .SaveEx();
        }
    }

    /// <summary>
    /// Get User Info (claims resolved from the user-info end point, cached until <see cref="ClearValues"/>).
    /// </summary>
    /// <returns>Claims by name.</returns>
    public Dictionary<string, string> GetUserInfo()
    {
        if (userInfoData.Count == 0)
        {
            try
            {
                var userInfoRequest = new HttpRequestMessage(HttpMethod.Get, GetUserInfoEndpoint());
                userInfoRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken ?? "");
                using var httpResponse = httpClient.Send(userInfoRequest);
                var userInfoResponse = ParseUserInfo(httpResponse);
                if (httpResponse.StatusCode != HttpStatusCode.OK)
                {
                    log.Severe(GetResponseContent(httpResponse) ?? "");
                    return userInfoData;
                }

                //	Extract the claims
                userInfoData.Clear();
                foreach (var claim in userInfoResponse)
                {
                    userInfoData[claim.Key] = claim.Value;
                }
            }
            catch (Exception e) when (e is HttpRequestException or JsonException or UriFormatException
                                          or InvalidOperationException)
            {
                //	Java catches IOException and ParseException here.
                log.Severe(e.Message);
            }
        }

        return userInfoData;
    }

    /// <summary>
    /// Parse the token response (Java: <c>OIDCTokenResponseParser.parse</c>).
    /// </summary>
    /// <param name="httpResponse">HTTP response.</param>
    /// <returns>The token claims.</returns>
    protected virtual Dictionary<string, string> ParseTokenResponse(HttpResponseMessage? httpResponse)
        => ParseJsonClaims(GetResponseContent(httpResponse));

    /// <summary>
    /// Parse the user-info response (Java: <c>UserInfoResponse.parse</c>).
    /// </summary>
    /// <param name="httpResponse">HTTP response.</param>
    /// <returns>The user-info claims.</returns>
    protected virtual Dictionary<string, string> ParseUserInfo(HttpResponseMessage? httpResponse)
        => ParseJsonClaims(GetResponseContent(httpResponse));

    /// <summary>
    /// Get User Authenticated if Exists User.
    /// </summary>
    /// <returns>The user whose e-mail matches the <c>email</c> claim, or <see langword="null"/>.</returns>
    public MUser GetUser()
    {
        MUser? user = null;
        var maybeUserEmail = GetUserInfo().GetValueOrDefault("email");
        if (maybeUserEmail is not null)
        {
            user = MUser.GetUsers(Env.GetCtx(), maybeUserEmail).FirstOrDefault();
        }

        return user!;
    }

    /// <summary>
    /// Get Client Identifier.
    /// </summary>
    /// <returns>Client identifier.</returns>
    public string? GetClientID()
    {
        clientID ??= GetApplicationRegistration()!.GetParameterValue(OpenIDUtil.CLIENT_ID);
        return clientID;
    }

    /// <summary>
    /// Get Client Secret.
    /// </summary>
    /// <returns>Client secret.</returns>
    public string? GetClientSecret()
    {
        clientSecret ??= GetApplicationRegistration()!.GetParameterValue(OpenIDUtil.CLIENT_SECRET);
        return clientSecret;
    }

    /// <summary>
    /// Get Authorization End Point.
    /// </summary>
    /// <returns>Authorization end point.</returns>
    public Uri? GetAuthorizationEndPoint()
        => authorizationEndPoint;

    /// <summary>
    /// Set Authorization End Point.
    /// </summary>
    /// <param name="url">URL (Java accepts <see langword="null"/>).</param>
    public void SetAuthorizationEndPoint(string? url)
    {
        if (url is not null)
        {
            authorizationEndPoint = GetValidURL(url);
        }
    }

    /// <summary>
    /// Get Token End Point.
    /// </summary>
    /// <returns>Token end point.</returns>
    public Uri? GetTokenEndpoint()
        => tokenEndpoint;

    /// <summary>
    /// Set Token End Point.
    /// </summary>
    /// <param name="url">URL (Java accepts <see langword="null"/>).</param>
    public void SetTokenEndpoint(string? url)
    {
        if (url is not null)
        {
            tokenEndpoint = GetValidURL(url);
        }
    }

    /// <summary>
    /// Get User Info End Point.
    /// </summary>
    /// <returns>User info end point.</returns>
    public Uri? GetUserInfoEndpoint()
        => userInfoEndpoint;

    /// <summary>
    /// Set User Info End Point.
    /// </summary>
    /// <param name="url">URL (Java accepts <see langword="null"/>).</param>
    public void SetUserInfoEndpoint(string? url)
    {
        if (url is not null)
        {
            userInfoEndpoint = GetValidURL(url);
        }
    }

    /// <summary>
    /// Get Redirect URL.
    /// </summary>
    /// <returns>Redirect URL.</returns>
    public Uri? GetRedirectURL()
    {
        redirectURL ??= GetValidURL(GetApplicationRegistration()!.GetParameterValue(OpenIDUtil.REDIRECT_URL));
        return redirectURL;
    }

    /// <summary>
    /// Get Valid URL.
    /// </summary>
    /// <param name="url">URL text.</param>
    /// <returns>The URI, or <see langword="null"/> when it cannot be parsed.</returns>
    private static Uri? GetValidURL(string? url)
    {
        Uri? validUri = null;
        try
        {
            if (url is not null)
            {
                //	Java's new URI(text) accepts a relative reference as well.
                validUri = new Uri(url, UriKind.RelativeOrAbsolute);
            }
        }
        catch (UriFormatException e)
        {
            log.Severe(e.Message);
        }

        return validUri;
    }

    /// <summary>
    /// Set Scope.
    /// </summary>
    /// <param name="scope">Scope values.</param>
    public void SetScope(params string[]? scope)
        => this.scope = scope;

    /// <summary>
    /// Get Scope.
    /// </summary>
    /// <returns>Scope values.</returns>
    public string[]? GetScope()
        => scope;

    /// <summary>
    /// Set Response Type.
    /// </summary>
    /// <param name="responseType">Response type value.</param>
    public void SetResponseType(string? responseType)
        => this.responseType = responseType;

    /// <summary>
    /// Get Response Type.
    /// </summary>
    /// <returns>Response type value.</returns>
    public string? GetResponseType()
        => responseType;

    /// <summary>
    /// Clear Cache Values.
    /// </summary>
    public void ClearValues()
    {
        accessToken = null;
        refreshToken = null;
        userInfoData.Clear();
    }

    /// <summary>
    /// Builds the authorization request URL (Java: <c>AuthorizationRequest.toURI()</c>).
    /// </summary>
    /// <param name="state">Encoded state.</param>
    /// <returns>The URL, or <see langword="null"/> when the endpoint is missing.</returns>
    private string? BuildAuthorizationRequestUri(string state)
    {
        var endpoint = GetAuthorizationEndPoint();
        if (endpoint is null)
        {
            return null;
        }

        var parameters = new List<string>();
        AddQueryParameter(parameters, "response_type", GetResponseType() ?? "");
        AddQueryParameter(parameters, "client_id", GetClientID() ?? "");
        var scopeValues = GetScope();
        if (scopeValues is not null && scopeValues.Length > 0)
        {
            AddQueryParameter(parameters, "scope", string.Join(" ", scopeValues));
        }

        AddQueryParameter(parameters, "state", state);
        var redirect = GetRedirectURL();
        if (redirect is not null)
        {
            AddQueryParameter(parameters, "redirect_uri", redirect.ToString());
        }

        var endpointText = endpoint.ToString();
        var separator = endpointText.Contains('?') ? "&" : "?";
        return endpointText + separator + string.Join("&", parameters);
    }

    /// <summary>
    /// Appends one URL-encoded query parameter.
    /// </summary>
    /// <param name="parameters">Parameter list.</param>
    /// <param name="name">Parameter name.</param>
    /// <param name="value">Parameter value.</param>
    private static void AddQueryParameter(List<string> parameters, string name, string value)
        => parameters.Add(Uri.EscapeDataString(name) + "=" + Uri.EscapeDataString(value));

    /// <summary>
    /// Reads a response body as text (Java: <c>HTTPResponse.getContent()</c>).
    /// </summary>
    /// <param name="httpResponse">HTTP response.</param>
    /// <returns>The body, or <see langword="null"/> when there is no response/content.</returns>
    protected static string? GetResponseContent(HttpResponseMessage? httpResponse)
    {
        if (httpResponse?.Content is null)
        {
            return null;
        }

        //	Same convention as the other HTTP ports in this tree (AmazonWS3).
        return httpResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Parses a flat JSON object into a claim map (Java: <c>JSONObject</c> → <c>Map&lt;String,String&gt;</c>).
    /// </summary>
    /// <param name="content">JSON text.</param>
    /// <returns>Claims by name; empty when the text is empty or not a JSON object.</returns>
    protected static Dictionary<string, string> ParseJsonClaims(string? content)
    {
        var claims = new Dictionary<string, string>();
        if (global::Compiere.Util.Util.IsEmpty(content))
        {
            return claims;
        }

        using var document = JsonDocument.Parse(content!);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return claims;
        }

        foreach (var property in document.RootElement.EnumerateObject())
        {
            claims[property.Name] = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString() ?? "",
                JsonValueKind.Null => "",
                _ => property.Value.GetRawText(),
            };
        }

        return claims;
    }
}
