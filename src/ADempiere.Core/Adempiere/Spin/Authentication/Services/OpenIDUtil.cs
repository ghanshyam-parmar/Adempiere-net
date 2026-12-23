using System.Text;
using Adempiere.Apps;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Spin.Authentication.Services;

/// <summary>
/// Utilities for authentication with Open ID Connect: state/parameter encoding, service discovery and resolving the
/// user authenticated through an authorization code.
/// Port of <c>org.spin.authentication.services.OpenIDUtil</c> (215 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>.</item>
/// <item><c>java.util.Base64</c> → <see cref="Convert.ToBase64String(byte[])"/>/<see cref="Convert.FromBase64String(string)"/>;
/// Java's <c>String.getBytes()</c>/<c>new String(byte[])</c> use the platform default charset, the port fixes UTF-8
/// (<see cref="Encoding.UTF8"/>).</item>
/// <item><c>java.util.Hashtable&lt;Integer, Map&lt;String,String&gt;&gt;</c> →
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="int"/>/<see cref="Dictionary{TKey,TValue}"/>.</item>
/// <item><b>Separator semantics</b>: Java's <c>String.split(separator)</c> takes a regular expression, and
/// <see cref="GetUserAuthenticated"/> therefore passes <c>Pattern.quote(PARAMETER_SEPARATOR)</c>. .NET's
/// <c>string.Split(string)</c> already splits on a literal string, so the port passes
/// <see cref="PARAMETER_SEPARATOR"/> directly (same observable split).</item>
/// <item><b>Duplicate key</b>: Java's <c>Collectors.toMap</c> rejects duplicate keys with
/// <c>IllegalStateException</c>; <see cref="Dictionary{TKey,TValue}.Add(TKey,TValue)"/> rejects them with
/// <see cref="ArgumentException"/> — the closest .NET counterpart.</item>
/// <item><b>Context write</b>: Java's <c>Env.setContext(ctx, key, value)</c> has no counterpart — the ported
/// <see cref="Env"/> is a read-only accessor — so <see cref="SetErrorMessage"/> writes the key into the context
/// dictionary directly (same convention as the rest of the port).</item>
/// <item><c>MADAppSupport.APPLICATIONTYPE_OpenIDConnectAuthentication</c>: in Java that constant is inherited from
/// <c>X_AD_AppSupport</c> (value <c>"OIA"</c>). The ported <c>X_AD_AppSupport</c> does not emit the
/// <c>APPLICATIONTYPE_*</c> constants, so it is declared here with the same value.</item>
/// <item><c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>; <c>log.severe(msg)</c> →
/// <see cref="CLogger.Severe(string)"/>.</item>
/// <item><c>Optional</c>/<c>AtomicReference</c> pipelines are expressed with plain null checks and locals; Java's
/// <c>AtomicReference</c> is only used as a mutable lambda capture and has no observable concurrency meaning here.</item>
/// <item><b>Null application type</b>: Java's stream filter calls <c>getApplicationType().equals(…)</c>, so a null
/// <c>ApplicationType</c> throws <c>NullPointerException</c> out of <see cref="GetAuthenticationServices"/>. The port's
/// null-safe <c>!=</c> treats such a registration as non-matching instead.</item>
/// </list>
/// </remarks>
public class OpenIDUtil
{
    /// <summary>Parameters Separator.</summary>
    public const string PARAMETER_SEPARATOR = "|";

    /// <summary>Display Name for User Selection.</summary>
    public const string DISPLAYNAME = "DISPLAYNAME";

    /// <summary>Redirect URI.</summary>
    public const string REDIRECT_URL = "REDIRECT_URL";

    /// <summary>Authentication Client Identifier.</summary>
    public const string CLIENT_ID = "CLIENT_ID";

    /// <summary>Authentication Client Secret.</summary>
    public const string CLIENT_SECRET = "CLIENT_SECRET";

    /// <summary>Authentication Client Secret (Java name: <c>ENDPOINT_Authorization_URI</c>).</summary>
    public const string ENDPOINT_Authorization_URI = "AUTHORIZATION_URI";

