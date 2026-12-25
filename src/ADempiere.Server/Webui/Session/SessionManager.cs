using Compiere.Util;

namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.SessionManager</c> (367 J, partial): the session registry.</summary>
public static class SessionManager
{
    private static readonly Dictionary<string, object?> Sessions = [];
    private static readonly Dictionary<string, object?> DesktopCache = [];
    private static readonly Dictionary<string, object?> Contexts = [];

    /// <summary>Java <c>isUserLoggedIn(Properties ctx)</c>.</summary>
    public static bool isUserLoggedIn(IDictionary<string, object?>? ctx) => ctx is not null && ctx.Count > 0;

    /// <summary>Java <c>changeRole(MUser)</c>.</summary>
    public static void changeRole(Compiere.Model.Core.MUser? user)
    {
    }

    /// <summary>Java <c>activateDesktop(desktop)</c>.</summary>
    public static bool activateDesktop(object? desktop) => true;

    /// <summary>Java <c>releaseDesktop(desktop)</c>.</summary>
    public static void releaseDesktop(object? desktop)
    {
    }

    /// <summary>Java <c>createSession(HttpSession)</c>.</summary>
    public static void createSession(string? sessionId)
    {
        if (sessionId is not null)
        {
            Sessions[sessionId] = null;
        }
    }

    /// <summary>Java <c>getSession(String sessionId)</c>.</summary>
    public static object? getSession(string sessionId) => Sessions.TryGetValue(sessionId, out var s) ? s : null;

    /// <summary>Java <c>existsSession(String sessionId)</c>.</summary>
    public static bool existsSession(string sessionId) => Sessions.ContainsKey(sessionId);

    /// <summary>Java <c>getSessionCache()</c>.</summary>
    public static Dictionary<string, object?> getSessionCache() => Sessions;

    /// <summary>Java <c>clearSession(String sessionId)</c>.</summary>
    public static void clearSession(string sessionId)
    {
        Sessions.Remove(sessionId);
        Contexts.Remove(sessionId);
    }

    /// <summary>Java <c>getSessionContext(String sessionId)</c> (the ServerContext of a session).</summary>
    public static IDictionary<string, object?>? getSessionContext(string sessionId)
        => Contexts.TryGetValue(sessionId, out var ctx) ? ctx as IDictionary<string, object?> : null;

    /// <summary>Java <c>setApplicationDesktop(String sessionId, IDesktop desktop)</c>.</summary>
    public static void setApplicationDesktop(string sessionId, object? desktop) => DesktopCache[sessionId] = desktop;

    /// <summary>Java <c>getApplicationDesktop(String sessionId)</c>.</summary>
    public static object? getApplicationDesktop(string sessionId) => DesktopCache.TryGetValue(sessionId, out var desktop) ? desktop : null;

    /// <summary>Java <c>getAppDesktop()</c>: the application desktop registered for the current servlet session.</summary>
    public static object? getAppDesktop()
    {
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        return string.IsNullOrEmpty(sessionId) ? null : getApplicationDesktop(sessionId);
    }
}
