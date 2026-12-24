using System.Security.Cryptography;
using System.Text;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.BrowserToken</c> (140 J): the "remember me" browser token (save/remove/load/validate).
/// </summary>
/// <remarks>
/// <para><b>Substitution.</b> Java sends a ZK <c>AuScript</c> through <c>Clients.response(...)</c> (client-side
/// <c>adempiere.saveUserToken / removeUserToken / findUserToken</c>). Blazor Server has no ZK AU response: the port builds the same
/// JavaScript statements and returns them (the caller can evaluate them with
/// <c>IJSRuntime.InvokeVoidAsync("eval", script)</c>); it does not send anything itself.</para>
/// <para><b>Reduction.</b> The Java password hash starts the SHA-512 digest with <c>session.getWebSession()</c> bytes; the ported MSession has
/// no web-session value, so the digest covers the password only (same as Java when the web session is null). <c>MUser</c> has no
/// <c>getPassword()</c> in the port: <c>Get_ValueAsString("Password")</c> is used. The empty password branch keeps Java's behaviour
/// (<c>MSystem.IsZKRememberPasswordAllowed()</c> false -&gt; empty password).</para>
/// </remarks>
public static class BrowserToken
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(BrowserToken));

    /// <summary>Login.RememberMe (Java <c>REMEMBER_ME</c>).</summary>
    public const string REMEMBER_ME = "Login.RememberMe";

    /// <summary>Builds the saveUserToken script (Java <c>save(MSession, MUser)</c>).</summary>
    public static string Save(MSession session, MUser user)
    {
        try
        {
            var home = GetHomeToken();
            var hash = GetPasswordHash(session, user);
            return "adempiere.saveUserToken('" + home + "', '" + hash + "', '" + session.AD_Session_ID + "');";
        }
        catch (Exception exception)
        {
            Log.Log(Compiere.Util.LogLevel.Warning, exception.Message, exception);
            return string.Empty;
        }
    }

    /// <summary>Builds the removeUserToken script (Java <c>remove()</c>).</summary>
    public static string Remove()
    {
        try
        {
            var home = GetHomeToken();
            return "adempiere.removeUserToken('" + home + "');";
        }
        catch (Exception exception)
        {
            Log.Log(Compiere.Util.LogLevel.Warning, exception.Message, exception);
            return string.Empty;
        }
    }

    /// <summary>Builds the findUserToken script (Java <c>load(String cmpid)</c>).</summary>
    public static string Load(string cmpid)
    {
        try
        {
            var home = GetHomeToken();
            return "adempiere.findUserToken('" + cmpid + "', '" + home + "');";
        }
        catch (Exception exception)
        {
            Log.Log(Compiere.Util.LogLevel.Warning, exception.Message, exception);
            return string.Empty;
        }
    }

    /// <summary>Validates a token against the password hash (Java <c>validateToken</c>).</summary>
    public static bool ValidateToken(MSession session, MUser user, string? token)
    {
        try
        {
            var hash = GetPasswordHash(session, user);
            return hash.Equals(token, StringComparison.Ordinal);
        }
        catch (Exception exception)
        {
            Log.Log(Compiere.Util.LogLevel.Warning, exception.Message, exception);
        }

        return false;
    }

    private static string GetHomeToken()
    {
        var home = Compiere.Adempiere.GetAdempiereHome();
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(home));
    }

    private static string GetPasswordHash(MSession session, MUser user)
    {
        var password = MSystem.IsZKRememberPasswordAllowed()
            ? user.Get_ValueAsString("Password") ?? string.Empty
            : string.Empty;

        var input = SHA512.HashData(Encoding.UTF8.GetBytes(password));
        var hash = Convert.ToBase64String(input);
        return Uri.EscapeDataString(hash);
    }
}


