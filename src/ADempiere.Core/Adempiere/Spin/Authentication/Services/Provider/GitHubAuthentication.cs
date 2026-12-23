using System.Net;

namespace Adempiere.Spin.Authentication.Services.Provider;

/// <summary>
/// Authentication with GitHub.
/// Port of <c>org.spin.authentication.services.provider.GitHubAuthentication</c> (129 Java lines, from the
/// <c>org.spin.authentication</c> module).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>ResponseType(ResponseType.Value.CODE)</c> (Nimbus) → <see cref="OpenIDConnect.RESPONSE_TYPE_CODE"/>; the rest
/// of the Nimbus OAuth/OpenID types are replaced as described in the <see cref="OpenIDConnect"/> remarks.</item>
/// <item><c>TokenResponse</c>/<c>TokenErrorResponse</c>/<c>OIDCTokenResponse.parse</c> → the claim map returned by
/// <see cref="ParseTokenResponse"/>: GitHub answers the token request with
/// <c>application/x-www-form-urlencoded</c> content (<c>access_token=…&amp;scope=…&amp;token_type=…</c>) instead of JSON,
/// which is exactly why Java overrides the parser — the port parses that body with
/// <see cref="OpenIDUtil.GetMapFromString"/> (the same helper Java uses). The success/failure decision stays in
/// <see cref="OpenIDConnect"/> (HTTP 200 with an <c>access_token</c> claim), which is what Java's
/// <c>httpResponse.getStatusCode() == SC_OK &amp;&amp; contentJSON.get("access_token") != null</c> test expresses.</item>
/// <item><c>UserInfoResponse</c>/<c>UserInfoSuccessResponse</c>/<c>UserInfoErrorResponse</c>/<c>UserInfo</c> → the claim map
/// returned by <see cref="ParseUserInfo"/>; Java also adds an empty <c>sub</c> claim when GitHub omits it, which the port
/// keeps.</item>
/// <item><c>net.minidev.json.JSONObject</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="string"/>.</item>
/// </list>
/// </remarks>
public class GitHubAuthentication : OpenIDConnect
{
    /// <summary>Default Scope.</summary>
    private const string defaultScope = "user:email";

    /// <summary>Github Authorization End Point.</summary>
    private const string authorizationEndPoint = "https://github.com/login/oauth/authorize";

    /// <summary>Github UserInfo End Point.</summary>
    private const string userInfoEndPoint = "https://api.github.com/user";

    /// <summary>Github Token End Point.</summary>
    private const string tokenEndPoint = "https://github.com/login/oauth/access_token";

    /// <summary>Creates the GitHub authentication service.</summary>
    public GitHubAuthentication()
        : base()
    {
        SetResponseType(RESPONSE_TYPE_CODE);
        SetAuthorizationEndPoint(authorizationEndPoint);
        SetUserInfoEndpoint(userInfoEndPoint);
        SetTokenEndpoint(tokenEndPoint);
        SetScope(defaultScope);
    }

    /// <inheritdoc />
    protected override Dictionary<string, string> ParseTokenResponse(HttpResponseMessage? httpResponse)
        => GetContentAsJsonObject(GetResponseContent(httpResponse));

    /// <summary>
    /// Get Content as JSON Object.
    /// </summary>
    /// <param name="content">Response body.</param>
    /// <returns>The parsed key/value content.</returns>
    private static Dictionary<string, string> GetContentAsJsonObject(string? content)
    {
        var contentJson = new Dictionary<string, string>();
        var maybeMapContent = content is null ? null : OpenIDUtil.GetMapFromString(content, "&");
        if (maybeMapContent is null)
        {
            return contentJson;
        }

        foreach (var mapContent in maybeMapContent)
        {
            contentJson[ValidData(mapContent.Key)] = ValidData(mapContent.Value);
        }

        return contentJson;
    }

    /// <inheritdoc />
    protected override Dictionary<string, string> ParseUserInfo(HttpResponseMessage? httpResponse)
    {
        if (httpResponse is not null && httpResponse.StatusCode == HttpStatusCode.OK)
        {
            return ParseJson(ParseJsonClaims(GetResponseContent(httpResponse)));
        }

        //	Java returns UserInfoErrorResponse.parse(httpResponse); GetUserInfo reports the failure from the status code.
        return ParseJsonClaims(GetResponseContent(httpResponse));
    }

    /// <summary>
    /// Validate Data from Content.
    /// </summary>
    /// <param name="data">Raw content element.</param>
    /// <returns>The normalised value.</returns>
    private static string ValidData(string? data)
        => (data ?? "").Replace("bearer", "Bearer").Replace("\n", "");

    /// <summary>
    /// Parse user Info JSONObject (adds the <c>sub</c> claim GitHub may omit).
    /// </summary>
    /// <param name="userInfoJson">User-info claims.</param>
    /// <returns>The claims, always containing <c>sub</c>.</returns>
    private static Dictionary<string, string> ParseJson(Dictionary<string, string> userInfoJson)
    {
        if (!userInfoJson.ContainsKey("sub"))
        {
            userInfoJson["sub"] = "";
        }

        return userInfoJson;
    }
}