    /// <summary>Scopes.</summary>
    public const string SCOPES = "SCOPES";

    /// <summary>Open ID Connect Error Message.</summary>
    public const string OPENID_ERROR_MESSAGE = "OPENID_ERROR_MESSAGE";

    /// <summary>Authentication Parameters to be Validate.</summary>
    public static readonly string[] PARAMETER_TAGS = [REDIRECT_URL, CLIENT_ID, CLIENT_SECRET];

    /// <summary>
    /// OpenID Connect authentication application type (Java: <c>MADAppSupport.APPLICATIONTYPE_OpenIDConnectAuthentication</c>,
    /// value <c>"OIA"</c>).
    /// </summary>
    private const string APPLICATIONTYPE_OpenIDConnectAuthentication = "OIA";

    private static readonly CLogger log = CLogger.GetCLogger(typeof(OpenIDUtil));

    /// <summary>
    /// Encode Base64 Text Value.
    /// </summary>
    /// <param name="textToEncode">Text to encode.</param>
    /// <returns>Base64 text.</returns>
    public static string EncodeText(string textToEncode)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(textToEncode));

    /// <summary>
    /// Decode Base64 Text Value.
    /// </summary>
    /// <param name="textToDecode">Base64 text.</param>
    /// <returns>Decoded text.</returns>
    public static string DecodeText(string textToDecode)
        => Encoding.UTF8.GetString(Convert.FromBase64String(textToDecode));

    /// <summary>
    /// Get Key State on Base64.
    /// </summary>
    /// <param name="applicationRegistration">Application registration (Java accepts <see langword="null"/>).</param>
    /// <returns>Base64 state, or <c>""</c> when no registration was given (Java's <c>AtomicReference</c> initial value).</returns>
    public static string GetState(MADAppRegistration? applicationRegistration)
    {
        if (applicationRegistration is null)
        {
            return "";
        }

        var appRegistrationKey = new StringBuilder("");
        appRegistrationKey.Append(MADAppRegistration.COLUMNNAME_AD_AppRegistration_ID + "="
                                  + applicationRegistration.GetID());
        appRegistrationKey.Append(PARAMETER_SEPARATOR);
        appRegistrationKey.Append(MADAppRegistration.COLUMNNAME_ApplicationType + "="
                                  + applicationRegistration.ApplicationType);
        return EncodeText(appRegistrationKey.ToString());
    }

    /// <summary>
    /// Get HashTable with Authentication Services.
    /// </summary>
    /// <returns>Authentication services keyed by application registration id.</returns>
    public static Dictionary<int, Dictionary<string, string>> GetAuthenticationServices()
    {
        var authenticationServices = new Dictionary<int, Dictionary<string, string>>();
        foreach (var applicationRegistration in MADAppRegistration.GetAll(Env.GetCtx(), false, null))
        {
            if (applicationRegistration.ApplicationType != APPLICATIONTYPE_OpenIDConnectAuthentication
                || applicationRegistration.IsActive != "Y")
            {
                continue;
            }

            try
            {
                //	Java performs the same unchecked cast and dereferences the result, so a support that cannot be
                //	resolved surfaces as a NullReferenceException inside this try (Java: NullPointerException) and is
                //	logged below.
                var authenticationService =
                    (IOpenIDConnect)AppSupportHandler.GetInstance().GetAppSupport(applicationRegistration)!;
                var data = new Dictionary<string, string>
                {
                    [DISPLAYNAME] = applicationRegistration.Name!,
                    [ENDPOINT_Authorization_URI] = authenticationService.GetServiceURL(),
                };
                authenticationServices[authenticationService.GetAppRegistrationId()] = data;
            }
            catch (Exception e)
            {
                log.Severe(e.Message);
            }
        }

        return authenticationServices;
    }

    /// <summary>
    /// Get Map From String Key=Value Separate with a custom separator.
    /// </summary>
    /// <param name="stringToMap">Text to map (Java accepts <see langword="null"/>).</param>
    /// <param name="separator">Literal separator (see the type remarks).</param>
    /// <returns>The mapped pairs; an empty map when <paramref name="stringToMap"/> is <see langword="null"/>.</returns>
    public static Dictionary<string, string> GetMapFromString(string? stringToMap, string separator)
    {
        var map = new Dictionary<string, string>();
        if (stringToMap is null)
        {
            return map;
        }

        foreach (var stringValue in stringToMap.Split(separator))
        {
            var stringArray = stringValue.Split('=');
            map.Add(stringArray[0], stringArray[1]);
        }

        return map;
    }

    /// <summary>
    /// Get User Authenticated.
    /// </summary>
    /// <param name="codeParameter">Authorization code (Java accepts <see langword="null"/>).</param>
    /// <param name="stateParameter">Base64 state (Java accepts <see langword="null"/>).</param>
    /// <returns>The authenticated user, or <see langword="null"/> when authentication failed.</returns>
    public static MUser? GetUserAuthenticated(string? codeParameter, string? stateParameter)
    {
        if (codeParameter is null || stateParameter is null)
        {
            return null;
        }

        MUser? user = null;
        //	Java parses the state outside the try, so a malformed state is not logged but thrown to the caller; the port
        //	keeps the same scoping.
        var stateMap = GetMapFromString(DecodeText(stateParameter), PARAMETER_SEPARATOR);
        var appRegistrationParameter =
            stateMap.GetValueOrDefault(MADAppRegistration.COLUMNNAME_AD_AppRegistration_ID);
        var applicationType = stateMap.GetValueOrDefault(MADAppRegistration.COLUMNNAME_ApplicationType);
        if (appRegistrationParameter is not null
            && applicationType is not null
            && applicationType == APPLICATIONTYPE_OpenIDConnectAuthentication)
        {
            try
            {
                var appRegistrationId = int.Parse(appRegistrationParameter);
                var appRegistration = MADAppRegistration.GetById(Env.GetCtx(), appRegistrationId, null);
                var authenticationService =
                    (IOpenIDConnect?)AppSupportHandler.GetInstance().GetAppSupport(appRegistration);
                //	Get User from Environment
                MUser? userEnvironment = null;
                if (Env.GetAD_User_ID(Env.GetCtx()) > 0)
                {
                    userEnvironment = MUser.Get(Env.GetCtx());
                }

                //	Java passes the (possibly null) environment user; the ported IOpenIDConnect declares the parameter
                //	non-nullable, so null is passed with the null-forgiving operator to keep Java's call.
                authenticationService!.ValidateAuthentication(codeParameter, userEnvironment!);
                var maybeUser = authenticationService.GetUser();
                authenticationService.ClearValues();
                if (maybeUser is not null)
                {
                    if (maybeUser.IsLoginUser == "Y"
                        && maybeUser.IsActive == "Y")
                    {
                        user = maybeUser;
                    }
                }
                else if (Env.GetAD_User_ID(Env.GetCtx()) == 0)
                {
                    SetErrorMessage(Env.GetCtx(), Msg.GetMsg(Language.GetBaseAD_Language(), "UserNotVerified"));
                }
            }
            catch (Exception e)
            {
                log.Severe(e.Message);
            }
        }

        return user;
    }

    /// <summary>
    /// Set Error Messages to Context.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="message">Message.</param>
    public static void SetErrorMessage(IDictionary<string, object?> ctx, string? message)
    {
        //	Java: Env.setContext(ctx, OPENID_ERROR_MESSAGE, message); the ported Env has no setter.
        ctx[OPENID_ERROR_MESSAGE] = message;
    }

    /// <summary>
    /// Get Error Messages From Context.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Error message, or <c>""</c> when none was set.</returns>
    public static string GetErrorMessage(IDictionary<string, object?> ctx)
        => Env.GetContext(ctx, OPENID_ERROR_MESSAGE);
}
